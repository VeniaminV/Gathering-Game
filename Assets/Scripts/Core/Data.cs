using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum Res { Wood, Stone, Scrap, Fiber, Crystal }

// append only! saves store these as numbers
public enum Item
{
    None, StoneAxe, StonePickaxe, MetalAxe, MetalPickaxe,
    Bat, Bow, Pistol, CrystalBlade,
    Arrow, Bullet,
    Berries, CannedFood, Bandage, Medkit,
    RawMeat, CookedMeat, Stew, CrystalRifle, CrystalCell, CrystalLantern, Tonic
}

public enum StationType { Workbench, Gunsmith, Workshop, Campfire, Lab }

public enum EnemyKind { Wolf, Boar, Raider, Mutant, MutantBoar, FrostWolf, Crawler, AlphaWolf, RaiderBoss, CrystalBrute, FrostStalker, Heart }

public class Recipe
{
    public string name, desc;
    public Item item;
    public int count = 1;
    public int[] cost;
    public Item needItem;      // optional item ingredient
    public int needCount;
    public Item needItem2;
    public int needCount2;
    public StationType station;
    public int minLevel = 1;   // station level needed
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

public class BuildingDef
{
    public string id, title;
    public int maxLevel;
    public int[][] upCost;     // upCost[n] = cost to go from level n+1 to n+2
    public string[] effects;   // effects[n] = what level n+1 gives
    public StationType? station;
}

public class EnemyInfo
{
    public string name, desc;
    public bool boss;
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
    public static readonly string[] ResTips =
    {
        "Trees everywhere. An axe makes it much faster.",
        "Rocks. A pickaxe speeds it up.",
        "Junk piles, cars and ruins. Rook and Ada need lots of it.",
        "Tall grass bushes. Used for bandages, bows and backpacks.",
        "Grows around the crater. Needs a Metal Pickaxe. It hums when you hold it."
    };

    // units per minute a worker brings in; valuable stuff comes in slower
    public static readonly float[] WorkerRate = { 6f, 4f, 3f, 6f, 1f };

    public static readonly int ItemCount = Enum.GetValues(typeof(Item)).Length;
    public static readonly Item[] Weapons = { Item.None, Item.Bat, Item.Bow, Item.Pistol, Item.CrystalBlade, Item.CrystalRifle };
    public static readonly Item[] Heals = { Item.Berries, Item.CannedFood, Item.CookedMeat, Item.Bandage, Item.Stew, Item.Medkit, Item.Tonic };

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
            case Item.CrystalRifle: return "Crystal Rifle";
            case Item.CrystalCell: return "Crystal Cells";
            case Item.CrystalLantern: return "Crystal Lantern";
            case Item.CannedFood: return "Canned Food";
            case Item.RawMeat: return "Raw Meat";
            case Item.CookedMeat: return "Cooked Meat";
            case Item.Stew: return "Hearty Stew";
            case Item.Tonic: return "Crystal Tonic";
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
            case Item.CookedMeat: return 35;
            case Item.Bandage: return 35;
            case Item.Stew: return 60;
            case Item.Medkit: return 80;
            case Item.Tonic: return 150;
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
            case Item.CrystalRifle: return new WeaponInfo { dmg = 42, range = 26, rate = 0.45f, ranged = true, ammo = Item.CrystalCell, projSpeed = 45, crystal = true };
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

