using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum Res { Wood, Stone, Scrap, Fiber, Crystal, Iron, Copper, Coal, Gold }

// append only! saves store these as numbers
public enum Item
{
    None, StoneAxe, StonePickaxe, MetalAxe, MetalPickaxe,
    Bat, Bow, Pistol, CrystalBlade,
    Arrow, Bullet,
    Berries, CannedFood, Bandage, Medkit,
    RawMeat, CookedMeat, Stew, CrystalRifle, CrystalCell, CrystalLantern, Tonic,
    Nails, SteelPipe, AxeHead, SwordBlade, Sinew, YewStave, PulleySet, // weapon upgrade parts
    BerryJuice, BerryPie, MeatSkewer, SawBlade, HuntingKnife, SteelRod, CrystalCore, SpareParts,
    IronBar, CopperWire, GoldIngot, IronAxe, IronPickaxe, MinersLamp,
    Carrot, Potato, Corn, Pumpkin, Cotton, Flax, Herb, Cloth, VeggieSoup, PumpkinPie, HerbalTea, // farming (v0.13)
    Hide, Leather, WoolCap, PaddedJacket, WrappedBoots, LeatherCap, LeatherVest, LeatherBoots, // gear (v0.14)
    IronHelmet, IronChestplate, IronBoots, CrystalCirclet, CrystalArmor, CrystalGreaves,
    FireArrow, PoisonArrow, CrystalBullet, Scope, Grip, CrystalEdge, // ammo + weapon mods (v0.14)
    FishingRod, Fish, BigFish, GrilledFish, FishStew, // fishing (v0.14)
    KeycardRed, KeycardGreen, KeycardBlue // dungeon vaults (v0.17)
}

public enum StationType { Workbench, Gunsmith, Workshop, Campfire, Lab, Forge, Tannery }

public enum EnemyKind { Wolf, Boar, Raider, Mutant, MutantBoar, FrostWolf, Crawler, AlphaWolf, RaiderBoss, CrystalBrute, FrostStalker, Heart, RaiderBrute, Bomber, RaiderArcher, CaveBat, Crab, SeaMutant, TideWarden, DrownedSentinel }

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

// a place you can send survivors to (a timed trip) or go to yourself
public class ExpeditionDef
{
    public string id, name, desc, recruit;
    public int zone;           // needs zonesUnlocked > zone
    public int minutes;        // real-time trip length
    public int[] lo, hi;       // resources a team of one brings back
    public Item[] items; public int[] itemMax;
    public string[] events;    // a line about how the trip went
    public Color ground;
}

// a piece of armor: head (0), body (1) or feet (2), tier 1 cloth .. 4 crystal
public class GearDef
{
    public Item item;
    public int slot, tier;
    public float reduce;   // share of incoming damage it takes off
    public float speed;    // boots: faster walking
}

// something you can grow on a farm plot. You plant one of the crop itself and get a few back.
public class CropDef
{
    public Item item;
    public float minutes;      // real-time minutes to ripen in summer, unwatered
    public int yMin, yMax;
    public string use;
}

public class EnemyInfo
{
    public string name, desc;
    public bool boss;
}

public static class Data
{
    public const int ResCount = 9;
    public const int BasicRes = 5; // wood..crystal; the rest are ores from caves and side areas
    public static readonly string[] ResNames = { "Wood", "Stone", "Scrap", "Fiber", "Crystal", "Iron Ore", "Copper Ore", "Coal", "Gold Ore" };
    public static readonly Color[] ResColors =
    {
        new Color(0.66f, 0.45f, 0.25f), new Color(0.62f, 0.63f, 0.66f), new Color(0.72f, 0.45f, 0.3f),
        new Color(0.55f, 0.8f, 0.35f), new Color(0.8f, 0.45f, 1f),
        new Color(0.66f, 0.38f, 0.3f), new Color(0.85f, 0.52f, 0.3f), new Color(0.22f, 0.22f, 0.24f), new Color(0.95f, 0.78f, 0.3f)
    };
    public static bool IsOre(Res r) => (int)r >= BasicRes;
    public static readonly string[] ResTips =
    {
        "Trees everywhere. An axe makes it much faster.",
        "Rocks. A pickaxe speeds it up.",
        "Junk piles, cars and ruins. Rook and Ruvim need lots of it.",
        "Tall grass bushes. Used for bandages, bows and backpacks.",
        "Grows around the crater. Needs a Metal Pickaxe. It hums when you hold it.",
        "Rusty red veins in caves and rocky side areas. Needs a pickaxe. Smelt it at the Forge.",
        "Green-orange veins, mostly in the Metro Tunnels and the Rail Yard. Makes wire.",
        "Black rock in the Old Mine. Fuel for the Forge.",
        "Shiny veins deep in the Crystal Mine. Needs a Metal Pickaxe."
    };

    // units per minute a worker brings in; valuable stuff comes in slower
    public static readonly float[] WorkerRate = { 2.2f, 1.5f, 1.1f, 2.2f, 0.35f, 0.6f, 0.6f, 0.8f, 0.2f }; // per minute

    public static readonly int ItemCount = Enum.GetValues(typeof(Item)).Length;
    public static readonly Item[] Weapons = { Item.None, Item.Bat, Item.Bow, Item.Pistol, Item.CrystalBlade, Item.CrystalRifle };
    public static readonly Item[] Heals = { Item.Berries, Item.Carrot, Item.Corn, Item.CannedFood, Item.CookedMeat, Item.Bandage, Item.BerryJuice, Item.MeatSkewer, Item.BerryPie,
                                            Item.HerbalTea, Item.GrilledFish, Item.VeggieSoup, Item.PumpkinPie, Item.FishStew, Item.Stew, Item.Medkit, Item.Tonic };

