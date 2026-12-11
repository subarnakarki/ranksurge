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

        /// <summary>
        /// Test builds are signed with the dev key in unity/Signing, so every build installs over the last
        /// one and keeps the player's save (Android refuses an update signed with a different key).
        /// A real release key can be passed with game-ci's androidKeystore* inputs instead.
        /// </summary>
        const string DevKeystore = "Signing/ranksurge-dev.keystore", DevAlias = "ranksurge-dev", DevPass = "ranksurge-dev";

        static void ApplySigning()
        {
            string store = Arg("-androidKeystoreName"), pass = Arg("-androidKeystorePass"), alias = Arg("-androidKeyaliasName"), aliasPass = Arg("-androidKeyaliasPass");
            bool custom = !string.IsNullOrEmpty(store) && File.Exists(Path.GetFullPath(store));
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(custom ? store : DevKeystore);
            PlayerSettings.Android.keystorePass = custom ? pass : DevPass;
            PlayerSettings.Android.keyaliasName = custom ? alias : DevAlias;
            PlayerSettings.Android.keyaliasPass = custom ? aliasPass : DevPass;
            Debug.Log("Ranksurge build: signing with " + (custom ? "the supplied keystore" : "the dev keystore"));
        }

        static void Build(string path, bool exitOnFail)
        {
            ProjectSetup.Apply();
            ApplySigning();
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
