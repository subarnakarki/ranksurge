// Minimal stand-ins for URP types so the game layer can be compile-checked outside Unity.
using UnityEngine;
namespace UnityEngine.Rendering
{
    public class VolumeParameter<T> { public T value { get; set; } public bool overrideState; public void Override(T v) { value = v; overrideState = true; } }
    public class FloatParameter : VolumeParameter<float> { }
    public class MinFloatParameter : VolumeParameter<float> { }
    public class ClampedFloatParameter : VolumeParameter<float> { }
    public class BoolParameter : VolumeParameter<bool> { }
    public class ColorParameter : VolumeParameter<Color> { }
    public class VolumeComponent : ScriptableObject { public bool active; }
    public class VolumeProfile : ScriptableObject
    {
        public System.Collections.Generic.List<VolumeComponent> components = new System.Collections.Generic.List<VolumeComponent>();
        public bool TryGet<T>(out T c) where T : VolumeComponent { c = null; return false; }
        public T Add<T>(bool overrides = false) where T : VolumeComponent => null;
    }
    public class Volume : MonoBehaviour { public bool isGlobal; public float priority; public VolumeProfile sharedProfile; public VolumeProfile profile; public float weight; }
}
namespace UnityEngine.Rendering.Universal
{
    public enum AntialiasingMode { None, FastApproximateAntialiasing, SubpixelMorphologicalAntiAliasing, TemporalAntiAliasing }
    public enum TonemappingMode { None, Neutral, ACES }
    public class TonemappingModeParameter : VolumeParameter<TonemappingMode> { }
    public class Bloom : VolumeComponent { public MinFloatParameter threshold = new MinFloatParameter(), intensity = new MinFloatParameter(); public ClampedFloatParameter scatter = new ClampedFloatParameter(); public BoolParameter highQualityFiltering = new BoolParameter(); }
    public class Vignette : VolumeComponent { public ClampedFloatParameter intensity = new ClampedFloatParameter(), smoothness = new ClampedFloatParameter(); public ColorParameter color = new ColorParameter(); }
    public class Tonemapping : VolumeComponent { public TonemappingModeParameter mode = new TonemappingModeParameter(); }
    public class ColorAdjustments : VolumeComponent { public ClampedFloatParameter saturation = new ClampedFloatParameter(), contrast = new ClampedFloatParameter(), postExposure = new ClampedFloatParameter(); public ColorParameter colorFilter = new ColorParameter(); }
    public class UniversalAdditionalCameraData : MonoBehaviour { public bool renderPostProcessing; public AntialiasingMode antialiasing; }
    public partial class UniversalRenderPipelineAsset { public float renderScale { get; set; } }
    public class UniversalRenderPipeline { public static UniversalRenderPipelineAsset asset => null; }
    public static class CameraExtensions { public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera c) => null; }
}
