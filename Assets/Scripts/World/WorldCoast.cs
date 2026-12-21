using System.Collections.Generic;
using UnityEngine;

// Act VI (v0.16): the Coast, past the Crystal Hollow - a ruined harbor town, a lighthouse, a shipwreck,
// a pier out to the Tide Warden - and the dungeons under it (several dark floors with keys and a guardian at the bottom).
public partial class World
{
    public const float CoastX = 1000f, DungeonX = 1300f;
    public static float CoastShore => 4 * ZoneLen + 66f; // where the sand meets the sea
    public static Vector3 CoastRoad => new Vector3(5f, 0, WorldEnd - 5f);
    public static Vector3 TidePlatform;

    void BuildCoast()
    {
        float W = 120, land = 62, x0 = CoastX, z0 = 4 * ZoneLen + 4, shore = z0 + land;
        float cx = x0 + W / 2;
        var a = new Area { id = "coast", name = "The Coast", zone = 4, cave = true, lit = true, x0 = x0, x1 = x0 + W, z0 = z0, z1 = shore + 36 };
        a.inside = new Vector3(cx, 0, z0 + 4f);
        a.outside = CoastRoad + new Vector3(0, 0, -2.5f);
        Areas.Add(a);
        TidePlatform = new Vector3(cx, 0, shore + 28f);

        // the way there: a signposted road at the very north end of the Hollow (open once the Heart is gone)
        var road = Art.Node("Coast Road", Root, CoastRoad);
        Models.Signpost(road, new Vector3(-2.2f, 0, 0), 0);
        Art.P(PrimitiveType.Cube, road, new Vector3(0, 0.03f, 1.5f), new Vector3(3.2f, 0.04f, 4f), Art.Hex("#8C7A5A"));
        road.gameObject.AddComponent<CoastRoad>().range = 3f;
        spots["coastroad"] = CoastRoad;

        // ground: dunes, then sand, then the sea
        // v0.44 playtest (blue and sand stripes flickering, "the screen is lagging"): the sea, the land around it and the beach
        // all had their tops at the same height and fought over every pixel. Now: surroundings < sea < ground < beach.
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.6f, z0 + land / 2), new Vector3(W + 160, 1, land + 120), Art.Hex("#B8A878")).name = "Coast surroundings";
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.48f, z0 + land / 2), new Vector3(W, 1, land), Art.Hex("#CDBB8A"), true).name = "Ground The Coast";
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, 0.025f, shore - 9), new Vector3(W, 0.02f, 18), Art.Hex("#E6D5A4"));              // beach
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.14f, shore + 40), new Vector3(W + 200, 0.2f, 80), Art.Hex("#3F7FB0")).name = "Sea"; // top -0.04
        CoastDressing(x0, W, z0, shore, cx);
        Wall(new Vector3(x0 - 0.5f, 2, z0 + land / 2), new Vector3(1, 4, land + 2));
        Wall(new Vector3(x0 + W + 0.5f, 2, z0 + land / 2), new Vector3(1, 4, land + 2));
        Wall(new Vector3(cx, 2, z0 - 0.5f), new Vector3(W + 2, 4, 1));
        // the shoreline, open where the pier starts; the pier and the platform at its end
        Wall(new Vector3((x0 + cx - 2) / 2, 2, shore + 0.5f), new Vector3(cx - 2 - x0, 4, 1));
        Wall(new Vector3((cx + 2 + x0 + W) / 2, 2, shore + 0.5f), new Vector3(x0 + W - cx - 2, 4, 1));
        Wall(new Vector3(cx - 2f, 2, shore + 11), new Vector3(1, 4, 22));
        Wall(new Vector3(cx + 2f, 2, shore + 11), new Vector3(1, 4, 22));
        Wall(new Vector3(cx - 7.5f, 2, shore + 28), new Vector3(1, 4, 13));
        Wall(new Vector3(cx + 7.5f, 2, shore + 28), new Vector3(1, 4, 13));
        Wall(new Vector3(cx, 2, shore + 34.5f), new Vector3(16, 4, 1));
        Wall(new Vector3(cx - 4.8f, 2, shore + 21.5f), new Vector3(5.6f, 4, 1));
        Wall(new Vector3(cx + 4.8f, 2, shore + 21.5f), new Vector3(5.6f, 4, 1));
        int pierMark = Root.childCount;
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, 0.1f, shore + 11), new Vector3(3.6f, 0.2f, 22.4f), Models.Wood, true);
        for (float z = shore + 1; z < shore + 22; z += 1.1f) Art.P(PrimitiveType.Cube, Root, new Vector3(cx, 0.21f, z), new Vector3(3.6f, 0.02f, 0.06f), Models.DarkWood);
        for (float z = shore + 3; z < shore + 22; z += 4f) for (int s = -1; s <= 1; s += 2) Art.P(PrimitiveType.Cylinder, Root, new Vector3(cx + s * 1.9f, 0.4f, z), new Vector3(0.22f, 0.5f, 0.22f), Models.DarkWood);
        if (NewArt.Has("Pier"))
        {
            var pier = Art.Node("Pier", Root, Vector3.zero);
            var kids = new List<Transform>();
            for (int i = pierMark; i < Root.childCount; i++) if (Root.GetChild(i) != pier) kids.Add(Root.GetChild(i));
            foreach (var k in kids) k.SetParent(pier, true);
            var deck = NewArt.Shown(pier);
            for (int i = 0; i < 5; i++) NewArt.Box(pier, "Pier", new Vector3(cx, -1.05f, shore + 0.2f + i * 4.48f + 2.24f), new Vector3(3.8f, 1.4f, 4.5f), 0, NewArt.Fit.Stretch); // v0.41: full height (the low-poly section's deck sits 1.3 m up its posts; it was squashed to half)
            NewArt.Hide(deck);
        }
        // dunes behind the beach, outside the walls
        for (int i = 0; i < 10; i++)
        {
            var dp = new Vector3(i < 5 ? x0 - 7f : x0 + W + 7f, 0, z0 + 6 + (i % 5) * 12f); // v0.44: the last ones stood out in the sea
            NewArt.Box(Root, "HillCoast", dp, new Vector3(11f, 2f, 11f), i * 71f, NewArt.Fit.Longest);
        }
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, 0.1f, shore + 28), new Vector3(14, 0.2f, 13), Art.Hex("#7E776E"), true);          // the old concrete jetty
        JettyDressing(new Vector3(cx, 0.2f, shore + 28));
        for (int i = 0; i < 4; i++) Art.P(PrimitiveType.Cylinder, Root, new Vector3(cx + (i < 2 ? -6 : 6), 0.5f, shore + (i % 2 == 0 ? 23 : 33)), new Vector3(0.4f, 0.4f, 0.4f), Art.Hex("#3D3D3D")); // bollards

        var local = new List<Vector3> { new Vector3(cx, z0 + 4, 6f) };
        // v0.40: the harbor's streets: the road from the way in up to the pier, Harbor Street between the two rows
        // of houses, and dirt lanes from its ends to the lighthouse and the wreck. Nothing random lands on them.
        CoastLanes.Clear();
        Color sandRoad = Art.Hex("#A8916A");
        void CLane(float ax0, float ax1, float az0, float az1, string name)
        {
            Art.P(PrimitiveType.Cube, Root, new Vector3((ax0 + ax1) / 2, 0.034f, (az0 + az1) / 2), new Vector3(ax1 - ax0, 0.02f, az1 - az0), sandRoad).name = name; // v0.46: above the beach (same height before: flicker)
            CoastLanes.Add(new Box { x0 = ax0, x1 = ax1, z0 = az0, z1 = az1 });
        }
        CLane(cx - 2f, cx + 2f, z0 + 1f, shore - 1f, "Harbor road");
        CLane(x0 + 22f, x0 + 101f, z0 + 23.5f, z0 + 28.5f, "Harbor Street");
        CLane(x0 + 98.5f, x0 + 101.5f, z0 + 28.5f, z0 + 47f, "Lighthouse lane");
        CLane(x0 + 101.5f, x0 + 108.5f, z0 + 44f, z0 + 47f, "Lighthouse lane end");
        CLane(x0 + 20.5f, x0 + 23.5f, z0 + 28.5f, z0 + 48.5f, "Wreck lane");
        bool OnLane(Vector3 p, float r)
        {
            foreach (var b in CoastLanes) if (p.x > b.x0 - r - 0.4f && p.x < b.x1 + r + 0.4f && p.z > b.z0 - r - 0.4f && p.z < b.z1 + r + 0.4f) return true;
            return false;
        }
        bool Spot(float r, out Vector3 p)
        {
            for (int i = 0; i < 80; i++)
            {
                p = new Vector3(R(x0 + 2 + r, x0 + W - 2 - r), 0, R(z0 + 2 + r, shore - 2 - r));
                bool ok = !OnLane(p, r);
                foreach (var q in local) if ((q.x - p.x) * (q.x - p.x) + (q.y - p.z) * (q.y - p.z) < (q.z + r + 0.8f) * (q.z + r + 0.8f)) { ok = false; break; }
                if (!ok) continue;
                local.Add(new Vector3(p.x, p.z, r));
                return true;
            }
            p = Vector3.zero;
            return false;
        }
        void Hold(Vector3 c, float r) => local.Add(new Vector3(c.x, c.z, r));
        void Box(Vector3 p, Vector3 size, Color c)
        {
            Art.P(PrimitiveType.Cube, Root, p + Vector3.up * size.y / 2, size, c, true);
            Obstacles.Add(Art.Node("solid", Root, p), Vector3.zero, size.x / 2, size.z / 2);
        }
        void N(int n, Res res, int amt, float r, System.Func<Transform, Transform> model, float scale = 1f)
        {
            for (int i = 0; i < n; i++) if (Spot(r, out var p)) NodeAt(4, res, amt, r, p, model, false, scale);
        }
        Hold(new Vector3(cx, 0, shore - 3), 3f); // the way onto the pier

        // the way back
        var back = Art.Node("Back to the Hollow", Root, new Vector3(cx - 4f, 0, z0 + 2.5f));
        Models.Signpost(back, Vector3.zero, 180);
        var bd = back.gameObject.AddComponent<CaveDoor>();
        bd.area = a; bd.enter = false; bd.range = 2.8f; bd.label = "Take the road back to the Hollow";

        // the lighthouse on its rocks (north-east), with a cellar door
        var lh = new Vector3(x0 + W - 13, 0, shore - 9);
        Hold(lh, 6.5f);
        Art.P(PrimitiveType.Sphere, Root, lh + Vector3.down * 0.6f, new Vector3(10, 3, 9), Art.Hex("#8C8A84"), true);
        var tower = Art.Node("Lighthouse", Root, lh + Vector3.up * 0.8f);
        for (int i = 0; i < 6; i++) Art.P(PrimitiveType.Cylinder, tower, new Vector3(0, 1.1f + i * 2.2f, 0), new Vector3(2.8f - i * 0.18f, 1.1f, 2.8f - i * 0.18f), i % 2 == 0 ? Color.white : Art.Hex("#C0392B"), i == 0);
        Art.P(PrimitiveType.Cylinder, tower, new Vector3(0, 13.6f, 0), new Vector3(2.2f, 0.9f, 2.2f), Art.Hex("#FFF2B0"), false, 2.2f);
        Art.P(PrimitiveType.Cylinder, tower, new Vector3(0, 14.8f, 0), new Vector3(2.4f, 0.3f, 2.4f), Art.Hex("#3D3D3D"));
        NewArt.Apply(tower, "Lighthouse");
        // v0.44 playtest ("the light from the lighthouse makes flashes"): softer, and always lit per pixel so it can't blink
        Art.PointLight(tower, new Vector3(0, 13.6f, 0), Art.Hex("#FFE7A0"), 22, 1.4f).renderMode = LightRenderMode.ForcePixel;
        Obstacles.Add(Art.Node("solid", Root, lh), Vector3.zero, 1.4f, 1.4f);
        var cellar = Art.Node("Lighthouse cellar", Root, lh + new Vector3(0, 0, -3.2f));
        Art.P(PrimitiveType.Cube, cellar, new Vector3(0, 0.08f, 0), new Vector3(1.6f, 0.16f, 1.2f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, cellar, new Vector3(0, 0.18f, 0), new Vector3(1.2f, 0.04f, 0.8f), Art.Hex("#5A4636"));

        // the shipwreck on the beach (north-west), with the captain's log inside
        var sw = new Vector3(x0 + 16, 0, shore - 7);
        Hold(sw, 7f);
        var hull = Art.Node("Shipwreck", Root, sw);
        hull.localEulerAngles = new Vector3(0, 25, 12);
        Art.P(PrimitiveType.Cube, hull, new Vector3(0, 1.2f, 0), new Vector3(4.4f, 2.4f, 11f), Art.Hex("#4F6B7A"), true);
        Art.P(PrimitiveType.Cube, hull, new Vector3(0, 2.45f, 0), new Vector3(4.6f, 0.15f, 11.2f), Art.Hex("#B5533C"));
        Art.P(PrimitiveType.Cube, hull, new Vector3(0, 3.6f, -1.5f), new Vector3(2.6f, 2.2f, 3f), Color.white);
        Art.P(PrimitiveType.Cube, hull, new Vector3(0, 6.5f, 2f), new Vector3(0.25f, 6f, 0.25f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, hull, new Vector3(-2.25f, 1.8f, 2f), new Vector3(0.05f, 0.5f, 3.2f), Color.white); // painted name
        NewArt.Apply(hull, "ShipWreck", NewArt.Fit.Longest);
        Obstacles.Add(Art.Node("solid", Root, sw), Vector3.zero, 3f, 5.5f);
        Note("note_ship", "Captain's log, R/V Albatross", sw + new Vector3(4.2f, 0, -3f),
            "Day 41. The fragment we tracked came down in the bay, not on land like the first.\n" +
            "It doesn't glow. It sleeps. Dr. Ilse's readings say it's twin to the one inland.\n" +
            "We sealed our samples in the lab under the harbor and sank the boat to hide them.\n" +
            "If the inland crystal ever dies, the twin will wake. God help whoever is here then.");

        // the harbor town: two rows of shut-up houses facing each other across Harbor Street (v0.40: the south
        // row used to face away, so the north row looked at its back yards), boats pulled up on the sand, nets and crates
        Color[] walls = { Art.Hex("#E6D3B3"), Art.Hex("#C8DDE6"), Art.Hex("#E6C8C8"), Art.Hex("#F2E8D5") };
        for (int i = 0; i < 6; i++)
        {
            var hp = new Vector3(x0 + 30 + (i % 3) * 22, 0, z0 + 18 + (i / 3) * 16);
            Hold(hp, 5f);
            int hm = Root.childCount;
            Box(hp, new Vector3(7, 3.2f, 5.5f), walls[i % 4]);
            Art.P(PrimitiveType.Cube, Root, hp + new Vector3(0, 3.7f, 0), new Vector3(7.4f, 1f, 6f), i % 2 == 0 ? Art.Hex("#4A5A7A") : Art.Hex("#8E4B3A"));
            Art.P(PrimitiveType.Cube, Root, hp + new Vector3(0, 1f, 2.78f), new Vector3(1f, 2f, 0.06f), Models.DarkWood); // v0.41: door on +z, the models' front
            var house = Art.Node("Harbor house " + i, Root, hp);
            var hk = new List<Transform>();
            for (int k = hm; k < Root.childCount; k++) if (Root.GetChild(k) != house) hk.Add(Root.GetChild(k));
            foreach (var k in hk) k.SetParent(house, true);
            house.localEulerAngles = new Vector3(0, i / 3 == 0 ? 0 : 180, 0); // door (+z, as on the models) onto Harbor Street
            NewArt.Apply(house, i == 4 ? "NetShed" : "HarborHouse", NewArt.Fit.Longest);
        }
        var hatch = new Vector3(cx + 8, 0, z0 + 28);
        Hold(hatch, 2f);
        Art.P(PrimitiveType.Cylinder, Root, hatch + Vector3.up * 0.1f, new Vector3(1.6f, 0.1f, 1.6f), Art.Hex("#8C99A6"));
        Art.P(PrimitiveType.Cylinder, Root, hatch + Vector3.up * 0.2f, new Vector3(1.1f, 0.03f, 1.1f), Art.Hex("#3D3D3D"));
        for (int b = 0; b < 4; b++)
            if (Spot(3.2f, out var bp))
            {
                // v0.44 playtest ("the boats look like toy boats"): a real fishing boat is ~6 m long (they were 3.4 m)
                var boat = Art.Node("Boat", Root, bp);
                boat.localEulerAngles = new Vector3(0, R(0, 360), R(-8, 8));
                Art.P(PrimitiveType.Cube, boat, new Vector3(0, 0.6f, 0), new Vector3(2.4f, 1.2f, 6f), new[] { Art.Hex("#C0504D"), Art.Hex("#4F81BD"), Art.Hex("#F2E8D5") }[b % 3], true);
                Art.P(PrimitiveType.Cube, boat, new Vector3(0, 1.22f, 0), new Vector3(2.1f, 0.06f, 5.6f), Models.Wood);
                var bmod = NewArt.Apply(boat, "FishingBoat", NewArt.Fit.Longest, align: true);
                NewArt.Floor(boat, bmod, -0.12f); // v0.41: centred on the blocks' height (as hand-held things are) the hull sat half a metre in the sand
            }
        for (int n = 0; n < 5; n++) if (Spot(0.8f, out var np)) { Models.Crate(Art.Node("crate", Root, np), Art.Hex("#B08050"), true); Art.P(PrimitiveType.Cube, Root, np + new Vector3(0.7f, 0.05f, 0.3f), new Vector3(1f, 0.05f, 0.8f), Art.Hex("#6B8E7A")); }
        var fish = Art.Node("Pier fishing", Root, new Vector3(cx + 1.2f, 0.2f, shore + 8));
        fish.gameObject.AddComponent<FishingSpot>().range = 2.2f;

        N(6, Res.Wood, 6, 0.8f, t => Models.RoundTree(t), 1.1f);
        N(6, Res.Stone, 7, 0.9f, t => Models.Rock(t));
        N(6, Res.Scrap, 7, 0.9f, t => Models.ScrapPile(t));
        N(4, Res.Fiber, 6, 0.5f, t => Models.FiberBush(t));
        N(3, Res.Copper, 8, 0.9f, t => Models.OreRock(t, Res.Copper));
        N(2, Res.Iron, 8, 0.9f, t => Models.OreRock(t, Res.Iron));
        N(1, Res.Gold, 6, 0.9f, t => Models.OreRock(t, Res.Gold));
        for (int c = 0; c < 2; c++) if (Spot(1f, out var crp)) { CrystalNode(crp, 4); var cn = ResourceNode.All[ResourceNode.All.Count - 1]; cn.maxAmount = cn.amount = 4; }
        for (int i = 0; i < 6; i++) { a.pop.Add(EnemyKind.Crab); if (Spot(0.8f, out var ep)) Enemy.Spawn(EnemyKind.Crab, ep, 4, false); }
        for (int i = 0; i < 3; i++) { a.pop.Add(EnemyKind.SeaMutant); if (Spot(0.8f, out var ep)) Enemy.Spawn(EnemyKind.SeaMutant, ep, 4, false); }
        for (int c = 0; c < 2; c++)
            if (Spot(1f, out var cp))
            {
                var t = Art.Node("Cache", Root, cp);
                Models.Crate(t, Art.Hex("#4F6B7A"));
                var k = t.gameObject.AddComponent<Cache>();
                k.id = "coast_cache" + c; k.label = c == 0 ? "fisherman's chest" : "harbor locker"; k.main = c == 0 ? Res.Copper : Res.Scrap; k.lid = t.GetChild(2);
            }
        AddSurvivor("marisol", "Marisol", lh + new Vector3(-3.5f, 0, -4f), false, null, 1, 3, 4, 0,
            new[] { "A visitor! By land, of all things. I'm Marisol - I keep the light.", "I'll come help your camp, but I can't leave hungry. Bring me 2 Grilled Fish." },
            "Bring 2 Grilled Fish", () => G.S.items[(int)Item.GrilledFish] >= 2, () => G.S.items[(int)Item.GrilledFish] -= 2);

        // dungeons under the Coast
        var lhEntry = BuildDungeon("lighthouse", "Lighthouse Cellar", 3, Art.Hex("#5E5A55"), Art.Hex("#7E776E"), new[] { EnemyKind.Crab, EnemyKind.SeaMutant, EnemyKind.CaveBat }, 0, cellar.position + new Vector3(0, 0, -1.6f));
        Stairs(cellar, lhEntry, "Climb down into the lighthouse cellar", null, null);
        var labEntry = BuildDungeon("lab", "Flooded Lab", 3, Art.Hex("#2E5A5E"), Art.Hex("#5A8A8E"), new[] { EnemyKind.SeaMutant, EnemyKind.Crawler, EnemyKind.SeaMutant }, 1, hatch + new Vector3(0, 0, -1.6f), 4, EnemyKind.DrownedSentinel, Item.KeycardBlue);
        Stairs(Art.Node("Lab hatch", Root, hatch), labEntry, "Climb down the hatch", "dboss_lighthouse", "The hatch is rusted shut. Maybe there's a way to open it from below the lighthouse...");
        spots["lighthouse"] = cellar.position; spots["labhatch"] = hatch; spots["tide"] = TidePlatform;
    }

    public static readonly List<Box> CoastLanes = new List<Box>();

    static StairsDoor Stairs(Transform at, Vector3 target, string label, string needFlag, string lockedText)
    {
        var d = at.gameObject.AddComponent<StairsDoor>();
        d.target = target; d.label = label; d.needFlag = needFlag; d.lockedText = lockedText; d.range = 2.4f;
        return d;
    }

    // ---------------------------------------------------------------------------------------------
    // dungeon levels (Last Day on Earth style bunkers): a dark 3x3 grid of rooms with a winding way through,
    // a key for the stairs down, supply crates, and a vault room behind a keycard door. Crates refill and the
    // vaults lock again every few nights; enemies come back while you're away.
    public class Level { public Area a; public Vector3 entry; public int far, keyRoom = -1; public System.Func<int, Vector3> room, jit; public Transform root; }
    const float Cell = 12f; const int GridN = 3;

    Level BuildLevel(Transform root, Area a, System.Random dr, Color floorC, Color wallC, Item keycard, string vaultId, int zone, float loot)
    {
        float x0 = a.x0, z0 = a.z0, W = Cell * GridN;
        float RR(float lo, float hi) => lo + (float)dr.NextDouble() * (hi - lo);
        GameObject P(PrimitiveType t, Vector3 pos, Vector3 sc, Color c, bool col = false, float glow = 0) => Art.P(t, root, pos, sc, c, col, glow);
        P(PrimitiveType.Cube, new Vector3(x0 + W / 2, -0.5f, z0 + W / 2), new Vector3(W + 30, 1, W + 30), new Color(0.02f, 0.02f, 0.025f));
        P(PrimitiveType.Cube, new Vector3(x0 + W / 2, -0.48f, z0 + W / 2), new Vector3(W, 1, W), floorC, true).name = "Dungeon floor " + a.id;
        void InvisibleWall(Vector3 pos, Vector3 size) { var w = new GameObject("InvisibleWall"); w.transform.SetParent(root); w.transform.position = pos; w.AddComponent<BoxCollider>().size = size; }
        InvisibleWall(new Vector3(x0 - 0.5f, 2, z0 + W / 2), new Vector3(1, 4, W + 2));
        InvisibleWall(new Vector3(x0 + W + 0.5f, 2, z0 + W / 2), new Vector3(1, 4, W + 2));
        InvisibleWall(new Vector3(x0 + W / 2, 2, z0 - 0.5f), new Vector3(W + 2, 4, 1));
        // the vault: a small room off the north wall of one of the top rooms, behind a keycard door
        bool hasVault = keycard != Item.None;
        float ax = x0 + (dr.Next(GridN) + 0.5f) * Cell, az = z0 + W;
        if (hasVault)
        {
            a.z1 = Mathf.Max(a.z1, az + 9f);
            InvisibleWall(new Vector3((x0 + ax - 4) / 2, 2, az + 0.5f), new Vector3(ax - 4 - x0 + 1, 4, 1));
            InvisibleWall(new Vector3((ax + 4 + x0 + W) / 2, 2, az + 0.5f), new Vector3(x0 + W - ax - 4 + 1, 4, 1));
            InvisibleWall(new Vector3(ax - 4.5f, 2, az + 4), new Vector3(1, 4, 9));
            InvisibleWall(new Vector3(ax + 4.5f, 2, az + 4), new Vector3(1, 4, 9));
            InvisibleWall(new Vector3(ax, 2, az + 8.5f), new Vector3(10, 4, 1));
            P(PrimitiveType.Cube, new Vector3(ax, -0.48f, az + 4), new Vector3(8, 1, 8), floorC * 0.85f, true);
        }
        else InvisibleWall(new Vector3(x0 + W / 2, 2, z0 + W + 0.5f), new Vector3(W + 2, 4, 1));
        void WallBox(Vector3 c, float sx, float sz)
        {
            P(PrimitiveType.Cube, c + Vector3.up * 1.4f, new Vector3(sx, 2.8f, sz), wallC, true);
            Obstacles.Add(Art.Node("dwall", root, c), Vector3.zero, sx / 2, sz / 2);
        }
        WallBox(new Vector3(x0 + W / 2, 0, z0 - 0.3f), W + 1, 0.6f);
        if (hasVault)
        {
            WallBox(new Vector3((x0 - 0.5f + ax - 1.6f) / 2, 0, az + 0.3f), ax - 1.6f - x0 + 0.5f, 0.6f);
            WallBox(new Vector3((ax + 1.6f + x0 + W + 0.5f) / 2, 0, az + 0.3f), x0 + W + 0.5f - ax - 1.6f, 0.6f);
            WallBox(new Vector3(ax - 4.3f, 0, az + 4.3f), 0.6f, 8f);
            WallBox(new Vector3(ax + 4.3f, 0, az + 4.3f), 0.6f, 8f);
            WallBox(new Vector3(ax, 0, az + 8.3f), 9.2f, 0.6f);
        }
        else WallBox(new Vector3(x0 + W / 2, 0, z0 + W + 0.3f), W + 1, 0.6f);
        WallBox(new Vector3(x0 - 0.3f, 0, z0 + W / 2), 0.6f, W);
        WallBox(new Vector3(x0 + W + 0.3f, 0, z0 + W / 2), 0.6f, W);

        // maze: a random spanning tree over the rooms
        int N = GridN;
        var open = new HashSet<int>();
        var seen = new bool[N * N];
        var stack = new Stack<int>();
        stack.Push(0); seen[0] = true;
        while (stack.Count > 0)
        {
            int cur = stack.Peek(), r = cur / N, c = cur % N;
            var nb = new List<int>();
            if (r > 0 && !seen[cur - N]) nb.Add(cur - N);
            if (r < N - 1 && !seen[cur + N]) nb.Add(cur + N);
            if (c > 0 && !seen[cur - 1]) nb.Add(cur - 1);
            if (c < N - 1 && !seen[cur + 1]) nb.Add(cur + 1);
            if (nb.Count == 0) { stack.Pop(); continue; }
            int nx = nb[dr.Next(nb.Count)];
            open.Add(Mathf.Min(cur, nx) * 16 + Mathf.Max(cur, nx));
            seen[nx] = true; stack.Push(nx);
        }
        bool Linked(int x, int y) => open.Contains(Mathf.Min(x, y) * 16 + Mathf.Max(x, y));
        IEnumerable<int> Nbrs(int cur)
        {
            if (cur / N > 0) yield return cur - N;
            if (cur / N < N - 1) yield return cur + N;
            if (cur % N > 0) yield return cur - 1;
            if (cur % N < N - 1) yield return cur + 1;
        }
        var dist = new int[N * N];
        for (int i = 0; i < dist.Length; i++) dist[i] = -1;
        var q = new Queue<int>(); q.Enqueue(0); dist[0] = 0;
        while (q.Count > 0) { int cur = q.Dequeue(); foreach (int nx in Nbrs(cur)) if (dist[nx] < 0 && Linked(cur, nx)) { dist[nx] = dist[cur] + 1; q.Enqueue(nx); } }
        int far = 0; for (int i = 0; i < dist.Length; i++) if (dist[i] > dist[far]) far = i;
        for (int r = 0; r < N; r++)
            for (int c = 0; c < N; c++)
            {
                int cur = r * N + c;
                Vector3 cc = new Vector3(x0 + (c + 0.5f) * Cell, 0, z0 + (r + 0.5f) * Cell);
                if (c < N - 1)
                {
                    var wc = cc + new Vector3(Cell / 2, 0, 0);
                    if (Linked(cur, cur + 1)) { WallBox(wc + new Vector3(0, 0, -3.75f), 0.6f, 4.5f); WallBox(wc + new Vector3(0, 0, 3.75f), 0.6f, 4.5f); }
                    else WallBox(wc, 0.6f, Cell);
                }
                if (r < N - 1)
                {
                    var wc = cc + new Vector3(0, 0, Cell / 2);
                    if (Linked(cur, cur + N)) { WallBox(wc + new Vector3(-3.75f, 0, 0), 4.5f, 0.6f); WallBox(wc + new Vector3(3.75f, 0, 0), 4.5f, 0.6f); }
                    else WallBox(wc, Cell, 0.6f);
                }
            }
        Vector3 Room(int i) => new Vector3(x0 + (i % N + 0.5f) * Cell, 0, z0 + (i / N + 0.5f) * Cell);
        Vector3 Jit(int i) => Room(i) + new Vector3(RR(-3.5f, 3.5f), 0, RR(-3.5f, 3.5f));
        for (int i = 0; i < N * N; i += 2) Art.PointLight(root, Room(i) + new Vector3(0, 2.4f, 0), floorC * 1.8f + new Color(0.2f, 0.2f, 0.15f), 8, 0.7f);
        // v0.34: things on the walls and in the corners, so the rooms aren't bare boxes
        for (int i = 0; i < N * N; i++)
        {
            var rc = Room(i);
            var keep = i == 0 ? new[] { rc + new Vector3(-4.6f, 0, -4.6f), rc + new Vector3(-3f, 0, -3f) }
                : i == far ? new[] { rc, rc + new Vector3(3.5f, 0, 3.5f), rc + new Vector3(-3.5f, 0, 3.5f) } : null;
            RoomDecor.Dress(root, rc, Cell / 2, wallC, RoomDecor.Seed(vaultId + a.id) + i * 7919, false, true, keep);
            RoomDecor.Furnish(root, rc, Cell / 2, RoomDecor.Seed(vaultId + a.id) + i * 104729, keep);
        }
        if (hasVault) RoomDecor.Dress(root, new Vector3(ax, 0, az + 4.3f), 4f, wallC, RoomDecor.Seed(vaultId) ^ 0x5A17, true,
            new Vector3(ax - 2f, 0, az + 5f), new Vector3(ax + 2f, 0, az + 5f), new Vector3(ax, 0, az));

        var lv = new Level { a = a, far = far, room = Room, jit = Jit, root = root, entry = Room(0) + new Vector3(-3f, 0, -3f) };
        a.inside = lv.entry; a.keycard = keycard;
        // crates
        for (int i = 1; i < N * N; i++)
        {
            if (i == far) continue;
            if (dr.Next(3) == 0) Crate(Jit(i), $"{a.id}_{i}", "old supply crate", dr.Next(2) == 0 ? Res.Scrap : Res.Copper, loot, keycard, 0.3f, Art.Hex("#6A5A45"), root);
            if (dr.Next(2) == 0) P(PrimitiveType.Cylinder, Jit(i) + Vector3.up * 0.4f, new Vector3(0.6f, 0.4f, 0.6f), Art.Hex("#6B5A3A"), true);
        }
        // the vault door and what's behind it
        if (hasVault)
        {
            var door = Art.Node("Vault door", root, new Vector3(ax, 0, az + 0.3f));
            var gate = Art.Node("gate", door, Vector3.zero);
            var bar = Art.P(PrimitiveType.Cube, gate, Vector3.up * 1.3f, new Vector3(3.2f, 2.6f, 0.5f), Art.Hex("#5A6470"), true);
            var light = Art.P(PrimitiveType.Cube, bar.transform, new Vector3(0, 0.15f, -0.52f), new Vector3(0.25f, 0.18f, 0.25f), KeycardColor(keycard), false, 1.6f);
            Obstacles.Add(bar.transform, Vector3.zero, 1.6f, 0.25f);
            if (NewArt.Apply(gate, "VaultDoor", NewArt.Fit.Stretch) != null) light.GetComponent<Renderer>().enabled = true; // the card reader's color stays
            var kd = door.gameObject.AddComponent<KeycardDoor>(); kd.card = keycard; kd.flagBase = "vault_" + vaultId; kd.barrier = gate.gameObject; kd.range = 2.6f;
            if (gate.Find("model VaultDoor") != null) kd.blocker = bar; // v0.34: with the model, the door slides open (only the wall behind it goes away)
            Art.PointLight(door, new Vector3(0, 2.4f, -1f), KeycardColor(keycard), 5, 1.2f);
            for (int k = 0; k < 2; k++) Crate(new Vector3(ax + (k == 0 ? -2f : 2f), 0, az + 5f), $"{a.id}_vault{k}", "vault locker", k == 0 ? Res.Gold : Res.Crystal, loot * 2f, Item.None, 0, Art.Hex("#8C99A6"), root);
        }
        return lv;
    }

    public static Color KeycardColor(Item k) => k == Item.KeycardRed ? Art.Hex("#E8432F") : k == Item.KeycardGreen ? Art.Hex("#6FD957") : Art.Hex("#4FA8FF");

    void Crate(Vector3 p, string id, string label, Res main, float loot, Item bonus, float chance, Color c, Transform parent = null)
    {
        var t = Art.Node("Cache", parent ?? Root, p);
        Models.Crate(t, c);
        var k = t.gameObject.AddComponent<Cache>(); k.id = id; k.label = label; k.main = main; k.lid = t.GetChild(2);
        k.lootMult = loot; k.bonus = bonus; k.bonusChance = chance;
    }

    // a fixed dungeon: a few levels down, the key for the stairs on each, a guardian and its hoard at the bottom
    Vector3 BuildDungeon(string id, string name, int floors, Color floorC, Color wallC, EnemyKind[] mobs, int index, Vector3 exitTo,
        int zone = 4, EnemyKind guardian = EnemyKind.DrownedSentinel, Item keycard = Item.KeycardRed)
    {
        var dr = new System.Random(id.GetHashCode() & 0xffff);
        Vector3 prevExit = exitTo, firstEntry = Vector3.zero;
        StairsDoor prevDown = null;
        for (int f = 0; f < floors; f++)
        {
            float x0 = DungeonX + index * 220 + f * 60, z0 = zone * ZoneLen + 10;
            var a = new Area { id = $"dun_{id}_{f}", name = f == 0 ? name : $"{name} - level {f + 1}", zone = zone, cave = true, x0 = x0, x1 = x0 + Cell * GridN, z0 = z0, z1 = z0 + Cell * GridN };
            Areas.Add(a);
            var lv = BuildLevel(Root, a, dr, floorC, wallC, keycard, $"{id}_{f}", zone, 1f + f * 0.25f);
            a.outside = f == 0 ? exitTo : prevExit;
            if (f == 0) firstEntry = lv.entry;
            if (prevDown != null) prevDown.target = lv.entry;
            var up = Art.Node("Stairs up", Root, lv.room(0) + new Vector3(-4.6f, 0, -4.6f));
            Art.P(PrimitiveType.Cube, up, new Vector3(0, 0.25f, 0), new Vector3(1.6f, 0.5f, 1.6f), wallC);
            Art.P(PrimitiveType.Cube, up, new Vector3(0, 0.55f, 0.3f), new Vector3(1.6f, 0.1f, 1f), Art.Hex("#FFF2B0"), false, 0.8f);
            Stairs(up, f == 0 ? exitTo : prevExit, f == 0 ? "Climb back up" : "Go back up a level", null, null);
            Art.PointLight(up, new Vector3(0, 2f, 0), Art.Hex("#FFE0A0"), 7, 1.2f);
            int keyRoom = -1;
            if (f < floors - 1) { do keyRoom = 1 + dr.Next(GridN * GridN - 1); while (keyRoom == lv.far); }
            for (int i = 1; i < GridN * GridN; i++)
            {
                if (i == lv.far) continue;
                int n = dr.Next(3);
                for (int m = 0; m < n; m++) { var k = mobs[dr.Next(mobs.Length)]; a.pop.Add(k); Enemy.Spawn(k, lv.jit(i), zone, false); }
                if (i == keyRoom && !G.HasFlag($"dkey_{id}_{f}")) KeyAt(Root, lv.jit(i), $"dkey_{id}_{f}");
            }
            if (f < floors - 1)
            {
                prevDown = StairsDown(Root, lv.room(lv.far), wallC, $"dkey_{id}_{f}");
                prevExit = lv.room(lv.far) + new Vector3(0, 0, -2.2f);
            }
            else
            {
                var gRoom = lv.room(lv.far);
                void SpawnGuardian()
                {
                    var boss = Enemy.Spawn(guardian, gRoom, zone, false);
                    boss.bossFlag = "dboss_" + id;
                    boss.scale = Mathf.Max(boss.scale, 1.7f) * (index == 1 ? 1.15f : 1f);
                    boss.hp = boss.maxHp = boss.maxHp * (guardian == EnemyKind.DrownedSentinel ? (index == 1 ? 1.3f : 1f) : 3.5f);
                }
                // v0.35: the guardian comes back with the place, 4 hours after you last fought there (the way out stays open once you've won)
                AreaReset.Migrate(a, G.HasFlag("dboss_" + id));
                if (!AreaReset.BossDown(a)) SpawnGuardian();
                a.onReset = SpawnGuardian;
                var ex = Art.Node("Way out", Root, lv.room(lv.far) + new Vector3(3.5f, 0, 3.5f));
                Art.P(PrimitiveType.Cylinder, ex, new Vector3(0, 0.05f, 0), new Vector3(1.6f, 0.05f, 1.6f), Models.Crystal, false, 1.5f);
                Art.PointLight(ex, new Vector3(0, 1.2f, 0), Models.Crystal, 6, 1.5f);
                Stairs(ex, exitTo, "Climb out", "dboss_" + id, "Beat the guardian first.");
                Crate(lv.room(lv.far) + new Vector3(-3.5f, 0, 3.5f), $"dun_{id}_reward", "guardian's hoard", Res.Gold, 2.5f, keycard, 1f, Models.GoldC);
            }
        }
        return firstEntry;
    }

    void KeyAt(Transform parent, Vector3 p, string flag)
    {
        var kp = Art.Node("Key", parent, p);
        Art.P(PrimitiveType.Cube, kp, new Vector3(0, 0.7f, 0), new Vector3(0.12f, 0.5f, 0.08f), Models.GoldC, false, 1.5f);
        Art.P(PrimitiveType.Cylinder, kp, new Vector3(0, 1f, 0), new Vector3(0.28f, 0.04f, 0.28f), new Vector3(90, 0, 0), Models.GoldC, false, 1.5f);
        Art.PointLight(kp, new Vector3(0, 1f, 0), Models.GoldC, 4, 1.4f);
        var kpu = kp.gameObject.AddComponent<KeyPickup>(); kpu.flag = flag; kpu.range = 2f;
    }

    StairsDoor StairsDown(Transform parent, Vector3 p, Color wallC, string needFlag) => Stairs(StairsDownModel(parent, p, wallC), Vector3.zero, "Go down a level", needFlag, "Locked. The key must be somewhere on this level.");

    Transform StairsDownModel(Transform parent, Vector3 p, Color wallC)
    {
        var down = Art.Node("Stairs down", parent, p);
        Art.P(PrimitiveType.Cube, down, new Vector3(0, 0.05f, 0), new Vector3(2.2f, 0.1f, 2.2f), new Color(0.05f, 0.05f, 0.06f));
        for (int s = 0; s < 3; s++) Art.P(PrimitiveType.Cube, down, new Vector3(0, 0.12f, -0.8f + s * 0.5f), new Vector3(2f, 0.06f, 0.3f), wallC);
        NewArt.Apply(down, "StairsDown", NewArt.Fit.Longest);
        return down;
    }

    // ---------------------------------------------------------------------------------------------
    // the Sinkhole (Deep Dive): an event that opens near camp one day in every five. A fresh layout every time,
    // and every level down is darker, busier and better stocked. Climb out whenever you like.
    public const float DiveX = 2400f;
    public static bool DiveOpen => GameManager.I.S.nights >= 3 && GameManager.I.S.nights % 5 == 3;
    public static int DiveNextIn => (8 - GameManager.I.S.nights % 5) % 5;
    Area diveArea;
    Transform diveRoot;
    public int DiveDepth { get; private set; }

    public void EnterDive()
    {
        G.S.diveRun++;
        G.S.caches.RemoveAll(k => k.k.StartsWith("dive_"));
        G.hud.win = HUD.Win.None;
        G.hud.FadeThrough(() => { BuildDive(1); G.player.Teleport(diveArea.inside); });
    }

    public void BuildDive(int depth)
    {
        DiveDepth = depth;
        if (diveArea == null)
        {
            diveArea = new Area { id = "dive", name = "The Sinkhole", zone = 0, cave = true, x0 = DiveX, x1 = DiveX + Cell * GridN, z0 = 10, z1 = 10 + Cell * GridN };
            Areas.Add(diveArea);
        }
        diveArea.name = $"The Sinkhole - depth {depth}";
        diveArea.outside = Spot("scout");
        diveArea.pop.Clear();
        if (diveRoot != null) Destroy(diveRoot.gameObject);
        foreach (var e in Enemy.All.ToArray()) if (diveArea.Contains(e.transform.position)) Destroy(e.gameObject);
        G.S.flags.Remove("divekey");
        diveRoot = Art.Node("Sinkhole", Root, Vector3.zero);
        var dr = new System.Random(G.S.diveRun * 7919 + depth * 31);
        var cards = new[] { Item.KeycardRed, Item.KeycardGreen, Item.KeycardBlue };
        Color floorC = Color.Lerp(Art.Hex("#4A4038"), Art.Hex("#2A2238"), Mathf.Clamp01(depth / 8f)), wallC = Color.Lerp(Art.Hex("#6B5E50"), Art.Hex("#4A3E60"), Mathf.Clamp01(depth / 8f));
        var lv = BuildLevel(diveRoot, diveArea, dr, floorC, wallC, cards[depth % 3], $"dive{G.S.diveRun}_{depth}", 0, 1f + depth * 0.35f);
        // rename crates so they're fresh every run
        foreach (var c in diveRoot.GetComponentsInChildren<Cache>(true)) c.id = "dive_" + c.id;
        var up = Art.Node("Climb out", diveRoot, lv.room(0) + new Vector3(-4.6f, 0, -4.6f));
        Art.P(PrimitiveType.Cube, up, new Vector3(0, 0.6f, 0), new Vector3(0.2f, 1.2f, 1.2f), Models.DarkWood); // a rope ladder post
        Art.PointLight(up, new Vector3(0, 2f, 0), Art.Hex("#FFE0A0"), 7, 1.2f);
        Stairs(up, Spot("scout"), "Climb out of the Sinkhole (back to camp)", null, null);
        var pool = new List<EnemyKind> { EnemyKind.CaveBat, EnemyKind.Crawler };
        if (depth >= 2) pool.Add(EnemyKind.Mutant);
        if (depth >= 3) pool.Add(EnemyKind.SeaMutant);
        if (depth >= 4) pool.Add(EnemyKind.RaiderBrute);
        if (depth >= 5) pool.Add(EnemyKind.MutantBoar);
        int keyRoom; do keyRoom = 1 + dr.Next(GridN * GridN - 1); while (keyRoom == lv.far);
        for (int i = 1; i < GridN * GridN; i++)
        {
            if (i == lv.far) continue;
            int n = Mathf.Min(4, dr.Next(1, 2 + depth / 2));
            for (int m = 0; m < n; m++) { var k = pool[dr.Next(pool.Count)]; var e = Enemy.Spawn(k, lv.jit(i), 0, false); e.hp = e.maxHp = e.maxHp * (1f + depth * 0.1f); }
            if (i == keyRoom) KeyAt(diveRoot, lv.jit(i), "divekey");
        }
        if (depth % 3 == 0) // every third level something big waits by the stairs
        {
            var elite = Enemy.Spawn(EnemyKind.DrownedSentinel, lv.room(lv.far) + new Vector3(2, 0, 2), 0, false);
            elite.hp = elite.maxHp = elite.maxHp * (0.6f + depth * 0.1f);
        }
        var dd = StairsDownModel(diveRoot, lv.room(lv.far), wallC).gameObject.AddComponent<DiveStairs>(); dd.range = 2.4f;
        if (depth > G.S.Stat("dive_best")) G.S.Set(G.S.stats, "dive_best", depth);
        if (depth > 1 && depth % 3 == 1) { G.S.coins += depth; G.Toast($"Depth {depth}! +{depth} gold for getting this deep."); }
    }

    // v0.44 playtest ("I want the sand and water looking nicer and more animation"): shallow/deep bands of sea, wet sand,
    // waves washing up the beach, swells rolling in, buoys bobbing, gulls, and shells, ripples and weed on the sand.
    // All flat (nothing to bump into) and on its own random numbers, so nothing else on the coast moves.
    void CoastDressing(float x0, float W, float z0, float shore, float cx)
    {
        var crng = new System.Random(9090);
        float Rc(float a, float b) => a + (float)crng.NextDouble() * (b - a);
        var dress = Art.Node("Coast dressing", Root, Vector3.zero);
        void Flat(Vector3 at, Vector3 size, float yaw, Color c) { var g = Art.P(PrimitiveType.Cube, dress, at, size, new Vector3(0, yaw, 0), c); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        // the sea gets lighter toward the beach (each band a little higher than the one under it)
        Flat(new Vector3(cx, -0.04f, shore + 10f), new Vector3(W + 200, 0.02f, 8f), 0, Art.Hex("#4A8CBD"));
        Flat(new Vector3(cx, -0.03f, shore + 3f), new Vector3(W + 200, 0.02f, 6f), 0, Art.Hex("#62A7CF"));
        // wet sand where the waves reach
        Flat(new Vector3(cx, 0.03f, shore - 1.4f), new Vector3(W, 0.02f, 2.8f), 0, Art.Hex("#CDB680"));
        // ripples, shells, starfish and weed on the sand
        for (int i = 0; i < 46; i++)
            Flat(new Vector3(Rc(x0 + 2, x0 + W - 2), 0.037f, Rc(shore - 17f, shore - 3.2f)), new Vector3(Rc(0.8f, 2.2f), 0.004f, 0.12f), Rc(-12f, 12f), Art.Hex("#D9C690"));
        Color[] shell = { Art.Hex("#FFF6EA"), Art.Hex("#F4C6C0"), Art.Hex("#EED9B0"), Art.Hex("#D8D2E8") };
        for (int i = 0; i < 34; i++)
        {
            var g = Art.P(PrimitiveType.Sphere, dress, new Vector3(Rc(x0 + 2, x0 + W - 2), 0.05f, Rc(shore - 12f, shore - 0.4f)), new Vector3(0.16f, 0.06f, 0.12f), new Vector3(0, Rc(0, 360), 0), shell[i % 4]);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        for (int i = 0; i < 7; i++)
        {
            var at = new Vector3(Rc(x0 + 4, x0 + W - 4), 0.045f, Rc(shore - 6f, shore - 0.5f)); float yaw = Rc(0, 72);
            for (int k = 0; k < 5; k++) Flat(at, new Vector3(0.07f, 0.02f, 0.34f), yaw + k * 72f, Art.Hex("#E8743A"));
        }
        for (int i = 0; i < 16; i++) Flat(new Vector3(Rc(x0 + 2, x0 + W - 2), 0.042f, shore - Rc(0.2f, 2.6f)), new Vector3(Rc(0.4f, 1.1f), 0.01f, 0.1f), Rc(0, 180), Art.Hex("#3E6B3A"));
        // waves washing up the beach and rolling in from the sea
        Art.Node("Surf", dress, Vector3.zero).gameObject.AddComponent<Surf>().Build(x0 - 12f, x0 + W + 12f, shore);
        Art.Node("Swell", dress, Vector3.zero).gameObject.AddComponent<Swell>().Build(x0 - 30f, x0 + W + 30f, shore);
        // buoys out on the water
        foreach (var bx in new[] { x0 + 22f, cx + 16f, x0 + W - 26f })
        {
            var b = Art.Node("Buoy", dress, new Vector3(bx, 0, shore + Rc(9f, 18f)));
            Art.P(PrimitiveType.Cylinder, b, new Vector3(0, 0.1f, 0), new Vector3(0.7f, 0.25f, 0.7f), Art.Hex("#D9483B"));
            Art.P(PrimitiveType.Cylinder, b, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.12f, 0.45f), Color.white);
            Art.P(PrimitiveType.Cylinder, b, new Vector3(0, 0.75f, 0), new Vector3(0.08f, 0.2f, 0.08f), Art.Hex("#3D3D3D"));
            b.gameObject.AddComponent<Bob>().phase = Rc(0, 6.28f);
        }
        // gulls circling over the beach
        for (int i = 0; i < 4; i++) Gull.Spawn(dress, new Vector3(Rc(x0 + 20, x0 + W - 20), Rc(8f, 12f), Rc(shore - 14f, shore + 8f)), Rc(6f, 12f), Rc(0, 6.28f));
    }

    // v0.44 playtest ("what is this place? there's nothing there"): the old jetty, where the Tide Warden comes up later in the
    // story. It looked like an empty slab: crates, a crane, nets, a warning sign and a glow at the edge. The middle stays clear.
    void JettyDressing(Vector3 c)
    {
        var j = Art.Node("Jetty dressing", Root, c);
        Models.Signpost(j, new Vector3(-3.4f, 0, -5.6f), 0);
        for (int i = 0; i < 3; i++) Models.Crate(Art.Node("crate", j, new Vector3(-5.6f + (i % 2) * 0.9f, i == 2 ? 0.8f : 0f, 4.8f - (i / 2) * 0.1f)), Art.Hex("#8A6A45"), true);
        Models.Barrel(j, new Vector3(-4.2f, 0, 5.2f), Art.Hex("#3E6E8E"));
        Models.Barrel(j, new Vector3(5.6f, 0, -4.6f), Art.Hex("#A0522D"));
        // a rusty crane on the far corner, its hook over the water
        var cr = Art.Node("Crane", j, new Vector3(5.4f, 0, 5f));
        Art.P(PrimitiveType.Cube, cr, new Vector3(0, 0.3f, 0), new Vector3(1.2f, 0.6f, 1.2f), Models.Rust, true);
        Art.P(PrimitiveType.Cube, cr, new Vector3(0, 2.1f, 0), new Vector3(0.35f, 3.2f, 0.35f), Models.Rust);
        var arm = Art.Node("arm", cr, new Vector3(0, 3.6f, 0)); arm.localEulerAngles = new Vector3(0, 45, 0);
        Art.P(PrimitiveType.Cube, arm, new Vector3(0, 0, 1.6f), new Vector3(0.25f, 0.25f, 3.6f), new Vector3(-12, 0, 0), Models.Rust);
        Art.P(PrimitiveType.Cube, arm, new Vector3(0, -0.9f, 3.3f), new Vector3(0.03f, 1.9f, 0.03f), Art.Hex("#2E2E2E"));
        Art.P(PrimitiveType.Cube, arm, new Vector3(0, -1.9f, 3.3f), new Vector3(0.25f, 0.25f, 0.12f), Art.Hex("#5A6470"));
        // nets and rope coils
        Art.P(PrimitiveType.Cube, j, new Vector3(-5.2f, 0.03f, -4.6f), new Vector3(2.2f, 0.04f, 1.6f), new Vector3(0, 18, 0), Art.Hex("#5E7A62"));
        for (int i = 0; i < 2; i++) Art.P(PrimitiveType.Cylinder, j, new Vector3(i == 0 ? 3.9f : -6.2f, 0.06f, i == 0 ? -5.6f : 0.4f), new Vector3(0.7f, 0.06f, 0.7f), Art.Hex("#C9B98A"));
        // barnacles and a cold glow along the sea edge: something lives under here
        for (int i = 0; i < 7; i++)
        {
            float x = -6.2f + i * 2.05f;
            Art.P(PrimitiveType.Sphere, j, new Vector3(x, -0.05f, 6.55f), new Vector3(0.5f, 0.3f, 0.4f), Art.Hex("#6F7A74"));
            if (i % 2 == 1) Art.P(PrimitiveType.Cube, j, new Vector3(x + 0.3f, 0.1f, 6.4f), new Vector3(0.14f, 0.4f, 0.14f), new Vector3(15, i * 30, 10), Art.Hex("#6FE3D0"), false, 1.4f);
        }
    }
}

// the Coast Road at the end of the Hollow: only open once the Heart is gone
public class CoastRoad : Interactable
{
    public override bool Available => G.HasFlag("boss_Heart");
    public override string Prompt => "Take the Coast Road";
    public override void Interact(Player p)
    {
        var a = World.Areas.Find(x => x.id == "coast");
        if (a == null) return;
        G.hud.FadeThrough(() =>
        {
            p.Teleport(a.inside);
            if (!G.HasFlag("area_coast")) { G.SetFlag("area_coast"); G.Toast("The Coast. Salt in the air, and something glowing out on the water..."); }
        });
    }
}

// stairs, hatches and doors inside the dungeons: go somewhere, maybe only with a key
public class StairsDoor : Interactable
{
    public Vector3 target;
    public string label, needFlag, lockedText;
    public override string Prompt => needFlag != null && !G.HasFlag(needFlag) ? label + " (locked)" : label;
    public override void Interact(Player p)
    {
        if (needFlag != null && !G.HasFlag(needFlag)) { G.Toast(lockedText ?? "Locked."); return; }
        var to = target;
        G.hud.FadeThrough(() => p.Teleport(to));
        Sfx.Play(Sfx.Click, 0.6f);
    }
}

// a key lying on a dungeon floor
public class KeyPickup : Interactable
{
    public string flag;
    public override string Prompt => "Pick up the key";
    public override void Interact(Player p)
    {
        G.SetFlag(flag);
        G.Toast("Got a key! The stairs down are unlocked.");
        Sfx.Play(Sfx.Quest, 0.6f);
        Destroy(gameObject);
    }
}

// a vault door in a dungeon: opens with a keycard of its colour (used up), locks again every 3 nights
public class KeycardDoor : Interactable
{
    public Item card;
    public string flagBase;
    public GameObject barrier;
    public GameObject blocker; // v0.34: what actually blocks the way (collider + wall); the door model slides aside instead of vanishing
    float openT = -1;
    string Flag => $"{flagBase}_{G.S.nights / 3}";
    public override bool Available => !G.HasFlag(Flag);
    public override string Prompt => $"Vault door - needs a {Data.Name(card)}" + (G.Has(card) ? $" (you have {G.S.items[(int)card]})" : "");
    public override void Interact(Player p)
    {
        if (!G.Has(card)) { G.Toast($"Locked. Find a {Data.Name(card)} - crates and enemies down here sometimes have one."); return; }
        G.S.items[(int)card]--;
        G.SetFlag(Flag);
        G.S.AddStat("vaults");
        G.Toast("The vault door slides open!");
        Sfx.Play(Sfx.Quest, 0.6f);
    }
    void Update()
    {
        if (barrier == null) return;
        bool locked = !G.HasFlag(Flag);
        if (blocker == null) { if (barrier.activeSelf != locked) barrier.SetActive(locked); return; }
        if (blocker.activeSelf != locked) blocker.SetActive(locked);
        // slide the door sideways into the wall (2.9 m) over about a second; snap if it's been open since you got here
        float want = locked ? 0f : 1f;
        if (openT < 0) openT = want;
        openT = Mathf.MoveTowards(openT, want, Time.deltaTime * 0.9f);
        barrier.transform.localPosition = new Vector3(Mathf.SmoothStep(0, 2.9f, openT), 0, 0);
    }
}

// the stairs down in the Sinkhole: builds the next level when you go down
public class DiveStairs : Interactable
{
    public override string Prompt => G.HasFlag("divekey") ? $"Go deeper (depth {G.world.DiveDepth + 1})" : "Go deeper (locked - find the key)";
    public override void Interact(Player p)
    {
        if (!G.HasFlag("divekey")) { G.Toast("Locked. The key must be somewhere on this level."); return; }
        int next = G.world.DiveDepth + 1;
        G.hud.FadeThrough(() => { G.world.BuildDive(next); p.Teleport(World.Areas.Find(a => a.id == "dive").inside); });
        Sfx.Play(Sfx.Click, 0.6f);
    }
}
