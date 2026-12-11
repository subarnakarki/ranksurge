using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ranksurge.EditorTools
{
    /// <summary>Command-line builds. CI calls BuildAndroid through game-ci with -customBuildPath.</summary>
    public static class BuildScript
    {
        [MenuItem("Ranksurge/Build Android APK")]
        public static void BuildAndroidMenu() => Build(Path.Combine("Builds", "Android", "Ranksurge.apk"), false);

        public static void BuildAndroid()
        {
            string path = Arg("-customBuildPath") ?? Path.Combine("Builds", "Android", "Ranksurge.apk");
            if (int.TryParse(Arg("-androidVersionCode"), out int code) && code > 0) PlayerSettings.Android.bundleVersionCode = code;
            Build(path, true);
        }

        static void Build(string path, bool exitOnFail)
        {
            ProjectSetup.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"Ranksurge build: {s.result}, {s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} errors, at {path}");
            if (s.result != BuildResult.Succeeded && exitOnFail) EditorApplication.Exit(1);
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
