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
        g.Toast($"Discovered: {title}! Lots of {rich} here, and caches worth checking every few days.");
        Sfx.Play(Sfx.Quest, 0.6f);
    }
}

// a stash at an explore site: good loot, comes back every few in-game days
public class Cache : Interactable
{
    public const int RefillNights = 3;
    public string id, label;
    public Res main;
    public Transform lid;

    int Emptied => G.S.Get(G.S.caches, id);
    public bool Ready => !G.S.caches.Exists(k => k.k == id) || G.S.nights >= Emptied + RefillNights;
    public override bool Available => Ready;
    public override string Prompt => "Search the " + label;

    public override void Interact(Player p)
    {
        if (!Ready) return;
        G.S.Set(G.S.caches, id, G.S.nights);
        var got = new List<string>();
        int n = Random.Range(8, 15);
        if (main == Res.Crystal) n = Random.Range(3, 6);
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
        G.S.AddStat("caches");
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
// to travel between camp and every tower you've fixed.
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