    public static readonly CropDef[] Crops =
    {
        new CropDef { item = Item.Carrot, minutes = 8, yMin = 3, yMax = 5, use = "eat raw, Veggie Soup" },
        new CropDef { item = Item.Potato, minutes = 12, yMin = 3, yMax = 5, use = "Veggie Soup" },
        new CropDef { item = Item.Corn, minutes = 16, yMin = 2, yMax = 4, use = "eat raw, feed workers" },
        new CropDef { item = Item.Pumpkin, minutes = 24, yMin = 2, yMax = 3, use = "Pumpkin Pie" },
        new CropDef { item = Item.Cotton, minutes = 15, yMin = 2, yMax = 4, use = "Cloth" },
        new CropDef { item = Item.Flax, minutes = 10, yMin = 2, yMax = 4, use = "Cloth" },
        new CropDef { item = Item.Herb, minutes = 10, yMin = 2, yMax = 3, use = "Herbal Tea, bandages, tonic" },
    };
    public static readonly string[] GearSlots = { "Head", "Body", "Feet" };
    public static readonly string[] GearTiers = { "", "Cloth", "Leather", "Iron", "Crystal" };
    public static readonly GearDef[] Gear =
    {
        new GearDef { item = Item.WoolCap, slot = 0, tier = 1, reduce = 0.03f },
        new GearDef { item = Item.PaddedJacket, slot = 1, tier = 1, reduce = 0.06f },
        new GearDef { item = Item.WrappedBoots, slot = 2, tier = 1, reduce = 0.03f, speed = 0.03f },
        new GearDef { item = Item.LeatherCap, slot = 0, tier = 2, reduce = 0.06f },
        new GearDef { item = Item.LeatherVest, slot = 1, tier = 2, reduce = 0.11f },
        new GearDef { item = Item.LeatherBoots, slot = 2, tier = 2, reduce = 0.06f, speed = 0.05f },
        new GearDef { item = Item.IronHelmet, slot = 0, tier = 3, reduce = 0.09f },
        new GearDef { item = Item.IronChestplate, slot = 1, tier = 3, reduce = 0.16f },
        new GearDef { item = Item.IronBoots, slot = 2, tier = 3, reduce = 0.09f, speed = 0.05f },
        new GearDef { item = Item.CrystalCirclet, slot = 0, tier = 4, reduce = 0.13f },
        new GearDef { item = Item.CrystalArmor, slot = 1, tier = 4, reduce = 0.22f },
        new GearDef { item = Item.CrystalGreaves, slot = 2, tier = 4, reduce = 0.13f, speed = 0.08f },
    };
    public static GearDef GearOf(Item i) { foreach (var g in Gear) if (g.item == i) return g; return null; }

    public static int CropIndex(Item i) { for (int k = 0; k < Crops.Length; k++) if (Crops[k].item == i) return k; return -1; }
    public static readonly string[] SeasonNames = { "Spring", "Summer", "Autumn", "Winter" };
    public static readonly float[] SeasonGrow = { 1.25f, 1f, 0.85f, 0.5f }; // crops grow fastest in spring, barely in winter

    // food does more than heal: some meals give a buff, most can feed your workers, meat and berries make bait
    public static string FoodBuff(Item i)
    {
        switch (i)
        {
            case Item.BerryJuice: return "sprint lasts twice as long (3 min)";
            case Item.BerryPie: return "heals 2 HP/s for 20s";
            case Item.MeatSkewer: return "+25% damage (3 min)";
            case Item.Stew: return "+30% gathering speed (5 min)";
            case Item.PumpkinPie: return "+30% gathering and longer sprint (4 min)";
            case Item.HerbalTea: return "heals 2 HP/s for 25s";
        }
        return null;
    }

    public static int FeedSeconds(Item i)
    {
        switch (i)
        {
            case Item.Berries: return 240;
            case Item.BerryJuice: return 300;
            case Item.CannedFood: return 480;
            case Item.CookedMeat: case Item.MeatSkewer: return 600;
            case Item.BerryPie: return 900;
            case Item.Stew: return 1200;
            case Item.Carrot: return 240;
            case Item.Corn: return 300;
            case Item.VeggieSoup: return 1500;
            case Item.PumpkinPie: return 1800;
            case Item.GrilledFish: return 600;
            case Item.FishStew: return 1500;
        }
        return 0;
    }
    public static int FeedCount(Item i) => i == Item.Berries ? 5 : i == Item.Carrot ? 3 : 1;
    public static bool IsBait(Item i) => i == Item.RawMeat || i == Item.Berries;

    // weapon upgrade lines --------------------------------------------------
    public static readonly string[] BatTiers = { "Bat", "Spiked Bat", "Metal Bat", "Machete", "Fighter Axe", "Twin Daggers", "War Spear", "Sword", "Crystal Sword" };
    public static readonly string[] BatShort = { "Bat", "Spike", "Metal", "Mach.", "Axe", "Dagr", "Spear", "Sword", "C.Swd" };
    public static readonly string[] BowTiers = { "Bow", "Hunting Bow", "Longbow", "Compound Bow" };
    public static readonly Item[] BatParts = { Item.Nails, Item.SteelPipe, Item.SawBlade, Item.AxeHead, Item.HuntingKnife, Item.SteelRod, Item.SwordBlade, Item.CrystalCore }; // part for tier n -> n+1
    public static readonly Item[] BowParts = { Item.Sinew, Item.YewStave, Item.PulleySet };
    public static readonly Item[] Parts = { Item.Nails, Item.SteelPipe, Item.SawBlade, Item.AxeHead, Item.HuntingKnife, Item.SteelRod, Item.SwordBlade, Item.CrystalCore,
                                            Item.Sinew, Item.YewStave, Item.PulleySet };
    static SaveData Save => GameManager.I != null ? GameManager.I.S : null;
    public static int BatTier => Save != null ? Mathf.Clamp(Save.batTier, 0, BatTiers.Length - 1) : 0;
    public static int BowTier => Save != null ? Mathf.Clamp(Save.bowTier, 0, BowTiers.Length - 1) : 0;

    // a part is only useful (and only drops) while you still need it for a later upgrade
    public static bool PartNeeded(Item part)
    {
        int bi = Array.IndexOf(BatParts, part), wi = Array.IndexOf(BowParts, part);
        if (bi >= 0) return BatTier <= bi;
        if (wi >= 0) return BowTier <= wi;
        return false;
    }

    public static string PartWhere(Item part)
    {
        switch (part)
        {
            case Item.Nails: return "toolboxes and desks (the ranger's cabin has some for sure), supply crates";
            case Item.SteelPipe: return "Brick, the raider boss, carries one. Raiders sometimes drop them";
            case Item.SawBlade: return "toolboxes and shelves in the City Ruins (the corner store has one for sure), sometimes raiders";
            case Item.AxeHead: return "the hunter's cabin, lockers, sometimes raiders";
            case Item.HuntingKnife: return "Rook can make one at the Gunsmith (level 2), or check lockers";
            case Item.SteelRod: return "the research hut up north, sometimes city mutants";
            case Item.CrystalCore: return "the Crystal Brute carries one, or Dr. Ilse can grow one at the Lab";
            case Item.SwordBlade: return "the Frost Stalker guards one. Crystal creatures in the Hollow may drop one";
            case Item.Sinew: return "the Alpha Wolf, and sometimes regular wolves";
            case Item.YewStave: return "chopping trees in the Whispering Forest, or the hunter's toolbox";
            case Item.PulleySet: return "Ruvim can build one at the Workshop (level 2)";
        }
        return "";
    }

