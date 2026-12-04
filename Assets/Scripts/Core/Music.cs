using System.Collections;
using UnityEngine;

// background music, composed in code at startup (no audio files needed).
// four moods: calm day, quiet night, danger (raids/bosses), eerie (crater/hollow). crossfades between them.
public class Music : MonoBehaviour
{
    public enum Mood { Day, Night, Danger, Eerie, Coast, Cave } // Coast + Cave added in v0.19
    const int Rate = 22050;

    AudioSource a, b;
    AudioClip[] clips = new AudioClip[6];
    Mood current = (Mood)(-1);
    bool aActive = true;
    float fade = 1f;

    GameManager G => GameManager.I;

    void Start()
    {
        a = gameObject.AddComponent<AudioSource>();
        b = gameObject.AddComponent<AudioSource>();
        foreach (var s in new[] { a, b }) { s.loop = true; s.playOnAwake = false; s.volume = 0; s.spatialBlend = 0; }
        StartCoroutine(BuildAll());
    }

    IEnumerator BuildAll()
    {
        // spread the work over frames so starting the game doesn't hitch
        yield return Compose(Mood.Day);
        yield return Compose(Mood.Night);
        yield return Compose(Mood.Danger);
        yield return Compose(Mood.Eerie);
        yield return Compose(Mood.Coast);
        yield return Compose(Mood.Cave);
    }

    Mood Wanted()
    {
        if (G.InArena) return Mood.Danger; // the Crystal Storm
        var here = World.AreaAt(G.player.transform.position);
        if ((Enemy.ActiveBoss == null || Vector3.Distance(Enemy.ActiveBoss.transform.position, G.player.transform.position) > 40f) && (G.raids == null || !G.raids.Active))
        {
            if (here != null && here.id == "coast" && !G.dayNight.IsNight) return Mood.Coast;
            if (World.InCave(G.player.transform.position)) return Mood.Cave;
        }
        if ((Enemy.ActiveBoss != null && Vector3.Distance(Enemy.ActiveBoss.transform.position, G.player.transform.position) < 40f) || (G.raids != null && G.raids.Active)) return Mood.Danger;
        int z = G.zones.Current;
        if (z == 4 || (z == 2 && Vector3.Distance(G.player.transform.position, World.CraterCenter) < 25f)) return Mood.Eerie;
        return G.dayNight.IsNight ? Mood.Night : Mood.Day;
    }

    void Update()
    {
        if (G == null || G.player == null) return;
        var want = Wanted();
        if (want != current && clips[(int)want] != null)
        {
            current = want;
            aActive = !aActive;
            var src = aActive ? a : b;
            src.clip = clips[(int)want];
            src.Play();
            fade = 0f;
        }
        fade = Mathf.MoveTowards(fade, 1f, Time.unscaledDeltaTime / 2.5f);
        float vol = Settings.MusicVol * 0.45f;
        (aActive ? a : b).volume = fade * vol;
        (aActive ? b : a).volume = (1f - fade) * vol;
        if (fade >= 1f) { var off = aActive ? b : a; if (off.isPlaying) off.Stop(); }
    }

    // ---------------------------------------------------------------- synth
    static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

