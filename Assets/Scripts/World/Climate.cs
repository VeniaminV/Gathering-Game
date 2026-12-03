using System.Collections.Generic;
using UnityEngine;

// seasons (4 days each) and the weather on top of the day/night cycle.
// Mostly mood: rain darkens the sky and waters crops, fog closes in, storms flash and make raiders bolder,
// and the trees and grass change colour with the seasons.
public class Climate : MonoBehaviour
{
    public enum Sky { Clear, Rain, Fog, Snow, Storm }
    public static readonly string[] SkyNames = { "Clear", "Rain", "Fog", "Snow", "Storm" };
    public const int SeasonDays = 4;

    GameManager G => GameManager.I;
    public Sky Now { get; private set; } = Sky.Clear;
    public int Season => (G.S.nights / SeasonDays) % 4;
    public int DayOfSeason => G.S.nights % SeasonDays + 1;
    public string SeasonName => Data.SeasonNames[Season];
    public bool Raining => Now == Sky.Rain || Now == Sky.Storm;
    public bool Stormy => Now == Sky.Storm;
    public string Label => $"{SeasonName} {DayOfSeason}" + (Now != Sky.Clear ? " · " + SkyNames[(int)Now] : "");

    int rolledFor = -1, tintedSeason = -1, forced = -1;
    float wet, flash, flashT, tintT;
    readonly Dictionary<Material, Color> orig = new Dictionary<Material, Color>();

    // a fixed roll per half-day, so the weather doesn't flicker and a reload keeps it
    Sky Roll(int key, int season, bool night)
    {
        var r = new System.Random(key * 7919 + 13);
        double x = r.NextDouble();
        switch (season)
        {
            case 0: return x < 0.32 ? Sky.Rain : x < 0.42 ? Sky.Fog : night && x < 0.47 ? Sky.Storm : Sky.Clear;
            case 1: return x < 0.14 ? Sky.Rain : x < 0.19 ? Sky.Fog : night && x < 0.27 ? Sky.Storm : Sky.Clear;
            case 2: return x < 0.28 ? Sky.Rain : x < 0.52 ? Sky.Fog : night && x < 0.57 ? Sky.Storm : Sky.Clear;
            default: return x < 0.5 ? Sky.Snow : x < 0.65 ? Sky.Fog : Sky.Clear;
        }
    }

    public void Force(Sky s) { forced = (int)s; Now = s; }   // dev menu / tests
    public void Unforce() { forced = -1; rolledFor = -1; }

    void Update()
    {
        if (G == null || G.S == null) return;
        int key = G.S.nights * 2 + (G.dayNight.IsNight ? 1 : 0);
        if (forced >= 0) Now = (Sky)forced;
        else if (key != rolledFor)
        {
            rolledFor = key;
            var was = Now;
            Now = Roll(key, Season, G.dayNight.IsNight);
            if (Now != was && Now != Sky.Clear && Time.timeSinceLevelLoad > 2f)
                G.Toast(Now == Sky.Rain ? "It's starting to rain. Good for the crops." : Now == Sky.Storm ? "A crystal storm is rolling in..." : Now == Sky.Snow ? "Snow is falling." : "Fog is rolling in.");
        }
        if (tintedSeason != Season) { tintedSeason = Season; ApplyTint(); }
        tintT -= Time.unscaledDeltaTime;
        if (tintT <= 0) { tintT = 8f; ApplyTint(); } // new things built since get their seasonal colour too
    }

    // runs after DayNight has set the light for the hour: dim it for bad weather, flash it for lightning
    void LateUpdate()
    {
        if (G == null || G.player == null || G.dayNight == null) return;
        var p = G.player.transform.position;
        bool outside = !World.InCave(p);
        float target = !outside ? 0 : Now == Sky.Storm ? 1f : Now == Sky.Rain ? 0.7f : Now == Sky.Snow ? 0.4f : Now == Sky.Fog ? 0.55f : 0f;
        wet = Mathf.MoveTowards(wet, target, Time.deltaTime * 0.3f);
        if (wet <= 0.001f) return;
        var sun = G.dayNight.sun;
        sun.intensity *= 1f - 0.35f * wet;
        var grey = new Color(0.52f, 0.56f, 0.6f);
        RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, grey * Mathf.Lerp(0.35f, 1f, G.dayNight.DayFactor), wet * 0.7f);
        var cam = Camera.main;
        if (cam != null) cam.backgroundColor = RenderSettings.fogColor;
        bool fog = Now == Sky.Fog;
        RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, fog ? 10f : 24f, wet);
        RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, fog ? 48f : 72f, wet);

        if (Now == Sky.Storm && outside)
        {
            flashT -= Time.deltaTime;
            if (flashT <= 0) { flashT = Random.Range(4f, 10f); flash = 1f; Sfx.Play(Sfx.Hit, 0.25f); }
        }
        if (flash > 0)
        {
            flash = Mathf.Max(0, flash - Time.deltaTime * 4f);
            float k = flash * flash;
            sun.intensity += 1.4f * k;
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(0.8f, 0.7f, 1f), k);
        }
    }

    // trees and grass change colour with the seasons: every cached material that's leafy green gets tinted.
    // (materials are shared by colour, so this is a few hundred materials, not thousands of objects)
    void ApplyTint()
    {
        foreach (var m in Art.CachedMaterials)
        {
            if (m == null || m.IsKeywordEnabled("_EMISSION")) continue;
            if (!orig.TryGetValue(m, out var c)) { c = m.color; orig[m] = c; }
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (h < 0.17f || h > 0.45f || s < 0.28f || v < 0.22f) continue; // not foliage
            m.color = SeasonColor(c, h, s, v, Season);
        }
    }

    public static Color SeasonColor(Color c, float h, float s, float v, int season)
    {
        switch (season)
        {
            case 0: return Color.HSVToRGB(Mathf.Lerp(h, 0.24f, 0.25f), Mathf.Min(1, s * 1.08f), Mathf.Min(1, v * 1.06f)); // fresh spring green
            case 2:
            {
                var autumn = Color.HSVToRGB(0.05f + (h - 0.17f) * 0.25f, Mathf.Min(1, s * 1.1f), v * 0.95f);
                return Color.Lerp(c, autumn, v < 0.45f ? 0.35f : 0.7f); // dark pines keep most of their green
            }
            case 3: return Color.Lerp(c, new Color(0.84f, 0.88f, 0.87f), v < 0.45f ? 0.3f : 0.55f); // frost
            default: return c;
        }
    }
}
