using UnityEngine;

// player settings, stored in PlayerPrefs (separate from the save file so New Game keeps them)
public static class Settings
{
    public static float MusicVol = 0.7f, SfxVol = 0.9f;
    public static int Quality = 2;          // 0 low, 1 medium, 2 high
    public static bool Shake = true, Minimap = true;
    public static int UiScaleIndex = 1;     // 0 small, 1 normal, 2 big
    public static readonly float[] UiScales = { 0.85f, 1f, 1.15f };
    public static readonly string[] QualityNames = { "Low", "Medium", "High" };
    public static float UiScale => UiScales[Mathf.Clamp(UiScaleIndex, 0, 2)];
    public static float ParticleMult => Quality == 0 ? 0.4f : Quality == 1 ? 0.7f : 1f;

    public static void Load()
    {
        MusicVol = PlayerPrefs.GetFloat("sc_music", 0.7f);
        SfxVol = PlayerPrefs.GetFloat("sc_sfx", 0.9f);
        Quality = PlayerPrefs.GetInt("sc_quality", Application.isMobilePlatform ? 1 : 2);
        Shake = PlayerPrefs.GetInt("sc_shake", 1) == 1;
        Minimap = PlayerPrefs.GetInt("sc_minimap", 1) == 1;
        UiScaleIndex = PlayerPrefs.GetInt("sc_ui", 1);
    }

    public static void SaveAndApply()
    {
        PlayerPrefs.SetFloat("sc_music", MusicVol);
        PlayerPrefs.SetFloat("sc_sfx", SfxVol);
        PlayerPrefs.SetInt("sc_quality", Quality);
        PlayerPrefs.SetInt("sc_shake", Shake ? 1 : 0);
        PlayerPrefs.SetInt("sc_minimap", Minimap ? 1 : 0);
        PlayerPrefs.SetInt("sc_ui", UiScaleIndex);
        PlayerPrefs.Save();
        Apply();
    }

    public static void Apply()
    {
        var g = GameManager.I;
        if (g != null && g.dayNight != null && g.dayNight.sun != null)
            g.dayNight.sun.shadows = Quality == 0 ? LightShadows.None : Quality == 1 ? LightShadows.Hard : LightShadows.Soft;
        QualitySettings.shadowDistance = Quality == 2 ? 70f : 45f;
        RenderSettings.fog = Quality > 0;
        QualitySettings.antiAliasing = Quality == 2 ? 4 : Quality == 1 ? 2 : 0;
        Application.targetFrameRate = 60;
    }
}
