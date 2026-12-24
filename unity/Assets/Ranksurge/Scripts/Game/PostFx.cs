using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ranksurge.Game
{
    /// <summary>
    /// Bloom, vignette and tone mapping through a global URP volume. The profile is loaded from
    /// Resources/PostFx (created by Ranksurge > Set Up Project so the shaders are kept in builds);
    /// without it a profile is built at runtime.
    /// </summary>
    public static class PostFx
    {
        public static Bloom Bloom { get; private set; }
        /// <summary>Bloom when nothing is pulsing.</summary>
        public const float RestBloom = 1.35f;

        public static void Setup(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.None;

            var go = new GameObject("PostFx");
            Object.DontDestroyOnLoad(go);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;

            var asset = Resources.Load<VolumeProfile>("PostFx");
            var profile = asset != null ? Object.Instantiate(asset) : ScriptableObject.CreateInstance<VolumeProfile>();
            Configure(profile);
            vol.sharedProfile = profile;
        }

        /// <summary>Shared with the editor setup so the saved profile and the runtime one match.</summary>
        public static void Configure(VolumeProfile profile)
        {
            if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(RestBloom);
            bloom.scatter.Override(0.72f);
            bloom.highQualityFiltering.Override(false);
            Bloom = bloom;

            if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.3f);
            vig.smoothness.Override(0.45f);

            if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            if (!profile.TryGet(out ColorAdjustments color)) color = profile.Add<ColorAdjustments>(true);
            color.saturation.Override(RestSaturation);
            color.contrast.Override(RestContrast);
            _color = color;
        }

        /// <summary>Briefly pushes bloom up for ultimates and big hits.</summary>
        public static System.Collections.IEnumerator Pulse(float extra, float duration)
        {
            if (Bloom == null || FeelSettings.ReduceFlashing) yield break;
            yield return Tween.Value(duration, k => { if (Bloom != null) Bloom.intensity.value = RestBloom + extra * (1 - k); }, Ease.OutQuad);
        }

        /// <summary>Back to resting bloom and colour, when a screen change stops a pulse or leaves a battle.</summary>
        public static void Reset()
        {
            if (Bloom != null) Bloom.intensity.value = RestBloom;
            Mood(-1);
        }

        /// <summary>
        /// Caps the 3D view on very sharp phones (ScreenLayout.RenderScale). The interface is drawn over it at full
        /// sharpness. Not in the editor, where it would change the pipeline asset on disk.
        /// </summary>
        public static void FitSharpness(int width, int height)
        {
#if !UNITY_EDITOR
            var urp = UniversalRenderPipeline.asset;
            if (urp != null) urp.renderScale = Ranksurge.Core.ScreenLayout.RenderScale(width, height);
#endif
        }

        static ColorAdjustments _color;
        const float RestSaturation = 8f, RestContrast = 6f;

        /// <summary>
        /// A small push of the colour step towards a district's own mood; -1 is the neutral look. It runs in the
        /// colour table the game already pays for. Kept small, so outfits still read the same in every district.
        /// </summary>
        public static void Mood(int district)
        {
            if (_color == null) return;
            var filter = Color.white;
            float saturation = RestSaturation, contrast = RestContrast, exposure = 0;
            switch (district)
            {
                case 0: filter = Palette.Hex("#FFF4E6"); break;                                    // lantern warmth
                case 1: filter = Palette.Hex("#EFF7FF"); saturation = 4f; break;                   // wet and cold
                case 2: filter = Palette.Hex("#F4FFEE"); contrast = 9f; break;                     // sickly tunnel light
                case 3: filter = Palette.Hex("#EDF2FF"); contrast = 9f; break;                     // high blue night
                case 4: filter = Palette.Hex("#FFF0EB"); contrast = 0f; exposure = 0.12f; break;   // embers; the darks were too dark to read
                case 5: filter = Palette.Hex("#FAF0FF"); saturation = 13f; break;                  // the rift's own colours
                case 6: filter = Palette.Hex("#FFF9EC"); contrast = 10f; exposure = -0.05f; break; // eclipse
            }
            _color.colorFilter.Override(filter);
            _color.saturation.Override(saturation);
            _color.contrast.Override(contrast);
            _color.postExposure.Override(exposure);
        }
    }
}
