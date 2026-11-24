using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum Res { Wood, Stone, Scrap, Fiber, Crystal }

public enum Item
{
    None, StoneAxe, StonePickaxe, MetalAxe, MetalPickaxe,
    Bat, Bow, Pistol, CrystalBlade,
    Arrow, Bullet,
    Berries, CannedFood, Bandage, Medkit
}

public enum StationType { Workbench, Gunsmith, Workshop }

public enum EnemyKind { Wolf, Boar, Raider, Mutant, MutantBoar }

public class Recipe
{
    public string name;
    public Item item;
    public int count = 1;
    public int[] cost;
    public StationType station;
    public float time;
    public Action onCraft;
    public Func<bool> show;
    public bool single;
}

public class WeaponInfo
{
    public float dmg, range, rate, projSpeed;
    public bool ranged, crystal;
    public Item ammo;
}

public static class Data
{
    public const int ResCount = 5;
    public static readonly string[] ResNames = { "Wood", "Stone", "Scrap", "Fiber", "Crystal" };
    public static readonly Color[] ResColors =
    {
        new Color(0.66f, 0.45f, 0.25f), new Color(0.62f, 0.63f, 0.66f), new Color(0.72f, 0.45f, 0.3f),
        new Color(0.55f, 0.8f, 0.35f), new Color(0.8f, 0.45f, 1f)
    };

    // units per minute a worker brings in; valuable stuff comes in slower
    public static readonly float[] WorkerRate = { 6f, 4f, 3f, 6f, 1f };

    public static readonly int ItemCount = Enum.GetValues(typeof(Item)).Length;
    public static readonly Item[] Weapons = { Item.None, Item.Bat, Item.Bow, Item.Pistol, Item.CrystalBlade };
    public static readonly Item[] Heals = { Item.Berries, Item.CannedFood, Item.Bandage, Item.Medkit };

    public static string Name(Item i)
    {
        switch (i)
        {
            case Item.None: return "Fists";
            case Item.StoneAxe: return "Stone Axe";
            case Item.StonePickaxe: return "Stone Pickaxe";
            case Item.MetalAxe: return "Metal Axe";
            case Item.MetalPickaxe: return "Metal Pickaxe";
            case Item.CrystalBlade: return "Crystal Blade";
            case Item.CannedFood: return "Canned Food";
            case Item.Arrow: return "Arrows";
            case Item.Bullet: return "Bullets";
        }
        return i.ToString();
    }

    public static int Heal(Item i)
    {
        switch (i)
        {
            case Item.Berries: return 10;
            case Item.CannedFood: return 25;
            case Item.Bandage: return 35;
            case Item.Medkit: return 80;
        }
        return 0;
    }

    public static WeaponInfo Weapon(Item i)
    {
        switch (i)
        {
            case Item.Bat: return new WeaponInfo { dmg = 16, range = 2.1f, rate = 0.55f };
            case Item.Bow: return new WeaponInfo { dmg = 22, range = 18, rate = 0.8f, ranged = true, ammo = Item.Arrow, projSpeed = 22 };
            case Item.Pistol: return new WeaponInfo { dmg = 28, range = 22, rate = 0.35f, ranged = true, ammo = Item.Bullet, projSpeed = 40 };
            case Item.CrystalBlade: return new WeaponInfo { dmg = 45, range = 2.5f, rate = 0.5f, crystal = true };
        }
        return new WeaponInfo { dmg = 6, range = 1.7f, rate = 0.5f };
    }

    public static int[] C(int wood = 0, int stone = 0, int scrap = 0, int fiber = 0, int crystal = 0)
    {
        return new[] { wood, stone, scrap, fiber, crystal };
    }

    public static string CostText(int[] c)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < ResCount; i++)
        {
            if (c[i] <= 0) continue;
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(c[i]).Append(' ').Append(ResNames[i]);
        }
        return sb.Length == 0 ? "free" : sb.ToString();
    }

    public static readonly string[] DecorNames = { "Campfire", "Fence", "Lamp Post", "Flower Planter", "Bench" };
    public static readonly int[][] DecorCosts =
    {
        C(wood: 5, stone: 3), C(wood: 3), C(wood: 1, scrap: 4), C(stone: 4, fiber: 2), C(wood: 6)
    };

    // order matters: saves store recipe indexes
    public static readonly List<Recipe> Recipes = new List<Recipe>
    {
        new Recipe { name = "Stone Axe", item = Item.StoneAxe, cost = C(wood: 6, stone: 4, fiber: 2), single = true },
        new Recipe { name = "Stone Pickaxe", item = Item.StonePickaxe, cost = C(wood: 6, stone: 6, fiber: 2), single = true },
        new Recipe { name = "Bat", item = Item.Bat, cost = C(wood: 8, scrap: 2), single = true },
        new Recipe { name = "Bandage", item = Item.Bandage, cost = C(fiber: 4) },
        new Recipe { name = "Backpack Upgrade (+20)", item = Item.None, cost = C(fiber: 12, scrap: 6),
            onCraft = () => GameManager.I.S.backpackCap += 20, show = () => GameManager.I.S.backpackCap < 140 },
        new Recipe { name = "Bow", item = Item.Bow, cost = C(wood: 12, fiber: 8), time = 15, single = true },
        new Recipe { name = "Metal Axe", item = Item.MetalAxe, cost = C(wood: 6, scrap: 14), time = 20, single = true },
        new Recipe { name = "Metal Pickaxe", item = Item.MetalPickaxe, cost = C(wood: 6, scrap: 16), time = 20, single = true },
        new Recipe { name = "Medkit", item = Item.Medkit, cost = C(fiber: 10, scrap: 4, crystal: 1), time = 10 },
        new Recipe { name = "Crystal Blade", item = Item.CrystalBlade, cost = C(scrap: 20, crystal: 10), time = 40, single = true },

        new Recipe { name = "Arrows x10", item = Item.Arrow, count = 10, cost = C(wood: 4, stone: 2), station = StationType.Gunsmith },
        new Recipe { name = "Bullets x10", item = Item.Bullet, count = 10, cost = C(stone: 2, scrap: 6), station = StationType.Gunsmith },
        new Recipe { name = "Pistol", item = Item.Pistol, cost = C(wood: 5, scrap: 25), station = StationType.Gunsmith, time = 30, single = true },
        new Recipe { name = "Trade: Canned Food x2", item = Item.CannedFood, count = 2, cost = C(wood: 5, fiber: 5), station = StationType.Gunsmith },

        new Recipe { name = "Helper Robot", item = Item.None, cost = C(scrap: 30, crystal: 5), station = StationType.Workshop, time = 60,
            onCraft = () => GameManager.I.AddRobot() },
        new Recipe { name = "Medkit (Ada's recipe)", item = Item.Medkit, cost = C(fiber: 6, scrap: 6), station = StationType.Workshop, time = 8 },
    };
}
