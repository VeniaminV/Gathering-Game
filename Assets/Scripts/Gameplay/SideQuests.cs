using System;
using System.Collections.Generic;
using UnityEngine;

public class SideQuest
{
    public string id, giver, title, offer, thanks, rewardText, requires, pickup, statKey;
    public int statNeed;
    public Func<bool> ready;      // extra completion check (items in hand etc.)
    public Func<string> progress; // optional custom progress text
    public Action consume, reward;
}

// personal quests each survivor gives once they live at your camp
public class SideQuests : MonoBehaviour
{
    public readonly List<SideQuest> all = new List<SideQuest>();
    GameManager G => GameManager.I;
    SaveData S => G.S; // property, not a captured local: survives new game / save import

    // any flower planter or veggie garden standing in camp counts for Mara's garden
    static int GardenCount()
    {
        int n = 0;
        foreach (var p in Placed.All) if (p.Type == 3 || p.Type == 9) n++;
        return n;
    }

    void Awake()
    {
        Add(new SideQuest
        {
            id = "mara_locket", giver = "mara", title = "Mara's Locket",
            offer = "My sister gave me a locket before she left. I dropped it in the ruined houses on the west side when the wolves chased me...",
            thanks = "You found it! I can't... thank you. I'll work twice as hard, I promise.",
            pickup = "locket", rewardText = "Mara gathers 50% faster, +10 gold",
            reward = () => { G.SetFlag("bonus_mara"); S.coins += 10; }
        });
        Add(new SideQuest
        {
            id = "mara_garden", giver = "mara", title = "A Garden for Mara", requires = "mara_locket",
            offer = "This camp needs some color. Could you build a Flower Planter or a Veggie Garden? Open the Build menu (B, or the Build button), pick one, and set it down inside camp.",
            thanks = "Look at that! Our camp finally feels like home.",
            ready = () => GardenCount() > 0, progress = () => GardenCount() > 0 ? "planted!" : "build a Flower Planter or Veggie Garden in camp",
            rewardText = "2 Medkits, +8 gold",
            reward = () => { S.items[(int)Item.Medkit] += 2; S.coins += 8; }
        });
        Add(new SideQuest
        {
            id = "tobi_wolves", giver = "tobi", title = "Wolf Trouble",
            offer = "The wolf packs keep getting bolder. Thin them out a bit - six should do.",
            thanks = "The woods are quieter already. Here, take these.",
            statKey = "kill_Wolf", statNeed = 6, rewardText = "Tobi gathers 50% faster, 20 Arrows",
            reward = () => { G.SetFlag("bonus_tobi"); S.items[(int)Item.Arrow] += 20; }
        });
        Add(new SideQuest
        {
            id = "tobi_feast", giver = "tobi", title = "Hunter's Feast", requires = "tobi_wolves",
            offer = "I haven't had a proper meal in two winters. Cook me 3 pieces of meat?",
            thanks = "Best thing I've eaten since... ever. Thanks, boss.",
            ready = () => S.items[(int)Item.CookedMeat] >= 3, progress = () => $"{Mathf.Min(3, S.items[(int)Item.CookedMeat])}/3 Cooked Meat",
            consume = () => S.items[(int)Item.CookedMeat] -= 3, rewardText = "2 Hearty Stew, +12 gold",
            reward = () => { S.items[(int)Item.Stew] += 2; S.coins += 12; }
        });
        Add(new SideQuest
        {
            id = "rook_parts", giver = "rook", title = "Spare Parts",
            offer = "My stand is held together with hope. Bring me 25 scrap and I'll make it proper.",
            thanks = "Now THAT'S a workshop. Pistols are on the menu, friend.",
            ready = () => G.Total(Res.Scrap) >= 25, progress = () => $"{Mathf.Min(25, G.Total(Res.Scrap))}/25 Scrap",
            consume = () => G.Pay(Data.C(scrap: 25)), rewardText = "Free Gunsmith upgrade, 20 Bullets",
            reward = () => { if (G.BLevel("gunsmith") < 2) S.Set(S.levels, "gunsmith", 2); G.world.RefreshBuilding("gunsmith"); S.items[(int)Item.Bullet] += 20; }
        });
        Add(new SideQuest
        {
            id = "ada_samples", giver = "ada", title = "Crystal Samples",
            offer = "I need clean samples to study. 10 crystals - and please don't lick them.",
            thanks = "Fascinating... they resonate at the same frequency. They really are one organism.",
            ready = () => G.Total(Res.Crystal) >= 10, progress = () => $"{Mathf.Min(10, G.Total(Res.Crystal))}/10 Crystal",
            consume = () => G.Pay(Data.C(crystal: 10)), rewardText = "2 Medkits, +15 gold",
            reward = () => { S.items[(int)Item.Medkit] += 2; S.coins += 15; }
        });
        Add(new SideQuest
        {
            id = "lena_stash", giver = "lena", title = "The Raider Stash",
            offer = "The raiders hid what they took from me near the east side of the city. Get it back?",
            thanks = "My list! My tins! Oh, I could hug you. I'm working double shifts from now on.",
            pickup = "stash", rewardText = "Lena gathers 50% faster, 5 Canned Food, +12 gold",
            reward = () => { G.SetFlag("bonus_lena"); S.items[(int)Item.CannedFood] += 5; S.coins += 12; }
        });
        Add(new SideQuest
        {
            id = "ilse_warm", giver = "ilse", title = "Warm Hands",
            offer = "I've been cold for a year. Two bowls of hearty stew and I'll share my best recipe.",
            thanks = "Warmth... I'd forgotten. Here - my tonic formula, and some cells for your rifle.",
            ready = () => S.items[(int)Item.Stew] >= 2, progress = () => $"{Mathf.Min(2, S.items[(int)Item.Stew])}/2 Hearty Stew",
            consume = () => S.items[(int)Item.Stew] -= 2, rewardText = "2 Crystal Tonics, 15 Crystal Cells",
            reward = () => { S.items[(int)Item.Tonic] += 2; S.items[(int)Item.CrystalCell] += 15; }
        });

        // v0.8: exploring and clearing the way
        Add(new SideQuest
        {
            id = "tobi_path", giver = "tobi", title = "Clear the Path", requires = "tobi_wolves",
            offer = "There are spots all over ringed with logs, rubble and junk. Clear your way into three of them - who knows what's inside.",
            thanks = "Ha! Now we can get in there. Take these, you earned them.",
            statKey = "cleared", statNeed = 3, rewardText = "20 Arrows, 2 Spare Parts",
            reward = () => { S.items[(int)Item.Arrow] += 20; S.items[(int)Item.SpareParts] += 2; }
        });
        Add(new SideQuest
        {
            id = "lena_hidden", giver = "lena", title = "Hidden Stashes", requires = "lena_stash",
            offer = "People hid supplies all over before they ran. Find three hidden stashes - they're always piled round with junk.",
            thanks = "You're a better scavenger than me now. Here's something for the road.",
            statKey = "stashes", statNeed = 3, rewardText = "2 Berry Pies, 2 Medkits",
            reward = () => { S.items[(int)Item.BerryPie] += 2; S.items[(int)Item.Medkit] += 2; }
        });
        Add(new SideQuest
        {
            id = "ada_parts", giver = "ada", title = "Spare Parts Drive", requires = "ada_samples",
            offer = "Your hauler keeps breaking down. Bring me 6 Spare Parts and I'll rebuild its legs properly.",
            thanks = "There. Reinforced joints, new gyros. It'll break down a lot less now.",
            ready = () => S.items[(int)Item.SpareParts] >= 6, progress = () => $"{Mathf.Min(6, S.items[(int)Item.SpareParts])}/6 Spare Parts",
            consume = () => S.items[(int)Item.SpareParts] -= 6, rewardText = "Your Hauler Bot breaks down much less",
            reward = () => { G.SetFlag("hauler_tough"); }
        });
        Add(new SideQuest
        {
            id = "rook_junkyard", giver = "rook", title = "Junkyard Run", requires = "rook_parts",
            offer = "There's a junkyard in the city, all piled round with scrap. Get inside and I'll pay you in lead.",
            thanks = "Good haul in there, I bet. Here - for your pistol.",
            ready = () => Debris.RingOpen("site_junkyard"), progress = () => Debris.RingOpen("site_junkyard") ? "done!" : "clear the way into the Junkyard",
            rewardText = "40 Bullets", reward = () => { S.items[(int)Item.Bullet] += 40; }
        });
        Add(new SideQuest
        {
            id = "mara_map", giver = "mara", title = "Mapping the Land", requires = "mara_garden",
            offer = "I want to know what's still out there. Find all five big places - the gas station, the quarry, the junkyard, the plane and the grotto.",
            thanks = "Look at this map! We could actually rebuild this place.",
            ready = () => ExploreSite.All.TrueForAll(x => x.Found), progress = () => $"{ExploreSite.All.FindAll(x => x.Found).Count}/{Mathf.Max(5, ExploreSite.All.Count)} places",
            rewardText = "3 Hearty Stews, +10 gold", reward = () => { S.items[(int)Item.Stew] += 3; S.coins += 10; }
        });

        // v0.12 survivors -----------------------------------------------------------
        AddCoastQuests();
        Add(new SideQuest
        {
            id = "nell_pies", giver = "nell", title = "Diner Special",
            offer = "My diner's famous pie needs berries and something hearty on the side. 6 Berries and 2 Cooked Meat?",
            thanks = "Smell that? That's what home smells like. Here, these are yours.",
            ready = () => S.items[(int)Item.Berries] >= 6 && S.items[(int)Item.CookedMeat] >= 2,
            progress = () => $"{Mathf.Min(6, S.items[(int)Item.Berries])}/6 Berries, {Mathf.Min(2, S.items[(int)Item.CookedMeat])}/2 Cooked Meat",
            consume = () => { S.items[(int)Item.Berries] -= 6; S.items[(int)Item.CookedMeat] -= 2; },
            rewardText = "3 Berry Pies, +10 gold", reward = () => { S.items[(int)Item.BerryPie] += 3; S.coins += 10; }
        });
        Add(new SideQuest
        {
            id = "nell_table", giver = "nell", title = "Family Dinner", requires = "nell_pies",
            offer = "People should eat together. Set up a Picnic Table in camp (Build menu) and I'll cook for everyone.",
            thanks = "Look at everyone at one table. This is what we're fighting for.",
            ready = () => CountPlaced(8) > 0, progress = () => CountPlaced(8) > 0 ? "set up!" : "build a Picnic Table in camp",
            rewardText = "2 Meat Skewers, +15 gold", reward = () => { S.items[(int)Item.MeatSkewer] += 2; S.coins += 15; }
        });
        Add(new SideQuest
        {
            id = "kai_map", giver = "kai", title = "Off the Road",
            offer = "Everyone sticks to the road. I want to know what's beside it. Walk into all four side areas for me?",
            thanks = "Orchard, woods, rail yard, glacier... my map finally has edges.",
            ready = () => SideAreasSeen() >= 4, progress = () => $"{SideAreasSeen()}/4 side areas",
            rewardText = "25 Arrows, +15 gold", reward = () => { S.items[(int)Item.Arrow] += 25; S.coins += 15; }
        });
        Add(new SideQuest
        {
            id = "kai_trips", giver = "kai", title = "Further Out", requires = "kai_map",
            offer = "There's more out there than this road. Send teams out from the Expedition Table - three trips should tell us plenty.",
            thanks = "Farms, malls, a radio on a hill... we're not alone out here. Good to know.",
            statKey = "expeditions", statNeed = 3, rewardText = "2 Spare Parts, +20 gold",
            reward = () => { S.items[(int)Item.SpareParts] += 2; S.coins += 20; }
        });
        Add(new SideQuest
        {
            id = "priya_meds", giver = "priya", title = "Proper Medicine",
            offer = "Bandages only go so far. If you can make 2 Medkits, I'll show you something better.",
            thanks = "Perfect. Now, this tonic - my own recipe. Don't ask what's in it.",
            ready = () => S.items[(int)Item.Medkit] >= 2, progress = () => $"{Mathf.Min(2, S.items[(int)Item.Medkit])}/2 Medkits",
            consume = () => S.items[(int)Item.Medkit] -= 2, rewardText = "2 Tonics, +15 gold",
            reward = () => { S.items[(int)Item.Tonic] += 2; S.coins += 15; }
        });
        Add(new SideQuest
        {
            id = "priya_beds", giver = "priya", title = "Bed Rest", requires = "priya_meds",
            offer = "Half this camp sleeps on the floor. Two Bunk Beds, please - doctor's orders.",
            thanks = "Real beds. You'd be amazed what sleep does for people.",
            ready = () => CountPlaced(Data.BunkBed) >= 2, progress = () => $"{Mathf.Min(2, CountPlaced(Data.BunkBed))}/2 Bunk Beds",
            rewardText = "3 Bandages, +20 gold", reward = () => { S.items[(int)Item.Bandage] += 3; S.coins += 20; }
        });
        Add(new SideQuest
        {
            id = "jonah_seeds", giver = "jonah", title = "Seed Bank",
            offer = "Those farm plots of yours need seed stock. 15 Fiber and 10 Berries, and I'll sort out what grows.",
            thanks = "Good seed, this. Come spring we'll have more food than we can eat.",
            ready = () => G.Total(Res.Fiber) >= 15 && S.items[(int)Item.Berries] >= 10,
            progress = () => $"{Mathf.Min(15, G.Total(Res.Fiber))}/15 Fiber, {Mathf.Min(10, S.items[(int)Item.Berries])}/10 Berries",
            consume = () => { G.Pay(Data.C(fiber: 15)); S.items[(int)Item.Berries] -= 10; },
            rewardText = "Corn, pumpkin, cotton, flax and herb seed stock, +20 gold",
            reward = () => { S.items[(int)Item.Corn] += 2; S.items[(int)Item.Pumpkin] += 1; S.items[(int)Item.Cotton] += 2; S.items[(int)Item.Flax] += 2; S.items[(int)Item.Herb] += 2; S.coins += 20; }
        });
        Add(new SideQuest
        {
            id = "jonah_well", giver = "jonah", title = "Water for the Fields", requires = "jonah_seeds",
            offer = "Can't farm without water. Dig us a Water Well in camp.",
            thanks = "Cold and clean. The plots will love it.",
            ready = () => CountPlaced(10) > 0, progress = () => CountPlaced(10) > 0 ? "dug!" : "build a Water Well in camp",
            rewardText = "+25 gold", reward = () => { S.coins += 25; }
        });
        Add(new SideQuest
        {
            id = "dana_raid", giver = "dana", title = "Hold the Line",
            offer = "I want to see this camp hold. Get through the next raid and we'll talk.",
            thanks = "Not bad. Not bad at all. You might make soldiers yet.",
            statKey = "raids", statNeed = 1, rewardText = "30 Bullets", reward = () => { S.items[(int)Item.Bullet] += 30; }
        });
        Add(new SideQuest
        {
            id = "dana_turrets", giver = "dana", title = "Overlapping Fire", requires = "dana_raid",
            offer = "One turret is a decoration. Two is a defense. Put up a second one.",
            thanks = "Now nobody walks in here uninvited.",
            ready = () => CountPlaced(7) >= 2, progress = () => $"{Mathf.Min(2, CountPlaced(7))}/2 Turrets",
            rewardText = "2 Spare Parts, +20 gold", reward = () => { S.items[(int)Item.SpareParts] += 2; S.coins += 20; }
        });
    }

