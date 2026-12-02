using System;
using System.Collections.Generic;
using UnityEngine;
#if HAS_STEAMWORKS && !UNITY_ANDROID && !UNITY_IOS
using Steamworks;
#endif

public class AchDef
{
    public string id, name, desc;
    public int gold;
    public Func<bool> check;
}

// achievements. ids match what you'd set up in Steamworks so they can unlock on Steam too.
public class Achievements : MonoBehaviour
{
    public readonly List<AchDef> all = new List<AchDef>();
    public AchDef lastUnlocked;
    public float lastUnlockTime = -99f;
    float t;
    GameManager G => GameManager.I;

#if HAS_STEAMWORKS && !UNITY_ANDROID && !UNITY_IOS
    bool steamOk;
#endif

    void Awake()
    {
        var S = G.S;
        A("first_wood", "Timber!", "Gather your first wood", 5, () => S.gathered[0] >= 1);
        A("gather_500", "Busy Hands", "Gather 500 resources", 25, () => S.Stat("gather") >= 500);
        A("gather_5000", "Industrious", "Gather 5,000 resources", 100, () => S.Stat("gather") >= 5000);
        A("all_res", "Collector", "Discover every resource", 30, () => Array.TrueForAll(S.discovered, d => d));
        A("first_craft", "Tinkerer", "Craft your first item", 10, () => S.Stat("crafted") >= 1);
        A("craft_50", "Master Crafter", "Craft 50 items", 60, () => S.Stat("crafted") >= 50);
        A("cook_10", "Camp Chef", "Cook 10 meals", 30, () => S.Stat("cooked") >= 10);
        A("kills_50", "Monster Hunter", "Defeat 50 enemies", 40, () => S.Stat("kills") >= 50);
        A("mutants_25", "Crystal Breaker", "Defeat 25 crystal creatures", 40, () => S.Stat("mutantKills") >= 25);
        A("boss_alpha", "Top Dog", "Defeat the Alpha Wolf", 50, () => G.HasFlag("boss_AlphaWolf"));
        A("boss_brick", "Brick by Brick", "Defeat Brick, the raider boss", 50, () => G.HasFlag("boss_RaiderBoss"));
        A("boss_brute", "Shatterer", "Defeat the Crystal Brute", 50, () => G.HasFlag("boss_CrystalBrute"));
        A("boss_stalker", "Cold Blooded", "Defeat the Frost Stalker", 50, () => G.HasFlag("boss_FrostStalker"));
        A("boss_heart", "Heartbreaker", "Destroy the Crystal Heart", 150, () => G.HasFlag("boss_Heart"));
        A("raid_1", "Hold the Line", "Survive a raid", 30, () => S.Stat("raids") >= 1);
        A("flawless_3", "Not One Crumb", "Repel 3 raids without losing anything", 80, () => S.Stat("flawless") >= 3);
        A("architect", "Architect", "Rebuild every building at camp", 80, () =>
            G.Built("workbench") && G.Built("house1") && G.Built("house2") && G.Built("gunsmith") && G.Built("workshop") && G.Built("radio") && G.Built("lab"));
        A("master_builder", "Master Builder", "Get the Workbench and Stash to level 3", 60, () => G.BLevel("workbench") >= 3 && G.BLevel("stash") >= 3);
        A("full_house", "Full House", "Recruit every survivor", 80, () => S.Stat("recruited") >= 6);
        A("robots_3", "Robot Army", "Build 3 robots", 60, () => S.robots >= 3);
        A("explorer", "Explorer", "Open the way to every zone", 50, () => S.zonesUnlocked >= World.ZoneCount);
        A("archivist", "Archivist", "Read all 5 research notes", 40, () => G.HasFlag("note1") && G.HasFlag("note2") && G.HasFlag("note3") && G.HasFlag("note4") && G.HasFlag("note5"));
        A("decorator", "Decorator", "Place 10 decorations or defenses", 30, () => S.Stat("decor") >= 10);
        A("regular", "Regular", "Log in 7 days in a row", 50, () => S.streak >= 7);
        A("good_neighbor", "Good Neighbor", "Finish every side quest", 80, () => G.sideQuests != null && G.sideQuests.DoneCount >= G.sideQuests.all.Count);
        A("rich", "Treasure Hoard", "Have 1,000 gold at once", 0, () => S.coins >= 1000);
        A("savior", "Savior", "Finish the story", 200, () => G.HasFlag("ending"));
        A("scavenger", "Scavenger", "Search 30 cupboards, fridges and shelves", 40, () => S.Stat("searched") >= 30);
        A("dear_diary", "Dear Diary", "Find all 6 pages of Ellie's diary", 60, () => S.Stat("pages") >= Diary.Pages.Length);
        A("picked_clean", "Picked Clean", "Search every building top to bottom", 100, () =>
        {
            int n = 0;
            foreach (var w in WalkIn.All) { if (w.spots.Count == 0) continue; n++; if (w.Left > 0) return false; }
            return n > 0;
        });

#if HAS_STEAMWORKS && !UNITY_ANDROID && !UNITY_IOS
        try { steamOk = SteamAPI.Init(); } catch (Exception e) { Debug.LogWarning("Steam not available: " + e.Message); }
        if (steamOk) foreach (var a in all) if (IsUnlocked(a)) SteamUserStats.SetAchievement(a.id);
#endif
    }

    void A(string id, string name, string desc, int gold, Func<bool> check)
    {
        all.Add(new AchDef { id = id, name = name, desc = desc, gold = gold, check = check });
    }

    public bool IsUnlocked(AchDef a) => G.HasFlag("ach_" + a.id);
    public int UnlockedCount { get { int n = 0; foreach (var a in all) if (IsUnlocked(a)) n++; return n; } }

    void Update()
    {
#if HAS_STEAMWORKS && !UNITY_ANDROID && !UNITY_IOS
        if (steamOk) SteamAPI.RunCallbacks();
#endif
        t -= Time.unscaledDeltaTime;
        if (t > 0) return;
        t = 1f;
        if (Time.unscaledTime - lastUnlockTime < 4.6f) return; // one banner at a time
        foreach (var a in all)
        {
            if (IsUnlocked(a)) continue;
            bool ok;
            try { ok = a.check(); } catch { ok = false; }
            if (ok) { Unlock(a); break; }
        }
    }

    void Unlock(AchDef a)
    {
        G.SetFlag("ach_" + a.id);
        G.S.coins += a.gold;
        lastUnlocked = a;
        lastUnlockTime = Time.unscaledTime;
        Sfx.Play(Sfx.Quest, 0.8f);
#if HAS_STEAMWORKS && !UNITY_ANDROID && !UNITY_IOS
        if (steamOk) { SteamUserStats.SetAchievement(a.id); SteamUserStats.StoreStats(); }
#endif
    }

#if HAS_STEAMWORKS && !UNITY_ANDROID && !UNITY_IOS
    void OnDestroy() { if (steamOk) SteamAPI.Shutdown(); }
#endif
}