    // decor / defenses you place freely inside camp ------------------------
    public static readonly string[] DecorNames = { "Campfire", "Fence", "Lamp Post", "Flower Planter", "Bench", "Wooden Wall", "Spike Trap", "Turret", "Picnic Table", "Veggie Garden", "Water Well", "Scarecrow" };
    public static readonly string[] DecorNotes = { "heals you nearby", "slows raiders a bit", "lights up at night", "pretty!", "a place to sit", "blocks raiders until broken", "hurts and slows enemies", "shoots enemies near camp", "lunch for everyone", "carrots and cabbages", "every camp needs one", "keeps the crows away (mostly)" };
    public static readonly int[][] DecorCosts =
    {
        C(wood: 5, stone: 3), C(wood: 3), C(wood: 1, scrap: 4), C(stone: 4, fiber: 2), C(wood: 6),
        C(wood: 8, stone: 4), C(wood: 4, scrap: 6), C(stone: 10, scrap: 25, crystal: 2),
        C(wood: 8), C(wood: 4, fiber: 6), C(wood: 4, stone: 12), C(wood: 3, fiber: 5)
    };
    // building + level needed to unlock each decor (null = always)
    public static readonly string[] DecorNeedsBuilding = { null, null, null, null, null, "workbench", "workbench", "workshop", null, null, null, null };
    public static readonly int[] DecorNeedsLevel = { 0, 0, 0, 0, 0, 2, 2, 2, 0, 0, 0, 0 };

    // base buildings + upgrades ---------------------------------------------
    public static readonly Dictionary<string, BuildingDef> Buildings = new Dictionary<string, BuildingDef>
    {
        { "workbench", new BuildingDef { id = "workbench", title = "Workbench", maxLevel = 3, station = StationType.Workbench,
            upCost = new[] { C(wood: 20, stone: 15, scrap: 10), C(wood: 40, stone: 30, scrap: 30, crystal: 5) },
            effects = new[] { "Basic tools, bat, bandages", "Bow, metal tools, medkits, walls & spike traps", "Crystal Blade, crafting 30% faster" } } },
        { "house1", new BuildingDef { id = "house1", title = "House", maxLevel = 2,
            upCost = new[] { C(wood: 30, stone: 20, scrap: 5, fiber: 10) }, effects = new[] { "2 beds", "3 beds" } } },
        { "house2", new BuildingDef { id = "house2", title = "House", maxLevel = 2,
            upCost = new[] { C(wood: 30, stone: 20, scrap: 5, fiber: 10) }, effects = new[] { "2 beds", "3 beds" } } },
        { "stash", new BuildingDef { id = "stash", title = "Stash", maxLevel = 3,
            upCost = new[] { C(wood: 20, stone: 10, scrap: 10), C(wood: 40, stone: 30, scrap: 30) },
            effects = new[] { "Stores everything you bring home", "+2h offline gathering", "+4h offline gathering, auto-deposit from further away" } } },
        { "gunsmith", new BuildingDef { id = "gunsmith", title = "Gunsmith Stand", maxLevel = 2, station = StationType.Gunsmith,
            upCost = new[] { C(wood: 10, stone: 10, scrap: 30) }, effects = new[] { "Arrows, bullets, trading", "Pistol, ammo crafts give 50% more" } } },
        { "workshop", new BuildingDef { id = "workshop", title = "Workshop", maxLevel = 2, station = StationType.Workshop,
            upCost = new[] { C(wood: 20, stone: 20, scrap: 40, crystal: 5) }, effects = new[] { "Helper and Hauler robots", "Guard Bots and Turrets" } } },
        { "campfire", new BuildingDef { id = "campfire", title = "Campfire", maxLevel = 2, station = StationType.Campfire,
            upCost = new[] { C(wood: 15, stone: 15, scrap: 5) }, effects = new[] { "Cook meat, heals you nearby", "Cooking pot: Hearty Stew" } } },
        { "lab", new BuildingDef { id = "lab", title = "Lab", maxLevel = 1, station = StationType.Lab,
            upCost = new int[0][], effects = new[] { "Crystal tech: lantern, rifle, tonic" } } },
        { "radio", new BuildingDef { id = "radio", title = "Radio Mast", maxLevel = 1,
            upCost = new int[0][], effects = new[] { "Fast travel between zones" } } },
    };

    public static string StationBuilding(StationType st)
    {
        switch (st)
        {
            case StationType.Gunsmith: return "gunsmith";
            case StationType.Workshop: return "workshop";
            case StationType.Campfire: return "campfire";
            case StationType.Lab: return "lab";
        }
        return "workbench";
    }

