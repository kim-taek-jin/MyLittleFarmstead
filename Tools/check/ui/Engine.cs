// 창 코드가 쓰는 만큼만 진짜로 움직이는 작은 Unity (GameObject, RectTransform, Image, 글자, 클릭).
// 그리지는 않고, Program.cs가 자리를 계산해 적음. 동작은 Unity와 같게.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine
{
    public class Object
    {
        internal bool destroyed;
        public string name = "";
        public static bool operator ==(Object a, Object b) => Gone(a) ? Gone(b) : ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !(a == b);
        static bool Gone(Object o) => o is null || o.destroyed;
        public override bool Equals(object o) => o is Object u ? this == u : o is null && destroyed;
        public override int GetHashCode() => base.GetHashCode();
        public static void DontDestroyOnLoad(Object o) { }
        public static void Destroy(Object o, float t = 0f) { if (o is GameObject g) g.Kill(); else if (!(o is null)) o.destroyed = true; }
        public static T FindFirstObjectByType<T>() where T : class => GameObject.All.Where(g => g.activeInHierarchy).SelectMany(g => g.parts).OfType<T>().FirstOrDefault();
        public static T[] FindObjectsByType<T>(FindObjectsInactive i, FindObjectsSortMode s) where T : class => GameObject.All.SelectMany(g => g.parts).OfType<T>().ToArray();
    }
    public enum FindObjectsInactive { Exclude, Include }
    public enum FindObjectsSortMode { None, InstanceID }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject, new() => new T(); }
    [AttributeUsage(AttributeTargets.Class)] public class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    [AttributeUsage(AttributeTargets.Method)] public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }

    public class GameObject : Object
    {
        public static readonly List<GameObject> All = new List<GameObject>();
        internal readonly List<Component> parts = new List<Component>();
        public Transform transform { get; private set; }
        public bool activeSelf { get; private set; } = true;
        public bool activeInHierarchy => !destroyed && activeSelf && (transform.parent is null || transform.parent.gameObject.activeInHierarchy);
        public SceneManagement.Scene scene => default;
        public GameObject(string n, params Type[] types)
        {
            name = n; All.Add(this);
            transform = types.Contains(typeof(RectTransform)) ? new RectTransform() : new Transform();
            transform.gameObject = this; parts.Add(transform);
            foreach (Type t in types) if (t != typeof(RectTransform)) Add(t);
        }
        Component Add(Type t)
        {
            var c = (Component)Activator.CreateInstance(t);
            c.gameObject = this; parts.Add(c);
            t.GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)?.Invoke(c, null);
            return c;
        }
        public T AddComponent<T>() where T : Component => (T)Add(typeof(T));
        public T GetComponent<T>() where T : class => parts.OfType<T>().FirstOrDefault();
        public void SetActive(bool on) { activeSelf = on; }
        internal void Kill() { destroyed = true; foreach (Component c in parts) c.destroyed = true; foreach (Transform t in transform.kids.ToArray()) t.gameObject.Kill(); transform.parent?.kids.Remove(transform); All.Remove(this); }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public bool CompareTag(string t) => false;
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour
    {
        internal string invoked;                 // Invoke: 기다리지 않고 이름만 기억 (테스트가 직접 부름)
        public void Invoke(string method, float after) { invoked = method; }
    }
    public class SpriteRenderer : Component { public Sprite sprite; }
    public class Collider2D : Behaviour { }

    public class Transform : Component, IEnumerable
    {
        internal readonly List<Transform> kids = new List<Transform>();
        public Transform parent { get; private set; }
        public Vector3 position;
        public int childCount => kids.Count;
        public Transform GetChild(int i) => kids[i];
        public void SetParent(Transform p, bool keep = true) { parent?.kids.Remove(this); parent = p; p?.kids.Add(this); }
        public IEnumerator GetEnumerator() => kids.GetEnumerator();
    }

    public class RectTransform : Transform
    {
        public Vector2 anchorMin = new Vector2(0.5f, 0.5f), anchorMax = new Vector2(0.5f, 0.5f), pivot = new Vector2(0.5f, 0.5f), anchoredPosition, sizeDelta = new Vector2(100f, 100f);
        public Vector2 offsetMin
        {
            get => new Vector2(anchoredPosition.x - sizeDelta.x * pivot.x, anchoredPosition.y - sizeDelta.y * pivot.y);
            set => SetOffsets(value, offsetMax);
        }
        public Vector2 offsetMax
        {
            get => new Vector2(anchoredPosition.x + sizeDelta.x * (1f - pivot.x), anchoredPosition.y + sizeDelta.y * (1f - pivot.y));
            set => SetOffsets(offsetMin, value);
        }
        void SetOffsets(Vector2 min, Vector2 max)
        {
            sizeDelta = max - min;
            anchoredPosition = new Vector2(min.x + sizeDelta.x * pivot.x, min.y + sizeDelta.y * pivot.y);
        }
    }

    public enum RenderMode { ScreenSpaceOverlay }
    public class Canvas : Behaviour { public RenderMode renderMode; public int sortingOrder; }
    public class Sprite : Object { }
    public static class Time { public static int frameCount = 1; public static float deltaTime, unscaledDeltaTime, unscaledTime, time, timeScale = 1f; }
    public enum KeyCode { None, Alpha1, Alpha2, Alpha3, Alpha4, Keypad1, Keypad2, Keypad3, Keypad4, A, C, D, E, S, W, Space, Return, KeypadEnter, Escape, LeftShift, RightShift, UpArrow, DownArrow, LeftArrow, RightArrow }
    [AttributeUsage(AttributeTargets.Class)] public class DefaultExecutionOrderAttribute : Attribute { public DefaultExecutionOrderAttribute(int o) { } }
    public struct Resolution { public int width, height; }
    public enum FullScreenMode { FullScreenWindow = 1, Windowed = 3 }
    public static class Screen
    {
        public static bool fullScreen = true; public static int width = 1920, height = 1080;
        public static Resolution currentResolution => new Resolution { width = 1920, height = 1080 };
        public static void SetResolution(int w, int h, FullScreenMode m) { width = w; height = h; fullScreen = m == FullScreenMode.FullScreenWindow; }
    }
    public class Display { public static readonly Display main = new Display(); public int systemWidth = 1920, systemHeight = 1080; }
    public class TextAsset : Object { public string text; }
    public static class Resources { public static string Root = "Assets/Resources"; public static T Load<T>(string p) where T : Object { string f = System.IO.Path.Combine(Root, p + ".txt"); return System.IO.File.Exists(f) ? new TextAsset { text = System.IO.File.ReadAllText(f) } as T : null; } }
    public static class Input { public static readonly HashSet<KeyCode> held = new HashSet<KeyCode>(); public static bool GetKey(KeyCode k) => held.Contains(k); }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name; }
    public enum LoadSceneMode { Single }
    public static class SceneManager
    {
        public static event Action<Scene, LoadSceneMode> sceneLoaded { add { } remove { } }
        public static string Loaded;
        public static void LoadScene(string n) { Loaded = n; }
        public static void MoveGameObjectToScene(GameObject g, Scene s) { }
    }
}

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public class UnityEvent { UnityAction all; public void AddListener(UnityAction a) { all += a; } public void Invoke() => all?.Invoke(); }
}

