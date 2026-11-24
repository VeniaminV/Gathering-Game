using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable] public class SurvivorSave { public string id; public int state; public int assigned = -1; }
[Serializable] public class DecorSave { public int type; public float x, z, rot; }
[Serializable] public class CraftJob { public int recipe; public long endTicks; }

[Serializable]
public class SaveData
{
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
    public List<CraftJob> jobs = new List<CraftJob>();
    public int coins = 50;
    public bool adFree;
    public int robots;
    public int workerLevel = 1;
    public long boostEndTicks;
    public float health = 100;
    public int weapon;
    public float px, pz = 6;
    public float time = 0.3f;
    public long lastSaveTicks;
    public int skin, shirt = 1, pants, hair;
}

public static class SaveSystem
{
    static string FilePath => Path.Combine(Application.persistentDataPath, "survivalcraft_save.json");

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
        var n = new SaveData();
        n.lastSaveTicks = DateTime.UtcNow.Ticks;
        return n;
    }

    static void Fix(SaveData d)
    {
        if (d.items == null || d.items.Length < Data.ItemCount) Array.Resize(ref d.items, Data.ItemCount);
        if (d.carried == null || d.carried.Length < Data.ResCount) Array.Resize(ref d.carried, Data.ResCount);
        if (d.stored == null || d.stored.Length < Data.ResCount) Array.Resize(ref d.stored, Data.ResCount);
        if (d.gathered == null || d.gathered.Length < Data.ResCount) Array.Resize(ref d.gathered, Data.ResCount);
        if (d.xp == null || d.xp.Length < Data.ResCount) Array.Resize(ref d.xp, Data.ResCount);
        if (d.discovered == null || d.discovered.Length < Data.ResCount) Array.Resize(ref d.discovered, Data.ResCount);
        if (d.built == null) d.built = new List<string>();
        if (d.flags == null) d.flags = new List<string>();
        if (d.survivors == null) d.survivors = new List<SurvivorSave>();
        if (d.decor == null) d.decor = new List<DecorSave>();
        if (d.jobs == null) d.jobs = new List<CraftJob>();
        d.jobs.RemoveAll(j => j.recipe < 0 || j.recipe >= Data.Recipes.Count);
    }

    public static void Save(SaveData d)
    {
        d.lastSaveTicks = DateTime.UtcNow.Ticks;
        try { File.WriteAllText(FilePath, JsonUtility.ToJson(d)); }
        catch (Exception e) { Debug.LogWarning("Couldn't save: " + e.Message); }
    }

    public static void Delete()
    {
        if (File.Exists(FilePath)) File.Delete(FilePath);
    }
}