    void AddCoastQuests()
    {
        Add(new SideQuest
        {
            id = "marisol_light", giver = "marisol", title = "Keep the Light On",
            offer = "The lighthouse lamp eats coal like you wouldn't believe. 6 Coal would keep it burning for a season.",
            thanks = "There - see it sweep the water? Ships or no ships, it stays lit.",
            ready = () => G.Total(Res.Coal) >= 6, progress = () => $"{Mathf.Min(6, G.Total(Res.Coal))}/6 Coal",
            consume = () => G.Pay(Data.C(coal: 6)), rewardText = "2 Big Fish, +15 gold",
            reward = () => { S.items[(int)Item.BigFish] += 2; S.coins += 15; }
        });
        Add(new SideQuest
        {
            id = "marisol_boat", giver = "marisol", title = "A Boat for the Bay", requires = "marisol_light",
            offer = "One of those boats on the beach could float again. 12 Wood, 2 Iron Bars and 2 Cloth for a sail?",
            thanks = "She floats! Now we can watch the bay up close. Here - the old keeper's things.",
            ready = () => G.Total(Res.Wood) >= 12 && S.items[(int)Item.IronBar] >= 2 && S.items[(int)Item.Cloth] >= 2,
            progress = () => $"{Mathf.Min(12, G.Total(Res.Wood))}/12 Wood, {Mathf.Min(2, S.items[(int)Item.IronBar])}/2 Iron Bars, {Mathf.Min(2, S.items[(int)Item.Cloth])}/2 Cloth",
            consume = () => { G.Pay(Data.C(wood: 12)); S.items[(int)Item.IronBar] -= 2; S.items[(int)Item.Cloth] -= 2; },
            rewardText = "a Scope, +20 gold", reward = () => { S.items[(int)Item.Scope] = Mathf.Max(1, S.items[(int)Item.Scope]); S.coins += 20; }
        });
    }

