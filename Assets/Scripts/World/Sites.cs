using System.Collections.Generic;
using UnityEngine;

// places worth the walk: each zone has one spot with rich deposits and a couple of caches (v0.44: searched once, they stay empty)
public class ExploreSite : MonoBehaviour
{
    public static readonly List<ExploreSite> All = new List<ExploreSite>();
    public string id, title, rich;
    public int zone;
    public float room; // radius of the clearing it got
    public bool Found => GameManager.I.HasFlag("site_" + id);

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        var g = GameManager.I;
        if (Found || g.player == null) return;
        Vector3 d = g.player.transform.position - transform.position; d.y = 0;
        if (d.magnitude > 16f) return;
        g.SetFlag("site_" + id);
        g.S.AddStat("sites");
        g.Toast($"Discovered: {title}! Lots of {rich} here, and a couple of crates to search - clear the way in first.");
        Sfx.Play(Sfx.Quest, 0.6f);
    }
}

// a stash at an explore site: good loot, comes back every few in-game days
public class Cache : Interactable
{
    public const int RefillNights = 3;
    public string id, label;
    public Res main;
    public bool hidden; // a hidden stash (not at an explore site)
    public Transform lid;
    public float lootMult = 1f;  // dungeon crates: deeper = more
    public Item bonus; public float bonusChance; // dungeon crates: sometimes a keycard
    // v0.44 playtest ("the crates at places like the gas station shouldn't refill"): crates at a fixed place out in the world
    // (explore sites, the shed, parked pickups, hidden stashes) are searched once. Den hoards still come back with the den,
    // crates in caves, dungeons and side areas with the place, and the supply crates out in the zones every night.
    public bool once;

    int Emptied => G.S.Get(G.S.caches, id);
    // v0.35: crates in caves, dungeons and side areas come back with the place (4 hours after you last fought or looted there)
    public bool Ready => !G.S.caches.Exists(k => k.k == id) || (!once && !AreaReset.Holds(id) && G.S.nights >= Emptied + RefillNights);
    public override bool Available => Ready || Chests.HasLoot(id);
    public override string Prompt => Ready ? "Search the " + label : "Open the " + label;

    // v0.26: fills the container (when it's due), then opens it - you take what you want, the rest waits here
    public override void Interact(Player p)
    {
        if (Ready) Fill();
        if (Chests.HasLoot(id)) G.hud.OpenChest(this, id, char.ToUpper(label[0]) + label.Substring(1));
    }

    void Fill()
    {
        G.S.Set(G.S.caches, id, G.S.nights);
        AreaReset.Looted(id, transform.position);
        var c = Chests.Fresh(id);
        float lm = lootMult * G.LootMult; // New Game+ crates are fuller
        int n = Mathf.RoundToInt(Random.Range(8, 15) * lm);
        if (main == Res.Crystal) n = Mathf.RoundToInt(Random.Range(3, 6) * lm);
        if (main == Res.Gold) n = Mathf.RoundToInt(Random.Range(2, 5) * lm);
        Chests.Put(c, Chests.K(main), n);
        int other = main == Res.Scrap ? (int)Res.Stone : (int)Res.Scrap;
        Chests.Put(c, Chests.K((Res)other), Random.Range(3, 8));
        float r = Random.value;
        if (r < 0.3f) Chests.Put(c, Chests.K(Item.SpareParts), 1);
        else if (r < 0.55f) { Chests.Put(c, Chests.K(Item.Arrow), 8); Chests.Put(c, Chests.K(Item.Bullet), 5); }
        else if (r < 0.75f) Chests.Put(c, Chests.K(Item.CannedFood), 2);
        else if (r < 0.85f) Chests.Put(c, Chests.K(Item.Medkit), 1);
        if (bonus != Item.None && Random.value < bonusChance) Chests.Put(c, Chests.K(bonus), 1);
        // the special finds still go straight to you, with their fanfare
        foreach (var part in Data.Parts) if (G.GivePart(part, 0.12f, transform.position)) break;
        G.collections.TryRelic(lootMult >= 2f ? 0.3f : hidden ? 0.2f : 0.07f, transform.position);
        G.S.AddStat("caches");
        if (hidden && !G.HasFlag("stash_" + id)) { G.SetFlag("stash_" + id); G.S.AddStat("stashes"); }
        Sfx.Play(Sfx.Coin);
        Fx.Burst(transform.position + Vector3.up, Models.GoldC, 14, 3f);
    }

