using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// tiny helper so everything can be built from primitives, works in URP or Built-in
public static class Art
{
    static Shader shader;
    static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

    static Shader Sh
    {
        get
        {
            if (shader == null)
            {
                if (GraphicsSettings.currentRenderPipeline != null) shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
            }
            return shader;
        }
    }

    public static Material Mat(Color c, float glow = 0f)
    {
        string key = ColorUtility.ToHtmlStringRGBA(c) + glow;
        if (cache.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(Sh);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
        if (glow > 0)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * glow);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        cache[key] = m;
        return m;
    }

    public static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Color c, bool collider = false, float glow = 0f)
    {
        var g = GameObject.CreatePrimitive(t);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = Mat(c, glow);
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    public static GameObject P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Vector3 rot, Color c, bool collider = false, float glow = 0f)
    {
        var g = P(t, parent, pos, scale, c, collider, glow);
        g.transform.localEulerAngles = rot;
        return g;
    }

    public static Transform Node(string name, Transform parent, Vector3 pos)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        return g.transform;
    }

    public static Light PointLight(Transform parent, Vector3 pos, Color c, float range, float intensity)
    {
        var t = Node("Light", parent, pos);
        var l = t.gameObject.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = c;
        l.range = range;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
        return l;
    }

    public static Color Hex(string h)
    {
        ColorUtility.TryParseHtmlString(h, out var c);
        return c;
    }

    static readonly Dictionary<Color, Texture2D> texCache = new Dictionary<Color, Texture2D>();
    public static Texture2D Tex(Color c)
    {
        if (texCache.TryGetValue(c, out var t) && t != null) return t;
        t = new Texture2D(1, 1);
        t.SetPixel(0, 0, c);
        t.Apply();
        texCache[c] = t;
        return t;
    }

    static Texture2D vignette;
    public static Texture2D Vignette
    {
        get
        {
            if (vignette != null) return vignette;
            const int n = 128;
            vignette = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                vignette.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((d - 0.55f) * 1.8f)));
            }
            vignette.Apply();
            return vignette;
        }
    }

    static Texture2D circle;
    public static Texture2D Circle
    {
        get
        {
            if (circle != null) return circle;
            const int n = 128;
            circle = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                circle.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - d) * 20f)));
            }
            circle.Apply();
            return circle;
        }
    }
}
