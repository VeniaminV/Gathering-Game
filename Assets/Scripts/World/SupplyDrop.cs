using UnityEngine;

// supply drops (v0.20), like the airdrops in Last Day on Earth: one day in four a crate on a parachute comes down
// somewhere up the road. It's marked on your map and minimap, a few guards show up for it, and what's inside is worth the trip.
public class SupplyDrops : MonoBehaviour
{
    GameManager G => GameManager.I;
    public static bool Open => GameManager.I.S.nights >= 2 && GameManager.I.S.nights % 4 == 1;
    public static int NextIn => (5 - GameManager.I.S.nights % 4) % 4;
    public SupplyCrate Current { get; private set; }
    int builtFor = -1;
    float t;

    public Vector3? Where => Current != null && !Current.Looted ? Current.transform.position : (Vector3?)null;

    void Update()
    {
        if (G.player == null || G.Blocked) return;
        if ((t -= Time.deltaTime) > 0) return;
        t = 1f;
        G.PruneFlags();
        int n = G.S.nights;
        if (!Open)
        {
            if (Current != null) { Destroy(Current.gameObject); Current = null; }
            builtFor = -1;
            return;
        }
        if (builtFor == n) return;
        builtFor = n;
        if (G.HasFlag("drop_" + n)) return; // already looted today
        Current = Spawn(n);
        if (Current != null) G.Toast($"A supply drop is coming down in the {World.ZoneNames[World.ZoneAt(Current.transform.position.z)]}! It's marked on your map.");
    }

    SupplyCrate Spawn(int night)
    {
        var rng = new System.Random(night * 7349 + G.S.ngLoop);
        int maxZone = Mathf.Clamp(G.S.zonesUnlocked - 1, 0, World.ZoneCount - 1);
        int zone = maxZone == 0 ? 0 : 1 + rng.Next(maxZone); // up the road when it can be
        for (int i = 0; i < 40; i++)
        {
            float zMin = zone == 0 ? 36 : zone * World.ZoneLen + 8, zMax = (zone + 1) * World.ZoneLen - 6;
            var p = new Vector3(-World.HalfW + 4 + (float)rng.NextDouble() * (World.HalfW * 2 - 8), 0, zMin + (float)rng.NextDouble() * (zMax - zMin));
            if (World.InBase(p, 6f) || World.AreaAt(p) != null || World.InsideBuilding(p, 2f)) continue;
            if ((Obstacles.Resolve(p, 1.4f) - p).sqrMagnitude > 0.001f) continue;
            bool near = false;
            foreach (var nd in ResourceNode.All) if ((nd.transform.position - p).magnitude < nd.radius + 1.5f) { near = true; break; }
            if (near) continue;
            if (zone == 4 && Vector3.Distance(p, World.HeartCenter) < 16f) continue;
            bool site = false;
            foreach (var st in ExploreSite.All) if (Vector3.Distance(p, st.transform.position) < st.room + 3f) { site = true; break; }
            if (site) continue;
            bool guards = !G.HasFlag("dropg_" + night); // only once per drop, even if you reload the game that day
            G.SetFlag("dropg_" + night);
            return SupplyCrate.Make(p, night, zone, rng, guards);
        }
        return null;
    }
}

public class SupplyCrate : Interactable
{
    public int night, zone;
    public bool Looted => G.HasFlag("drop_" + night);
    Transform chute, smoke, box;
    float drop = 1f, puffT;

