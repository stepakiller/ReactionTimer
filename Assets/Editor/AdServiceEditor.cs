using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(AdService))]
public class AdServiceEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (!Application.isPlaying) return;

        var ads = (AdService)target;
        if (GUILayout.Button("Show banner")) ads.SetBanner(true);
        if (GUILayout.Button("Hide banner")) ads.SetBanner(false);
        using (new EditorGUI.DisabledScope(!ads.RewardReady))
        {
            if (GUILayout.Button("Test rewarded ad"))
                ads.ShowReward(() => Debug.Log("Rewarded ad completed."));
        }
    }
}
