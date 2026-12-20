using UnityEngine;

// player settings, stored in PlayerPrefs (separate from the save file so New Game keeps them)
public static class Settings
{
    public static float MusicVol = 0.7f, SfxVol = 0.9f;
    public static int Quality = 2;          // 0 low, 1 medium, 2 high
    public static bool Shake = true, Minimap = true;
    public static int UiScaleIndex = 1;     // 0 small, 1 normal, 2 big
    public static int CamIndex = 1;         // camera distance: 0 near, 1 normal, 2 far (v0.20)
    public static readonly float[] CamScales = { 0.82f, 1f, 1.2f };
    public static float CamScale => CamScales[Mathf.Clamp(CamIndex, 0, 2)];
    public static bool DamageNumbers = true, MergeScenery = true, ShowFps, NewModels = true;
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
        CamIndex = PlayerPrefs.GetInt("sc_cam", 1);
        DamageNumbers = PlayerPrefs.GetInt("sc_dmgnum", 1) == 1;
        MergeScenery = PlayerPrefs.GetInt("sc_merge", 1) == 1;
        ShowFps = PlayerPrefs.GetInt("sc_fps", 0) == 1;
        NewModels = PlayerPrefs.GetInt("sc_newmodels", 1) == 1;
    }

    public static void SaveAndApply()
    {
        PlayerPrefs.SetFloat("sc_music", MusicVol);
        PlayerPrefs.SetFloat("sc_sfx", SfxVol);
        PlayerPrefs.SetInt("sc_quality", Quality);
        PlayerPrefs.SetInt("sc_shake", Shake ? 1 : 0);
        PlayerPrefs.SetInt("sc_minimap", Minimap ? 1 : 0);
        PlayerPrefs.SetInt("sc_ui", UiScaleIndex);
        PlayerPrefs.SetInt("sc_cam", CamIndex);
        PlayerPrefs.SetInt("sc_dmgnum", DamageNumbers ? 1 : 0);
        PlayerPrefs.SetInt("sc_merge", MergeScenery ? 1 : 0);
        PlayerPrefs.SetInt("sc_fps", ShowFps ? 1 : 0);
        PlayerPrefs.SetInt("sc_newmodels", NewModels ? 1 : 0);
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
        // v0.44 playtest ("flashes on the screen", "the lighthouse light makes flashes"): with only 1-2 per-pixel lights a thing
        // swaps which lamp lights it as you move, so it blinks brighter/darker. Room for more lights at once.
        QualitySettings.pixelLightCount = Quality == 2 ? 8 : Quality == 1 ? 4 : 2;
        Application.targetFrameRate = 60;
    }
}