    public static SupplyCrate Make(Vector3 p, int night, int zone, System.Random rng, bool guards = true)
    {
        var t = Art.Node("Supply drop", GameManager.I.world.Root, p);
        var box = Art.Node("crate", t, Vector3.zero);
        Models.Crate(box, Art.Hex("#4A6B3A"));
        Art.P(PrimitiveType.Cube, box, new Vector3(0, 0.95f, 0), new Vector3(1.1f, 0.06f, 0.2f), Art.Hex("#E8432F"));               // red stripe
        NewArt.Apply(box, "SupplyDrop");
        var chute = Art.Node("chute", t, Vector3.zero);
        Art.P(PrimitiveType.Sphere, chute, new Vector3(0, 4.2f, 0), new Vector3(3.2f, 1.2f, 3.2f), Color.white);
        Art.P(PrimitiveType.Sphere, chute, new Vector3(0, 4.25f, 0), new Vector3(1.6f, 1.24f, 1.6f), Art.Hex("#E8432F"));
        for (int i = 0; i < 4; i++)
        {
            float a = (45 + i * 90) * Mathf.Deg2Rad;
            var line = Art.P(PrimitiveType.Cube, chute, new Vector3(Mathf.Sin(a) * 0.8f, 2.4f, Mathf.Cos(a) * 0.8f), new Vector3(0.02f, 3.2f, 0.02f), Art.Hex("#DDDDDD"));
            line.transform.localEulerAngles = new Vector3(Mathf.Cos(a) * -20f, 0, Mathf.Sin(a) * 20f);
        }
        var flare = Art.Node("flare", t, new Vector3(1.4f, 0, 0.6f));
        Art.P(PrimitiveType.Cylinder, flare, new Vector3(0, 0.15f, 0), new Vector3(0.08f, 0.15f, 0.08f), Art.Hex("#E8432F"), false, 2.5f);
        Art.PointLight(flare, new Vector3(0, 0.8f, 0), Art.Hex("#FF5A3C"), 9f, 2.2f);
        var c = t.gameObject.AddComponent<SupplyCrate>();
        c.night = night; c.zone = zone; c.chute = chute; c.smoke = flare; c.box = box; c.range = 2.4f;
        // a few guards turn up for it
        EnemyKind[] g = zone <= 0 ? new[] { EnemyKind.Wolf, EnemyKind.Wolf, EnemyKind.Wolf } : zone == 1 ? new[] { EnemyKind.Wolf, EnemyKind.Boar, EnemyKind.Wolf } : zone == 2 ? new[] { EnemyKind.Raider, EnemyKind.RaiderArcher, EnemyKind.Raider, EnemyKind.RaiderBrute }
            : zone == 3 ? new[] { EnemyKind.FrostWolf, EnemyKind.Raider, EnemyKind.FrostWolf, EnemyKind.RaiderArcher } : new[] { EnemyKind.Mutant, EnemyKind.Crawler, EnemyKind.RaiderBrute, EnemyKind.Crawler };
        for (int i = 0; i < g.Length && guards; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2;
            var ep = World.ClampToZone(p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (3f + (float)rng.NextDouble() * 3f), zone);
            Enemy.Spawn(g[i], Obstacles.Resolve(ep, 0.6f), zone, false);
        }
        return c;
    }

    string Id => "drop_" + night;
    public override bool Available => drop <= 0 && (!Looted || Chests.HasLoot(Id));
    public override string Prompt => "Open the supply drop";
    public override void Interact(Player p)
    {
        if (!Looted) Fill();
        if (Chests.HasLoot(Id)) G.hud.OpenChest(this, Id, "Supply drop");
    }

    void Fill()
    {
        G.SetFlag("drop_" + night);
        G.S.AddStat("drops");
        var c = Chests.Fresh(Id);
        Res[] pool = zone <= 1 ? new[] { Res.Wood, Res.Stone, Res.Scrap, Res.Iron } : zone == 2 ? new[] { Res.Scrap, Res.Copper, Res.Iron } : new[] { Res.Crystal, Res.Coal, Res.Gold, Res.Iron };
        for (int i = 0; i < 2; i++)
        {
            var r = pool[Random.Range(0, pool.Length)];
            Chests.Put(c, Chests.K(r), Mathf.RoundToInt((r == Res.Crystal || r == Res.Gold ? Random.Range(4, 8) : Random.Range(14, 24)) * G.LootMult));
        }
        Chests.Put(c, Chests.K(Item.Arrow), 15); Chests.Put(c, Chests.K(Item.Bullet), 15);
        Chests.Put(c, Chests.K(Item.Medkit), 1);
        if (Random.value < 0.5f) Chests.Put(c, Chests.K(Item.SpareParts), 2);
        Chests.Put(c, Chests.GoldKey, Random.Range(3, 7));
        if (Random.value < 0.3f) Chests.Put(c, Chests.K(new[] { Item.KeycardRed, Item.KeycardGreen, Item.KeycardBlue }[Random.Range(0, 3)]), 1);
        foreach (var part in Data.Parts) if (G.GivePart(part, 0.35f, transform.position)) break;
        G.collections.TryRelic(0.25f, transform.position);
        Sfx.Play(Sfx.Coin, 0.8f);
        Fx.Burst(transform.position + Vector3.up, Models.GoldC, 20, 4f);
    }

    void Update()
    {
        if (Looted && !Chests.HasLoot(Id) && G.hud.win != HUD.Win.Chest) { Destroy(gameObject, 0.1f); enabled = false; return; }
        if (G.Blocked || box == null || chute == null) return;
        float dt = Time.deltaTime;
        // floats down for a second, then the chute drops beside it
        if (drop > 0)
        {
            drop -= dt * 0.5f;
            box.localPosition = Vector3.up * drop * 6f;
            chute.localPosition = Vector3.up * drop * 6f;
            if (drop <= 0) { chute.localEulerAngles = new Vector3(0, 0, 80); chute.localPosition = new Vector3(2.2f, -3.6f, 0); Sfx.Play(Sfx.Build, 0.4f); }
        }
        // red flare smoke
        if ((puffT -= dt) <= 0 && smoke != null) { puffT = 0.35f; Fx.Burst(smoke.position + Vector3.up * 0.4f, new Color(1f, 0.45f, 0.35f), 2, 1.2f); }
    }
}