    public static string Name(Item i)
    {
        switch (i)
        {
            case Item.None: return "Fists";
            case Item.Bat: return BatTiers[BatTier];
            case Item.Bow: return BowTiers[BowTier];
            case Item.Nails: return "Box of Nails";
            case Item.SteelPipe: return "Steel Pipe";
            case Item.AxeHead: return "Axe Head";
            case Item.SwordBlade: return "Old Sword Blade";
            case Item.Sinew: return "Wolf Sinew";
            case Item.YewStave: return "Yew Stave";
            case Item.PulleySet: return "Pulley Set";
            case Item.SawBlade: return "Saw Blade";
            case Item.HuntingKnife: return "Hunting Knife";
            case Item.SteelRod: return "Steel Rod";
            case Item.CrystalCore: return "Crystal Core";
            case Item.BerryJuice: return "Berry Juice";
            case Item.BerryPie: return "Berry Pie";
            case Item.MeatSkewer: return "Meat Skewer";
            case Item.SpareParts: return "Spare Parts";
            case Item.IronBar: return "Iron Bar";
            case Item.CopperWire: return "Copper Wire";
            case Item.GoldIngot: return "Gold Ingot";
            case Item.IronAxe: return "Iron Axe";
            case Item.IronPickaxe: return "Iron Pickaxe";
            case Item.MinersLamp: return "Miner's Lamp";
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
            case Item.Herb: return "Healing Herbs";
            case Item.VeggieSoup: return "Veggie Soup";
            case Item.PumpkinPie: return "Pumpkin Pie";
            case Item.HerbalTea: return "Herbal Tea";
            case Item.WoolCap: return "Wool Cap";
            case Item.PaddedJacket: return "Padded Jacket";
            case Item.WrappedBoots: return "Wrapped Boots";
            case Item.LeatherCap: return "Leather Cap";
            case Item.LeatherVest: return "Leather Vest";
            case Item.LeatherBoots: return "Leather Boots";
            case Item.IronHelmet: return "Iron Helmet";
            case Item.IronChestplate: return "Iron Chestplate";
            case Item.IronBoots: return "Iron Boots";
            case Item.CrystalCirclet: return "Crystal Circlet";
            case Item.CrystalArmor: return "Crystal Armor";
            case Item.CrystalGreaves: return "Crystal Greaves";
            case Item.Hide: return "Animal Hide";
            case Item.FireArrow: return "Fire Arrows";
            case Item.PoisonArrow: return "Poison Arrows";
            case Item.CrystalBullet: return "Crystal Bullets";
            case Item.Scope: return "Scope";
            case Item.Grip: return "Steady Grip";
            case Item.CrystalEdge: return "Crystal Edge";
            case Item.FishingRod: return "Fishing Rod";
            case Item.KeycardRed: return "Red Keycard";
            case Item.KeycardGreen: return "Green Keycard";
            case Item.KeycardBlue: return "Blue Keycard";
            case Item.BigFish: return "Big Fish";
            case Item.GrilledFish: return "Grilled Fish";
            case Item.FishStew: return "Fish Stew";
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
            case Item.BerryJuice: return 10;
            case Item.BerryPie: return 25;
            case Item.MeatSkewer: return 30;
            case Item.Carrot: return 8;
            case Item.Corn: return 10;
            case Item.HerbalTea: return 30;
            case Item.VeggieSoup: return 45;
            case Item.PumpkinPie: return 50;
            case Item.GrilledFish: return 30;
            case Item.FishStew: return 55;
        }
        return 0;
    }

    public static WeaponInfo Weapon(Item i)
    {
        switch (i)
        {
            case Item.Bat:
                switch (BatTier)
                {
                    case 1: return new WeaponInfo { dmg = 21, range = 2.1f, rate = 0.55f };
                    case 2: return new WeaponInfo { dmg = 27, range = 2.2f, rate = 0.5f };
                    case 3: return new WeaponInfo { dmg = 30, range = 2.3f, rate = 0.42f };  // machete: quick chops
                    case 4: return new WeaponInfo { dmg = 40, range = 2.4f, rate = 0.55f };  // fighter axe: big hits
                    case 5: return new WeaponInfo { dmg = 24, range = 1.9f, rate = 0.27f };  // twin daggers: very fast, short
                    case 6: return new WeaponInfo { dmg = 46, range = 3.2f, rate = 0.5f };   // war spear: long reach
                    case 7: return new WeaponInfo { dmg = 50, range = 2.6f, rate = 0.45f };  // sword
                    case 8: return new WeaponInfo { dmg = 64, range = 2.8f, rate = 0.42f, crystal = true }; // crystal sword
                }
                return new WeaponInfo { dmg = 16, range = 2.1f, rate = 0.55f };
            case Item.Bow:
                switch (BowTier)
                {
                    case 1: return new WeaponInfo { dmg = 28, range = 20, rate = 0.75f, ranged = true, ammo = Item.Arrow, projSpeed = 25 };
                    case 2: return new WeaponInfo { dmg = 36, range = 25, rate = 0.85f, ranged = true, ammo = Item.Arrow, projSpeed = 29 };
                    case 3: return new WeaponInfo { dmg = 44, range = 27, rate = 0.6f, ranged = true, ammo = Item.Arrow, projSpeed = 34 };
                }
                return new WeaponInfo { dmg = 22, range = 18, rate = 0.8f, ranged = true, ammo = Item.Arrow, projSpeed = 22 };
            case Item.Pistol: return new WeaponInfo { dmg = 28, range = 22, rate = 0.35f, ranged = true, ammo = Item.Bullet, projSpeed = 40 };
            case Item.CrystalBlade: return new WeaponInfo { dmg = 45, range = 2.5f, rate = 0.5f, crystal = true };
            case Item.CrystalRifle: return new WeaponInfo { dmg = 42, range = 26, rate = 0.45f, ranged = true, ammo = Item.CrystalCell, projSpeed = 45, crystal = true };
        }
        return new WeaponInfo { dmg = 6, range = 1.7f, rate = 0.5f };
    }

