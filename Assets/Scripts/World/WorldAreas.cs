using System.Collections.Generic;
using UnityEngine;

// a place off the main road: an open side area (through a gap in the edge of the map) or a cave
// (an inside area far off to the side that you walk into through an entrance).
public class Area
{
    public string id, name;
    public int zone;
    public bool cave;  // a separate space you reach through a door (caves and expedition places)
    public bool lit;   // expedition places: daylight, not a dark cave
    public Item keycard; // dungeon levels: the vault keycard that crates and enemies here sometimes drop
    public float x0, x1, z0, z1;
    public Vector3 inside, outside; // caves: where you appear when going in / coming out
    public readonly List<EnemyKind> pop = new List<EnemyKind>(); // who lives here (topped up slowly while you're away)
    public float refillAt;
    public System.Action onReset; // v0.35: brings back what isn't in pop (a dungeon's guardian) when the place resets
    public CaveLayout layout;     // v0.45: caves carved into rooms and tunnels (null: open floor)
    public bool Contains(Vector3 p) => p.x >= x0 && p.x <= x1 && p.z >= z0 && p.z <= z1;
    public Vector3 Clamp(Vector3 p, float m = 1f) { p.x = Mathf.Clamp(p.x, x0 + m, x1 - m); p.z = Mathf.Clamp(p.z, z0 + m, z1 - m); return p; }
    public Vector3 Center => new Vector3((x0 + x1) / 2f, 0, (z0 + z1) / 2f);
}

public partial class World
{
    public static readonly List<Area> Areas = new List<Area>();
    public static Area AreaAt(Vector3 p)
    {
        foreach (var a in Areas) if (a.Contains(p)) return a;
        return null;
    }
    public static bool InCave(Vector3 p) { var a = AreaAt(p); return a != null && a.cave && !a.lit; }   // dark underground
    public static bool Instanced(Vector3 p) { var a = AreaAt(p); return a != null && a.cave; }           // only reachable through a door

    public const float SideDepth = 34f, CaveX = 400f, CaveW = 40f;
    readonly List<Vector3> wallGaps = new List<Vector3>(); // (side, z from, z to) openings in the edge walls
    public struct Box { public float x0, x1, z0, z1; }
    readonly List<Box> noScenery = new List<Box>(); // kept clear of edge scenery
    // v0.44: the big pieces of edge scenery (hills, cliffs, ruined houses, city blocks, mine adits): where and how far
    // they reach. They have no colliders, so none may reach into a place you can walk (the tests check)
    public static readonly List<Vector4> EdgeBig = new List<Vector4>(); // x, z, reach, kind (0 hill, 1 house, 2 building, 3 adit)
    // does a thing this wide at p reach into a side area (the boxes carry a 2 m margin) or the road strip?
    bool Reaches(Vector3 p, float reach)
    {
        if (Mathf.Abs(p.x) - reach < HalfW && p.z + reach > -8f && p.z - reach < WorldEnd) return true;
        foreach (var b in noScenery)
            if (p.x > b.x0 + 2 - reach && p.x < b.x1 - 2 + reach && p.z > b.z0 + 2 - reach && p.z < b.z1 - 2 + reach) return true;
        return false;
    }

    // the openings are claimed before anything else in the zones is placed, so they're always clear.
    // (id, zone, side, z of the opening)
    static readonly (string id, int zone, int side, float gz)[] Openings =
    {
        ("orchard", 0, 1, 27f), ("deepwoods", 1, -1, 96f), ("railyard", 2, 1, 166f), ("glacier", 3, -1, 242f),
        ("oldmine", 0, -1, 25f), ("metro", 2, -1, 176f), ("crystalmine", 4, 1, 312f),
    };
    readonly Dictionary<string, float> opening = new Dictionary<string, float>();
    // explore sites go in last, so in the busy zones hold the most open lot right after the big buildings
    readonly List<Vector3> siteLots = new List<Vector3>();
    void HoldSiteLot(int zone)
    {
        float c = Clearing(zone, out var p);
        if (c < 3.6f) return;
        var lot = new Vector3(p.x, p.z, Mathf.Min(c, 5f));
        placed.Add(lot);
        siteLots.Add(lot);
    }

    void ReserveOpenings()
    {
        opening.Clear();
        siteLots.Clear();
        foreach (var o in Openings)
        {
            opening[o.id] = o.gz;
            // the gap itself, and a lane from it to the road
            Mark(new Vector3(o.side * (HalfW - 2.5f), 0, o.gz), 2.8f);
        }
    }

    // where along the inside of an edge there's room for something of radius r
    float EdgeSpot(int side, float zMin, float zMax, float prefer, float r)
    {
        float best = -1, bd = float.MaxValue;
        for (float z = zMin; z <= zMax; z += 1f)
        {
            if (!Free(new Vector3(side * (HalfW - r - 0.5f), 0, z), r)) continue;
            if (InBase(new Vector3(side * (HalfW - 2), 0, z), 2f)) continue;
            float d = Mathf.Abs(z - prefer);
            if (d < bd) { bd = d; best = z; }
        }
        return best;
    }

    // everything off the main road -----------------------------------------------------
    void BuildAreas()
    {
        Areas.Clear();
        CaveRocks.Clear();
        var arng = new System.Random(777);
        var keep = rng;
        rng = arng; // own seed: nothing in the main world moves

        // v0.31: the side areas are bigger (they felt cramped): deeper (SideDepth 24 -> 34 m) and longer
        SideArea("orchard", "Old Orchard", 0, 1, 6, 52, 27); // right next to camp, east
        SideArea("deepwoods", "Deep Woods", 1, -1, 76, 132, 102);
        SideArea("railyard", "Rail Yard", 2, 1, 146, 202, 172);
        SideArea("glacier", "Glacier Field", 3, -1, 216, 274, 242);

        Cave("oldmine", "Old Mine", 0, -1, 30, 60, 46);
        Cave("metro", "Metro Tunnels", 2, -1, 150, 196, 170);
        Cave("crystalmine", "Crystal Mine", 4, 1, 288, 336, 312);
        // v0.18: where Scout is waiting to be found
        var dw = Areas.Find(x => x.id == "deepwoods");
        if (dw != null)
        {
            Dog.RescueSpot = dw.Center;
            // (checked against what's already there, so the area's own layout doesn't shift)
            bool Clear(Vector3 c)
            {
                foreach (var n in ResourceNode.All) if ((n.transform.position - c).magnitude < n.radius + 1.3f) return false;
                foreach (var it in Interactable.All) if ((it.transform.position - c).magnitude < 2.4f) return false;
                foreach (var e in Enemy.All) if ((e.transform.position - c).magnitude < 3f) return false;
                return (Obstacles.Resolve(c, 0.8f) - c).sqrMagnitude < 0.001f;
            }
            for (int k = 0; k < 40; k++)
            {
                var c = dw.Clamp(dw.Center + new Vector3((k % 7 - 3) * 2.6f, 0, (k / 7 - 3) * 4.5f), 3f);
                if (Clear(c)) { Dog.RescueSpot = c; break; }
            }
        }

        CaveVaults(); // v0.20 (no rng: nothing else moves)
        EdgeWalls();
        EdgeScenery();
        rng = new System.Random(888);
        BuildExpeditions();
        rng = new System.Random(999);
        BuildCoast(); // v0.16
        BuildArena(); // v0.18 (own seed)
        rng = keep;
    }