    void Update()
    {
        if (lid != null) lid.localEulerAngles = Ready ? Vector3.zero : new Vector3(-70, 0, 0);
    }
}

// travel tower: a ruined relay out in each zone. Rebuild it, then use it (or the Radio Mast at camp)
// to travel (from the world map) to every place you've found in that zone.
public class TravelTower : Interactable
{
    public static new readonly List<TravelTower> All = new List<TravelTower>();
    public int zone;
    public GameObject ruinVis, builtVis;
    public string Id => "tower" + zone;
    public bool IsBuilt => G.Built(Id);
    public int[] Cost => Data.C(wood: 20, stone: 12, scrap: 12 + 8 * zone, crystal: zone >= 3 ? 3 : 0);
    public Vector3 Arrive => transform.position + transform.forward * 2.5f;

    protected override void OnEnable() { base.OnEnable(); All.Add(this); }
    protected override void OnDisable() { base.OnDisable(); All.Remove(this); }

    public override string Prompt => IsBuilt ? "Use the travel tower" : !G.Built("radio") ? "Ruined travel tower - rebuild the Radio Mast at camp first"
        : $"Rebuild travel tower: {Data.CostText(Cost)}";

    public override void Interact(Player p)
    {
        if (IsBuilt) { G.hud.Open(HUD.Win.Map); return; }
        if (!G.Built("radio")) { G.Toast("The towers relay through the Radio Mast. Rebuild it at camp first."); return; }
        if (!G.CanAfford(Cost)) { G.Toast("Need " + Data.CostText(Cost)); return; }
        G.Pay(Cost);
        G.S.built.Add(Id);
        G.S.AddStat("towers");
        Refresh();
        G.cam.Shake(0.25f);
        Fx.Burst(transform.position + Vector3.up, new Color(0.5f, 0.85f, 1f), 30, 5f);
        Sfx.Play(Sfx.Build, 0.7f);
        G.Toast("Travel tower rebuilt! Use it (or the Radio Mast at camp) to travel.");
    }

    public void Refresh()
    {
        ruinVis.SetActive(!IsBuilt);
        builtVis.SetActive(IsBuilt);
    }

    void Start() { Refresh(); }

    void Update()
    {
        if (IsBuilt || G.HasFlag("seen_tower") || G.player == null) return;
        if (Vector3.Distance(G.player.transform.position, transform.position) > 9f) return;
        G.SetFlag("seen_tower");
        G.Toast("A ruined travel tower! Rebuild it to travel home and back from here.");
    }

    // can you fast travel from where you're standing?
    public static bool AtTravelPoint(Vector3 p)
    {
        var g = GameManager.I;
        if (g.Built("radio") && Vector3.Distance(p, g.world.Spot("radio")) < 7f) return true;
        foreach (var t in All) if (t.IsBuilt && Vector3.Distance(p, t.transform.position) < 7f) return true;
        return false;
    }

    public static TravelTower InZone(int z)
    {
        foreach (var t in All) if (t.zone == z) return t;
        return null;
    }
}

// junk round an area: fallen logs, rubble, scrap heaps, a wreck, ice, crystal. Needs the right tool,
// takes a few seconds (press E and stay close), gives some materials back. Stays cleared (saved).
// Piles come in rings (sites and hidden stashes): clear any one and you're in.
public class Debris : Interactable
{
    public enum Kind { Logs, Rubble, Wreck, Ice, Crystal, Junk }
    public static Debris Active;
    public const float ClearTime = 3.5f;
    public string id, ring;
    public Kind kind;
    public GameObject blocker;
    public float progress;
    bool clearing;

    public bool Cleared => G.HasFlag("cleared_" + id);

