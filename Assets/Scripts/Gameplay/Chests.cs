using System.Collections.Generic;
using UnityEngine;

// v0.26: containers work like Last Day on Earth. Opening one fills it (if it's due), then you take what you want.
// Whatever doesn't fit stays in it (saved) until you come back. Keys: "r:Wood" resources, "i:Bandage" items, "gold".
public static class Chests
{
    static GameManager G => GameManager.I;
    public static ChestSave Into; // while set, Loot.Roll and friends fill this instead of giving straight to you

    public static string K(Res r) => "r:" + r;
    public static string K(Item it) => "i:" + it;
    public const string GoldKey = "gold";

    public static ChestSave Find(string id) => G.S.chests.Find(c => c.id == id);
    public static bool HasLoot(string id) { var c = Find(id); return c != null && c.items.Count > 0; }

    // a container being filled again (a refill throws out what was left, like LDoE)
    public static ChestSave Fresh(string id)
    {
        var c = Find(id);
        if (c == null) { c = new ChestSave { id = id }; G.S.chests.Add(c); }
        c.items.Clear();
        c.night = G.S.nights;
        return c;
    }

    public static void Put(ChestSave c, string key, int n)
    {
        if (c == null || n <= 0) return;
        var kv = c.items.Find(x => x.k == key);
        if (kv == null) c.items.Add(new KV { k = key, v = n }); else kv.v += n;
    }

    public static bool Parse(string key, out Res r, out Item it)
    {
        r = Res.Wood; it = Item.None;
        if (key.StartsWith("r:")) return System.Enum.TryParse(key.Substring(2), out r);
        if (key.StartsWith("i:")) { System.Enum.TryParse(key.Substring(2), out it); return false; }
        return false;
    }

    public static string Name(string key)
    {
        if (key == GoldKey) return "Gold";
        bool res = Parse(key, out var r, out var it);
        return res ? Data.ResNames[(int)r] : Data.Name(it);
    }

    // move one stack to you. Resources only as far as the backpack has room. Returns how many moved.
    public static int Take(ChestSave c, int index)
    {
        if (c == null || index < 0 || index >= c.items.Count) return 0;
        var kv = c.items[index];
        int n = kv.v;
        if (kv.k == GoldKey) G.S.coins += n;
        else if (Parse(kv.k, out var r, out var it))
        {
            n = Mathf.Min(n, Mathf.Max(0, G.S.backpackCap - G.CarriedCount));
            if (n > 0) G.AddCarried(r, n, false);
        }
        else G.S.items[(int)it] += n;
        kv.v -= n;
        if (kv.v <= 0) c.items.RemoveAt(index);
        if (n > 0) Hotbar.Noticed();
        return n;
    }

    public static int TakeAll(ChestSave c)
    {
        int moved = 0;
        for (int i = c.items.Count - 1; i >= 0; i--) moved += Take(c, i);
        return moved;
    }

    // put a whole backpack stack into the container (to make room for something better)
    public static void PutBack(ChestSave c, Res r)
    {
        int n = G.S.carried[(int)r];
        if (n <= 0) return;
        G.S.carried[(int)r] = 0;
        Put(c, K(r), n);
    }
}

// v0.26: five quick slots (keys 1-5) plus the F food. Weapons you get go on the bar by themselves the first time.
public static class Hotbar
{
    public const int Slots = 5;
    static GameManager G => GameManager.I;

    public static List<int> Bar { get { var b = G.S.hotbar; while (b.Count < Slots) b.Add(-1); return b; } }

    public static bool CanHold(Item it) => System.Array.IndexOf(Data.Weapons, it) > 0 || System.Array.IndexOf(Data.Heals, it) >= 0;
    public static bool IsFood(Item it) => System.Array.IndexOf(Data.Heals, it) >= 0;

    public static void Set(int slot, Item it)
    {
        var b = Bar;
        for (int i = 0; i < Slots; i++) if (b[i] == (int)it) b[i] = -1; // one slot per item
        if (slot >= 0 && slot < Slots) b[slot] = (int)it;
    }

    public static int SlotOf(Item it) => Bar.IndexOf((int)it);

    // a new weapon goes into the first empty slot (once: if you take it off the bar it stays off)
    public static void Noticed()
    {
        if (G == null || G.S == null) return;
        var b = Bar;
        foreach (var w in Data.Weapons)
        {
            if (w == Item.None || !G.Has(w) || G.S.hotbarSeen.Contains((int)w)) continue;
            G.S.hotbarSeen.Add((int)w);
            if (b.Contains((int)w)) continue;
            int free = b.IndexOf(-1);
            if (free >= 0) b[free] = (int)w;
        }
    }

    // press 1-5 / tap a slot
    public static void Use(int slot)
    {
        var b = Bar;
        if (slot < 0 || slot >= Slots || b[slot] < 0) return;
        var it = (Item)b[slot];
        if (System.Array.IndexOf(Data.Weapons, it) >= 0)
        {
            if (!G.Has(it)) { G.hud.ToastOnce($"You don't have a {Data.Name(it)} anymore"); return; }
            var info = Data.Weapon(it);
            if (G.player.Weapon == it && info.ranged) G.player.CycleAmmo(); else G.player.SelectWeapon(it);
            return;
        }
        if (!G.Has(it)) { G.hud.ToastOnce($"Out of {Data.Name(it)}"); return; }
        if (G.player.health >= G.player.maxHealth && Data.FoodBuff(it) == null) { G.hud.ToastOnce("Already at full health"); return; }
        G.player.Eat(it);
    }

    // what F would eat right now
    public static Item QuickFood()
    {
        if (G.S.quickFood >= 0 && G.Has((Item)G.S.quickFood)) return (Item)G.S.quickFood;
        foreach (var it in Data.Heals) if (G.Has(it)) return it;
        return Item.None;
    }
}
