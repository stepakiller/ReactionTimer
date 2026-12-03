using GameAnalyticsSDK;
using UnityEngine;

public sealed class ReactionAnalytics : MonoBehaviour
{
    private bool ready;

    private void Start()
    {
        var settings = GameAnalytics.SettingsGA;
        if (settings == null)
        {
            Debug.LogWarning("GameAnalytics settings are missing.");
            return;
        }

        int platform = settings.Platforms.IndexOf(Application.platform);
        if (!Application.isEditor && (platform < 0 ||
            string.IsNullOrEmpty(settings.GetGameKey(platform)) ||
            string.IsNullOrEmpty(settings.GetSecretKey(platform))))
        {
            Debug.LogWarning("Configure GameAnalytics keys for this platform.");
            return;
        }

        settings.InfoLogEditor = true;
        if (!settings.ResourceCurrencies.Contains("Gold"))
            settings.ResourceCurrencies.Add("Gold");
        if (!settings.ResourceItemTypes.Contains("Bonus"))
            settings.ResourceItemTypes.Add("Bonus");

        if (!GameAnalytics.Initialized)
        {
            new GameObject("GameAnalytics").AddComponent<GameAnalytics>();
            GameAnalytics.Initialize();
        }
        ready = true;
    }

    public void StartRound(string level)
    {
        if (ready) GameAnalytics.NewProgressionEvent(GAProgressionStatus.Start, level);
    }

    public void FinishRound(string level, bool cleared, int hits)
    {
        if (!ready) return;
        var result = cleared ? GAProgressionStatus.Complete : GAProgressionStatus.Fail;
        GameAnalytics.NewProgressionEvent(result, level, hits);
    }

    public void Tap(int milliseconds)
    {
        if (ready) GameAnalytics.NewDesignEvent("tap:hit", milliseconds);
    }

    public void FalseStart()
    {
        if (ready) GameAnalytics.NewDesignEvent("tap:early");
    }

    public void Gold(bool earned)
    {
        if (!ready) return;
        var flow = earned ? GAResourceFlowType.Source : GAResourceFlowType.Sink;
        GameAnalytics.NewResourceEvent(flow, "Gold", 1, "Bonus", earned ? "round_clear" : "extra_time");
    }

    public void TestError()
    {
        if (ready) GameAnalytics.NewErrorEvent(GAErrorSeverity.Warning, "Manual analytics test");
    }
}