    // is there a way into this ring yet? (any pile cleared)
    public static bool RingOpen(string ring)
    {
        var fl = GameManager.I.S.flags;
        string a = "cleared_" + ring, b = a + "_";
        foreach (var f in fl) if (f == a || f.StartsWith(b)) return true;
        return false;
    }
    public bool Clearing => clearing;
    public override bool Available => !Cleared;

    public static string KindName(Kind k) => k == Kind.Logs ? "fallen logs" : k == Kind.Rubble ? "rubble" : k == Kind.Wreck ? "a scrap heap" : k == Kind.Ice ? "an ice drift" : k == Kind.Junk ? "a junk pile" : "crystal growth";

    // which tool it takes
    public bool HasTool(out string need)
    {
        need = "";
        switch (kind)
        {
            case Kind.Logs: need = "an axe"; return G.AxeTier >= 1;
            case Kind.Rubble: need = "a pickaxe"; return G.PickTier >= 1;
            case Kind.Junk: need = "an axe or a pickaxe"; return G.PickTier >= 1 || G.AxeTier >= 1;
            case Kind.Wreck: need = "a Metal Pickaxe"; return G.PickTier >= 2;
            case Kind.Ice: need = "a Metal Pickaxe"; return G.PickTier >= 2;
            default: need = "a Metal Pickaxe and the Crystal Lantern"; return G.PickTier >= 2 && G.Has(Item.CrystalLantern);
        }
    }

    public override string Prompt
    {
        get
        {
            if (clearing) return "Clearing...";
            return HasTool(out var need) ? $"Clear {KindName(kind)}" : $"Blocked by {KindName(kind)} - you need {need}";
        }
    }

    public override void Interact(Player p)
    {
        if (Cleared || clearing) return;
        if (!HasTool(out var need)) { G.Toast($"You need {need} to clear {KindName(kind)}."); return; }
        clearing = true;
        progress = 0;
        Active = this;
        Sfx.Play(kind == Kind.Logs ? Sfx.Chop : Sfx.Mine, 0.5f);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (Active == this) Active = null;
        clearing = false;
    }

    void Start() { if (Cleared) blocker.SetActive(false); }

    void Update()
    {
        if (!clearing) { if (blocker.activeSelf && Cleared) blocker.SetActive(false); return; } // cleared some other way (dev menu)
        var p = G.player;
        Vector3 d = p.transform.position - transform.position; d.y = 0;
        if (p.dead || d.magnitude > range + 0.8f) { clearing = false; if (Active == this) Active = null; return; }
        float before = progress;
        progress += Time.deltaTime / ClearTime;
        if (Mathf.Floor(before * 4) != Mathf.Floor(progress * 4))
        {
            Sfx.Play(kind == Kind.Logs ? Sfx.Chop : Sfx.Mine, 0.4f);
            p.Swing();
            Fx.Burst(transform.position + Vector3.up * 0.7f, Tint(), 5, 2.5f);
        }
        if (progress >= 1f) Finish();
    }

    static bool RingOpenExcept(string ring, string id)
    {
        string a = "cleared_" + ring, b = a + "_", me = "cleared_" + id;
        foreach (var f in GameManager.I.S.flags) if (f != me && (f == a || f.StartsWith(b))) return true;
        return false;
    }

    Color Tint() => kind == Kind.Logs ? Models.Wood : kind == Kind.Junk ? Models.Rust : kind == Kind.Ice ? Models.Ice : kind == Kind.Crystal ? Models.Crystal : new Color(0.6f, 0.58f, 0.55f);

