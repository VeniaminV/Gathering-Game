using System.Collections.Generic;
using UnityEngine;

// places worth the walk: each zone has one spot with rich deposits and a couple of caches that refill every few days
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
        g.Toast($"Discovered: {title}! Lots of {rich} here and caches that refill every few days - clear the way in first.");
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

    int Emptied => G.S.Get(G.S.caches, id);
    public bool Ready => !G.S.caches.Exists(k => k.k == id) || G.S.nights >= Emptied + RefillNights;
    public override bool Available => Ready;
    public override string Prompt => "Search the " + label;

    public override void Interact(Player p)
    {
        if (!Ready) return;
        G.S.Set(G.S.caches, id, G.S.nights);
        var got = new List<string>();
        float lm = lootMult * G.LootMult; // New Game+ crates are fuller
        int n = Mathf.RoundToInt(Random.Range(8, 15) * lm);
        if (main == Res.Crystal) n = Mathf.RoundToInt(Random.Range(3, 6) * lm);
        if (main == Res.Gold) n = Mathf.RoundToInt(Random.Range(2, 5) * lm);
        G.AddStored(main, n); // goes straight home: you're far away and the backpack would overflow
        got.Add($"{n} {Data.ResNames[(int)main]}");
        int other = main == Res.Scrap ? (int)Res.Stone : (int)Res.Scrap;
        int m = Random.Range(3, 8);
        G.AddStored((Res)other, m);
        got.Add($"{m} {Data.ResNames[other]}");
        float r = Random.value;
        if (r < 0.3f) { G.S.items[(int)Item.SpareParts]++; got.Add("Spare Parts"); }
        else if (r < 0.55f) { G.S.items[(int)Item.Arrow] += 8; G.S.items[(int)Item.Bullet] += 5; got.Add("ammo"); }
        else if (r < 0.75f) { G.S.items[(int)Item.CannedFood] += 2; got.Add("2 Canned Food"); }
        else if (r < 0.85f) { G.S.items[(int)Item.Medkit]++; got.Add("a Medkit"); }
        foreach (var part in Data.Parts) if (G.GivePart(part, 0.12f, transform.position)) break;
        if (bonus != Item.None && Random.value < bonusChance) { G.S.items[(int)bonus]++; got.Add("a " + Data.Name(bonus) + "!"); }
        // a rare old-world relic: best odds in vaults, hoards and hidden stashes
        G.collections.TryRelic(lootMult >= 2f ? 0.3f : hidden ? 0.2f : 0.07f, transform.position);
        G.S.AddStat("caches");
        if (hidden && !G.HasFlag("stash_" + id)) { G.SetFlag("stash_" + id); G.S.AddStat("stashes"); }
        G.Toast("Found " + string.Join(", ", got) + " (sent to camp)");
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
    public static readonly List<TravelTower> All = new List<TravelTower>();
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
        // a little something for the trouble
        switch (kind)
        {
            case Kind.Logs: G.AddCarried(Res.Wood, 6, false); break;
            case Kind.Rubble: G.AddCarried(Res.Stone, 5, false); G.AddCarried(Res.Scrap, 2, false); break;
            case Kind.Wreck: G.AddCarried(Res.Scrap, 8, false); break;
            case Kind.Junk: G.AddCarried(Res.Scrap, 4, false); G.AddCarried(Res.Wood, 1, false); break;
            case Kind.Crystal: G.AddCarried(Res.Crystal, 2, false); break;
        }
        G.Toast(first ? $"Cleared {KindName(kind)} - the way is open!" : $"Cleared {KindName(kind)}.");
    }
}
