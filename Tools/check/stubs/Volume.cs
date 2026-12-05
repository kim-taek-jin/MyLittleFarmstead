// com.unity.render-pipelines.core / universal 17.0.4 — 화면 보정 Volume (검사용 겉모양)
using System.Collections.Generic;

namespace UnityEngine.Rendering
{
    public class VolumeParameter
    {
        public bool overrideState { get; set; }
    }
    public class VolumeParameter<T> : VolumeParameter
    {
        public virtual T value { get; set; }
        public void Override(T x) { }
    }
    public class ClampedFloatParameter : VolumeParameter<float>
    {
        public float min, max;
        public ClampedFloatParameter(float value, float min, float max, bool overrideState = false) { }
    }
    public class FloatParameter : VolumeParameter<float> { public FloatParameter(float value, bool overrideState = false) { } }
    public class ColorParameter : VolumeParameter<Color> { public ColorParameter(Color value, bool overrideState = false) { } }

    public abstract class VolumeComponent : ScriptableObject
    {
        public bool active = true;
        public virtual void SetAllOverridesTo(bool state) { }
    }

    public sealed class VolumeProfile : ScriptableObject
    {
        public List<VolumeComponent> components = new List<VolumeComponent>();
        public T Add<T>(bool overrides = false) where T : VolumeComponent => null;
        public bool TryGet<T>(out T component) where T : VolumeComponent { component = null; return false; }
        public bool Has<T>() where T : VolumeComponent => false;
        public void Remove<T>() where T : VolumeComponent { }
    }

    public class Volume : MonoBehaviour
    {
        public bool isGlobal = true;
        public float priority { get; set; }
        public float weight = 1f;
        public float blendDistance;
        public VolumeProfile sharedProfile;
        public VolumeProfile profile { get; set; }
    }
}

namespace UnityEngine.Rendering.Universal
{
    public sealed class ColorAdjustments : VolumeComponent
    {
        public FloatParameter postExposure;
        public ClampedFloatParameter contrast;
        public ColorParameter colorFilter;
        public ClampedFloatParameter hueShift;
        public ClampedFloatParameter saturation;
    }
}
