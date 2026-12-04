using System;
using System.Collections.Generic;
using UnityEngine;

// the guided start (v0.19): one small tip at a time, only when it's useful, gone as soon as you've done the thing.
// tips know whether you're on keyboard, touch or a controller. Turn them off (or replay them) in Settings.
public class Tutorial : MonoBehaviour
{
    public class Tip
    {
        public string id, pc, touch, pad;
        public Func<bool> show, done;
        public string Text => GameInput.PadActive ? pad : GameInput.UsingTouch ? touch : pc;
    }

    public readonly List<Tip> tips = new List<Tip>();
    public Tip Current { get; private set; }
    public float Shown { get; private set; } // seconds the current tip has been up
    float wait = 2f, check;
    Vector3 startPos;
    bool started;
    GameManager G => GameManager.I;

    public static bool Enabled
    {
        get => PlayerPrefs.GetInt("sc_tips", 1) == 1;
        set { PlayerPrefs.SetInt("sc_tips", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    void Awake()
    {
        var S = G.S;
        Add("move", "WASD to walk. Hold Shift to sprint.", "Drag the left joystick to walk. Push it to the edge to sprint.", "Left stick to walk. Hold RB to sprint.",
            () => true, () => (G.player.transform.position - startPos).magnitude > 6f);
        Add("gather", "Walk up to a tree and hold Space (or click it) to gather wood.", "Walk up to a tree and hold the Gather button.", "Walk up to a tree and hold X to gather.",
            () => S.gathered[(int)Res.Wood] < 3, () => S.gathered[(int)Res.Wood] >= 3);
        Add("stash", "Your backpack fills up. Walk to the Stash crate in camp and press E to drop it all off.", "Your backpack fills up. Walk to the Stash crate in camp and tap Use.", "Your backpack fills up. Walk to the Stash crate in camp and press A.",
            () => G.CarriedCount >= 10, () => G.HasFlag("deposited"));
        Add("craft", "Walk up to the Workbench and press E to craft tools and weapons.", "Walk up to the Workbench and tap Use to craft.", "Walk up to the Workbench and press A to craft.",
            () => G.Built("workbench"), () => S.Stat("crafted") >= 1);
        Add("fight", "Click to attack - aim with the mouse. Q switches weapons.", "Tap Attack to fight. Drag the right side of the screen to aim.", "RT to attack, right stick to aim, Y to switch weapons.",
            () => G.Has(Item.Bat) || Enemy.NearestTo(G.player.transform.position, 10f) != null, () => S.Stat("kills") >= 1);
        Add("heal", "Low on health! F eats food or uses a bandage.", "Low on health! Tap the Heal button.", "Low on health! Press B to eat or bandage up.",
            () => G.player.health < G.player.maxHealth * 0.5f && !G.player.dead, () => G.player.health >= G.player.maxHealth * 0.85f);
        Add("build", "Press B to build fences, lamps and defenses around camp.", "Tap Build (top right) to put up fences, lamps and defenses.", "Press D-pad down to build fences, lamps and defenses.",
            () => G.Built("workbench") && S.nights >= 1, () => S.Stat("decor") >= 1);
        Add("night", "Night is falling. Nastier things come out after dark - stay near camp or bring a light.", "Night is falling. Nastier things come out after dark - stay near camp.", "Night is falling. Nastier things come out after dark - stay near camp.",
            () => G.dayNight.IsNight, () => !G.dayNight.IsNight);
        Add("map", "Press M for the map. Rebuild travel towers to fast travel.", "Tap Map (top right). Rebuild travel towers to fast travel.", "Press Back / View for the map. Rebuild travel towers to fast travel.",
            () => S.zonesUnlocked >= 2, () => G.HasFlag("tut_map_open"));
        Add("journal", "Stuck? J opens the Journal: your goal, notes, people and the bestiary.", "Stuck? The Journal (top right) has your goal, notes and the bestiary.", "Stuck? D-pad left opens the Journal.",
            () => S.quest >= 8, () => G.HasFlag("tut_journal_open"));
    }

    void Add(string id, string pc, string touch, string pad, Func<bool> show, Func<bool> done) =>
        tips.Add(new Tip { id = id, pc = pc, touch = touch, pad = pad, show = show, done = done });

    public bool Done(Tip t) => G.HasFlag("tut_" + t.id);
    public void Dismiss()
    {
        if (Current == null) return;
        G.SetFlag("tut_" + Current.id);
        Current = null;
        wait = 3f;
    }

    public void Replay()
    {
        G.S.flags.RemoveAll(f => f.StartsWith("tut_"));
        Current = null; wait = 1f;
        startPos = G.player.transform.position;
        Enabled = true;
    }

    void Update()
    {
        if (G.player == null) return;
        if (!started)
        {
            started = true; startPos = G.player.transform.position;
            if (G.S.quest >= 5 || G.S.ngLoop > 0) foreach (var id in new[] { "move", "gather", "stash", "craft" }) G.SetFlag("tut_" + id); // you know the basics already
        }
        if (!Enabled || G.InArena || G.cutscene.Playing || !G.HasFlag("customized")) { Current = null; return; }
        if (Current != null)
        {
            Shown += Time.unscaledDeltaTime;
            bool ok;
            try { ok = Current.done(); } catch { ok = false; }
            if (ok) { G.SetFlag("tut_" + Current.id); Current = null; wait = 2.5f; Sfx.Play(Sfx.Pick, 0.3f); }
            return;
        }
        if ((wait -= Time.unscaledDeltaTime) > 0) return;
        if ((check -= Time.unscaledDeltaTime) > 0) return;
        check = 0.5f;
        foreach (var t in tips)
        {
            if (Done(t)) continue;
            bool show, already;
            try { already = t.done(); show = !already && t.show(); } catch { continue; }
            if (already && t.id != "heal" && t.id != "night") { G.SetFlag("tut_" + t.id); continue; } // you figured it out on your own
            if (!show) continue;
            Current = t; Shown = 0;
            return;
        }
    }
}
