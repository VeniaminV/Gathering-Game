using System.Collections.Generic;
using UnityEngine;

// the Expedition Table window: send teams out on timed trips, or go yourself. Plus the camp mood card.
public partial class HUD
{
    string expPick;                                       // destination whose team picker is open
    readonly HashSet<string> expTeam = new HashSet<string>();

    void DrawMood()
    {
        var r = Row(96);
        Color mc = G.Mood >= 70 ? Good : G.Mood >= 40 ? Gold : Bad;
        Txt(new Rect(r.x + 16, r.y + 8, 300, 22), $"Camp mood: {G.MoodName}", h2, mc);
        Bar(new Rect(r.x + 16, r.y + 34, 220, 10), G.Mood / 100f, mc);
        Txt(new Rect(r.x + 246, r.y + 30, 200, 18), $"{G.Mood}/100  ·  " + (G.MoodMult > 1 ? "+15% gathering" : G.MoodMult < 1 ? "-20% gathering" : "normal gathering"), small, Muted);
        string Part(string name, int v, int max) => $"{name} <color={(v >= max ? "#9be37a" : v > 0 ? "#ffd461" : "#ff8a7a")}>{v}/{max}</color>";
        Txt(new Rect(r.x + 16, r.y + 52, r.width - 32, 40),
            Part("Shared meal", G.MoodFood, 30) + "   " + Part("Homes", G.MoodComfort, 20) + "   " + Part("Decor", G.MoodDecor, 25) + "   " + Part("Nothing wrecked", G.MoodSafe, 15)
            + "\n<size=11>Feed the workers from the Bag, upgrade the houses, and make camp pretty.</size>", small);
    }

