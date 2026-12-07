using System.Collections.Generic;
using UnityEngine;

// two sides out on the road: the Wayfarers (a scavenger caravan that trades and helps) and Brick's old
// raider gang. Reputation with each goes from -100 to 100 and changes what happens at camp:
//  Wayfarers 40+: two of them come to help when a raid hits. 50+/100: cheaper trading.
//  Raiders 30+: a truce (raids only every 7th night, and no raider gangs). -60 or worse: a feud (every 3rd night). Normal: every 5th (v0.36).
public class Factions : MonoBehaviour
{
    public const int HelpAt = 40, TruceAt = 30, FeudAt = -60;
    GameManager G => GameManager.I;
    SaveData S => G.S;

    public bool CaravanHere => S.nights >= 1 && S.nights % 4 == 2;
    public bool EnvoyHere => S.nights >= 3 && S.nights % 4 == 0 && S.envoyNight != S.nights && G.raids.Unlocked;
    public bool Truce => S.repRaid >= TruceAt;
    public int RaidEvery => S.repRaid >= TruceAt ? 7 : S.repRaid <= FeudAt ? 3 : 5; // v0.36 playtest: raids came too often (was 4/2/3)
    public float Discount => S.repScav >= 100 ? 0.8f : S.repScav >= 50 ? 0.9f : 1f;
    public static string Standing(int rep) => rep >= 60 ? "Friends" : rep >= 20 ? "Friendly" : rep > -20 ? "Neutral" : rep > -60 ? "Wary" : "Hostile";

    bool wasCaravan, wasEnvoy;
    readonly List<GameObject> allies = new List<GameObject>();
    public GameObject caravan, envoy; // set by the world

    public void Add(int scav, int raid)
    {
        S.repScav = Mathf.Clamp(S.repScav + scav, -100, 100);
        S.repRaid = Mathf.Clamp(S.repRaid + raid, -100, 100);
        var parts = new List<string>();
        if (scav != 0) parts.Add($"Wayfarers {(scav > 0 ? "+" : "")}{scav}");
        if (raid != 0) parts.Add($"Raiders {(raid > 0 ? "+" : "")}{raid}");
        if (parts.Count > 0) G.Toast(string.Join(", ", parts));
    }

    void Update()
    {
        if (G == null || S == null) return;
        bool c = CaravanHere, e = EnvoyHere;
        if (caravan != null && caravan.activeSelf != c) caravan.SetActive(c);
        if (envoy != null && envoy.activeSelf != e) envoy.SetActive(e);
        if (c && !wasCaravan && Time.timeSinceLevelLoad > 2f) G.Toast("The Wayfarer caravan has stopped at camp for the day! Come trade.");
        if (e && !wasEnvoy && Time.timeSinceLevelLoad > 2f) G.Toast("A raider envoy is waiting at the south gate...");
        wasCaravan = c; wasEnvoy = e;
    }

    // world raiders you take down (not the ones attacking camp - that's self-defence)
    public void OnRaiderKilled(bool raid)
    {
        if (raid) return;
        S.AddStat("raiders_world");
        if (S.Stat("raiders_world") % 5 == 0) Add(2, -3);
    }

    // trading -------------------------------------------------------------------------
    public class Offer { public Item item; public int count, price; public string name; }

    public List<Offer> Stock()
    {
        int visit = S.nights / 4;
        var pool = new List<Offer>
        {
            new Offer { item = Item.Carrot, count = 3, price = 5 }, new Offer { item = Item.Pumpkin, count = 2, price = 7 },
            new Offer { item = Item.Cotton, count = 3, price = 5 }, new Offer { item = Item.Herb, count = 3, price = 5 },
            new Offer { item = Item.Flax, count = 3, price = 4 }, new Offer { item = Item.SpareParts, count = 2, price = 12 },
            new Offer { item = Item.FireArrow, count = 10, price = 10 }, new Offer { item = Item.IronBar, count = 3, price = 12 },
            new Offer { item = Item.CopperWire, count = 3, price = 10 }, new Offer { item = Item.Leather, count = 2, price = 8 },
            new Offer { item = Item.Medkit, count = 1, price = 10 }, new Offer { item = Item.Arrow, count = 20, price = 6 },
        };
        if (!G.Has(Item.FishingRod)) pool.Add(new Offer { item = Item.FishingRod, count = 1, price = 8 });
        if (!G.Has(Item.MinersLamp)) pool.Add(new Offer { item = Item.MinersLamp, count = 1, price = 25 });
        var rng = new System.Random(visit * 131 + 7);
        var picked = new List<Offer>();
        while (picked.Count < 5 && pool.Count > 0) { int i = rng.Next(pool.Count); picked.Add(pool[i]); pool.RemoveAt(i); }
        // and always the next weapon part you're missing, for a price
        int bt = Data.BatTier;
        if (bt < Data.BatParts.Length && !G.Has(Data.BatParts[bt]) && Data.BatParts[bt] != Item.CrystalCore) picked.Add(new Offer { item = Data.BatParts[bt], count = 1, price = 30 });
        foreach (var o in picked) { o.name = Data.Name(o.item); o.price = Mathf.Max(1, Mathf.RoundToInt(o.price * Discount)); }
        return picked;
    }

