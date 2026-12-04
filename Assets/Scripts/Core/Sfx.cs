using System;
using UnityEngine;

// little sound effects generated in code, so the project needs no audio files.
// swap any of these for real clips later (just assign an AudioClip).
public static class Sfx
{
    public static AudioClip Chop, Mine, Pick, Swing, Hit, Hurt, Shoot, Craft, Build, Coin, Click, Quest, Heal, Rummage, Creak, Bark, Thunder, Dig, Horn;
    static AudioSource src;
    const int Rate = 44100;

    public static bool Muted
    {
        get => PlayerPrefs.GetInt("sc_muted", 0) == 1;
        set => PlayerPrefs.SetInt("sc_muted", value ? 1 : 0);
    }

    public static void Init(GameObject host)
    {
        src = host.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        if (Chop != null) return;
        var rng = new System.Random(7);
        Func<float> noise = () => (float)rng.NextDouble() * 2f - 1f;

        Chop = Make("chop", 0.14f, (t, d) => (noise() * 0.6f + Mathf.Sin(t * 2 * Mathf.PI * 140f) * 0.8f) * Mathf.Exp(-t * 35f));
        Mine = Make("mine", 0.2f, (t, d) => (Mathf.Sin(t * 2 * Mathf.PI * 1250f) * 0.5f + Mathf.Sin(t * 2 * Mathf.PI * 1870f) * 0.3f + noise() * 0.4f * Mathf.Exp(-t * 80f)) * Mathf.Exp(-t * 22f));
        Pick = Make("pick", 0.1f, (t, d) => Mathf.Sin(t * 2 * Mathf.PI * (600f + t * 4000f)) * Mathf.Exp(-t * 30f) * 0.7f);
        Swing = Make("swing", 0.16f, (t, d) => noise() * Mathf.Sin(t / d * Mathf.PI) * 0.35f);
        Hit = Make("hit", 0.16f, (t, d) => (noise() * 0.7f + Mathf.Sin(t * 2 * Mathf.PI * 90f)) * Mathf.Exp(-t * 28f));
        Hurt = Make("hurt", 0.22f, (t, d) => Square(t, 380f - t * 1100f) * 0.35f * Mathf.Exp(-t * 9f));
        Shoot = Make("shoot", 0.18f, (t, d) => (noise() * 0.5f * Mathf.Exp(-t * 25f) + Mathf.Sin(t * 2 * Mathf.PI * (900f - t * 3000f)) * 0.4f * Mathf.Exp(-t * 18f)));
        Craft = Notes("craft", new[] { 523f, 659f, 784f }, 0.09f);
        Quest = Notes("quest", new[] { 523f, 659f, 784f, 1046f }, 0.12f);
        Coin = Notes("coin", new[] { 988f, 1318f }, 0.08f);
        Heal = Notes("heal", new[] { 660f, 880f }, 0.1f);
        Build = Make("build", 0.45f, (t, d) =>
        {
            float a = t < 0.15f ? (noise() * 0.5f + Mathf.Sin(t * 2 * Mathf.PI * 110f)) * Mathf.Exp(-t * 30f) : 0f;
            float b = t >= 0.15f ? Mathf.Sin(t * 2 * Mathf.PI * 784f) * 0.4f * Mathf.Exp(-(t - 0.15f) * 8f) : 0f;
            return a + b;
        });
        Rummage = Make("rummage", 0.55f, (t, d) => noise() * 0.4f * (0.55f + 0.45f * Mathf.Sin(t * 2 * Mathf.PI * 11f)) * Mathf.Sin(t / d * Mathf.PI));
        Creak = Make("creak", 0.4f, (t, d) => Square(t, 170f + 70f * Mathf.Sin(t * 18f)) * 0.1f * Mathf.Sin(t / d * Mathf.PI) + noise() * 0.03f);
        Click = Make("click", 0.035f, (t, d) => Mathf.Sin(t * 2 * Mathf.PI * 1400f) * Mathf.Exp(-t * 120f) * 0.5f);
        // v0.18: Scout's bark (two quick yips), storm thunder, digging, the Crystal Storm wave horn
        Bark = Make("bark", 0.32f, (t, d) =>
        {
            float lt = t < 0.14f ? t : t - 0.17f;
            if (lt < 0) return 0f;
            return (Square(lt, 520f - lt * 1800f) * 0.25f + noise() * 0.15f) * Mathf.Exp(-lt * 22f);
        });
        float rumble = 0;
        Thunder = Make("thunder", 1.4f, (t, d) => { rumble = rumble * 0.985f + noise() * 0.015f; return (rumble * 9f + noise() * 0.5f * Mathf.Exp(-t * 14f)) * Mathf.Exp(-t * 2.2f); });
        Dig = Make("dig", 0.3f, (t, d) => noise() * 0.5f * Mathf.Exp(-t * 12f) * (0.6f + 0.4f * Mathf.Sin(t * 2 * Mathf.PI * 30f)));
        Horn = Make("horn", 0.9f, (t, d) => (Mathf.Sin(t * 2 * Mathf.PI * 147f) * 0.5f + Mathf.Sin(t * 2 * Mathf.PI * 220f) * 0.3f + Square(t, 147f) * 0.08f) * Mathf.Min(1f, t * 8f) * Mathf.Clamp01((d - t) * 3f));
    }

    static float Square(float t, float f) => Mathf.Sin(t * 2 * Mathf.PI * f) > 0 ? 1f : -1f;

    static AudioClip Make(string name, float dur, Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(dur * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Rate;
            float fade = Mathf.Clamp01((n - i) / (Rate * 0.01f)); // no clicks at the end
            data[i] = Mathf.Clamp(f(t, dur) * fade, -1f, 1f) * 0.8f;
        }
        var c = AudioClip.Create(name, n, 1, Rate, false);
        c.SetData(data, 0);
        return c;
    }

    static AudioClip Notes(string name, float[] freqs, float step)
    {
        float dur = step * freqs.Length + 0.25f;
        return Make(name, dur, (t, d) =>
        {
            float v = 0;
            for (int k = 0; k < freqs.Length; k++)
            {
                float lt = t - k * step;
                if (lt < 0) continue;
                v += (Mathf.Sin(lt * 2 * Mathf.PI * freqs[k]) + 0.3f * Mathf.Sin(lt * 4 * Mathf.PI * freqs[k])) * Mathf.Exp(-lt * 12f) * 0.35f;
            }
            return v;
        });
    }

    public static void Play(AudioClip c, float vol = 0.6f)
    {
        if (src == null || c == null || Muted) return;
        src.pitch = 1f + UnityEngine.Random.Range(-0.07f, 0.07f);
        src.PlayOneShot(c, vol * Settings.SfxVol);
    }
}
