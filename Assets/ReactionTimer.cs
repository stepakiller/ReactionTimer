using UnityEngine;

[RequireComponent(typeof(AdService))]
public class ReactionTimer : MonoBehaviour
{
    private enum Phase { Menu, Waiting, Ready, Results }
    private Phase phase;
    private AdService ads;
    private ReactionAnalytics analytics;
    private string level;
    private int hitsAtStart;
    private int gold;
    private float deadline;
    private float signalAt;
    private int hits;
    private int lastMs;
    private bool usedBonus;
    private bool tooSoon;
    private GUIStyle label;
    private GUIStyle button;

    private void Awake()
    {
        ads = GetComponent<AdService>();
        analytics = gameObject.AddComponent<ReactionAnalytics>();
    }

    private void StartRound(float seconds)
    {
        level = usedBonus ? "bonus_round" : "timed_round";
        hitsAtStart = hits;
        analytics.StartRound(level);
        deadline = Time.unscaledTime + seconds;
        ads.SetBanner(false);
        WaitForSignal();
    }

    private void StartBonus()
    {
        usedBonus = true;
        StartRound(10);
    }

    private void WaitForSignal()
    {
        phase = Phase.Waiting;
        signalAt = Time.unscaledTime + Random.Range(0.7f, 2.2f);
    }

    private void Update()
    {
        if (phase != Phase.Waiting && phase != Phase.Ready) return;
        if (Time.unscaledTime >= deadline)
        {
            phase = Phase.Results;
            int roundHits = hits - hitsAtStart;
            bool cleared = roundHits >= (usedBonus ? 1 : 3);
            analytics.FinishRound(level, cleared, roundHits);
            if (cleared && !usedBonus)
            {
                gold++;
                analytics.Gold(true);
            }
            ads.SetBanner(true);
        }
        else if (phase == Phase.Waiting && Time.unscaledTime >= signalAt)
        {
            phase = Phase.Ready;
            signalAt = Time.unscaledTime;
            tooSoon = false;
        }
    }

    private void OnGUI()
    {
        label ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 23 };
        button ??= new GUIStyle(GUI.skin.button) { fontSize = 23 };
        float scale = Mathf.Min(Screen.width / 380f, Screen.height / 540f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 380 * scale) / 2, (Screen.height - 540 * scale) / 2), Quaternion.identity, Vector3.one * scale);
        GUI.Label(new Rect(0, 60, 380, 50), "Reaction Timer", label);
        if (phase == Phase.Menu || phase == Phase.Results)
        {
            GUI.Label(new Rect(0, 140, 380, 80), phase == Phase.Menu ? "Tap on green. Get 3 hits to earn gold." : $"Round over\nHits: {hits}", label);
            GUI.Label(new Rect(0, 211, 380, 28), $"Gold: {gold}", label);
            GUI.enabled = !ads.ShowingReward;
            if (GUI.Button(new Rect(40, 240, 300, 58), "Start round", button))
            {
                hits = lastMs = 0;
                usedBonus = tooSoon = false;
                StartRound(20);
            }
            if (phase == Phase.Results && !usedBonus)
            {
                GUI.enabled = ads.RewardReady;
                if (GUI.Button(new Rect(40, 316, 300, 58), "Watch ad for 10 more seconds", button))
                    ads.ShowReward(StartBonus);

                GUI.enabled = gold > 0 && !ads.ShowingReward;
                if (GUI.Button(new Rect(40, 382, 300, 58), "Spend 1 gold for 10 seconds", button))
                {
                    gold--;
                    analytics.Gold(false);
                    StartBonus();
                }
            }
            GUI.enabled = !ads.ShowingReward;
            if (Debug.isDebugBuild && GUI.Button(new Rect(95, 446, 190, 43), "Send test error", button))
                analytics.TestError();
            GUI.enabled = true;
            return;
        }
        GUI.Label(new Rect(0, 145, 380, 42), $"Hits: {hits}     Time: {Mathf.CeilToInt(deadline - Time.unscaledTime)}", label);
        GUI.backgroundColor = phase == Phase.Ready ? Color.green : Color.white;
        if (GUI.Button(new Rect(40, 230, 300, 100), phase == Phase.Ready ? "Tap!" : "Wait...", button))
        {
            if (phase == Phase.Ready)
            {
                hits++;
                lastMs = Mathf.RoundToInt((Time.unscaledTime - signalAt) * 1000);
                analytics.Tap(lastMs);
            }
            else
            {
                tooSoon = true;
                analytics.FalseStart();
            }
            WaitForSignal();
        }
        GUI.backgroundColor = Color.white;
        GUI.Label(new Rect(0, 350, 380, 44), tooSoon ? "Too early" : lastMs > 0 ? $"{lastMs} ms" : "", label);
    }
}