    public bool Bought(int index) => S.tradeVisit == S.nights / 4 && (S.tradeMask & (1 << index)) != 0;

    public bool Buy(int index)
    {
        var st = Stock();
        if (index < 0 || index >= st.Count || Bought(index)) return false;
        var o = st[index];
        if (S.coins < o.price) { G.Toast("Not enough gold"); return false; }
        if (S.tradeVisit != S.nights / 4) { S.tradeVisit = S.nights / 4; S.tradeMask = 0; }
        S.coins -= o.price;
        S.items[(int)o.item] += o.count;
        S.tradeMask |= 1 << index;
        S.AddStat("traded");
        G.Toast($"Bought {o.count} {o.name}");
        Sfx.Play(Sfx.Craft, 0.5f);
        if (S.Stat("traded") % 3 == 0) Add(2, 0);
        return true;
    }

    // what they pay: a gold coin for a bundle of resources, a bit more for crafted goods
    public static readonly int[] ResBundle = { 10, 8, 6, 10, 2, 4, 4, 4, 1 };
    public static readonly (Item item, int gold)[] ItemPrices = { (Item.Fish, 1), (Item.BigFish, 2), (Item.Leather, 2), (Item.Cloth, 1), (Item.GoldIngot, 5), (Item.Pumpkin, 1) };

    public bool SellRes(Res r)
    {
        int n = ResBundle[(int)r];
        if (G.Total(r) < n) { G.Toast($"Need {n} {Data.ResNames[(int)r]}"); return false; }
        var cost = new int[Data.ResCount]; cost[(int)r] = n;
        G.Pay(cost);
        S.coins += 1;
        S.AddStat("traded");
        Sfx.Play(Sfx.Click, 0.5f);
        return true;
    }

    public bool SellItem(Item it, int gold)
    {
        if (S.items[(int)it] <= 0) return false;
        S.items[(int)it]--;
        S.coins += gold;
        S.AddStat("traded");
        Sfx.Play(Sfx.Click, 0.5f);
        return true;
    }

    // the Wayfarers' jobs (one at a time, in order) -------------------------------------
    public static readonly string[] JobTitles = { "Supplies for the Road", "Clear the Road", "Medicine Run" };
    public static readonly string[] JobText =
    {
        "We're running low out here. 20 Wood and 10 Fiber would keep the wagons rolling.",
        "Raiders keep jumping our wagons. Take out 6 of them out on the road and the route's safe again.",
        "Half our people are coughing. 3 Bandages and 2 Herbal Tea, if you can spare them.",
    };
    public static readonly string[] JobReward = { "10 gold, Wayfarers +15", "10 Fire Arrows, Wayfarers +20, Raiders -10", "25 gold, Wayfarers +25, permanent friends" };

    public bool JobReady(int i)
    {
        switch (i)
        {
            case 0: return G.Total(Res.Wood) >= 20 && G.Total(Res.Fiber) >= 10;
            case 1: return S.Stat("kill_Raider") - S.wayMark >= 6;
            case 2: return S.items[(int)Item.Bandage] >= 3 && S.items[(int)Item.HerbalTea] >= 2;
        }
        return false;
    }

    public string JobProgress(int i) => i == 1 ? $"{Mathf.Min(6, S.Stat("kill_Raider") - S.wayMark)}/6 raiders" : JobReady(i) ? "ready!" : "not yet";

    public void TurnInJob()
    {
        int i = S.wayStep;
        if (i >= JobTitles.Length || !JobReady(i)) return;
        switch (i)
        {
            case 0: G.Pay(Data.C(wood: 20, fiber: 10)); S.coins += 10; Add(15, 0); break;
            case 1: S.items[(int)Item.FireArrow] += 10; Add(20, -10); break;
            case 2: S.items[(int)Item.Bandage] -= 3; S.items[(int)Item.HerbalTea] -= 2; S.coins += 25; Add(25, 0); G.SetFlag("wayfarer_friend"); break;
        }
        S.wayStep++;
        S.wayMark = S.Stat("kill_Raider");
        S.AddStat("faction_jobs");
        Sfx.Play(Sfx.Quest, 0.6f);
        G.Toast($"Job done: {JobTitles[i]}!");
    }

