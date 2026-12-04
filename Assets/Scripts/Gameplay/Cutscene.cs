using System;
using System.Collections;
using UnityEngine;

// story moments: letterbox bars slide in, a chapter title fades up, then the lines type themselves out
// while the camera slowly circles the scene. Tap / Space finishes a line, tap again moves on.
public class Cutscene : MonoBehaviour
{
    public bool Playing { get; private set; }
    public string Line { get; private set; }      // current line (full text)
    public int Shown { get; private set; }        // how many characters are visible
    public bool LineDone => Line != null && Shown >= Line.Length;
    public string Title { get; private set; }
    public string Subtitle { get; private set; }
    public float TitleAlpha { get; private set; }
    public float Bars { get; private set; }       // 0..1 letterbox
    public int Index { get; private set; }
    public int Count { get; private set; }
    public float LineAge { get; private set; }

    const float CharsPerSec = 42f;
    GameManager G => GameManager.I;

    public void Intro()
    {
        StartCoroutine(Run("PROLOGUE", "Maple Street", new[]
        {
            "Three summers ago, a light fell out of the sky.",
            "It didn't burn the world. It made it go quiet.",
            "Roads cracked. Forests crept into the streets. People left... or changed.",
            "You wake up on what's left of Maple Street, with a cold fire and an empty pack.",
            "Gather what you can. Build something worth coming back to."
        }, World.CraterCenter, true, () => { if (!G.HasFlag("customized")) G.hud.Open(HUD.Win.Customize); }));
    }

    public void Midpoint()
    {
        StartCoroutine(Run("THE ROOT", "Research log, page one", new[]
        {
            "The crystal pulses under your hand. Slow. Steady. Like a heartbeat.",
            "It isn't a rock from space. It's alive - and this is only one of its roots.",
            "Every root leads north, where the cold keeps something sleeping.",
            "Ruvim will want to see this."
        }, World.CraterCenter, false, null));
    }

    public void Ending()
    {
        StartCoroutine(Run("EPILOGUE", "The Heart", new[]
        {
            "The Heart cracks... then shatters into a thousand dull grey shards.",
            "Across the land the humming stops. One by one, the crystals go dark.",
            "The wolves' eyes lose their glow. Up north, the ice begins to drip.",
            "It will take years to rebuild. But for the first time in three summers, it feels possible.",
            "Thank you for playing Survival Craft."
        }, World.HeartCenter, false, () => { G.SetFlag("ending"); G.Save(); })); // the Aftermath chapter now comes after the Coast act
    }

    // a short scene the first time you reach each zone (and one for the Aftermath)
    public static readonly string[] ChapterTitles = { "", "CHAPTER II", "CHAPTER III", "CHAPTER IV", "CHAPTER V", "CHAPTER VII" };
    public static readonly string[] ChapterNames = { "", "The Whispering Forest", "The City Ruins", "The Frozen Station", "The Crystal Hollow", "Aftermath" };
    static readonly string[][] ChapterLines =
    {
        new string[0],
        new[] { "Past the fallen trees, the forest is louder than it should be.", "Somewhere out here, someone still keeps a fire going." },
        new[] { "The city didn't fall. It just... stopped.", "Raiders own the streets now. And in the middle of it all, something glows." },
        new[] { "Snow in the middle of summer. The crystal drinks the warmth out of everything.", "The research station is still standing. Someone in there kept notes." },
        new[] { "The air hums. The ground glows. Every step feels watched.", "At the center of it all, the Heart is waiting." },
        new[] { "The land is quiet now. Quiet, and buried in rubble.", "Ruins buried in junk, hidden stashes, places nobody has seen in years.", "Time to take it back - one cleared road at a time." },
    };

    // a one-off story scene (title card + lines) for acts that came later
    public void Scene(string title, string subtitle, string[] lines, Vector3 focus) => StartCoroutine(Run(title, subtitle, lines, focus, false, null));

