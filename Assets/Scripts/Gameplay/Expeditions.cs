using System;
using System.Collections.Generic;
using UnityEngine;

// survivors go out on real-time trips (also while the game is closed) and come back with loot, a story,
// and sometimes a new face. You can also go to the same places yourself from the Expedition Table.
public class Expeditions : MonoBehaviour
{
    public const int MaxTeam = 3;
    GameManager G => GameManager.I;
    SaveData S => G.S;
    float tick;

    public static bool Unlocked(ExpeditionDef d) => GameManager.I.S.zonesUnlocked > d.zone;
    public TripSave TripOf(string survivorId) { foreach (var t in S.trips) if (t.team.Contains(survivorId)) return t; return null; }
    public bool Away(string survivorId) => TripOf(survivorId) != null;
    public TripSave TripTo(string dest) { foreach (var t in S.trips) if (t.dest == dest) return t; return null; }
    public int MaxTrips => Mathf.Max(1, G.BLevel("scout"));
    public float Minutes(ExpeditionDef d) => d.minutes * (G.HasPerk("kai") ? 0.75f : 1f);
    public static Area AreaFor(ExpeditionDef d) => World.Areas.Find(a => a.id == "exp_" + d.id);

    public static string TimeLeft(TripSave t)
    {
        var left = TimeSpan.FromTicks(Math.Max(0, t.endTicks - DateTime.UtcNow.Ticks));
        return left.TotalHours >= 1 ? $"{(int)left.TotalHours}h {left.Minutes:00}m" : $"{left.Minutes}m {left.Seconds:00}s";
    }

    // who can go: workers at camp (robots and the station people stay home)
    public List<Survivor> Available()
    {
        var l = new List<Survivor>();
        foreach (var s in G.survivors) if (!s.robot && !s.special && s.Recruited && !s.Away) l.Add(s);
        return l;
    }

    public string CantSend(ExpeditionDef d, int teamSize)
    {
        if (!G.Built("scout")) return "Rebuild the Expedition Table first";
        if (!Unlocked(d)) return "Explore further first";
        if (TripTo(d.id) != null) return "A team is already there";
        if (S.trips.Count >= MaxTrips) return MaxTrips == 1 ? "One team at a time (upgrade the table for two)" : "Both teams are out";
        if (teamSize < 1) return "Pick who goes";
        if (teamSize > MaxTeam) return $"At most {MaxTeam} people";
        return null;
    }

    public bool Send(ExpeditionDef d, List<Survivor> team)
    {
        var why = CantSend(d, team.Count);
        if (why != null) { G.Toast(why); return false; }
        var t = new TripSave { dest = d.id, endTicks = DateTime.UtcNow.AddMinutes(Minutes(d)).Ticks };
        foreach (var s in team) t.team.Add(s.id);
        S.trips.Add(t);
        S.AddStat("expeditions_sent");
        Sfx.Play(Sfx.Quest, 0.5f);
        G.Toast($"{Names(t)} set off for the {d.name}. Back in {Mathf.RoundToInt(Minutes(d))} min.");
        return true;
    }

    string Names(TripSave t)
    {
        var n = new List<string>();
        foreach (var id in t.team) { var s = G.world.SurvivorById(id); n.Add(s != null ? s.displayName : id); }
        return n.Count == 1 ? n[0] : string.Join(", ", n.GetRange(0, n.Count - 1)) + " and " + n[n.Count - 1];
    }

    void Update()
    {
        tick -= Time.unscaledDeltaTime;
        if (tick > 0 || S == null) return;
        tick = 1f;
        long now = DateTime.UtcNow.Ticks;
        foreach (var t in S.trips.ToArray()) if (now >= t.endTicks) Finish(t);
    }

    // the team is back: loot into the stash, a line for the log, maybe someone new
    public void Finish(TripSave t)
    {
        S.trips.Remove(t);
        var d = Data.Expedition(t.dest);
        if (d == null) return;
        var rng = new System.Random((int)(t.endTicks % int.MaxValue));
        float mult = (1f + 0.6f * (t.team.Count - 1)) * (G.Mood >= 70 ? 1.1f : 1f);
        var got = new int[Data.ResCount];
        for (int i = 0; i < Data.ResCount && i < d.hi.Length; i++)
        {
            if (d.hi[i] <= 0) continue;
            got[i] = Mathf.RoundToInt(rng.Next(d.lo[i], d.hi[i] + 1) * mult);
            if (got[i] > 0) G.AddStored((Res)i, got[i]);
        }
        var parts = new List<string>();
        string resText = Data.CostText(got);
        if (resText.Length > 0) parts.Add(resText);
        for (int i = 0; i < d.items.Length; i++)
        {
            int n = Mathf.RoundToInt(rng.Next(0, d.itemMax[i] + 1) * mult);
            if (n <= 0) continue;
            S.items[(int)d.items[i]] += n;
            parts.Add($"{n} {Data.Name(d.items[i])}");
        }
        string story = d.events[rng.Next(0, d.events.Length)];
        string found = null;
        int trips = S.Stat("trip_" + d.id);
        S.AddStat("trip_" + d.id);
        S.AddStat("expeditions");
        if (d.recruit != null)
        {
            var r = G.world.SurvivorById(d.recruit);
            // someone lives out there: the more trips, the likelier the team talks them into coming
            if (r != null && !r.Recruited && !r.Met && rng.NextDouble() < 0.35 + 0.25 * trips)
            {
                G.SetFlag("met_" + r.id);
                r.PlaceFromSave();
                found = $"{r.displayName} came back with them!";
            }
        }
        foreach (var id in t.team) G.world.SurvivorById(id)?.PlaceFromSave();
        string line = $"{d.name}: {Names(t)} brought {(parts.Count > 0 ? string.Join(", ", parts) : "nothing much")}. {story}" + (found != null ? " " + found : "");
        S.tripLog.Insert(0, line);
        while (S.tripLog.Count > 6) S.tripLog.RemoveAt(S.tripLog.Count - 1);
        Sfx.Play(Sfx.Quest, 0.6f);
        G.Toast($"Back from the {d.name}: {string.Join(", ", parts)}" + (found != null ? ". " + found : ""));
    }

    // you go yourself: a fade, and you're there. The way home is by the truck you came in.
    public void GoYourself(ExpeditionDef d)
    {
        var a = AreaFor(d);
        if (a == null || !Unlocked(d)) { G.Toast("You can't get there yet"); return; }
        G.hud.win = HUD.Win.None;
        G.hud.FadeThrough(() =>
        {
            G.player.Teleport(a.inside);
            if (!G.HasFlag("exp_" + d.id))
            {
                G.SetFlag("exp_" + d.id);
                G.S.AddStat("expeditions_visited");
                G.Toast($"The {d.name}. The truck back to camp is right behind you.");
            }
        });
    }
}
