// A tiny working stand-in for the parts of the Unity API this game uses: real vector/quaternion math,
// a transform hierarchy, components, bounds. Used to compile-check the game AND to run its building code in tests.
// Rendering, physics, input and audio are dummies.
#pragma warning disable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        internal bool destroyed;
        public static void Destroy(Object o) { Kill(o); }
        public static void Destroy(Object o, float t) { Kill(o); }
        public static void DestroyImmediate(Object o) { Kill(o); }
        static void Kill(Object o)
        {
            if (ReferenceEquals(o, null)) return;
            o.destroyed = true;
            if (o is Component c && !ReferenceEquals(c.gameObject, null)) c.gameObject.components.Remove(c);
            if (o is GameObject g)
            {
                if (g.destroyedOnce) return;
                g.destroyedOnce = true;
                // like Unity: destroying runs OnDisable / OnDestroy on its scripts (and its children's)
                foreach (var mb in g.components.OfType<MonoBehaviour>().ToArray())
                    foreach (var name in new[] { "OnDisable", "OnDestroy" })
                        mb.GetType().GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)?.Invoke(mb, null);
                GameObject.Everything.Remove(g);
                foreach (var ch in g.transform.children.ToArray()) Kill(ch.gameObject);
                if (!ReferenceEquals(g.transform.parent, null)) g.transform.parent.children.Remove(g.transform);
            }
        }
        public static void DontDestroyOnLoad(Object o) { }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object => new T[0];
        public static T Instantiate<T>(T o, Transform p, bool w) where T : Object => o is GameObject g ? (T)(Object)CloneGo(g, p) : o;
        // a copy of a little hierarchy: transforms, primitives and their meshes (enough for model prefabs in tests)
        static GameObject CloneGo(GameObject g, Transform parent)
        {
            var c = g.primitive.HasValue ? GameObject.CreatePrimitive(g.primitive.Value) : new GameObject(g.name);
            c.name = g.name;
            var mf = g.GetComponent<MeshFilter>(); var cmf = c.GetComponent<MeshFilter>();
            if (mf != null && cmf != null) cmf.sharedMesh = mf.sharedMesh;
            var sk = g.GetComponent<SkinnedMeshRenderer>();
            if (sk != null) { var csk = c.AddComponent<SkinnedMeshRenderer>(); csk.sharedMesh = sk.sharedMesh; csk.localBounds = sk.localBounds; }
            if (parent != null) c.transform.SetParent(parent, false);
            c.transform.localPosition = g.transform.localPosition; c.transform.localRotation = g.transform.localRotation; c.transform.localScale = g.transform.localScale;
            foreach (Transform ch in g.transform) CloneGo(ch.gameObject, c.transform);
            return c;
        }
        public static T Instantiate<T>(T o, Transform p) where T : Object => o;
        public static T Instantiate<T>(T o) where T : Object => o;
        public static bool operator ==(Object a, Object b)
        {
            bool an = ReferenceEquals(a, null) || a.destroyed, bn = ReferenceEquals(b, null) || b.destroyed;
            if (an || bn) return an && bn;
            return ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => o is Object ob ? this == ob : base.Equals(o);
        public override int GetHashCode() => base.GetHashCode();
        public static implicit operator bool(Object o) => !(o == null);
    }
    public enum FindObjectsSortMode { None, InstanceID }

    public class Component : Object
    {
        public GameObject gameObject { get; internal set; }
        public new string name { get => gameObject.name; set => gameObject.name = value; }
        public Transform transform => gameObject.transform;
        public string tag;
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) => gameObject.GetComponentsInChildren<T>(includeInactive);
        public T GetComponentInChildren<T>(bool includeInactive = false) { var a = GetComponentsInChildren<T>(includeInactive); return a.Length > 0 ? a[0] : default; }
        public T GetComponentInParent<T>()
        {
            for (var t = transform; !ReferenceEquals(t, null); t = t.parent) { var c = t.gameObject.GetComponent<T>(); if (c != null) return c; }
            return default;
        }
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour
    {
        // the tests step story-scene coroutines once per frame (music synthesis is skipped: too slow, and silent here anyway)
        public static readonly List<KeyValuePair<MonoBehaviour, IEnumerator>> Running = new List<KeyValuePair<MonoBehaviour, IEnumerator>>();
        public Coroutine StartCoroutine(IEnumerator r)
        {
            // like Unity: runs right away up to the first yield, then once per frame
            if (GetType().Name == "Cutscene" && r.MoveNext()) Running.Add(new KeyValuePair<MonoBehaviour, IEnumerator>(this, r));
            return null;
        }
        public static void StepCoroutines()
        {
            foreach (var kv in Running.ToArray())
                if (kv.Key.destroyed || !kv.Value.MoveNext()) Running.Remove(kv);
        }
    }
    public class Coroutine { }

    public class GameObject : Object
    {
        internal bool destroyedOnce;
        internal readonly List<Component> components = new List<Component>();
        public PrimitiveType? primitive;
        bool active = true;
        public Transform transform { get; }
        public string tag;
        public static bool RunLifecycle = true; // call Awake/OnEnable like Unity does on AddComponent
        public GameObject() : this("GameObject") { }
        public static readonly List<GameObject> Everything = new List<GameObject>();
        public GameObject(string n)
        {
            Everything.Add(this);
            name = n;
            transform = new Transform();
            transform.gameObject = this;
            components.Add(transform);
        }
        public T AddComponent<T>() where T : Component
        {
            var c = (T)Activator.CreateInstance(typeof(T), true);
            c.gameObject = this;
            components.Add(c);
            if (RunLifecycle && activeInHierarchy && c is MonoBehaviour)
                foreach (var m in new[] { "Awake", "OnEnable" }) Call(c, m);
            return c;
        }
        internal static void Call(object o, string method)
        {
            for (var t = o.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
            {
                var mi = t.GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (mi != null && mi.GetParameters().Length == 0) { mi.Invoke(o, null); return; }
            }
        }
        public T GetComponent<T>() { foreach (var c in components) if (c is T t) return t; return default; }
        public T[] GetComponentsInChildren<T>(bool includeInactive = false)
        {
            var list = new List<T>();
            void Walk(Transform tr)
            {
                if (!includeInactive && !tr.gameObject.activeSelf) return;
                foreach (var c in tr.gameObject.components) if (c is T t) list.Add(t);
                foreach (var ch in tr.children) Walk(ch);
            }
            Walk(transform);
            return list.ToArray();
        }
        // like Unity: switching an object on/off runs OnEnable / OnDisable on its scripts (and on its active children's)
        public void SetActive(bool b)
        {
            if (active == b) return;
            bool was = activeInHierarchy;
            active = b;
            if (RunLifecycle && was != activeInHierarchy) Toggle(this, b, true);
        }
        static void Toggle(GameObject g, bool on, bool root)
        {
            if (!root && !g.active) return;
            foreach (var mb in g.components.OfType<MonoBehaviour>().ToArray()) Call(mb, on ? "OnEnable" : "OnDisable");
            foreach (var ch in g.transform.children.ToArray()) Toggle(ch.gameObject, on, false);
        }
        public bool activeSelf => active;
        public bool activeInHierarchy { get { for (var t = transform; !ReferenceEquals(t, null); t = t.parent) if (!t.gameObject.active) return false; return true; } }
        public static GameObject CreatePrimitive(PrimitiveType t)
        {
            var g = new GameObject(t.ToString()) { primitive = t };
            g.components.Add(new MeshRenderer { gameObject = g });
            var ext = t == PrimitiveType.Cylinder || t == PrimitiveType.Capsule ? new Vector3(1, 2, 1) : Vector3.one; // Unity's primitive meshes
            g.components.Add(new MeshFilter { gameObject = g, sharedMesh = new Mesh { bounds = new Bounds(Vector3.zero, ext) } });
            g.components.Add(t == PrimitiveType.Cube ? new BoxCollider { gameObject = g } : (Collider)new SphereCollider { gameObject = g });
            return g;
        }
    }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public enum Space { World, Self }

    public class Transform : Component, IEnumerable
    {
        internal Transform parent_;
        internal readonly List<Transform> children = new List<Transform>();
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public Transform parent => parent_;
        public int childCount => children.Count;
        public Transform GetChild(int i) => children[i];
        public IEnumerator GetEnumerator() => children.GetEnumerator();
        public Transform Find(string n) { foreach (var c in children) if (c.gameObject.name == n) return c; return null; }

        public void SetParent(Transform p) { SetParent(p, true); }
        public void SetParent(Transform p, bool worldStays)
        {
            Vector3 wp = position; Quaternion wr = rotation;
            if (!ReferenceEquals(parent_, null)) parent_.children.Remove(this);
            parent_ = p;
            if (!ReferenceEquals(p, null)) p.children.Add(this);
            if (worldStays) { position = wp; rotation = wr; }
        }

        public Matrix4x4 localToWorldMatrix
        {
            get
            {
                var m = Matrix4x4.TRS(localPosition, localRotation, localScale);
                return ReferenceEquals(parent_, null) ? m : parent_.localToWorldMatrix * m;
            }
        }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;

        public Vector3 position
        {
            get => ReferenceEquals(parent_, null) ? localPosition : parent_.localToWorldMatrix.MultiplyPoint3x4(localPosition);
            set => localPosition = ReferenceEquals(parent_, null) ? value : parent_.worldToLocalMatrix.MultiplyPoint3x4(value);
        }
        public Quaternion rotation
        {
            get => ReferenceEquals(parent_, null) ? localRotation : parent_.rotation * localRotation;
            set => localRotation = ReferenceEquals(parent_, null) ? value : Quaternion.Inverse(parent_.rotation) * value;
        }
        public Vector3 localEulerAngles { get => localRotation.eulerAngles; set => localRotation = Quaternion.Euler(value); }
        public Vector3 eulerAngles { get => rotation.eulerAngles; set => rotation = Quaternion.Euler(value); }
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 lossyScale { get { var s = localScale; for (var t = parent_; !ReferenceEquals(t, null); t = t.parent_) s = Vector3.Scale(s, t.localScale); return s; } }

        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 InverseTransformPoint(Vector3 p) => worldToLocalMatrix.MultiplyPoint3x4(p);
        public Vector3 TransformVector(Vector3 v) => TransformPoint(v) - TransformPoint(Vector3.zero);
        public bool IsChildOf(Transform p) { for (var t = this; t != null; t = t.parent) if (t == p) return true; return false; }
        public Vector3 TransformDirection(Vector3 d) => rotation * d;
        public Vector3 InverseTransformDirection(Vector3 d) => Quaternion.Inverse(rotation) * d;
        public void Rotate(float x, float y, float z, Space s) { var q = Quaternion.Euler(x, y, z); if (s == Space.Self) localRotation = localRotation * q; else rotation = q * rotation; }
        public void Rotate(float x, float y, float z) { Rotate(x, y, z, Space.Self); }
        public void Rotate(Vector3 e) { Rotate(e.x, e.y, e.z, Space.Self); }
    }

    public class Collider : Component { public bool enabled = true; }
    public class BoxCollider : Collider { public Vector3 size = Vector3.one, center; }
    public class SphereCollider : Collider { public float radius = 0.5f; }
    public class CharacterController : Collider
    {
        public float height, radius, stepOffset; public Vector3 center; public bool isGrounded;
        public CollisionFlags Move(Vector3 m) { var p = transform.position + m; isGrounded = p.y <= 0.05f && p.y > -1f; if (isGrounded) p.y = 0.05f; transform.position = p; return 0; } // well below the ground = fell through
    }
    public enum CollisionFlags { None }

    public class Renderer : Component
    {
        public bool enabled = true;
        public Material sharedMaterial;
        public Material[] sharedMaterials { get => sharedMaterial != null ? new[] { sharedMaterial } : new Material[0]; set { sharedMaterial = value != null && value.Length > 0 ? value[0] : null; } }
        public Rendering.ShadowCastingMode shadowCastingMode = Rendering.ShadowCastingMode.On;
        public MaterialPropertyBlock block; public void SetPropertyBlock(MaterialPropertyBlock b) { block = b; }
        // world AABB of the primitive mesh (unit cube / sphere, cylinder is 2 tall)
        public Bounds bounds
        {
            get
            {
                var m = transform.localToWorldMatrix;
                float hy = gameObject.primitive == PrimitiveType.Cylinder || gameObject.primitive == PrimitiveType.Capsule ? 1f : 0.5f;
                var b = new Bounds(m.MultiplyPoint3x4(Vector3.zero), Vector3.zero);
                for (int i = 0; i < 8; i++)
                    b.Encapsulate(m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -hy : hy, (i & 4) == 0 ? -0.5f : 0.5f)));
                return b;
            }
        }
    }
    public class MeshRenderer : Renderer { }
    public class MaterialPropertyBlock { public readonly Dictionary<string, Color> colors = new Dictionary<string, Color>(); public void SetColor(string n, Color c) { colors[n] = c; } public void Clear() { colors.Clear(); } }
    public class AudioListener : Behaviour { }
    public class Camera : Behaviour
    {
        public static Camera main; public CameraClearFlags clearFlags; public float fieldOfView, farClipPlane, nearClipPlane = 0.3f; public Color backgroundColor; public bool allowHDR, allowMSAA;
        public Ray ScreenPointToRay(Vector3 p) => new Ray(new Vector3(0, 20, 0), Vector3.down); public Vector3 WorldToScreenPoint(Vector3 p) => new Vector3(640 + p.x * 10, 360 + p.z * 5, 10);
    }
    public enum CameraClearFlags { Skybox, SolidColor }
    public class Light : Behaviour { public LightType type; public Color color; public float range, intensity, shadowStrength = 1f; public LightShadows shadows; public LightRenderMode renderMode; }
    public enum LightRenderMode { Auto, ForcePixel, ForceVertex }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public class Shader : Object { public bool isSupported = true; public static Shader Find(string n) => new Shader { name = n }; }
    public class Material : Object
    { public Texture mainTexture; public bool enableInstancing;
        readonly Dictionary<string, float> floats = new Dictionary<string, float>();
        public readonly HashSet<string> keywords = new HashSet<string>();
        public Material(Shader s) { shader = s; }
        public Material(Material m) { color = m.color; name = m.name; shader = m.shader; mainTexture = m.mainTexture; }
        public Shader shader;
        public Color color; public MaterialGlobalIlluminationFlags globalIlluminationFlags; public int renderQueue = 2000;
        public bool HasProperty(string n) => n == "_Glossiness";
        public void SetFloat(string n, float v) { floats[n] = v; } public void SetInt(string n, int v) { floats[n] = v; }
        public float GetFloat(string n) => floats.TryGetValue(n, out var v) ? v : 0;
        public void SetColor(string n, Color c) { } public bool IsKeywordEnabled(string k) => keywords.Contains(k); public void EnableKeyword(string k) { keywords.Add(k); } public void DisableKeyword(string k) { keywords.Remove(k); }
        public void SetOverrideTag(string t, string v) { } public void SetShaderPassEnabled(string p, bool e) { }
    }
    [Flags] public enum MaterialGlobalIlluminationFlags { None, RealtimeEmissive }
    public class Texture : Object { public virtual int width => 0; public virtual int height => 0; }
    public class Texture2D : Texture
    {
        public Texture2D(int w, int h) { } public Texture2D(int w, int h, TextureFormat f, bool mip) { } public static Texture2D whiteTexture;
        public void SetPixel(int x, int y, Color c) { } public void Apply() { } public TextureWrapMode wrapMode; public FilterMode filterMode;
    }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear }
    public static class RenderSettings { public static Color ambientLight, fogColor, ambientSkyColor, ambientEquatorColor, ambientGroundColor; public static Rendering.AmbientMode ambientMode; public static bool fog; public static FogMode fogMode; public static float fogStartDistance, fogEndDistance; }
    public enum FogMode { Linear, Exponential }
    public class Mesh : Object { public bool isReadable = true; public Bounds bounds = new Bounds(Vector3.zero, Vector3.one); }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public static class StaticBatchingUtility { public static void Combine(GameObject[] gos, GameObject root) { } public static void Combine(GameObject root) { } }
    public static class QualitySettings { public static float shadowDistance; public static int antiAliasing, pixelLightCount; public static void SetQualityLevel(int i, bool b) { } }
    public static class PlayerPrefs
    {
        static readonly System.Collections.Generic.Dictionary<string, object> store = new System.Collections.Generic.Dictionary<string, object>();
        public static int GetInt(string k, int d) => store.TryGetValue(k, out var v) && v is int i ? i : d; public static void SetInt(string k, int v) { store[k] = v; }
        public static float GetFloat(string k, float d) => store.TryGetValue(k, out var v) && v is float f ? f : d; public static void SetFloat(string k, float v) { store[k] = v; } public static void Save() { }
        public static string GetString(string k, string d) => store.TryGetValue(k, out var v) && v is string s2 ? s2 : d; public static void SetString(string k, string v) { store[k] = v; }
    }
    public class AudioClip : Object { public static AudioClip Create(string n, int len, int ch, int freq, bool stream) => new AudioClip { length = (float)len / freq }; public bool SetData(float[] d, int off) => true; public float length; }
    public class Animator : Behaviour { }
    public class SkinnedMeshRenderer : Renderer { public Bounds localBounds; public bool updateWhenOffscreen; public Mesh sharedMesh; }
    public class AudioSource : Behaviour
    {
        public bool playOnAwake, loop, isPlaying; public float spatialBlend, pitch, volume; public AudioClip clip;
        public void PlayOneShot(AudioClip c, float v) { } public void Play() { } public void Stop() { }
    }
    public class Font : Object { public static Font CreateDynamicFontFromOSFont(string[] names, int size) => null; }
    public enum TextClipping { Overflow, Clip }
    public struct Ray
    {
        public Vector3 origin, direction;
        public Ray(Vector3 o, Vector3 d) { origin = o; direction = d.normalized; }
        public Vector3 GetPoint(float d) => origin + direction * d;
    }
    public struct Plane { public Plane(Vector3 n, Vector3 p) { } public bool Raycast(Ray r, out float d) { d = 0; return false; } }
    public struct RaycastHit { public Collider collider; }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public static class Physics
    {
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit h, float max, int mask, QueryTriggerInteraction q) { h = default; return false; }
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit h, float max, int mask) { h = default; return false; }
        public static bool Raycast(Vector3 o, Vector3 d, float max, int mask, QueryTriggerInteraction q) => false;
    }
    public static class Debug { public static void Log(object o) { Console.WriteLine(o); } public static void LogWarning(object o) { Console.WriteLine("WARN " + o); } public static void LogException(Exception e) { Console.WriteLine(e); } public static void LogError(object o) { Console.WriteLine("ERROR " + o); } }
    // like Unity's JsonUtility: public instance fields of [Serializable] classes, arrays, Lists, enums as numbers
    public static class JsonUtility
    {
        static System.Collections.Generic.IEnumerable<System.Reflection.FieldInfo> Fields(Type t) =>
            t.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public).Where(f => !f.IsInitOnly && !f.IsDefined(typeof(NonSerializedAttribute), false));
        public static string ToJson(object o) { var sb = new System.Text.StringBuilder(); Write(sb, o, o.GetType()); return sb.ToString(); }
        static void Write(System.Text.StringBuilder sb, object v, Type t)
        {
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            if (t == typeof(string)) { sb.Append(System.Text.Json.JsonSerializer.Serialize((string)v ?? "")); return; }
            if (t == typeof(bool)) { sb.Append((bool)v ? "true" : "false"); return; }
            if (t.IsEnum) { sb.Append(Convert.ToInt64(v)); return; }
            if (t == typeof(float)) { sb.Append(((float)v).ToString("R", ci)); return; }
            if (t == typeof(double)) { sb.Append(((double)v).ToString("R", ci)); return; }
            if (t.IsPrimitive || t == typeof(decimal)) { sb.Append(Convert.ToString(v, ci)); return; }
            var et = t.IsArray ? t.GetElementType() : t.IsGenericType && t.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>) ? t.GetGenericArguments()[0] : null;
            if (et != null)
            {
                sb.Append('['); bool first = true;
                if (v != null) foreach (var x in (System.Collections.IEnumerable)v) { if (!first) sb.Append(','); first = false; Write(sb, x ?? Activator.CreateInstance(et), et); }
                sb.Append(']'); return;
            }
            sb.Append('{'); bool f1 = true;
            if (v == null) v = Activator.CreateInstance(t);
            foreach (var f in Fields(t)) { if (!f1) sb.Append(','); f1 = false; sb.Append('"').Append(f.Name).Append("\":"); Write(sb, f.GetValue(v), f.FieldType); }
            sb.Append('}');
        }
        public static T FromJson<T>(string s)
        {
            if (string.IsNullOrEmpty(s)) return default;
            try { return (T)Read(System.Text.Json.Nodes.JsonNode.Parse(s), typeof(T), null); } catch (System.Text.Json.JsonException e) { throw new ArgumentException(e.Message); }
        }
        static object Read(System.Text.Json.Nodes.JsonNode n, Type t, object into)
        {
            if (n == null) return t.IsValueType ? Activator.CreateInstance(t) : null;
            if (t == typeof(string)) return n.GetValue<string>();
            if (t == typeof(bool)) return n.GetValue<bool>();
            if (t.IsEnum) return Enum.ToObject(t, n.GetValue<long>());
            if (t == typeof(long)) return long.Parse(n.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture);
            if (t.IsPrimitive) return Convert.ChangeType(double.Parse(n.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture), t, System.Globalization.CultureInfo.InvariantCulture);
            if (t.IsArray)
            {
                var a = n.AsArray(); var arr = Array.CreateInstance(t.GetElementType(), a.Count);
                for (int i = 0; i < a.Count; i++) arr.SetValue(Read(a[i], t.GetElementType(), null), i);
                return arr;
            }
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>))
            {
                var list = (System.Collections.IList)Activator.CreateInstance(t);
                foreach (var x in n.AsArray()) list.Add(Read(x, t.GetGenericArguments()[0], null));
                return list;
            }
            var o = into ?? Activator.CreateInstance(t); var obj = n.AsObject();
            foreach (var f in Fields(t)) if (obj.TryGetPropertyValue(f.Name, out var c)) f.SetValue(o, Read(c, f.FieldType, null));
            return o;
        }
    }
    public static class Application { public static bool isMobilePlatform; public static string persistentDataPath = System.IO.Directory.CreateDirectory(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sc_test_" + Environment.ProcessId)).FullName; /* a fresh save folder per test run */ public static int targetFrameRate; public static void Quit() { }
        public static string version = "0.0", unityVersion = "6000.6"; public static RuntimePlatform platform = RuntimePlatform.LinuxPlayer;
        public static List<string> opened = new List<string>(); public static void OpenURL(string u) { opened.Add(u); }
        public static event LogCallback logMessageReceived; public static void FireLog(string c, string st, LogType t) => logMessageReceived?.Invoke(c, st, t); }
    public delegate void LogCallback(string condition, string stackTrace, LogType type);
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public enum RuntimePlatform { WindowsPlayer, OSXPlayer, LinuxPlayer, Android, IPhonePlayer, WindowsEditor, OSXEditor, LinuxEditor }
    public static class SystemInfo { public static string deviceModel = "Test PC", operatingSystem = "Linux", graphicsDeviceName = "none"; public static int systemMemorySize = 8000; }
    public static class Screen { public static int width = 1280, height = 720; }
    public static class Time { public static float deltaTime = 1f / 60f, time, realtimeSinceStartup, unscaledDeltaTime = 1f / 60f, unscaledTime; public static int frameCount; public static float timeSinceLevelLoad => time; }
    public static class Random
    {
        static System.Random r = new System.Random(1);
        public static void InitState(int s) { r = new System.Random(s); }
        public static float Range(float a, float b) => a + (float)r.NextDouble() * (b - a);
        public static int Range(int a, int b) => b <= a ? a : r.Next(a, b);
        public static float value => (float)r.NextDouble();
        public static Vector3 insideUnitSphere => new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f)) * 0.57f;
        public static Quaternion rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
    }

    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Epsilon = 1e-45f;
        public static float Abs(float f) => Math.Abs(f); public static int Abs(int f) => Math.Abs(f);
        public static int CeilToInt(float f) => (int)Math.Ceiling(f); public static int FloorToInt(float f) => (int)Math.Floor(f); public static float Floor(float f) => (float)Math.Floor(f); public static int RoundToInt(float f) => (int)Math.Round(f);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Cos(float f) => (float)Math.Cos(f); public static float Sin(float f) => (float)Math.Sin(f); public static float Tan(float f) => (float)Math.Tan(f);
        public static float Exp(float f) => (float)Math.Exp(f); public static float Sqrt(float f) => (float)Math.Sqrt(f); public static float Round(float f) => (float)Math.Round(f);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a)); public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3 - 2 * t); return a + (b - a) * t; }
        public static float Max(float a, float b) => Math.Max(a, b); public static int Max(int a, int b) => Math.Max(a, b); public static float Min(float a, float b) => Math.Min(a, b); public static int Min(int a, int b) => Math.Min(a, b);
        public static float PerlinNoise(float x, float y) => 0.5f; public static float Pow(float a, float b) => (float)Math.Pow(a, b); public static float Repeat(float t, float l) => t - (float)Math.Floor(t / l) * l;
        public static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static float PingPong(float t, float l) { t = Repeat(t, l * 2); return l - Math.Abs(t - l); }
        public static float Atan2(float y, float x) => (float)Math.Atan2(y, x); public static float Sign(float f) => f >= 0 ? 1f : -1f;
        public static bool Approximately(float a, float b) => Math.Abs(a - b) < 1e-5f;
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); if (d > 180f) d -= 360f; return d; }
        public static float LerpAngle(float a, float b, float t) { float d = DeltaAngle(a, b); return a + d * Clamp01(t); }
    }

    public struct Vector2
    {
        public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => (float)Math.Sqrt(x * x + y * y); public float sqrMagnitude => x * x + y * y; public static Vector2 zero => default; public static Vector2 up => new Vector2(0, 1); public static Vector2 down => new Vector2(0, -1); public static Vector2 left => new Vector2(-1, 0); public static Vector2 right => new Vector2(1, 0);
        public Vector2 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector2 ClampMagnitude(Vector2 v, float m) => v.magnitude > m ? v.normalized * m : v; public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b); public static Vector2 operator /(Vector2 a, float b) => new Vector2(a.x / b, a.y / b);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y); public static implicit operator Vector3(Vector2 v) => new Vector3(v.x, v.y, 0);
        public static bool operator ==(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector2 a, Vector2 b) => !(a == b);
        public override bool Equals(object o) => o is Vector2 v && v == this; public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode();
        public static float Dot(Vector2 a, Vector2 b) => a.x * b.x + a.y * b.y;
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = t < 0 ? 0 : t > 1 ? 1 : t; return new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t); }
    }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z); public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 back => new Vector3(0, 0, -1);
        public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 right => new Vector3(1, 0, 0);
        public static float Angle(Vector3 a, Vector3 b) { float d = a.magnitude * b.magnitude; return d < 1e-6f ? 0f : (float)(Math.Acos(Math.Max(-1.0, Math.Min(1.0, Dot(a, b) / d))) * 180.0 / Math.PI); }
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude; public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t)
        {
            t = Mathf.Clamp01(t);
            float ma = a.magnitude, mb = b.magnitude;
            if (ma < 1e-6f || mb < 1e-6f) return Lerp(a, b, t);
            Vector3 an = a / ma, bn = b / mb;
            float d = Mathf.Clamp(Dot(an, bn), -1f, 1f), th = (float)System.Math.Acos(d);
            if (th < 1e-4f) return Lerp(a, b, t);
            Vector3 rel = bn - an * d;
            if (rel.sqrMagnitude < 1e-8f) { rel = Cross(an, Vector3.up); if (rel.sqrMagnitude < 1e-8f) rel = Cross(an, Vector3.right); }
            rel = rel.normalized;
            return (an * Mathf.Cos(th * t) + rel * Mathf.Sin(th * t)) * (ma + (mb - ma) * t);
        }
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 ClampMagnitude(Vector3 v, float m) => v.magnitude > m ? v.normalized * m : v;
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) { var v = b - a; float m = v.magnitude; return m <= d || m == 0 ? b : a + v / m * d; }
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Math.Min(a.x, b.x), Math.Min(a.y, b.y), Math.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Math.Max(a.x, b.x), Math.Max(a.y, b.y), Math.Max(a.z, b.z));
        public float this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b); public static Vector3 operator *(float b, Vector3 a) => a * b; public static Vector3 operator /(Vector3 a, float b) => new Vector3(a.x / b, a.y / b, a.z / b);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object o) => o is Vector3 v && v == this; public override int GetHashCode() => x.GetHashCode() ^ y.GetHashCode() ^ z.GetHashCode();
        public override string ToString() => $"({x:0.00}, {y:0.00}, {z:0.00})";
    }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        static Quaternion Axis(Vector3 a, float deg) { float h = deg * Mathf.Deg2Rad / 2, s = (float)Math.Sin(h); a = a.normalized; return new Quaternion(a.x * s, a.y * s, a.z * s, (float)Math.Cos(h)); }
        public static Quaternion AngleAxis(float deg, Vector3 axis) => Axis(axis, deg);
        public static float Angle(Quaternion a, Quaternion b) { float d = Math.Min(1f, Math.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w)); return (float)(Math.Acos(d) * 2.0 * 180.0 / Math.PI); }
        // Unity order: z, then x, then y
        public static Quaternion Euler(float x, float y, float z) => Axis(Vector3.up, y) * Axis(Vector3.right, x) * Axis(Vector3.forward, z);
        public static Quaternion Euler(Vector3 v) => Euler(v.x, v.y, v.z);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
            a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            var t = Vector3.Cross(u, v) * 2f;
            return v + t * q.w + Vector3.Cross(u, t);
        }
        public static Quaternion Inverse(Quaternion q) { float n = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w; return new Quaternion(-q.x / n, -q.y / n, -q.z / n, q.w / n); }
        public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t);
            float d = Dot(a, b);
            if (d < 0) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            if (d > 0.9995f) return Norm(new Quaternion(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t, a.w + (b.w - a.w) * t));
            float th = (float)Math.Acos(d), s = (float)Math.Sin(th), wa = (float)Math.Sin((1 - t) * th) / s, wb = (float)Math.Sin(t * th) / s;
            return new Quaternion(a.x * wa + b.x * wb, a.y * wa + b.y * wb, a.z * wa + b.z * wb, a.w * wa + b.w * wb);
        }
        static Quaternion Norm(Quaternion q) { float n = (float)Math.Sqrt(Dot(q, q)); return new Quaternion(q.x / n, q.y / n, q.z / n, q.w / n); }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized;
            if (f.sqrMagnitude < 1e-8f) return identity;
            var r = Vector3.Cross(up, f).normalized;
            if (r.sqrMagnitude < 1e-8f) r = Vector3.right;
            var u = Vector3.Cross(f, r);
            float m00 = r.x, m01 = u.x, m02 = f.x, m10 = r.y, m11 = u.y, m12 = f.y, m20 = r.z, m21 = u.z, m22 = f.z, tr = m00 + m11 + m22;
            if (tr > 0) { float s = (float)Math.Sqrt(tr + 1) * 2; return new Quaternion((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, 0.25f * s); }
            if (m00 > m11 && m00 > m22) { float s = (float)Math.Sqrt(1 + m00 - m11 - m22) * 2; return new Quaternion(0.25f * s, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); }
            if (m11 > m22) { float s = (float)Math.Sqrt(1 + m11 - m00 - m22) * 2; return new Quaternion((m01 + m10) / s, 0.25f * s, (m12 + m21) / s, (m02 - m20) / s); }
            { float s = (float)Math.Sqrt(1 + m22 - m00 - m11) * 2; return new Quaternion((m02 + m20) / s, (m12 + m21) / s, 0.25f * s, (m10 - m01) / s); }
        }
        public Vector3 eulerAngles
        {
            get
            {
                // inverse of Euler(): q = Ry * Rx * Rz
                var fwd = this * Vector3.forward; var upv = this * Vector3.up;
                float x = (float)Math.Asin(Mathf.Clamp(-fwd.y, -1, 1)) * Mathf.Rad2Deg;
                float y = (float)Math.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg;
                var noZ = Euler(x, y, 0);
                var upNoZ = noZ * Vector3.up; var rightNoZ = noZ * Vector3.right;
                float z = (float)Math.Atan2(-Vector3.Dot(upv, rightNoZ), Vector3.Dot(upv, upNoZ)) * Mathf.Rad2Deg;
                return new Vector3(Mathf.Repeat(x, 360), Mathf.Repeat(y, 360), Mathf.Repeat(z, 360));
            }
        }
    }

    public struct Matrix4x4
    {
        public float[] m; // row-major 4x4
        static Matrix4x4 New() => new Matrix4x4 { m = new float[16] };
        public static Matrix4x4 identity { get { var r = New(); r.m[0] = r.m[5] = r.m[10] = r.m[15] = 1; return r; } }
        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s)
        {
            var r = New();
            var cx = q * Vector3.right * s.x; var cy = q * Vector3.up * s.y; var cz = q * Vector3.forward * s.z;
            r.m[0] = cx.x; r.m[1] = cy.x; r.m[2] = cz.x; r.m[3] = p.x;
            r.m[4] = cx.y; r.m[5] = cy.y; r.m[6] = cz.y; r.m[7] = p.y;
            r.m[8] = cx.z; r.m[9] = cy.z; r.m[10] = cz.z; r.m[11] = p.z;
            r.m[15] = 1;
            return r;
        }
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b)
        {
            var r = New();
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { float v = 0; for (int k = 0; k < 4; k++) v += a.m[i * 4 + k] * b.m[k * 4 + j]; r.m[i * 4 + j] = v; }
            return r;
        }
        public Vector3 MultiplyPoint3x4(Vector3 p) => new Vector3(m[0] * p.x + m[1] * p.y + m[2] * p.z + m[3], m[4] * p.x + m[5] * p.y + m[6] * p.z + m[7], m[8] * p.x + m[9] * p.y + m[10] * p.z + m[11]);
        public Matrix4x4 inverse
        {
            get
            {
                // general 3x4 affine inverse
                var r = New();
                float a = m[0], b = m[1], c = m[2], d = m[4], e = m[5], f = m[6], g = m[8], h = m[9], i = m[10];
                float A = e * i - f * h, B = -(d * i - f * g), C = d * h - e * g, det = a * A + b * B + c * C;
                if (Math.Abs(det) < 1e-12f) return identity;
                float inv = 1f / det;
                r.m[0] = A * inv; r.m[1] = -(b * i - c * h) * inv; r.m[2] = (b * f - c * e) * inv;
                r.m[4] = B * inv; r.m[5] = (a * i - c * g) * inv; r.m[6] = -(a * f - c * d) * inv;
                r.m[8] = C * inv; r.m[9] = -(a * h - b * g) * inv; r.m[10] = (a * e - b * d) * inv;
                r.m[3] = -(r.m[0] * m[3] + r.m[1] * m[7] + r.m[2] * m[11]);
                r.m[7] = -(r.m[4] * m[3] + r.m[5] * m[7] + r.m[6] * m[11]);
                r.m[11] = -(r.m[8] * m[3] + r.m[9] * m[7] + r.m[10] * m[11]);
                r.m[15] = 1;
                return r;
            }
        }
    }

    public struct Bounds
    {
        public Vector3 center, extents;
        public Bounds(Vector3 c, Vector3 size) { center = c; extents = size / 2; }
        public Vector3 size => extents * 2; public Vector3 min => center - extents; public Vector3 max => center + extents;
        public void Encapsulate(Vector3 p) { var mn = Vector3.Min(min, p); var mx = Vector3.Max(max, p); center = (mn + mx) / 2; extents = (mx - mn) / 2; }
        public void Encapsulate(Bounds b) { Encapsulate(b.min); Encapsulate(b.max); }
        public void Expand(float amount) { extents += Vector3.one * (amount / 2); }
        public bool Contains(Vector3 p) { var a = min; var b = max; return p.x >= a.x && p.x <= b.x && p.y >= a.y && p.y <= b.y && p.z >= a.z && p.z <= b.z; }
        public bool IntersectRay(Ray r, out float dist)
        {
            float tmin = float.NegativeInfinity, tmax = float.PositiveInfinity; var a = min; var b = max;
            for (int i = 0; i < 3; i++)
            {
                float o = r.origin[i], d = r.direction[i];
                if (Math.Abs(d) < 1e-8f) { if (o < a[i] || o > b[i]) { dist = 0; return false; } continue; }
                float t1 = (a[i] - o) / d, t2 = (b[i] - o) / d;
                if (t1 > t2) { var t = t1; t1 = t2; t2 = t; }
                tmin = Math.Max(tmin, t1); tmax = Math.Min(tmax, t2);
            }
            dist = Math.Max(0, tmin);
            return tmax >= Math.Max(0, tmin);
        }
    }

    public struct Rect
    {
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float x, y, width, height; public float xMax => x + width; public float yMax => y + height; public Vector2 center => new Vector2(x + width / 2, y + height / 2);
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax;
    }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; } public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public static void RGBToHSV(Color c, out float H, out float S, out float V)
        {
            float mx = Math.Max(c.r, Math.Max(c.g, c.b)), mn = Math.Min(c.r, Math.Min(c.g, c.b)), d = mx - mn;
            V = mx; S = mx <= 0 ? 0 : d / mx;
            if (d <= 0) { H = 0; return; }
            float h = mx == c.r ? (c.g - c.b) / d + (c.g < c.b ? 6 : 0) : mx == c.g ? (c.b - c.r) / d + 2 : (c.r - c.g) / d + 4;
            H = h / 6f;
        }
        public static Color HSVToRGB(float H, float S, float V)
        {
            float h = (H - (float)Math.Floor(H)) * 6f; int i = (int)Math.Floor(h); float f = h - i;
            float p = V * (1 - S), q = V * (1 - S * f), t = V * (1 - S * (1 - f));
            switch (i % 6) { case 0: return new Color(V, t, p); case 1: return new Color(q, V, p); case 2: return new Color(p, V, t); case 3: return new Color(p, q, V); case 4: return new Color(t, p, V); default: return new Color(V, p, q); }
        }
        public static Color operator *(Color a, float b) => new Color(a.r * b, a.g * b, a.b * b, a.a * b); public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
        public static implicit operator Color32(Color c) => default;
    }
    public struct Color32 { }
    public static class ColorUtility
    {
        public static string ToHtmlStringRGBA(Color c) => $"{(int)(c.r * 255):X2}{(int)(c.g * 255):X2}{(int)(c.b * 255):X2}{(int)(c.a * 255):X2}";
        public static bool TryParseHtmlString(string s, out Color c)
        {
            s = s.TrimStart('#');
            int v = Convert.ToInt32(s.Substring(0, 6), 16);
            c = new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, s.Length >= 8 ? Convert.ToInt32(s.Substring(6, 2), 16) / 255f : 1f);
            return true;
        }
    }
    public enum KeyCode { None, Alpha0, Alpha7, Alpha8, Alpha9, LeftShift, RightShift, F9, J, T, Alpha6, C, R, H, Backspace, Tab, Return, Escape, Space, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, A, B, D, E, F, G, I, M, Q, S, W, UpArrow, DownArrow, RightArrow, LeftArrow, F1, X, JoystickButton0, JoystickButton1, JoystickButton2, JoystickButton3, JoystickButton4, JoystickButton5, JoystickButton6, JoystickButton7, JoystickButton8, JoystickButton9, K, L, P, Alpha }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public struct Touch { public int fingerId; public Vector2 position; public TouchPhase phase; }
    public static class Cursor { public static bool visible = true; }
    public static class Input
    {
        public static readonly System.Collections.Generic.HashSet<KeyCode> held = new System.Collections.Generic.HashSet<KeyCode>(), pressed = new System.Collections.Generic.HashSet<KeyCode>();
        public static bool GetKey(KeyCode k) => held.Contains(k) || pressed.Contains(k); public static bool GetKeyDown(KeyCode k) => pressed.Contains(k);
        public static bool GetMouseButton(int b) => false; public static bool GetMouseButtonDown(int b) => false; public static bool GetMouseButtonUp(int b) => false;
        public static Vector3 mousePosition; public static Vector2 mouseScrollDelta; public static int touchCount; public static Touch GetTouch(int i) => default;
    }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int o) { } }
    public class TextAreaAttribute : Attribute { }
    public static class Resources
    {
        public static readonly System.Collections.Generic.Dictionary<string, Object> Fake = new System.Collections.Generic.Dictionary<string, Object>(); // tests put stand-in assets here
        public static readonly System.Collections.Generic.HashSet<string> Asked = new System.Collections.Generic.HashSet<string>(); // every path the game loads (v0.42: checked against the files)
        public static T Load<T>(string p) where T : Object { Asked.Add(p); return Fake.TryGetValue(p, out var o) ? o as T : default; }
    }
    public class GUIUtility { public static string systemCopyBuffer; public static void RotateAroundPivot(float angle, Vector2 pivot) { } public static void ExitGUI() { throw new ExitGUIException(); } public static Vector2 GUIToScreenPoint(Vector2 p) => p; public static Vector2 ScreenToGUIPoint(Vector2 p) => p; }
    public class ExitGUIException : Exception { }

    // IMGUI
    public enum EventType { Repaint, Layout, MouseDown, MouseDrag, MouseUp, ScrollWheel, Used }
    public class Event
    {
        // like Unity: the first button under the mouse claims the press (its control id), and only that button fires on release
        static Event cur; public static Event current { get => cur; set { cur = value; GUI.ids = 0; if (value != null && value.type == EventType.MouseDown) GUI.hot = (null, -1); } }
        public EventType type; public Vector2 mousePosition, delta; public void Use() { type = EventType.Used; }
    }
    public enum TextAnchor { MiddleCenter, UpperLeft, UpperRight, UpperCenter, MiddleLeft, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
    public class RectOffset { public RectOffset(int l, int r, int t, int b) { } }
    public class GUIStyleState { public Texture2D background; public Color textColor; }
    public class GUIStyle
    {
        public GUIStyle() { }
        public GUIStyle(GUIStyle o) { if (o == null) return; fontSize = o.fontSize; wordWrap = o.wordWrap; richText = o.richText; fontStyle = o.fontStyle; alignment = o.alignment; normal.textColor = o.normal.textColor; font = o.font; clipping = o.clipping; }
        public GUIStyleState normal = new GUIStyleState(), hover = new GUIStyleState(), active = new GUIStyleState(), focused = new GUIStyleState(), onNormal = new GUIStyleState(), onHover = new GUIStyleState(); public RectOffset border, padding; public int fontSize; public bool wordWrap, richText; public FontStyle fontStyle; public TextAnchor alignment; public Font font; public TextClipping clipping;
        public static GUIStyle none;
    }
    public class GUISkin { public GUIStyle box, label, button; }
    public class GUIContent { public static GUIContent none; }
    public class GUILayoutOption { public int k; public float v; public GUILayoutOption(int k, float v) { this.k = k; this.v = v; } }
    public static class GUI
    {
        public static string TextArea(Rect r, string text, GUIStyle st) => text; public static string TextField(Rect r, string text, GUIStyle st) => text;
        public static GUISkin skin; public static Color color; public static int depth; public static bool enabled; public static Matrix4x4 matrix;
        public static void Box(Rect r, GUIContent c, GUIStyle s) { }
        // like Unity: a button "fires" on the mouse-up inside it (the tests send clicks this way)
        public static int ids; public static (object, int) hot = (null, -1); public static object owner;
        public static bool Clicked(Rect r)
        {
            var e = Event.current; if (e == null) return false;
            int id = ids++;
            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition)) { hot = (owner, id); e.Use(); return false; }
            if (e.type == EventType.MouseUp && hot.Item2 >= 0) { bool mine = Equals(hot, (owner, id)); if (mine) { hot = (null, -1); e.Use(); } return mine && r.Contains(e.mousePosition); }
            if (e.type == EventType.MouseUp && r.Contains(e.mousePosition)) { e.Use(); return true; } // a release with no press seen (old tests)
            return false;
        }
        public static bool Button(Rect r, string t, GUIStyle s) => Clicked(r); public static bool Button(Rect r, GUIContent c, GUIStyle s) => Clicked(r);
        public static void Label(Rect r, string t) { }
        public static void Label(Rect r, string t, GUIStyle s)
        {
            if (Rec == null || s == null) return;
            var c = s.normal.textColor;
            Rec.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{{\"k\":\"t\",\"r\":[{0},{1},{2},{3}],\"m\":{4},\"c\":[{5},{6},{7},{8}],\"fs\":{9},\"b\":{10},\"i\":{11},\"al\":\"{12}\",\"ww\":{13},\"s\":{14}}}",
                r.x, r.y, r.width, r.height, M(), c.r, c.g, c.b, c.a, s.fontSize, s.fontStyle == FontStyle.Bold || s.fontStyle == FontStyle.BoldAndItalic ? "true" : "false",
                s.fontStyle == FontStyle.Italic || s.fontStyle == FontStyle.BoldAndItalic ? "true" : "false", s.alignment, s.wordWrap ? "true" : "false", Json(t)));
        }
        public static void DrawTexture(Rect r, Texture t) { }
        public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool alpha, float aspect, Color c, float bw, float br)
        {
            if (Rec == null) return;
            Rec.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{{\"k\":\"r\",\"r\":[{0},{1},{2},{3}],\"m\":{4},\"c\":[{5},{6},{7},{8}],\"bw\":{9},\"br\":{10},\"g\":{11}}}",
                r.x, r.y, r.width, r.height, M(), c.r, c.g, c.b, c.a, bw, br, t != null && t != Texture2D.whiteTexture ? "true" : "false"));
        }
        // the tests can record every draw call to look at the UI outside Unity
        public static System.Collections.Generic.List<string> Rec;
        static string M()
        {
            var a = matrix.m;
            if (a == null) return "[1,0,0,1,0,0]";
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "[{0},{1},{2},{3},{4},{5}]", a[0], a[4], a[1], a[5], a[3], a[7]);
        }
        static string Json(string t) => "\"" + (t ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";
    }
    // a small layout engine, so layout buttons get real rects the tests can click
    public static class GUILayout
    {
        public class Frame { public float x0, y0, w, x, y, maxH, maxW, h = 1080; public bool horiz; }
        static readonly System.Collections.Generic.List<Frame> stack = new System.Collections.Generic.List<Frame>();
        public static void Reset() { stack.Clear(); }
        // Unity's rule: each event is drawn after its own Layout pass, and has to ask for the same layout controls
        // in the same groups. Asking for more than Layout recorded throws (a classic real-Unity-only bug).
        class LGroup { public System.Collections.Generic.List<object> e = new System.Collections.Generic.List<object>(); }
        static LGroup recRoot; static readonly System.Collections.Generic.List<LGroup> recStack = new System.Collections.Generic.List<LGroup>();
        static readonly System.Collections.Generic.List<(LGroup g, int i)> cur = new System.Collections.Generic.List<(LGroup, int)>();
        public static bool Strict;
        static readonly System.Collections.Generic.Dictionary<object, LGroup> roots = new System.Collections.Generic.Dictionary<object, LGroup>();
        public static void BeginPass(object owner = null)
        {
            recStack.Clear(); cur.Clear(); owner = owner ?? ""; GUI.owner = owner; GUI.ids = 0;
            if (Event.current != null && Event.current.type == EventType.Layout) { recRoot = new LGroup(); roots[owner] = recRoot; recStack.Add(recRoot); }
            else if (roots.TryGetValue(owner, out var r)) cur.Add((r, 0));
        }
        static bool Layout => Event.current != null && Event.current.type == EventType.Layout;
        static void Entry(bool group)
        {
            if (!Strict) return;
            if (Layout) { if (recStack.Count == 0) return; var g = group ? new LGroup() : null; recStack[recStack.Count - 1].e.Add((object)g ?? "c"); if (g != null) recStack.Add(g); return; }
            if (cur.Count == 0) return;
            var (cg, ci) = cur[cur.Count - 1];
            if (ci >= cg.e.Count) throw new ArgumentException($"Getting control {ci}'s position in a group with only {cg.e.Count} controls when doing {Event.current?.type}");
            bool isGroup = cg.e[ci] is LGroup;
            if (isGroup != group) throw new ArgumentException($"GUILayout: Mismatched LayoutGroup.{Event.current?.type}");
            cur[cur.Count - 1] = (cg, ci + 1);
            if (group) cur.Add(((LGroup)cg.e[ci], 0));
        }
        static void EndEntry()
        {
            if (!Strict) return;
            if (Layout) { if (recStack.Count > 1) recStack.RemoveAt(recStack.Count - 1); return; }
            if (cur.Count > 1) cur.RemoveAt(cur.Count - 1);
        }
        static Frame Top { get { if (stack.Count == 0) stack.Add(new Frame { w = 1920 }); return stack[stack.Count - 1]; } }
        static float Opt(GUILayoutOption[] o, int k, float def) { if (o != null) foreach (var x in o) if (x != null && x.k == k) return x.v; return def; }
        internal static Rect Take(float w, float h, GUILayoutOption[] o)
        {
            Entry(false);
            var f = Top;
            float avail = f.horiz ? f.w - (f.x - f.x0) : f.w;
            float rw = Opt(o, 0, Opt(o, 2, 0) > 0 ? Mathf.Max(avail, 1) : w), rh = Opt(o, 1, Opt(o, 3, 0) > 0 ? Mathf.Max(h, f.y0 + f.h - f.y) : h);
            var r = new Rect(f.x, f.y, rw, rh);
            if (f.horiz) { f.x += rw + 4; f.maxH = Mathf.Max(f.maxH, rh); } else { f.y += rh + 4; f.maxW = Mathf.Max(f.maxW, rw); }
            return r;
        }
        static void Push(bool horiz, GUILayoutOption[] o)
        {
            Entry(true);
            var p = Top;
            float w = p.horiz ? Opt(o, 0, 200) : p.w;
            stack.Add(new Frame { x0 = p.x, y0 = p.y, x = p.x, y = p.y, w = w, h = p.y0 + p.h - p.y, horiz = horiz });
        }
        static void Pop()
        {
            EndEntry();
            if (stack.Count < 2) return;
            var f = stack[stack.Count - 1]; stack.RemoveAt(stack.Count - 1);
            var p = Top;
            float usedW = f.horiz ? f.x - f.x0 : Mathf.Max(f.maxW, f.w), usedH = f.horiz ? f.maxH : f.y - f.y0;
            if (p.horiz) { p.x += usedW + 4; p.maxH = Mathf.Max(p.maxH, usedH); } else { p.y += usedH + 4; p.maxW = Mathf.Max(p.maxW, usedW); }
        }
        public static void BeginArea(Rect r) { Entry(true); stack.Add(new Frame { x0 = r.x, y0 = r.y, x = r.x, y = r.y, w = r.width, h = r.height }); }
        public static void EndArea() { EndEntry(); if (stack.Count > 0) stack.RemoveAt(stack.Count - 1); }
        public static void BeginHorizontal(params GUILayoutOption[] o) { Push(true, o); } public static void BeginHorizontal(GUIStyle s, params GUILayoutOption[] o) { Push(true, o); } public static void EndHorizontal() { Pop(); }
        public static void BeginVertical(params GUILayoutOption[] o) { Push(false, o); } public static void EndVertical() { Pop(); }
        public static Vector2 BeginScrollView(Vector2 p, params GUILayoutOption[] o) { Push(false, o); return p; } public static void EndScrollView() { Pop(); }
        public static bool Button(string t, GUIStyle s, params GUILayoutOption[] o) => GUI.Clicked(Take(80, 30, o));
        public static void Label(string t, GUIStyle s, params GUILayoutOption[] o) { Take(10, 20, o); }
        public static void Space(float p) { Entry(false); var f = Top; if (f.horiz) f.x += p; else f.y += p; }
        public static GUILayoutOption Width(float w) => new GUILayoutOption(0, w); public static GUILayoutOption Height(float h) => new GUILayoutOption(1, h);
        public static GUILayoutOption ExpandWidth(bool b) => new GUILayoutOption(2, b ? 1 : 0); public static GUILayoutOption ExpandHeight(bool b) => new GUILayoutOption(3, b ? 1 : 0);
    }
    public static class GUILayoutUtility { public static Rect GetRect(float w, float h, params GUILayoutOption[] o) => GUILayout.Take(w, h, o); }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On }
    public enum AmbientMode { Skybox, Trilight, Flat }
    public enum BlendMode { Zero = 0, One = 1, SrcAlpha = 5, OneMinusSrcAlpha = 10 }
    public enum RenderQueue { Geometry = 2000, Transparent = 3000 }
    public class RenderPipelineAsset : UnityEngine.Object { }
    public static class GraphicsSettings { public static RenderPipelineAsset currentRenderPipeline; }
}

