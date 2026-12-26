using System.IO;
using Ranksurge.Core;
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
    /// Ranksurge menu, and before every CI build, so the repo does not carry the generated models.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string SettingsDir = "Assets/Ranksurge/Settings";
        const string PipelinePath = SettingsDir + "/Ranksurge-URP.asset";
        const string RendererPath = SettingsDir + "/Ranksurge-Renderer.asset";
        const string CapturePipelinePath = SettingsDir + "/Ranksurge-Capture-URP.asset";
        const string CaptureRendererPath = SettingsDir + "/Ranksurge-Capture-Renderer.asset";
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
            Assets();
            Player();
            Scene();
            AssetDatabase.SaveAssets();
            Debug.Log("Ranksurge: project set up (URP, bloom profile, portrait Android settings, Main scene).");
        }

        /// <summary>
        /// The half that only makes and assigns assets: pipeline, bloom profile, models and weapons. It never touches the
        /// open scene, so a test's setup may call it. Scene() replaces the open scene, and in a capture run that threw away
        /// the test runner's own scene, so the test never started (plans/2026-12-23-code-build-review.md, finding 1).
        /// </summary>
        public static void Assets()
        {
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory("Assets/Resources");
            PlayerSettings.colorSpace = ColorSpace.Linear;

            var pipeline = Pipeline();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
                // Every level skins with 4 bones per vertex, like the player (App.Awake), so
                // editor tests and captures see the same deformation the device does
                // (plans/2026-12-20-eira-odette-rerig.md).
                QualitySettings.skinWeights = SkinWeights.FourBones;
            }
            QualitySettings.SetQualityLevel(current, false);

            PostFxProfile();
            HunterModelSetup.Apply();
            MonsterModelSetup.Apply();
            WeaponPropSetup.Apply();
            AssetDatabase.SaveAssets();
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

        /// <summary>
        /// Capture sessions (the CI playmode tests) render on the headless llvmpipe rasterizer, where the
        /// production URP asset — shadow maps, HDR, camera depth/opaque textures, the bloom post chain —
        /// costs &gt;= 5 s/frame (measured on PR #159's runs: Boot()'s 600-frame wait alone exceeded
        /// 54 min), so a full capture battery cannot finish. The capture pipeline is the same pipeline
        /// family — URP, so the props' URP Lit materials render with their real materials instead of the
        /// magenta error shader (plans/2026-12-15-prop-shader-fix.md) — with the expensive passes
        /// stripped: no shadow maps, no HDR, no camera textures, and no post-processing data on the
        /// renderer (no bloom). Fidelity trade-off, recorded in plans/2026-12-15-qa-fix-all.md: captures
        /// prove identity, geometry, placement, scale and material/base colour; they do not prove
        /// production lighting, shadows or bloom. Builds and the editor keep the production pipeline —
        /// only CaptureSetup calls this.
        /// </summary>
        public static void UseCapturePipeline()
        {
            var pipeline = CapturePipeline();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
            Debug.Log("Ranksurge: capture pipeline assigned (URP, reduced cost: no shadows/HDR/post).");
        }

        static void SetBool(SerializedObject so, string property, bool value)
        {
            var p = so.FindProperty(property);
            if (p != null) p.boolValue = value;
        }

        static UniversalRenderPipelineAsset CapturePipeline()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(CapturePipelinePath);
            if (existing != null) return existing;
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            // Deliberately no postProcessData on the capture renderer: no post chain runs.
            AssetDatabase.CreateAsset(renderer, CaptureRendererPath);
            var asset = UniversalRenderPipelineAsset.Create(renderer);
            asset.supportsHDR = false;
            asset.msaaSampleCount = 1;
            asset.renderScale = 1f;
            asset.shadowDistance = 0f;
            asset.supportsCameraDepthTexture = false;
            asset.supportsCameraOpaqueTexture = false;
            // The shadow toggles are read-only properties in this URP version; their
            // serialized backing fields are the writable path.
            var so = new SerializedObject(asset);
            SetBool(so, "m_MainLightShadowsSupported", false);
            SetBool(so, "m_AdditionalLightShadowsSupported", false);
            SetBool(so, "m_SoftShadowsSupported", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, CapturePipelinePath);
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
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            // CPU and GPU times for the hidden performance readout (PerfReadout).
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(14, 16, 40, 255);
            Icons();
            // Always set: a fresh project starts at "1.0", so setting it only when empty never applied.
            PlayerSettings.bundleVersion = GameVersion.Name;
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
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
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
            if (assetPath.StartsWith("Assets/Resources/Models/Hometown/"))
            {
                // The Lantern Plaza's baked atlases and its painted sky ring (plans/2026-12-17-lantern-plaza-3d.md):
                // seen at every distance, so mipmapped; atlases clamp at their edges, the sky wraps round.
                var p = (TextureImporter)assetImporter;
                p.textureType = TextureImporterType.Default;
                p.mipmapEnabled = true;
                p.alphaIsTransparency = false;
                p.npotScale = TextureImporterNPOTScale.None;
                p.wrapModeU = assetPath.EndsWith("plaza-sky.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                p.wrapModeV = TextureWrapMode.Clamp;
                p.filterMode = FilterMode.Trilinear;
                // The sky ring is a 4096 px panorama round the whole horizon: halved, the skyline goes soft.
                int max = assetPath.EndsWith("plaza-sky.png") ? 4096 : 2048;
                p.maxTextureSize = max;
                p.textureCompression = TextureImporterCompression.CompressedHQ;
                var droid = p.GetPlatformTextureSettings("Android");
                droid.overridden = true;
                droid.maxTextureSize = max;
                droid.format = TextureImporterFormat.ASTC_6x6;
                droid.textureCompression = TextureImporterCompression.Compressed;
                p.SetPlatformTextureSettings(droid);
                return;
            }
            if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
            var t = (TextureImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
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
            else if (name.EndsWith("-cutin") || name == "loading-banner" || name.StartsWith("monster-") || name.EndsWith("-boss"))
                // Their sides are not multiples of 4, so without this they ship uncompressed, 111 MB of it
                // (plans/2026-12-23-build-size-review.md). 4x4 blocks, because the round portraits enlarge the face.
                AndroidTexture(t, 2048, TextureImporterFormat.ASTC_4x4);
        }

        /// <summary>Sets a texture's size and block format on Android. Shared by the model importers.</summary>
        public static void AndroidTexture(TextureImporter t, int size, TextureImporterFormat format)
        {
            var android = t.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = size;
            android.format = format;
            android.textureCompression = TextureImporterCompression.Compressed;
            t.SetPlatformTextureSettings(android);
        }

        // Raise this whenever the settings above change, or a cached Library keeps the old import.
        // 4: ASTC 4x4 for cut-ins, the loading banner and the monster and boss paintings.
        public override uint GetVersion() => 4;
    }
}
