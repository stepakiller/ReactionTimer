using GamePush;
using UnityEngine;

public sealed class CloudRecord : MonoBehaviour
{
    private const string LastPlayerKey = "reaction.lastPlayer";
    private const float RetryInterval = 10f;

    private enum Request { None, Load, Save, Login }

    private Request request;
    private int playerId;
    private int cacheOwner;
    private int cloudRecord = -1;
    private int sentRecord;
    private float nextAttempt;
    private bool ready;
    private bool loggedIn;

    public int Best { get; private set; }
    public bool CanLogin => playerId > 0 && !loggedIn && request == Request.None;
    public string PlayerLabel => playerId > 0
        ? $"Player ID: {playerId}{(loggedIn ? "" : " (guest)")}"
        : cacheOwner > 0 ? $"Cached player ID: {cacheOwner}" : "Player ID: offline";
    public string Status { get; private set; } = "Connecting to GamePush...";

    private void Awake()
    {
        cacheOwner = PlayerPrefs.GetInt(LastPlayerKey);
        Best = PlayerPrefs.GetInt(CacheKey(cacheOwner));
    }

    private void OnEnable()
    {
        GP_Init.OnReady += SdkReady;
        GP_Init.OnError += SdkUnavailable;
        GP_Player.OnPlayerChange += PlayerChanged;
        GP_Player.OnLoginComplete += LoginComplete;
        GP_Player.OnLoginError += LoginError;
        GP_Player.OnLoadComplete += LoadComplete;
        GP_Player.OnLoadError += Retry;
        GP_Player.OnSyncComplete += SaveComplete;
        GP_Player.OnSyncError += Retry;
        if (GP_Init.isReady) SdkReady();
        else nextAttempt = Time.unscaledTime + 12f;
    }

    private void OnDisable()
    {
        GP_Init.OnReady -= SdkReady;
        GP_Init.OnError -= SdkUnavailable;
        GP_Player.OnPlayerChange -= PlayerChanged;
        GP_Player.OnLoginComplete -= LoginComplete;
        GP_Player.OnLoginError -= LoginError;
        GP_Player.OnLoadComplete -= LoadComplete;
        GP_Player.OnLoadError -= Retry;
        GP_Player.OnSyncComplete -= SaveComplete;
        GP_Player.OnSyncError -= Retry;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextAttempt || request != Request.None) return;
        if (!ready)
        {
            SdkUnavailable();
            return;
        }

        PlayerChanged();
        if (playerId <= 0)
        {
            Status = "Record saved on this device";
            nextAttempt = Time.unscaledTime + 1f;
            return;
        }
        if (cloudRecord < 0)
        {
            request = Request.Load;
            GP_Player.Load();
        }
        else if (Best > cloudRecord)
        {
            sentRecord = Best;
            request = Request.Save;
            GP_Player.SetScore(sentRecord);
            GP_Player.Sync(SyncStorageType.cloud);
        }
    }

    public void RegisterScore(int score)
    {
        if (score <= Best) return;
        Best = score;
        SaveLocal();
        if (!ready)
            Status = "Record saved on this device";
        else if (request == Request.None)
            Status = "Record saved locally. Cloud sync pending.";
    }

    public void Login()
    {
        if (!CanLogin) return;
        request = Request.Login;
        Status = "Waiting for sign-in...";
        GP_Player.Login();
    }

    private void SdkReady()
    {
        ready = true;
        nextAttempt = 0;
        GP_Game.GameReady();
        PlayerChanged();
    }

    private void SdkUnavailable()
    {
        Status = "Offline. Record saved on this device.";
        nextAttempt = float.PositiveInfinity;
    }

    private void PlayerChanged()
    {
        if (!ready) return;
        loggedIn = GP_Player.IsLoggedIn();
        int id = GP_Player.GetID();
        if (id == playerId) return;

        if (id > 0)
        {
            int unassigned = cacheOwner == 0 ? Best : 0;
            cacheOwner = id;
            Best = Mathf.Max(unassigned, PlayerPrefs.GetInt(CacheKey(id)));
            PlayerPrefs.SetInt(LastPlayerKey, id);
            SaveLocal();
            if (unassigned > 0)
            {
                PlayerPrefs.DeleteKey(CacheKey(0));
                PlayerPrefs.Save();
            }
        }

        playerId = id;
        cloudRecord = -1;
        request = Request.None;
        nextAttempt = 0;
        Status = id > 0 ? "Loading cloud record..." : "Record saved on this device";
    }

    private void LoginComplete()
    {
        request = Request.None;
        PlayerChanged();
        cloudRecord = -1;
        nextAttempt = 0;
        Status = "Loading cloud record...";
    }

    private void LoginError()
    {
        if (request != Request.Login) return;
        request = Request.None;
        Status = "Sign-in failed or cancelled. Try again.";
    }

    private void LoadComplete()
    {
        if (request != Request.Load) return;
        request = Request.None;
        cloudRecord = Mathf.Max(0, Mathf.RoundToInt(GP_Player.GetScore()));
        Best = Mathf.Max(Best, cloudRecord);
        SaveLocal();
        Status = Best > cloudRecord ? "Cloud sync pending" : "Cloud record up to date";
    }

    private void SaveComplete()
    {
        if (request != Request.Save) return;
        request = Request.None;
        cloudRecord = sentRecord;
        Status = Best > cloudRecord ? "Cloud sync pending" : "Cloud record saved";
    }

    private void Retry()
    {
        if (request != Request.Load && request != Request.Save) return;
        request = Request.None;
        cloudRecord = -1;
        nextAttempt = Time.unscaledTime + RetryInterval;
        Status = "Local record saved. Retrying cloud sync...";
    }

    private void SaveLocal()
    {
        PlayerPrefs.SetInt(CacheKey(cacheOwner), Best);
        PlayerPrefs.Save();
    }

    private static string CacheKey(int id) => $"reaction.best.{id}";
}


