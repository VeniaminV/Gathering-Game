using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class TaskDef
{
    public string text, stat;
    public int need, gold;
    public TaskDef(string text, string stat, int need, int gold) { this.text = text; this.stat = stat; this.need = need; this.gold = gold; }
}

// daily + weekly tasks and the 7-day login calendar
public class Tasks : MonoBehaviour
{
    static readonly TaskDef[] DailyPool =
    {
        new TaskDef("Gather 60 resources", "gather", 60, 15),
        new TaskDef("Defeat 8 enemies", "kills", 8, 20),
        new TaskDef("Craft 3 items", "crafted", 3, 15),
        new TaskDef("Drop off 80 resources at the Stash", "deposited", 80, 15),
        new TaskDef("Cook 2 meals at the campfire", "cooked", 2, 20),
        new TaskDef("Search 2 supply crates", "crates", 2, 15),
        new TaskDef("Defeat 4 mutants", "mutantKills", 4, 25),
        new TaskDef("Place 1 decoration or defense", "decor", 1, 10),
        new TaskDef("Gather 150 resources", "gather", 150, 30),
    };

    static readonly TaskDef[] WeeklyPool =
    {
        new TaskDef("Gather 800 resources", "gather", 800, 80),
        new TaskDef("Defeat 60 enemies", "kills", 60, 100),
        new TaskDef("Craft 25 items", "crafted", 25, 80),
        new TaskDef("Survive 2 raids", "raids", 2, 120),
        new TaskDef("Drop off 1200 resources", "deposited", 1200, 80),
        new TaskDef("Cook 12 meals", "cooked", 12, 90),
        new TaskDef("Upgrade 2 buildings", "upgrades", 2, 100),
    };

    // 7-day login calendar rewards (description, action)
    public static readonly string[] LoginText = { "20 gold", "30 Wood", "40 gold", "3 Bandages", "60 gold", "20 Scrap + 20 Fiber", "150 gold + Medkit" };

    GameManager G => GameManager.I;
    float checkT;

    public static string Today => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    static string Yesterday => DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string WeekKey
    {
        get
        {
            var now = DateTime.Now;
            int w = CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(now, CalendarWeekRule.FirstFourDayWeek, DayOfWeek.Monday);
            return now.Year + "-W" + w;
        }
    }

    public static TimeSpan UntilTomorrow => DateTime.Today.AddDays(1) - DateTime.Now;

    public List<TaskDef> Daily() => Pick(DailyPool, 3, StableHash(Today));
    public List<TaskDef> Weekly() => Pick(WeeklyPool, 3, StableHash(WeekKey));

    static int StableHash(string s)
    {
        int h = 17;
        foreach (char c in s) h = unchecked(h * 31 + c);
        return h & 0x7fffffff;
    }

    static List<TaskDef> Pick(TaskDef[] pool, int n, int seed)
    {
        // stable per day: string hashes differ between runtimes, so build our own seed
        var rng = new System.Random(seed);
        var idx = new List<int>();
        for (int i = 0; i < pool.Length; i++) idx.Add(i);
        var res = new List<TaskDef>();
        for (int i = 0; i < n && idx.Count > 0; i++)
        {
            int k = rng.Next(idx.Count);
            res.Add(pool[idx[k]]);
            idx.RemoveAt(k);
        }
        return res;
    }

    public void OnLogin()
    {
        var S = G.S;
        if (S.dailyKey != Today)
        {
            S.dailyKey = Today;
            foreach (var t in DailyPool) S.Set(S.marks, "d_" + t.stat, S.Stat(t.stat));
            S.flags.RemoveAll(f => f.StartsWith("dc_"));
        }
        if (S.weeklyKey != WeekKey)
        {
            S.weeklyKey = WeekKey;
            foreach (var t in WeeklyPool) S.Set(S.marks, "w_" + t.stat, S.Stat(t.stat));
            S.flags.RemoveAll(f => f.StartsWith("wc_"));
        }
        if (S.lastLogin != Today)
        {
            S.streak = S.lastLogin == Yesterday ? S.streak + 1 : 1;
            S.lastLogin = Today;
            S.loginClaimed = false;
        }
    }

    void Update()
    {
        checkT -= Time.unscaledDeltaTime;
        if (checkT > 0) return;
        checkT = 10f;
        if (G.S.dailyKey != Today || G.S.lastLogin != Today) OnLogin();
    }

    public int Progress(TaskDef t, bool daily)
    {
        int baseVal = G.S.Get(G.S.marks, (daily ? "d_" : "w_") + t.stat);
        return Mathf.Clamp(G.S.Stat(t.stat) - baseVal, 0, t.need);
    }

    string ClaimFlag(TaskDef t, bool daily) => (daily ? "dc_" : "wc_") + t.stat + t.need;
    public bool Claimed(TaskDef t, bool daily) => G.HasFlag(ClaimFlag(t, daily));
    public bool CanClaim(TaskDef t, bool daily) => !Claimed(t, daily) && Progress(t, daily) >= t.need;

    public void Claim(TaskDef t, bool daily)
    {
        if (!CanClaim(t, daily)) return;
        G.SetFlag(ClaimFlag(t, daily));
        G.S.coins += t.gold;
        G.S.AddStat("tasks");
        Sfx.Play(Sfx.Coin);
        G.Toast($"Task done: +{t.gold} gold");
    }

    public int LoginDay => (Mathf.Max(1, G.S.streak) - 1) % 7; // 0..6

    public void ClaimLogin()
    {
        var S = G.S;
        if (S.loginClaimed) return;
        S.loginClaimed = true;
        switch (LoginDay)
        {
            case 0: S.coins += 20; break;
            case 1: G.AddStored(Res.Wood, 30); break;
            case 2: S.coins += 40; break;
            case 3: S.items[(int)Item.Bandage] += 3; break;
            case 4: S.coins += 60; break;
            case 5: G.AddStored(Res.Scrap, 20); G.AddStored(Res.Fiber, 20); break;
            case 6: S.coins += 150; S.items[(int)Item.Medkit] += 1; break;
        }
        Sfx.Play(Sfx.Quest, 0.7f);
        G.Toast($"Day {LoginDay + 1} reward: {LoginText[LoginDay]}!");
    }

    public bool AnythingToClaim
    {
        get
        {
            if (!G.S.loginClaimed) return true;
            foreach (var t in Daily()) if (CanClaim(t, true)) return true;
            foreach (var t in Weekly()) if (CanClaim(t, false)) return true;
            return false;
        }
    }
}