    // the raider envoy: a demand each visit. Pay up (raiders like you more, Wayfarers less) or refuse.
    public static readonly string[] DemandText =
    {
        "Vex, from Brick's old crew. Brick's gone, we're not. 25 Scrap and we leave your fences alone.",
        "We're hungry. 3 Canned Food and 10 Bullets - call it neighbourly.",
        "Last offer, settler. 20 gold buys a real truce. Fewer visits, no gangs at your door.",
    };
    public string DemandCost => new[] { "25 Scrap", "3 Canned Food + 10 Bullets", "20 gold" }[Mathf.Min(S.raidStep, 2)];
    public bool CanPay()
    {
        switch (Mathf.Min(S.raidStep, 2))
        {
            case 0: return G.Total(Res.Scrap) >= 25;
            case 1: return S.items[(int)Item.CannedFood] >= 3 && S.items[(int)Item.Bullet] >= 10;
            default: return S.coins >= 20;
        }
    }

    public void AnswerEnvoy(bool pay)
    {
        if (pay)
        {
            if (!CanPay()) { G.Toast("You don't have that"); return; }
            switch (Mathf.Min(S.raidStep, 2))
            {
                case 0: G.Pay(Data.C(scrap: 25)); Add(-5, 15); break;
                case 1: S.items[(int)Item.CannedFood] -= 3; S.items[(int)Item.Bullet] -= 10; Add(-5, 15); break;
                default: S.coins -= 20; Add(-5, 25); break;
            }
            S.raidStep++;
            G.Toast(Truce ? "Vex nods. \"Truce it is.\" Raids will come less often, and no gangs." : "Vex pockets it and leaves.");
        }
        else
        {
            Add(5, -10);
            G.Toast(S.repRaid <= FeudAt ? "Vex spits. \"Then it's war.\" Raids will come every 3rd night!" : "Vex shrugs. \"Your funeral.\"");
        }
        S.envoyNight = S.nights;
        G.hud.win = HUD.Win.None;
    }

    // Wayfarer friends come and help when a raid hits
    public void OnRaidStart()
    {
        if (S.repScav < HelpAt) return;
        for (int i = 0; i < 2; i++)
        {
            var go = new GameObject("Wayfarer ally");
            go.transform.SetParent(G.world.Root);
            go.transform.position = World.BaseCenter + new Vector3(i == 0 ? -3f : 3f, 0, -6f);
            go.AddComponent<Ally>();
            allies.Add(go);
        }
        G.Toast("Two Wayfarers showed up to help defend the camp!");
    }

    public void OnRaidEnd()
    {
        foreach (var a in allies) if (a != null) Destroy(a);
        allies.Clear();
    }
    public int AllyCount { get { int n = 0; foreach (var a in allies) if (a != null) n++; return n; } }
}

// a Wayfarer who helps in a raid: stands their ground near camp and shoots raid enemies
public class Ally : MonoBehaviour
{
    Models.Rig rig;
    float cd;
    void Start()
    {
        rig = Models.Character(transform, Models.Skins[2], Art.Hex("#6A7A4A"), Models.Pants[1], Models.Hairs[0]);
        Art.P(PrimitiveType.Cube, rig.root, new Vector3(0, 0.72f, -0.27f), new Vector3(0.5f, 0.55f, 0.22f), Art.Hex("#8A6A3A")); // pack
        NewArt.Apply(rig.root, "Wayfarer", follow: rig.body);
    }

    void Update()
    {
        var g = GameManager.I;
        if (g == null || g.Blocked) return;
        cd -= Time.deltaTime;
        Enemy best = null; float bd = 14f;
        foreach (var e in Enemy.All) { if (!e.raid) continue; float d = Vector3.Distance(e.transform.position, transform.position); if (d < bd) { bd = d; best = e; } }
        if (best == null) return;
        Vector3 to = best.transform.position - transform.position; to.y = 0;
        if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
        if (cd > 0) return;
        cd = 1.3f;
        Projectile.Spawn(transform.position + Vector3.up * 1f + to.normalized * 0.6f, to.normalized, 26f, 10f, 16f, Art.Hex("#E8D8B0"));
    }
}
