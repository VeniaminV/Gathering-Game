using System.Collections.Generic;
using UnityEngine;

public class DayNight : MonoBehaviour
{
    public const float DayLength = 360f; // seconds for a full day
    public static readonly List<Light> NightLights = new List<Light>();
    public Light sun;

    static readonly Color DayAmbient = new Color(0.62f, 0.62f, 0.66f), NightAmbient = new Color(0.16f, 0.18f, 0.34f);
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
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 42f;
        RenderSettings.fogEndDistance = 100f;
        Apply();
    }

    void Update()
    {
        var g = GameManager.I;
        if (!g.Blocked) g.S.time = (g.S.time + Time.deltaTime / DayLength) % 1f;
        Apply();
    }

    void Apply()
    {
        float s = Mathf.Sin((T - 0.25f) * Mathf.PI * 2f); // 1 at noon, -1 at midnight
        DayFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.2f, 0.25f, s));
        float dusk = Mathf.Clamp01(1f - Mathf.Abs(s) * 3f);

        sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(35f, 60f, DayFactor), -40f + T * 80f, 0);
        sun.intensity = Mathf.Lerp(0.35f, 1.15f, DayFactor);
        Color day = Color.Lerp(Color.white, new Color(1f, 0.75f, 0.55f), dusk);
        sun.color = Color.Lerp(new Color(0.55f, 0.65f, 1f), day, DayFactor);

        RenderSettings.ambientLight = Color.Lerp(NightAmbient, DayAmbient, DayFactor);
        var cam = Camera.main;
        var sky = Color.Lerp(Color.Lerp(NightSky, DaySky, DayFactor), DuskSky, dusk * 0.5f);
        if (cam != null) cam.backgroundColor = sky;
        RenderSettings.fogColor = sky;

        bool lightsOn = DayFactor < 0.5f;
        foreach (var l in NightLights) if (l != null) l.enabled = lightsOn;
    }
}
