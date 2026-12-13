using System.Linq;
using UnityEngine;

// cheats for testing. only reachable through the password-locked dev menu (pause menu / F9)
public static class DevTools
{
    public const string Password = "132";
    public static bool Unlocked;   // resets every time the game starts
    public static bool God;        // no damage, endless sprint
    public static int wrongTries;
    public static float lockedUntil;

    static GameManager G => GameManager.I;

    public static bool TryPassword(string code)
    {
        if (Time.unscaledTime < lockedUntil) return false;
        if (code == Password) { Unlocked = true; wrongTries = 0; return true; }
        if (++wrongTries >= 3) { lockedUntil = Time.unscaledTime + 30f; wrongTries = 0; }
        return false;
    }

    // story helpers (used by QuestStep.skip) -----------------------------------
    public static void Gathered(Res r, int n)
    {
        G.S.gathered[(int)r] = Mathf.Max(G.S.gathered[(int)r], n);
        if (!G.S.discovered[(int)r]) G.AddStored(r, 0);
    }

    public static void Give(Item i, int n = 1) { G.S.items[(int)i] = Mathf.Max(G.S.items[(int)i], n); }

    public static void Level(string id, int lvl)
    {
        Build(id);
        if (G.BLevel(id) < lvl) { G.S.Set(G.S.levels, id, lvl); G.world.RefreshBuilding(id); }
    }

    public static void Build(string id)
    {
        if (G.Built(id)) return;
        G.S.built.Add(id);
        foreach (var b in Interactable.All.OfType<RuinBuilding>().ToArray())
            if (b.id == id) { b.Refresh(); b.onBuilt?.Invoke(); }
        G.world.RefreshBuilding(id);
        foreach (var s in G.survivors)
            if (s.stationId == id && s.Recruited) s.PlaceFromSave();
    }

    public static void Recruit(string id)
    {
        var s = G.world.SurvivorById(id);
        if (s == null || s.Recruited) return;
        s.Save.state = 1;
        s.PlaceFromSave();
    }

    public static void OpenGate(int index)
    {
        foreach (var g in G.world.gates)
        {
            if (g.index != index) continue;
            G.SetFlag("boss_" + g.boss);
            G.S.zonesUnlocked = Mathf.Max(G.S.zonesUnlocked, index + 1);
            g.Refresh();
        }
    }

    // loot ---------------------------------------------------------------------
    public static void AddRes(int n)
    {
        for (int i = 0; i < Data.ResCount; i++) G.AddStored((Res)i, n);
        if (G.S.stored[0] > G.StashCap) G.FitStash(); // the dev pile shouldn't block drop-offs
    }

    public static void AllGear()
    {
        foreach (var it in new[] { Item.StoneAxe, Item.StonePickaxe, Item.MetalAxe, Item.MetalPickaxe, Item.Bat, Item.Bow, Item.Pistol,
                                   Item.CrystalBlade, Item.CrystalRifle, Item.CrystalLantern })
            Give(it);
        G.KeepBest(Item.MetalAxe); G.KeepBest(Item.MetalPickaxe); // v0.42: one per chain, as crafting and loading do
    }

    public static void Ammo(int n)
    {
        G.S.items[(int)Item.Arrow] += n;
        G.S.items[(int)Item.Bullet] += n;
        G.S.items[(int)Item.CrystalCell] += n;
    }

    public static void Heals(int n) { foreach (var h in Data.Heals) G.S.items[(int)h] += n; }

    public static void Parts() { foreach (var p in Data.Parts) Give(p); }

    public static void MaxWeapons()
    {
        Give(Item.Bat); Give(Item.Bow);
        G.S.batTier = Data.BatTiers.Length - 1;
        G.S.bowTier = Data.BowTiers.Length - 1;
    }

    public static void MaxBuildings()
    {
        foreach (var kv in Data.Buildings) Level(kv.Key, kv.Value.maxLevel);
    }

    public static void Heal()
    {
        var p = G.player;
        p.health = p.maxHealth;
        p.stamina = 1f;
    }

    public static void TeleportZone(int z)
    {
        G.S.zonesUnlocked = Mathf.Max(G.S.zonesUnlocked, z + 1);
        foreach (var g in G.world.gates) g.Refresh();
        G.player.Teleport(z == 0 ? World.BaseCenter + new Vector3(0, 0, -4f) : World.ZoneEntry(z) + new Vector3(0, 0, 3f));
    }

    public static void TeleportToQuest()
    {
        var q = G.quests.Current;
        var t = q?.target?.Invoke();
        if (t.HasValue) G.player.Teleport(t.Value + new Vector3(0, 0, -2.5f));
        else G.Toast("This step has no marker");
    }
}
