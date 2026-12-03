using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class WebBuild
{
    [MenuItem("Build/Reaction Timer WebGL")]
    public static void Build()
    {
        string destination = Environment.GetEnvironmentVariable("REACTION_WEBGL") ?? "Builds/WebGL";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.template = "APPLICATION:Default";
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

        var report = BuildPipeline.BuildPlayer(
            new[] { "Assets/Reaction.unity" }, destination, BuildTarget.WebGL, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"WebGL build {report.summary.result}");
    }
}
