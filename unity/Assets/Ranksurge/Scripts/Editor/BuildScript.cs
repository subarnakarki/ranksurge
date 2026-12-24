using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Ranksurge.EditorTools
{
    /// <summary>Command-line builds. CI calls BuildAndroid through game-ci with -customBuildPath.</summary>
    public static class BuildScript
    {
        [MenuItem("Ranksurge/Build Android APK")]
        public static void BuildAndroidMenu() => Build(Path.Combine("Builds", "Android", "Ranksurge.apk"), false);

        [MenuItem("Ranksurge/Build Android App Bundle (store)")]
        public static void BuildBundleMenu() => Build(Path.Combine("Builds", "Android", "Ranksurge.aab"), false);

        /// <summary>
        /// CI entry point for both builds. A path ending in .aab (game-ci's androidAppBundle export) makes the
        /// Google Play app bundle; anything else makes the installable APK. Both take the version code CI passes.
        /// </summary>
        public static void BuildAndroid()
        {
            string path = Arg("-customBuildPath") ?? Path.Combine("Builds", "Android", "Ranksurge.apk");
            if (int.TryParse(Arg("-androidVersionCode"), out int code) && code > 0) PlayerSettings.Android.bundleVersionCode = code;
            // game-ci passes the target as -androidTargetSdkVersion but only applies it in its own build
            // method, so a custom one has to set it; without this Unity picks its newest level by itself.
            if (Enum.TryParse(Arg("-androidTargetSdkVersion"), out AndroidSdkVersions target))
                PlayerSettings.Android.targetSdkVersion = target;
            Build(path, true);
        }

        public static bool IsBundle(string path) => path.EndsWith(".aab", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Signing keys never live in this repo: it is public, and the old committed dev
        /// keystore (with its password in this file) is compromised forever and must never
        /// sign a release. CI passes the rotated dev key through game-ci's androidKeystore*
        /// inputs, sourced from repository secrets (ANDROID_KEYSTORE_BASE64,
        /// ANDROID_KEYSTORE_PASS, ANDROID_KEYALIAS_NAME, ANDROID_KEYALIAS_PASS), so CI
        /// builds keep installing over each other. A local build can use a gitignored
        /// Signing/ranksurge-dev.keystore plus the RS_DEV_KEYSTORE_PASS environment
        /// variable; with neither, Unity's debug key signs and the APK may need a
        /// reinstall instead of an upgrade. A real release key uses the same CI inputs
        /// with its own secrets, never this dev key: the store job signs the app bundle with the
        /// Play upload key from PLAY_UPLOAD_KEYSTORE_BASE64, PLAY_UPLOAD_KEYSTORE_PASS,
        /// PLAY_UPLOAD_KEYALIAS_NAME and PLAY_UPLOAD_KEYALIAS_PASS.
        /// </summary>
        const string LocalDevKeystore = "Signing/ranksurge-dev.keystore", LocalDevAlias = "ranksurge-dev";

        static void ApplySigning()
        {
            string store = Arg("-androidKeystoreName"), pass = Arg("-androidKeystorePass"), alias = Arg("-androidKeyaliasName"), aliasPass = Arg("-androidKeyaliasPass");
            if (!string.IsNullOrEmpty(store) && File.Exists(Path.GetFullPath(store)))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(store);
                PlayerSettings.Android.keystorePass = pass;
                PlayerSettings.Android.keyaliasName = alias;
                PlayerSettings.Android.keyaliasPass = aliasPass;
                Debug.Log("Ranksurge build: signing with the supplied keystore");
                return;
            }
            string localPass = Environment.GetEnvironmentVariable("RS_DEV_KEYSTORE_PASS");
            if (File.Exists(Path.GetFullPath(LocalDevKeystore)) && !string.IsNullOrEmpty(localPass))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = Path.GetFullPath(LocalDevKeystore);
                PlayerSettings.Android.keystorePass = localPass;
                PlayerSettings.Android.keyaliasName = LocalDevAlias;
                PlayerSettings.Android.keyaliasPass = localPass;
                Debug.Log("Ranksurge build: signing with the local gitignored dev keystore");
                return;
            }
            // On GitHub a missing key is a fault: testers could not update over a build with the debug key.
            if (!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("GITHUB_SHA")))
                throw new BuildFailedException("Ranksurge build: the signing key is missing. Check the ANDROID_KEYSTORE_* or PLAY_UPLOAD_* secrets.");
            PlayerSettings.Android.useCustomKeystore = false;
            Debug.LogWarning("Ranksurge build: no signing key supplied, using Unity's debug key; this APK may need a reinstall instead of an upgrade");
        }

        static void Build(string path, bool exitOnFail)
        {
            ProjectSetup.Apply();
            ApplySigning();
            WriteBuildInfo();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            bool bundle = IsBundle(path);
            EditorUserBuildSettings.buildAppBundle = bundle;
            // Play Asset Delivery is not used yet; the whole game ships in the base module.
            if (bundle) PlayerSettings.Android.splitApplicationBinary = false;
            KeepSymbols(bundle);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"Ranksurge build ({(bundle ? "app bundle" : "APK")}, version code {PlayerSettings.Android.bundleVersionCode}): {s.result}, {s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} errors, at {path}");
            if (s.result != BuildResult.Succeeded && exitOnFail) EditorApplication.Exit(1);
        }

        /// <summary>
        /// Writes a symbols .zip next to the build, so a crash inside the engine or the compiled game can be read later. The
        /// app bundle carries them too, which lets Play Console show readable crashes by itself.
        /// </summary>
        static void KeepSymbols(bool bundle)
        {
#if UNITY_ANDROID
            UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
            UnityEditor.Android.UserBuildSettings.DebugSymbols.format = bundle
                ? Unity.Android.Types.DebugSymbolFormat.Zip | Unity.Android.Types.DebugSymbolFormat.IncludeInBundle
                : Unity.Android.Types.DebugSymbolFormat.Zip;
#endif
        }

        /// <summary>Gitignored Resources text the About section shows, so a phone's installed build can be identified.</summary>
        public const string BuildInfoPath = "Assets/Ranksurge/Resources/BuildInfo.txt";

        /// <summary>
        /// Writes "Build N, made yyyy-MM-dd HH:mm UTC, commit abc1234" for Settings to show. The version code is the
        /// CI run number, so it goes up with every build; the commit comes from GITHUB_SHA when CI provides it.
        /// </summary>
        static void WriteBuildInfo()
        {
            string sha = Environment.GetEnvironmentVariable("GITHUB_SHA");
            string text = $"Build {PlayerSettings.Android.bundleVersionCode}, made {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC" +
                (string.IsNullOrEmpty(sha) ? "" : $", commit {sha.Substring(0, Math.Min(7, sha.Length))}");
            Directory.CreateDirectory(Path.GetDirectoryName(BuildInfoPath));
            File.WriteAllText(BuildInfoPath, text);
            AssetDatabase.ImportAsset(BuildInfoPath, ImportAssetOptions.ForceUpdate);
            Debug.Log($"Ranksurge build info: {text}");
        }

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
            return null;
        }
    }
}
