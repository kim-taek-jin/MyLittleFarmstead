// com.unity.render-pipelines.universal 17.0.4 — 2D 조명 (검사용 겉모양)
namespace UnityEngine.Rendering.Universal
{
    public abstract class Light2DBase : MonoBehaviour { }

    public sealed class Light2D : Light2DBase
    {
        public enum LightType { Parametric = 0, Freeform = 1, Sprite = 2, Point = 3, Global = 4 }
        public enum NormalMapQuality { Disabled = 2, Fast = 0, Accurate = 1 }
        public enum OverlapOperation { Additive, AlphaBlend }
        public LightType lightType { get; set; }
        public int blendStyleIndex { get; set; }
        public float intensity { get; set; }
        public Color color { get; set; }
        public float falloffIntensity { get; set; }
        public float shadowIntensity { get; set; }
        public bool shadowsEnabled { get; set; }
        public float volumeIntensity { get; set; }
        public bool volumeIntensityEnabled { get; set; }
        public float pointLightInnerAngle { get; set; }
        public float pointLightOuterAngle { get; set; }
        public float pointLightInnerRadius { get; set; }
        public float pointLightOuterRadius { get; set; }
        public Sprite lightCookieSprite { get; set; }
        public int lightOrder { get; set; }
        public OverlapOperation overlapOperation { get; set; }
        public int[] targetSortingLayers { get; set; }
    }
}

namespace UnityEngine.Rendering.Universal
{
    public enum CameraRenderType { Base = 0, Overlay = 1 }

    public class UniversalAdditionalCameraData : MonoBehaviour
    {
        public bool renderPostProcessing { get; set; }
        public bool renderShadows { get; set; }
        public CameraRenderType renderType { get; set; }
        public System.Collections.Generic.List<Camera> cameraStack => null;
        public AntialiasingMode antialiasing { get; set; }
    }

    public enum AntialiasingMode { None = 0, FastApproximateAntialiasing = 1, SubpixelMorphologicalAntiAliasing = 2, TemporalAntiAliasing = 3 }

    public static class CameraExtensions
    {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera camera) => null;
    }
}
