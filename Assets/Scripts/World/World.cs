using System.Collections.Generic;
using UnityEngine;

// builds the 5 zones: Overgrown Suburb -> Whispering Forest -> City Ruins -> Frozen Research Station -> Crystal Hollow
public partial class World : MonoBehaviour
{
    public static readonly string[] ZoneNames = { "Overgrown Suburb", "Whispering Forest", "City Ruins", "Frozen Research Station", "Crystal Hollow" };
    public const int ZoneCount = 5;
    public const float ZoneLen = 70f, HalfW = 32f;
    public static readonly Vector3 BaseCenter = new Vector3(0, 0, 14);
    public const float BaseRadius = 18f;
    public const float BaseHalfX = 17.5f, BaseHalfZ = 17.5f; // v0.31: the camp is a rectangle (it was a circle of BaseRadius)
    public static readonly Vector3 CraterCenter = new Vector3(0, 0, 192);
    public static readonly Vector3 HeartCenter = new Vector3(0, 0, 332);
    public static readonly Vector3 RangerCabin = new Vector3(-13f, 0, 108); // v0.40: closer to the road, its own short path
    public static float WorldEnd => ZoneCount * ZoneLen;

    public Transform Root { get; private set; }
    public readonly Dictionary<string, Vector3> spots = new Dictionary<string, Vector3>();
    public readonly List<ZoneGate> gates = new List<ZoneGate>();
    readonly Dictionary<string, Survivor> survivors = new Dictionary<string, Survivor>();
    readonly Dictionary<string, Transform[]> levelVis = new Dictionary<string, Transform[]>();
    readonly List<Vector3> placed = new List<Vector3>(); // x, z, radius
    System.Random rng, plotRng;
    int mapleHouses;
    readonly Dictionary<string, Vector3> plots = new Dictionary<string, Vector3>();

    GameManager G => GameManager.I;

    public static int ZoneAt(float z) => Mathf.Clamp(Mathf.FloorToInt(z / ZoneLen), 0, ZoneCount - 1);
    // v0.44: white ground (the Frozen Station, the Glacier Field, the radio-tower trip): the aim guide turns red there
    public static bool Snowy(Vector3 p)
    {
        var a = AreaAt(p);
        if (a != null) return a.id == "glacier" || a.id == "exp_radio";
        return ZoneAt(p.z) == 3 && Mathf.Abs(p.x) <= HalfW + 2f;
    }
    public static Vector3 ZoneEntry(int i) => i == 0 ? new Vector3(0, 0, 6) : new Vector3(0, 0, i * ZoneLen + 4);

    public static bool InBase(Vector3 p, float extra = 0)
    {
        p.y = 0;
        return Mathf.Abs(p.x - BaseCenter.x) < BaseHalfX + extra && Mathf.Abs(p.z - BaseCenter.z) < BaseHalfZ + extra;
    }

    public static Vector3 ClampToZone(Vector3 p, int z)
    {
        var area = AreaAt(p);
        if (area != null && area.zone == z) return area.Clamp(p); // side areas and caves keep their own bounds
        p.x = Mathf.Clamp(p.x, -HalfW + 1, HalfW - 1);
        p.z = Mathf.Clamp(p.z, z == 0 ? -4.5f : z * ZoneLen + 2, (z + 1) * ZoneLen - 2); // camp reaches a little south of z=0
        return p;
    }

    // v0.44: anywhere you can walk outside: the main road, any open side area (not into or out of a cave)
    public static Vector3 ClampToWorld(Vector3 p, Vector3 from)
    {
        var here = AreaAt(from);
        if (here != null && here.cave) return here.Clamp(p);
        var area = AreaAt(p);
        if (area != null && !area.cave) return area.Clamp(p);
        p.x = Mathf.Clamp(p.x, -HalfW + 1, HalfW - 1);
        p.z = Mathf.Clamp(p.z, -4.5f, WorldEnd - 2);
        return p;
    }

    public static Vector3 RandomInZone(int z)
    {
        float zMin = z == 0 ? 34 : z * ZoneLen + 6;
        return new Vector3(Random.Range(-HalfW + 3, HalfW - 3), 0, Random.Range(zMin, (z + 1) * ZoneLen - 4));
    }

    public Vector3 Spot(string id) => spots.TryGetValue(id, out var v) ? v : BaseCenter;
    public Survivor SurvivorById(string id) => survivors.TryGetValue(id, out var s) ? s : null;

    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    public void Build()
    {
        Root = new GameObject("World").transform;
        Obstacles.Clear();
        WalkIn.Current = null;
        plotRng = new System.Random(9012);
        rng = new System.Random(1234);
        BuildGround();
        BuildBase();
        Reserve();
        ReserveOpenings(); // v0.11: the ways into side areas and caves
        // v0.37: a gravel pad just north of camp where your truck waits
        Mark(Vehicle.HomeSpot, 3.6f);
        Art.P(PrimitiveType.Cube, Root, Vehicle.HomeSpot + new Vector3(0, 0.012f, 0), new Vector3(4.6f, 0.02f, 6.2f), Art.Hex("#8E8A80")).name = "Parking";
        for (int k = -1; k <= 1; k += 2) Art.P(PrimitiveType.Cube, Root, Vehicle.HomeSpot + new Vector3(k * 2.1f, 0.025f, 0), new Vector3(0.1f, 0.004f, 5.6f), Art.Hex("#E8E3D0"));
        MapRoad(Vehicle.HomeSpot.x, Vehicle.HomeSpot.z, 4.6f, 6.2f, Art.Hex("#8E8A80"));
        BuildSuburb();
        BuildForest();
        BuildCity();
        BuildGates();
        BuildSurvivors();
        BuildNotes();

        // content update: separate seed so the first three zones keep their layout
        rng = new System.Random(5678);
        BuildNorthGround();
        BuildFrozen();
        BuildHollow();
        BuildNorthGates();
        BuildNorthStory();

        // walk-in buildings, street props, critters: their own seed again
        rng = new System.Random(9012);
        BuildExtras();

        // explore sites (v0.8): last, with their own seed, so nothing above moves
        rng = new System.Random(4242);
        BuildSites();
        BuildTowers();
        BuildAreas(); // side areas, caves, edge walls and scenery (own seed, last)
        rng = new System.Random(3131);
        BuildDens(); // v0.31: guarded dens with a hoard (own seed, after everything else)
        MainEdges(); // v0.45: wavy solid edges along the road zones (own seed, where nothing else is)
        Vehicle.Make(Root); // v0.37: your truck
        AreaReset.OnLoad(); // v0.35: what you killed in a place stays gone until it resets
        foreach (var bag in G.S.bags.ToArray())
        {
            if (bag.res == null || bag.res.Length != Data.ResCount) { G.S.bags.Remove(bag); continue; }
            var bp = new Vector3(bag.x, 0, bag.z);
            // v0.41: the zones were laid out again: a bag dropped where a wall or block stands now is pushed out of it
            { var q = StandableNear(bp, 0.7f); if ((q - bp).sqrMagnitude > 0.0001f) { bag.x = q.x; bag.z = q.z; bp = q; } }
            SpawnLootBag(bp, bag.res, bag.arrows, bag.bullets, bag);
        }

        // the camp was laid out again in v0.11: anything you'd placed where a building or path now sits comes back to you in full
        if (G.S.layout < 2)
        {
            var refund = new int[Data.ResCount];
            foreach (var d in G.S.decor.ToArray())
            {
                if (CanPlaceDecor(new Vector3(d.x, 0, d.z))) continue;
                var c = Data.DecorCosts[d.type];
                for (int i = 0; i < c.Length; i++) refund[i] += c[i];
                G.S.decor.Remove(d);
            }
            for (int i = 0; i < refund.Length; i++) if (refund[i] > 0) G.AddStored((Res)i, refund[i]);
            if (System.Array.Exists(refund, v => v > 0)) G.Toast("Camp and Maple Street got reorganized! Some of your decor was packed up: " + Data.CostText(refund));
            G.S.layout = 2;
        }
        foreach (var d in G.S.decor) SpawnDecor(d, false);
        for (int i = 1; i <= G.S.robots; i++) SpawnRobot("robot" + i);
        foreach (var id in levelVis.Keys) RefreshBuilding(id);
    }

    // placement -----------------------------------------------------------
    void Mark(Vector3 p, float r) { placed.Add(new Vector3(p.x, p.z, r)); }

    bool Free(Vector3 p, float r)
    {
        foreach (var q in placed)
        {
            float dx = q.x - p.x, dz = q.y - p.z;
            if (dx * dx + dz * dz < (q.z + r + 0.8f) * (q.z + r + 0.8f)) return false;
        }
        return true;
    }

    // margin keeps big things (houses) fully inside the playable area
    bool TryPlace(int zone, float r, out Vector3 p, bool avoidRoad = true, float zMinOverride = -1, float margin = 0)
    {
        for (int i = 0; i < 80; i++)
        {
            float zMin = (zMinOverride >= 0 ? zMinOverride : zone * ZoneLen + 4) + margin;
            p = new Vector3(R(-HalfW + 2 + margin, HalfW - 2 - margin), 0, R(zMin, (zone + 1) * ZoneLen - 4 - margin));
            if (InBase(p, r + 3)) continue;
            if (avoidRoad && Mathf.Abs(p.x) < 4f + r) continue;
            if (KeptOut(p, r)) continue;
            if (!Free(p, r)) continue;
            Mark(p, r);
            return true;
        }
        p = Vector3.zero;
        return false;
    }

    // v0.38: places that random clutter (trees, rocks, cars, stashes) must stay out of: streets, front yards,
    // boss clearings, truck pads, the spur to a site. Fixed buildings are placed by hand, not here.
    readonly List<Box> keepOut = new List<Box>();
    void KeepOut(float x0, float x1, float z0, float z1) => keepOut.Add(new Box { x0 = x0, x1 = x1, z0 = z0, z1 = z1 });
    public bool IsKeptOut(Vector3 p, float r) => KeptOut(p, r); // (tests)
    bool KeptOut(Vector3 p, float r)
    {
        foreach (var b in keepOut) if (p.x > b.x0 - r && p.x < b.x1 + r && p.z > b.z0 - r && p.z < b.z1 + r) return true;
        return false;
    }
    float KeepOutDist(float x, float z)
    {
        float best = float.MaxValue;
        foreach (var b in keepOut)
        {
            float dx = Mathf.Max(Mathf.Max(b.x0 - x, 0), x - b.x1), dz = Mathf.Max(Mathf.Max(b.z0 - z, 0), z - b.z1);
            best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
        }
        return best;
    }

    void Reserve()
    {
        Vector3[] keep =
        {
            new Vector3(-18, 0, 50), new Vector3(18, 0, 49), new Vector3(18, 0, 100), new Vector3(-14, 0, 122),
            RangerCabin + new Vector3(1.6f, 0, 0), new Vector3(-20, 0, 160), new Vector3(20, 0, 178), new Vector3(5, 0, 184),
            new Vector3(-24, 0, 40), StashSpot
        };
        foreach (var k in keep) Mark(k, 2.5f);
        Mark(CraterCenter, 9f);
        Mark(RangerCabin, 4.2f);
        ReserveLayout();
    }

    // v0.40: the hand-laid places of the zones past the Suburb -----------------------------------------
    // Buildings, sites, towers, dens and pads have fixed lots; trees, rocks and clutter still go to random
    // spots, but never into the roads, lanes, front yards, pads, boss clearings or the ways into side areas.
    public static readonly Vector3 StashSpot = new Vector3(25, 0, 174);
    public static readonly float[] RoadHalf = { 3f, 2f, 4f, 2f, 1.5f };
    public static readonly Vector3[] TowerSpots = { Vector3.zero, new Vector3(9.5f, 0, 78), new Vector3(11f, 0, 145.5f), new Vector3(9.5f, 0, 216), new Vector3(-8.5f, 0, 286) };
    public static Vector3 TowerPad(int z) => TowerSpots[z] + new Vector3(-Mathf.Sign(TowerSpots[z].x) * 3.7f, 0, 0);
    public static readonly Dictionary<int, Vector3[]> DenSpots = new Dictionary<int, Vector3[]>
    {
        { 1, new[] { new Vector3(22, 0, 130), new Vector3(-19, 0, 84) } },
        { 2, new[] { new Vector3(-26.5f, 0, 188), new Vector3(24, 0, 191) } },
        { 3, new[] { new Vector3(-19, 0, 224), new Vector3(-19, 0, 266) } },
        { 4, new[] { new Vector3(22, 0, 287), new Vector3(-19, 0, 318) } },
    };
    // truck pads in front of the caves (the Old Mine's is in OffRoad)
    public static readonly Vector3 MetroPad = new Vector3(-23.5f, 0, 176), CrystalMinePad = new Vector3(23.5f, 0, 312);
    public static readonly Vector3 MinePad = new Vector3(-(HalfW - 2.2f) + 6.3f, 0, 25f);
    // city blocks: (centre, size) - a front row on the avenue, a back street on the west with a second row on it
    public static readonly (Vector3 c, Vector3 size)[] CityBlocks =
    {
        (new Vector3(-13f, 0, 166f), new Vector3(6, 11, 8)), (new Vector3(-13.5f, 0, 184.5f), new Vector3(6, 13, 6)), (new Vector3(-13.5f, 0, 200f), new Vector3(6, 9, 7)),
        (new Vector3(-27f, 0, 150f), new Vector3(6, 12, 8)), (new Vector3(-27f, 0, 164f), new Vector3(6, 14, 8)), (new Vector3(-27f, 0, 203.5f), new Vector3(6, 10, 6)),
        (new Vector3(13f, 0, 174f), new Vector3(6, 10, 7)), (new Vector3(13f, 0, 186.5f), new Vector3(5, 8, 6)), (new Vector3(13.5f, 0, 200f), new Vector3(6, 12, 7)),
    };
    public const float BackStreetX = -20f;
    // lanes (x0, x1, z0, z1): the dirt or asphalt strips that join the places to the road
    public static readonly List<Box> Lanes = new List<Box>();