    // enemies ---------------------------------------------------------------
    public static EnemyInfo Enemy(EnemyKind k)
    {
        switch (k)
        {
            case EnemyKind.Wolf: return new EnemyInfo { name = "Wolf", desc = "Hunts in the suburbs and forest. Fast, but goes down quick." };
            case EnemyKind.Boar: return new EnemyInfo { name = "Boar", desc = "Tough forest animal. Good source of meat." };
            case EnemyKind.Raider: return new EnemyInfo { name = "Raider", desc = "Survivors who chose to take instead of build. Sometimes carry food and bullets." };
            case EnemyKind.Mutant: return new EnemyInfo { name = "Mutant", desc = "A person changed by the crystal. Shrugs off melee hits - use bows, guns or crystal weapons." };
            case EnemyKind.MutantBoar: return new EnemyInfo { name = "Mutant Boar", desc = "Crystal shards growing out of its back. Comes out at night." };
            case EnemyKind.FrostWolf: return new EnemyInfo { name = "Frost Wolf", desc = "White-furred wolves of the frozen north. They hit harder." };
            case EnemyKind.Crawler: return new EnemyInfo { name = "Crystal Crawler", desc = "Little skittering shards of the crystal itself. Weak alone, dangerous in swarms." };
            case EnemyKind.AlphaWolf: return new EnemyInfo { name = "Alpha Wolf", desc = "Leader of the suburb pack. Howls for backup and lunges.", boss = true };
            case EnemyKind.RaiderBoss: return new EnemyInfo { name = "Brick, Raider Boss", desc = "Runs the raider gang. Slams the ground - step out of the red circle!", boss = true };
            case EnemyKind.CrystalBrute: return new EnemyInfo { name = "Crystal Brute", desc = "A giant fused with crystal. Fires shard volleys.", boss = true };
            case EnemyKind.FrostStalker: return new EnemyInfo { name = "Frost Stalker", desc = "A frozen mutant beast. Watch the red line - it charges.", boss = true };
            case EnemyKind.Heart: return new EnemyInfo { name = "The Crystal Heart", desc = "The living core that fell from the sky. Everything starts here.", boss = true };
        }
        return new EnemyInfo { name = k.ToString(), desc = "" };
    }

    public static readonly Dictionary<string, string> Bios = new Dictionary<string, string>
    {
        { "mara", "Used to run a bakery on Maple Street. Stayed behind to look for her sister. Fast with an axe, faster with jokes." },
        { "tobi", "A teenage hunter who lived alone in the woods for two winters. Quiet, but notices everything." },
        { "rook", "Ex-army armorer. Can fix anything with a spring and some duct tape. Doesn't like talking about the stadium." },
        { "ada", "Engineering student who stayed to study the crystals. Thinks they're trying to communicate." },
        { "lena", "Lost her shelter to raiders. Organized, stubborn, and keeps a list of everything." },
        { "ilse", "Crystal researcher from the northern station. Wrote the logs you've been finding. Knows how this ends." },
    };