namespace UnityEngine.EventSystems
{
    public class PointerEventData { public enum InputButton { Left, Right, Middle } public InputButton button; public Vector2 scrollDelta; }
    public interface IPointerClickHandler { void OnPointerClick(PointerEventData e); }
    public interface IPointerEnterHandler { void OnPointerEnter(PointerEventData e); }
    public interface IScrollHandler { void OnScroll(PointerEventData e); }
    public class EventSystem : MonoBehaviour { public static EventSystem current; }
    public class StandaloneInputModule : MonoBehaviour { }
}

namespace UnityEngine.UI
{
    public class Graphic : MonoBehaviour { public Color color = Color.white; public bool raycastTarget = true; public RectTransform rectTransform => (RectTransform)transform; }
    public class Image : Graphic { public Sprite sprite; public bool preserveAspect; }
    public class GraphicRaycaster : MonoBehaviour { }
    public class CanvasScaler : MonoBehaviour { public enum ScaleMode { ScaleWithScreenSize } public ScaleMode uiScaleMode; public Vector2 referenceResolution; public float matchWidthOrHeight; }
    public struct ColorBlock { public Color normalColor, highlightedColor, pressedColor, selectedColor; public float colorMultiplier; }
    public class Selectable : MonoBehaviour { public Graphic targetGraphic; public ColorBlock colors; }
    public class Button : Selectable { public readonly Events.UnityEvent onClick = new Events.UnityEvent(); }
    public class Slider : Selectable
    {
        public class SliderEvent { public void AddListener(Action<float> a) { } }
        public RectTransform fillRect, handleRect; public float minValue, maxValue, value; public readonly SliderEvent onValueChanged = new SliderEvent();
    }
}

namespace TMPro
{
    using UnityEngine.UI;
    public enum TextAlignmentOptions { TopLeft = 257, Top = 258, TopRight = 260, Left = 513, Center = 514, Right = 516, BottomLeft = 1025, Bottom = 1026, BottomRight = 1028 }
    public enum TextOverflowModes { Overflow, Ellipsis }
    public enum TextWrappingModes { NoWrap, Normal }
    public class TMP_Text : Graphic
    {
        public string text = ""; public float fontSize; public TextAlignmentOptions alignment; public bool richText;
        public TextOverflowModes overflowMode; public TextWrappingModes textWrappingMode = TextWrappingModes.Normal;
    }
    public class TextMeshProUGUI : TMP_Text { }
}