    void Lane(float x0, float x1, float z0, float z1, Color c, string name = "Lane")
    {
        // v0.46 (deep check): lanes that cross or touch (a street and its parking, a lane and a pad) were at exactly the same
        // height and flickered where they overlap; each one now sits a hair above or below its neighbours
        Art.P(PrimitiveType.Cube, Root, new Vector3((x0 + x1) / 2, 0.013f + 0.0015f * (Lanes.Count % 4), (z0 + z1) / 2), new Vector3(x1 - x0, 0.02f, z1 - z0), c).name = name;
        MapRoad((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, c);
        KeepOut(x0, x1, z0, z1);
        Lanes.Add(new Box { x0 = x0, x1 = x1, z0 = z0, z1 = z1 });
    }

    void ReserveLayout()
    {
        Lanes.Clear();
        // road shoulders in every zone past the Suburb (and the city's sidewalks + front yards)
        for (int z = 1; z < ZoneCount; z++)
        {
            float half = z == 2 ? 9f : RoadHalf[z] + 2f;
            KeepOut(-half, half, z * ZoneLen, (z + 1) * ZoneLen);
        }
        // the edges where side areas open: walk in anywhere along them
        foreach (var (id, side, z0, z1) in new[] { ("orchard", 1, 6f, 52f), ("deepwoods", -1, 76f, 132f), ("railyard", 1, 146f, 202f), ("glacier", -1, 216f, 274f) })
            KeepOut(side > 0 ? HalfW - 3.5f : -HalfW, side > 0 ? HalfW : -HalfW + 3.5f, z0, z1);
        // the gate bosses fight you in the open, just south of their gate
        foreach (float gz in new[] { 140f, 210f, 280f }) KeepOut(-9f, 9f, gz - 13f, gz - 1f);
        // towers: the tower, and a pad on its road side (where you arrive and park)
        for (int z = 1; z < ZoneCount; z++)
        {
            Mark(TowerSpots[z], 2.6f);
            var pad = TowerPad(z);
            KeepOut(pad.x - 1.8f, pad.x + 1.8f, pad.z - 3.5f, pad.z + 3.5f);
        }
        // dens: a clean circle round the hoard
        foreach (var kv in DenSpots) foreach (var d in kv.Value) { Mark(d, 4.5f); KeepOut(d.x - 3.5f, d.x + 3.5f, d.z - 3.5f, d.z + 3.5f); }
        // sites
        foreach (var kv in SiteFixed) Mark(kv.Value.c, kv.Value.room);
        // walk-ins and their front yards (the yard runs from the door to the road)
        void Yard(Vector3 c, float halfAlong, float depth)
        {
            Mark(c, Mathf.Max(halfAlong, depth / 2) + 0.6f);
            float front = Mathf.Abs(c.x) - depth / 2;
            if (c.x > 0) KeepOut(RoadHalf[ZoneAt(c.z)], front, c.z - halfAlong, c.z + halfAlong);
            else KeepOut(-front, -RoadHalf[ZoneAt(c.z)], c.z - halfAlong, c.z + halfAlong);
        }
        plots["hunter"] = new Vector3(12f, 0, 90f); Yard(plots["hunter"], 2.8f, 4.6f);
        Yard(RangerCabin, 2.8f, 4.6f);
        plots["store"] = new Vector3(-12.2f, 0, 150f); Yard(plots["store"], 4.2f, 6.4f);
        plots["pharmacy"] = new Vector3(12.3f, 0, 156f); Yard(plots["pharmacy"], 4.2f, 6.4f);
        plots["hut"] = new Vector3(10.5f, 0, 230f); Yard(plots["hut"], 3.5f, 5f);
        foreach (var b in CityBlocks) Mark(b.c, Mathf.Max(b.size.x, b.size.z) / 2 + 0.4f);
        foreach (var p in new[] { MetroPad, CrystalMinePad }) { Mark(p, 2.6f); KeepOut(p.x - 3f, p.x + 3f, p.z - 2.2f, p.z + 2.2f); }
        BuildLanes();
    }

    // the lanes, streets and pads themselves (drawn once the ground is down)
    void BuildLanes()
    {
        Color dirt = Art.Hex("#A68B5B"), gravel = Art.Hex("#8E8A80"), asphalt = Art.Hex("#55565A"), snow = Art.Hex("#C9D3DA"), violet = Art.Hex("#6A5A78");
        Color[] zc = { dirt, dirt, gravel, snow, violet };
        for (int z = 1; z < ZoneCount; z++)
        {
            var pad = TowerPad(z);
            Lane(pad.x - 1.7f, pad.x + 1.7f, pad.z - 3.4f, pad.z + 3.4f, zc[z] * 0.92f, "Tower pad");
        }
        // Forest: the cabins' paths, the quarry's track
        Lane(RoadHalf[1], 9.6f, 89.2f, 90.8f, dirt, "Hunter's path");
        Lane(-10.8f, -RoadHalf[1], 107.2f, 108.8f, dirt, "Ranger's path");
        var q = SiteFixed[1];
        Lane(RoadHalf[1], q.c.x - q.room + 0.4f, q.c.z - 1.6f, q.c.z + 1.6f, dirt, "Quarry track");
        // City: cross streets, the back street, the way to the junkyard
        Lane(BackStreetX - 2f, BackStreetX + 2f, 144f, 207f, asphalt, "Back street");
        Lane(BackStreetX + 2f, -5.5f, 156f, 160f, asphalt, "Cross street");
        Lane(MetroPad.x - 3f, -5.5f, 174f, 178f, asphalt, "Metro street");
        Lane(5.5f, HalfW - 3.5f, 164f, 168f, asphalt, "Rail yard street");
        var j = SiteFixed[2];
        Lane(5.5f, j.c.x - j.room + 0.4f, 148f, 151f, gravel, "Junkyard lane");
        Lane(MetroPad.x - 3f, MetroPad.x + 3f, MetroPad.z - 2.2f, MetroPad.z + 2.2f, gravel, "Parking");
        // Frozen: the hut's path, the plane's track
        Lane(RoadHalf[3], 7.4f, 227.4f, 229f, snow * 0.9f, "Hut path"); // the hut's door is 1.8 m off its middle
        var pl = SiteFixed[3];
        Lane(RoadHalf[3], pl.c.x - pl.room + 0.4f, pl.c.z - 1.6f, pl.c.z + 1.6f, snow * 0.9f, "Plane track");
        // Hollow: the grotto's path, the road to the Crystal Mine and its pad
        var g = SiteFixed[4];
        Lane(RoadHalf[4], g.c.x - g.room + 0.4f, g.c.z - 1.6f, g.c.z + 1.6f, violet, "Grotto path");
        Lane(RoadHalf[4], CrystalMinePad.x - 3f, CrystalMinePad.z - 1.6f, CrystalMinePad.z + 1.6f, violet, "Mine road");
        Lane(CrystalMinePad.x - 3f, CrystalMinePad.x + 3f, CrystalMinePad.z - 2.2f, CrystalMinePad.z + 2.2f, violet * 0.9f, "Parking");
    }

    // ground --------------------------------------------------------------
    void BuildGround()
    {
        Color[] g = { Art.Hex("#7AB04F"), Art.Hex("#5A9646"), Art.Hex("#9A9D90") }; // a touch deeper than before, less glare
        for (int i = 0; i < 3; i++)
        {
            var gr = Art.P(PrimitiveType.Cube, Root, new Vector3(0, -0.5f, i * ZoneLen + ZoneLen / 2), new Vector3(HalfW * 2 + 140, 1, ZoneLen), g[i], true);
            gr.name = "Ground " + ZoneNames[i];
        }
        // the strip behind camp's south fence (where the caravan and the envoy stand) needs solid ground too:
        // it had none, so walking up to the trader dropped you through the world (v0.23)
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, -0.5f, -15), new Vector3(HalfW * 2 + 140, 1, 30), g[0], true).name = "Ground behind camp";

        float len = WorldEnd + 2;
        // the ends of the world: as wide as the ground, so you can't walk round them from a side area (v0.23)
        Wall(new Vector3(0, 2, -6), new Vector3(HalfW * 2 + 140, 4, 1)); // behind camp (the camp reaches a little past z=0)
        Wall(new Vector3(0, 2, WorldEnd + 1), new Vector3(HalfW * 2 + 140, 4, 1));