namespace UnityEngine.InputSystem
{
    public enum Key { None, Digit0, Digit7, Digit8, Digit9, LeftShift, RightShift, Backspace, F9, J, T, Digit6, C, R, H, Space, Enter, Tab, Escape, A, B, D, E, F, G, I, M, Q, S, W, Digit1, Digit2, Digit3, Digit4, Digit5, UpArrow, DownArrow, LeftArrow, RightArrow, F1, X }
    public class ButtonControl { public bool isPressed, wasPressedThisFrame, wasReleasedThisFrame; }
    public class KeyControl : ButtonControl { }
    public class Keyboard { public static Keyboard current; public KeyControl this[Key k] => null; }
    public class Vector2Control { public UnityEngine.Vector2 ReadValue() => default; }
    public class Mouse { public static Mouse current; public Vector2Control position, scroll; public ButtonControl leftButton; }
    public enum TouchPhase { None, Began, Moved, Ended, Canceled, Stationary }
    public class TouchPhaseControl { public TouchPhase ReadValue() => 0; }
    public class IntegerControl { public int ReadValue() => 0; }
    public class TouchControl { public TouchPhaseControl phase; public IntegerControl touchId; public Vector2Control position; }
    public class Touchscreen { public static Touchscreen current; public IReadOnlyList<TouchControl> touches; }
    public class DpadControl { public ButtonControl up, down, left, right; }
    public class StickControl : Vector2Control { }
    public class Gamepad
    {
        public static Gamepad current;
        public ButtonControl buttonSouth, buttonEast, buttonWest, buttonNorth, leftShoulder, rightShoulder, leftTrigger, rightTrigger, startButton, selectButton, leftStickButton, rightStickButton;
        public DpadControl dpad; public StickControl leftStick, rightStick;
    }
}

namespace UnityEngine.InputSystem.Controls { internal class _ControlsNamespace { } }
