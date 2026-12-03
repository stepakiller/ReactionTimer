using System;
using UnityEngine;
using UnityEngine.Advertisements;

public sealed class AdService : MonoBehaviour, IUnityAdsInitializationListener, IUnityAdsLoadListener, IUnityAdsShowListener
{
    [Serializable]
    private class Placements
    {
        public string gameId;
        public string banner;
        public string rewarded;
    }

    [SerializeField] private Placements android = new Placements { banner = "BP_Banner_Android", rewarded = "BP_Rewarded_Android" };
    [SerializeField] private Placements ios = new Placements { banner = "BP_Banner_iOS", rewarded = "Rewarded_iOS" };

    private Placements ids;
    private bool bannerWanted = true;
    private bool bannerLoaded;
    private bool showing;
    private Action reward;

    public bool RewardReady { get; private set; }
    public bool ShowingReward => showing;

    private void Start()
    {
#if UNITY_IOS
        ids = ios;
#elif UNITY_ANDROID || UNITY_EDITOR
        ids = android;
#else
        return;
#endif
        if (string.IsNullOrWhiteSpace(ids.gameId))
        {
            Debug.LogWarning("Set the Unity Ads Game ID for this platform.");
            return;
        }
        Advertisement.Initialize(ids.gameId, true, this);
    }

    public void OnInitializationComplete()
    {
        Advertisement.Banner.SetPosition(BannerPosition.BOTTOM_CENTER);
        LoadBanner();
        LoadReward();
    }

    private void LoadBanner()
    {
        RunBannerAction(() => Advertisement.Banner.Load(ids.banner, new BannerLoadOptions
        {
            loadCallback = () => { bannerLoaded = true; SetBanner(bannerWanted); },
            errorCallback = message => { Debug.LogWarning(message); Invoke(nameof(LoadBanner), 15f); }
        }));
    }

    public void SetBanner(bool visible)
    {
        bannerWanted = visible;
        if (!bannerLoaded) return;
        if (visible && !showing) RunBannerAction(() => Advertisement.Banner.Show(ids.banner));
        else RunBannerAction(() => Advertisement.Banner.Hide(false));
    }

    private static void RunBannerAction(Action action)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        UnityEngine.Android.AndroidApplication.InvokeOnUIThread(action);
#else
        action();
#endif
    }

    private void LoadReward() => Advertisement.Load(ids.rewarded, this);

    public void ShowReward(Action onCompleted)
    {
        if (!RewardReady || showing) return;
        reward = onCompleted;
        RewardReady = false;
        showing = true;
        SetBanner(bannerWanted);
        Advertisement.Show(ids.rewarded, this);
    }

    public void OnUnityAdsAdLoaded(string id) { if (id == ids.rewarded) RewardReady = true; }

    public void OnUnityAdsFailedToLoad(string id, UnityAdsLoadError error, string message)
    {
        Debug.LogWarning(message);
        if (id == ids.rewarded) Invoke(nameof(LoadReward), 15f);
    }

    public void OnUnityAdsShowComplete(string id, UnityAdsShowCompletionState state)
    {
        if (id == ids.rewarded) FinishReward(state == UnityAdsShowCompletionState.COMPLETED);
    }

    public void OnUnityAdsShowFailure(string id, UnityAdsShowError error, string message)
    {
        Debug.LogWarning(message);
        if (id == ids.rewarded) FinishReward(false);
    }

    private void FinishReward(bool completed)
    {
        if (!showing) return;
        showing = false;
        Action callback = reward;
        reward = null;
        if (completed) callback?.Invoke();
        SetBanner(bannerWanted);
        LoadReward();
    }

    public void OnInitializationFailed(UnityAdsInitializationError error, string message) => Debug.LogWarning(message);
    public void OnUnityAdsShowStart(string id) { }
    public void OnUnityAdsShowClick(string id) { }
}

