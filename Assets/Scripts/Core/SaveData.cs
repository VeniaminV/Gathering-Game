using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable] public class SurvivorSave { public string id; public int state; public int assigned = -1; public int role; public int haul; public float hx, hz; public int[] cargo; } // haul = hauler bot state
[Serializable] public class KV { public string k; public int v; }
[Serializable] public class ChestSave { public string id; public int night; public List<KV> items = new List<KV>(); } // what's left in a container (v0.26)
[Serializable] public class DecorSave { public int type; public float x, z, rot; public float hp = -1; } // hp -1 = full
[Serializable] public class CraftJob { public int recipe; public long endTicks; public int left; public float each; } // v0.44: left = more to make after this one, each = seconds apiece
[Serializable] public class PlotSave { public string id; public int crop = -1; public float grow, wet; } // grow 0..1, wet = seconds of watering left
[Serializable] public class AreaSave { public string id; public int killed; public bool boss; public long resetTicks; public List<string> crates = new List<string>(); } // v0.35: a cleared place's 4-hour clock
[Serializable] public class BagSave { public float x, z; public int[] res; public int arrows, bullets; } // v0.35: dropped loot bags survive a reload
[Serializable] public class TripSave { public string dest; public List<string> team = new List<string>(); public long endTicks; }

[Serializable]
public class SaveData
{
    // a brand-new save is already up to date. (Starting at version 0 made the first reload "upgrade" it like an
    // ancient save: past the Heart, the quest skipped the whole Coast act; a tier-3+ bat got swapped. v0.24)
    public static SaveData Fresh() => new SaveData { meleeVer = 1, questVer = 1, levelVer = 1, stashVer = 1, hotbar = new List<int> { -1, -1, -1, -1, -1 } }; // 5 empty quick slots, the same as a loaded save has

    public int[] carried = new int[Data.ResCount];
    public int[] stored = new int[Data.ResCount];
    public int[] gathered = new int[Data.ResCount];
    public int[] xp = new int[Data.ResCount];
    public bool[] discovered = new bool[Data.ResCount];
    public int[] items = new int[Data.ItemCount];
    public int backpackCap = 40;
    public int quest;
    public int stepKills;
    public int zonesUnlocked = 1;
    public List<string> built = new List<string>();
    public List<string> flags = new List<string>();
    public List<SurvivorSave> survivors = new List<SurvivorSave>();
    public List<DecorSave> decor = new List<DecorSave>();
    public int layout; // camp layout version the decor was placed in (1 = v0.11 districts)
    public List<TripSave> trips = new List<TripSave>();   // survivors out on expeditions
    public List<string> tripLog = new List<string>();     // the last few trips that came back
    public int fedNight = -99;
    public List<PlotSave> plots = new List<PlotSave>();
    public int[] gear = new int[3]; // equipped armor (Item ids) for head, body, feet
    public int arrowType, bulletType;  // 0 normal, 1 fire / crystal, 2 poison
    public float genFuel;              // seconds of generator power left
    public int repScav, repRaid = -10;  // faction reputation (-100..100): Wayfarers, raiders
    public int questVer; // 1 = has the v0.16 coast act after the Heart
    public int diveRun;  // how many times you've gone down the Sinkhole
    public int ngLoop;   // New Game+ (v0.18): 0 = first run, 1 = second time through...
    public List<KV> ngLevels = new List<KV>();            // station levels reached in earlier loops: those recipes stay unlocked
    public List<string> collection = new List<string>();  // trophies and old-world relics (kept through New Game+)
    public int difficulty = 1;      // 0 Cozy, 1 Normal, 2 Hard (v0.19 - changeable any time in Settings)
    public int dogState;            // Scout the dog: 0 not found yet, 1 follows you, 2 stays at camp
    public float dogHp = -1, dogRest; // his health; seconds left resting at camp after he got knocked down
    public int envoyNight = -1, tradeVisit = -1, tradeMask, wayStep, wayMark, raidStep;                            // the night the workers last had a shared meal
    public List<CraftJob> jobs = new List<CraftJob>();
    public int coins = 50;
    public bool adFree;
    public int robots;
    public int workerLevel = 1;
    public int batTier, bowTier; // weapon upgrades: 0 = Bat/Bow
    public int meleeVer;          // 1 = the 9-step melee line (v0.8+)
    public float buffSprint, buffDmg, buffGather, fedTime; // food buffs, seconds left
    public List<KV> bdmg = new List<KV>(); // raid damage on camp buildings
    public int nextRaid = -1;     // raid type picked at dusk
    public List<KV> depleted = new List<KV>(); // mined-out deposits: key -> night it ran out
    public List<KV> caches = new List<KV>();   // explore-site caches: id -> night they were emptied
    public bool carFixed; public float carFuel, carX, carZ, carYaw; // v0.37: your truck
    public int stashBonus, stashVer;                         // v0.36: extra Stash room (old saves get room for what they already had)
    public List<AreaSave> areaResets = new List<AreaSave>(); // v0.35: places you cleared, and when they come back
    public List<BagSave> bags = new List<BagSave>();         // v0.35: loot bags you dropped when knocked out
    public List<ChestSave> chests = new List<ChestSave>(); // v0.26: loot left in containers until you take it
    public int levelVer;                                    // v0.33: 1 = the workbench level fix-up has run (new saves start at 1)
    public List<int> hotbar = new List<int>();             // v0.26: quick slots 1-5 (item id, -1 = empty)
    public List<int> hotbarSeen = new List<int>();         // weapons already put on the bar once (so a cleared slot stays clear)
    public int quickFood = -1;                             // v0.26: what F eats (-1 = pick for me)
    public long boostEndTicks;
    public float health = 100;
    public int weapon;
    public float px, pz = 6;
    public float time = 0.3f;
    public long lastSaveTicks;
    public int skin, shirt = 1, pants, hair;
    public int body; // v0.28: which survivor you play, 0 = boy, 1 = girl

