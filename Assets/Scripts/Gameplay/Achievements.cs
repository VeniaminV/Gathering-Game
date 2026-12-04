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
        A("first_wood", "Timber!", "Gather your first wood", 2, () => S.gathered[0] >= 1);
        A("gather_500", "Busy Hands", "Gather 500 resources", 6, () => S.Stat("gather") >= 500);
        A("gather_5000", "Industrious", "Gather 5,000 resources", 25, () => S.Stat("gather") >= 5000);
        A("all_res", "Collector", "Discover every resource", 8, () => Array.TrueForAll(S.discovered, d => d));
        A("first_craft", "Tinkerer", "Craft your first item", 2, () => S.Stat("crafted") >= 1);
        A("craft_50", "Master Crafter", "Craft 50 items", 15, () => S.Stat("crafted") >= 50);
        A("cook_10", "Camp Chef", "Cook 10 meals", 8, () => S.Stat("cooked") >= 10);
        A("kills_50", "Monster Hunter", "Defeat 50 enemies", 10, () => S.Stat("kills") >= 50);
        A("mutants_25", "Crystal Breaker", "Defeat 25 crystal creatures", 10, () => S.Stat("mutantKills") >= 25);
        A("boss_alpha", "Top Dog", "Defeat the Alpha Wolf", 12, () => G.HasFlag("boss_AlphaWolf"));
        A("boss_brick", "Brick by Brick", "Defeat Brick, the raider boss", 12, () => G.HasFlag("boss_RaiderBoss"));
        A("boss_brute", "Shatterer", "Defeat the Crystal Brute", 12, () => G.HasFlag("boss_CrystalBrute"));
        A("boss_stalker", "Cold Blooded", "Defeat the Frost Stalker", 12, () => G.HasFlag("boss_FrostStalker"));
        A("boss_heart", "Heartbreaker", "Destroy the Crystal Heart", 38, () => G.HasFlag("boss_Heart"));
        A("raid_1", "Hold the Line", "Survive a raid", 8, () => S.Stat("raids") >= 1);
        A("flawless_3", "Not One Crumb", "Repel 3 raids without losing anything", 20, () => S.Stat("flawless") >= 3);
        A("architect", "Architect", "Rebuild every building at camp", 20, () =>
            G.Built("workbench") && G.Built("house1") && G.Built("house2") && G.Built("gunsmith") && G.Built("workshop") && G.Built("radio") && G.Built("lab"));
        A("master_builder", "Master Builder", "Get the Workbench and Stash to level 3", 15, () => G.BLevel("workbench") >= 3 && G.BLevel("stash") >= 3);
        A("full_house", "Full House", "Recruit every survivor", 20, () => S.Stat("recruited") >= 6);
        A("robots_3", "Robot Army", "Build 3 robots", 15, () => S.robots >= 3);
        A("explorer", "Explorer", "Open the way to every zone", 12, () => S.zonesUnlocked >= World.ZoneCount);
        A("archivist", "Archivist", "Read all 5 research notes", 10, () => G.HasFlag("note1") && G.HasFlag("note2") && G.HasFlag("note3") && G.HasFlag("note4") && G.HasFlag("note5"));
        A("decorator", "Decorator", "Place 10 decorations or defenses", 8, () => S.Stat("decor") >= 10);
        A("regular", "Regular", "Log in 7 days in a row", 12, () => S.streak >= 7);
        A("good_neighbor", "Good Neighbor", "Finish every side quest", 20, () => G.sideQuests != null && G.sideQuests.DoneCount >= G.sideQuests.all.Count);
        A("rich", "Treasure Hoard", "Have 1,000 gold at once", 0, () => S.coins >= 1000);
        A("savior", "Savior", "Finish the story", 50, () => G.HasFlag("ending"));
        A("scavenger", "Scavenger", "Search 30 cupboards, fridges and shelves", 10, () => S.Stat("searched") >= 30);
        A("dear_diary", "Dear Diary", "Find all 6 pages of Ellie's diary", 15, () => S.Stat("pages") >= Diary.Pages.Length);
        // v0.18: replay
        A("good_boy", "Good Boy", "Rescue Scout in the Deep Woods", 10, () => S.dogState > 0);
        A("digger", "Treasure Hound", "Dig up 10 things Scout found", 10, () => S.Stat("digs") >= 10);
        A("storm_10", "Storm Chaser", "Clear 10 waves of the Crystal Storm", 15, () => S.Stat("storm_best") >= 10);
        A("storm_20", "Eye of the Storm", "Clear 20 waves of the Crystal Storm", 30, () => S.Stat("storm_best") >= 20);
        A("curator", "Curator", "Have 10 things in your collection", 10, () => S.collection.Count >= 10);
        A("museum", "Museum Piece", "Find every old-world relic", 30, () => G.collections != null && G.collections.RelicCount >= Collections.Relics);
        A("again", "Once More, With Feeling", "Start a New Game+", 20, () => S.ngLoop >= 1);
        A("loop_3", "Groundhog Summer", "Reach loop 3 of New Game+", 30, () => S.ngLoop >= 2);
        A("hard_heart", "Tough as Nails", "Destroy the Crystal Heart on Hard", 25, () => G.HasFlag("hard_heart"));
        A("picked_clean", "Picked Clean", "Search every building top to bottom", 25, () =>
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
        if (G.InArena) return;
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
