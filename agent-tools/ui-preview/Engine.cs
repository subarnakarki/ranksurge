// A small stand-in for the parts of UnityEngine and UnityEngine.UI that the game's menu screens use, so their real code can
// run without Unity. Layout follows Unity's rules (anchors, pivots, scale); drawing happens in draw.js. Nothing here animates.
using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.IO.Compression; using System.Linq;

namespace UnityEngine
{
    public struct Vector2 { public float x, y; public Vector2(float a, float b) { x = a; y = b; } public static Vector2 zero => new Vector2(); public static Vector2 one => new Vector2(1, 1); public static Vector2 up => new Vector2(0, 1); public static Vector2 LerpUnclamped(Vector2 a, Vector2 b, float k) => a + (b - a) * k; public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y; public float sqrMagnitude => x * x + y * y; public static Vector2 operator /(Vector2 a, float k) => a * (1 / k);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y); public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public float magnitude => MathF.Sqrt(x * x + y * y); public Vector2 normalized { get { var m = magnitude; return m > 0 ? this * (1 / m) : this; } } public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y); public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0); public static Vector2 Lerp(Vector2 a, Vector2 b, float k) => a + (b - a) * Mathf.Clamp01(k); }
    public struct Vector2Int { public int x, y; public Vector2Int(int a, int b) { x = a; y = b; } }
    public struct Vector3 { public float x, y, z; public Vector3(float a, float b, float c = 0) { x = a; y = b; z = c; } public static Vector3 zero => new Vector3(); public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1); public static Vector3 down => new Vector3(0, -1, 0); public static Vector3 right => new Vector3(1, 0, 0); public float magnitude => MathF.Sqrt(sqrMagnitude); public Vector3 normalized => magnitude > 0 ? this * (1 / magnitude) : this; public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); public static Vector3 operator /(Vector3 a, float k) => a * (1 / k); public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b); public override bool Equals(object o) => o is Vector3 v && this == v; public override int GetHashCode() => 0; public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => a * -1;
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k); public static Vector3 operator *(float k, Vector3 a) => a * k; public float sqrMagnitude => x * x + y * y + z * z;
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float k) => a + (b - a) * k; public static Vector3 Lerp(Vector3 a, Vector3 b, float k) => LerpUnclamped(a, b, Mathf.Clamp01(k)); }
    public struct Vector4 : IEquatable<Vector4> { public float x, y, z, w; public Vector4(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } public static Vector4 zero => new Vector4(); public static Vector4 operator /(Vector4 a, float k) => new Vector4(a.x / k, a.y / k, a.z / k, a.w / k); public static Vector4 operator -(Vector4 a) => new Vector4(-a.x, -a.y, -a.z, -a.w); public bool Equals(Vector4 o) => x == o.x && y == o.y && z == o.z && w == o.w;
        public override bool Equals(object o) => o is Vector4 v && Equals(v); public override int GetHashCode() => HashCode.Combine(x, y, z, w); public static bool operator ==(Vector4 a, Vector4 b) => a.Equals(b); public static bool operator !=(Vector4 a, Vector4 b) => !a.Equals(b); }
    /// <summary>Only what the screens turn: about x, then about y.</summary>
    public struct Quaternion { public float px, yy; public static Quaternion Euler(float x, float y, float z) => new Quaternion { px = x, yy = y }; public static Quaternion identity => new Quaternion();
        public static Quaternion Slerp(Quaternion a, Quaternion b, float k) => k < 0.5f ? a : b; public static float Angle(Quaternion a, Quaternion b) => MathF.Abs(a.yy - b.yy); public static Quaternion LookRotation(Vector3 d, Vector3 up) => LookRotation(d); public static Quaternion LookRotation(Vector3 d) => new Quaternion { yy = MathF.Atan2(d.x, d.z) * 57.29578f, px = -MathF.Atan2(d.y, MathF.Sqrt(d.x * d.x + d.z * d.z)) * 57.29578f };
        public static Vector3 operator *(Quaternion q, Vector3 v) { float a = q.px / 57.29578f, b = q.yy / 57.29578f; float y = v.y * MathF.Cos(a) - v.z * MathF.Sin(a), z = v.y * MathF.Sin(a) + v.z * MathF.Cos(a); return new Vector3(v.x * MathF.Cos(b) + z * MathF.Sin(b), y, z * MathF.Cos(b) - v.x * MathF.Sin(b)); }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion { px = a.px + b.px, yy = a.yy + b.yy }; }
    public struct Rect { public float x, y, width, height; public Rect(float a, float b, float w, float h) { x = a; y = b; width = w; height = h; } public Rect(Vector2 p, Vector2 s) : this(p.x, p.y, s.x, s.y) { } public Vector2 size => new Vector2(width, height); public Vector2 position => new Vector2(x, y); public Vector2 center => new Vector2(x + width / 2, y + height / 2);
        public float xMin => x; public float yMin => y; public float xMax => x + width; public float yMax => y + height; public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax; public bool Overlaps(Rect o) => o.xMax > x && o.x < xMax && o.yMax > y && o.y < yMax;
        public static Rect MinMaxRect(float a, float b, float c, float d) => new Rect(a, b, c - a, d - b); }
    public struct Bounds { public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; } public Vector3 extents => size * 0.5f; public Vector3 min => center - extents; public Vector3 max => center + extents; public void SetMinMax(Vector3 a, Vector3 b) { center = (a + b) * 0.5f; size = b - a; } public void Encapsulate(Bounds b) { } }
    public struct Color { public float r, g, b, a; public Color(float x, float y, float z, float w = 1) { r = x; g = y; b = z; a = w; } public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color magenta => new Color(1, 0, 1); public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a); public static bool operator ==(Color a, Color b) => a.Equals(b); public static bool operator !=(Color a, Color b) => !a.Equals(b); public override bool Equals(object o) => o is Color c && r == c.r && g == c.g && b == c.b && a == c.a; public override int GetHashCode() => 0; public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color p, Color q, float k) { k = Mathf.Clamp01(k); return new Color(p.r + (q.r - p.r) * k, p.g + (q.g - p.g) * k, p.b + (q.b - p.b) * k, p.a + (q.a - p.a) * k); } public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k);
        public static implicit operator Color32(Color c) => new Color32(B(c.r), B(c.g), B(c.b), B(c.a)); public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); static byte B(float v) => (byte)MathF.Round(Mathf.Clamp01(v) * 255);
        public static void RGBToHSV(Color c, out float h, out float s, out float v) { v = MathF.Max(c.r, MathF.Max(c.g, c.b)); float m = MathF.Min(c.r, MathF.Min(c.g, c.b)), d = v - m; s = v > 0 ? d / v : 0; h = d == 0 ? 0 : v == c.r ? ((c.g - c.b) / d + 6) % 6 / 6 : v == c.g ? ((c.b - c.r) / d + 2) / 6 : ((c.r - c.g) / d + 4) / 6; }
        public static Color HSVToRGB(float h, float s, float v) { float F(float n) { float k = (n + h * 6) % 6; return v - v * s * MathF.Max(0, MathF.Min(k, MathF.Min(4 - k, 1))); } return new Color(F(5), F(3), F(1)); } }
    public struct Color32 { public static Color32 Lerp(Color32 a, Color32 b, float t) => Color.Lerp(a, b, t); public byte r, g, b, a; public Color32(byte x, byte y, byte z, byte w) { r = x; g = y; b = z; a = w; } }
    public static class ColorUtility { public static bool TryParseHtmlString(string s, out Color c) { c = Color.white; try { s = s.TrimStart('#'); byte P(int i) => Convert.ToByte(s.Substring(i, 2), 16); c = new Color32(P(0), P(2), P(4), s.Length >= 8 ? P(6) : (byte)255); return true; } catch { return false; } }
        public static string ToHtmlStringRGB(Color c) { Color32 x = c; return $"{x.r:X2}{x.g:X2}{x.b:X2}"; } }
    public static class Mathf { public const float PI = MathF.PI, Deg2Rad = MathF.PI / 180, Rad2Deg = 180 / MathF.PI, Infinity = float.PositiveInfinity; public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v; public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Lerp(float a, float b, float k) => a + (b - a) * Clamp01(k); public static float LerpUnclamped(float a, float b, float k) => a + (b - a) * k; public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a)); public static float SmoothStep(float a, float b, float k) { k = Clamp01(k); k = k * k * (3 - 2 * k); return a + (b - a) * k; }
        public static float Max(params float[] v) => v.Max(); public static float Max(float a, float b) => a > b ? a : b; public static int Max(int a, int b) => Math.Max(a, b); public static float Min(params float[] v) => v.Min(); public static float Min(float a, float b) => a < b ? a : b; public static int Min(int a, int b) => Math.Min(a, b);
        public static float Abs(float v) => MathF.Abs(v); public static int Abs(int v) => Math.Abs(v); public static float Pow(float a, float b) => MathF.Pow(a, b); public static float Sqrt(float v) => MathF.Sqrt(v); public static float Exp(float v) => MathF.Exp(v); public static float Sin(float v) => MathF.Sin(v); public static float Cos(float v) => MathF.Cos(v); public static float Tan(float v) => MathF.Tan(v);
        public static float Atan(float v) => MathF.Atan(v); public static float Atan2(float a, float b) => MathF.Atan2(a, b); public static float Asin(float v) => MathF.Asin(v); public static float Floor(float v) => MathF.Floor(v); public static int FloorToInt(float v) => (int)MathF.Floor(v); public static float Ceil(float v) => MathF.Ceiling(v); public static int CeilToInt(float v) => (int)MathF.Ceiling(v); public static int RoundToInt(float v) => (int)MathF.Round(v); public static float Round(float v) => MathF.Round(v); public static float Sign(float v) => v < 0 ? -1 : 1;
        public static float Repeat(float v, float n) => v - Floor(v / n) * n; public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d; public static float PerlinNoise(float a, float b) => 0.5f + 0.25f * (Sin(a * 1.7f + b) + Sin(b * 2.3f - a * 0.6f)); }
    public static class Time { public static float deltaTime => 0.016f; public static float unscaledDeltaTime => 0.016f; public static float unscaledTime => 0.5f; public static float time => 0.5f; public static int frameCount; public static float timeScale = 1, captureDeltaTime; }
    public static class Screen { public static int width = 1080, height = 1920; }
    public static class Input { public static bool GetMouseButton(int b) => false; public static int touchCount => 0; }
    public static class Application { public static void Quit() { } public static bool isPlaying => true; public static string version => "0.9.0"; }
    public static class Random { public static Vector2 insideUnitCircle => new Vector2(1,0); public static float value => 0.5f; public static float Range(float a, float b) => (a+b)/2; }
    public interface ICanvasRaycastFilter { bool IsRaycastLocationValid(Vector2 p, Camera c); }
    public class MaterialPropertyBlock { public void SetColor(int i, Color c) { } public void SetFloat(int i, float v) { } public void Clear() { } }
    public static class GUIUtility { public static string systemCopyBuffer = ""; }
    public static class Debug { public static void Log(object o) { } public static void LogWarning(object o) => Console.Error.WriteLine("warning: " + o); public static void LogError(object o) => Console.Error.WriteLine("error: " + o); public static void LogException(Exception e) => Console.Error.WriteLine(e); }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum HorizontalWrapMode { Wrap, Overflow } public enum VerticalWrapMode { Truncate, Overflow } public enum FontStyle { Normal, Bold }
    public enum TextureFormat { RGBA32 } public enum TextureWrapMode { Repeat, Clamp } public enum FilterMode { Point, Bilinear } public enum RenderTextureFormat { ARGB32 } public enum SpriteMeshType { FullRect, Tight } public enum RenderMode { ScreenSpaceOverlay }

    public class Object
    {
        static int _next; readonly int _id = ++_next; internal bool Gone; public string name = ""; public int GetInstanceID() => _id;
        public static implicit operator bool(Object o) => !(o is null) && !o.Gone; public static bool operator ==(Object a, Object b) => (a ? a : null as object) == (b ? b : null as object); public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => ReferenceEquals(this, o); public override int GetHashCode() => _id;
        public static void Destroy(Object o, float after = 0) { if (o is null || o.Gone) return; if (o is GameObject g) { g.transform.SetParent(null); g.Kill(); } else if (o is Component c && !(c is Transform)) { c.gameObject.Parts.Remove(c); c.Gone = true; } }
        public static void DestroyImmediate(Object o) => Destroy(o); public static void DontDestroyOnLoad(Object o) { }
    }
    public class Component : Object
    {
        public GameObject gameObject; public Transform transform => gameObject.transform; public T GetComponent<T>() => gameObject.GetComponent<T>(); public T GetComponentInParent<T>() { for (var t = transform; t; t = t.parent) { var c = t.GetComponent<T>(); if (c != null) return c; } return default; }
        public T GetComponentInChildren<T>() => GetComponentsInChildren<T>().FirstOrDefault(); public T[] GetComponentsInChildren<T>(bool all = false) => gameObject.All().SelectMany(g => g.Parts).OfType<T>().ToArray();
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class Coroutine { }
    public class MonoBehaviour : Behaviour
    {
        /// <summary>Runs a routine to its end at once: the preview shows how a screen settles, not how it moves.</summary>
        public Coroutine StartCoroutine(IEnumerator r) { Run(r, 0); return new Coroutine(); }
        /// <summary>Runs it to its end at once. One that waits for a tap stays waiting, and so does what waits for it.</summary>
        public static int Steps = 2000;
        static bool Run(IEnumerator r, int deep) { if (deep > 9) return true; for (int i = 0; r.MoveNext(); i++) { if (i > Steps) return false; if (r.Current is IEnumerator inner && !Run(inner, deep + 1)) return false; } return true; }
        public void StopAllCoroutines() { } public void StopCoroutine(Coroutine c) { }
    }
    public class WaitForSeconds { public WaitForSeconds(float s) { } } public class WaitForSecondsRealtime { public WaitForSecondsRealtime(float s) { } }
    public sealed class GameObject : Object
    {
        public Transform transform; public bool activeSelf = true; internal readonly List<Component> Parts = new List<Component>(); public GameObject(string n = "", params Type[] parts) { name = n; if (parts.Contains(typeof(RectTransform))) AddComponent<RectTransform>(); else AddComponent<Transform>(); foreach (var p in parts) if (p != typeof(RectTransform)) Add((Component)Activator.CreateInstance(p)); }
        public bool activeInHierarchy { get { for (var t = transform; t; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } } public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component => (T)Add(Activator.CreateInstance<T>()); Component Add(Component c) { c.gameObject = this; if (c is Transform t) transform = t; Parts.Add(c); Call(c, "Awake"); Call(c, "OnEnable"); return c; }
        internal static void Call(Component c, string m) { for (var t = c.GetType(); t != null && t != typeof(MonoBehaviour) && t != typeof(object); t = t.BaseType) { var f = t.GetMethod(m, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null); if (f != null) { f.Invoke(c, null); return; } } }
        public T GetComponent<T>() => Parts.OfType<T>().FirstOrDefault(); public T[] GetComponentsInChildren<T>() => transform.GetComponentsInChildren<T>(); internal IEnumerable<GameObject> All() => new[] { this }.Concat(transform.Kids.ToArray().SelectMany(k => k.gameObject.All())); internal void Kill() { foreach (var g in All().ToArray()) { g.Gone = true; foreach (var p in g.Parts) p.Gone = true; } }
    }
    public class Transform : Component, System.Collections.IEnumerable
    {
        internal readonly List<Transform> Kids = new List<Transform>(); System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => Kids.ToArray().GetEnumerator(); public Transform parent { get; private set; } public Vector3 localScale = Vector3.one, localPosition, position; public Quaternion rotation, localRotation; public int childCount => Kids.Count; public Transform GetChild(int i) => Kids[i];
        public void SetParent(Transform p, bool keep = true) { parent?.Kids.Remove(this); parent = p; p?.Kids.Add(this); } public void SetAsFirstSibling() { var k = parent.Kids; k.Remove(this); k.Insert(0, this); } public void SetAsLastSibling() { var k = parent.Kids; k.Remove(this); k.Add(this); } public void SetSiblingIndex(int i) { var k = parent.Kids; k.Remove(this); k.Insert(i, this); } public int GetSiblingIndex() => parent.Kids.IndexOf(this);
        public Transform Find(string n) => Kids.FirstOrDefault(k => k.name == n || k.gameObject.name == n); public Vector3 lossyScale => localScale; public Vector3 forward => rotation * Vector3.forward; public Vector3 right => rotation * Vector3.right; public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; } public new string name { get => gameObject.name; set => gameObject.name = value; }
    }
    public sealed class RectTransform : Transform
    { public Vector3 TransformPoint(Vector3 v) => v + Pivot; public Vector3 InverseTransformPoint(Vector3 v) => v - Pivot; Vector3 Pivot { get { if (!(parent is RectTransform p)) return default; var r = p.rect; return p.Pivot + new Vector3(r.xMin + r.width * (anchorMin.x + (anchorMax.x - anchorMin.x) * pivot.x) + anchoredPosition.x, r.yMin + r.height * (anchorMin.y + (anchorMax.y - anchorMin.y) * pivot.y) + anchoredPosition.y); } }
        public enum Axis { Horizontal, Vertical } public Vector2 anchorMin = new Vector2(.5f, .5f), anchorMax = new Vector2(.5f, .5f), pivot = new Vector2(.5f, .5f), anchoredPosition, sizeDelta = new Vector2(100, 100);
        public Vector2 offsetMin { get => new Vector2(anchoredPosition.x - sizeDelta.x * pivot.x, anchoredPosition.y - sizeDelta.y * pivot.y); set { var m = offsetMax; Set(value, m); } } public Vector2 offsetMax { get => new Vector2(anchoredPosition.x + sizeDelta.x * (1 - pivot.x), anchoredPosition.y + sizeDelta.y * (1 - pivot.y)); set { var m = offsetMin; Set(m, value); } }
        void Set(Vector2 a, Vector2 b) { sizeDelta = b - a; anchoredPosition = new Vector2(a.x + sizeDelta.x * pivot.x, a.y + sizeDelta.y * pivot.y); }
        /// <summary>The size, from the parent's. The top canvas is the screen.</summary>
        public Vector2 Size { get { var p = parent as RectTransform; if (p is null) return sizeDelta; var s = p.Size; return new Vector2(s.x * (anchorMax.x - anchorMin.x) + sizeDelta.x, s.y * (anchorMax.y - anchorMin.y) + sizeDelta.y); } }
        public Rect rect { get { var s = Size; return new Rect(-s.x * pivot.x, -s.y * pivot.y, s.x, s.y); } } public void GetWorldCorners(Vector3[] c) { var o = Pivot; var r = rect; c[0] = o + new Vector3(r.xMin, r.yMin); c[1] = o + new Vector3(r.xMin, r.yMax); c[2] = o + new Vector3(r.xMax, r.yMax); c[3] = o + new Vector3(r.xMax, r.yMin); }
        public void SetSizeWithCurrentAnchors(Axis a, float v) { if (a == Axis.Horizontal) sizeDelta.x = v; else sizeDelta.y = v; }
    }
    public class Texture : Object { public virtual int width => 0; public virtual int height => 0; public TextureWrapMode wrapMode; public FilterMode filterMode; }
    public class Texture2D : Texture
    {
        int _w, _h; Color32[] _px; public string Path; public override int width => _w; public override int height => _h; public bool isReadable => true; public Texture2D(int w, int h, TextureFormat f = TextureFormat.RGBA32, bool mips = false) { _w = w; _h = h; }
        internal Texture2D(string path) { Path = path; (_w, _h) = Png.Size(path); } public Color32[] Pixels => _px ??= Path != null ? Png.Read(Path) : new Color32[_w * _h];
        public void SetPixels32(Color32[] p) => _px = p; public Color32[] GetPixels32() => (Color32[])Pixels.Clone(); public void Apply(bool mips = false, bool gone = false) { } public void SetPixel(int x, int y, Color c) => Pixels[y * _w + x] = c; public void ReadPixels(Rect r, int x, int y) { }
        public Color GetPixelBilinear(float u, float v) { float x = Mathf.Clamp(u * _w - .5f, 0, _w - 1), y = Mathf.Clamp(v * _h - .5f, 0, _h - 1); int a = (int)x, b = (int)y, c = Math.Min(a + 1, _w - 1), d = Math.Min(b + 1, _h - 1); Color P(int i, int j) => Pixels[j * _w + i]; return Color.Lerp(Color.Lerp(P(a, b), P(c, b), x - a), Color.Lerp(P(a, d), P(c, d), x - a), y - b); }
        public Color GetPixel(int x, int y) => Pixels[Mathf.Clamp(y, 0, _h - 1) * _w + Mathf.Clamp(x, 0, _w - 1)];
    }
    public class RenderTexture : Texture { public static RenderTexture active; public static RenderTexture GetTemporary(int w, int h, int d, RenderTextureFormat f) => new RenderTexture(); public static void ReleaseTemporary(RenderTexture r) { } }
    public static class Graphics { public static void Blit(Texture a, RenderTexture b) { } public static void Blit(Texture a, RenderTexture b, Vector2 s, Vector2 o) { } }
    public class Sprite : Object { public Texture2D texture; public Rect rect; public Vector4 border; public float pixelsPerUnit; public Bounds bounds => new Bounds { size = new Vector3(rect.width / pixelsPerUnit, rect.height / pixelsPerUnit) };
        public static Sprite Create(Texture2D t, Rect r, Vector2 pivot, float ppu = 100, uint extrude = 0, SpriteMeshType m = SpriteMeshType.FullRect, Vector4 border = default) => new Sprite { texture = t, rect = r, border = border, pixelsPerUnit = ppu }; }
    public class CanvasRenderer { public UI.Graphic of; public void SetColor(Color c) => of.color = c; }
    public class Shader { public static int PropertyToID(string n) => 0; public static Shader Find(string n) => new Shader(); } public class Material : Object { public bool HasProperty(int i) => false; public Material(Shader s) { } public Material(Material m) { } public Texture mainTexture; public Color color; public void EnableKeyword(string n) { } public void DisableKeyword(string n) { } public void SetColor(string n, Color c) { } public void SetFloat(string n, float v) { } public void SetInt(string n, int v) { } public bool HasProperty(string n) => false; public void SetTexture(string n, Texture t) { } }
    public static class RectTransformUtility { public static bool RectangleContainsScreenPoint(RectTransform r, Vector2 p, Camera c) => false; public static bool ScreenPointToLocalPointInRectangle(RectTransform r, Vector2 p, Camera c, out Vector2 q) { q = p; return true; } }
    public class Font : Object { }
    public static class Resources
    {
        public static string Folder; static readonly Dictionary<string, Object> Got = new Dictionary<string, Object>();
        public static T Load<T>(string n) where T : Object { if (Got.TryGetValue(n, out var o)) return o as T; string f = new[] { ".png", ".jpg", ".ttf" }.Select(x => System.IO.Path.Combine(Folder, n + x)).FirstOrDefault(File.Exists); o = f == null ? null : f.EndsWith(".ttf") ? (Object)new Font() : new Texture2D(f); if (!(o is null)) o.name = System.IO.Path.GetFileNameWithoutExtension(f); Got[n] = o; return o as T; }
        public static T GetBuiltinResource<T>(string n) where T : Object => null; public static void UnloadAsset(Object o) { }
    }
    public class Renderer : Component { public bool enabled = true; public Material sharedMaterial; public virtual Bounds bounds => default; public void SetPropertyBlock(MaterialPropertyBlock b) { } public void GetPropertyBlock(MaterialPropertyBlock b) { } } public class SpriteRenderer : Renderer { public Sprite sprite; public Color color = Color.white; public int sortingOrder; public bool flipY; } /// <summary>Projects as the engine's does. The screen is the 1080-wide canvas, measured from its middle, which is what ScreenPointToLocalPointInRectangle hands on.</summary>
    public class Camera : MonoBehaviour
    {
        public float aspect = 1080f / 1920, fieldOfView = 60; Vector3 Seen(Vector3 p) { var t = transform; p -= t.position; float a = t.rotation.px / 57.29578f, b = t.rotation.yy / 57.29578f; float x = p.x * MathF.Cos(b) - p.z * MathF.Sin(b), z = p.x * MathF.Sin(b) + p.z * MathF.Cos(b); return new Vector3(x, p.y * MathF.Cos(a) + z * MathF.Sin(a), z * MathF.Cos(a) - p.y * MathF.Sin(a)); }
        public Vector3 WorldToViewportPoint(Vector3 p) { var v = Seen(p); float k = 0.5f / MathF.Tan(fieldOfView / 114.59156f); return new Vector3(0.5f + v.x / v.z * k / aspect, 0.5f + v.y / v.z * k, v.z); }
        public Vector3 WorldToScreenPoint(Vector3 p) { var v = WorldToViewportPoint(p); return new Vector3((v.x - 0.5f) * 1080, (v.y - 0.5f) * 1080 / aspect, v.z); }
    }
    public static class PlayerPrefs { static readonly Dictionary<string, int> _v = new Dictionary<string, int>(); public static int GetInt(string k, int d = 0) => _v.TryGetValue(k, out var v) ? v : d; public static void SetInt(string k, int v) => _v[k] = v; static readonly Dictionary<string, string> _t = new Dictionary<string, string>(); public static string GetString(string k, string d = "") => _t.TryGetValue(k, out var v) ? v : d; public static void SetString(string k, string v) => _t[k] = v; public static void Save() { } }
    public class CanvasGroup : Behaviour { public float alpha = 1; public bool interactable, blocksRaycasts; } public class Canvas : Behaviour { public bool overrideSorting; public int sortingOrder; public RenderMode renderMode; public Canvas rootCanvas => this; public static void ForceUpdateCanvases() { } }

    /// <summary>8-bit PNGs, bottom row first as Unity keeps them. A JPEG only gives its size.</summary>
    static class Png
    {
        static int I(byte[] b, int i) => b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];
        public static (int, int) Size(string f) { var b = File.ReadAllBytes(f); if (b[0] == 0x89) return (I(b, 16), I(b, 20)); for (int i = 2; i < b.Length;) { if (b[i] != 0xFF) { i++; continue; } int m = b[i + 1]; if (m >= 0xC0 && m <= 0xCF && m != 0xC4 && m != 0xC8 && m != 0xCC) return (b[i + 7] << 8 | b[i + 8], b[i + 5] << 8 | b[i + 6]); i += 2 + (b[i + 2] << 8 | b[i + 3]); } return (1, 1); }
        public static Color32[] Read(string f)
        {
            var b = File.ReadAllBytes(f); int w = I(b, 16), h = I(b, 20), type = b[25]; if (b[0] != 0x89 || b[24] != 8 || b[28] != 0) throw new Exception("Only plain 8-bit PNGs can be read here: " + f); int n = type == 6 ? 4 : type == 2 ? 3 : type == 4 ? 2 : 1; byte[] pal = null, alpha = null; var data = new MemoryStream();
            for (int i = 8; i < b.Length;) { int len = I(b, i); string t = System.Text.Encoding.ASCII.GetString(b, i + 4, 4); if (t == "IDAT") data.Write(b, i + 8, len); else if (t == "PLTE") pal = b[(i + 8)..(i + 8 + len)]; else if (t == "tRNS") alpha = b[(i + 8)..(i + 8 + len)]; i += 12 + len; } data.Position = 0;
            var raw = new MemoryStream(); using (var z = new ZLibStream(data, CompressionMode.Decompress)) z.CopyTo(raw); var d = raw.GetBuffer(); int row = w * n; var px = new Color32[w * h]; var up = new byte[row]; var cur = new byte[row];
            for (int y = 0; y < h; y++) { int p = y * (row + 1), k = d[p++]; for (int x = 0; x < row; x++) { int l = x >= n ? cur[x - n] : 0, u = up[x], ul = x >= n ? up[x - n] : 0, v = d[p + x]; if (k == 1) v += l; else if (k == 2) v += u; else if (k == 3) v += (l + u) / 2; else if (k == 4) { int e = l + u - ul, a = Math.Abs(e - l), c = Math.Abs(e - u), g = Math.Abs(e - ul); v += a <= c && a <= g ? l : c <= g ? u : ul; } cur[x] = (byte)v; }
                for (int x = 0; x < w; x++) { int o = x * n; px[(h - 1 - y) * w + x] = type == 3 ? new Color32(pal[cur[o] * 3], pal[cur[o] * 3 + 1], pal[cur[o] * 3 + 2], alpha != null && cur[o] < alpha.Length ? alpha[cur[o]] : (byte)255) : n >= 3 ? new Color32(cur[o], cur[o + 1], cur[o + 2], n == 4 ? cur[o + 3] : (byte)255) : new Color32(cur[o], cur[o], cur[o], n == 2 ? cur[o + 1] : (byte)255); } (up, cur) = (cur, up); }
            return px;
        }
    }
}
namespace UnityEngine.Rendering { public enum CompareFunction { Always, LessEqual } public enum BlendMode { One, Zero, SrcAlpha } }
namespace UnityEngine.EventSystems
{
    public class PointerEventData { public Vector2 delta, position; public bool dragging; public int pointerId; public Camera pressEventCamera; } public class EventSystem : MonoBehaviour { public static EventSystem current; public int pixelDragThreshold; } public class StandaloneInputModule : MonoBehaviour { }
    public interface IPointerDownHandler { } public interface IPointerUpHandler { } public interface IPointerExitHandler { } public interface IPointerClickHandler { void OnPointerClick(PointerEventData e); } public interface IBeginDragHandler { } public interface IDragHandler { } public interface IEndDragHandler { }
}
namespace UnityEngine.Events { public class UnityEvent { readonly List<Action> _a = new List<Action>(); public void AddListener(Action a) => _a.Add(a); public void RemoveAllListeners() => _a.Clear(); public void Invoke() { foreach (var a in _a.ToArray()) a(); } } }
namespace UnityEngine.UI
{
    public abstract class Graphic : Behaviour { public Color color = Color.white; public bool raycastTarget = true; public Vector4 raycastPadding; public Material material; public UnityEngine.CanvasRenderer canvasRenderer => new UnityEngine.CanvasRenderer { of = this }; public RectTransform rectTransform => (RectTransform)transform; public Canvas canvas => GetComponentInParent<Canvas>(); }
    public class Image : Graphic { public enum Type { Simple, Sliced, Tiled, Filled } public enum FillMethod { Horizontal, Vertical, Radial360 } public Sprite sprite; public Type type; public bool preserveAspect; public float pixelsPerUnitMultiplier = 1, fillAmount = 1; public FillMethod fillMethod; public int fillOrigin; public bool fillClockwise; }
    public class RawImage : Graphic { public Texture texture; public Rect uvRect = new Rect(0, 0, 1, 1); }
    public class Text : Graphic { public Font font; public string text; public int fontSize = 14, resizeTextMinSize, resizeTextMaxSize; public bool supportRichText, resizeTextForBestFit; public TextAnchor alignment; public FontStyle fontStyle; public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; public float lineSpacing = 1;
        /// <summary>A guess from the letters: only dialogs ask.</summary>
        public float preferredHeight => text.Split('\n').Sum(l => MathF.Max(1, MathF.Ceiling(l.Length * fontSize * 0.5f / rectTransform.rect.width))) * fontSize * 1.36f; public float preferredWidth => text.Length * fontSize * 0.52f; }
    public class Shadow : Behaviour { public Color effectColor; public Vector2 effectDistance; } public sealed class Outline : Shadow { }
    public class Selectable : Behaviour { public enum Transition { None, ColorTint } public Transition transition; public bool interactable = true; public Graphic targetGraphic; } public class Button : Selectable { public readonly UnityEngine.Events.UnityEvent onClick = new UnityEngine.Events.UnityEvent(); }
    public class RectMask2D : Behaviour { } public class Mask : Behaviour { public bool showMaskGraphic; } public class GraphicRaycaster : Behaviour { } public class LayoutElement : Behaviour { public bool ignoreLayout; } public class AspectRatioFitter : Behaviour { public enum AspectMode { None, EnvelopeParent } public AspectMode aspectMode; public float aspectRatio = 1; }
    public class CanvasScaler : Behaviour { public enum ScaleMode { ScaleWithScreenSize } public enum ScreenMatchMode { MatchWidthOrHeight } public ScaleMode uiScaleMode; public Vector2 referenceResolution; public ScreenMatchMode screenMatchMode; public float matchWidthOrHeight; }
    public class ScrollRect : Behaviour { public enum MovementType { Elastic, Clamped } public RectTransform viewport, content; public bool horizontal, vertical; public MovementType movementType; public float scrollSensitivity, decelerationRate; public bool inertia; }
}
