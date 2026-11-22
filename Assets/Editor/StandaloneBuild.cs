using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RhythmWitchClone.EditorTools
{
    public static class StandaloneBuild
    {
        public static void Linux()
        {
            var scenes = new[] { "Assets/Scenes/MainMenu.unity" }
                .Concat(EditorBuildSettings.scenes.Where(s => s.enabled && s.path != "Assets/Scenes/Menü.unity" && s.path != "Assets/Scenes/MainMenu.unity").Select(s => s.path)).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "/tmp/RhythmancyStandalone/Rhythmancy.x86_64",
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None
            });
            Debug.Log($"Standalone build: {report.summary.result}, {report.summary.totalErrors} errors");
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Linux build failed");
        }
    }
}