    // the two long side walls, with openings where side areas join
    void EdgeWalls()
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var gaps = new List<Vector2>();
            foreach (var g in wallGaps) if ((int)g.x == side) gaps.Add(new Vector2(g.y, g.z));
            gaps.Sort((p, q) => p.x.CompareTo(q.x));
            float z = -6.5f; // v0.44: from the wall behind camp (z -6); from z -1 there was a 5 m gap round the end, out into the edge scenery
            foreach (var gp in gaps)
            {
                float a = gp.x;
                if (a > z) Wall(new Vector3(side * (HalfW + 0.5f), 2, (z + a) / 2f), new Vector3(1, 4, a - z));
                z = Mathf.Max(z, gp.y);
            }
            float end = WorldEnd + 1;
            Wall(new Vector3(side * (HalfW + 0.5f), 2, (z + end) / 2f), new Vector3(1, 4, end - z));
        }
    }

    // open side areas -------------------------------------------------------------------
    void SideArea(string id, string name, int zone, int side, float z0, float z1, float prefer)
    {
        float gz = opening.TryGetValue(id, out var og) ? og : EdgeSpot(side, z0 + 6, z1 - 6, prefer, 3f);
        if (gz < 0) { Debug.LogWarning("No opening for side area " + id); return; }
        float xIn = side * HalfW, xOut = side * (HalfW + SideDepth);
        var a = new Area { id = id, name = name, zone = zone, x0 = Mathf.Min(xIn, xOut), x1 = Mathf.Max(xIn, xOut), z0 = z0, z1 = z1 };
        Areas.Add(a);
        wallGaps.Add(new Vector3(side, z0, z1)); // v0.36 playtest: walk in anywhere along it (it used to be one 7 m gap)
        noScenery.Add(new Box { x0 = a.x0 - 2, x1 = a.x1 + 2, z0 = z0 - 2, z1 = z1 + 2 });

        // ground (a slightly different shade so it reads as its own place), walls around the outside
        Color[] gcol = { Art.Hex("#86B556"), Art.Hex("#4E8A40"), Art.Hex("#8E8F86"), Art.Hex("#E4ECF0") };
        Art.P(PrimitiveType.Cube, Root, new Vector3((a.x0 + a.x1) / 2, -0.48f, (z0 + z1) / 2), new Vector3(a.x1 - a.x0, 1, z1 - z0), gcol[Mathf.Min(zone, 3)], true).name = "Ground " + name;
        Wall(new Vector3(xOut + side * 0.5f, 2, (z0 + z1) / 2), new Vector3(1, 4, z1 - z0 + 2));
        Wall(new Vector3((xIn + xOut) / 2, 2, z0 - 0.5f), new Vector3(SideDepth + 2, 4, 1));
        Wall(new Vector3((xIn + xOut) / 2, 2, z1 + 0.5f), new Vector3(SideDepth + 2, 4, 1));
        // a path in from the gap
        Color path = zone == 3 ? Art.Hex("#C9D6DE") : zone == 2 ? Art.Hex("#6E6F72") : Art.Hex("#A68B5B");
        Art.P(PrimitiveType.Cube, Root, new Vector3(side * (HalfW + 6), 0.018f, gz), new Vector3(12, 0.02f, 3), path); // (v0.46: clear of the side area ground)
        MapRoad(side * (HalfW + 6), gz, 12, 3, path);
        // a sign at the opening
        Models.Signpost(Root, new Vector3(side * (HalfW - 2.5f), 0, gz + 3f), side > 0 ? -90 : 90);

        // v0.45: a wavy, solid edge (WorldEdges.cs) instead of straight walls
        var band = SideEdges(a, id, side, xIn, xOut, z0, z1);
        var local = new List<Vector3>(); // x, z, r inside the area
        bool Spot(float r, out Vector3 p)
        {
            for (int i = 0; i < 160; i++)
            {
                p = new Vector3(R(a.x0 + 1.5f + r, a.x1 - 1.5f - r), 0, R(z0 + 1.5f + r, z1 - 1.5f - r));
                if (Mathf.Abs(p.z - gz) < 2.5f + r && Mathf.Abs(p.x - side * (HalfW + 6)) < 7f) continue; // the path
                if (band(p, r)) continue;
                bool ok = true;
                foreach (var q in local) if ((q.x - p.x) * (q.x - p.x) + (q.y - p.z) * (q.y - p.z) < (q.z + r + 0.8f) * (q.z + r + 0.8f)) { ok = false; break; }
                if (!ok) continue;
                local.Add(new Vector3(p.x, p.z, r));
                return true;
            }
            p = Vector3.zero;
            return false;
        }
        void N(Res res, int amt, float r, System.Func<Transform, Transform> model, bool berries = false, float scale = 1f)
        {
            if (!Spot(r, out var p)) return;
            NodeAt(zone, res, amt, r, p, model, berries, scale);
        }
        void Prop(float r, System.Action<Vector3> make) { if (Spot(r, out var p)) make(p); }
        void Must(float r, System.Action<Vector3> make) { if (Spot(r, out var p) || Spot(0.6f, out p)) make(p); else make(new Vector3((a.x0 + a.x1) / 2, 0, (a.z0 + a.z1) / 2)); } // v0.45: people and story things always get a spot

        switch (id)
        {
            case "orchard": // fruit trees, berry bushes, an old shed with a cache
                Prop(3.4f, p => FishPond(p, 2.4f, 1.8f, Art.Hex("#4F8FBF")));
                for (int i = 0; i < 10; i++) N(Res.Wood, 4, 0.6f, t => Models.BerryBush(t), true);
                for (int i = 0; i < 7; i++) N(Res.Wood, 7, 0.9f, t => Models.RoundTree(t), false, 1.15f);
                for (int i = 0; i < 5; i++) N(Res.Fiber, 6, 0.5f, t => Models.FiberBush(t));
                for (int i = 0; i < 3; i++) N(Res.Stone, 6, 0.9f, t => Models.Rock(t));
                Prop(2.5f, p => { var c = Art.Node("Cache", Root, p); Models.Crate(c, Art.Hex("#A0703F")); var k = c.gameObject.AddComponent<Cache>(); k.id = "orchard_cache"; k.label = "farm crate"; k.main = Res.Fiber; k.lid = c.GetChild(2); Models.WoodPile(Root, p + new Vector3(1.6f, 0, 0.4f), 30); });
                for (int i = 0; i < 8; i++) Prop(0.4f, p => Models.Flowers(Root, p, i % 4));
                Must(1.2f, p => AddSurvivor("nell", "Nell", p, false, null, 6, 1, 4, 1,
                    new[] { "Oh! You're not a raider, are you? Good. I'm Nell - I used to run a diner on Maple Street.", "These apples won't cook themselves. Bring me 3 Raw Meat and I'll cook for your whole camp." },
                    "Bring 3 Raw Meat", () => G.S.items[(int)Item.RawMeat] >= 3, () => G.S.items[(int)Item.RawMeat] -= 3));
                break;
            case "deepwoods": // huge old trees, mushrooms, a wolf den
                Prop(3.4f, p => FishPond(p, 2.6f, 2f, Art.Hex("#3F7FA8")));
                for (int i = 0; i < 10; i++) N(Res.Wood, 10, 1.1f, t => Models.PineTree(t), false, 1.35f);
                for (int i = 0; i < 5; i++) N(Res.Wood, 4, 0.6f, t => Models.BerryBush(t), true);
                for (int i = 0; i < 4; i++) N(Res.Fiber, 6, 0.5f, t => Models.FiberBush(t));
                for (int i = 0; i < 3; i++) N(Res.Iron, 8, 0.9f, t => Models.OreRock(t, Res.Iron));
                for (int i = 0; i < 12; i++) Prop(0.3f, p => Models.Mushroom(Root, p));
                for (int i = 0; i < 4; i++) Prop(1.5f, p => Models.Log(Root, p, R(0, 180), R(2.5f, 4f)));
                Prop(2f, p => { if (NewArt.Box(Root, "WolfDen", p + new Vector3(0, 0, 0.4f), new Vector3(2.8f, 1.8f, 2.8f), Hash(p) * 360f, NewArt.Fit.Longest) != null) Art.Solid(Root, p + new Vector3(0, 0.7f, 0.4f), new Vector3(2.2f, 1.4f, 2.2f)); for (int w = 0; w < 3; w++) { a.pop.Add(EnemyKind.Wolf); Enemy.Spawn(EnemyKind.Wolf, p + new Vector3(w - 1, 0, (w % 2) * 1.2f), zone, false); } });
                Prop(2.5f, p => { var c = Art.Node("Cache", Root, p); Models.Crate(c, Art.Hex("#5A6B4A")); var k = c.gameObject.AddComponent<Cache>(); k.id = "deepwoods_cache"; k.label = "hunter's stash"; k.main = Res.Wood; k.lid = c.GetChild(2); });
                Must(1.2f, p => AddSurvivor("kai", "Kai", p, false, null, 3, 4, 2, 3,
                    new[] { "Psst. Over here. I'm Kai - I map things. Roads, rivers, where the wolves sleep.", "I'm out of arrows and the wolves know it. Bring me 10 Arrows and I'll scout for your camp." },
                    "Bring 10 Arrows", () => G.S.items[(int)Item.Arrow] >= 10, () => G.S.items[(int)Item.Arrow] -= 10));
                break;
            case "railyard": // rusty train cars, scrap, copper
                // v0.34: two tracks run the length of the yard and the train cars stand on them (they used to sit about in the grass)
                float[] trackX = { side * (HalfW + SideDepth - 6), side * (HalfW + SideDepth - 13) };
                foreach (var rx in trackX)
                {
                    for (float rz = z0 + 2; rz < z1 - 2; rz += 1.2f)
                        Art.P(PrimitiveType.Cube, Root, new Vector3(rx, 0.05f, rz), new Vector3(2.4f, 0.08f, 0.3f), Models.DarkWood);
                    for (int s2 = -1; s2 <= 1; s2 += 2) Art.P(PrimitiveType.Cube, Root, new Vector3(rx + s2 * 0.75f, 0.12f, (z0 + z1) / 2), new Vector3(0.1f, 0.1f, z1 - z0 - 4), Models.Rust);
                    for (float rz = z0 + 2; rz < z1 - 2; rz += 2.2f) local.Add(new Vector3(rx, rz, 1.5f)); // keep the line clear
                }
                TrainCar(new Vector3(trackX[0], 0, z0 + 10), 0);
                TrainCar(new Vector3(trackX[0], 0, z0 + 16.2f), 0); // coupled to the first
                TrainCar(new Vector3(trackX[1], 0, z1 - 12), 0);
                Art.P(PrimitiveType.Cube, Root, new Vector3(trackX[0], 0.45f, z0 + 2.4f), new Vector3(2.2f, 0.9f, 0.4f), Art.Hex("#B8432F"), true); // buffer stop
                for (int i = 0; i < 6; i++) N(Res.Scrap, 8, 0.9f, t => Models.ScrapPile(t), false, 1.1f);
                for (int i = 0; i < 5; i++) N(Res.Copper, 8, 0.9f, t => Models.OreRock(t, Res.Copper));
                for (int i = 0; i < 2; i++) N(Res.Iron, 8, 0.9f, t => Models.OreRock(t, Res.Iron));
                Prop(1f, p => { for (int r = 0; r < 3; r++) { a.pop.Add(EnemyKind.Raider); Enemy.Spawn(EnemyKind.Raider, p + new Vector3(r, 0, 0), zone, false); } });
                Prop(2.5f, p => { var c = Art.Node("Cache", Root, p); Models.Crate(c, Art.Hex("#7A5A3A")); var k = c.gameObject.AddComponent<Cache>(); k.id = "railyard_cache"; k.label = "freight crate"; k.main = Res.Scrap; k.lid = c.GetChild(2); });
                break;
            case "glacier": // ice, iron in the rocks, frost wolves, a fishing hole
                Prop(1.8f, p =>
                {
                    Art.P(PrimitiveType.Cylinder, Root, p + Vector3.up * 0.03f, new Vector3(2.4f, 0.03f, 2.4f), Art.Hex("#CFE6F0"));
                    Art.P(PrimitiveType.Cylinder, Root, p + Vector3.up * 0.05f, new Vector3(1.1f, 0.02f, 1.1f), Art.Hex("#24435A"));
                    var fs = Art.Node("Ice fishing hole", Root, p).gameObject.AddComponent<FishingSpot>(); fs.range = 2.2f;
                    NewArt.Box(fs.transform, "IceHole", Vector3.zero, new Vector3(2.6f, 0.4f, 2.6f), 0, NewArt.Fit.Longest);
                });
                for (int i = 0; i < 6; i++) N(Res.Stone, 8, 0.9f, t => Models.SnowRock(t), false, 1.2f);
                for (int i = 0; i < 5; i++) N(Res.Iron, 9, 0.9f, t => Models.OreRock(t, Res.Iron));
                for (int i = 0; i < 2; i++) N(Res.Coal, 8, 0.9f, t => Models.OreRock(t, Res.Coal));
                for (int i = 0; i < 4; i++) N(Res.Wood, 6, 0.8f, t => Models.SnowPine(t));
                for (int i = 0; i < 5; i++) Prop(1.5f, p => { var ib = Art.Node("Ice", Root, p); Art.P(PrimitiveType.Cube, ib, Vector3.up * 0.6f, new Vector3(R(1f, 2f), R(0.8f, 1.8f), R(1f, 2f)), new Vector3(R(-10, 10), R(0, 90), R(-10, 10)), Models.Ice, true, 0.15f); NewArt.Apply(ib, "IcyRock"); });
                Prop(1f, p => { for (int w = 0; w < 2; w++) { a.pop.Add(EnemyKind.FrostWolf); Enemy.Spawn(EnemyKind.FrostWolf, p + new Vector3(w, 0, 0), zone, false); } });
                Prop(2.5f, p => { var c = Art.Node("Cache", Root, p); Models.Crate(c, Art.Hex("#6A7A8A")); var k = c.gameObject.AddComponent<Cache>(); k.id = "glacier_cache"; k.label = "expedition crate"; k.main = Res.Iron; k.lid = c.GetChild(2); });
                break;
        }
    }

    void TrainCar(Vector3 p, float rot)
    {
        var t = Art.Node("Train car", Root, p);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Color body = rng.NextDouble() < 0.5 ? Art.Hex("#8E4B3A") : Art.Hex("#4F6B7A");
        Art.P(PrimitiveType.Cube, t, new Vector3(0, 1.3f, 0), new Vector3(2.4f, 1.9f, 5.6f), body, true);
        Art.P(PrimitiveType.Cube, t, new Vector3(0, 2.3f, 0), new Vector3(2.5f, 0.12f, 5.7f), Models.Rust);
        Art.P(PrimitiveType.Cube, t, new Vector3(1.22f, 1.2f, 0), new Vector3(0.04f, 1.4f, 1.6f), Art.Hex("#3A2E28"));
        for (int i = -1; i <= 1; i += 2)
            for (int s = -1; s <= 1; s += 2)
                Art.P(PrimitiveType.Cylinder, t, new Vector3(s * 1.05f, 0.35f, i * 1.9f), new Vector3(0.6f, 0.08f, 0.6f), new Vector3(0, 0, 90), Art.Hex("#2A2A2A"));
        // v0.41: scaled evenly (stretched to the blocks' box the low-poly boxcar was squashed to 65% of its height)
        NewArt.Floor(t, NewArt.Apply(t, "Boxcar", NewArt.Fit.Longest, align: true));
    }

    // caves -----------------------------------------------------------------------------
    void Cave(string id, string name, int zone, int side, float z0, float z1, float prefer)
    {
        float gz = opening.TryGetValue(id, out var og) ? og : EdgeSpot(side, zone * ZoneLen + 10, (zone + 1) * ZoneLen - 10, prefer, 3f);
        if (gz < 0) { Debug.LogWarning("No room for cave " + id); return; }
        // inside, far off to the side, but in the same zone's z range (so zone rules still work)
        float iz0 = zone * ZoneLen + 6, iz1 = (zone + 1) * ZoneLen - 6;
        var a = new Area { id = id, name = name, zone = zone, cave = true, x0 = CaveX, x1 = CaveX + CaveW, z0 = iz0, z1 = iz1 };
        var mouth = new Vector3(side * (HalfW - 2.2f), 0, gz);
        a.outside = mouth + new Vector3(-side * 4f, 0, 0); // v0.31: in front of the mine cart now that the opening faces the road
        a.inside = new Vector3(CaveX + CaveW / 2, 0, iz0 + 4.5f);
        Areas.Add(a);

        // the entrance in the main world: a rocky hill with a dark opening
        var e = Art.Node(name + " entrance", Root, mouth);
        e.localEulerAngles = new Vector3(0, side > 0 ? -90 : 90, 0); // opening faces the road (v0.31: it faced away)
        CaveMouth(e, id);
        var door = e.gameObject.AddComponent<CaveDoor>();
        door.area = a; door.enter = true; door.range = 3f;

        BuildCaveInside(a, id);
    }

    void CaveMouth(Transform e0, string id)
    {
        var e = Art.Node("mouth", e0, Vector3.zero);
        Color rock = id == "crystalmine" ? Art.Hex("#4E4560") : id == "metro" ? Art.Hex("#7A7C80") : Art.Hex("#7E776E");
        // local +z is toward the road
        for (int i = 0; i < 6; i++)
        {
            float a = Mathf.Lerp(-80, 80, i / 5f) * Mathf.Deg2Rad;
            Art.P(PrimitiveType.Sphere, e, new Vector3(Mathf.Sin(a) * 2.2f, 0.9f + Mathf.Cos(a) * 1.1f, -1.2f - Mathf.Cos(a) * 0.4f), new Vector3(2f, 2.2f, 2f), rock, true);
        }
        Art.P(PrimitiveType.Sphere, e, new Vector3(0, 1.6f, -2f), new Vector3(5.5f, 3.6f, 3f), rock);
        Art.P(PrimitiveType.Cube, e, new Vector3(0, 0.95f, -0.55f), new Vector3(1.9f, 1.9f, 0.4f), new Color(0.03f, 0.03f, 0.04f));
        if (id == "metro")
        {
            Art.P(PrimitiveType.Cube, e, new Vector3(0, 2.3f, -0.3f), new Vector3(2.4f, 0.5f, 0.12f), Art.Hex("#2E5A9C"));
            Art.P(PrimitiveType.Cube, e, new Vector3(0, 2.3f, -0.36f), new Vector3(1.6f, 0.14f, 0.02f), Color.white);
            for (int s = -1; s <= 1; s += 2) Art.P(PrimitiveType.Cube, e, new Vector3(s * 1.1f, 0.5f, 0.6f), new Vector3(0.08f, 1f, 2f), Art.Hex("#6B6F75"));
        }
        else
        {
            // timber frame
            for (int s = -1; s <= 1; s += 2) Art.P(PrimitiveType.Cube, e, new Vector3(s * 1.05f, 1f, -0.3f), new Vector3(0.22f, 2f, 0.22f), Models.DarkWood);
            Art.P(PrimitiveType.Cube, e, new Vector3(0, 2.05f, -0.3f), new Vector3(2.5f, 0.24f, 0.26f), Models.DarkWood);
            if (id == "crystalmine")
                for (int i = 0; i < 4; i++) Art.P(PrimitiveType.Cube, e, new Vector3(-1.6f + i * 1.05f, 2.4f + (i % 2) * 0.4f, -0.8f), new Vector3(0.3f, 0.9f, 0.3f), new Vector3(10, i * 30, i * 12 - 18), Models.Crystal, false, 1.2f);
            else
            {
                for (float z = 0.3f; z < 3.2f; z += 0.45f) Art.P(PrimitiveType.Cube, e, new Vector3(0, 0.04f, z), new Vector3(1.4f, 0.06f, 0.14f), Models.DarkWood);
                for (int s = -1; s <= 1; s += 2) Art.P(PrimitiveType.Cube, e, new Vector3(s * 0.5f, 0.1f, 1.6f), new Vector3(0.06f, 0.06f, 3f), Models.Rust);
                var cart = Art.Node("Cart", e, new Vector3(0, 0, 2.4f));
                Art.P(PrimitiveType.Cube, cart, new Vector3(0, 0.45f, 0), new Vector3(0.9f, 0.5f, 1.1f), Models.Rust, true);
                for (int i = 0; i < 3; i++) Art.P(PrimitiveType.Cube, cart, new Vector3(-0.2f + i * 0.2f, 0.75f, i * 0.15f - 0.15f), Vector3.one * 0.22f, new Vector3(i * 30, i * 50, 0), Art.Hex("#2A2A2E"));
            }
        }
        NewArt.Apply(e, id == "metro" ? "MetroEntrance" : "CaveEntrance");
        var lamp = Art.Node("Lamp", e0, new Vector3(1.4f, 0, 0.4f));
        Art.P(PrimitiveType.Cube, lamp, new Vector3(0, 0.8f, 0), new Vector3(0.1f, 1.6f, 0.1f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, lamp, new Vector3(0, 1.7f, 0), new Vector3(0.22f, 0.26f, 0.22f), Art.Hex("#FFD58A"), false, 1.8f);
        DayNight.NightLights.Add(Art.PointLight(lamp, new Vector3(0, 1.7f, 0), Art.Hex("#FFD08A"), 7, 1.6f));
    }

    void BuildCaveInside(Area a, string id)
    {
        float cx = (a.x0 + a.x1) / 2, W = a.x1 - a.x0, L = a.z1 - a.z0;
        Color floor = id == "crystalmine" ? Art.Hex("#2E2838") : id == "metro" ? Art.Hex("#3A3C40") : Art.Hex("#3A332C");
        Color rock = id == "crystalmine" ? Art.Hex("#4A4058") : id == "metro" ? Art.Hex("#55575C") : Art.Hex("#5E554B");
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.5f, (a.z0 + a.z1) / 2), new Vector3(W + 30, 1, L + 30), new Color(0.02f, 0.02f, 0.025f)).name = "Cave void " + id;
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.48f, (a.z0 + a.z1) / 2), new Vector3(W, 1, L), floor, true).name = "Cave floor " + id;
        // outer walls: invisible colliders + a ring of boulders + boxes enemies respect
        Wall(new Vector3(a.x0 - 0.5f, 2, (a.z0 + a.z1) / 2), new Vector3(1, 4, L + 2));
        Wall(new Vector3(a.x1 + 0.5f, 2, (a.z0 + a.z1) / 2), new Vector3(1, 4, L + 2));
        Wall(new Vector3(cx, 2, a.z0 - 0.5f), new Vector3(W + 2, 4, 1));
        Wall(new Vector3(cx, 2, a.z1 + 0.5f), new Vector3(W + 2, 4, 1));
        // v0.45: rooms and tunnels carved out of rock (WorldCaves.cs), on the cave's own random numbers
        var mainRng = rng; rng = new System.Random(RoomDecor.Seed(id));
        var lay = CaveShape(a, id); a.layout = lay;
        CaveWalls(a, lay, rock, new Vector3(cx, 0, a.z0 + 1.6f), R);
        // the way out, right where you come in
        var exit = Art.Node("Exit", Root, new Vector3(cx, 0, a.z0 + 1.6f));
        for (int s = -1; s <= 1; s += 2) Art.P(PrimitiveType.Cube, exit, new Vector3(s * 1.2f, 1.1f, 0), new Vector3(0.25f, 2.2f, 0.25f), Models.DarkWood, true);
        Art.P(PrimitiveType.Cube, exit, new Vector3(0, 2.25f, 0), new Vector3(2.7f, 0.25f, 0.3f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, exit, new Vector3(0, 1.1f, -0.3f), new Vector3(2.1f, 2.1f, 0.1f), new Color(1f, 0.92f, 0.75f), false, 1.2f); // daylight
        Art.PointLight(exit, new Vector3(0, 1.5f, 1.2f), new Color(1f, 0.9f, 0.75f), 8f, 1.2f);
        var door = exit.gameObject.AddComponent<CaveDoor>();
        door.area = a; door.enter = false; door.range = 2.6f;

        // what's in each cave
        var local = new List<Vector3> { new Vector3(cx, a.z0 + 3, 4f) };
        var openCells = new List<Vector3>(); // v0.45: pick from the floor, not the whole box (most of it is rock now)
        for (int i = 0; i < lay.nx; i++) for (int j = 0; j < lay.nz; j++) if (lay.OpenCell(i, j)) openCells.Add(lay.At(i + 0.5f, j + 0.5f));
        bool Spot(float r, out Vector3 p)
        {
            for (int i = 0; i < 600; i++)
            {
                p = openCells[rng.Next(openCells.Count)] + new Vector3(R(-0.45f, 0.45f), 0, R(-0.45f, 0.45f));
                if (!lay.Clear(p, r + 0.8f)) continue;
                bool ok = true;
                foreach (var q in local) if ((q.x - p.x) * (q.x - p.x) + (q.y - p.z) * (q.y - p.z) < (q.z + r + 0.8f) * (q.z + r + 0.8f)) { ok = false; break; }
                if (!ok) continue;
                local.Add(new Vector3(p.x, p.z, r));
                return true;
            }
            p = Vector3.zero;
            return false;
        }
        void Vein(Res res, int n, int amt)
        {
            for (int i = 0; i < n; i++)
            {
                if (!Spot(1f, out var p)) return;
                if (res == Res.Crystal) { CrystalNode(p, a.zone); var cn = ResourceNode.All[ResourceNode.All.Count - 1]; cn.maxAmount = cn.amount = 4; }
                else NodeAt(a.zone, res, amt, 0.9f, p, res == Res.Scrap ? (System.Func<Transform, Transform>)(t => Models.ScrapPile(t)) : res == Res.Stone ? t => Models.Rock(t) : t => Models.OreRock(t, res), false, 1f);
            }
        }
        void Glow(int n, Color c)
        {
            for (int i = 0; i < n; i++)
            {
                if (!Spot(0.6f, out var p)) return;
                for (int m = 0; m < 4; m++)
                {
                    var q = p + new Vector3(R(-0.5f, 0.5f), 0, R(-0.5f, 0.5f));
                    float h = R(0.15f, 0.35f);
                    Art.P(PrimitiveType.Cylinder, Root, q + Vector3.up * h / 2, new Vector3(0.06f, h / 2, 0.06f), Art.Hex("#D8D0C0"));
                    Art.P(PrimitiveType.Sphere, Root, q + Vector3.up * h, new Vector3(0.28f, 0.12f, 0.28f), c, false, 1.6f);
                }
                Art.PointLight(Root, p + Vector3.up * 0.6f, c, 6f, 1.1f);
            }
        }
        void CaveCache(string label, Res main)
        {
            if (!Spot(1f, out var p)) { p = lay.RandomOpen(() => (float)rng.NextDouble(), 1.2f); local.Add(new Vector3(p.x, p.z, 1f)); } // crates (and the keycard) always get a spot
            var c = Art.Node("Cache", Root, p);
            Models.Crate(c, Art.Hex("#6A5A45"));
            var k = c.gameObject.AddComponent<Cache>();
            k.id = id + "_cache" + local.Count; k.label = label; k.main = main; k.lid = c.GetChild(2);
        }
        void Spawn(EnemyKind kind, int n) { for (int i = 0; i < n; i++) { a.pop.Add(kind); if (Spot(0.8f, out var p)) Enemy.Spawn(kind, p, a.zone, false); } }
        void Props(params (float u, float v, float yaw, int kind)[] list)
        {
            var root = Art.Node("Cave props", Root, Vector3.zero);
            foreach (var pr in list) { var p = lay.At(pr.u, pr.v); MineProps(root, p, pr.yaw, pr.kind); local.Add(new Vector3(p.x, p.z, 1.5f)); }
        }

        switch (id)
        {
            case "oldmine":
                MineTimbers(lay, R);
                foreach (var u in MineStructures(lay)) local.Add(u);
                Props((15.6f, 7.6f, 0, 1), (5.2f, 16.8f, 30, 0), (35.6f, 25.6f, -90, 2), (13.5f, 26.5f, 30, 1), (27.5f, 35.2f, 0, 0),
                      (4.2f, 46.6f, 0, 3), (31.6f, 49f, 0, 1), (14.6f, 56.2f, 0, 2));
                CaveCache("old mining crate", Res.Iron); CaveCache("old mining crate", Res.Coal);
                Vein(Res.Iron, 7, 9); Vein(Res.Coal, 7, 9); Vein(Res.Copper, 3, 8); Vein(Res.Stone, 4, 8);
                Glow(3, Art.Hex("#6FE3D0"));
                Spawn(EnemyKind.CaveBat, 6);
                break;
            case "metro":
                // the station's platform, tracks, pillars, ticket hall and service rooms; an old subway car on the tracks
                MetroFittings(a, lay);
                foreach (var v in new[] { 15f, 21f, 27f, 33f, 39f, 45f }) local.Add(new Vector3(lay.At(11.5f, v).x, lay.At(11.5f, v).z, 1f));
                local.Add(new Vector3(lay.At(20f, 10f).x, lay.At(20f, 10f).z, 3f));
                foreach (var v in new[] { 20f, 33f, 41f }) local.Add(new Vector3(lay.At(14.2f, v).x, lay.At(14.2f, v).z, 1.2f));
                var car = Art.Node("Subway car", Root, lay.At(3.5f, 30f));
                Art.P(PrimitiveType.Cube, car, new Vector3(0, 1.4f, 0), new Vector3(2.6f, 2.4f, 9f), Art.Hex("#9AA3AD"), true);
                Art.P(PrimitiveType.Cube, car, new Vector3(1.32f, 1.7f, 0), new Vector3(0.04f, 0.6f, 7.5f), Art.Hex("#2A3440"));
                Art.P(PrimitiveType.Cube, car, new Vector3(0, 2.62f, 0), new Vector3(2.7f, 0.06f, 9.1f), Art.Hex("#C0392B"));
                local.Add(new Vector3(lay.At(3.5f, 30f).x, lay.At(3.5f, 30f).z, 5f));
                if (!Spot(1.2f, out var pp)) pp = lay.RandomOpen(() => (float)rng.NextDouble(), 1.2f); // v0.45: before the veins and crates, and never left out
                AddSurvivor("priya", "Priya", pp, false, null, 2, 3, 0, 4,
                    new[] { "Stay back, I- oh. You're human. I'm Priya, I was a nurse at the city hospital.", "I've been hiding down here for weeks. Bring me 3 Bandages and I'll keep your people patched up." },
                    "Bring 3 Bandages", () => G.S.items[(int)Item.Bandage] >= 3, () => G.S.items[(int)Item.Bandage] -= 3);
                CaveCache("maintenance locker", Res.Copper); CaveCache("lost luggage", Res.Scrap);
                Vein(Res.Copper, 7, 9); Vein(Res.Coal, 4, 8); Vein(Res.Scrap, 5, 9); Vein(Res.Iron, 3, 8); Vein(Res.Gold, 1, 6);
                Glow(4, Art.Hex("#9AE36F"));
                Spawn(EnemyKind.CaveBat, 4); Spawn(EnemyKind.Crawler, 3);
                break;
            default: // crystal mine
                CrystalCaveDressing(lay, R);
                local.Add(new Vector3(lay.At(20f, 32f).x, lay.At(20f, 32f).z, 2.2f));
                CaveCache("crystal-crusted chest", Res.Gold);
                Vein(Res.Gold, 6, 8); Vein(Res.Crystal, 6, 4); Vein(Res.Iron, 3, 8);
                Glow(5, Art.Hex("#C77DFF"));
                for (int i = 0; i < 10; i++) if (Spot(0.5f, out var cp)) Art.P(PrimitiveType.Cube, Root, cp + Vector3.up * 0.6f, new Vector3(0.35f, R(0.8f, 1.8f), 0.35f), new Vector3(R(-20, 20), R(0, 90), R(-20, 20)), Models.Crystal, false, 1.2f);
                Spawn(EnemyKind.Crawler, 5); Spawn(EnemyKind.CaveBat, 3);
                break;
        }
        rng = mainRng;
    }

    // scenery past the edges of the map (you can't walk there; it just makes the world feel bigger)
    void EdgeScenery()
    {
        var root = Art.Node("Edge scenery", Root, Vector3.zero);
        EdgeBig.Clear();
        bool Clear(Vector3 p)
        {
            foreach (var r in noScenery) if (p.x > r.x0 && p.x < r.x1 && p.z > r.z0 && p.z < r.z1) return false;
            return true;
        }
        for (int side = -1; side <= 1; side += 2)
        {
            for (float z = -30; z < WorldEnd + 30; z += 3.2f)
            {
                int zone = ZoneAt(Mathf.Clamp(z, 0, WorldEnd - 1));
                for (int lane = 0; lane < 7; lane++)
                {
                    float x = side * (HalfW + 2.5f + lane * 5f + R(-1.2f, 1.2f));
                    var p = new Vector3(x, 0, z + R(-1.4f, 1.4f));
                    if (!Clear(p)) continue;
                    if (z < 0 && Mathf.Abs(x) < HalfW) continue;
                    EdgeThing(root, zone, p, lane, side);
                }
            }
        }
        // behind camp (south edge) a strip of woods too
        for (float x = -HalfW; x <= HalfW; x += 3.4f)
            for (int row = 0; row < 4; row++)
            {
                var p = new Vector3(x + R(-1, 1), 0, -8.5f - row * 4.2f + R(-1, 1));
                if (Mathf.Abs(p.x) < 5f && row < 1) continue; // the road out
                EdgeThing(root, 0, p, row, 0);
            }
        // water
        Pond(root, new Vector3(-HalfW - 16, 0, 12), 9f, 6f, Art.Hex("#4F8FBF"));      // suburb pond
        River(root, 1, Art.Hex("#4A86B0"));                                             // forest river
        Pond(root, new Vector3(-HalfW - 20, 0, 290), 8f, 6f, Art.Hex("#7A55A8"), 0.8f); // glowing hollow pool
        Pond(root, new Vector3(HalfW + 18, 0, 230), 10f, 7f, Art.Hex("#BFE3F2"));     // frozen lake
    }

    public static readonly string[] HillKeys = { "HillSuburb", "HillForest", "HillCity", "HillFrozen", "HillHollow", "HillCoast" };
    // a steady 0..1 number for a spot (for picking looks without touching the world's random numbers)
    public static float Hash(Vector3 p) => Mathf.Repeat(Mathf.Sin(p.x * 12.9898f + p.z * 78.233f) * 43758.5453f, 1f);

    // a model for something with no blocks behind it (a boulder past the edge). false if there's no model
    static bool Lone(Transform t, string key, float h, float w)
        => NewArt.Box(t, key, Vector3.zero, new Vector3(w, h, w), Hash(t.position) * 360f, NewArt.Fit.Longest) != null;

    void EdgeThing(Transform root, int zone, Vector3 p, int lane, int side)
    {
        float roll = (float)rng.NextDouble();
        // big low hills further out, trees and rocks nearer
        if (lane >= 4 && roll < 0.4f)
        {
            Color hill = zone == 3 ? Art.Hex("#E8EEF2") : zone == 4 ? Art.Hex("#4E4560") : zone == 2 ? Art.Hex("#7E8278") : zone == 1 ? Art.Hex("#4C8A3E") : Art.Hex("#6FA34A");
            var hs = new Vector3(R(9, 15), R(3, 7), R(9, 15));
            // v0.27: a hill model (or now and then a cliff) in place of the sphere. Picked from the spot, not the rng,
            // so the rest of the world lands where it always did
            float pick = Hash(p);
            string hk = pick < 0.12f && zone != 4 ? "Cliff" : HillKeys[Mathf.Clamp(zone, 0, HillKeys.Length - 1)];
            var hb = hk == "Cliff" ? new Vector3(hs.x * 0.6f, hs.y * 1.1f, hs.z * 0.45f) : new Vector3(hs.x, hs.y * 0.5f, hs.z);
            // v0.44 playtest: a hill just outside a side area reached into it and you could walk into it. The model is
            // turned any way, so it can reach half its longest side
            float reach = 0.5f * Mathf.Max(hb.x, hb.z);
            if (Reaches(p, reach)) return;
            EdgeBig.Add(new Vector4(p.x, p.z, reach, 0));
            if (NewArt.Box(root, hk, p, hb, pick * 360f, NewArt.Fit.Longest) != null) return;
            Art.P(PrimitiveType.Sphere, root, p, hs, hill);
            return;
        }
        var t = Art.Node("Edge", root, p);
        t.localEulerAngles = new Vector3(0, R(0, 360), 0);
        t.localScale = Vector3.one * R(1.0f, 1.6f);
        switch (zone)
        {
            case 0:
                // an old house nobody came back to (not where it would stand in a side area: you walked through its walls)
                if (roll < 0.65f && lane >= 2 && Hash(p) < 0.05f && !Reaches(p, 2.5f * 1.45f * t.localScale.x) && Lone(t, "RuinedHouse", 4.2f, 5f)) { EdgeBig.Add(new Vector4(p.x, p.z, 2.5f * 1.45f * t.localScale.x, 1)); break; }
                if (roll < 0.65f) Models.RoundTree(t, false);
                else if (roll < 0.85f) Models.PineTree(t, false);
                else if (lane < 1 ? !Lone(t, "RockCluster", 0.9f, 1.4f) : !Lone(t, "MossBoulder", 1.6f, 2.2f)) Models.Rock(t);
                break;
            case 1:
                if (roll < 0.85f) Models.PineTree(t, false);
                else if (lane < 1 || !Lone(t, "MossBoulder", 1.8f, 2.4f)) Models.Rock(t);
                break;
            case 2:
                if (roll < 0.3f && lane >= 1)
                {
                    var bs = new Vector3(R(5, 8), R(6, 16), R(5, 8)); float brot = R(0, 20);
                    float breach = 0.5f * Mathf.Sqrt(bs.x * bs.x + bs.z * bs.z);
                    if (Reaches(p, breach)) Models.ScrapPile(t); // (a block reaching into the rail yard had no walls to stop you)
                    else { EdgeBig.Add(new Vector4(p.x, p.z, breach, 2)); Models.Building(root, p, bs, brot, false, Hash(p) < 0.35f ? "ApartmentRuin" : "CityBuilding"); }
                }
                else if (roll < 0.6f) Models.ScrapPile(t);
                else if (roll < 0.8f) Models.DeadTree(t);
                else Models.Rock(t);
                break;
            case 3:
                if (lane >= 1 && Hash(p) < 0.05f && !Reaches(p, 1.8f * 1.45f * t.localScale.x) && Lone(t, "MineEntrance", 3.2f, 3.6f)) { EdgeBig.Add(new Vector4(p.x, p.z, 1.8f * 1.45f * t.localScale.x, 3)); break; } // an old mine adit in the hillside
                if (roll < 0.6f) Models.SnowPine(t, false); else Models.SnowRock(t);
                break;
            default:
                if (roll < 0.45f) Models.Spire(t, false, false);
                else if (roll < 0.7f) { if (!Lone(t, "CrystalTree", 3.4f, 2.6f)) Models.Spire(t, false, false); }
                else if (roll < 0.85f || !Lone(t, "CrystalRock", 1.4f, 1.6f))
                {
                    Models.CrystalCluster(t);
                    // v0.46 (deep check): 130 crystal clusters past the Hollow's edges each had their own point light. Their glow
                    // stays; only about one in eight keeps a light, so nearby things aren't lit by a crowd of lights that pop in and
                    // out of per-pixel lighting as the camera moves (and the GPU doesn't redraw them for each one)
                    if (Hash(p + new Vector3(3.1f, 0, 7.7f)) > 0.125f) foreach (var l in t.GetComponentsInChildren<Light>(true)) Object.Destroy(l.gameObject);
                }
                break;
        }
    }

    void Pond(Transform root, Vector3 c, float rx, float rz, Color water, float glow = 0f)
    {
        Art.P(PrimitiveType.Cylinder, root, c + Vector3.up * 0.02f, new Vector3(rx * 2 + 1.6f, 0.03f, rz * 2 + 1.6f), Art.Hex("#8C7A5A")); // muddy bank
        Art.P(PrimitiveType.Cylinder, root, c + Vector3.up * 0.04f, new Vector3(rx * 2, 0.03f, rz * 2), water, false, glow);
        Art.P(PrimitiveType.Cylinder, root, c + Vector3.up * 0.06f, new Vector3(rx * 1.2f, 0.02f, rz * 1.2f), Color.Lerp(water, Color.white, 0.15f), false, glow); // v0.46: its top was level with the pond's and flickered
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            var reed = Art.Node("Reeds", root, c + new Vector3(Mathf.Sin(a) * (rx + 0.6f), 0, Mathf.Cos(a) * (rz + 0.6f)));
            Art.P(PrimitiveType.Cylinder, reed, new Vector3(0, 0.3f, 0), new Vector3(0.08f, 0.3f, 0.08f), Art.Hex("#6B8E3A")); // reeds
            NewArt.Apply(reed, "Reeds", NewArt.Fit.Height, scale: 1.8f);
        }
    }

    // a little pond you can fish in
    void FishPond(Vector3 p, float rx, float rz, Color water)
    {
        Pond(Root, p, rx, rz, water);
        var fs = Art.Node("Fishing spot", Root, p).gameObject.AddComponent<FishingSpot>();
        fs.range = Mathf.Max(rx, rz) + 1.2f;
    }

    // a river running along the outside of the forest, on the side without a side area
    void River(Transform root, int zone, Color water)
    {
        float x = HalfW + 14f;
        for (float z = zone * ZoneLen - 4; z < (zone + 1) * ZoneLen + 4; z += 4f)
        {
            float wob = Mathf.Sin(z * 0.15f) * 3f;
            Art.P(PrimitiveType.Cube, root, new Vector3(x + wob, 0.03f, z), new Vector3(10f, 0.03f, 4.6f), Art.Hex("#8C7A5A"));
            Art.P(PrimitiveType.Cube, root, new Vector3(x + wob, 0.045f, z), new Vector3(7.5f, 0.03f, 4.6f), water);
            Art.P(PrimitiveType.Cube, root, new Vector3(x + wob + 0.8f, 0.055f, z), new Vector3(2.4f, 0.02f, 3.2f), Color.Lerp(water, Color.white, 0.18f));
        }
    }

    // expedition places: each its own little map, far off to the side (like the caves, but in daylight).
    // You get there from the Expedition Table and leave by the truck you came in.
    public const float ExpX = 520f;
    void BuildExpeditions()
    {
        for (int i = 0; i < Data.Expeditions.Count; i++) BuildExpedition(Data.Expeditions[i], i);
    }

    public static readonly List<Box> ExpLanes = new List<Box>();
    // each expedition map's trail (segments in local metres: x from the west wall, z from the south wall; the
    // maps are 50 x 52, the truck waits at x 28.5, z 3): up the middle to the main place, across, back down the
    // east side and along the south edge to the truck
    public static (float ax, float az, float bx, float bz)[] ExpTrails(string id)
    {
        float cross = id == "farmhouse" ? 32f : id == "campground" ? 26f : id == "mall" ? 32f : id == "checkpoint" ? 34f : 28.5f;
        var segs = new List<(float, float, float, float)>
        {
            (25f, 6f, 25f, cross),                            // up the middle
            (id == "farmhouse" || id == "checkpoint" ? 12f : 25f, cross, 46f, cross), // across (west to the barn / the tower first)
            (46f, cross, 46f, 7f),                            // back down the east side
            (46f, 7f, 28f, 7f),                               // and along to the truck
        };
        if (id == "campground") { segs.Add((25f, 15f, 15f, 15f)); segs.Add((15f, 15f, 15f, 20f)); } // a spur to the fishing dock
        return segs.ToArray();
    }

    void BuildExpedition(ExpeditionDef d, int index)
    {
        if (index == 0) ExpLanes.Clear();
        int firstLane = ExpLanes.Count;
        float W = 50, L = 52, x0 = ExpX + index * 80, z0 = d.zone * ZoneLen + 8;
        var a = new Area { id = "exp_" + d.id, name = d.name, zone = d.zone, cave = true, lit = true, x0 = x0, x1 = x0 + W, z0 = z0, z1 = z0 + L };
        float cx = x0 + W / 2;
        a.inside = new Vector3(cx, 0, z0 + 5f);
        a.outside = spots.TryGetValue("scout", out var tableFront) ? tableFront : BaseCenter; // back home: in front of the Expedition Table
        Areas.Add(a);

        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.52f - index * 0.01f, z0 + L / 2), new Vector3(W + 150, 1, L + 150), d.ground * 0.85f).name = "Expedition surroundings " + d.id;
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.48f, z0 + L / 2), new Vector3(W, 1, L), d.ground, true).name = "Ground " + d.name;
        Wall(new Vector3(a.x0 - 0.5f, 2, z0 + L / 2), new Vector3(1, 4, L + 2));
        Wall(new Vector3(a.x1 + 0.5f, 2, z0 + L / 2), new Vector3(1, 4, L + 2));
        Wall(new Vector3(cx, 2, z0 - 0.5f), new Vector3(W + 2, 4, 1));
        Wall(new Vector3(cx, 2, a.z1 + 0.5f), new Vector3(W + 2, 4, 1));
        // a thick border so it looks like a place, not a box
        for (float t = 0; t < 2 * (W + L); t += 4.2f)
        {
            Vector3 p = t < W ? new Vector3(x0 + t, 0, z0 - 1.5f) : t < W + L ? new Vector3(a.x1 + 1.5f, 0, z0 + t - W) : t < 2 * W + L ? new Vector3(a.x1 - (t - W - L), 0, a.z1 + 1.5f) : new Vector3(x0 - 1.5f, 0, a.z1 - (t - 2 * W - L));
            for (int row = 0; row < 2; row++)
            {
                var q = p + (p - new Vector3(cx, 0, z0 + L / 2)).normalized * (row * 3.6f) + new Vector3(R(-1, 1), 0, R(-1, 1));
                var e = Art.Node("Edge", Root, q);
                e.localScale = Vector3.one * R(1.1f, 1.6f);
                e.localEulerAngles = new Vector3(0, R(0, 360), 0);
                if (d.id == "radio") { if (rng.NextDouble() < 0.6) Models.SnowPine(e, false); else Models.SnowRock(e); }
                else if (d.id == "mall" || d.id == "checkpoint") { if (rng.NextDouble() < 0.5) Models.DeadTree(e); else Models.Rock(e); }
                else if (d.id == "campground") Models.PineTree(e, false);
                else Models.RoundTree(e, false);
            }
        }

        // the truck you came in: walk up to it to head home
        var truck = Art.Node("Truck", Root, new Vector3(cx + 3.5f, 0, z0 + 3f));
        Models.Car(truck, Vector3.zero, 90, Art.Hex("#5E7A52"), "PickupTruck");
        var door = truck.gameObject.AddComponent<CaveDoor>();
        door.area = a; door.enter = false; door.home = true; door.range = 3.2f;

        var local = new List<Vector3> { new Vector3(cx, z0 + 4f, 5.5f) }; // keep the arrival spot and the truck clear
        bool Spot(float r, out Vector3 p)
        {
            for (int i = 0; i < 80; i++)
            {
                p = new Vector3(R(x0 + 2 + r, a.x1 - 2 - r), 0, R(z0 + 2 + r, a.z1 - 2 - r));
                bool ok = true;
                foreach (var q in local) if ((q.x - p.x) * (q.x - p.x) + (q.y - p.z) * (q.y - p.z) < (q.z + r + 0.8f) * (q.z + r + 0.8f)) { ok = false; break; }
                if (!ok) continue;
                local.Add(new Vector3(p.x, p.z, r));
                return true;
            }
            p = Vector3.zero;
            return false;
        }
        void Hold(Vector3 c, float r) => local.Add(new Vector3(c.x, c.z, r));
        void N(int n, Res res, int amt, float r, System.Func<Transform, Transform> model, bool berries = false, float scale = 1f)
        {
            for (int i = 0; i < n; i++) if (Spot(r, out var p)) NodeAt(d.zone, res, amt, r, p, model, berries, scale);
        }
        void Spawn(EnemyKind k, int n) { for (int i = 0; i < n; i++) { a.pop.Add(k); if (Spot(0.8f, out var p)) Enemy.Spawn(k, p, d.zone, false); } }
        void Stash(string label, Res main, Color c)
        {
            if (!Spot(1f, out var p)) return;
            var t = Art.Node("Cache", Root, p);
            Models.Crate(t, c);
            var k = t.gameObject.AddComponent<Cache>();
            k.id = a.id + "_cache" + local.Count; k.label = label; k.main = main; k.lid = t.GetChild(2);
        }
        // everything added to Root since mark goes into one group, and a model takes its place (v0.27)
        Transform Swap(int mark, string key, NewArt.Fit fit = NewArt.Fit.Height, float scale = 1f)
        {
            var g = Art.Node("place " + key, Root, Vector3.zero);
            var kids = new List<Transform>();
            for (int i = mark; i < Root.childCount; i++) if (Root.GetChild(i) != g) kids.Add(Root.GetChild(i));
            foreach (var k in kids) k.SetParent(g, true);
            NewArt.Apply(g, key, fit, scale: scale);
            return g;
        }
        // a solid box: blocks you (collider) and enemies / shots (obstacle box)
        void Box(Vector3 p, Vector3 size, Color c)
        {
            Art.P(PrimitiveType.Cube, Root, p + Vector3.up * size.y / 2, size, c, true);
            Obstacles.Add(Art.Node("solid", Root, p), Vector3.zero, size.x / 2, size.z / 2);
        }

        // v0.40: a dirt trail that loops from the truck to the main place and back, kept clear of everything
        // random (trees, rocks, crates, enemies start off it). Local spots: x from the west wall, z from the south wall.
        var trail = ExpTrails(d.id);
        Color tc = Color.Lerp(d.ground, Art.Hex("#8C7350"), 0.55f);
        foreach (var (ax, az, bx, bz) in trail)
        {
            float lx0 = x0 + Mathf.Min(ax, bx) - 1.5f, lx1 = x0 + Mathf.Max(ax, bx) + 1.5f, lz0 = z0 + Mathf.Min(az, bz) - 1.5f, lz1 = z0 + Mathf.Max(az, bz) + 1.5f;
            Art.P(PrimitiveType.Cube, Root, new Vector3((lx0 + lx1) / 2, 0.03f, (lz0 + lz1) / 2), new Vector3(lx1 - lx0, 0.02f, lz1 - lz0), tc).name = "Trail";
            ExpLanes.Add(new Box { x0 = lx0, x1 = lx1, z0 = lz0, z1 = lz1 });
            float len = Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(bz - az));
            for (float t = 0; t <= len + 0.01f; t += 2f)
                Hold(new Vector3(x0 + Mathf.Lerp(ax, bx, len > 0 ? t / len : 0), 0, z0 + Mathf.Lerp(az, bz, len > 0 ? t / len : 0)), 1.4f);
        }

        switch (d.id)
        {
            case "farmhouse":
            {
                var barn = new Vector3(x0 + 12, 0, a.z1 - 12);
                Hold(barn, 6.5f);
                int m0 = Root.childCount;
                Box(barn, new Vector3(8, 4.2f, 6), Art.Hex("#A8432F"));
                Art.P(PrimitiveType.Cube, Root, barn + new Vector3(0, 4.6f, 0), new Vector3(8.4f, 2.6f, 2.6f), new Vector3(45, 0, 0), Art.Hex("#5E3A2C"));
                Art.P(PrimitiveType.Cube, Root, barn + new Vector3(0, 1.4f, -3.02f), new Vector3(2.6f, 2.8f, 0.06f), Art.Hex("#F2E8D5"));
                Art.P(PrimitiveType.Cube, Root, barn + new Vector3(0, 1.4f, -3.05f), new Vector3(2.2f, 2.4f, 0.06f), Art.Hex("#7A3324"));
                Swap(m0, "Farmhouse", NewArt.Fit.Longest);
                var house = new Vector3(a.x1 - 12, 0, a.z1 - 11);
                Hold(house, 5.5f);
                m0 = Root.childCount;
                Box(house, new Vector3(7, 3f, 5.5f), Art.Hex("#E6D3B3"));
                Art.P(PrimitiveType.Cube, Root, house + new Vector3(0, 3.6f, 0), new Vector3(7.4f, 1.2f, 6f), Art.Hex("#6A4A3A"));
                Art.P(PrimitiveType.Cube, Root, house + new Vector3(0, 1f, -2.78f), new Vector3(1f, 2f, 0.06f), Models.DarkWood);
                Swap(m0, "HouseUpgraded", NewArt.Fit.Longest);
                // two fields: wheat and greens
                for (int f = 0; f < 2; f++)
                {
                    var fc = new Vector3(x0 + 13 + f * 24, 0, z0 + 20);
                    Hold(fc, 6f);
                    Art.P(PrimitiveType.Cube, Root, fc + Vector3.up * 0.04f, new Vector3(10, 0.08f, 8), Art.Hex("#7A5A3A"));
                    for (int r = 0; r < 6; r++)
                        for (int c = 0; c < 8; c++)
                            Art.P(PrimitiveType.Cube, Root, fc + new Vector3(-4.2f + c * 1.2f, 0.3f, -3.2f + r * 1.3f), new Vector3(0.3f, R(0.4f, 0.7f), 0.3f), f == 0 ? Art.Hex("#D9B84A") : Art.Hex("#6FAF45"));
                }
                for (int h = 0; h < 5; h++) if (Spot(0.9f, out var hp)) Art.P(PrimitiveType.Cylinder, Root, hp + Vector3.up * 0.55f, new Vector3(1.1f, 0.55f, 1.1f), new Vector3(90, R(0, 180), 0), Art.Hex("#E0C36A"), true);
                for (int h = 0; h < 6; h++) if (Spot(0.3f, out var cp)) { Art.P(PrimitiveType.Sphere, Root, cp + Vector3.up * 0.25f, new Vector3(0.35f, 0.3f, 0.45f), Color.white); Art.P(PrimitiveType.Cube, Root, cp + new Vector3(0, 0.45f, 0.18f), new Vector3(0.06f, 0.1f, 0.08f), Art.Hex("#D8432F")); }
                N(6, Res.Wood, 7, 0.9f, t => Models.RoundTree(t), false, 1.1f);
                N(8, Res.Wood, 4, 0.6f, t => Models.BerryBush(t), true);
                N(6, Res.Fiber, 6, 0.5f, t => Models.FiberBush(t));
                N(3, Res.Stone, 6, 0.9f, t => Models.Rock(t));
                Spawn(EnemyKind.Boar, 3); Spawn(EnemyKind.Wolf, 2);
                Stash("feed sack", Res.Fiber, Art.Hex("#B5A070")); Stash("tool chest", Res.Wood, Art.Hex("#8A5A3A"));
                AddSurvivor("jonah", "Jonah", barn + new Vector3(2.5f, 0, -5f), false, null, 5, 2, 3, 2,
                    new[] { "Easy there, the chickens spook. Name's Jonah. This farm's been in my family forty years.", "Can't leave on an empty stomach. Bring me 2 Hearty Stews for the road and I'll come with you." },
                    "Bring 2 Hearty Stews", () => G.S.items[(int)Item.Stew] >= 2, () => G.S.items[(int)Item.Stew] -= 2);
                break;
            }
            case "campground":
            {
                var lake = new Vector3(x0 + 14, 0, z0 + 30);
                Hold(lake, 10f);
                Pond(Root, lake, 9f, 7f, Art.Hex("#4A86B0"));
                var dock = Art.Node("Dock", Root, lake + new Vector3(0, 0, -7.6f));
                Art.P(PrimitiveType.Cube, dock, new Vector3(0, 0.12f, 0.8f), new Vector3(1.4f, 0.08f, 2.6f), Models.Wood);
                dock.gameObject.AddComponent<FishingSpot>().range = 2.6f;
                // v0.44: deck level with the walkway block (fitted by length it stood on its posts, the deck 0.6 m over the ground you walk on)
                { var dk = NewArt.Shown(dock); if (NewArt.Box(dock, "Dock", new Vector3(0, -0.71f, 0.8f), new Vector3(1.25f, 1.08f, 2.6f), 0, NewArt.Fit.Stretch) != null) NewArt.Hide(dk); }
                for (int c = 0; c < 2; c++)
                {
                    var cab = new Vector3(a.x1 - 10, 0, z0 + 18 + c * 16);
                    Hold(cab, 4.5f);
                    int mc = Root.childCount;
                    Box(cab, new Vector3(5, 2.8f, 4), Art.Hex("#8A5A3A"));
                    Art.P(PrimitiveType.Cube, Root, cab + new Vector3(0, 3.3f, 0), new Vector3(5.4f, 1f, 4.6f), Art.Hex("#4A5A3A"));
                    var cg = Swap(mc, "CampCabin", NewArt.Fit.Longest);
                    // v0.41: the model's door is on +z: the north cabin turns round to face the trail between them
                    var cm = cg.Find("model CampCabin");
                    if (c == 1 && cm != null) { var turn = Quaternion.Euler(0, 180, 0); cm.position = cab + turn * (cm.position - cab); cm.rotation = turn * cm.rotation; }
                }
                for (int t = 0; t < 4; t++) if (Spot(1.6f, out var tp)) { var tn = Art.Node("Tent", Root, tp); tn.localEulerAngles = new Vector3(0, R(0, 360), 0); Models.Tent(tn); }
                for (int t = 0; t < 2; t++) if (Spot(1.4f, out var pt)) Models.PicnicTable(Root, pt, R(0, 180));
                if (Spot(1.2f, out var fp)) Models.Campfire(Root, fp);
                N(8, Res.Wood, 8, 0.9f, t => Models.PineTree(t), false, 1.15f);
                N(5, Res.Stone, 6, 0.9f, t => Models.Rock(t));
                N(4, Res.Fiber, 6, 0.5f, t => Models.FiberBush(t));
                N(4, Res.Wood, 4, 0.6f, t => Models.BerryBush(t), true);
                Spawn(EnemyKind.Wolf, 4);
                Stash("camping cooler", Res.Fiber, Art.Hex("#4F7CAC")); Stash("ranger box", Res.Wood, Art.Hex("#6A7A4A"));
                break;
            }
            case "mall":
            {
                var mall = new Vector3(cx, 0, a.z1 - 9);
                Hold(mall, 14f);
                MallArt.Front(Root, mall, new Vector3(34, 9, 10)); // v0.36: old block style, like the camp houses
                Obstacles.Add(Art.Node("solid", Root, mall), Vector3.zero, 17f, 5f);
                // the service stairs down to the Mall Basement (v0.17): a 3-level bunker with a green-keycard vault on each level
                var stair = Art.Node("Basement stairs", Root, mall + new Vector3(9f, 0, -6.6f));
                MallArt.BasementStairs(stair); // v0.36: a real stairwell (it used to be a dark grate on the ground)
                var mallEntry = BuildDungeon("mall", "Mall Basement", 3, Art.Hex("#4A4C50"), Art.Hex("#8A8C90"), new[] { EnemyKind.Raider, EnemyKind.Mutant, EnemyKind.RaiderArcher }, 2,
                    stair.position + new Vector3(0, 0, -1.8f), 2, EnemyKind.RaiderBrute, Item.KeycardGreen);
                Stairs(stair, mallEntry, "Go down to the Mall Basement", null, null);
                Art.P(PrimitiveType.Cube, Root, new Vector3(cx, 0.02f, z0 + 22), new Vector3(W - 8, 0.03f, 22), Art.Hex("#5A5C60"));
                for (int l = 0; l < 7; l++) Art.P(PrimitiveType.Cube, Root, new Vector3(x0 + 8 + l * 5.5f, 0.04f, z0 + 22), new Vector3(0.15f, 0.02f, 4f), Color.white);
                for (int c = 0; c < 6; c++) if (Spot(1.8f, out var cp)) Models.Car(Root, cp, R(0, 360), new[] { Art.Hex("#7A7A7A"), Art.Hex("#A05A3A"), Art.Hex("#3A5A7A") }[c % 3]);
                for (int c = 0; c < 5; c++) if (Spot(0.5f, out var sp)) { var cart = Art.Node("Cart", Root, sp); cart.localEulerAngles = new Vector3(0, R(0, 360), 0); Art.P(PrimitiveType.Cube, cart, new Vector3(0, 0.6f, 0), new Vector3(0.6f, 0.5f, 0.9f), Art.Hex("#B8C0C8")); Art.P(PrimitiveType.Cube, cart, new Vector3(0, 0.2f, 0), new Vector3(0.5f, 0.05f, 0.8f), Art.Hex("#8C99A6")); }
                N(10, Res.Scrap, 7, 0.9f, t => Models.ScrapPile(t), false, 1.1f);
                N(3, Res.Copper, 7, 0.9f, t => Models.OreRock(t, Res.Copper));
                N(3, Res.Fiber, 5, 0.5f, t => Models.FiberBush(t));
                Spawn(EnemyKind.Raider, 3); Spawn(EnemyKind.Mutant, 2); Spawn(EnemyKind.RaiderArcher, 1);
                Stash("checkout till", Res.Scrap, Art.Hex("#7A7A7A")); Stash("storeroom crate", Res.Fiber, Art.Hex("#A0703F")); Stash("electronics box", Res.Copper, Art.Hex("#3D3D3D"));
                break;
            }
            case "checkpoint":
            {
                var tower = new Vector3(x0 + 12, 0, a.z1 - 14);
                Hold(tower, 3.5f);
                int mt = Root.childCount;
                for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Art.P(PrimitiveType.Cube, Root, tower + new Vector3(sx * 1.3f, 2.5f, sz * 1.3f), new Vector3(0.25f, 5f, 0.25f), Models.DarkWood, true);
                Art.P(PrimitiveType.Cube, Root, tower + Vector3.up * 5f, new Vector3(3.4f, 0.2f, 3.4f), Models.Wood);
                Art.P(PrimitiveType.Cube, Root, tower + Vector3.up * 6.6f, new Vector3(3.6f, 0.15f, 3.6f), Art.Hex("#4E5A3A"));
                Swap(mt, "Checkpoint", NewArt.Fit.Height);
                // sandbag lines and a barrier across the road
                for (int k = 0; k < 3; k++) if (Spot(3f, out var bp)) Box(bp, new Vector3(5.5f, 0.9f, 0.9f), Art.Hex("#B8A57A"));
                var bar = new Vector3(cx, 0, z0 + 26);
                Hold(bar, 4f);
                for (int s2 = -1; s2 <= 1; s2 += 2) Art.P(PrimitiveType.Cube, Root, bar + new Vector3(s2 * 3f, 0.6f, 0), new Vector3(0.3f, 1.2f, 0.3f), Art.Hex("#3D3D3D"));
                for (int st = 0; st < 6; st++) Art.P(PrimitiveType.Cube, Root, bar + new Vector3(-2.5f + st, 1.1f, 0), new Vector3(1f, 0.25f, 0.15f), st % 2 == 0 ? Art.Hex("#D8432F") : Color.white);
                var truck2 = new Vector3(a.x1 - 10, 0, a.z1 - 12);
                Hold(truck2, 4f);
                Models.Car(Root, truck2, 20, Art.Hex("#55603F"), "PickupTruck");
                for (int c = 0; c < 4; c++) if (Spot(0.7f, out var crp)) Models.Barrel(Root, crp, Art.Hex("#55603F"));
                N(6, Res.Scrap, 7, 0.9f, t => Models.ScrapPile(t));
                N(4, Res.Iron, 8, 0.9f, t => Models.OreRock(t, Res.Iron));
                N(2, Res.Copper, 8, 0.9f, t => Models.OreRock(t, Res.Copper));
                Spawn(EnemyKind.Raider, 3); Spawn(EnemyKind.RaiderArcher, 2); Spawn(EnemyKind.RaiderBrute, 1);
                Stash("ammo crate", Res.Scrap, Art.Hex("#55603F")); Stash("supply crate", Res.Iron, Art.Hex("#6A7A4A")); Stash("field locker", Res.Copper, Art.Hex("#4E5A3A"));
                AddSurvivor("dana", "Dana", tower + new Vector3(0, 0, -3.2f), false, null, 7, 2, 1, 3,
                    new[] { "Halt! ...Fine. You don't look like raiders. Corporal Dana. I've held this checkpoint alone since the meteor.", "My radio's dead and I'm nearly out of rounds. Bring me 20 Bullets and I'll help defend your camp." },
                    "Bring 20 Bullets", () => G.S.items[(int)Item.Bullet] >= 20, () => G.S.items[(int)Item.Bullet] -= 20);
                break;
            }
            default: // radio station on the hill
            {
                var hill = new Vector3(cx, 0, a.z1 - 15);
                Hold(hill, 7f);
                Art.P(PrimitiveType.Sphere, Root, hill + Vector3.down * 1.2f, new Vector3(13, 4, 11), Art.Hex("#E8EEF2"));
                int mr = Root.childCount;
                var mast = Art.Node("Radio station", Root, hill + Vector3.up * 0.6f);
                Models.RadioMast(mast, true);
                Box(hill + new Vector3(3.5f, 0, -1), new Vector3(3.2f, 2.4f, 2.6f), Art.Hex("#B5BCC4"));
                Swap(mr, "RadioStation", NewArt.Fit.Height);
                N(6, Res.Stone, 8, 0.9f, t => Models.SnowRock(t), false, 1.1f);
                N(4, Res.Copper, 9, 0.9f, t => Models.OreRock(t, Res.Copper));
                N(3, Res.Coal, 8, 0.9f, t => Models.OreRock(t, Res.Coal));
                N(1, Res.Gold, 6, 0.9f, t => Models.OreRock(t, Res.Gold));
                N(5, Res.Wood, 6, 0.8f, t => Models.SnowPine(t));
                for (int c = 0; c < 3; c++) if (Spot(1f, out var crp)) { CrystalNode(crp, d.zone); var cn = ResourceNode.All[ResourceNode.All.Count - 1]; cn.maxAmount = cn.amount = 4; }
                Spawn(EnemyKind.FrostWolf, 3); Spawn(EnemyKind.Mutant, 2);
                Stash("radio locker", Res.Copper, Art.Hex("#8C99A6")); Stash("frozen crate", Res.Coal, Art.Hex("#7A8A9A"));
                break;
            }
        }
        ExpEdges(a, d.id, local, firstLane); // v0.45: a wavy edge, laid where nothing is
    }
    // v0.34 playtest: cave walls were round blobs; dress each one with the CellCog cliff rock (its sphere collider stays)
    public static readonly List<Vector4> CaveRocks = new List<Vector4>(); // v0.44: (x, z, half width, half depth) of each cave rock, for the door check
    void CaveRock(GameObject go, float grow)
    {
        var blob = go.transform; var at = blob.localPosition; var sz = blob.localScale;
        var n = Art.Node("cave rock", Root, new Vector3(at.x, 0, at.z));
        CaveRocks.Add(new Vector4(at.x, at.z, sz.x * grow * 0.5f, sz.z * grow * 0.5f));
        float yaw = Mathf.Abs(Mathf.Sin(at.x * 3.17f + at.z * 7.31f)) * 360f;
        if (NewArt.Box(n, "Cliff", Vector3.zero, new Vector3(sz.x * grow, at.y + sz.y * 0.55f, sz.z * grow), yaw, NewArt.Fit.Stretch) != null)
            blob.GetComponent<Renderer>().enabled = false;
        else Object.Destroy(n.gameObject);
    }
}

// walking into / out of a cave: a quick fade, then you're there
public class CaveDoor : Interactable
{
    public Area area;
    public bool enter, home;
    public string label;
    public override string Prompt => label ?? (home ? "Head back to camp" : enter ? $"Enter the {area.name}" : $"Leave the {area.name}");

    public override void Interact(Player p)
    {
        var target = enter ? area.inside : area.outside;
        G.hud.FadeThrough(() =>
        {
            p.Teleport(target);
            if (enter && !G.HasFlag("cave_" + area.id))
            {
                G.SetFlag("cave_" + area.id);
                G.S.AddStat("caves");
                G.Toast(G.Has(Item.MinersLamp) ? $"The {area.name}. Your Miner's Lamp lights the way." : $"The {area.name}. It's dark - a Miner's Lamp from the Forge would help.");
            }
        });
        Sfx.Play(Sfx.Click, 0.6f);
    }
}