    // recipes ---------------------------------------------------------------
    // order matters: saves store recipe indexes, so only ever append
    public static readonly List<Recipe> Recipes = new List<Recipe>
    {
        new Recipe { name = "Stone Axe", item = Item.StoneAxe, cost = C(wood: 6, stone: 4, fiber: 2), single = true, desc = "Chop wood faster" },
        new Recipe { name = "Stone Pickaxe", item = Item.StonePickaxe, cost = C(wood: 6, stone: 6, fiber: 2), single = true, desc = "Mine stone & scrap faster" },
        new Recipe { name = "Bat", item = Item.Bat, cost = C(wood: 8, scrap: 2), single = true, desc = "16 damage melee" },
        new Recipe { name = "Bandage", item = Item.Bandage, cost = C(fiber: 4), desc = "+35 health" },
        new Recipe { name = "Backpack Upgrade (+20)", item = Item.None, cost = C(fiber: 12, scrap: 6), desc = "Carry more per trip",
            onCraft = () => GameManager.I.S.backpackCap += 20, show = () => GameManager.I.S.backpackCap < 140 },
        new Recipe { name = "Bow", item = Item.Bow, cost = C(wood: 12, fiber: 8), time = 15, single = true, minLevel = 2, desc = "Ranged, uses arrows" },
        new Recipe { name = "Metal Axe", item = Item.MetalAxe, cost = C(wood: 6, scrap: 14), time = 20, single = true, minLevel = 2, desc = "3x chopping speed" },
        new Recipe { name = "Metal Pickaxe", item = Item.MetalPickaxe, cost = C(wood: 6, scrap: 16), time = 20, single = true, minLevel = 2, desc = "3x mining, can mine crystal" },
        new Recipe { name = "Medkit", item = Item.Medkit, cost = C(fiber: 10, scrap: 4, crystal: 1), time = 10, minLevel = 2, desc = "+80 health" },
        new Recipe { name = "Crystal Blade", item = Item.CrystalBlade, cost = C(scrap: 20, crystal: 10), time = 40, single = true, minLevel = 3, desc = "45 damage, full damage vs mutants" },

        new Recipe { name = "Arrows x10", item = Item.Arrow, count = 10, cost = C(wood: 4, stone: 2), station = StationType.Gunsmith },
        new Recipe { name = "Bullets x10", item = Item.Bullet, count = 10, cost = C(stone: 2, scrap: 6), station = StationType.Gunsmith },
        new Recipe { name = "Pistol", item = Item.Pistol, cost = C(wood: 5, scrap: 25), station = StationType.Gunsmith, time = 30, single = true, minLevel = 2, desc = "Fast ranged, uses bullets" },
        new Recipe { name = "Trade: Canned Food x2", item = Item.CannedFood, count = 2, cost = C(wood: 5, fiber: 5), station = StationType.Gunsmith },

        new Recipe { name = "Helper Robot", item = Item.None, cost = C(scrap: 30, crystal: 5), station = StationType.Workshop, time = 60,
            onCraft = () => GameManager.I.AddRobot(0), desc = "Gathers any resource, no bed needed" },
        new Recipe { name = "Medkit (Ada's recipe)", item = Item.Medkit, cost = C(fiber: 6, scrap: 6), station = StationType.Workshop, time = 8 },

        // ---- added in the content update ----
        new Recipe { name = "Cooked Meat", item = Item.CookedMeat, cost = C(wood: 1), needItem = Item.RawMeat, needCount = 1, station = StationType.Campfire, desc = "+35 health" },
        new Recipe { name = "Hearty Stew", item = Item.Stew, cost = C(fiber: 2), needItem = Item.RawMeat, needCount = 2, needItem2 = Item.Berries, needCount2 = 3,
            station = StationType.Campfire, minLevel = 2, time = 6, desc = "+60 health" },
        new Recipe { name = "Hauler Bot", item = Item.None, cost = C(stone: 10, scrap: 25, crystal: 2), station = StationType.Workshop, time = 45,
            onCraft = () => GameManager.I.AddRobot(1), desc = "Follows you and beams your backpack home" },
        new Recipe { name = "Guard Bot", item = Item.None, cost = C(scrap: 40, crystal: 6), station = StationType.Workshop, time = 60, minLevel = 2,
            onCraft = () => GameManager.I.AddRobot(2), desc = "Patrols camp and shoots raiders" },
        new Recipe { name = "Crystal Lantern", item = Item.CrystalLantern, cost = C(scrap: 10, crystal: 8), station = StationType.Lab, time = 20, single = true,
            desc = "Calms the crystal. Needed to enter the Hollow" },
        new Recipe { name = "Crystal Rifle", item = Item.CrystalRifle, cost = C(scrap: 30, crystal: 15), station = StationType.Lab, time = 45, single = true,
            desc = "42 damage, long range, uses crystal cells" },
        new Recipe { name = "Crystal Cells x10", item = Item.CrystalCell, count = 10, cost = C(scrap: 4, crystal: 3), station = StationType.Lab },
        new Recipe { name = "Crystal Tonic", item = Item.Tonic, cost = C(fiber: 6, crystal: 4), station = StationType.Lab, time = 10, desc = "Fully heals you" },
    };
}