    IEnumerator Compose(Mood m)
    {
        float bpm; int bars; int[][] chords; int root;
        switch (m)
        {
            case Mood.Night: bpm = 64; bars = 8; root = 57; chords = new[] { new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { -9, -5, -2 }, new[] { -2, 2, 5 } }; break; // Am F C G
            case Mood.Danger: bpm = 124; bars = 8; root = 50; chords = new[] { new[] { 0, 3, 7 }, new[] { 0, 3, 7 }, new[] { -2, 1, 5 }, new[] { -4, 0, 3 } }; break; // Dm Dm C Bb
            case Mood.Eerie: bpm = 56; bars = 6; root = 52; chords = new[] { new[] { 0, 1, 7 }, new[] { -1, 3, 6 }, new[] { 0, 1, 7 } }; break;
            case Mood.Coast: bpm = 96; bars = 8; root = 62; chords = new[] { new[] { 0, 4, 7 }, new[] { 5, 9, 12 }, new[] { 7, 11, 14 }, new[] { 0, 4, 7 } }; break; // D G A D
            case Mood.Cave: bpm = 48; bars = 6; root = 45; chords = new[] { new[] { 0, 7, 12 }, new[] { 0, 5, 12 }, new[] { -2, 5, 10 } }; break;
            default: bpm = 88; bars = 8; root = 60; chords = new[] { new[] { 0, 4, 7 }, new[] { 7, 11, 14 }, new[] { 9, 12, 16 }, new[] { 5, 9, 12 } }; break; // C G Am F
        }
        float beat = 60f / bpm, bar = beat * 4;
        int n = Mathf.RoundToInt(bar * bars * Rate);
        var buf = new float[n];
        var rng = new System.Random(42 + (int)m);
        int[] penta = { 0, 2, 4, 7, 9, 12, 14, 16 };
        int[] minorPenta = { 0, 3, 5, 7, 10, 12, 15, 17 };

        for (int bi = 0; bi < bars; bi++)
        {
            var ch = chords[bi % chords.Length];
            float t0 = bi * bar;
            // pad: soft chord, slow swell
            foreach (var iv in ch) Note(buf, t0, bar * 1.1f, Freq(root + iv), m == Mood.Danger ? 0.05f : 0.07f, 0.8f, 1.2f, 1, m == Mood.Eerie ? 0.6f : 0.15f);
            // bass on 1 and 3
            Note(buf, t0, beat * 1.8f, Freq(root + ch[0] - 12), m == Mood.Danger ? 0.16f : 0.12f, 0.01f, 0.5f, 2, 0);
            Note(buf, t0 + beat * 2, beat * 1.8f, Freq(root + ch[0] - 12), 0.1f, 0.01f, 0.5f, 2, 0);

            if (m == Mood.Day)
            {
                // plucky arpeggio in 8ths
                for (int k = 0; k < 8; k++)
                {
                    if (rng.NextDouble() < 0.2) continue;
                    int deg = penta[(k * 3 + bi + rng.Next(3)) % penta.Length];
                    Note(buf, t0 + k * beat / 2, beat * 1.2f, Freq(root + 12 + deg), 0.075f, 0.005f, 0.35f, 3, 0);
                }
                for (int k = 0; k < 8; k++) Noise(buf, t0 + k * beat / 2 + beat / 4, 0.03f, 0.012f, rng); // soft shaker
            }
            else if (m == Mood.Night)
            {
                for (int k = 0; k < 2; k++)
                {
                    if (rng.NextDouble() < 0.3) continue;
                    int deg = minorPenta[rng.Next(minorPenta.Length)];
                    Note(buf, t0 + (k * 2 + (float)rng.NextDouble()) * beat, beat * 3f, Freq(root + 24 + deg), 0.05f, 0.005f, 1.2f, 4, 0);
                }
            }
            else if (m == Mood.Danger)
            {
                for (int k = 0; k < 4; k++) Kick(buf, t0 + k * beat);
                Noise(buf, t0 + beat, 0.12f, 0.09f, rng);
                Noise(buf, t0 + beat * 3, 0.12f, 0.09f, rng);
                for (int k = 0; k < 8; k++) Note(buf, t0 + k * beat / 2, beat * 0.4f, Freq(root + 12 + ch[k % 3]), 0.05f, 0.003f, 0.15f, 5, 0);
            }
            else if (m == Mood.Coast)
            {
                // a lilting fiddle line, three notes to a beat-and-a-half, like a sea shanty
                for (int k = 0; k < 6; k++)
                {
                    if (rng.NextDouble() < 0.15) continue;
                    int deg = penta[(k * 2 + bi * 3 + rng.Next(2)) % penta.Length];
                    Note(buf, t0 + k * bar / 6f, bar / 5f, Freq(root + 12 + deg), 0.06f, 0.02f, 0.3f, 1, 0.5f);
                }
                Noise(buf, t0, 0.4f, 0.02f, rng); // a wave-ish wash on the downbeat
            }
            else if (m == Mood.Cave)
            {
                // drips: high single plinks, far apart
                for (int k = 0; k < 3; k++) if (rng.NextDouble() < 0.6) Note(buf, t0 + (float)rng.NextDouble() * bar, 0.05f, Freq(root + 36 + rng.Next(7)), 0.035f, 0.002f, 0.4f, 4, 0);
            }
            else
            {
                if (rng.NextDouble() < 0.7) Note(buf, t0 + beat * (float)rng.NextDouble() * 3, beat * 4, Freq(root + 31 + rng.Next(5)), 0.04f, 0.3f, 2f, 4, 0.8f);
            }
            yield return null;
        }

        // gentle limiter
        float peak = 0.0001f;
        foreach (var v in buf) peak = Mathf.Max(peak, Mathf.Abs(v));
        float g = Mathf.Min(1f, 0.85f / peak);
        for (int i = 0; i < n; i++) buf[i] *= g;

        var clip = AudioClip.Create("music_" + m, n, 1, Rate, false);
        clip.SetData(buf, 0);
        clips[(int)m] = clip;
    }

