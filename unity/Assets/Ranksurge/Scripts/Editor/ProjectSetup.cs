using System.IO;
using Ranksurge.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ranksurge.EditorTools
{
    /// <summary>
    /// Everything the project needs that isn't plain code: the URP asset, the bloom profile, player settings,
    /// the boot scene and build settings. Runs once automatically when the project opens, from the
    /// Ranksurge menu, and before every CI build, so the repo only has to carry scripts and art.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string SettingsDir = "Assets/Ranksurge/Settings";
        const string PipelinePath = SettingsDir + "/Ranksurge-URP.asset";
        const string RendererPath = SettingsDir + "/Ranksurge-Renderer.asset";
        const string PostFxPath = "Assets/Resources/PostFx.asset";
        public const string ScenePath = "Assets/Ranksurge/Scenes/Main.unity";
        public const string AppId = "com.ranksurge.game";

        static ProjectSetup()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(ScenePath) || GraphicsSettings.defaultRenderPipeline == null || HunterModelSetup.NeedsSetup || MonsterModelSetup.NeedsSetup || WeaponPropSetup.NeedsSetup) Apply();
            };
        }

        [MenuItem("Ranksurge/Set Up Project")]
        public static void Apply()
        {
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Directory.CreateDirectory("Assets/Resources");

            AssignPipeline();

            PostFxProfile();
            HunterModelSetup.Apply();
            MonsterModelSetup.Apply();
            WeaponPropSetup.Apply();
            Player();
            Scene();
            AssetDatabase.SaveAssets();
            Debug.Log("Ranksurge: project set up (URP, bloom profile, portrait Android settings, Main scene).");
        }

        /// <summary>
        /// Creates the URP pipeline asset if needed and assigns it as the default render pipeline
        /// (and for every quality level). Split out of Apply so the capture prebuild can switch the
        /// pipeline on without Apply's scene/player-settings work: a session with no pipeline
        /// assigned renders Built-in, where every URP material — the weapon props' Lit above all —
        /// falls back to the magenta error shader while the pipeline-agnostic Ranksurge shaders
        /// render fine (plans/2026-12-15-prop-shader-fix.md).
        /// </summary>
        public static void AssignPipeline()
        {
            Directory.CreateDirectory(SettingsDir);
            var pipeline = Pipeline();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        static UniversalRenderPipelineAsset Pipeline()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (existing != null) return existing;
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            // Older URP versions need the post-processing resources set on the renderer; newer ones find them alone.
            var ppdField = typeof(UniversalRendererData).GetField("postProcessData");
            var ppd = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            if (ppdField != null && ppd != null && ppdField.GetValue(renderer) == null && ppdField.FieldType.IsInstanceOfType(ppd)) ppdField.SetValue(renderer, ppd);
            AssetDatabase.CreateAsset(renderer, RendererPath);
            var asset = UniversalRenderPipelineAsset.Create(renderer);
            asset.supportsHDR = true;
            asset.msaaSampleCount = 1;
            asset.renderScale = 1f;
            AssetDatabase.CreateAsset(asset, PipelinePath);
            return asset;
        }

        static void PostFxProfile()
        {
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxPath) != null) return;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PostFxPath);
            PostFx.Configure(profile);
            foreach (var c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
        }

        static void Player()
        {
            PlayerSettings.companyName = "Ranksurge";
            PlayerSettings.productName = "Ranksurge";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(14, 16, 40, 255);
            Icons();
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1") PlayerSettings.bundleVersion = "0.2.0";
            EditorUserBuildSettings.buildAppBundle = false;
        }

        const string IconDir = "Assets/Ranksurge/Icon";

        /// <summary>
        /// The app icon: Kai at S rank in a gold medallion (tools/icons/make_app_icon.py). Android gets the adaptive
        /// background and medallion layers, plus round and square icons for older launchers.
        /// </summary>
        static void Icons()
        {
            var full = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "/app-icon.png");
            if (full == null) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Application);
#if UNITY_ANDROID
            var back = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "/app-icon-back.png");
            var fore = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "/app-icon-fore.png");
            if (back != null && fore != null)
            {
                var adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
                foreach (var icon in adaptive) icon.SetTextures(back, fore);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptive);
            }
            // Launchers without adaptive icons: a round one (app-icon-round, already circle-cut) and the square legacy one.
            var round = AssetDatabase.LoadAssetAtPath<Texture2D>(IconDir + "/app-icon-round.png");
            if (round != null) SetSingle(UnityEditor.Android.AndroidPlatformIconKind.Round, round);
            SetSingle(UnityEditor.Android.AndroidPlatformIconKind.Legacy, full);
#endif
        }

#if UNITY_ANDROID
        static void SetSingle(PlatformIconKind kind, Texture2D tex)
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var icon in icons) icon.SetTexture(tex);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
#endif

        static void Scene()
        {
            if (!File.Exists(ScenePath))
            {
                // The game builds itself from code (App boots after the scene loads), so the scene stays empty.
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }

    /// <summary>Painted art loads at full quality without mipmaps; the game scales it in code.</summary>
    public sealed class ArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.mipmapEnabled = false;
            t.alphaIsTransparency = true;
            t.npotScale = TextureImporterNPOTScale.None;
            t.wrapMode = TextureWrapMode.Clamp;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (assetPath.StartsWith("Assets/Resources/Art/Maps/") || assetPath.StartsWith("Assets/Resources/Art/Backdrops/"))
            {
                // Full-screen paintings (2026-12-14 maps plan): sprites, capped at 2048, ASTC 6x6 on phones.
                t.textureType = TextureImporterType.Sprite;
                t.spriteImportMode = SpriteImportMode.Single;
                t.spritePixelsPerUnit = 100;
                t.alphaIsTransparency = false;
                t.textureCompression = TextureImporterCompression.Compressed;
                var android = t.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 2048;
                android.format = TextureImporterFormat.ASTC_6x6;
                android.textureCompression = TextureImporterCompression.Compressed;
                t.SetPlatformTextureSettings(android);
            }
        }

        public override uint GetVersion() => 2;
    }
}