    // a cost (or amount) per resource. always ResCount long, so loops over every resource are safe
    public static int[] C(int wood = 0, int stone = 0, int scrap = 0, int fiber = 0, int crystal = 0, int iron = 0, int copper = 0, int coal = 0, int gold = 0)
    {
        return new[] { wood, stone, scrap, fiber, crystal, iron, copper, coal, gold };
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
    // v0.36 playtest: tools and armour upgrade in place - crafting the next one replaces the one you have
    public static readonly Item[][] Chains =
    {
        new[] { Item.StoneAxe, Item.MetalAxe, Item.IronAxe },
        new[] { Item.StonePickaxe, Item.MetalPickaxe, Item.IronPickaxe },
        new[] { Item.WoolCap, Item.LeatherCap, Item.IronHelmet, Item.CrystalCirclet },
        new[] { Item.PaddedJacket, Item.LeatherVest, Item.IronChestplate, Item.CrystalArmor },
        new[] { Item.WrappedBoots, Item.LeatherBoots, Item.IronBoots, Item.CrystalGreaves },
    };
    public static Item[] ChainOf(Item it, out int index)
    {
        foreach (var ch in Chains) { index = System.Array.IndexOf(ch, it); if (index >= 0) return ch; }
        index = -1; return null;
    }
    // v0.36 playtest ("more storage crates to store more"): the Stash holds this much of each resource, more with crates
    public const int StashBase = 400, StashPerCrate = 300;

    public static readonly string[] DecorNames = { "Campfire", "Fence", "Lamp Post", "Flower Planter", "Bench", "Wooden Wall", "Spike Trap", "Turret", "Picnic Table", "Veggie Garden", "Water Well", "Scarecrow", "Bunk Bed", "Farm Plot", "Generator", "Solar Panel", "Electric Fence", "Trophy Shelf", "Dog Bed", "Storage Crate" };
    public static readonly string[] DecorNotes = { "heals you nearby", "slows raiders a bit", "lights up at night", "pretty!", "a place to sit", "blocks raiders until broken", "hurts and slows enemies", "shoots enemies near camp", "lunch for everyone", "carrots and cabbages", "every camp needs one", "keeps the crows away (mostly)", "+1 bed for a survivor", "grow your own crops", "burns coal for camp power", "free power by day", "zaps raiders when powered", "shows off your trophies and relics", "a comfy spot for a dog, if you ever find one", "+300 room for each resource at the Stash" };
    public static readonly int[][] DecorCosts =
    {
        C(wood: 5, stone: 3), C(wood: 3), C(wood: 1, scrap: 4), C(stone: 4, fiber: 2), C(wood: 6),
        C(wood: 8, stone: 4), C(wood: 4, scrap: 6), C(stone: 10, scrap: 25, crystal: 2),
        C(wood: 8), C(wood: 4, fiber: 6), C(wood: 4, stone: 12), C(wood: 3, fiber: 5), C(wood: 14, fiber: 8), C(wood: 6, fiber: 4), C(stone: 10, scrap: 20, iron: 4), C(scrap: 10, copper: 6, crystal: 2), C(wood: 4, scrap: 8, copper: 4), C(wood: 10, stone: 4), C(wood: 3, fiber: 6), C(wood: 20, scrap: 8)
    };
    // building + level needed to unlock each decor (null = always)
    public static readonly string[] DecorNeedsBuilding = { null, null, null, null, null, "workbench", "workbench", "workshop", null, null, null, null, "house1", null, "workshop", "workshop", "workshop", null, null, null };
    public static readonly int[] DecorNeedsLevel = { 0, 0, 0, 0, 0, 2, 2, 2, 0, 0, 0, 0, 1, 0, 1, 2, 1, 0, 0, 0 };
    public const int BunkBed = 12, FarmPlotDecor = 13, Generator = 14, SolarPanel = 15, ElectricFence = 16, TrophyShelf = 17, DogBed = 18, StorageCrate = 19;
    public static bool IsDefenseOrPower(int type) => IsDefense(type) || (type >= 14 && type <= 16);
    public static bool IsDefense(int type) => type >= 5 && type <= 7;
    public static Item DecorPart(int type) => type == 7 ? Item.SpareParts : Item.None; // turrets need a spare part
    public static readonly float[] DecorHp = { 80, 60, 40, 40, 40, 180, 90, 120, 50, 50, 80, 30, 60, 40, 120, 60, 90, 60, 40, 80 };          // raiders can break these
    public static readonly float[] DecorRadius = { 1.1f, 1.1f, 0.4f, 0.6f, 0.9f, 1.1f, 0.9f, 0.8f, 1.2f, 1.2f, 0.9f, 0.5f, 1.1f, 1.6f, 0.9f, 0.9f, 1.1f, 1.1f, 0.7f, 0.8f }; // footprint for placing

    // survivors you meet from v0.12 on: each gives the whole camp a small perk while they live there
    public static readonly Dictionary<string, string> Perks = new Dictionary<string, string>
    {
        { "nell", "Food buffs last 50% longer" },
        { "kai", "Expeditions take 25% less time" },
        { "priya", "You heal slowly while you're in camp" },
        { "jonah", "Tends the farm plots (waters, harvests, replants); feeding the workers lasts twice as long" },
        { "dana", "Turrets and guard robots hit 25% harder" },
        { "marisol", "Every fish you catch comes with a second one" },
    };

    // expeditions ------------------------------------------------------------
    public static readonly List<ExpeditionDef> Expeditions = new List<ExpeditionDef>
    {
        new ExpeditionDef { id = "farmhouse", name = "Old Farmhouse", zone = 0, minutes = 20, recruit = "jonah", ground = Art.Hex("#8DB255"),
            desc = "A farm past the suburb. Fields gone wild, a barn, and someone who still keeps the chickens.",
            lo = C(wood: 6, fiber: 6), hi = C(wood: 14, fiber: 14), items = new[] { Item.Berries, Item.RawMeat, Item.Carrot, Item.Potato, Item.Corn, Item.Pumpkin }, itemMax = new[] { 6, 3, 3, 3, 2, 2 },
            events = new[] { "They found the old apple shed still half full.", "A boar chased them round the barn twice. Nobody got hurt.", "They came back muddy and laughing." } },
        new ExpeditionDef { id = "campground", name = "Lakeside Campground", zone = 1, minutes = 30, ground = Art.Hex("#5E9A48"),
            desc = "Cabins and tents by a lake in the forest. Campers left in a hurry.",
            lo = C(wood: 8, stone: 6, fiber: 4), hi = C(wood: 16, stone: 12, fiber: 10), items = new[] { Item.CannedFood, Item.Arrow, Item.Herb, Item.Flax }, itemMax = new[] { 3, 15, 3, 3 },
            events = new[] { "They spent the night in a cabin. First real roof in a while.", "Wolves howled across the lake all night.", "Someone fell in the lake. They brought back the story." } },
        new ExpeditionDef { id = "mall", name = "Abandoned Mall", zone = 2, minutes = 45, ground = Art.Hex("#9A9D96"),
            desc = "A shopping mall on the edge of the city. Raiders like it too.",
            lo = C(scrap: 10, fiber: 6, copper: 2), hi = C(scrap: 22, fiber: 12, copper: 6), items = new[] { Item.Bandage, Item.CannedFood, Item.Cotton }, itemMax = new[] { 3, 3, 3 },
            events = new[] { "They found a pharmacy the raiders missed.", "They hid in a changing room while a raider gang walked past.", "The escalator still works. Sort of." } },
        new ExpeditionDef { id = "checkpoint", name = "Military Checkpoint", zone = 2, minutes = 60, recruit = "dana", ground = Art.Hex("#8F8A70"),
            desc = "An army roadblock from the first days. Sandbags, crates, and someone guarding it alone.",
            lo = C(scrap: 8, iron: 4, copper: 2), hi = C(scrap: 16, iron: 10, copper: 6), items = new[] { Item.Bullet, Item.Medkit }, itemMax = new[] { 25, 1 },
            events = new[] { "They found ammo crates under a tarp.", "A voice on the loudspeaker told them to turn back. They didn't.", "They brought back a soldier's helmet as a souvenir." } },
        new ExpeditionDef { id = "radio", name = "Hilltop Radio Station", zone = 3, minutes = 90, ground = Art.Hex("#DDE6EA"),
            desc = "A radio station on a snowy hill, full of copper wire. The crystal grows in the rocks up there.",
            lo = C(copper: 6, coal: 4, crystal: 2, gold: 1), hi = C(copper: 12, coal: 10, crystal: 6, gold: 3), items = new[] { Item.SpareParts }, itemMax = new[] { 2 },
            events = new[] { "The radio still crackles. They swear they heard music.", "A blizzard kept them inside for a day.", "They watched the crystal glow under the snow." } },
    };
    public static ExpeditionDef Expedition(string id) => Expeditions.Find(x => x.id == id);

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
            effects = new[] { "Stores everything you bring home", "+1h offline gathering", "+2h offline gathering, auto-deposit from further away" } } },
        { "gunsmith", new BuildingDef { id = "gunsmith", title = "Gunsmith Stand", maxLevel = 2, station = StationType.Gunsmith,
            upCost = new[] { C(wood: 10, stone: 10, scrap: 30) }, effects = new[] { "Arrows, bullets, trading", "Pistol, ammo crafts give 50% more" } } },
        { "workshop", new BuildingDef { id = "workshop", title = "Workshop", maxLevel = 2, station = StationType.Workshop,
            upCost = new[] { C(wood: 20, stone: 20, scrap: 40, crystal: 5) }, effects = new[] { "Helper and Hauler robots", "Guard Bots and Turrets" } } },
        { "forge", new BuildingDef { id = "forge", title = "Forge", maxLevel = 2, station = StationType.Forge,
            upCost = new[] { C(stone: 30, scrap: 20, iron: 10, coal: 10) }, effects = new[] { "Smelts ore into bars, wire and ingots", "Iron tools, Miner's Lamp, smelting 40% faster" } } },
        { "campfire", new BuildingDef { id = "campfire", title = "Campfire", maxLevel = 2, station = StationType.Campfire,
            upCost = new[] { C(wood: 15, stone: 15, scrap: 5) }, effects = new[] { "Cook meat, heals you nearby", "Cooking pot: Hearty Stew" } } },
        { "lab", new BuildingDef { id = "lab", title = "Lab", maxLevel = 1, station = StationType.Lab,
            upCost = new int[0][], effects = new[] { "Crystal tech: lantern, rifle, tonic" } } },
        { "radio", new BuildingDef { id = "radio", title = "Radio Mast", maxLevel = 1,
            upCost = new int[0][], effects = new[] { "Travel from the world map" } } },
        { "tannery", new BuildingDef { id = "tannery", title = "Tanning Rack", maxLevel = 1, station = StationType.Tannery,
            upCost = new int[0][], effects = new[] { "Leather, leather gear and backpacks" } } },
        { "scout", new BuildingDef { id = "scout", title = "Expedition Table", maxLevel = 2,
            upCost = new[] { C(wood: 30, stone: 15, scrap: 15, fiber: 10) },
            effects = new[] { "One team out at a time", "Two teams out at a time" } } },
    };

    public static string StationBuilding(StationType st)
    {
        switch (st)
        {
            case StationType.Gunsmith: return "gunsmith";
            case StationType.Workshop: return "workshop";
            case StationType.Campfire: return "campfire";
            case StationType.Lab: return "lab";
            case StationType.Forge: return "forge";
            case StationType.Tannery: return "tannery";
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
            case EnemyKind.RaiderBrute: return new EnemyInfo { name = "Raider Brute", desc = "Shows up on raids with a sledgehammer. Goes straight for your buildings and walls." };
            case EnemyKind.Bomber: return new EnemyInfo { name = "Crystal Bomber", desc = "A mutant swollen with unstable crystal. Runs at your stuff and blows up - shoot it from far away." };
            case EnemyKind.RaiderArcher: return new EnemyInfo { name = "Raider Archer", desc = "Keeps its distance and shoots. Close the gap or use cover." };
            case EnemyKind.Crab: return new EnemyInfo { name = "Shore Crab", desc = "Scuttles sideways on the beaches of the Coast. Pinches hard, drops crab meat." };
            case EnemyKind.SeaMutant: return new EnemyInfo { name = "Sea Mutant", desc = "Fishermen the crystal got to first. Melee barely hurts them." };
            case EnemyKind.TideWarden: return new EnemyInfo { name = "Tide Warden", desc = "A giant crab grown through with sea-crystal. Guards the end of the pier.", boss = true };
            case EnemyKind.DrownedSentinel: return new EnemyInfo { name = "Drowned Sentinel", desc = "A diver in a rusted suit, still guarding whatever was down there.", boss = true };
            case EnemyKind.CaveBat: return new EnemyInfo { name = "Cave Bat", desc = "Lives in the dark under the hills. Fast and twitchy, but goes down in a couple of hits." };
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
        { "nell", "Ran the diner on Maple Street for twenty years. Hid in the orchard and kept cooking for whoever wandered by. Her food lasts longer in you." },
        { "kai", "A mapmaker who's been walking the edges of everything since the meteor. Knows shortcuts nobody else does." },
        { "priya", "A nurse from the city hospital who hid in the metro tunnels. Calm in a crisis. Terrifying when you skip a bandage." },
        { "jonah", "Third-generation farmer who refused to leave his animals. Slow to talk, quick to help, knows exactly what grows where." },
        { "marisol", "Kept the harbor lighthouse burning every night since the meteor, for ships that never came. Knows every current on the Coast." },
        { "dana", "An army corporal who held a roadblock alone for months, waiting for orders that never came. Now she gives them." },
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

        new Recipe { name = "Helper Robot", item = Item.None, cost = C(scrap: 30, crystal: 5), needItem = Item.SpareParts, needCount = 2, station = StationType.Workshop, time = 60,
            onCraft = () => GameManager.I.AddRobot(0), desc = "Gathers any resource, no bed needed (max 3)", show = () => GameManager.I == null || GameManager.I.RobotCount(0) < GameManager.MaxRobots[0] },
        new Recipe { name = "Medkit (Ruvim's recipe)", item = Item.Medkit, cost = C(fiber: 6, scrap: 6), station = StationType.Workshop, time = 8 },

        // ---- added in the content update ----
        new Recipe { name = "Cooked Meat", item = Item.CookedMeat, cost = C(wood: 1), needItem = Item.RawMeat, needCount = 1, station = StationType.Campfire, desc = "+35 health" },
        new Recipe { name = "Hearty Stew", item = Item.Stew, cost = C(fiber: 2), needItem = Item.RawMeat, needCount = 2, needItem2 = Item.Berries, needCount2 = 3,
            station = StationType.Campfire, minLevel = 2, time = 6, desc = "+60 health" },
        new Recipe { name = "Hauler Bot", item = Item.None, cost = C(stone: 10, scrap: 25, crystal: 2), needItem = Item.SpareParts, needCount = 2, station = StationType.Workshop, time = 45,
            onCraft = () => GameManager.I.AddRobot(1), desc = "Follows you, carries full backpacks home (max 1)", show = () => GameManager.I == null || GameManager.I.RobotCount(1) < GameManager.MaxRobots[1] },
        new Recipe { name = "Guard Bot", item = Item.None, cost = C(scrap: 40, crystal: 6), needItem = Item.SpareParts, needCount = 3, station = StationType.Workshop, time = 60, minLevel = 2,
            onCraft = () => GameManager.I.AddRobot(2), desc = "Patrols camp and shoots raiders (max 3)", show = () => GameManager.I == null || GameManager.I.RobotCount(2) < GameManager.MaxRobots[2] },
        new Recipe { name = "Crystal Lantern", item = Item.CrystalLantern, cost = C(scrap: 10, crystal: 8), station = StationType.Lab, time = 20, single = true,
            desc = "Calms the crystal. Needed to enter the Hollow" },
        new Recipe { name = "Crystal Rifle", item = Item.CrystalRifle, cost = C(scrap: 30, crystal: 15), station = StationType.Lab, time = 45, single = true,
            desc = "42 damage, long range, uses crystal cells" },
        new Recipe { name = "Crystal Cells x10", item = Item.CrystalCell, count = 10, cost = C(scrap: 4, crystal: 3), station = StationType.Lab },
        new Recipe { name = "Crystal Tonic", item = Item.Tonic, cost = C(fiber: 6, crystal: 4), station = StationType.Lab, time = 10, desc = "Fully heals you" },

        // weapon upgrades (24+): each needs a special part. Only the next step of each line shows up.
        new Recipe { name = "Upgrade: Spiked Bat", cost = C(wood: 4, scrap: 8), needItem = Item.Nails, needCount = 1, single = true,
            desc = "Hammer nails into your bat. 21 damage", show = () => Has(Item.Bat) && BatTier == 0, onCraft = () => Up(true) },
        new Recipe { name = "Upgrade: Metal Bat", cost = C(stone: 6, scrap: 15), needItem = Item.SteelPipe, needCount = 1, single = true, minLevel = 2, time = 15,
            desc = "Steel pipe, taped grip. 27 damage", show = () => Has(Item.Bat) && BatTier == 1, onCraft = () => Up(true) },
        new Recipe { name = "Upgrade: Fighter Axe", cost = C(wood: 10, scrap: 20), needItem = Item.AxeHead, needCount = 1, single = true, minLevel = 2, time = 25,
            desc = "Heavy hits. 40 damage, a bit slower", show = () => Has(Item.Bat) && BatTier == 3, onCraft = () => Up(true) },
        new Recipe { name = "Upgrade: Sword", cost = C(scrap: 25, crystal: 3), needItem = Item.SwordBlade, needCount = 1, single = true, minLevel = 3, time = 40,
            desc = "Fast and sharp. 50 damage", show = () => Has(Item.Bat) && BatTier == 6, onCraft = () => Up(true) },
        new Recipe { name = "Upgrade: Hunting Bow", cost = C(wood: 10, fiber: 6), needItem = Item.Sinew, needCount = 1, single = true, station = StationType.Gunsmith,
            desc = "Tighter string. 28 damage, longer range", show = () => Has(Item.Bow) && BowTier == 0, onCraft = () => Up(false) },
        new Recipe { name = "Upgrade: Longbow", cost = C(wood: 16, fiber: 8), needItem = Item.YewStave, needCount = 1, single = true, station = StationType.Gunsmith, minLevel = 2, time = 20,
            desc = "Big yew bow. 36 damage, shoots far", show = () => Has(Item.Bow) && BowTier == 1, onCraft = () => Up(false) },
        new Recipe { name = "Upgrade: Compound Bow", cost = C(fiber: 10, scrap: 20), needItem = Item.PulleySet, needCount = 1, single = true, station = StationType.Gunsmith, minLevel = 2, time = 30,
            desc = "Pulleys and cables. 44 damage, quick shots", show = () => Has(Item.Bow) && BowTier == 2, onCraft = () => Up(false) },
        new Recipe { name = "Pulley Set", item = Item.PulleySet, cost = C(scrap: 15, crystal: 2), station = StationType.Workshop, minLevel = 2, time = 20, single = true,
            desc = "Part for the Compound Bow", show = () => Has(Item.Bow) && BowTier == 2 && !Has(Item.PulleySet) },

        // longer melee line (v0.8), appended so saved crafting jobs keep their index
        new Recipe { name = "Upgrade: Machete", cost = C(wood: 6, scrap: 18), needItem = Item.SawBlade, needCount = 1, single = true, minLevel = 2, time = 20,
            desc = "Quick chops. 30 damage, fast swings", show = () => Has(Item.Bat) && BatTier == 2, onCraft = () => Up(true) },
        new Recipe { name = "Upgrade: Twin Daggers", cost = C(scrap: 22, fiber: 6), needItem = Item.HuntingKnife, needCount = 1, single = true, minLevel = 2, time = 25,
            desc = "One in each hand. Very fast, short reach", show = () => Has(Item.Bat) && BatTier == 4, onCraft = () => Up(true) },
        new Recipe { name = "Upgrade: War Spear", cost = C(wood: 12, scrap: 25), needItem = Item.SteelRod, needCount = 1, single = true, minLevel = 3, time = 30,
            desc = "Long reach. 46 damage, hit them before they hit you", show = () => Has(Item.Bat) && BatTier == 5, onCraft = () => Up(true) },
        new Recipe { name = "Upgrade: Crystal Sword", cost = C(scrap: 30, crystal: 12), needItem = Item.CrystalCore, needCount = 1, single = true, minLevel = 3, time = 60,
            desc = "64 damage, full damage vs mutants. The best blade there is", show = () => Has(Item.Bat) && BatTier == 7, onCraft = () => Up(true) },
        new Recipe { name = "Hunting Knife", item = Item.HuntingKnife, cost = C(wood: 4, scrap: 12), station = StationType.Gunsmith, minLevel = 2, time = 15, single = true,
            desc = "Part for the Twin Daggers", show = () => Has(Item.Bat) && BatTier == 4 && !Has(Item.HuntingKnife) },
        new Recipe { name = "Berry Juice", item = Item.BerryJuice, cost = C(), needItem = Item.Berries, needCount = 4, station = StationType.Campfire,
            desc = "+10 health, sprint lasts twice as long for 3 min" },
        new Recipe { name = "Meat Skewer", item = Item.MeatSkewer, cost = C(wood: 1), needItem = Item.RawMeat, needCount = 1, needItem2 = Item.Berries, needCount2 = 2,
            station = StationType.Campfire, desc = "+30 health, +25% damage for 3 min" },
        new Recipe { name = "Berry Pie", item = Item.BerryPie, cost = C(wood: 2, fiber: 2), needItem = Item.Berries, needCount = 6, station = StationType.Campfire, time = 10,
            desc = "+25 health and slowly heals you. Workers love it" },
        new Recipe { name = "Spare Parts x2", item = Item.SpareParts, count = 2, cost = C(stone: 2, scrap: 10), station = StationType.Workshop, time = 10,
            desc = "Gears and wires. Fixes the Hauler Bot and turrets, needed for robots" },
        new Recipe { name = "Crystal Core", item = Item.CrystalCore, cost = C(scrap: 10, crystal: 15), station = StationType.Lab, time = 40, single = true,
            desc = "Part for the Crystal Sword", show = () => Has(Item.Bat) && BatTier == 7 && !Has(Item.CrystalCore) },

        // the Forge (v0.11): smelting ore, iron tools, the Miner's Lamp
        new Recipe { name = "Iron Bar", item = Item.IronBar, cost = C(iron: 3, coal: 1), station = StationType.Forge, time = 8, desc = "For iron tools and tougher builds" },
        new Recipe { name = "Copper Wire x2", item = Item.CopperWire, count = 2, cost = C(copper: 2, coal: 1), station = StationType.Forge, time = 6, desc = "For lamps, spare parts and power" },
        new Recipe { name = "Gold Ingot", item = Item.GoldIngot, cost = C(gold: 3, coal: 1), station = StationType.Forge, time = 12, desc = "Rook pays good money for these" },
        new Recipe { name = "Iron Axe", item = Item.IronAxe, cost = C(wood: 8), needItem = Item.IronBar, needCount = 3, station = StationType.Forge, minLevel = 2, time = 20, single = true,
            desc = "Chops faster than anything", show = () => !Has(Item.IronAxe) },
        new Recipe { name = "Iron Pickaxe", item = Item.IronPickaxe, cost = C(wood: 8), needItem = Item.IronBar, needCount = 3, station = StationType.Forge, minLevel = 2, time = 20, single = true,
            desc = "Mines faster than anything", show = () => !Has(Item.IronPickaxe) },
        new Recipe { name = "Miner's Lamp", item = Item.MinersLamp, cost = C(scrap: 4, coal: 2), needItem = Item.CopperWire, needCount = 2, station = StationType.Forge, time = 15, single = true,
            desc = "Lights up caves much further", show = () => !Has(Item.MinersLamp) },
        new Recipe { name = "Spare Parts x3", item = Item.SpareParts, count = 3, cost = C(scrap: 6), needItem = Item.CopperWire, needCount = 1, station = StationType.Workshop, time = 10,
            desc = "Cheaper with copper wire" },
        new Recipe { name = "Sell a Gold Ingot (+6 gold)", item = Item.None, cost = C(), needItem = Item.GoldIngot, needCount = 1, station = StationType.Gunsmith,
            desc = "Rook buys gold", onCraft = () => { GameManager.I.S.coins += 6; } },
        // farming (v0.13)
        new Recipe { name = "Veggie Soup", item = Item.VeggieSoup, cost = C(), needItem = Item.Carrot, needCount = 2, needItem2 = Item.Potato, needCount2 = 2, station = StationType.Campfire, time = 8,
            desc = "Heals 45. Workers love it: feeds them for 25 min" },
        new Recipe { name = "Pumpkin Pie", item = Item.PumpkinPie, cost = C(), needItem = Item.Pumpkin, needCount = 1, needItem2 = Item.Berries, needCount2 = 3, station = StationType.Campfire, time = 10,
            desc = "Heals 50, +30% gathering and longer sprint" },
        new Recipe { name = "Herbal Tea x2", item = Item.HerbalTea, count = 2, cost = C(), needItem = Item.Herb, needCount = 2, station = StationType.Campfire, time = 5,
            desc = "Heals over time" },
        new Recipe { name = "Cloth (from cotton)", item = Item.Cloth, cost = C(), needItem = Item.Cotton, needCount = 2, station = StationType.Workbench, time = 5,
            desc = "For bandages now, clothes and armor later" },
        new Recipe { name = "Cloth (from flax)", item = Item.Cloth, cost = C(), needItem = Item.Flax, needCount = 3, station = StationType.Workbench, time = 5,
            desc = "Linen: for bandages now, clothes and armor later" },
        new Recipe { name = "Herbal Bandages x3", item = Item.Bandage, count = 3, cost = C(), needItem = Item.Herb, needCount = 1, needItem2 = Item.Cloth, needCount2 = 1, station = StationType.Workbench, time = 6,
            desc = "Cleaner and cheaper than scrap ones" },
        new Recipe { name = "Herbal Tonic", item = Item.Tonic, cost = C(crystal: 1), needItem = Item.Herb, needCount = 3, station = StationType.Campfire, time = 10,
            desc = "Priya's recipe: a full heal", show = () => GameManager.I.HasPerk("priya") },
        // gear (v0.14): cloth at the Workbench, leather at the Tanning Rack, iron at the Forge, crystal at the Lab
        new Recipe { name = "Leather", item = Item.Leather, cost = C(fiber: 2), needItem = Item.Hide, needCount = 2, station = StationType.Tannery, time = 12, desc = "Tanned from animal hides" },
        new Recipe { name = "Wool Cap", item = Item.WoolCap, cost = C(fiber: 2), needItem = Item.Cloth, needCount = 2, station = StationType.Workbench, time = 10, single = true, desc = "Head: -3% damage" },
        new Recipe { name = "Padded Jacket", item = Item.PaddedJacket, cost = C(fiber: 4), needItem = Item.Cloth, needCount = 4, station = StationType.Workbench, time = 15, single = true, desc = "Body: -6% damage" },
        new Recipe { name = "Wrapped Boots", item = Item.WrappedBoots, cost = C(fiber: 2), needItem = Item.Cloth, needCount = 2, station = StationType.Workbench, time = 10, single = true, desc = "Feet: -3% damage, +3% speed" },
        new Recipe { name = "Leather Cap", item = Item.LeatherCap, cost = C(), needItem = Item.Leather, needCount = 2, station = StationType.Tannery, time = 15, single = true, desc = "Head: -6% damage" },
        new Recipe { name = "Leather Vest", item = Item.LeatherVest, cost = C(), needItem = Item.Leather, needCount = 4, needItem2 = Item.Cloth, needCount2 = 1, station = StationType.Tannery, time = 20, single = true, desc = "Body: -11% damage" },
        new Recipe { name = "Leather Boots", item = Item.LeatherBoots, cost = C(), needItem = Item.Leather, needCount = 3, station = StationType.Tannery, time = 15, single = true, desc = "Feet: -6% damage, +5% speed" },
        new Recipe { name = "Iron Helmet", item = Item.IronHelmet, cost = C(), needItem = Item.IronBar, needCount = 2, needItem2 = Item.Leather, needCount2 = 1, station = StationType.Forge, time = 20, single = true, desc = "Head: -9% damage" },
        new Recipe { name = "Iron Chestplate", item = Item.IronChestplate, cost = C(), needItem = Item.IronBar, needCount = 5, needItem2 = Item.Leather, needCount2 = 2, station = StationType.Forge, minLevel = 2, time = 30, single = true, desc = "Body: -16% damage" },
        new Recipe { name = "Iron Boots", item = Item.IronBoots, cost = C(), needItem = Item.IronBar, needCount = 2, needItem2 = Item.Leather, needCount2 = 1, station = StationType.Forge, time = 20, single = true, desc = "Feet: -9% damage, +5% speed" },
        new Recipe { name = "Crystal Circlet", item = Item.CrystalCirclet, cost = C(crystal: 6), needItem = Item.IronBar, needCount = 1, station = StationType.Lab, time = 25, single = true, desc = "Head: -13% damage" },
        new Recipe { name = "Crystal Armor", item = Item.CrystalArmor, cost = C(crystal: 12), needItem = Item.IronBar, needCount = 3, needItem2 = Item.Leather, needCount2 = 2, station = StationType.Lab, time = 40, single = true, desc = "Body: -22% damage" },
        new Recipe { name = "Crystal Greaves", item = Item.CrystalGreaves, cost = C(crystal: 6), needItem = Item.IronBar, needCount = 1, station = StationType.Lab, time = 25, single = true, desc = "Feet: -13% damage, +8% speed" },
        new Recipe { name = "Leather Backpack (+30)", item = Item.None, cost = C(), needItem = Item.Leather, needCount = 3, needItem2 = Item.Cloth, needCount2 = 2, station = StationType.Tannery, time = 20,
            desc = "Carry more per trip", onCraft = () => GameManager.I.S.backpackCap += 30, show = () => GameManager.I.S.backpackCap >= 140 && GameManager.I.S.backpackCap < 200 },
        new Recipe { name = "Iron-frame Pack (+40)", item = Item.None, cost = C(), needItem = Item.IronBar, needCount = 2, needItem2 = Item.Leather, needCount2 = 4, station = StationType.Forge, time = 30,
            desc = "The biggest pack there is", onCraft = () => GameManager.I.S.backpackCap += 40, show = () => GameManager.I.S.backpackCap >= 200 && GameManager.I.S.backpackCap < 260 },
        // special ammo + weapon mods (v0.14)
        new Recipe { name = "Fire Arrows x10", item = Item.FireArrow, count = 10, cost = C(fiber: 2, coal: 1), needItem = Item.Arrow, needCount = 10, station = StationType.Gunsmith, time = 8,
            desc = "Sets enemies on fire (burns for 4s)" },
        new Recipe { name = "Poison Arrows x10", item = Item.PoisonArrow, count = 10, cost = C(), needItem = Item.Arrow, needCount = 10, needItem2 = Item.Herb, needCount2 = 2, station = StationType.Gunsmith, time = 8,
            desc = "Slows enemies and hurts over time" },
        new Recipe { name = "Crystal Bullets x10", item = Item.CrystalBullet, count = 10, cost = C(crystal: 1), needItem = Item.Bullet, needCount = 10, station = StationType.Gunsmith, minLevel = 2, time = 10,
            desc = "+30% damage, full damage to mutants" },
        new Recipe { name = "Scope", item = Item.Scope, cost = C(crystal: 1), needItem = Item.IronBar, needCount = 1, needItem2 = Item.CopperWire, needCount2 = 1, station = StationType.Workshop, time = 20, single = true,
            desc = "Mod: bow and guns reach 35% further" },
        new Recipe { name = "Steady Grip", item = Item.Grip, cost = C(), needItem = Item.Leather, needCount = 2, needItem2 = Item.IronBar, needCount2 = 1, station = StationType.Workshop, time = 20, single = true,
            desc = "Mod: bow and guns fire 20% faster" },
        new Recipe { name = "Crystal Edge", item = Item.CrystalEdge, cost = C(crystal: 8), needItem = Item.IronBar, needCount = 1, station = StationType.Lab, time = 25, single = true,
            desc = "Mod: melee hits +10% and count as crystal (full damage to mutants)" },
        // fishing (v0.14)
        new Recipe { name = "Fishing Rod", item = Item.FishingRod, cost = C(wood: 6, fiber: 6), station = StationType.Workbench, time = 10, single = true, desc = "Fish at ponds and lakes" },
        new Recipe { name = "Grilled Fish", item = Item.GrilledFish, cost = C(wood: 1), needItem = Item.Fish, needCount = 1, station = StationType.Campfire, time = 5, desc = "Heals 30" },
        new Recipe { name = "Grilled Big Fish x2", item = Item.GrilledFish, count = 2, cost = C(wood: 1), needItem = Item.BigFish, needCount = 1, station = StationType.Campfire, time = 6, desc = "Heals 30 each" },
        new Recipe { name = "Fish Stew", item = Item.FishStew, cost = C(), needItem = Item.Fish, needCount = 2, needItem2 = Item.Potato, needCount2 = 1, station = StationType.Campfire, time = 10, desc = "Heals 55, feeds the workers for 25 min" },
    };

    static bool Has(Item i) => GameManager.I != null && GameManager.I.Has(i);

    static void Up(bool bat)
    {
        var S = GameManager.I.S;
        if (bat) S.batTier++; else S.bowTier++;
        S.AddStat("weaponUps");
        GameManager.I.Toast((bat ? BatTiers[BatTier] : BowTiers[BowTier]) + " ready! Your weapon got stronger.");
    }
}