    static int CountPlaced(int type) { int n = 0; foreach (var p in Placed.All) if (p.Type == type) n++; return n; }
    int SideAreasSeen() { int n = 0; foreach (var a in World.Areas) if (!a.cave && G.HasFlag("area_" + a.id)) n++; return n; }

    void Add(SideQuest q) { all.Add(q); }

    public bool IsOn(SideQuest q) => G.HasFlag("sq_on_" + q.id) && !IsDone(q);
    public bool IsDone(SideQuest q) => G.HasFlag("sq_done_" + q.id);
    public int DoneCount { get { int n = 0; foreach (var q in all) if (IsDone(q)) n++; return n; } }

    public bool CanOffer(SideQuest q)
    {
        var s = G.world.SurvivorById(q.giver);
        if (s == null || !s.Recruited || G.HasFlag("sq_on_" + q.id)) return false;
        return string.IsNullOrEmpty(q.requires) || G.HasFlag("sq_done_" + q.requires);
    }

    public void Accept(SideQuest q)
    {
        G.SetFlag("sq_on_" + q.id);
        if (q.statKey != null) G.S.Set(G.S.marks, "sq_" + q.id, G.S.Stat(q.statKey));
        G.Toast("New side quest: " + q.title);
        Sfx.Play(Sfx.Click);
    }