    // content update
    public List<KV> levels = new List<KV>();     // building levels
    public List<KV> stats = new List<KV>();      // lifetime counters (kills, crafted, cooked...)
    public List<KV> marks = new List<KV>();      // stat snapshots for daily/weekly/side quests
    public string dailyKey = "", weeklyKey = "", lastLogin = "";
    public int streak, nights;
    public bool loginClaimed;

    public int Get(List<KV> list, string k)
    {
        foreach (var kv in list) if (kv.k == k) return kv.v;
        return 0;
    }

    public void Set(List<KV> list, string k, int v)
    {
        foreach (var kv in list) if (kv.k == k) { kv.v = v; return; }
        list.Add(new KV { k = k, v = v });
    }

    public int Stat(string k) => Get(stats, k);
    public void AddStat(string k, int n = 1) => Set(stats, k, Get(stats, k) + n);
}

public static class SaveSystem
{
    // save slots (v0.19): slot 1 keeps the old file name so existing saves just show up there
    public const int Slots = 3;
    public static int Slot
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt("sc_slot", 0), 0, Slots - 1);
        set { PlayerPrefs.SetInt("sc_slot", Mathf.Clamp(value, 0, Slots - 1)); PlayerPrefs.Save(); }
    }
    static string PathFor(int slot) => Path.Combine(Application.persistentDataPath, slot == 0 ? "survivalcraft_save.json" : $"survivalcraft_save_{slot + 1}.json");
    static string FilePath => PathFor(Slot);

    // a quick look at another slot (for the slot list); null = empty
    public static SaveData Peek(int slot)
    {
        try
        {
            var p = PathFor(slot);
            if (!File.Exists(p)) return null;
            var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(p));
            if (d != null) Fix(d);
            return d;
        }
        catch { return null; }
    }

    public static SaveData Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (d != null) { Fix(d); return d; }
            }
        }
        catch (Exception e) { Debug.LogWarning("Couldn't load save: " + e.Message); }
        var n = SaveData.Fresh();
        n.lastSaveTicks = DateTime.UtcNow.Ticks;
        return n;
    }

    static void Fix(SaveData d)
    {
        if (d.areaResets == null) d.areaResets = new List<AreaSave>();
        // v0.36: tools and armour upgrade in place - an old save keeps the best of each chain (and wears it if it wore a lower one)
        if (d.items != null && d.items.Length >= Data.ItemCount && d.gear != null)
            foreach (var ch in Data.Chains)
            {
                int best = -1;
                for (int j = ch.Length - 1; j >= 0 && best < 0; j--) if (d.items[(int)ch[j]] > 0) best = j;
                for (int j = 0; j < best; j++)
                {
                    int id = (int)ch[j];
                    d.items[id] = 0;
                    for (int sl = 0; sl < d.gear.Length; sl++) if (d.gear[sl] == id) d.gear[sl] = (int)ch[best];
                }
            }
        if (d.bags == null) d.bags = new List<BagSave>();
        if (d.items == null || d.items.Length < Data.ItemCount) Array.Resize(ref d.items, Data.ItemCount);
        if (d.carried == null || d.carried.Length < Data.ResCount) Array.Resize(ref d.carried, Data.ResCount);
        if (d.stored == null || d.stored.Length < Data.ResCount) Array.Resize(ref d.stored, Data.ResCount);
        if (d.gathered == null || d.gathered.Length < Data.ResCount) Array.Resize(ref d.gathered, Data.ResCount);
        if (d.xp == null || d.xp.Length < Data.ResCount) Array.Resize(ref d.xp, Data.ResCount);
        if (d.discovered == null || d.discovered.Length < Data.ResCount) Array.Resize(ref d.discovered, Data.ResCount);
        if (d.built == null) d.built = new List<string>();
        if (d.flags == null) d.flags = new List<string>();
        if (d.bdmg == null) d.bdmg = new List<KV>();
        if (d.depleted == null) d.depleted = new List<KV>();
        if (d.caches == null) d.caches = new List<KV>();
        if (d.chests == null) d.chests = new List<ChestSave>();
        foreach (var c in d.chests) if (c.items == null) c.items = new List<KV>();
        if (d.hotbar == null) d.hotbar = new List<int>();
        if (d.hotbarSeen == null) d.hotbarSeen = new List<int>();
        while (d.hotbar.Count < Hotbar.Slots) d.hotbar.Add(-1);
        if (d.meleeVer < 1) { if (d.batTier == 3) d.batTier = 4; else if (d.batTier >= 4) d.batTier = 7; d.meleeVer = 1; } // old Fighter Axe / Sword
        if (d.survivors == null) d.survivors = new List<SurvivorSave>();
        if (d.decor == null) d.decor = new List<DecorSave>();
        if (d.jobs == null) d.jobs = new List<CraftJob>();
        if (d.trips == null) d.trips = new List<TripSave>();
        foreach (var t in d.trips) if (t.team == null) t.team = new List<string>();
        if (d.tripLog == null) d.tripLog = new List<string>();
        if (d.plots == null) d.plots = new List<PlotSave>();
        if (d.ngLevels == null) d.ngLevels = new List<KV>();
        if (d.collection == null) d.collection = new List<string>();
        if (d.questVer < 1) { if (d.quest > QuestManager.HeartStep) d.quest += QuestManager.CoastSteps; d.questVer = 1; } // the coast act was slotted in after the Heart
        if (d.gear == null || d.gear.Length < 3) Array.Resize(ref d.gear, 3);
        d.jobs.RemoveAll(j => j.recipe < 0 || j.recipe >= Data.Recipes.Count);
        if (d.levels == null) d.levels = new List<KV>();
        if (d.stats == null) d.stats = new List<KV>();
        if (d.marks == null) d.marks = new List<KV>();
        if (d.dailyKey == null) d.dailyKey = "";
        if (d.weeklyKey == null) d.weeklyKey = "";
        if (d.lastLogin == null) d.lastLogin = "";
        // older saves: workbench recipes got level-gated, so don't lock players out of stuff they already reached.
        // Only once, for saves from before that (v0.33: it used to hand a free Workbench Lv 2 to any save past step 14 on every load)
        if (d.levelVer < 1) { if (d.built.Contains("workbench") && d.Get(d.levels, "workbench") == 0 && d.quest >= 14) d.Set(d.levels, "workbench", 2); d.levelVer = 1; }
    }

    public static void Save(SaveData d)
    {
        d.lastSaveTicks = DateTime.UtcNow.Ticks;
        try { File.WriteAllText(FilePath, JsonUtility.ToJson(d)); }
        catch (Exception e) { Debug.LogWarning("Couldn't save: " + e.Message); }
    }

    // a copy-paste code with the whole save inside, to move progress between phone and PC
    public static string Export(SaveData d)
    {
        d.lastSaveTicks = DateTime.UtcNow.Ticks;
        var bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(d));
        using (var ms = new MemoryStream())
        {
            using (var gz = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionMode.Compress)) gz.Write(bytes, 0, bytes.Length);
            return "SC1:" + Convert.ToBase64String(ms.ToArray());
        }
    }

    public static SaveData Import(string code)
    {
        try
        {
            code = code.Trim();
            if (!code.StartsWith("SC1:")) return null;
            var raw = Convert.FromBase64String(code.Substring(4));
            using (var ms = new MemoryStream(raw))
            using (var gz = new System.IO.Compression.GZipStream(ms, System.IO.Compression.CompressionMode.Decompress))
            using (var rd = new StreamReader(gz))
            {
                var d = JsonUtility.FromJson<SaveData>(rd.ReadToEnd());
                if (d != null) Fix(d);
                return d;
            }
        }
        catch (Exception e) { Debug.LogWarning("Bad save code: " + e.Message); return null; }
    }

    public static SaveData FromJson(string json)
    {
        try { var d = JsonUtility.FromJson<SaveData>(json); if (d != null) Fix(d); return d; }
        catch { return null; }
    }

    public static void WriteRaw(SaveData d)
    {
        try { File.WriteAllText(FilePath, JsonUtility.ToJson(d)); } catch (Exception e) { Debug.LogWarning(e.Message); }
    }

    public static void Delete()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }
}
