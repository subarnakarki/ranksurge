// Headless build entry point for CI (game-ci/unity-builder buildMethod: BuildScript.BuildAndroid).
// Creates the materials and the one empty scene from code, so no hand-edited scene files are needed.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Bench.unity";

    [MenuItem("Ranksurge/Build Android APK")]
    public static void BuildAndroid()
    {
        Prepare();
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.optimizedFramePacing = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.playranksurge.unitytest");
        EditorUserBuildSettings.buildAppBundle = false;

        var path = Arg("-customBuildPath") ?? "Builds/Android/ranksurge-unity.apk";
        if (!path.EndsWith(".apk")) path += ".apk";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = path,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        });
        Debug.Log($"[build] {report.summary.result} {report.summary.totalSize} bytes -> {path}");
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }

    static void Prepare()
    {
        Directory.CreateDirectory("Assets/Resources/Mats");
        MakeMat("Assets/Resources/Mats/Alpha.mat", "Sprites/Default");
        MakeMat("Assets/Resources/Mats/Additive.mat", "Mobile/Particles/Additive", "Legacy Shaders/Particles/Additive");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera").AddComponent<Camera>();
        cam.tag = "MainCamera";
        new GameObject("Bench").AddComponent<Ranksurge.Bench.BenchGame>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        PlayerSettings.companyName = "Ranksurge";
        PlayerSettings.productName = "Ranksurge Unity Test";
        PlayerSettings.bundleVersion = "0.1.0";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.enableFrameTimingStats = true;
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.colorSpace = ColorSpace.Gamma;
    }

    static void MakeMat(string path, params string[] shaders)
    {
        if (File.Exists(path)) return;
        Shader shader = null;
        foreach (var s in shaders) { shader = Shader.Find(s); if (shader != null) break; }
        if (shader == null) throw new Exception("No shader found for " + path);
        AssetDatabase.CreateAsset(new Material(shader), path);
    }

    static string Arg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
        return null;
    }
}
