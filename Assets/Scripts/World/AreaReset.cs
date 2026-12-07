using System;
using System.Linq;
using UnityEngine;

// v0.35 playtest: a place you cleared (a cave, a dungeon level, a vault, a side area) stays cleared for 4 real hours
// after you last fought or looted there - mobs, guardians and crates all come back together after that. So if you
// get knocked out deep in a dungeon you can head back for your bag without everything having respawned.
public static class AreaReset
{
    public const double Hours = 4;
    public static double SkipHours; // tests jump the clock ahead
    public static long Now => DateTime.UtcNow.Ticks + (long)(SkipHours * TimeSpan.TicksPerHour);
    static GameManager G => GameManager.I;

    public static bool Tracks(Area a) => a != null && a.id != "dive"; // the Sinkhole is fresh every run anyway
    public static AreaSave Rec(Area a) => a == null ? null : G.S.areaResets.Find(r => r.id == a.id);
    static AreaSave Make(Area a)
    {
        var r = Rec(a);
        if (r == null) { r = new AreaSave { id = a.id }; G.S.areaResets.Add(r); }
        return r;
    }
    static bool Disturbed(AreaSave r) => r != null && (r.killed > 0 || r.boss || r.crates.Count > 0);
    static void Touch(AreaSave r) => r.resetTicks = Now + (long)(Hours * TimeSpan.TicksPerHour);

    public static bool Cleared(Area a) { var r = Rec(a); return Disturbed(r) && Now < r.resetTicks; }
    public static bool BossDown(Area a) { var r = Rec(a); return r != null && r.boss && Now < r.resetTicks; }
    public static TimeSpan Left(Area a) { var r = Rec(a); return r == null ? TimeSpan.Zero : TimeSpan.FromTicks(Math.Max(0, r.resetTicks - Now)); }
    public static string LeftText(Area a) { var t = Left(a); return t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes}m" : $"{Math.Max(1, t.Minutes)}m"; }
    // a crate that waits for its place to reset (not the old 3-night refill)
    public static bool Holds(string crate) => G.S.areaResets.Exists(r => r.crates.Contains(crate));

    public static void Killed(Enemy e)
    {
        if (e.raid || e.den != null) return;
        var a = World.AreaAt(e.Home);
        if (!Tracks(a)) return;
        var r = Make(a);
        if (!string.IsNullOrEmpty(e.bossFlag)) r.boss = true; else r.killed++;
        Touch(r);
    }

    public static void Looted(string crate, Vector3 at)
    {
        var a = World.AreaAt(at);
        if (!Tracks(a)) return;
        var r = Make(a);
        if (!r.crates.Contains(crate)) r.crates.Add(crate);
        Touch(r);
    }

    // saves from before v0.35: a guardian you'd already beaten gets a fresh 4 hours instead of popping straight back
    public static void Migrate(Area a, bool beaten)
    {
        if (!beaten || Rec(a) != null) return;
        var r = Make(a); r.boss = true; Touch(r);
    }

    public static bool Due(Area a, Vector3 player) { var r = Rec(a); return Disturbed(r) && Now >= r.resetTicks && !a.Contains(player); }

    public static void Restock(Area a, bool spawnGuardian = true)
    {
        var r = Rec(a);
        if (r == null) return;
        foreach (var c in r.crates) { G.S.caches.RemoveAll(k => k.k == c); G.S.chests.RemoveAll(ch => ch.id == c); }
        r.crates.Clear();
        r.killed = 0;
        bool boss = r.boss; r.boss = false;
        if (boss && spawnGuardian) a.onReset?.Invoke();
    }

    // right after the world is built (every enemy has just spawned): places whose time is up are fresh, the rest
    // lose the enemies you'd killed there
    public static void OnLoad()
    {
        foreach (var a in World.Areas)
        {
            var r = Rec(a);
            if (!Disturbed(r)) continue;
            if (Now >= r.resetTicks) { Restock(a, false); continue; } // the guardian was just spawned with the world
            int n = r.killed;
            foreach (var e in Enemy.All.ToArray())
            {
                if (n <= 0) break;
                if (e.raid || e.boss || e.den != null || !string.IsNullOrEmpty(e.bossFlag) || !a.Contains(e.transform.position)) continue;
                e.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(e.gameObject);
                n--;
            }
        }
    }
}
