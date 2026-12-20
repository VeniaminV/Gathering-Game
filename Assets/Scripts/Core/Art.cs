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

    public static IEnumerable<Material> CachedMaterials => cache.Values; // seasons tint the leafy ones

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

    // see-through copy of a material (roofs and walls fade when you walk inside or stand behind them).
    // works for URP/Lit and Standard. for device builds keep the shader in "Always Included Shaders".
    public static Material FadeMat(Material src)
    {
        var m = new Material(src);
        m.name = src.name + " (fade)";
        if (src.shader != null && src.shader.name == "SurvivalCraft/Model") // the CellCog models' shader has a see-through twin
        {
            var fs = Shader.Find("SurvivalCraft/ModelFade");
            if (fs != null && fs.isSupported) { m.shader = fs; m.renderQueue = (int)RenderQueue.Transparent; return m; }
        }
        if (m.HasProperty("_Surface")) // URP
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        else // Built-in Standard, "Fade" mode
        {
            m.SetFloat("_Mode", 2f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_ALPHABLEND_ON");
        }
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (m.HasProperty("_SrcBlendAlpha")) { m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); }
        m.SetFloat("_ZWrite", 0f);
        m.DisableKeyword("_ALPHATEST_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }

    public static void SetAlpha(Material m, float a)
    {
        var c = m.color;
        c.a = a;
        m.color = c;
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

    // v0.44: an invisible solid box (local centre + size), for props whose model you could walk into ("I sink into the graphics")
    public static Transform Solid(Transform parent, Vector3 center, Vector3 size)
    {
        var g = new GameObject("solid");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = center;
        g.AddComponent<BoxCollider>().size = size;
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
