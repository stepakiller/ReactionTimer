using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AndroidBuild
{
    public static void Build()
    {
        const string path = "Assets/Reaction.unity";
        if (!System.IO.File.Exists(path))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.13f, 0.15f);
            new GameObject("Reaction Timer").AddComponent<ReactionTimer>();
            EditorSceneManager.SaveScene(scene, path);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        PlayerSettings.productName = "Reaction Timer";
        PlayerSettings.companyName = "stepakiller";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.stepakiller.reactiontimer");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
        AssetDatabase.SaveAssets();
        BuildOptions options = Environment.GetEnvironmentVariable("REACTION_DEVELOPMENT") == "1"
            ? BuildOptions.Development
            : BuildOptions.None;
        var report = BuildPipeline.BuildPlayer(new[] {path}, Environment.GetEnvironmentVariable("REACTION_APK"), BuildTarget.Android, options);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
    }
}
