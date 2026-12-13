using System;
using UnityEngine;

// little sound effects generated in code, so the project needs no audio files.
// swap any of these for real clips later (just assign an AudioClip).
public static class Sfx
{
    public static AudioClip Chop, Mine, Pick, Swing, Hit, Hurt, Shoot, Craft, Build, Coin, Click, Quest, Heal, Rummage, Creak, Bark, Thunder, Dig, Horn, Step, Splash, Howl, Zap, Crunch, Whoosh, Bird, Cricket, Wave, Wind, Bonk;
    static AudioSource src;
    // v0.43: one source per sound playing at once. With a single shared source, the random pitch each new sound set
    // also bent every sound still ringing (a hurt grunt changed the chop that was playing).
    static AudioSource[] pool;
    static float[] busyUntil; // kept by hand: isPlaying doesn't reliably count PlayOneShot sounds
    static int next;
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
        pool = new AudioSource[8];
        busyUntil = new float[pool.Length];
        pool[0] = src;
        for (int i = 1; i < pool.Length; i++) { pool[i] = host.AddComponent<AudioSource>(); pool[i].playOnAwake = false; pool[i].spatialBlend = 0f; }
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
        // v0.19: more variety - footsteps, water, a wolf howl, the electric fence, eating, menus
        Step = Make("step", 0.07f, (t, d) => noise() * 0.35f * Mathf.Exp(-t * 60f) + Mathf.Sin(t * 2 * Mathf.PI * 90f) * 0.2f * Mathf.Exp(-t * 50f));
        Splash = Make("splash", 0.5f, (t, d) => noise() * 0.5f * Mathf.Exp(-t * 7f) * (0.5f + 0.5f * Mathf.Sin(t * 2 * Mathf.PI * 7f)));
        Howl = Make("howl", 1.3f, (t, d) => { float f = 420f + 260f * Mathf.Sin(Mathf.Min(1f, t / 0.5f) * Mathf.PI * 0.5f) - Mathf.Max(0, t - 0.8f) * 300f; return (Mathf.Sin(t * 2 * Mathf.PI * f) * 0.35f + Mathf.Sin(t * 4 * Mathf.PI * f) * 0.08f) * Mathf.Min(1f, t * 6f) * Mathf.Clamp01((d - t) * 2.5f); });
        Zap = Make("zap", 0.25f, (t, d) => Square(t, 60f + noise() * 40f) * 0.25f * Mathf.Exp(-t * 12f) + noise() * 0.3f * Mathf.Exp(-t * 20f));
        Crunch = Make("crunch", 0.18f, (t, d) => noise() * 0.5f * (Mathf.Sin(t * 2 * Mathf.PI * 22f) > 0 ? 1f : 0.3f) * Mathf.Exp(-t * 14f));
        Whoosh = Make("whoosh", 0.16f, (t, d) => noise() * 0.25f * Mathf.Sin(t / d * Mathf.PI));
        // ambience (see Ambience.cs)
        Bird = Make("bird", 0.5f, (t, d) =>
        {
            float lt = t % 0.16f, k = Mathf.Floor(t / 0.16f);
            if (k > 2) return 0f;
            return Mathf.Sin(lt * 2 * Mathf.PI * (2600f + 1800f * lt / 0.16f + k * 300f)) * 0.25f * Mathf.Sin(Mathf.Clamp01(lt / 0.12f) * Mathf.PI);
        });
        Cricket = Make("cricket", 0.6f, (t, d) => Mathf.Sin(t * 2 * Mathf.PI * 4400f) * 0.12f * (Mathf.Repeat(t * 30f, 1f) < 0.45f ? 1f : 0f) * (t % 0.2f < 0.12f ? 1f : 0f));
        float wv = 0;
        Wave = Make("wave", 2.4f, (t, d) => { wv = wv * 0.9f + noise() * 0.1f; return wv * 1.6f * Mathf.Sin(t / d * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 3f)); });
        float wn = 0;
        Wind = Make("wind", 3f, (t, d) => { wn = wn * 0.97f + noise() * 0.03f; return wn * 3.5f * Mathf.Sin(t / d * Mathf.PI); });
        // v0.43: a dull "bonk" when your backpack can't take any more (no noise, so the other sounds stay the same)
        Bonk = Make("bonk", 0.2f, (t, d) => (Mathf.Sin(t * 2 * Mathf.PI * (190f - t * 320f)) * 0.6f + Square(t, 96f) * 0.1f) * Mathf.Exp(-t * 16f));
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

    // for the tests: how many sources are still busy with a sound
    public static int Busy { get { if (busyUntil == null) return 0; int n = 0; foreach (var b in busyUntil) if (b > Time.unscaledTime) n++; return n; } }
    public static void Play(AudioClip c, float vol = 0.6f) => Play(c, vol, 1f + Cosmetic.Range(-0.07f, 0.07f));
    public static void Play(AudioClip c, float vol, float pitch)
    {
        if (src == null || c == null || Muted) return;
        var s = src;
        if (pool != null)
        {
            // a free source if there is one, else the one that frees up soonest
            float now = Time.unscaledTime;
            int pick = -1;
            for (int i = 0; i < pool.Length; i++)
            {
                int k = (next + i) % pool.Length;
                if (pool[k] == null) continue;
                if (busyUntil[k] <= now) { pick = k; break; }
                if (pick < 0 || busyUntil[k] < busyUntil[pick]) pick = k;
            }
            if (pick >= 0)
            {
                s = pool[pick];
                busyUntil[pick] = now + c.length / Mathf.Max(0.1f, pitch);
                next = (pick + 1) % pool.Length;
            }
            else s = src;
        }
        s.pitch = pitch;
        s.PlayOneShot(c, vol * Settings.SfxVol);
    }
}