    // writes wrap around the end, so the loop has no seam
    static void Note(float[] buf, float start, float dur, float f, float amp, float attack, float release, int voice, float wobble)
    {
        int n = buf.Length;
        int s0 = Mathf.RoundToInt(start * Rate), len = Mathf.RoundToInt((dur + release) * Rate);
        float ph = 0, ph2 = 0;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            float env = t < attack ? t / Mathf.Max(0.001f, attack) : t < dur ? 1f : Mathf.Max(0f, 1f - (t - dur) / Mathf.Max(0.001f, release));
            if (voice == 3 || voice == 4 || voice == 5) env *= Mathf.Exp(-t * (voice == 5 ? 9f : voice == 3 ? 4.5f : 1.8f));
            float ff = f * (1f + wobble * 0.004f * Mathf.Sin(t * 5f));
            ph += ff / Rate; ph2 += ff * 1.004f / Rate;
            float v;
            switch (voice)
            {
                case 1: v = Mathf.Sin(ph * 6.2832f) * 0.6f + Mathf.Sin(ph2 * 6.2832f) * 0.4f; break;                         // pad
                case 2: v = Mathf.Sin(ph * 6.2832f) + 0.25f * Mathf.Sin(ph * 12.566f); break;                                // bass
                case 4: v = Mathf.Sin(ph * 6.2832f) * 0.7f + Mathf.Sin(ph * 6.2832f * 2.76f) * 0.3f; break;                 // bell
                case 5: v = Mathf.Sin(ph * 6.2832f) > 0 ? 0.5f : -0.5f; break;                                               // pulse
                default: v = Mathf.Sin(ph * 6.2832f) * 0.7f + Mathf.Sin(ph * 12.566f) * 0.25f + Mathf.Sin(ph * 18.85f) * 0.1f; break; // pluck
            }
            buf[(s0 + i) % n] += v * env * amp;
        }
    }

    static void Kick(float[] buf, float start)
    {
        int n = buf.Length, s0 = Mathf.RoundToInt(start * Rate), len = Rate / 5;
        float ph = 0;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            ph += (50f + 110f * Mathf.Exp(-t * 30f)) / Rate;
            buf[(s0 + i) % n] += Mathf.Sin(ph * 6.2832f) * Mathf.Exp(-t * 14f) * 0.35f;
        }
    }

    static void Noise(float[] buf, float start, float dur, float amp, System.Random rng)
    {
        int n = buf.Length, s0 = Mathf.RoundToInt(start * Rate), len = Mathf.RoundToInt(dur * Rate);
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)Rate;
            buf[(s0 + i) % n] += ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 40f) * amp;
        }
    }
}
