using UnityEngine;

[RequireComponent(typeof(AdService))]
public class ReactionTimer : MonoBehaviour
{
    private enum Phase { Menu, Waiting, Ready, Results }
    private Phase phase;
    private AdService ads;
    private float deadline;
    private float signalAt;
    private int hits;
    private int lastMs;
    private bool usedBonus;
    private bool tooSoon;
    private GUIStyle label;
    private GUIStyle button;

    private void Awake() => ads = GetComponent<AdService>();

    private void StartRound(float seconds)
    {
        deadline = Time.unscaledTime + seconds;
        ads.SetBanner(false);
        WaitForSignal();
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
            GUI.Label(new Rect(0, 140, 380, 80), phase == Phase.Menu ? "Tap when the button turns green." : $"Round over\nHits: {hits}", label);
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
                    ads.ShowReward(() => { usedBonus = true; StartRound(10); });
            }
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
            }
            else tooSoon = true;
            WaitForSignal();
        }
        GUI.backgroundColor = Color.white;
        GUI.Label(new Rect(0, 350, 380, 44), tooSoon ? "Too early" : lastMs > 0 ? $"{lastMs} ms" : "", label);
    }
}