    public void Chapter(int i)
    {
        if (i <= 0 || i >= ChapterTitles.Length || G.HasFlag("chapter_" + i)) return;
        G.SetFlag("chapter_" + i);
        Vector3 focus = i == 5 ? World.BaseCenter : G.player.transform.position + Vector3.forward * 8f;
        StartCoroutine(Run(ChapterTitles[i], ChapterNames[i], ChapterLines[i], focus, false, null));
    }

    bool Tap(float since) => since > 0.25f && GameInput.SkipDown;

    IEnumerator Run(string title, string subtitle, string[] lines, Vector3 focus, bool meteor, Action done)
    {
        while (Playing) yield return null; // one scene at a time
        Playing = true;
        Count = lines.Length;
        Index = 0;
        G.cam.focus = focus;
        G.cam.cinematic = true;
        if (meteor) StartCoroutine(Meteor());

        // bars in
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f) { Bars = Ease(t); yield return null; }
        Bars = 1f;

        // title card
        if (!string.IsNullOrEmpty(title))
        {
            Title = title; Subtitle = subtitle;
            float t = 0;
            while (t < 3f)
            {
                t += Time.deltaTime;
                TitleAlpha = Mathf.Clamp01(t / 0.7f) * Mathf.Clamp01((3f - t) / 0.6f);
                if (Tap(t) && t < 2.4f) t = 2.4f; // skip to the fade-out
                yield return null;
            }
            TitleAlpha = 0; Title = null;
        }

        // lines, typed out
        for (int i = 0; i < lines.Length; i++)
        {
            Index = i;
            Line = lines[i];
            Shown = 0;
            LineAge = 0;
            float typed = 0, since = 0, hold = 2.2f + Line.Length * 0.03f;
            yield return null;
            while (true)
            {
                LineAge += Time.deltaTime;
                since += Time.deltaTime;
                if (!LineDone)
                {
                    typed += Time.deltaTime * CharsPerSec;
                    Shown = Mathf.Min(Line.Length, Mathf.FloorToInt(typed));
                    if (Tap(since)) { Shown = Line.Length; since = 0; }
                    if (LineDone) since = 0;
                }
                else
                {
                    if (Tap(since) || since > hold) break;
                }
                yield return null;
            }
        }
        Line = null;

        // bars out
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f) { Bars = 1f - Ease(t); yield return null; }
        Bars = 0;
        G.cam.focus = null;
        G.cam.cinematic = false;
        Playing = false;
        done?.Invoke();
    }

    static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    IEnumerator Meteor()
    {
        var root = G.world.Root;
        var m = Art.P(PrimitiveType.Sphere, root, World.CraterCenter + new Vector3(40, 70, 40), Vector3.one * 3f, Art.Hex("#FF8A3D"), false, 4f);
        Art.P(PrimitiveType.Sphere, m.transform, Vector3.zero, Vector3.one * 0.7f, Models.Crystal, false, 4f);
        Vector3 start = m.transform.position, end = World.CraterCenter + Vector3.up;
        float t = 0;
        while (t < 1f)
        {
            t += Time.deltaTime / 2.5f;
            m.transform.position = Vector3.Lerp(start, end, t * t);
            if (Time.frameCount % 2 == 0)
            {
                var trail = Art.P(PrimitiveType.Sphere, root, m.transform.position, Vector3.one * 2f, Art.Hex("#FFC14D"), false, 3f);
                Destroy(trail, 0.4f);
            }
            yield return null;
        }
        Destroy(m);
        G.cam.Shake(0.8f);
        var flash = Art.P(PrimitiveType.Sphere, root, end, Vector3.one, Art.Hex("#E6B3FF"), false, 5f);
        for (float f = 0; f < 1f; f += Time.deltaTime * 2f)
        {
            flash.transform.localScale = Vector3.one * Mathf.Lerp(1, 25, f);
            yield return null;
        }
        Destroy(flash);
    }
}
