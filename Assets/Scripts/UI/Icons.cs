using System.Collections.Generic;
using UnityEngine;

// v0.36: the hand-painted item icons (Veniamin's Gemini sheets, cut by docs/tools/crop_icons.py into
// Resources/Icons/<key>.png). Anything without a picture keeps its old drawn shape.
public static class Icons
{
    static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

    public static Texture2D Get(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (!cache.TryGetValue(key, out var t)) { t = Resources.Load<Texture2D>("Icons/" + key); cache[key] = t; }
        return t;
    }

    public static string Of(Res r) => "res_" + r;
    public static string Of(Item it) => it == Item.Bat ? "bat_" + Data.BatTier : it == Item.Bow ? "bow_" + Data.BowTier : it.ToString();
    // a backpack/chest key: "r:Wood", "i:Medkit" or gold
    public static string OfThing(string key)
    {
        if (key == Chests.GoldKey) return "coins";
        return Chests.Parse(key, out var r, out var it) ? Of(r) : Of(it);
    }
    public static string OfDecor(int i) => "decor_" + i;

    // what a recipe makes
    public static string OfRecipe(Recipe rc)
    {
        string n = rc.name.StartsWith("Upgrade: ") ? rc.name.Substring(9) : rc.name;
        int b = System.Array.IndexOf(Data.BatTiers, n); if (b >= 0) return "bat_" + b;
        int w = System.Array.IndexOf(Data.BowTiers, n); if (w >= 0) return "bow_" + w;
        if (rc.item != Item.None) return Of(rc.item);
        if (n.Contains("Helper Robot")) return "HelperRobot";
        if (n.Contains("Hauler")) return "HaulerBot";
        if (n.Contains("Guard Bot")) return "GuardBot";
        if (n.StartsWith("Sell ")) return "coins";
        if (n.ToLowerInvariant().Contains("pack")) return n.Contains("Iron") || n.Contains("Big") || n.Contains("Large") || n.Contains("Leather") ? "BigBackpack" : "Backpack";
        if (n.Contains("Supply")) return "SupplyCrate";
        return null;
    }
}
