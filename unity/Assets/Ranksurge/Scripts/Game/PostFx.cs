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
            color.saturation.Override(8f);
            color.contrast.Override(6f);
        }

        /// <summary>Briefly pushes bloom up for ultimates and big hits.</summary>
        public static System.Collections.IEnumerator Pulse(float extra, float duration)
        {
            if (Bloom == null || FeelSettings.ReduceFlashing) yield break;
            yield return Tween.Value(duration, k => { if (Bloom != null) Bloom.intensity.value = RestBloom + extra * (1 - k); }, Ease.OutQuad);
        }

        /// <summary>Back to resting bloom, when a screen change stops a pulse.</summary>
        public static void Reset() { if (Bloom != null) Bloom.intensity.value = RestBloom; }
    }
}
