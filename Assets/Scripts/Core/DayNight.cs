using System.Collections.Generic;
using UnityEngine;

public class DayNight : MonoBehaviour
{
    public const float DayLength = 360f; // seconds for a full day
    public static readonly List<Light> NightLights = new List<Light>();
    public Light sun;

    // three-tone ambient: brighter from the sky, darker from the ground, so the sides of things read as shaded
    float caveF, stormF;
    readonly Dictionary<Light, float> baseI = new Dictionary<Light, float>();
    GameManager G => GameManager.I;
    static readonly Color DaySkyAmb = new Color(0.56f, 0.6f, 0.68f), DayEqAmb = new Color(0.44f, 0.43f, 0.42f), DayGroundAmb = new Color(0.27f, 0.25f, 0.22f);
    static readonly Color NightSkyAmb = new Color(0.17f, 0.2f, 0.36f), NightEqAmb = new Color(0.12f, 0.13f, 0.24f), NightGroundAmb = new Color(0.06f, 0.06f, 0.1f);
    static readonly Color DaySky = new Color(0.58f, 0.8f, 0.95f), NightSky = new Color(0.06f, 0.08f, 0.18f), DuskSky = new Color(0.95f, 0.6f, 0.45f);

    float T => GameManager.I.S.time;
    public bool IsNight => T < 0.22f || T > 0.78f;
    public float DayFactor { get; private set; } = 1f;

    public string Clock
    {
        get
        {
            float h = T * 24f;
            int hh = Mathf.FloorToInt(h), mm = Mathf.FloorToInt((h - hh) * 60f);
            return $"{(IsNight ? "Night" : "Day")}  {hh:00}:{mm:00}";
        }
    }

    void Awake()
    {
        NightLights.Clear();
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { sun = l; break; }
        if (sun == null)
        {
            var g = new GameObject("Sun");
            g.transform.SetParent(transform);
            sun = g.AddComponent<Light>();
            sun.type = LightType.Directional;
        }
        sun.shadows = LightShadows.Soft;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        sun.shadowStrength = 0.82f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 42f;
        RenderSettings.fogEndDistance = 100f;
        Apply();
    }

    void Update()
    {
        var g = GameManager.I;
        if (!g.Blocked && !g.InArena) g.S.time = (g.S.time + Time.deltaTime / DayLength) % 1f; // the world waits while you're in the Crystal Storm
        Apply();
    }

    void Apply()
    {
        float s = Mathf.Sin((T - 0.25f) * Mathf.PI * 2f); // 1 at noon, -1 at midnight
        DayFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.25f, s));
        float dusk = Mathf.Clamp01(1f - Mathf.Abs(s) * 3f);

        sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(35f, 60f, DayFactor), -40f + T * 80f, 0);
        sun.intensity = Mathf.Lerp(0.35f, 1.0f, DayFactor);
        Color day = Color.Lerp(new Color(1f, 0.95f, 0.86f), new Color(1f, 0.72f, 0.5f), dusk); // warm, a bit softer than pure white
        sun.color = Color.Lerp(new Color(0.55f, 0.65f, 1f), day, DayFactor);

        RenderSettings.ambientSkyColor = Color.Lerp(NightSkyAmb, DaySkyAmb, DayFactor);
        RenderSettings.ambientEquatorColor = Color.Lerp(NightEqAmb, DayEqAmb, DayFactor);
        RenderSettings.ambientGroundColor = Color.Lerp(NightGroundAmb, DayGroundAmb, DayFactor);
        RenderSettings.ambientLight = RenderSettings.ambientSkyColor;
        var cam = Camera.main;
        var sky = Color.Lerp(Color.Lerp(NightSky, DaySky, DayFactor), DuskSky, dusk * 0.5f);
        // underground: almost no sun, very dark ambient, black fog close in. your lamp does the rest
        bool cave = G != null && G.player != null && World.InCave(G.player.transform.position);
        caveF = Mathf.MoveTowards(caveF, cave ? 1f : 0f, Time.deltaTime * 3f);
        if (caveF > 0)
        {
            sun.intensity = Mathf.Lerp(sun.intensity, 0.04f, caveF);
            var dark = new Color(0.07f, 0.065f, 0.08f);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, dark, caveF);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, dark * 0.8f, caveF);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, dark * 0.5f, caveF);
            sky = Color.Lerp(sky, new Color(0.01f, 0.01f, 0.015f), caveF);
        }
        // the Crystal Storm arena: a bruised purple sky
        bool storm = G != null && G.player != null && G.arena != null && G.arena.Active && World.AreaAt(G.player.transform.position)?.id == "arena";
        stormF = Mathf.MoveTowards(stormF, storm ? 1f : 0f, Time.deltaTime * 3f);
        if (stormF > 0)
        {
            sun.intensity = Mathf.Lerp(sun.intensity, 0.45f, stormF);
            sun.color = Color.Lerp(sun.color, new Color(0.75f, 0.6f, 1f), stormF);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(0.35f, 0.25f, 0.5f), stormF);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, new Color(0.25f, 0.18f, 0.35f), stormF);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, new Color(0.12f, 0.08f, 0.16f), stormF);
            sky = Color.Lerp(sky, new Color(0.16f, 0.09f, 0.24f), stormF);
        }
        RenderSettings.fogStartDistance = Mathf.Lerp(42f, 16f, caveF);
        RenderSettings.fogEndDistance = Mathf.Lerp(100f, 38f, caveF);
        if (cam != null) cam.backgroundColor = sky;
        RenderSettings.fogColor = sky;

        bool lightsOn = DayFactor < 0.5f;
        bool powered = G != null && G.S != null && G.Powered;
        foreach (var l in NightLights)
        {
            if (l == null) continue;
            l.enabled = lightsOn;
            if (!baseI.TryGetValue(l, out var b)) baseI[l] = b = l.intensity;
            l.intensity = b * (powered ? 1.5f : 1f); // powered camp: brighter lamps
        }
    }
}