    void Finish()
    {
        clearing = false;
        if (Active == this) Active = null;
        bool first = ring == null || !RingOpenExcept(ring, id);
        G.SetFlag("cleared_" + id);
        if (first) G.S.AddStat("cleared"); // a whole ring counts once
        blocker.SetActive(false);
        G.cam.Shake(0.25f);
        Fx.Burst(transform.position + Vector3.up * 0.6f, Tint(), 24, 4.5f);
        Sfx.Play(Sfx.Build, 0.6f);
        // a little something for the trouble. v0.46 (deep check): with a full backpack it used to be lost; what doesn't fit
        // is left in a sack here (a loot bag, saved like the one you drop when knocked out)
        var left = new int[Data.ResCount];
        void Gain(Res r, int n) { int room = Mathf.Max(0, G.S.backpackCap - G.CarriedCount), take = Mathf.Min(n, room); if (take > 0) G.AddCarried(r, take, false); left[(int)r] += n - take; }
        switch (kind)
        {
            case Kind.Logs: Gain(Res.Wood, 6); break;
            case Kind.Rubble: Gain(Res.Stone, 5); Gain(Res.Scrap, 2); break;
            case Kind.Wreck: Gain(Res.Scrap, 8); break;
            case Kind.Junk: Gain(Res.Scrap, 4); Gain(Res.Wood, 1); break;
            case Kind.Crystal: Gain(Res.Crystal, 2); break;
        }
        bool spill = System.Array.Exists(left, v => v > 0);
        if (spill) G.world.SpawnLootBag(World.StandableNear(transform.position, 0.7f), left, 0, 0);
        G.Toast((first ? $"Cleared {KindName(kind)} - the way is open!" : $"Cleared {KindName(kind)}.") + (spill ? " Your backpack is full: the rest is in a sack here." : ""));
    }
}

// v0.31: each explore site does something once you've opened it up, every day
//   gas station: an old pump still has fuel (counts as coal for the generator)   quarry: a loose rock face (stone + ore)
//   junkyard: a car crusher full of parts   cargo plane: the emergency locker (meds, ammo)   grotto: a crystal spring (heals, crystal)
public class SiteFeature : Interactable
{
    public int site;
    public string ring;
    static readonly string[] Names = { "old fuel pump", "loose rock face", "car crusher", "emergency locker", "crystal spring" };
    string Key => "feat_" + site;
    bool Ready => !G.S.caches.Exists(k => k.k == Key) || G.S.nights > G.S.Get(G.S.caches, Key);
    public override bool Available => (Ready || Chests.HasLoot(Key)) && (ring == null || Debris.RingOpen(ring));
    public override string Prompt => site == 4 && Ready ? "Drink from the crystal spring" : (Ready ? "Use the " : "Open the ") + Names[site];

    public override void Interact(Player p)
    {
        if (Ready)
        {
            G.S.Set(G.S.caches, Key, G.S.nights);
            var c = Chests.Fresh(Key);
            float lm = G.LootMult;
            switch (site)
            {
                case 0: Chests.Put(c, Chests.K(Res.Coal), Mathf.RoundToInt(3 * lm)); Chests.Put(c, Chests.K(Res.Scrap), Random.Range(2, 5)); break;
                case 1: Chests.Put(c, Chests.K(Res.Stone), Mathf.RoundToInt(14 * lm)); Chests.Put(c, Chests.K(Res.Iron), Random.Range(2, 4)); Chests.Put(c, Chests.K(Res.Copper), Random.Range(1, 3)); break;
                case 2: Chests.Put(c, Chests.K(Res.Scrap), Mathf.RoundToInt(14 * lm)); if (Random.value < 0.5f) Chests.Put(c, Chests.K(Item.SpareParts), 1); break;
                case 3: Chests.Put(c, Chests.K(Item.Medkit), 1); Chests.Put(c, Chests.K(Item.Bandage), 2); if (G.Has(Item.Bow)) Chests.Put(c, Chests.K(Item.Arrow), 8); if (G.Has(Item.Pistol)) Chests.Put(c, Chests.K(Item.Bullet), 6); break;
                default: Chests.Put(c, Chests.K(Res.Crystal), Mathf.RoundToInt(2 * lm) + 1); p.Heal(p.maxHealth); G.Toast("The spring's water heals you all the way"); break;
            }
            Sfx.Play(Sfx.Coin);
            G.S.AddStat("features");
        }
        if (Chests.HasLoot(Key)) G.hud.OpenChest(this, Key, char.ToUpper(Names[site][0]) + Names[site].Substring(1));
    }
}