    public int StatProgress(SideQuest q) => q.statKey == null ? 0 : Mathf.Max(0, G.S.Stat(q.statKey) - G.S.Get(G.S.marks, "sq_" + q.id));

    public bool Ready(SideQuest q)
    {
        if (!IsOn(q)) return false;
        if (q.pickup != null && !G.HasFlag("pick_" + q.pickup)) return false;
        if (q.statKey != null && StatProgress(q) < q.statNeed) return false;
        return q.ready == null || q.ready();
    }

    public string Progress(SideQuest q)
    {
        if (q.progress != null) return q.progress();
        if (q.pickup != null) return G.HasFlag("pick_" + q.pickup) ? "Found it - return to " + Giver(q) : "Find it";
        if (q.statKey != null) return $"{Mathf.Min(q.statNeed, StatProgress(q))}/{q.statNeed}";
        return "";
    }

    public string Giver(SideQuest q) { var s = G.world.SurvivorById(q.giver); return s != null ? s.displayName : q.giver; }

    public void TurnIn(SideQuest q)
    {
        if (!Ready(q)) return;
        q.consume?.Invoke();
        q.reward?.Invoke();
        G.SetFlag("sq_done_" + q.id);
        G.S.AddStat("sidequests");
        G.Toast($"Side quest complete: {q.title}!");
        Sfx.Play(Sfx.Quest, 0.8f);
        Fx.Burst(G.player.transform.position + Vector3.up, Models.GoldC, 20, 4f);
    }

    public bool WantsPickup(string pickupId)
    {
        if (G.HasFlag("pick_" + pickupId)) return false;
        foreach (var q in all) if (q.pickup == pickupId && IsOn(q)) return true;
        return false;
    }

    public List<SideQuest> Active()
    {
        var list = new List<SideQuest>();
        foreach (var q in all) if (IsOn(q)) list.Add(q);
        return list;
    }

    public List<SideQuest> ForGiver(string id)
    {
        var list = new List<SideQuest>();
        foreach (var q in all) if (q.giver == id && (IsOn(q) || CanOffer(q))) list.Add(q);
        return list;
    }

    public Vector3? Target(SideQuest q)
    {
        if (q.pickup != null && !G.HasFlag("pick_" + q.pickup)) return G.world.Spot("pick_" + q.pickup);
        if (Ready(q)) { var s = G.world.SurvivorById(q.giver); if (s != null) return s.transform.position; }
        return null;
    }
}