        // roads
        MapRoads.Clear();
        MapRoad(0, 35, 6, 70, Art.Hex("#5B5E63")); MapRoad(0, 105, 4, 70, Art.Hex("#A68B5B")); MapRoad(0, 175, 8, 70, Art.Hex("#5B5E63"));
        MapRoad(0, 245, 4, 70, Art.Hex("#9FB2C0")); MapRoad(0, 315, 3, 70, Art.Hex("#6A5E80"));
        Color asphalt = Art.Hex("#5B5E63");
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.01f, 35), new Vector3(6, 0.02f, 70), asphalt);
        for (float z = 32; z < 70; z += 4) Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.025f, z), new Vector3(0.2f, 0.02f, 1.6f), Art.Hex("#E8D36A"));
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.01f, 105), new Vector3(4, 0.02f, 70), Art.Hex("#A68B5B"));
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.01f, 175), new Vector3(8, 0.02f, 70), asphalt);
        for (float z = 142; z < 210; z += 4) Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.025f, z), new Vector3(0.2f, 0.02f, 1.6f), Art.Hex("#E8D36A"));

        // v0.31: soften the edges between zones: the ground fades from one zone's colour to the next over ~14 m,
        // and the road narrows/widens and changes surface gradually instead of in one line
        Color[] zg = { g[0], g[1], g[2], Models.Snow, Art.Hex("#5A5068") };
        for (int b = 1; b < ZoneCount; b++)
        {
            const int n = 12; const float span = 14f;
            for (int k = 0; k < n; k++)
            {
                float t = (k + 0.5f) / n;
                var strip = Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.002f, b * ZoneLen - span / 2 + span * t), new Vector3(HalfW * 2 + 140, 0.004f, span / n + 0.02f), Color.Lerp(zg[b - 1], zg[b], Mathf.SmoothStep(0, 1, t)));
                strip.name = "Zone blend";
            }
        }
        Color dirtRoad = Art.Hex("#A68B5B");
        void RoadBlend(float z, float wA, float wB, Color cA, Color cB, float span = 10f)
        {
            const int n = 8;
            for (int k = 0; k < n; k++)
            {
                float t = (k + 0.5f) / n;
                Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.021f, z - span / 2 + span * t), new Vector3(Mathf.Lerp(wA, wB, t), 0.004f, span / n + 0.02f), Color.Lerp(cA, cB, Mathf.SmoothStep(0, 1, t))).name = "Road blend";
            }
        }
        RoadBlend(70, 6, 4, asphalt, dirtRoad);
        RoadBlend(140, 4, 8, dirtRoad, asphalt);
        RoadBlend(210, 8, 2.5f, asphalt, Color.Lerp(asphalt, Models.Snow, 0.85f), 12f);

        // border scenery outside the walls (first three zones)
        for (float z = -4; z < 214; z += 6f)
        {
            int zone = ZoneAt(Mathf.Clamp(z, 0, 209));
            for (int side = -1; side <= 1; side += 2)
            {
                // the old one-tree border lived here; EdgeScenery replaces it. Same random draws so the rest of the world is unchanged.
                R(0, 4); R(-2, 2); R(1.1f, 1.6f);
                if (zone == 2) R(8, 16);
            }
        }
    }

    void BuildNorthGround()
    {
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, -0.5f, 3 * ZoneLen + ZoneLen / 2), new Vector3(HalfW * 2 + 140, 1, ZoneLen), Models.Snow, true).name = "Ground Frozen";
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, -0.5f, 4 * ZoneLen + ZoneLen / 2), new Vector3(HalfW * 2 + 140, 1, ZoneLen), Art.Hex("#5A5068"), true).name = "Ground Hollow";
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, -0.5f, WorldEnd + 15), new Vector3(HalfW * 2 + 140, 1, 30), Art.Hex("#5A5068"));
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.01f, 245), new Vector3(4, 0.02f, 70), Art.Hex("#B9CAD6"));
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.01f, 315), new Vector3(3, 0.02f, 70), Art.Hex("#3E3550"));
        // glowing crystal veins in the hollow ground
        for (int i = 0; i < 26; i++)
        {
            var p = new Vector3(R(-HalfW + 2, HalfW - 2), 0.02f, R(4 * ZoneLen + 4, WorldEnd - 4));
            Art.P(PrimitiveType.Cube, Root, p, new Vector3(R(0.1f, 0.2f), 0.02f, R(2f, 6f)), new Vector3(0, R(0, 180), 0), Models.Crystal, false, 0.8f);
        }
        for (float z = 214; z < WorldEnd + 4; z += 6f)
        {
            int zone = ZoneAt(z);
            for (int side = -1; side <= 1; side += 2)
            {
                R(0, 4); R(-2, 2); R(1.1f, 1.7f); // (old border, see above)
            }
        }
    }

    void Wall(Vector3 pos, Vector3 size)
    {
        var w = new GameObject("InvisibleWall");
        w.transform.SetParent(Root);
        w.transform.position = pos;
        w.AddComponent<BoxCollider>().size = size;
    }

    // walk-in buildings in the other zones, street furniture, butterflies ---------------
    bool Claim(Vector3 p, float r)
    {
        if (!Free(p, r)) return false;
        Mark(p, r);
        return true;
    }

    void BuildExtras()
    {
        const PrimitiveType Cube = PrimitiveType.Cube;
        // hunter's cabin deep in the forest, corner store + pharmacy in the city, a research hut in the snow
        if (plots.TryGetValue("hunter", out var hc)) Houses.LogCabin(Root, hc, FaceRoad(hc), "hunter", "Hunter's cabin", false);
        if (plots.TryGetValue("store", out var s1)) Houses.Shop(Root, s1, FaceRoad(s1), "store", false);
        if (plots.TryGetValue("pharmacy", out var s2)) Houses.Shop(Root, s2, FaceRoad(s2), "pharmacy", true);
        if (plots.TryGetValue("hut", out var rh)) Houses.ResearchHut(Root, rh, FaceRoad(rh), "hut");
        foreach (var id in new[] { "hunter", "store", "pharmacy", "hut" })
            if (!plots.ContainsKey(id)) Debug.LogWarning("No room for walk-in building: " + id);

        // sidewalks and curbs
        Color walk = Art.Hex("#B8B5AE"), curb = Art.Hex("#9A968E"), joint = Art.Hex("#A19D95");
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, Root, new Vector3(s * 3.75f, 0.025f, 49.5f), new Vector3(1.5f, 0.05f, 39f), walk);
            Art.P(Cube, Root, new Vector3(s * 3.04f, 0.06f, 49.5f), new Vector3(0.12f, 0.12f, 39f), curb);
            for (float z = 31f; z < 69f; z += 2f) Art.P(Cube, Root, new Vector3(s * 3.75f, 0.052f, z), new Vector3(1.5f, 0.005f, 0.04f), joint);
            // city sidewalks stop at the crater instead of running under it
            foreach (var (z0, z1) in new[] { (144f, 183.5f), (200.5f, 208f) })
            {
                float zc = (z0 + z1) / 2f, zl = z1 - z0;
                Art.P(Cube, Root, new Vector3(s * 5.25f, 0.025f, zc), new Vector3(2.5f, 0.05f, zl), walk);
                Art.P(Cube, Root, new Vector3(s * 4.04f, 0.06f, zc), new Vector3(0.12f, 0.12f, zl), curb);
                for (float z = z0 + 1f; z < z1; z += 2.5f) Art.P(Cube, Root, new Vector3(s * 5.25f, 0.052f, z), new Vector3(2.5f, 0.005f, 0.04f), joint);
            }
        }

        // Maple Street: lamps, power line, hydrants
        for (int i = 0; i < 4; i++)
        {
            int s = i % 2 == 0 ? -1 : 1;
            var p = new Vector3(s * 4.3f, 0, 34 + i * 10);
            if (Claim(p, 0.4f))
            {
                Models.StreetLamp(Root, p, s * 90);
            }
        }
        Vector3? last = null;
        for (float z = 33; z < 68; z += 11.5f)
        {
            var p = new Vector3(5.0f, 0, z);
            if (!Claim(p, 0.4f)) { last = null; continue; }
            Models.PowerPole(Root, p);
            for (int k = -1; k <= 1; k += 2)
                if (last.HasValue) Models.Wire(Root, last.Value + new Vector3(k * 0.65f, 4.95f, 0), p + new Vector3(k * 0.65f, 4.95f, 0));
            last = p;
        }
        foreach (var hp in new[] { new Vector3(-4.2f, 0, 41), new Vector3(4.2f, 0, 57) }) if (Claim(hp, 0.4f)) Models.Hydrant(Root, hp);

        // city avenue: bus stop, traffic lights, barricades
        if (Claim(new Vector3(6.0f, 0, 158), 1.7f)) Models.BusStop(Root, new Vector3(6.0f, 0, 158), 90);
        // two old gas pumps by the bus stop (only checked, not marked, so nothing placed after them moves)
        foreach (var gp in new[] { new Vector3(6.4f, 0, 162.6f), new Vector3(6.4f, 0, 164.8f) })
            if (NewArt.Has("GasPump") && Free(gp, 0.6f))
            {
                var pump = Art.Node("Gas pump", Root, gp);
                pump.localEulerAngles = new Vector3(0, 90, 0);
                Art.P(PrimitiveType.Cube, pump, new Vector3(0, 0.8f, 0), new Vector3(0.6f, 1.6f, 0.5f), Art.Hex("#C0392B"), true);
                NewArt.Apply(pump, "GasPump");
            }
        foreach (var tp in new[] { new Vector3(-4.7f, 0, 148), new Vector3(4.7f, 0, 186) })
            if (Claim(tp, 0.4f)) Models.TrafficLight(Root, tp, tp.x < 0 ? -90 : 90);
        for (int i = 0; i < 4; i++)
            if (TryPlace(2, 1f, out var bp, false, 146)) Models.Barricade(Root, bp, R(0, 180));
        for (int i = 0; i < 2; i++)
            if (TryPlace(2, 0.4f, out var hy, false, 146)) Models.Hydrant(Root, hy);

        // crystal lamps along the Hollow road (v0.27; checked, not marked, so nothing placed after them moves)
        for (int i = 0; i < 4; i++)
        {
            int sd = i % 2 == 0 ? -1 : 1;
            var lp = new Vector3(sd * 4.6f, 0, 4 * ZoneLen + 8 + i * 9f);
            if (!NewArt.Has("CrystalLampPost") || !Free(lp, 0.4f)) continue;
            var cl = Art.Node("Crystal lamp", Root, lp);
            Art.P(Cube, cl, new Vector3(0, 1.3f, 0), new Vector3(0.2f, 2.6f, 0.2f), Models.Crystal, true);
            NewArt.Apply(cl, "CrystalLampPost");
            DayNight.NightLights.Add(Art.PointLight(cl, new Vector3(0, 2.2f, 0), Models.Crystal, 9, 1.6f));
        }

        // frozen station: flags, a snowman someone built before it all went wrong
        foreach (var fp in new[] { new Vector3(2.5f, 0, 238), new Vector3(-3f, 0, 256) })
            if (Claim(fp, 0.5f)) Models.Flag(Root, fp, Art.Hex("#4F81BD"));
        if (TryPlace(3, 0.8f, out var sm)) Models.Snowman(Root, sm);

        // if Maple Street didn't have room for six houses, the leftover diary pages hide in the other buildings
        int page = mapleHouses;
        foreach (var w in WalkIn.All)
        {
            if (page >= Diary.Pages.Length) break;
            if (w.id == null || w.id.StartsWith("maple") || w.spots.Count == 0) continue;
            w.spots[0].page = page++;
        }

        // butterflies around camp and Maple Street
        Color[] wings = { Art.Hex("#FFB347"), Art.Hex("#7AD3FF"), Art.Hex("#FF7EB6"), Art.Hex("#FFF27A") };
        Vector3[] near = { new Vector3(5.5f, 0, 12.5f), new Vector3(-5, 0, 10.5f), new Vector3(1.5f, 0, 22), new Vector3(12, 0, 14.5f) };
        for (int i = 0; i < near.Length; i++) Butterfly.Spawn(Root, near[i], wings[i % wings.Length]);
        for (int i = 0; i < 8; i++)
        {
            int z = i < 6 ? 0 : 1;
            var p = new Vector3(R(-HalfW + 4, HalfW - 4), 0, R(z * ZoneLen + 30, (z + 1) * ZoneLen - 6));
            Butterfly.Spawn(Root, p, wings[i % wings.Length]);
        }
    }

    // base camp -------------------------------------------------------------
    void BuildBase()
    {
        // camp ground: darker packed dirt with a worn edge, a trampled middle and a few scuffed patches.
        // each layer sits a few mm above the last (and above the road) so nothing flickers.
        Art.P(PrimitiveType.Cube, Root, BaseCenter + Vector3.up * 0.015f, new Vector3(BaseHalfX * 2 + 1.2f, 0.03f, BaseHalfZ * 2 + 1.2f), Art.Hex("#7E6440"));
        Art.P(PrimitiveType.Cube, Root, BaseCenter + Vector3.up * 0.0225f, new Vector3(BaseHalfX * 2, 0.045f, BaseHalfZ * 2), Art.Hex("#9C7B4E"));
        Art.P(PrimitiveType.Cylinder, Root, BaseCenter + Vector3.up * 0.0275f, new Vector3(9.5f, 0.055f, 9.5f), Art.Hex("#8C6D44"));
        Art.P(PrimitiveType.Cylinder, Root, BaseCenter + Vector3.up * 0.03f, new Vector3(4.2f, 0.06f, 4.2f), Art.Hex("#6E5A44")); // ash and soot round the fire
        float[][] patches = { new[] { -6.5f, -3f, 2.6f }, new[] { 5.5f, 5f, 2.2f }, new[] { -4f, 6.5f, 1.8f }, new[] { 7f, -4.5f, 2f }, new[] { -8f, 3f, 1.6f }, new[] { 1.5f, -8f, 2.4f } };
        foreach (var pt in patches)
            Art.P(PrimitiveType.Cylinder, Root, BaseCenter + new Vector3(pt[0], 0.0255f, pt[1]), new Vector3(pt[2], 0.051f, pt[2] * 0.75f), pt[0] > 0 ? Art.Hex("#A58556") : Art.Hex("#8E7048"));
        // v0.31: no fence to start with (you build one from the Build menu to keep raiders out: "Fence the camp").
        // Just the two gate frames where the road comes in, north and south
        foreach (int side in new[] { -1, 1 })
        {
            var gp = BaseCenter + new Vector3(0, 0, side * (BaseHalfZ + 0.3f));
            if (NewArt.Box(Root, "GatePosts", gp, new Vector3(5.2f, 3f, 0.5f), 0, NewArt.Fit.Height) == null)
                foreach (int gs in new[] { -1, 1 }) Models.GatePost(Root, gp + new Vector3(gs * 2.4f, 0, 0));
        }

        // camp layout (v0.11): a plaza round the fire, a crafting row to the west, homes to the east,
        // tech to the north, storage and farm plots to the south, paths between them.
        Color path = Art.Hex("#B39566"), pathEdge = Art.Hex("#8E7550");
        void Path(float x, float z, float w, float l)
        {
            // above every layer of the camp ground (the highest patch tops out at ~0.077)
            Art.P(PrimitiveType.Cube, Root, new Vector3(x, 0.08f, z), new Vector3(w + 0.3f, 0.016f, l + 0.3f), pathEdge);
            Art.P(PrimitiveType.Cube, Root, new Vector3(x, 0.086f, z), new Vector3(w, 0.016f, l), path);
        }
        float fz0 = BaseCenter.z - BaseHalfZ - 0.5f, fz1 = BaseCenter.z + BaseHalfZ + 0.5f, pl = 4.6f; // camp edge, plaza edge
        Path(0, (fz0 + BaseCenter.z - pl) / 2, 3.2f, BaseCenter.z - pl - fz0); // the road through camp, south half
        Path(0, (fz1 + BaseCenter.z + pl) / 2, 3.2f, fz1 - BaseCenter.z - pl); // and north half
        Path(-8.2f, 15f, 2.2f, 21f);                         // west street (crafting row)
        Path(8.2f, 15f, 2.2f, 21f);                          // east street (homes)
        Path(0, 24.6f, 18.6f, 2.2f);                         // north path (tech)
        Path(0, 4.4f, 18.6f, 2.2f);                          // south path (storage, farm)
        Path(-6.4f, BaseCenter.z, 3.6f, 2f);                 // plaza spokes
        Path(6.4f, BaseCenter.z, 3.6f, 2f);
        // flat stones ringing the plaza
        for (int i = 0; i < 14; i++)
        {
            float a = i * (360f / 14) * Mathf.Deg2Rad;
            Art.P(PrimitiveType.Cylinder, Root, BaseCenter + new Vector3(Mathf.Sin(a) * 4.9f, 0.1f, Mathf.Cos(a) * 4.9f), new Vector3(0.55f, 0.012f, 0.42f), Art.Hex("#8C8A84"));
        }

        // stash (upgradable): south-east, storage corner
        var st = Art.Node("Stash", Root, new Vector3(5.2f, 0, 2f));
        Models.Crate(st, Art.Hex("#C08A4E"));
        NewArt.Apply(st, "Stash");
        st.gameObject.AddComponent<Stash>().range = 2.8f;
        spots["stash"] = st.position;
        var s2 = Art.Node("lv2", st, Vector3.zero);
        Models.Crate(Art.Node("c", s2, new Vector3(1.2f, 0, 0.2f)), Art.Hex("#B07A45"), true);
        Models.Barrel(s2, new Vector3(-1.1f, 0, 0.3f), Art.Hex("#6B8E4E"));
        var s3 = Art.Node("lv3", st, Vector3.zero);
        Art.P(PrimitiveType.Cube, s3, new Vector3(0, 2.3f, -0.2f), new Vector3(3.6f, 0.12f, 2f), new Vector3(-10, 0, 0), Art.Hex("#8E4B3A"));
        Art.P(PrimitiveType.Cube, s3, new Vector3(-1.7f, 1.1f, -1f), new Vector3(0.12f, 2.2f, 0.12f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, s3, new Vector3(1.7f, 1.1f, -1f), new Vector3(0.12f, 2.2f, 0.12f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, s3, new Vector3(-1.7f, 1.25f, 0.6f), new Vector3(0.12f, 2.5f, 0.12f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, s3, new Vector3(1.7f, 1.25f, 0.6f), new Vector3(0.12f, 2.5f, 0.12f), Models.DarkWood);
        levelVis["stash"] = new[] { s2, s3 };
        Models.Barrel(Root, new Vector3(8.6f, 0, 1.6f), Art.Hex("#4F7CAC"));
        Models.Barrel(Root, new Vector3(9.4f, 0, 2.6f), Art.Hex("#B5533C"));
        var sc = Art.Node("Crates", Root, new Vector3(8.9f, 0, 4.6f));
        Models.Crate(sc, Art.Hex("#B08050"), true);
        var sc2 = Art.Node("Crate2", sc, new Vector3(0.15f, 0.86f, 0.05f));
        sc2.localEulerAngles = new Vector3(0, 20, 0);
        sc2.localScale = Vector3.one * 0.75f;
        Models.Crate(sc2, Art.Hex("#C8955D"), true);
        Models.WoodPile(Root, new Vector3(2.8f, 0, 1.2f), 0);

        // farm plots: south-west (tilled rows, ready for planting)
        for (int i = 0; i < 3; i++) FarmPlot(new Vector3(-9.6f + i * 3.4f, 0, 1.6f));

        // your own house between the two camp houses (v0.36: it was a tent) - walk in and sleep in your bed
        var home = Art.Node("Home", Root, new Vector3(12.2f, 0, 15.2f));
        home.localEulerAngles = new Vector3(0, -90, 0); // door faces the plaza
        Houses.PlayerHome(home, out var bed);
        spots["tent"] = home.position; // the old name: quests, tips and tests know it by this
        bed.gameObject.AddComponent<SleepSpot>().range = 1.9f; // v0.31: sleep through the night

        // main campfire = cooking station, with seats
        var fire = Art.Node("Fire", Root, BaseCenter);
        var cf = fire.gameObject.AddComponent<Campfire>();
        cf.fireLight = Models.Campfire(fire, Vector3.zero, false); // the camp's own fire sits on BaseCenter, where lots of things put you: not solid
        cf.station = true;
        cf.range = 2.6f;
        spots["campfire"] = BaseCenter;
        Art.Node("smoke", fire, new Vector3(0, 0.9f, 0)).gameObject.AddComponent<Smoke>().size = 0.55f;
        var pot = Art.Node("lv2", fire, Vector3.zero);
        Models.CookingPot(pot);
        levelVis["campfire"] = new[] { pot, null };
        Models.Log(Root, BaseCenter + new Vector3(0, 0, 3f), 0, 2.2f);
        Models.Log(Root, BaseCenter + new Vector3(-3f, 0, 0), 90, 2.2f);
        Models.Log(Root, BaseCenter + new Vector3(2.2f, 0, -2.2f), 45, 1.8f);

        // a little greenery
        Models.Flowers(Root, new Vector3(-6.2f, 0, 18.2f), 0);
        Models.Flowers(Root, new Vector3(6.2f, 0, 18.2f), 1);
        Models.Flowers(Root, new Vector3(-3.6f, 0, 7.2f), 2);
        Models.Flowers(Root, new Vector3(13.6f, 0, 26f), 3);
        Models.Stump(Root, new Vector3(-14.5f, 0, 27.5f));
        Models.Stump(Root, new Vector3(14.8f, 0, 4.5f));
        Models.Signpost(Root, new Vector3(2.6f, 0, -2.6f), 0);

        // street lamps
        foreach (var lp in new[] { new Vector3(-6.6f, 0, 9.5f), new Vector3(-6.6f, 0, 21f), new Vector3(6.6f, 0, 9.5f), new Vector3(6.6f, 0, 21f), new Vector3(-1.6f, 0, 27.4f), new Vector3(-2.4f, 0, 3f) })
            DayNight.NightLights.Add(Art.PointLight(Models.LampPost(Root, lp), new Vector3(0, 2.6f, 0), Art.Hex("#FFE0A0"), 10, 2));

        // west row: crafting (fronts face the street)
        Ruin("workshop", "Workshop", new Vector3(-11.2f, 0, 23.6f), 90, Data.C(wood: 20, stone: 10, scrap: 20), 3f, 1.8f,
            t => Models.Stall(t, Art.Hex("#2E86C1"), 1), true, StationType.Workshop, "ada", null, null, null,
            t => Models.Antenna(t, new Vector3(1.6f, 0, -0.4f)), null);
        Ruin("workbench", "Workbench", new Vector3(-11.2f, 0, 18.2f), 90, Data.C(wood: 10, stone: 5), 2.4f, 1.4f,
            t => Models.Workbench(t), true, StationType.Workbench, null, null, null, null,
            t => Models.WorkbenchLv2(t), t => Models.WorkbenchLv3(t));
        Ruin("forge", "Forge", new Vector3(-11.4f, 0, 12.4f), 90, Data.C(stone: 25, scrap: 10, iron: 6, coal: 4), 3.4f, 2.4f,
            t => Models.Forge(t), true, StationType.Forge, null, () => G.S.discovered[(int)Res.Iron],
            "Find some iron ore first (try the Old Mine, west of camp)", () => G.Toast("The Forge is lit! Smelt ore into bars, wire and ingots."), null, null);
        Ruin("gunsmith", "Gunsmith Stand", new Vector3(-11.2f, 0, 6.6f), 90, Data.C(wood: 15, stone: 5, scrap: 10), 3f, 1.8f,
            t => Models.Stall(t, Art.Hex("#B03A2E"), 0), true, StationType.Gunsmith, "rook", null, null, null,
            t => Models.TargetBoard(t, new Vector3(-2f, 0, 0.4f)), null);
        // east row: homes
        Ruin("house1", "House", new Vector3(11.8f, 0, 21.4f), -90, Data.C(wood: 20, stone: 12, scrap: 4), 4.2f, 3.6f,
            t => Houses.CampHouse(t, Art.Hex("#C0504D"), "camp_house1"), false, StationType.Workbench, null, null, null,
            () => G.Toast("Room for 2 more survivors!"), t => { Models.Porch(t); Houses.Cot(t); }, null);
        Ruin("house2", "House", new Vector3(11.8f, 0, 8.8f), -90, Data.C(wood: 25, stone: 15, scrap: 8), 4.2f, 3.6f,
            t => Houses.CampHouse(t, Art.Hex("#4F81BD"), "camp_house2"), false, StationType.Workbench, null, () => G.Built("house1"), "Rebuild the first house first",
            () => G.Toast("Room for 2 more survivors!"), t => { Models.Porch(t); Houses.Cot(t); }, null);
        // the Wayfarer caravan's spot (south-east, by the gate) and where the raider envoy waits (v0.15)
        var cv = Art.Node("Caravan", Root, new Vector3(4.2f, 0, -1.9f));
        Models.Wagon(cv);
        var trader = Art.Node("Trader", cv, new Vector3(-2.2f, 0, 0.6f));
        trader.localEulerAngles = new Vector3(0, 200, 0);
        var tr = Models.Character(trader, Models.Skins[3], Art.Hex("#B8862E"), Models.Pants[0], Models.Hairs[4]);
        Art.P(PrimitiveType.Cylinder, tr.root, new Vector3(0, 1.72f, 0), new Vector3(1.1f, 0.03f, 1.1f), Art.Hex("#6A4A2A")); // wide hat
        Art.P(PrimitiveType.Cylinder, tr.root, new Vector3(0, 1.84f, 0), new Vector3(0.55f, 0.14f, 0.55f), Art.Hex("#6A4A2A"));
        NewArt.Apply(tr.root, "Wayfarer", follow: tr.body);
        cv.gameObject.AddComponent<TraderStall>().range = 3.2f;
        G.factions.caravan = cv.gameObject;
        cv.gameObject.SetActive(false);
        var ev = Art.Node("Raider envoy", Root, new Vector3(-3.4f, 0, -2.4f));
        ev.localEulerAngles = new Vector3(0, 20, 0);
        var er = Models.Character(ev, Models.Skins[1], Art.Hex("#3D3D3D"), Models.Pants[2], Models.Hairs[3]);
        Art.P(PrimitiveType.Cube, er.root, new Vector3(0, 1.22f, 0.36f), new Vector3(0.7f, 0.18f, 0.1f), Art.Hex("#B03A2E")); // bandana
        Art.P(PrimitiveType.Cube, er.root, new Vector3(0.5f, 1.1f, 0), new Vector3(0.08f, 1.4f, 0.08f), Models.DarkWood); // white flag
        Art.P(PrimitiveType.Cube, er.root, new Vector3(0.75f, 1.65f, 0), new Vector3(0.45f, 0.3f, 0.02f), Color.white);
        NewArt.Apply(er.root, "Vex", follow: er.body);
        ev.gameObject.AddComponent<EnvoyNPC>().range = 2.8f;
        G.factions.envoy = ev.gameObject;
        ev.gameObject.SetActive(false);

        // the tanning rack, just north-west of the plaza (v0.14)
        Ruin("tannery", "Tanning Rack", new Vector3(-4.6f, 0, 20.8f), 180, Data.C(wood: 15, stone: 4, fiber: 6), 2.6f, 1.8f,
            t => Models.TanningRack(t), true, StationType.Tannery, null, () => G.Has(Item.Hide) || G.Has(Item.Leather), "Find an animal hide first (wolves and boars drop them)",
            () => G.Toast("Tanning Rack built! Turn hides into leather, then leather into gear."), null, null);
        // the expedition table, just north-east of the plaza (v0.12)
        Ruin("scout", "Expedition Table", new Vector3(4.6f, 0, 20.8f), 180, Data.C(wood: 15, stone: 5, fiber: 5), 2.6f, 1.8f,
            t => Models.MapTable(t), false, StationType.Workbench, null, () => G.UsedHousing >= 1, "Recruit a worker first",
            () => G.Toast("Expedition Table ready! Send your workers out on trips, or go yourself."), null, null);
        // north row: tech
        Ruin("radio", "Radio Mast", new Vector3(5.8f, 0, 28.4f), 180, Data.C(wood: 10, stone: 5, scrap: 15), 0, 0,
            null, false, StationType.Workbench, null, () => G.S.zonesUnlocked >= 2, "Explore further first",
            () => G.Toast("Radio Mast up! Open the map (M) to travel around the Suburb. Rebuild the travel towers to reach the other zones."), null, null);
        Ruin("lab", "Lab", new Vector3(-5.8f, 0, 28f), 180, Data.C(wood: 25, stone: 25, scrap: 30, crystal: 10), 3.6f, 3.6f,
            t => Models.Lab(t), true, StationType.Lab, "ilse", () => SurvivorById("ilse") != null && SurvivorById("ilse").Recruited,
            "Find someone who understands the crystal", null, null, null);
    }

    // a camp farm plot (v0.13: you can plant on these)
    int farmPlots;
    void FarmPlot(Vector3 p)
    {
        var t = Art.Node("Farm plot", Root, p);
        var fp = t.gameObject.AddComponent<FarmPlot>();
        fp.id = "camp" + farmPlots++;
        fp.soil = Models.FarmPatch(t);
        fp.range = 2.3f;
        Mark(p, 1.8f);
    }

    void Ruin(string id, string title, Vector3 pos, float rot, int[] cost, float w, float d,
        System.Func<Transform, Transform> built, bool station, StationType type, string survivor,
        System.Func<bool> canBuild, string reason, System.Action onBuilt,
        System.Action<Transform> lv2, System.Action<Transform> lv3)
    {
        var t = Art.Node(title, Root, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Transform ruinT, builtT;
        if (built == null) { ruinT = Models.RadioMast(t, false); builtT = Models.RadioMast(t, true); builtT.GetChild(4).gameObject.AddComponent<Blinker>(); }
        else { ruinT = Models.BrokenThing(t, w, d); builtT = built(t); }
        if (id == "workshop") { NewArt.Apply(ruinT, "WorkshopRuined"); Art.Solid(ruinT, new Vector3(0, 0.5f, 0), new Vector3(w * 0.75f, 1f, d * 0.75f)); }
        var rb = t.gameObject.AddComponent<RuinBuilding>();
        rb.id = id; rb.title = title; rb.cost = cost; rb.hasStation = station; rb.station = type; rb.needsSurvivor = survivor;
        rb.canBuild = canBuild; rb.lockedReason = reason; rb.onBuilt = onBuilt; rb.range = 3.2f;
        rb.ruinVis = ruinT.gameObject; rb.builtVis = builtT.gameObject;
        rb.Refresh();
        spots[id] = pos + t.forward * 1.6f;
        Transform l2 = null, l3 = null;
        if (lv2 != null) { l2 = Art.Node("lv2", builtT, Vector3.zero); lv2(l2); }
        if (lv3 != null) { l3 = Art.Node("lv3", builtT, Vector3.zero); lv3(l3); }
        levelVis[id] = new[] { l2, l3 };
        // v0.27: some buildings get a whole new model when they level up (in place of the level-1 one + the extra bits)
        if (id == "workbench") NewArt.Levels(builtT, "Workbench", l2, "WorkbenchLv2", l3, "WorkbenchLv3");
        if (id == "workshop") NewArt.Levels(builtT, "Workshop", l2, "WorkshopUpgraded", null, null);
        // a porch roof on a walk-in building fades along with its roof
        var walk = builtT.GetComponentInChildren<WalkIn>(true);
        if (walk != null && walk.fader != null)
            foreach (var lv in new[] { l2, l3 })
                if (lv != null && lv.Find("porchRoof") != null) walk.fader.Add(lv.Find("porchRoof"));
        // v0.26 camp houses: CellCog model outside (ruined / rebuilt / upgraded with its porch), the room inside
        if (id == "house1" || id == "house2")
        {
            if (NewArt.Footprint(ruinT, "HouseRuined", 5.4f, 4.4f, 2.5f, 0f, out _) != null)
                foreach (var r in ruinT.GetComponentsInChildren<Renderer>(true))
                    if (!r.transform.IsChildOf(ruinT.Find("model HouseRuined"))) r.enabled = false;
            if (walk != null)
                NewArt.Outside(walk, walk.shell, l2, ("HouseUpgraded", () => G.BLevel(id) >= 2), ("HouseRebuilt", null));
        }
    }

    // shows the extra bits a building gets as it levels up
    public void RefreshBuilding(string id)
    {
        if (!levelVis.TryGetValue(id, out var v)) return;
        int lvl = G.BLevel(id);
        if (v[0] != null) v[0].gameObject.SetActive(lvl >= 2);
        if (v[1] != null) v[1].gameObject.SetActive(lvl >= 3);
    }

    // zones ---------------------------------------------------------------
    void Node(int zone, Res res, int amount, float r, System.Func<Transform, Transform> model, bool berries = false, float zMin = -1, bool road = true)
    {
        if (!TryPlace(zone, r, out var p, road, zMin)) return;
        var go = new GameObject((berries ? "Berries" : res.ToString()) + " node");
        go.transform.SetParent(Root);
        go.transform.position = p;
        go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
        var vis = model(go.transform);
        float s = R(0.9f, 1.15f);
        vis.localScale = Vector3.one * s;
        go.AddComponent<ResourceNode>().Init(res, amount, zone, vis, r, berries);
        if (res == Res.Wood && !berries)
        {
            // trees turn see-through when you walk behind them
            var fa = go.AddComponent<Fader>();
            fa.occludeAlpha = 0.35f;
            fa.Add(vis);
        }
    }

    void Scatter(int zone, int count, float r, System.Action<Vector3> make, float zMin = -1, float margin = 0)
    {
        for (int i = 0; i < count; i++) if (TryPlace(zone, r, out var p, true, zMin, margin)) make(p);
    }

    // doors face the road
    static float FaceRoad(Vector3 p) => p.x > 0 ? 90 : -90;

    void BuildSuburb()
    {
        Color[] walls = { Art.Hex("#E6D3B3"), Art.Hex("#C8DDE6"), Art.Hex("#E6C8C8"), Art.Hex("#D8E6C8") };
        Color[] roofs = { Art.Hex("#8E4B3A"), Art.Hex("#4A5A7A"), Art.Hex("#6A4A3A") };
        // Maple Street (v0.38): one row of houses each side of the main road, all facing it, none behind another.
        // Even numbers on the west side, odd on the east; every other house has a driveway with a pickup.
        // (one diary page in each of the first six)
        foreach (var lot in MapleLots)
        {
            var p = new Vector3(lot.x, 0, lot.z);
            bool onRoad = lot.rot == OnRoad;
            var wi = Houses.SuburbHouse(Root, p, onRoad ? FaceRoad(p) : lot.rot, lot.variant, lot.index, walls[lot.index % 4], roofs[lot.index % 3]);
            Mark(p, 4.6f);
            if (onRoad) HouseFront(wi, lot.index, lot.drive);
        }
        OffRoad();
        mapleHouses = MapleLots.Length;
        // the street, its front yards and the Alpha Wolf's clearing: no trees, rocks or wrecks
        KeepOut(-MapleX - 3.6f, MapleX + 3.6f, BaseCenter.z + BaseHalfZ, ZoneLen);
        // the Old Gas Station sits on its own spur east of the truck pad
        var gs = SiteFixed[0];
        Mark(gs.c, gs.room);
        KeepOut(Vehicle.HomeSpot.x, gs.c.x - 3f, gs.c.z - 1.8f, gs.c.z + 1.8f);
        Art.P(PrimitiveType.Cube, Root, new Vector3((Vehicle.HomeSpot.x + 2.3f + gs.c.x - gs.room + 0.4f) / 2, 0.011f, gs.c.z), new Vector3(gs.c.x - gs.room + 0.4f - Vehicle.HomeSpot.x - 2.3f, 0.02f, 3.2f), Art.Hex("#8E8A80")).name = "Gas station spur";
        MapRoad((Vehicle.HomeSpot.x + gs.c.x) / 2, gs.c.z, gs.c.x - Vehicle.HomeSpot.x, 3.2f, Art.Hex("#8E8A80"));
        // a truck pad outside the Old Mine
        var mine = new Vector3(-(HalfW - 2.2f) + 6.3f, 0, 25f);
        Mark(mine, 2.6f);
        KeepOut(mine.x - 3f, mine.x + 3f, mine.z - 2.2f, mine.z + 2.2f);
        Art.P(PrimitiveType.Cube, Root, mine + new Vector3(0, 0.012f, 0), new Vector3(6f, 0.02f, 4.4f), Art.Hex("#8E8A80")).name = "Parking";
        MapRoad(mine.x, mine.z, 6f, 4.4f, Art.Hex("#8E8A80"));
        Scatter(0, 4, 2f, p => Models.Car(Root, p, R(0, 360), new[] { Art.Hex("#C0504D"), Art.Hex("#E0B040"), Art.Hex("#8AAA60") }[rng.Next(0, 3)]), 30);

        // a few nodes close to camp for the first minutes
        for (int i = 0; i < 4; i++) Node(0, Res.Wood, 8, 0.7f, t => Models.RoundTree(t), false, 31, true);
        Node(0, Res.Wood, 8, 0.7f, t => Models.RoundTree(t), false, 26);
        Node(0, Res.Wood, 8, 0.7f, t => Models.RoundTree(t), false, 26);
        Node(0, Res.Stone, 6, 0.9f, t => Models.Rock(t), false, 26);
        Node(0, Res.Stone, 6, 0.9f, t => Models.Rock(t), false, 26);
        Node(0, Res.Fiber, 5, 0.5f, t => Models.FiberBush(t), false, 26);
        for (int i = 0; i < 10; i++) Node(0, Res.Wood, 8, 0.7f, t => Models.RoundTree(t));
        for (int i = 0; i < 9; i++) Node(0, Res.Stone, 6, 0.9f, t => Models.Rock(t));
        for (int i = 0; i < 8; i++) Node(0, Res.Scrap, 5, 0.9f, t => Models.ScrapPile(t));
        for (int i = 0; i < 8; i++) Node(0, Res.Fiber, 5, 0.5f, t => Models.FiberBush(t));
        for (int i = 0; i < 6; i++) Node(0, Res.Wood, 4, 0.6f, t => Models.BerryBush(t), true);

        Scatter(0, 30, 0.3f, p => Models.Grass(Root, p, Art.Hex("#6FAF45")));
        Crate(new Vector3(-22, 0, 60));
        Crate(new Vector3(24, 0, 30));
    }

    // v0.36: roads, paths and driveways for the minimap (world centre x/z, width, length along z or x)
    public struct MapStrip { public float x, z, w, d; public Color c; }
    public static readonly List<MapStrip> MapRoads = new List<MapStrip>();
    public static void MapRoad(float x, float z, float w, float d, Color c) => MapRoads.Add(new MapStrip { x = x, z = z, w = w, d = d, c = c });

    // v0.36 playtest ("roads/paths to houses, parking"): a stone path from the front door to the road, and every
    // other house a gravel driveway (with a car on it when there's room)
    // v0.38: Maple Street lots (x, z, look, house number, driveway)
    public const float MapleX = 12.6f; // deep enough front yards that a pickup fits on the driveway off the sidewalk
    // (rot: OnRoad = facing the main road; anything else is a house off the road on its own lane)
    public const float OnRoad = 999f;
    public static readonly (float x, float z, int variant, int index, bool drive, float rot)[] MapleLots =
    {
        (-MapleX, 40f, 0, 0, true, OnRoad), (-MapleX, 50f, 3, 2, true, OnRoad), (-MapleX, 60f, 1, 4, false, OnRoad),
        (MapleX, 44f, 1, 1, true, OnRoad), (MapleX, 54f, 2, 3, true, OnRoad), (MapleX, 64f, 3, 5, false, OnRoad), // no parked cars by the gate: the Alpha Wolf needs room
        (-24.5f, 62.2f, 2, 6, false, 0f), // at the end of the back lane, facing south
    };
    // v0.38: the back lane west of Maple Street: off the road just north of camp, then north behind the houses
    // (the Old Mine's truck pad at its south end, a house and an old shed along it)
    public const float LaneZ = 33.9f, LaneX = -22f;
    // v0.38: explore sites with a fixed lot (centre, room); the rest still take the most open spot in their zone
    public static readonly Dictionary<int, (Vector3 c, float room)> SiteFixed = new Dictionary<int, (Vector3, float)>
    {
        { 0, (new Vector3(22.8f, 0, 38f), 5f) },
        { 1, (new Vector3(18f, 0, 114f), 5f) },
        { 2, (new Vector3(22.5f, 0, 153.5f), 4.8f) },
        { 3, (new Vector3(16f, 0, 270f), 5f) },
        { 4, (new Vector3(15.5f, 0, 300f), 5f) },
    };

    // v0.38: now and then a place off the main road, always on its own dirt lane (playtest: "some houses or
    // structures off the main road too")
    void OffRoad()
    {
        Color dirt = Art.Hex("#A68B5B");
        void Lane(float x0, float x1, float z0, float z1)
        {
            Art.P(PrimitiveType.Cube, Root, new Vector3((x0 + x1) / 2, 0.012f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.02f, z1 - z0), dirt).name = "Dirt lane";
            MapRoad((x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, dirt);
            KeepOut(x0, x1, z0, z1);
        }
        Lane(LaneX - 1.5f, -4.5f, LaneZ - 1.5f, LaneZ + 1.5f);       // off the road, along the camp's north side
        Lane(LaneX - 1.5f, LaneX + 1.5f, 27.2f, 58.4f);               // the back lane, from the mine pad to the house
        Lane(LaneX - 3f, LaneX + 3f, 54.4f, 58.6f);                    // a turning spot in front of the house
        // an old shed facing the lane, with a crate nobody emptied
        var sp = new Vector3(LaneX - 5.6f, 0, 46f);
        var shed = Art.Node("Old shed", Root, sp);
        shed.localEulerAngles = new Vector3(0, 90, 0); // door faces the lane (east)
        var body = Art.P(PrimitiveType.Cube, shed, new Vector3(0, 1.3f, 0), new Vector3(4.4f, 2.6f, 3.6f), Art.Hex("#8A6A4A"), true);
        Art.P(PrimitiveType.Cube, shed, new Vector3(0, 2.75f, 0), new Vector3(4.8f, 0.3f, 4f), new Vector3(0, 0, 6), Art.Hex("#6A4A3A"));
        Art.P(PrimitiveType.Cube, shed, new Vector3(0.6f, 1f, 1.81f), new Vector3(1.1f, 2f, 0.04f), Art.Hex("#4A3A2A")); // door on +z, like the model
        if (NewArt.Box(shed, "RuinedHouse", Vector3.zero, new Vector3(4.6f, 3.2f, 3.8f), 0, NewArt.Fit.Stretch) != null)
            foreach (var r in shed.GetComponentsInChildren<Renderer>()) if (!r.transform.IsChildOf(shed.Find("box RuinedHouse"))) r.enabled = false;
        Obstacles.Add(shed, new Vector3(0, 0, 0), 2.2f, 1.8f);
        Mark(sp, 3.2f);
        KeepOut(sp.x + 1.8f, LaneX - 1.5f, sp.z - 2f, sp.z + 2f); // its yard
        var ct = Art.Node("Shed crate", Root, sp + new Vector3(2.6f, 0, -1.4f));
        Models.Crate(ct, Art.Hex("#8A6A3A"));
        var cache = ct.gameObject.AddComponent<Cache>();
        cache.id = "shed_lane"; cache.label = "old crate"; cache.main = Res.Wood; cache.range = 2.2f; cache.once = true;
        cache.lid = ct.GetChild(2);
        // the house at the lane's end: its yard
        KeepOut(LaneX - 7f, LaneX + 1.5f, 54.4f, 59f);
    }

    void HouseFront(WalkIn w, int index, bool drive)
    {
        if (w == null || w.shell == null) return;
        var s = w.shell;
        float mx = s.mx;
        var door = s.root.TransformPoint(new Vector3(1.5f * mx, 0, -s.D / 2 - 0.2f));
        var toRoad = new Vector3(Mathf.Sign(door.x) * 3.1f, 0, door.z) - door; toRoad.y = 0;
        float len = toRoad.magnitude;
        if (len < 0.5f || len > 40f) return;
        var dir = toRoad / len;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        for (float d = 0.35f; d < len; d += 0.75f)
        {
            var sp = door + dir * d + new Vector3(dir.z, 0, -dir.x) * ((Mathf.RoundToInt(d / 0.75f) % 2 == 0) ? 0.12f : -0.12f);
            Art.P(PrimitiveType.Cylinder, Root, sp + Vector3.up * 0.018f, new Vector3(0.6f, 0.018f, 0.5f), Art.Hex("#A9A59C")).name = "Path stone";
        }
        for (float d = 0.6f; d < len; d += 1.4f) Mark(door + dir * d, 0.7f);
        var pm = door + toRoad / 2;
        MapRoad(pm.x, pm.z, Mathf.Abs(toRoad.x) + 0.6f, Mathf.Abs(toRoad.z) + 0.6f, Art.Hex("#A9A59C"));
        if (!drive) return;
        var side = s.root.TransformPoint(new Vector3(-2.3f * mx, 0, -s.D / 2 - 0.1f));
        var sTo = new Vector3(Mathf.Sign(side.x) * 3.1f, 0, side.z) - side; sTo.y = 0;
        float sl = sTo.magnitude;
        if (sl < 1f || sl > 40f) return;
        var mid = side + sTo / 2;
        var gv = Art.P(PrimitiveType.Cube, Root, mid + Vector3.up * 0.013f, new Vector3(2.6f, 0.02f, sl), new Vector3(0, yaw, 0), Art.Hex("#8E8A80"));
        gv.name = "Driveway";
        MapRoad(mid.x, mid.z, Mathf.Abs(sTo.x) + 1.6f, Mathf.Abs(sTo.z) + 1.6f, Art.Hex("#8E8A80"));
        for (float d = 0.8f; d < sl; d += 1.6f) Mark(side + sTo.normalized * d, 1.3f);
        if (sl < 5f) return;
        // an intact pickup on the driveway: search it for parts (v0.36 playtest: "a car I can search for parts")
        var cp = side + sTo.normalized * 2.5f;
        Models.Car(Root, cp, yaw, new[] { Art.Hex("#3E6E8E"), Art.Hex("#B5533C"), Art.Hex("#8AAA60") }[(index / 2) % 3], "PickupTruck");
        var car = Root.GetChild(Root.childCount - 1);
        var trunk = Art.Node("Car trunk", car, new Vector3(0, 0, -2.3f));
        var cache = trunk.gameObject.AddComponent<Cache>();
        cache.id = "car_maple" + index; cache.label = "parked pickup"; cache.main = Res.Scrap;
        cache.lootMult = 1.2f; cache.bonus = Item.SpareParts; cache.bonusChance = 0.5f; cache.range = 2.2f; cache.once = true;
    }

    // claims room for a walk-in building before the zone fills up with trees and clutter
    void Plot(string id, int zone, float r, float zMin = -1)
    {
        var keep = rng;
        rng = plotRng;
        if (TryPlace(zone, r, out var p, true, zMin, 1.5f)) plots[id] = p;
        rng = keep;
    }

    void BuildForest()
    {
        for (int i = 0; i < 26; i++) Node(1, Res.Wood, 10, 0.6f, t => Models.PineTree(t));
        for (int i = 0; i < 10; i++) Node(1, Res.Stone, 7, 0.9f, t => Models.Rock(t));
        for (int i = 0; i < 4; i++) Node(1, Res.Scrap, 5, 0.9f, t => Models.ScrapPile(t));
        for (int i = 0; i < 12; i++) Node(1, Res.Fiber, 6, 0.5f, t => Models.FiberBush(t));
        for (int i = 0; i < 8; i++) Node(1, Res.Wood, 4, 0.6f, t => Models.BerryBush(t), true);
        Scatter(1, 6, 2.2f, p => Models.Log(Root, p, R(0, 180), R(2.5f, 4f)));
        Scatter(1, 25, 0.3f, p => Models.Mushroom(Root, p));
        Scatter(1, 30, 0.3f, p => Models.Grass(Root, p, Art.Hex("#4E8F3A")));

        // ranger's cabin: log #2 is on the floor inside
        Houses.LogCabin(Root, RangerCabin, -90, "ranger", "Ranger's cabin", true);
        Crate(new Vector3(25.5f, 0, 123));
        Crate(new Vector3(-10, 0, 90));
    }

    void BuildCity()
    {
        // v0.40: blocks along the streets, each with street frontage (see CityBlocks)
        foreach (var b in CityBlocks) Models.Building(Root, b.c, b.size, b.c.x < 0 ? 90 : -90, true);
        Scatter(2, 8, 2f, p => Models.Car(Root, p, R(0, 360), new[] { Art.Hex("#7A7A7A"), Art.Hex("#A05A3A"), Art.Hex("#3A5A7A") }[rng.Next(0, 3)]), 146);
        Scatter(2, 10, 1.2f, p => Models.Rubble(Root, p, rng), 146);
        for (int i = 0; i < 16; i++) Node(2, Res.Scrap, 6, 0.9f, t => Models.ScrapPile(t));
        for (int i = 0; i < 8; i++) Node(2, Res.Stone, 7, 0.9f, t => Models.Rock(t));
        for (int i = 0; i < 5; i++) Node(2, Res.Wood, 6, 0.5f, t => Models.DeadTree(t));
        for (int i = 0; i < 5; i++) Node(2, Res.Fiber, 5, 0.5f, t => Models.FiberBush(t));

        // the crater + living crystal
        var crater = Art.Node("Crater", Root, CraterCenter);
        // top sits clearly above the road and sidewalks (they used to share a height and flickered)
        Art.P(PrimitiveType.Cylinder, crater, new Vector3(0, 0.04f, 0), new Vector3(16, 0.035f, 16), Art.Hex("#4A3F55"));
        for (int i = 0; i < 14; i++)
        {
            float a = i * (360f / 14) * Mathf.Deg2Rad;
            if (Mathf.Abs(Mathf.Sin(a) * 8.5f) < 6.2f) { R(0, 1); R(0, 1); R(0, 1); R(0, 1); continue; } // v0.40: the avenue runs through the crater: no rocks on it
            Art.P(PrimitiveType.Cube, crater, new Vector3(Mathf.Sin(a) * 8.5f, 0.5f, Mathf.Cos(a) * 8.5f), new Vector3(R(1.5f, 2.5f), R(0.6f, 1.4f), 1.2f),
                new Vector3(R(-15, 15), -i * (360f / 14), R(-20, 20)), Art.Hex("#5A5060"), true);
        }
        var hole = Art.P(PrimitiveType.Sphere, crater, new Vector3(0, 0.3f, 0), new Vector3(3, 1.6f, 3), Art.Hex("#2E2438"));
        // v0.34: flat (it was fitted by width, so the rim stood ~6 m tall and you disappeared inside)
        // v0.44 playtest ("I sink into the graphics" here at night): the rim stood 0.4 m and the middle 0.9 m over the road you
        // walk on. Lower, and the middle (the dark mound / the model's peak) is solid.
        if (NewArt.Box(crater, "Crater", Vector3.zero, new Vector3(13f, 0.32f, 13f), 0, NewArt.Fit.Stretch) != null) hole.GetComponent<Renderer>().enabled = false;
        Art.Solid(crater, new Vector3(0, 0.8f, 0), new Vector3(2.2f, 1.6f, 2.2f));
        Art.PointLight(crater, new Vector3(0, 2, 0), Models.Crystal, 16, 2);
        for (int i = 0; i < 7; i++)
        {
            float a = i * (360f / 7) * Mathf.Deg2Rad;
            Vector3 p = CraterCenter + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 5f;
            CrystalNode(p, 2);
        }
        Crate(new Vector3(-27, 0, 157));
        Crate(new Vector3(26.5f, 0, 161));
        Crate(new Vector3(-17.2f, 0, 192.5f));
    }

    void CrystalNode(Vector3 p, int zone)
    {
        var go = new GameObject("Crystal node");
        go.transform.SetParent(Root);
        go.transform.position = p;
        var vis = Models.CrystalCluster(go.transform);
        go.AddComponent<ResourceNode>().Init(Res.Crystal, 2, zone, vis, 0.8f, false);
    }

    void BuildFrozen()
    {
        const int Z = 3;
        // research station in the middle
        // v0.40: the station sits east of the road behind the hut; the containers are off the road
        Models.Dome(Root, new Vector3(11, 0, 255), 7f);
        Models.Dome(Root, new Vector3(19, 0, 242), 5f);
        Models.Dish(Root, new Vector3(21.5f, 0, 257));
        Models.Container(Root, new Vector3(24.5f, 0, 232), 0, Art.Hex("#C0504D"));
        Models.Container(Root, new Vector3(-8, 0, 262), 10, Art.Hex("#4F81BD"));
        Models.Container(Root, new Vector3(-12, 0, 230), 70, Art.Hex("#E0B040"));
        foreach (var p in new[] { new Vector3(11, 0, 255), new Vector3(19, 0, 242), new Vector3(21.5f, 0, 257), new Vector3(24.5f, 0, 232), new Vector3(-8, 0, 262), new Vector3(-12, 0, 230) })
            Mark(p, 4f);
        Mark(new Vector3(-18, 0, 248), 2.5f);
        Mark(new Vector3(12, 0, 247), 2f);
        DayNight.NightLights.Add(Art.PointLight(Models.LampPost(Root, new Vector3(5, 0, 249)), new Vector3(0, 2.6f, 0), Art.Hex("#BFE3FF"), 10, 2));

        for (int i = 0; i < 18; i++) Node(Z, Res.Wood, 10, 0.6f, t => Models.SnowPine(t));
        for (int i = 0; i < 10; i++) Node(Z, Res.Stone, 8, 0.9f, t => Models.SnowRock(t));
        for (int i = 0; i < 10; i++) Node(Z, Res.Scrap, 7, 0.9f, t => Models.ScrapPile(t));
        for (int i = 0; i < 5; i++) Node(Z, Res.Fiber, 6, 0.5f, t => Models.FiberBush(t));
        for (int i = 0; i < 4; i++) if (TryPlace(Z, 0.8f, out var cp)) CrystalNode(cp, Z);
        Scatter(Z, 18, 1f, p => Models.SnowPile(Root, p, R(0.8f, 1.8f)));
        Crate(new Vector3(-25, 0, 270));
        Crate(new Vector3(26, 0, 226));
    }

    void BuildHollow()
    {
        const int Z = 4;
        // the heart's arena
        Mark(HeartCenter, 10f);
        var arena = Art.Node("HeartArena", Root, HeartCenter);
        Art.P(PrimitiveType.Cylinder, arena, new Vector3(0, 0.02f, 0), new Vector3(18, 0.03f, 18), Art.Hex("#2E2438"));
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f * Mathf.Deg2Rad;
            var t = Art.Node("ArenaSpire", arena, new Vector3(Mathf.Sin(a) * 10.5f, 0, Mathf.Cos(a) * 10.5f));
            t.localScale = Vector3.one * R(1.2f, 1.8f);
            Models.Spire(t, true, i % 3 == 0, "HeartPillar");
        }
        Art.P(PrimitiveType.Cylinder, arena, new Vector3(0, 0.3f, 0), new Vector3(5, 0.3f, 5), Art.Hex("#3E3550"), true);
        spots["heart"] = HeartCenter;

        // overgrown hospital
        Models.Hospital(Root, new Vector3(-17, 0, 302));
        Mark(new Vector3(-17, 0, 302), 7f);
        Models.Car(Root, new Vector3(-9, 0, 296), 120, Color.white);
        Mark(new Vector3(-9, 0, 296), 2f);
        Mark(new Vector3(7, 0, 316.5f), 2f);

        Scatter(Z, 12, 1.5f, p => { var t = Art.Node("Spire", Root, p); t.localScale = Vector3.one * R(0.8f, 1.5f); Models.Spire(t, true, false); });
        for (int i = 0; i < 12; i++) if (TryPlace(Z, 0.8f, out var cp) && i % 3 != 2) CrystalNode(cp, Z); // keep the rng draws, fewer crystals
        for (int i = 0; i < 7; i++) Node(Z, Res.Wood, 6, 0.5f, t => Models.DeadTree(t));
        for (int i = 0; i < 8; i++) Node(Z, Res.Stone, 8, 0.9f, t => Models.Rock(t));
        for (int i = 0; i < 8; i++) Node(Z, Res.Scrap, 7, 0.9f, t => Models.ScrapPile(t));
        for (int i = 0; i < 4; i++) Node(Z, Res.Fiber, 5, 0.5f, t => Models.FiberBush(t));
        Crate(new Vector3(24, 0, 300));
    }

    // explore sites ------------------------------------------------------------
    public static readonly string[] SiteIds = { "gas", "quarry", "junkyard", "plane", "grotto" };
    public static readonly string[] SiteNames = { "Old Gas Station", "Old Quarry", "Junkyard", "Crashed Cargo Plane", "Crystal Grotto" };

    void BuildSites()
    {
        foreach (var lot in siteLots) placed.Remove(lot);
        for (int z = 0; z < SiteIds.Length; z++)
        {
            float clear; Vector3 c;
            if (SiteFixed.TryGetValue(z, out var fx)) { c = fx.c; clear = fx.room; }
            else
            {
                clear = Clearing(z, out c);
                if (clear < 3.2f) { Debug.LogWarning($"No room for site {SiteIds[z]} (best {clear:0.0}m)"); continue; }
                Mark(c, Mathf.Min(clear, 6.5f) - 0.5f);
            }
            // compact layout for a ~4m clearing: props at the back, sign in front, two caches in the middle, deposits on the sides
            Res rich = z == 1 ? Res.Stone : z == 4 ? Res.Crystal : z == 3 ? Res.Stone : Res.Scrap;
            var site = Art.Node("Site " + SiteNames[z], Root, c);
            var es = site.gameObject.AddComponent<ExploreSite>();
            es.id = SiteIds[z]; es.title = SiteNames[z]; es.zone = z; es.room = clear;
            es.rich = z == 3 ? "scrap and stone" : Data.ResNames[(int)rich].ToLower();
            SiteProps(z, site);
            Vector3[] spots = { new Vector3(-3f, 0, 0.6f), new Vector3(3f, 0, 0.6f), new Vector3(-2.7f, 0, -2f), new Vector3(2.7f, 0, -2f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var p = c + spots[i];
                Res res = z == 3 ? (i % 2 == 0 ? Res.Scrap : Res.Stone) : rich;
                if (res == Res.Crystal) { CrystalNode(p, z); var cn = ResourceNode.All[ResourceNode.All.Count - 1]; cn.maxAmount = cn.amount = 4; }
                else NodeAt(z, res, 12, 0.9f, p, res == Res.Scrap ? (System.Func<Transform, Transform>)(t => Models.ScrapPile(t)) : z >= 3 ? t => Models.SnowRock(t) : t => Models.Rock(t));
            }
            for (int i = 0; i < 2; i++)
            {
                var t = Art.Node("Cache", site, new Vector3(i == 0 ? -1.2f : 1.2f, 0, -0.9f));
                t.localEulerAngles = new Vector3(0, i == 0 ? 12 : -12, 0);
                Models.Crate(t, z == 4 ? Art.Hex("#6B3FA0") : Art.Hex("#8A6A3A"));
                var cache = t.gameObject.AddComponent<Cache>();
                cache.id = SiteIds[z] + "_cache" + i; cache.label = z == 3 ? "cargo crate" : z == 2 ? "car trunk" : "old crate"; cache.once = true;
                cache.main = z == 3 ? Res.Scrap : rich;
                cache.lid = t.GetChild(2);
            }
            // v0.31: something to use there every day (see SiteFeature)
            var feat = Art.Node("Feature", site, new Vector3(0, 0, 1.1f)).gameObject.AddComponent<SiteFeature>();
            feat.site = z; feat.ring = "site_" + SiteIds[z]; feat.range = 2.2f;
            var ft = feat.transform;
            if (z == 4)
            {
                Art.P(PrimitiveType.Cylinder, ft, new Vector3(0, 0.03f, 0), new Vector3(1.4f, 0.03f, 1.1f), Art.Hex("#7FE3FF"), false, 1.2f);
                NewArt.Box(ft, "CrystalRock", new Vector3(0.9f, 0, 0.3f), new Vector3(0.7f, 0.8f, 0.7f), 40, NewArt.Fit.Longest);
            }
            else
            {
                string fk = new[] { "GasPump", "RockCluster", "ScrapPile", "Locker" }[z];
                var fs = new[] { new Vector3(0.6f, 1.6f, 0.5f), new Vector3(1f, 0.8f, 1f), new Vector3(1f, 0.8f, 1f), new Vector3(0.6f, 1.8f, 0.5f) }[z];
                if (NewArt.Box(ft, fk, Vector3.zero, fs, 180, NewArt.Fit.Longest) == null)
                    Art.P(PrimitiveType.Cube, ft, new Vector3(0, fs.y / 2, 0), fs, z == 0 ? Art.Hex("#C0392B") : z == 3 ? Art.Hex("#6B7A86") : Models.Rust);
            }
            // ringed with junk: clear a pile to get in
            Enclose(site, Mathf.Max(4.3f, clear - 0.2f), z, "site_" + SiteIds[z], SiteDebris[z, 0], SiteDebris[z, 1]);
        }

        // hidden stashes: two small pockets per zone, each with a cache inside a ring of junk
        for (int z = 0; z < ZoneCount; z++)
            for (int k = 0; k < 2; k++)
            {
                float clear = Clearing(z, out var c);
                if (clear < 2.9f) continue;
                Mark(c, 3.1f);
                var pocket = Art.Node($"Hidden stash {z}-{k}", Root, c);
                pocket.rotation = Quaternion.Euler(0, R(0, 360), 0);
                var t = Art.Node("Cache", pocket, Vector3.zero);
                Models.Crate(t, Art.Hex("#5A6B4A"));
                var cache = t.gameObject.AddComponent<Cache>();
                cache.id = $"stash{z}_{k}"; cache.label = "hidden stash"; cache.hidden = true; cache.once = true;
                cache.main = z == 1 ? Res.Stone : z == 4 ? Res.Crystal : Res.Scrap;
                cache.lid = t.GetChild(2);
                Enclose(pocket, 2.3f, z, $"stash{z}_{k}", PocketDebris[z, k], PocketDebris[z, 1 - k]);
            }
    }

    // each ring is junk piles of two kinds: the one at the front, and the one round the rest
    static readonly Debris.Kind[,] SiteDebris =
    {
        { Debris.Kind.Rubble, Debris.Kind.Junk }, { Debris.Kind.Logs, Debris.Kind.Rubble }, { Debris.Kind.Wreck, Debris.Kind.Junk },
        { Debris.Kind.Ice, Debris.Kind.Wreck }, { Debris.Kind.Crystal, Debris.Kind.Crystal },
    };
    static readonly Debris.Kind[,] PocketDebris =
    {
        { Debris.Kind.Logs, Debris.Kind.Rubble }, { Debris.Kind.Logs, Debris.Kind.Rubble }, { Debris.Kind.Rubble, Debris.Kind.Wreck },
        { Debris.Kind.Ice, Debris.Kind.Rubble }, { Debris.Kind.Crystal, Debris.Kind.Rubble },
    };

    // a closed ring of junk piles round an area (v0.23, no more fences). Every pile can be cleared, and any one
    // you clear is a way in. The front pile (local -z) keeps the ring's own id so older saves stay open.
    void Enclose(Transform area, float radius, int zone, string id, Debris.Kind front, Debris.Kind rest)
    {
        int n = Mathf.Max(8, Mathf.RoundToInt(2 * Mathf.PI * radius / 2.1f));
        float step = 360f / n, w = 2 * Mathf.PI * radius / n + 0.35f;
        int seed = 0; foreach (char ch in id) seed = seed * 31 + ch;
        for (int k = 0; k < n; k++)
        {
            float a = 180f + k * step; // the front first
            var kind = k == 0 ? front : (k % 3 == 0 ? front : rest);
            var dn = Art.Node("Debris", area, new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0, Mathf.Cos(a * Mathf.Deg2Rad)) * radius);
            dn.localRotation = Quaternion.Euler(0, a, 0);
            var blocker = Art.Node("blocker", dn, Vector3.zero);
            JunkPile(blocker, kind, w, seed + k * 7919);
            PileModels(blocker, kind, w, seed + k * 7919);
            Obstacles.Add(blocker, Vector3.zero, w / 2f, 0.55f);
            var d = dn.gameObject.AddComponent<Debris>();
            d.id = k == 0 ? id : id + "_" + k; d.ring = id; d.kind = kind; d.blocker = blocker.gameObject; d.range = 2.4f;
        }
    }

    // one pile in the ring, w wide along local x. Made with its own random numbers so the world's don't shift.
    static void JunkPile(Transform t, Debris.Kind kind, float w, int seed)
    {
        // one solid block for the whole pile: the real character controller climbs anything under 0.4 m, so a pile
        // built from low pieces (a log on a dirt base) could be stepped over. This can't be (v0.24)
        var solid = Art.Node("solid", t, new Vector3(0, 0.6f, 0));
        solid.gameObject.AddComponent<BoxCollider>().size = new Vector3(w, 1.2f, 1.1f);
        var rng = new System.Random(seed);
        float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        Vector3 Tilt(float max) => new Vector3(Rn(-max, max), Rn(0, 360), Rn(-max, max));
        Color stoneA = Art.Hex("#A8A49C"), stoneB = Art.Hex("#8E8A82"), dirt = Art.Hex("#7A6A55");
        switch (kind)
        {
            case Debris.Kind.Rubble: // a mound of broken concrete with bent rebar
                Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.3f, 0), new Vector3(w, 0.6f, 1.1f), new Vector3(0, Rn(-4, 4), 0), dirt);
                for (int k = 0; k < 5; k++)
                {
                    float x = -w / 2 + 0.35f + k * (w - 0.7f) / 4f + Rn(-0.15f, 0.15f);
                    float sz = Rn(0.45f, 0.8f);
                    Art.P(PrimitiveType.Cube, t, new Vector3(x, 0.55f + Rn(0, 0.25f), Rn(-0.25f, 0.25f)), new Vector3(sz, sz * Rn(0.6f, 1f), sz * Rn(0.7f, 1.1f)), Tilt(25), k % 2 == 0 ? stoneA : stoneB);
                }
                for (int k = 0; k < 2; k++) Art.P(PrimitiveType.Cube, t, new Vector3(Rn(-w / 3, w / 3), 0.95f, Rn(-0.2f, 0.2f)), new Vector3(0.05f, Rn(0.5f, 0.8f), 0.05f), new Vector3(Rn(-35, 35), 0, Rn(-35, 35)), Models.Rust);
                break;
            case Debris.Kind.Junk: // a scrap heap: rusty sheets, a tire, a barrel, old planks
                Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.3f, 0), new Vector3(w, 0.6f, 1.1f), new Vector3(0, Rn(-4, 4), 0), Art.Hex("#6E6558"));
                for (int k = 0; k < 3; k++)
                    Art.P(PrimitiveType.Cube, t, new Vector3(Rn(-w / 2 + 0.4f, w / 2 - 0.4f), 0.7f + Rn(0, 0.2f), Rn(-0.25f, 0.25f)), new Vector3(Rn(0.6f, 1f), 0.05f, Rn(0.5f, 0.8f)), new Vector3(Rn(-30, 30), Rn(0, 360), Rn(-30, 30)),
                        k == 1 ? Art.Hex("#5A6A7A") : Models.Rust);
                Art.P(PrimitiveType.Cylinder, t, new Vector3(Rn(-w / 3, w / 3), 0.75f, Rn(-0.2f, 0.2f)), new Vector3(0.65f, 0.12f, 0.65f), new Vector3(Rn(60, 90), Rn(0, 180), 0), Art.Hex("#222222"));
                if (rng.NextDouble() < 0.6) Models.Barrel(t, new Vector3(Rn(-w / 2 + 0.4f, w / 2 - 0.4f), 0.55f, Rn(-0.2f, 0.2f)), rng.NextDouble() < 0.5 ? Art.Hex("#4F7CAC") : Art.Hex("#B03A2E"));
                Art.P(PrimitiveType.Cube, t, new Vector3(Rn(-w / 3, w / 3), 0.9f, 0), new Vector3(Rn(0.9f, 1.3f), 0.08f, 0.18f), new Vector3(0, Rn(-40, 40), Rn(-20, 20)), Models.Wood);
                break;
            case Debris.Kind.Logs: // fallen logs and branches
                Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.15f, 0), new Vector3(w, 0.3f, 1f), dirt);
                for (int k = 0; k < 3; k++)
                    Art.P(PrimitiveType.Cylinder, t, new Vector3(Rn(-0.2f, 0.2f), 0.3f + k * 0.32f, (k - 1) * 0.2f), new Vector3(0.42f, w / 2f + Rn(0, 0.3f), 0.42f), new Vector3(0, Rn(-14, 14), 90), k == 1 ? Models.DarkWood : Models.Wood);
                Art.P(PrimitiveType.Cube, t, new Vector3(Rn(-w / 3, w / 3), 1f, 0), new Vector3(0.6f, 0.35f, 0.5f), Tilt(15), Models.Leaf);
                break;
            case Debris.Kind.Wreck: // a crushed car body or plane panels
                Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.5f, 0), new Vector3(w, 1f, 1f), new Vector3(0, Rn(-6, 6), Rn(-5, 5)), Models.Rust);
                Art.P(PrimitiveType.Cube, t, new Vector3(Rn(-w / 4, w / 4), 1.15f, 0), new Vector3(w * 0.45f, 0.35f, 0.8f), new Vector3(0, Rn(-12, 12), Rn(-10, 10)), Art.Hex("#5A6A7A"));
                Art.P(PrimitiveType.Cylinder, t, new Vector3(Rn(-w / 3, w / 3), 0.35f, -0.55f), new Vector3(0.7f, 0.12f, 0.7f), new Vector3(90, 0, 0), Art.Hex("#222222"));
                break;
            case Debris.Kind.Ice: // a snow drift with ice blocks frozen into it
                Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.4f, 0), new Vector3(w, 0.8f, 1.1f), new Vector3(0, Rn(-4, 4), 0), Models.Snow);
                for (int k = 0; k < 3; k++) Art.P(PrimitiveType.Cube, t, new Vector3(-w / 3 + k * w / 3 + Rn(-0.2f, 0.2f), 0.9f, Rn(-0.2f, 0.2f)), new Vector3(Rn(0.4f, 0.7f), Rn(0.4f, 0.8f), 0.5f), Tilt(15), Models.Ice, false, 0.2f);
                break;
            default: // crystal growth out of dark rock
                Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.35f, 0), new Vector3(w, 0.7f, 1f), new Vector3(0, Rn(-4, 4), 0), Art.Hex("#4A4058"));
                for (int k = 0; k < 4; k++)
                    Art.P(PrimitiveType.Cube, t, new Vector3(-w / 2 + 0.4f + k * (w - 0.8f) / 3f, 0.9f, Rn(-0.2f, 0.2f)), new Vector3(0.4f, Rn(1f, 1.6f), 0.4f), new Vector3(Rn(-15, 15), Rn(0, 90), Rn(-15, 15)), Models.Crystal, false, 1.2f);
                break;
        }
    }

    // v0.31: the piles were blocky. Dress each one with models (rubble, scrap, logs, snow, crystal rock) and hide the
    // blocks; the one solid collider stays, so they block the same as before.
    static void PileModels(Transform t, Debris.Kind kind, float w, int seed)
    {
        var rng = new System.Random(seed ^ 0x5EED);
        float Rn(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        var olds = NewArt.Shown(t);
        bool any = false;
        void Put(string key, float x, float y, float z, Vector3 size, float yaw, NewArt.Fit fit = NewArt.Fit.Longest)
        {
            var b = NewArt.Box(t, key, new Vector3(x, y, z), size, yaw, fit);
            if (b != null) { any = true; b.localPosition = new Vector3(x, y, z); }
        }
        switch (kind)
        {
            case Debris.Kind.Rubble:
                Put("Rubble", -w * 0.24f, 0, Rn(-0.1f, 0.1f), new Vector3(w * 0.62f, 0.9f, w * 0.62f), Rn(0, 360));
                Put("Rubble", w * 0.24f, 0, Rn(-0.1f, 0.1f), new Vector3(w * 0.55f, 0.8f, w * 0.55f), Rn(0, 360));
                break;
            case Debris.Kind.Junk:
                Put("ScrapPile", -w * 0.18f, 0, 0, new Vector3(w * 0.66f, 1.1f, w * 0.66f), Rn(0, 360));
                Put("Rubble", w * 0.3f, 0, Rn(-0.1f, 0.1f), new Vector3(w * 0.42f, 0.6f, w * 0.42f), Rn(0, 360));
                break;
            case Debris.Kind.Wreck:
                Put("ScrapPile", -w * 0.22f, 0, 0, new Vector3(w * 0.6f, 1.1f, w * 0.6f), Rn(0, 360));
                Put("ScrapPile", w * 0.24f, 0, Rn(-0.1f, 0.1f), new Vector3(w * 0.55f, 1f, w * 0.55f), Rn(0, 360));
                break;
            case Debris.Kind.Logs:
                Put("FallenLog", 0, 0, -0.18f, new Vector3(w, 0.55f, 0.6f), Rn(-5, 5), NewArt.Fit.Stretch);
                Put("FallenLog", Rn(-0.2f, 0.2f), 0.42f, 0.18f, new Vector3(w * 0.8f, 0.5f, 0.55f), Rn(-10, 10), NewArt.Fit.Stretch);
                break;
            case Debris.Kind.Ice:
                Put("SnowPile", -w * 0.24f, 0, 0, new Vector3(w * 0.62f, 1f, w * 0.62f), Rn(0, 360));
                Put("SnowPile", w * 0.24f, 0, Rn(-0.1f, 0.1f), new Vector3(w * 0.55f, 0.85f, w * 0.55f), Rn(0, 360));
                break;
            case Debris.Kind.Crystal:
                Put("CrystalRock", -w * 0.24f, 0, 0, new Vector3(w * 0.55f, 1.3f, w * 0.55f), Rn(0, 360));
                Put("CrystalRock", w * 0.24f, 0, 0, new Vector3(w * 0.5f, 1.1f, w * 0.5f), Rn(0, 360));
                break;
        }
        if (any) NewArt.Hide(olds);
    }

    // v0.31: two dens per zone, off the road: a pack that stays put guarding a hoard
    void BuildDens()
    {
        var packs = new[]
        {
            (new[] { EnemyKind.Wolf, EnemyKind.Wolf, EnemyKind.Wolf }, "Wolf den", Res.Scrap),
            (new[] { EnemyKind.Wolf, EnemyKind.Wolf, EnemyKind.Boar, EnemyKind.Boar }, "Wolf den", Res.Wood),
            (new[] { EnemyKind.Raider, EnemyKind.Raider, EnemyKind.RaiderArcher, EnemyKind.Raider }, "Raider camp", Res.Scrap),
            (new[] { EnemyKind.FrostWolf, EnemyKind.FrostWolf, EnemyKind.FrostWolf, EnemyKind.Mutant }, "Frost den", Res.Iron),
            (new[] { EnemyKind.Crawler, EnemyKind.Crawler, EnemyKind.Crawler, EnemyKind.Mutant }, "Crawler nest", Res.Crystal),
        };
        for (int z = 0; z < ZoneCount; z++)
        {
            int made = 0;
            if (DenSpots.TryGetValue(z, out var fixedDens)) { foreach (var d in fixedDens) MakeDen(z, made++, d, packs[z]); continue; } // v0.40
            for (int tries = 0; tries < 2 && made < 2; tries++)
            {
                // the most open spot left in the zone (off the road)
                float clear = Clearing(z, out var p);
                if (clear < 2.8f) break;
                if ((z == 4 && (p - HeartCenter).magnitude < 22f) || (z == 2 && (p - CraterCenter).magnitude < 16f)) { Mark(p, clear); tries--; if (tries < -6) break; continue; }
                Mark(p, Mathf.Min(clear, 5f));
                MakeDen(z, made++, p, packs[z]);
            }
            // a crowded zone: put the den out in the zone's side area instead (they're roomy since v0.31)
            var side = Areas.Find(a => !a.cave && a.zone == z);
            for (int tries = 0; side != null && made < 2 && tries < 80; tries++)
            {
                var p = side.Clamp(new Vector3(R(side.x0, side.x1), 0, R(side.z0, side.z1)), 7f);
                if (Mathf.Abs(Mathf.Abs(p.x) - HalfW) < 12f) continue; // not by the way in
                if ((Obstacles.Resolve(p, 2.6f) - p).sqrMagnitude > 0.01f) continue;
                bool far = true;
                foreach (var d0 in Den.All) if ((d0.transform.position - p).magnitude < 14f) far = false;
                foreach (var n in ResourceNode.All) if ((n.transform.position - p).magnitude < 3.5f) far = false;
                foreach (var it in Interactable.All) if ((it.transform.position - p).magnitude < 4f) far = false;
                if (!far) continue;
                MakeDen(z, made++, p, packs[z]);
            }
            if (made < 2) Debug.LogWarning($"Only {made} dens in zone {z}");
        }
    }

    void MakeDen(int z, int n, Vector3 p, (EnemyKind[] pack, string title, Res loot) kind)
    {
        var (pack, title, loot) = kind;
        var t = Art.Node(title, Root, p);
        t.localEulerAngles = new Vector3(0, R(0, 360), 0);
        // what's there: a den for animals, a little camp for raiders, a dark nest for crawlers
        if (z == 2)
        {
            var tn = Art.Node("Tent", t, new Vector3(-2.2f, 0, 1.6f)); tn.localEulerAngles = new Vector3(0, 30, 0); Models.Tent(tn);
            Models.Barricade(t, new Vector3(2.6f, 0, -1.2f), 70);
            Models.Campfire(t, new Vector3(0.6f, 0, -0.4f));
        }
        else if (NewArt.Box(t, z == 4 ? "CrystalRock" : z == 3 ? "IcyRock" : "WolfDen", new Vector3(-1.8f, 0, 1.6f), new Vector3(2.8f, 1.8f, 2.8f), R(0, 360), NewArt.Fit.Longest) == null)
            Art.P(PrimitiveType.Sphere, t, new Vector3(-1.8f, 0.6f, 1.6f), new Vector3(2.6f, 1.4f, 2.4f), z == 3 ? Models.Snow : z == 4 ? Art.Hex("#4A4058") : Art.Hex("#6E6458"), true);
        else Art.Solid(t, new Vector3(-1.8f, 0.7f, 1.6f), new Vector3(2.2f, 1.4f, 2.0f)); // v0.44: the model alone had nothing solid
        for (int b = 0; b < 4; b++) Art.P(PrimitiveType.Cube, t, new Vector3(R(-2, 2), 0.06f, R(-2, 2)), new Vector3(0.5f, 0.06f, 0.12f), new Vector3(0, R(0, 180), 0), new Color(0.88f, 0.86f, 0.8f)); // old bones
        // the hoard
        var c = Art.Node("Hoard", t, new Vector3(1.4f, 0, 1.2f));
        Models.Crate(c, Art.Hex("#8A5A2E"));
        var k = c.gameObject.AddComponent<Cache>();
        k.id = $"den_{z}_{n}_hoard"; k.label = z == 2 ? "raiders' stash" : "hoard"; k.main = loot; k.lootMult = 1.8f; k.lid = c.childCount > 2 ? c.GetChild(2) : null;
        Obstacles.Add(c, Vector3.zero, 0.6f, 0.6f);
        var den = t.gameObject.AddComponent<Den>();
        den.id = $"{z}_{n}"; den.title = title; den.zone = z; den.pack = pack; den.radius = z == 2 ? 7f : 6f;
    }

    // a travel tower near the entrance of every zone past the suburb
    void BuildTowers()
    {
        for (int z = 1; z < ZoneCount; z++)
        {
            var p = TowerSpots[z]; // v0.40: fixed, with a pad on its road side
            var t = Art.Node("Travel tower " + z, Root, p);
            t.rotation = Quaternion.Euler(0, p.x > 0 ? -90 : 90, 0); // face the road
            var ruin = Models.RadioMast(t, false);
            var built = Models.RadioMast(t, true);
            NewArt.Apply(built, "TravelTower");
            Art.P(PrimitiveType.Sphere, built, new Vector3(0, 6.6f, 0), Vector3.one * 0.45f, new Color(0.45f, 0.85f, 1f), false, 3f);
            Art.PointLight(built, new Vector3(0, 6.6f, 0), new Color(0.5f, 0.85f, 1f), 9f, 1.5f);
            var tt = t.gameObject.AddComponent<TravelTower>();
            tt.zone = z; tt.range = 3.2f; tt.ruinVis = ruin.gameObject; tt.builtVis = built.gameObject;
        }
    }

    // the most open spot in a zone (off the road, away from camp): how much room it has, and where
    float Clearing(int zone, out Vector3 best)
    {
        best = Vector3.zero;
        float bestClear = 0;
        for (float x = -HalfW + 4; x <= HalfW - 4; x += 1f)
            for (float z = zone * ZoneLen + 6; z <= (zone + 1) * ZoneLen - 6; z += 1f)
            {
                var p = new Vector3(x, 0, z);
                if (Mathf.Abs(x) < 9f || InBase(p, 8f)) continue;
                float clear = Mathf.Min(HalfW - Mathf.Abs(x), Mathf.Min(z - zone * ZoneLen, (zone + 1) * ZoneLen - z)) - 1f;
                clear = Mathf.Min(clear, KeepOutDist(x, z) - 0.5f);
                foreach (var q in placed)
                {
                    float d = Mathf.Sqrt((q.x - x) * (q.x - x) + (q.y - z) * (q.y - z)) - q.z - 0.8f;
                    if (d < clear) { clear = d; if (clear <= bestClear) break; }
                }
                if (clear > bestClear) { bestClear = clear; best = p; }
            }
        return bestClear;
    }

    void NodeAt(int zone, Res res, int amount, float r, Vector3 p, System.Func<Transform, Transform> model, bool berries = false, float scale = -1f)
    {
        var go = new GameObject((berries ? "Berries" : res.ToString()) + " node");
        go.transform.SetParent(Root);
        go.transform.position = p;
        go.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
        var vis = model(go.transform);
        vis.localScale = Vector3.one * (scale > 0 ? scale * R(0.92f, 1.08f) : R(1.15f, 1.35f)); // site deposits are bigger
        go.AddComponent<ResourceNode>().Init(res, amount, zone, vis, r, berries);
    }

    // a sign post plus a few props so each site reads as a place (all within ~3.5m)
    void SiteProps(int z, Transform site)
    {
        var sign = Art.Node("Sign", site, new Vector3(0, 0, -3.1f));
        Art.P(PrimitiveType.Cube, sign, new Vector3(0, 0.8f, 0), new Vector3(0.12f, 1.6f, 0.12f), Models.DarkWood, true);
        Art.P(PrimitiveType.Cube, sign, new Vector3(0, 1.45f, 0), new Vector3(1.3f, 0.5f, 0.08f), Models.Wood);
        Art.P(PrimitiveType.Cube, sign, new Vector3(0, 1.45f, -0.05f), new Vector3(1.1f, 0.08f, 0.02f), Art.Hex("#3A2A1E"));
        var site0 = site;
        site = Art.Node("props", site0, Vector3.zero);
        switch (z)
        {
            case 0: // gas station: small canopy over two pumps
            {
                // v0.36 playtest ("not just on grass"): an asphalt forecourt with a curb and parking bays
                var es0 = site0.GetComponent<ExploreSite>();
                float half = Mathf.Clamp(es0 != null ? es0.room : 4f, 3.5f, 6f);
                Color tar = Art.Hex("#4A4C50");
                Art.P(PrimitiveType.Cube, site0, new Vector3(0, 0.014f, 0.4f), new Vector3(half * 2, 0.02f, half * 2), tar).name = "Forecourt";
                var fc = site0.TransformPoint(new Vector3(0, 0, 0.4f));
                MapRoad(fc.x, fc.z, half * 2, half * 2, tar);
                foreach (var e in new[] { new Vector3(0, 0, half + 0.4f), new Vector3(0, 0, -half + 0.4f) })
                    Art.P(PrimitiveType.Cube, site0, e + new Vector3(0, 0.06f, 0), new Vector3(half * 2 + 0.2f, 0.12f, 0.22f), Art.Hex("#B8B5AE"));
                foreach (float ex in new[] { -half, half })
                    Art.P(PrimitiveType.Cube, site0, new Vector3(ex, 0.06f, 0.4f), new Vector3(0.22f, 0.12f, half * 2), Art.Hex("#B8B5AE"));
                for (int k = 0; k < 3; k++) Art.P(PrimitiveType.Cube, site0, new Vector3(-half + 1.2f + k * 1.6f, 0.026f, -half + 2.2f), new Vector3(0.1f, 0.004f, 1.8f), Art.Hex("#E8E3D0")); // parking bays
                Art.P(PrimitiveType.Cube, site0, new Vector3(0.8f, 0.026f, 0.2f), new Vector3(0.12f, 0.004f, 2.4f), Art.Hex("#E8D36A")); // lane arrow line
                Art.P(PrimitiveType.Cube, site0, new Vector3(-1.2f, 0.018f, -0.4f), new Vector3(1.0f, 0.004f, 0.7f), new Vector3(0, 20, 0), Art.Hex("#2E2F33")); // an oil stain
                for (int i = 0; i < 4; i++) Art.P(PrimitiveType.Cube, site, new Vector3(i < 2 ? -1.6f : 1.6f, 1.3f, i % 2 == 0 ? 1.4f : 3f), new Vector3(0.16f, 2.6f, 0.16f), Art.Hex("#D8D8D8"), true);
                Art.P(PrimitiveType.Cube, site, new Vector3(0, 2.7f, 2.2f), new Vector3(3.8f, 0.22f, 2.3f), Art.Hex("#C0392B"));
                Art.P(PrimitiveType.Cube, site, new Vector3(0, 2.57f, 2.2f), new Vector3(3.6f, 0.05f, 2.1f), Art.Hex("#F2F2F2"));
                for (int i = -1; i <= 1; i += 2)
                {
                    Art.P(PrimitiveType.Cube, site, new Vector3(i * 0.7f, 0.6f, 2.2f), new Vector3(0.45f, 1.2f, 0.4f), Art.Hex("#E8E8E8"), true);
                    Art.P(PrimitiveType.Cube, site, new Vector3(i * 0.7f, 0.95f, 1.99f), new Vector3(0.32f, 0.25f, 0.02f), Art.Hex("#3A4A5A"));
                    Art.P(PrimitiveType.Cube, site, new Vector3(i * 0.7f + 0.24f, 0.7f, 2.2f), new Vector3(0.05f, 0.35f, 0.05f), Art.Hex("#2B2B2B"));
                }
                break;
            }
            case 1: // quarry: cut stone blocks and a rusty mine cart
                for (int i = 0; i < 3; i++)
                    Art.P(PrimitiveType.Cube, site, new Vector3(-1.4f + i * 1.4f, 0.45f, 2.6f + (i % 2) * 0.3f), new Vector3(1.1f, 0.9f, 0.9f), new Vector3(0, i * 17, 0), Art.Hex("#A5A29A"), true);
                Art.P(PrimitiveType.Cube, site, new Vector3(-0.7f, 1.2f, 2.7f), new Vector3(0.9f, 0.6f, 0.8f), new Vector3(0, 30, 0), Art.Hex("#B5B2AA"), true);
                Art.P(PrimitiveType.Cube, site, new Vector3(0.2f, 0.45f, 1.1f), new Vector3(0.9f, 0.5f, 0.6f), Models.Rust, true);
                break;
            case 2: // junkyard: one wreck and a chain-link fence behind it
                Models.Car(site, new Vector3(0, 0, 2.2f), 90, Art.Hex("#8A6A4A"));
                for (int i = 0; i < 5; i++) Art.P(PrimitiveType.Cube, site, new Vector3(-2.4f + i * 1.2f, 0.7f, 3.5f), new Vector3(0.06f, 1.4f, 0.06f), Art.Hex("#7A7F86"), true);
                Art.P(PrimitiveType.Cube, site, new Vector3(0, 1.3f, 3.5f), new Vector3(4.8f, 0.04f, 0.04f), Art.Hex("#7A7F86"));
                Art.P(PrimitiveType.Cube, site, new Vector3(0, 0.25f, 3.5f), new Vector3(4.8f, 0.04f, 0.04f), Art.Hex("#7A7F86"));
                break;
            case 3: // crashed cargo plane: a chunk of fuselage, a wing stub and the tail
                Art.P(PrimitiveType.Cylinder, site, new Vector3(-0.2f, 0.9f, 2.4f), new Vector3(1.6f, 1.6f, 1.6f), new Vector3(0, 0, 90), Art.Hex("#B8C2CC"), true);
                Art.P(PrimitiveType.Cylinder, site, new Vector3(-1.85f, 0.9f, 2.4f), new Vector3(1.4f, 0.04f, 1.4f), new Vector3(0, 0, 90), Art.Hex("#3A4048"));
                Art.P(PrimitiveType.Cube, site, new Vector3(0.2f, 0.3f, 1.2f), new Vector3(2.4f, 0.12f, 0.9f), new Vector3(0, 20, -6), Art.Hex("#A8B2BC"), true);
                Art.P(PrimitiveType.Cube, site, new Vector3(1.5f, 1.8f, 2.4f), new Vector3(0.12f, 1.3f, 1f), Art.Hex("#C0392B"));
                Art.P(PrimitiveType.Cylinder, site, new Vector3(0, 0.012f, 2f), new Vector3(4.4f, 0.01f, 2.6f), Art.Hex("#4A4440")); // v0.41: scorched ground, so the model lands on the ground (it hovered 0.15 m)
                break;
            default: // crystal grotto: an arch of crystal
                for (int i = 0; i < 7; i++)
                {
                    float a = Mathf.Lerp(-80, 80, i / 6f) * Mathf.Deg2Rad;
                    Art.P(PrimitiveType.Cube, site, new Vector3(Mathf.Sin(a) * 1.9f, 0.5f + Mathf.Cos(a) * 1.7f, 2.4f), new Vector3(0.5f, 1f, 0.5f), new Vector3(0, 0, -a * Mathf.Rad2Deg), Models.Crystal, true, 1f);
                }
                Art.P(PrimitiveType.Cylinder, site, new Vector3(0, 0.012f, 2.4f), new Vector3(4.6f, 0.01f, 1.4f), Art.Hex("#4A3F55")); // v0.41: crystal floor under the arch, so the model stands on the ground (it hovered 0.5 m)
                break;
        }
        // wide, low places fit by their longest side (a quarry or a plane fitted to the blocks' height would be a toy)
        z = Mathf.Clamp(z, 0, 4);
        NewArt.Apply(site, new[] { "GasStation", "Quarry", "JunkStack", "CargoPlane", "GrottoArch" }[z],
            z == 0 || z == 4 ? NewArt.Fit.Height : NewArt.Fit.Longest, scale: z == 3 ? 1.5f : 1f);
        NewArt.Apply(sign, "Signpost");
    }

    void Crate(Vector3 p)
    {
        // v0.21: the spot is fixed, but buildings are placed around it - slide it out if one landed on top of it
        if ((Obstacles.Resolve(p, 1.2f) - p).sqrMagnitude > 0.001f || InsideBuilding(p, 1.2f))
            for (int k = 1; k <= 48; k++)
            {
                float a = k * 137.5f * Mathf.Deg2Rad, r = 1.5f + k * 0.25f;
                var c = ClampToZone(p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r, ZoneAt(p.z));
                if ((Obstacles.Resolve(c, 1.2f) - c).sqrMagnitude < 0.001f && !InsideBuilding(c, 1.2f) && Free(c, 1.2f)) { p = c; break; }
            }
        var t = Art.Node("SupplyCrate", Root, p);
        Models.Crate(t, Art.Hex("#5C8A4E"));
        var lid = t.GetChild(2);
        var lc = t.gameObject.AddComponent<LootCrate>();
        lc.lid = lid;
        Mark(p, 1f);
    }

    void BuildGates()
    {
        // gate into the forest: fallen trees, guarded by the Alpha Wolf
        var g1 = Art.Node("Gate Forest", Root, new Vector3(0, 0, ZoneLen));
        var b1 = Art.Node("blocker", g1, Vector3.zero);
        for (int i = -3; i <= 3; i++) Models.Log(b1, new Vector3(i * 9.5f, 0, R(-0.5f, 0.5f)), R(-10, 10), 10f);
        Models.Log(b1, new Vector3(0, 0.6f, 0), 10, 8f);
        b1.gameObject.AddComponent<BoxCollider>().size = new Vector3(HalfW * 2, 4, 2);
        MakeGate(g1, b1, 1, 10, "Fallen trees block the road. Help out around camp first.", "Chop through the fallen trees", EnemyKind.AlphaWolf);

        // gate into the city: rubble + crashed bus, guarded by Brick
        var g2 = Art.Node("Gate City", Root, new Vector3(0, 0, ZoneLen * 2));
        var b2 = Art.Node("blocker", g2, Vector3.zero);
        for (int i = -6; i <= 6; i++) Models.Rubble(b2, new Vector3(i * 5f, 0, R(-1, 1)), rng);
        Models.Car(b2, new Vector3(-2, 0, 0), 90, Art.Hex("#E0B040"));
        Models.Car(b2, new Vector3(2, 0, 0.3f), 95, Art.Hex("#E0B040"));
        b2.gameObject.AddComponent<BoxCollider>().size = new Vector3(HalfW * 2, 4, 2.5f);
        MakeGate(g2, b2, 2, 18, "A wall of rubble. Maybe a radio can find another way...", "Clear the rubble (Rook shows you the weak spot)", EnemyKind.RaiderBoss);
    }

    void BuildNorthGates()
    {
        // city -> frozen station: a wall of crystal
        var g3 = Art.Node("Gate Frozen", Root, new Vector3(0, 0, ZoneLen * 3));
        var b3 = Art.Node("blocker", g3, Vector3.zero);
        for (int i = -10; i <= 10; i++)
        {
            var t = Art.Node("pillar", b3, new Vector3(i * 3.1f, 0, R(-0.6f, 0.6f)));
            t.localScale = Vector3.one * R(0.7f, 1.1f);
            Models.Spire(t, false, false);
        }
        Art.PointLight(b3, new Vector3(0, 2, -2), Models.Crystal, 14, 2);
        b3.gameObject.AddComponent<BoxCollider>().size = new Vector3(HalfW * 2, 5, 2.5f);
        MakeGate(g3, b3, 3, QuestManager.NorthPassStep, "A wall of living crystal. Ruvim might know how to get through.", "Shatter the crystal wall", EnemyKind.CrystalBrute);

        // frozen station -> hollow: ice wall
        var g4 = Art.Node("Gate Hollow", Root, new Vector3(0, 0, ZoneLen * 4));
        var b4 = Art.Node("blocker", g4, Vector3.zero);
        for (int i = -11; i <= 11; i++)
            Art.P(PrimitiveType.Cube, b4, new Vector3(i * 2.9f, R(0.8f, 1.4f), R(-0.5f, 0.5f)), new Vector3(2.8f, R(1.8f, 3.2f), 1.8f), new Vector3(R(-5, 5), R(-10, 10), R(-5, 5)), Models.Ice);
        // v0.44 playtest ("this is too blocky"): faceted ice over the cubes (they stay as the no-models look);
        // its own random numbers, so nothing else in the world moves
        if (NewArt.Has("IceWall"))
        {
            var cubes = NewArt.Shown(b4);
            var irng = new System.Random(4404);
            float Ri(float a, float b) => a + (float)irng.NextDouble() * (b - a);
            for (int i = -6; i <= 6; i++)
                NewArt.Box(b4, "IceWall", new Vector3(i * 5.3f + Ri(-0.3f, 0.3f), 0, Ri(-0.35f, 0.35f)), new Vector3(Ri(5.9f, 6.5f), Ri(2.7f, 3.4f), 2.4f), (i & 1) * 180 + Ri(-7f, 7f));
            NewArt.Hide(cubes);
        }
        b4.gameObject.AddComponent<BoxCollider>().size = new Vector3(HalfW * 2, 5, 2.5f);
        var gate = MakeGate(g4, b4, 4, QuestManager.HollowGateStep, "Solid ice. Dr. Ilse says a Crystal Lantern can melt a path.", "Melt a path with the Crystal Lantern", EnemyKind.FrostStalker);
        gate.extraReq = () => G.Has(Item.CrystalLantern);
        gate.extraReqText = "You need a Crystal Lantern (crafted at the Lab)";
    }

    ZoneGate MakeGate(Transform t, Transform blocker, int index, int quest, string blocked, string open, EnemyKind boss)
    {
        var gate = Art.Node("GateInteract", t, new Vector3(0, 0, -2f)).gameObject.AddComponent<ZoneGate>();
        gate.index = index; gate.requiredQuest = quest; gate.blockedText = blocked; gate.openText = open;
        gate.blocker = blocker.gameObject; gate.range = 5f; gate.boss = boss;
        gate.Refresh();
        gates.Add(gate);
        spots["gate" + index] = gate.transform.position;
        return gate;
    }

    // survivors -----------------------------------------------------------
    void BuildSurvivors()
    {
        AddSurvivor("mara", "Mara", new Vector3(-18, 0, 50), false, null, 2, 1, 0, 2,
            new[] { "Oh! Another person! I thought I was the only one left around here.", "I haven't eaten in two days. Could you find me some berries?" },
            "Bring 5 Berries", () => G.S.items[(int)Item.Berries] >= 5, () => G.S.items[(int)Item.Berries] -= 5);
        AddSurvivor("tobi", "Tobi", new Vector3(18, 0, 100), false, null, 1, 0, 1, 3,
            new[] { "Shh, the wolves get jumpy around here.", "My sling snapped. If you bring me some fiber I'll come work for your camp." },
            "Bring 15 Fiber", () => G.Total(Res.Fiber) >= 15, () => G.Pay(Data.C(fiber: 15)));
        AddSurvivor("rook", "Rook", new Vector3(-14, 0, 122), true, "gunsmith", 3, 2, 3, 0,
            new[] { "Name's Rook. I used to fix guns. Now I fix whatever's left.", "Get me some scrap metal and I'll make you arrows, bullets, whatever you need." },
            "Bring 10 Scrap", () => G.Total(Res.Scrap) >= 10, () => G.Pay(Data.C(scrap: 10)));
        AddSurvivor("ada", "Ruvim", new Vector3(-20, 0, 160), true, "workshop", 5, 3, 1, 2,
            new[] { "Careful! The crystals hum when you get close... I've been studying them.", "I cut myself on the rubble. Got any bandages? Then I'll help you build some real tech." },
            "Bring 2 Bandages", () => G.S.items[(int)Item.Bandage] >= 2, () => G.S.items[(int)Item.Bandage] -= 2);
        AddSurvivor("lena", "Lena", new Vector3(20, 0, 178), false, null, 4, 1, 2, 1,
            new[] { "The raiders took everything from my shelter.", "Some canned food would keep me going. I'm a fast worker, promise!" },
            "Bring 3 Canned Food", () => G.S.items[(int)Item.CannedFood] >= 3, () => G.S.items[(int)Item.CannedFood] -= 3);
    }

    void AddSurvivor(string id, string name, Vector3 pos, bool special, string stationId, int shirt, int skin, int hair, int pants,
        string[] intro, string task, System.Func<bool> met, System.Action pay)
    {
        var go = new GameObject("Survivor " + name);
        go.transform.SetParent(Root);
        go.transform.position = pos;
        var s = go.AddComponent<Survivor>();
        s.id = id; s.displayName = name; s.special = special; s.stationId = stationId; s.intro = intro; s.taskText = task;
        s.taskMet = met; s.taskPay = pay; s.foundPos = pos;
        if (special) s.station = id == "rook" ? StationType.Gunsmith : id == "ilse" ? StationType.Lab : StationType.Workshop;
        s.shirtColor = Models.Shirts[shirt % Models.Shirts.Length];
        s.skinColor = Models.Skins[skin % Models.Skins.Length];
        s.BuildModel(Models.Character(go.transform, s.skinColor, s.shirtColor,
            Models.Pants[pants % Models.Pants.Length], Models.Hairs[hair % Models.Hairs.Length]));
        survivors[id] = s;
        G.survivors.Add(s);
        s.PlaceFromSave();
    }

    public void SpawnRobot(string id)
    {
        var go = new GameObject("Robot " + id);
        go.transform.SetParent(Root);
        go.transform.position = BaseCenter + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f));
        var s = go.AddComponent<Survivor>();
        s.id = id; s.robot = true; s.foundPos = go.transform.position;
        int role = G.GetSurvivor(id).role;
        s.displayName = GameManager.RobotNames[Mathf.Clamp(role, 0, 2)] + " #" + id.Substring(5);
        s.shirtColor = new Color(0.62f, 0.7f, 0.78f);
        s.skinColor = new Color(0.36f, 0.95f, 1f);
        s.BuildModel(Models.Robot(go.transform, role));
        survivors[id] = s;
        G.survivors.Add(s);
        s.PlaceFromSave();
    }

    // notes ---------------------------------------------------------------
    void BuildNotes()
    {
        Note("note1", "Crumpled evacuation flyer", new Vector3(18, 0, 49),
            "EVACUATION NOTICE\nAll residents report to the stadium immediately.\nDo NOT touch the purple stones. Repeat: do NOT touch the stones.\n\n(scribbled on the back)\nMom - we went north with the Hendersons. Wait for us. - J");
        Note("note2", "Ranger's log", RangerCabin + new Vector3(1.6f, 0, 0),
            "Day 12. The crystals up in the hills are growing. I measured one yesterday - it's 4 cm bigger.\nThe deer won't go near them anymore. The wolves do. Their eyes glow now.\nSomething hums at night. I'm heading to the city to find the research team.");
        Note("note3", "Research log #3", new Vector3(5, 0, 184),
            "It isn't a mineral.\nThe crystal reacts to heat, to sound... to us. It is ALIVE, and it is spreading out from the crater.\nThe meteor wasn't the disaster. What it carried is.\nIf anyone finds this: don't let it reach the forest.");
    }

    void BuildNorthStory()
    {
        AddSurvivor("ilse", "Dr. Ilse", new Vector3(-18, 0, 248), true, "lab", 1, 0, 4, 0,
            new[] { "You... you read my logs? Then you know what's in that crater.", "I haven't had a warm meal in weeks. Cook me something and I'll tell you how to stop it." },
            "Bring 3 Cooked Meat", () => G.S.items[(int)Item.CookedMeat] >= 3, () => G.S.items[(int)Item.CookedMeat] -= 3);
        Note("note4", "Research log #7", new Vector3(12, 0, 247),
            "The fragments in the city are only roots.\nThe core - we call it the Heart - burrowed north into the old hospital grounds. Everything the crystal touches, it listens through.\nIt feeds on warmth. That's why it froze this station solid.\nA lantern made of tuned crystal can quiet it long enough to get close.");
        Note("note5", "Research log #9 (final)", new Vector3(7, 0, 316.5f),
            "If the Heart breaks, the network goes dark. The crystals will stop growing.\nThe mutated animals might even recover. People too, maybe.\nI'm out of time. Whoever finds this - finish it.\n- Ilse");
        QuestPickup("locket", "Mara's locket", new Vector3(-24, 0, 40));
        QuestPickup("stash", "Raider stash", StashSpot);
    }

    void Note(string id, string title, Vector3 pos, string body)
    {
        var t = Art.Node("Note " + id, Root, pos);
        var paper = Art.Node("paper", t, new Vector3(0, 0.6f, 0));
        Art.P(PrimitiveType.Cube, paper, Vector3.zero, new Vector3(0.4f, 0.02f, 0.5f), new Vector3(20, 0, 10), Art.Hex("#FFF6D6"), false, 0.6f);
        Art.PointLight(t, new Vector3(0, 1, 0), Art.Hex("#FFF2B0"), 3, 1.2f);
        var n = t.gameObject.AddComponent<NotePickup>();
        n.id = id; n.title = title; n.body = body; n.range = 2.4f;
        spots[id] = pos;
    }

    void QuestPickup(string id, string title, Vector3 pos)
    {
        var t = Art.Node("QuestItem " + id, Root, pos);
        var vis = Art.Node("vis", t, new Vector3(0, 0.6f, 0));
        Art.P(PrimitiveType.Sphere, vis, Vector3.zero, Vector3.one * 0.35f, Models.GoldC, false, 1.2f);
        Art.P(PrimitiveType.Cube, vis, Vector3.zero, new Vector3(0.5f, 0.06f, 0.06f), new Vector3(0, 0, 45), Color.white, false, 1.5f);
        Art.PointLight(t, new Vector3(0, 1, 0), Models.GoldC, 4, 1.5f);
        var q = t.gameObject.AddComponent<QuestItem>();
        q.id = id; q.title = title; q.range = 2.4f;
        spots["pick_" + id] = pos;
    }

    // runtime spawns ------------------------------------------------------
    public void SpawnLootBag(Vector3 pos, int[] res, int arrows, int bullets, BagSave save = null)
    {
        if (save == null) { save = new BagSave { x = pos.x, z = pos.z, res = (int[])res.Clone(), arrows = arrows, bullets = bullets }; G.S.bags.Add(save); }
        var t = Art.Node("LootBag", Root, new Vector3(pos.x, 0, pos.z));
        var vis = Art.Node("vis", t, Vector3.zero);
        Art.P(PrimitiveType.Sphere, vis, Vector3.zero, new Vector3(0.7f, 0.6f, 0.7f), Art.Hex("#B5894E"), false, 0.4f);
        Art.P(PrimitiveType.Cylinder, vis, new Vector3(0, 0.35f, 0), new Vector3(0.25f, 0.08f, 0.25f), Art.Hex("#7A5A30"));
        var b = t.gameObject.AddComponent<LootBag>();
        b.res = save.res; b.arrows = arrows; b.bullets = bullets; b.save = save; // the save shares the array, so a half-emptied bag is saved as it is
    }

    public bool CanPlaceDecor(Vector3 p) => (InBase(p, -1.5f) || InHomeBiome(p)) && (p - BaseCenter).magnitude > 2.5f && !InsideBuilding(p, 0.6f)
        && (Obstacles.Resolve(p, 0.7f) - p).sqrMagnitude < 0.0001f && ClearOfThings(p);

    // v0.36 playtest: you can build outside the camp too, but only in the camp's own biome (the Overgrown Suburb's
    // main strip) - not in side areas, not on the road, not next to houses, sites or anything you gather
    public static bool InHomeBiome(Vector3 p)
    {
        if (ZoneAt(p.z) != 0 || p.z < 1f || Mathf.Abs(p.x) > HalfW - 2.5f) return false;
        if (AreaAt(p) != null) return false;
        if (!InBase(p, 0) && Mathf.Abs(p.x) < 3.2f) return false; // the road out of camp stays open
        return true;
    }

    static bool ClearOfThings(Vector3 p)
    {
        if (InBase(p, -1.5f)) return true; // the camp has its own rules (paths, buildings) above
        foreach (var n in ResourceNode.All)
            if (n.Active && (n.transform.position - p).sqrMagnitude < (n.radius + 0.7f) * (n.radius + 0.7f)) return false;
        foreach (var it in Interactable.All)
            if (it != null && it.GetComponentInParent<Placed>() == null && (it.transform.position - p).sqrMagnitude < 2.6f * 2.6f) return false; // your own decor is fine
        return true;
    }

    // v0.46 (deep check): somewhere near p you can stand. Saves from before the v0.45 caves and edges could put you (or the
    // loot bag you dropped) where solid rock or a hedge stands now, and only the main road zones were checked
    public static Vector3 StandableNear(Vector3 p, float r)
    {
        if (InsideBuilding(p, 0f)) return p;
        var a = AreaAt(p);
        if (a?.layout != null) p = a.layout.NearestOpen(p, r + 0.3f);
        var q = Obstacles.Resolve(Obstacles.Resolve(p, r), r);
        if ((a == null || a.Contains(q)) && !Obstacles.Touches(q, r * 0.9f) && (a?.layout == null || a.layout.Clear(q, r))) return q;
        if (a == null && Mathf.Abs(p.x) > HalfW + 1f) return q; // out past the walls (the old behaviour)
        // deep in an edge (pushed out sideways into the next piece, or out past the wall): walk in toward the middle
        var mid = a == null ? new Vector3(0, 0, p.z) : a.layout != null ? a.inside : a.Center;
        for (int k = 1; k <= 80; k++)
        {
            var s = Vector3.MoveTowards(p, mid, k * 0.5f);
            if (!Obstacles.Touches(s, r) && (a?.layout == null || a.layout.Clear(s, r))) return s;
        }
        return mid;
    }

    public static bool InsideBuilding(Vector3 p, float margin = 0f)
    {
        foreach (var w in WalkIn.All) if (w.Contains(p, margin)) return true;
        return false;
    }

    public bool DecorUnlocked(int type, out string why)
    {
        why = null;
        var b = Data.DecorNeedsBuilding[type];
        if (b == null) return true;
        if (G.BLevel(b) >= Data.DecorNeedsLevel[type]) return true;
        if (G.BLevel(b) >= 1 && G.S.Get(G.S.ngLevels, b) >= Data.DecorNeedsLevel[type]) return true; // New Game+
        why = $"Needs {Data.Buildings[b].title} level {Data.DecorNeedsLevel[type]}";
        return false;
    }

    // v0.31: fence (or wall) the whole camp edge in one go, leaving the road through camp open. Places as many
    // pieces as you can pay for, where there's room. Returns how many went up (dryRun: how many would, ignoring cost)
    int fenceFrame = -1; readonly int[] fenceCount = new int[2];
    public int FenceCamp(int type, bool dryRun)
    {
        int slot = type == 1 ? 0 : 1;
        if (dryRun && fenceFrame == Time.frameCount && fenceCount[slot] >= 0) return fenceCount[slot];
        int n = 0;
        float step = 2.05f, ex = BaseHalfX - 1.6f, ez = BaseHalfZ - 1.6f;
        var spots = new List<(Vector3 p, float rot)>();
        for (float x = -ex; x <= ex + 0.01f; x += step)
            foreach (int sz in new[] { -1, 1 })
                if (Mathf.Abs(x) > 3.2f) spots.Add((BaseCenter + new Vector3(x, 0, sz * ez), 0f));
        for (float z = -ez + step; z <= ez - step + 0.01f; z += step)
            foreach (int sx in new[] { -1, 1 }) spots.Add((BaseCenter + new Vector3(sx * ex, 0, z), 90f));
        foreach (var (p, rot) in spots)
        {
            if (!CanPlaceDecor(p) || (G.player.transform.position - p).sqrMagnitude < 1f) continue;
            bool taken = false;
            foreach (var pl in Placed.All) if (Vector3.Distance(pl.Pos, p) < pl.Radius + Data.DecorRadius[type] - 0.3f) { taken = true; break; }
            if (taken) continue;
            if (!dryRun)
            {
                if (!G.CanAfford(Data.DecorCosts[type])) break;
                G.Pay(Data.DecorCosts[type]);
                PlaceDecor(type, p, rot);
                fenceFrame = -1; // what's left to fence just changed
            }
            n++;
        }
        if (dryRun) { if (fenceFrame != Time.frameCount) { fenceFrame = Time.frameCount; fenceCount[0] = fenceCount[1] = -1; } fenceCount[slot] = n; }
        return n;
    }

    public Placed PlaceDecor(int type, Vector3 p, float rot)
    {
        var d = new DecorSave { type = type, x = p.x, z = p.z, rot = rot };
        G.S.decor.Add(d);
        return SpawnDecor(d, true);
    }

    // every placed thing lives in its own container (sitting at the world origin, so the models keep world coordinates)
    Placed SpawnDecor(DecorSave d, bool fresh)
    {
        var p = new Vector3(d.x, 0, d.z);
        var box = Art.Node(Data.DecorNames[d.type], Root, Vector3.zero);
        var placed = box.gameObject.AddComponent<Placed>();
        placed.Init(d);
        DecorModel(d.type, box, p, d.rot, true);
        if (fresh) Fx.Burst(p + Vector3.up * 0.3f, new Color(0.8f, 0.7f, 0.5f), 14, 3f);
        return placed;
    }

    // live = the real thing (lights, turret brain, walls that block). not live = the see-through preview in build mode
    public static void DecorModel(int type, Transform box, Vector3 p, float rot, bool live)
    {
        Transform t = null;
        switch (type)
        {
            case 0:
                var fire = Art.Node("Fire", box, p);
                var fl = Models.Campfire(fire, Vector3.zero);
                if (live) fire.gameObject.AddComponent<Campfire>().fireLight = fl;
                break;
            case 1: t = Models.Fence(box, p, rot); break;
            case 2:
                var lamp = Art.PointLight(Models.LampPost(box, p), new Vector3(0, 2.6f, 0), Art.Hex("#FFE0A0"), 10, 2);
                if (live) DayNight.NightLights.Add(lamp);
                break;
            case 3: Models.Planter(box, p); break;
            case 4: Models.Bench(box, p, rot); break;
            case 5: t = Models.WallSegment(box, p, rot); break;
            case 6:
                var sp = Models.Spikes(box, p);
                if (live) sp.gameObject.AddComponent<SpikeTrap>();
                break;
            case 7:
                var head = Models.Turret(box, p, out var tr);
                if (live) tr.gameObject.AddComponent<Turret>().head = head;
                break;
            case 8: Models.PicnicTable(box, p, rot); break;
            case 9: Models.VeggieGarden(box, p, rot); break;
            case 10: Models.Well(box, p, rot); break;
            case 11: Models.Scarecrow(box, p, rot); break;
            case 12: Models.BunkBed(box, p, rot); break;
            case 13:
                var fpt = Art.Node("Farm plot", box, p);
                fpt.localEulerAngles = new Vector3(0, rot, 0);
                var soil = Models.FarmPatch(fpt);
                if (live) { var fpc = fpt.gameObject.AddComponent<FarmPlot>(); fpc.id = $"d{Mathf.RoundToInt(p.x * 2)}_{Mathf.RoundToInt(p.z * 2)}"; fpc.soil = soil; fpc.range = 2.3f; }
                break;
            case 14:
                var gen = Models.Generator(box, p, rot);
                if (live) gen.gameObject.AddComponent<GeneratorBox>().range = 2.2f;
                break;
            case 15: Models.SolarPanel(box, p, rot); break;
            case 16:
                var ef = Models.ElectricFence(box, p, rot);
                if (live) ef.gameObject.AddComponent<ElectricFence>();
                break;
            case 17:
                var shelf = Collections.ShelfModel(box, p, rot);
                if (live) { var ts = shelf.gameObject.AddComponent<TrophyShelf>(); ts.placed = box.GetComponent<Placed>(); ts.range = 2.4f; Obstacles.Add(shelf, Vector3.zero, 1.05f, 0.3f); }
                break;
            case 18: Models.DogBedModel(box, p, rot); break;
            case 19:
                var sc = Art.Node("Storage crate", box, p);
                sc.localEulerAngles = new Vector3(0, rot, 0);
                sc.localScale = new Vector3(1.25f, 1.15f, 1.25f);
                Models.Crate(sc, Art.Hex("#9C6B3E"), true);
                Art.P(PrimitiveType.Cube, sc, new Vector3(0, 0.42f, -0.42f), new Vector3(0.36f, 0.22f, 0.02f), Art.Hex("#E8D9B0")); // a label
                Obstacles.Add(sc, Vector3.zero, 0.65f, 0.55f);
                break;
        }
        if (t != null && live)
        {
            var b = t.gameObject.AddComponent<Barrier>();
            b.placed = box.GetComponent<Placed>();
            b.halfLen = 1.1f;
        }
        if (!live)
        {
            foreach (var c in box.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var l in box.GetComponentsInChildren<Light>(true)) l.enabled = false;
        }
    }

    // v0.20 performance: everything that never moves (no script anywhere above it) gets merged into static batches,
    // so the GPU draws the world in far fewer pieces. Things with a script (trees you chop, doors, enemies, decor) stay separate.
    public int Batched { get; private set; }
    public void BatchStatic()
    {
        if (!Settings.MergeScenery) return;
        var list = new List<GameObject>();
        int unreadable = 0;
        foreach (var r in Root.GetComponentsInChildren<Renderer>(true))
        {
            bool moves = false;
            for (var t = r.transform; t != null && t != Root; t = t.parent)
                if (t.GetComponent<MonoBehaviour>() != null) { moves = true; break; }
            if (moves) continue;
            // Unity can only merge meshes it can read at runtime; skip the rest instead of filling the log with warnings
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null && (mf.sharedMesh == null || !mf.sharedMesh.isReadable)) { unreadable++; continue; }
            list.Add(r.gameObject);
        }
        Batched = list.Count;
        if (unreadable > 0) Debug.Log($"Merge scenery: {list.Count} pieces merged, {unreadable} skipped (mesh not readable)");
        if (list.Count > 0) StaticBatchingUtility.Combine(list.ToArray(), Root.gameObject);
    }

    public Enemy SpawnBoss(EnemyKind k, Vector3 pos)
    {
        return Enemy.Spawn(k, pos, ZoneAt(pos.z), false);
    }
}

public class ZoneManager : MonoBehaviour
{
    public int Current { get; private set; } = -1;

    void Update()
    {
        var g = GameManager.I;
        if (g.player == null) return;
        if (g.InArena || g.player.dead) return; // the Crystal Storm sits outside the zones; don't announce (or show an ad) going in and out
        int z = World.ZoneAt(g.player.transform.position.z);
        if (z == Current) return;
        bool first = Current < 0;
        Current = z;
        if (first) return;
        g.Toast("Entering the " + World.ZoneNames[z]);
        if (z >= 1) g.cutscene.Chapter(z); // a short story scene the first time
        g.S.AddStat("zone_" + z);
        g.ads.Interstitial();
    }
}