    void DrawExpeditions()
    {
        var ex = G.expeditions;
        DrawMood();
        if (G.S.trips.Count > 0)
        {
            Header("Out on expeditions");
            foreach (var t in G.S.trips)
            {
                var d = Data.Expedition(t.dest);
                var r = Row(48);
                var names = new List<string>();
                foreach (var id in t.team) { var s = G.world.SurvivorById(id); if (s != null) names.Add(s.displayName); }
                Txt(new Rect(r.x + 16, r.y + 6, 420, 20), d != null ? d.name : t.dest, h2);
                Txt(new Rect(r.x + 16, r.y + 26, 420, 18), string.Join(", ", names), small, Muted);
                Txt(new Rect(r.xMax - 180, r.y + 14, 166, 20), "back in " + Expeditions.TimeLeft(t), new GUIStyle(body) { alignment = TextAnchor.UpperRight }, Gold);
            }
        }
        if (G.S.tripLog.Count > 0)
        {
            Header("Recent trips");
            for (int i = 0; i < Mathf.Min(3, G.S.tripLog.Count); i++)
            {
                var r = Row(46);
                Txt(new Rect(r.x + 14, r.y + 4, r.width - 28, 40), G.S.tripLog[i], new GUIStyle(small) { wordWrap = true });
            }
        }

        // the Sinkhole event (v0.17)
        Header("Event");
        {
            var r = Row(70);
            bool openNow = World.DiveOpen;
            Txt(new Rect(r.x + 16, r.y + 8, 420, 22), "The Sinkhole" + (openNow ? "  <color=#ff9a8a><size=12>today only!</size></color>" : ""), h2, openNow ? Cream : Muted);
            Txt(new Rect(r.x + 16, r.y + 32, r.width - 160, 34), openNow ? $"A sinkhole opened near camp. A new layout every time, and every level down is harder and richer. Best depth: {G.S.Stat("dive_best")}"
                : $"It opens again in {World.DiveNextIn} day{(World.DiveNextIn == 1 ? "" : "s")}. Best depth so far: {G.S.Stat("dive_best")}", new GUIStyle(small) { wordWrap = true }, Muted);
            if (openNow && Button(new Rect(r.xMax - 124, r.y + 16, 112, 38), "Go down", Bad)) { G.world.EnterDive(); return; }
        }
        {
            // supply drops (v0.20)
            var r = Row(58);
            bool dropNow = SupplyDrops.Open, looted = G.HasFlag("drop_" + G.S.nights);
            Txt(new Rect(r.x + 16, r.y + 8, 420, 22), "Supply drop" + (dropNow && !looted ? "  <color=#ff9a8a><size=12>today!</size></color>" : ""), h2, dropNow && !looted ? Cream : Muted);
            Txt(new Rect(r.x + 16, r.y + 32, r.width - 32, 22), dropNow ? (looted ? "You got today's drop. The next one comes in 4 days." : $"A crate came down in the {(G.drops.Where.HasValue ? World.ZoneNames[World.ZoneAt(G.drops.Where.Value.z)] : "wild")} - it's on your map. Guards are on their way to it.")
                : $"The next one comes down in {SupplyDrops.NextIn} day{(SupplyDrops.NextIn == 1 ? "" : "s")}.", small, Muted);
        }
        Header($"Where to (teams out: {G.S.trips.Count}/{ex.MaxTrips})");
        var free = ex.Available();
        foreach (var d in Data.Expeditions)
        {
            bool open = Expeditions.Unlocked(d);
            var r = Row(98);
            Txt(new Rect(r.x + 16, r.y + 8, 400, 22), d.name, h2, open ? Cream : Muted);
            Txt(new Rect(r.x + 16, r.y + 30, r.width - 250, 36), open ? d.desc : "Explore further up the road to find this place.", new GUIStyle(small) { wordWrap = true }, Muted);
            if (open)
            {
                var finds = new List<string>();
                for (int i = 0; i < Data.ResCount && i < d.hi.Length; i++) if (d.hi[i] > 0) finds.Add(Data.ResNames[i]);
                foreach (var it in d.items) finds.Add(Data.Name(it));
                string extra = d.recruit != null && !G.world.SurvivorById(d.recruit).Recruited ? "  ·  <color=#61aeeb>someone lives there</color>" : "";
                Txt(new Rect(r.x + 16, r.y + 70, r.width - 250, 20), $"~{Mathf.RoundToInt(ex.Minutes(d))} min  ·  finds {string.Join(", ", finds)}{extra}", tiny, Muted);
                bool busy = ex.TripTo(d.id) != null;
                if (Button(new Rect(r.xMax - 226, r.y + 14, 104, 36), busy ? "Team away" : expPick == d.id ? "Cancel" : "Send team", Accent, !busy && G.Built("scout")))
                {
                    expPick = expPick == d.id ? null : d.id;
                    expTeam.Clear();
                }
                if (Button(new Rect(r.xMax - 114, r.y + 14, 102, 36), "Go yourself", Blue)) { expPick = null; ex.GoYourself(d); return; }
                if (G.HasFlag("exp_" + d.id)) Txt(new Rect(r.xMax - 226, r.y + 56, 214, 18), "you've been here", new GUIStyle(tiny) { alignment = TextAnchor.UpperRight }, Good);
            }
            if (expPick != d.id) continue;

            // team picker: tap people to add them, up to three
            if (free.Count == 0) { Line1("Everyone's busy. Recruit more workers, or wait for a team to come back.", small, Muted); continue; }
            GUILayout.BeginHorizontal();
            int shown = 0;
            foreach (var s in free)
            {
                bool on = expTeam.Contains(s.id);
                var br = GUILayoutUtility.GetRect(96, 40, GUILayout.Width(100), GUILayout.Height(40));
                if (Button(br, (on ? "● " : "") + s.displayName, on ? new Color(0.35f, 0.55f, 0.3f) : new Color(0.32f, 0.27f, 0.22f)))
                {
                    if (on) expTeam.Remove(s.id);
                    else if (expTeam.Count < Expeditions.MaxTeam) expTeam.Add(s.id);
                }
                if (++shown % 6 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            }
            GUILayout.EndHorizontal();
            string why = ex.CantSend(d, expTeam.Count);
            Line1(why ?? $"Team of {expTeam.Count}: more people bring back more. They don't gather while they're away.", small, why != null ? Muted : Cream);
            if (LBtn($"Send {expTeam.Count} to the {d.name}", Good, why == null))
            {
                var team = free.FindAll(s => expTeam.Contains(s.id));
                if (ex.Send(d, team)) { expPick = null; expTeam.Clear(); }
            }
        }
    }
}
