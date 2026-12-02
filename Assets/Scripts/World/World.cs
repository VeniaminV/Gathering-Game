using System.Collections.Generic;
using UnityEngine;

// builds the 3 demo zones: Overgrown Suburb -> Whispering Forest -> City Ruins
public class World : MonoBehaviour
{
    public static readonly string[] ZoneNames = { "Overgrown Suburb", "Whispering Forest", "City Ruins" };
    public const float ZoneLen = 70f, HalfW = 32f;
    public static readonly Vector3 BaseCenter = new Vector3(0, 0, 14);
    public const float BaseRadius = 16f;
    public static readonly Vector3 CraterCenter = new Vector3(0, 0, 192);

    public Transform Root { get; private set; }
    public readonly Dictionary<string, Vector3> spots = new Dictionary<string, Vector3>();
    public readonly List<ZoneGate> gates = new List<ZoneGate>();
    readonly Dictionary<string, Survivor> survivors = new Dictionary<string, Survivor>();
    readonly List<Vector3> placed = new List<Vector3>(); // x, z, radius
    System.Random rng;

    GameManager G => GameManager.I;

    public static int ZoneAt(float z) => Mathf.Clamp(Mathf.FloorToInt(z / ZoneLen), 0, 2);
    public static Vector3 ZoneEntry(int i) => i == 0 ? new Vector3(0, 0, 6) : new Vector3(0, 0, i * ZoneLen + 4);

    public static bool InBase(Vector3 p, float extra = 0)
    {
        p.y = 0;
        return (p - BaseCenter).magnitude < BaseRadius + extra;
    }

    public static Vector3 ClampToZone(Vector3 p, int z)
    {
        p.x = Mathf.Clamp(p.x, -HalfW + 1, HalfW - 1);
        p.z = Mathf.Clamp(p.z, z * ZoneLen + 2, (z + 1) * ZoneLen - 2);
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
        rng = new System.Random(1234);
        BuildGround();
        BuildBase();
        Reserve();
        BuildSuburb();
        BuildForest();
        BuildCity();
        BuildGates();
        BuildSurvivors();
        BuildNotes();
        foreach (var d in G.S.decor) SpawnDecor(d.type, new Vector3(d.x, 0, d.z), d.rot, false);
        for (int i = 1; i <= G.S.robots; i++) SpawnRobot("robot" + i);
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

    bool TryPlace(int zone, float r, out Vector3 p, bool avoidRoad = true, float zMinOverride = -1)
    {
        for (int i = 0; i < 60; i++)
        {
            float zMin = zMinOverride >= 0 ? zMinOverride : zone * ZoneLen + 4;
            p = new Vector3(R(-HalfW + 2, HalfW - 2), 0, R(zMin, (zone + 1) * ZoneLen - 4));
            if (InBase(p, r + 3)) continue;
            if (avoidRoad && Mathf.Abs(p.x) < 4f + r) continue;
            if (!Free(p, r)) continue;
            Mark(p, r);
            return true;
        }
        p = Vector3.zero;
        return false;
    }

    void Reserve()
    {
        Vector3[] keep =
        {
            new Vector3(-18, 0, 50), new Vector3(14, 0, 42), new Vector3(12, 0, 46), new Vector3(18, 0, 100), new Vector3(-14, 0, 122),
            new Vector3(-20, 0, 108), new Vector3(-20, 0, 160), new Vector3(20, 0, 178), new Vector3(5, 0, 184)
        };
        foreach (var k in keep) Mark(k, 2.5f);
        Mark(CraterCenter, 9f);
    }

    // ground --------------------------------------------------------------
    void BuildGround()
    {
        Color[] g = { Art.Hex("#8CC65A"), Art.Hex("#5FA04A"), Art.Hex("#A4A89A") };
        for (int i = 0; i < 3; i++)
        {
            var gr = Art.P(PrimitiveType.Cube, Root, new Vector3(0, -0.5f, i * ZoneLen + ZoneLen / 2), new Vector3(HalfW * 2 + 50, 1, ZoneLen), g[i], true);
            gr.name = "Ground " + ZoneNames[i];
        }
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, -0.5f, -15), new Vector3(HalfW * 2 + 50, 1, 30), g[0]);
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, -0.5f, 225), new Vector3(HalfW * 2 + 50, 1, 30), g[2]);

        Wall(new Vector3(-HalfW - 0.5f, 2, 105), new Vector3(1, 4, 220));
        Wall(new Vector3(HalfW + 0.5f, 2, 105), new Vector3(1, 4, 220));
        Wall(new Vector3(0, 2, -1), new Vector3(HalfW * 2, 4, 1));
        Wall(new Vector3(0, 2, 211), new Vector3(HalfW * 2, 4, 1));

        // roads
        Color asphalt = Art.Hex("#5B5E63");
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.01f, 35), new Vector3(6, 0.02f, 70), asphalt);
        for (float z = 32; z < 70; z += 4) Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.025f, z), new Vector3(0.2f, 0.02f, 1.6f), Art.Hex("#E8D36A"));
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.01f, 105), new Vector3(4, 0.02f, 70), Art.Hex("#A68B5B"));
        Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.01f, 175), new Vector3(8, 0.02f, 70), asphalt);
        for (float z = 142; z < 210; z += 4) Art.P(PrimitiveType.Cube, Root, new Vector3(0, 0.025f, z), new Vector3(0.2f, 0.02f, 1.6f), Art.Hex("#E8D36A"));

        // border scenery outside the walls
        for (float z = -4; z < 214; z += 6f)
        {
            int zone = ZoneAt(Mathf.Clamp(z, 0, 209));
            for (int side = -1; side <= 1; side += 2)
            {
                var t = Art.Node("Border", Root, new Vector3(side * (HalfW + 3 + R(0, 4)), 0, z + R(-2, 2)));
                t.localScale = Vector3.one * R(1.1f, 1.6f);
                if (zone == 1) Models.PineTree(t, false);
                else if (zone == 2) Models.Building(Root, t.position + new Vector3(side * 4, 0, 0), new Vector3(6, R(8, 16), 5), 0);
                else Models.RoundTree(t, false);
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

    // base camp -------------------------------------------------------------
    void BuildBase()
    {
        Art.P(PrimitiveType.Cylinder, Root, BaseCenter + Vector3.up * 0.01f, new Vector3(BaseRadius * 2, 0.02f, BaseRadius * 2), Art.Hex("#C9A66B"));
        for (int i = 0; i < 16; i++)
        {
            float a = i * 22.5f * Mathf.Deg2Rad;
            if (i == 4 || i == 12) continue; // gaps for the road
            Vector3 p = BaseCenter + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (BaseRadius + 0.5f);
            Models.Fence(Root, p, -i * 22.5f + 90);
        }

        // stash
        var st = Art.Node("Stash", Root, new Vector3(0, 0, 9));
        Models.Crate(st, Art.Hex("#C08A4E"));
        st.gameObject.AddComponent<Stash>().range = 2.8f;
        spots["stash"] = st.position;

        var tent = Art.Node("TentSpot", Root, new Vector3(7, 0, 5));
        Models.Tent(tent);
        spots["tent"] = tent.position;

        var fire = Art.Node("Fire", Root, BaseCenter);
        var cf = fire.gameObject.AddComponent<Campfire>();
        cf.fireLight = Models.Campfire(fire, Vector3.zero);

        // lived-in clutter
        Models.Barrel(Root, new Vector3(-2.4f, 0, 8.2f), Art.Hex("#4F7CAC"));
        Models.Barrel(Root, new Vector3(-3.2f, 0, 7.4f), Art.Hex("#B5533C"));
        Models.WoodPile(Root, new Vector3(3.6f, 0, 16.2f), 20);
        Models.Log(Root, new Vector3(0, 0, 17.3f), 0, 2.2f);
        Models.Log(Root, new Vector3(-3.3f, 0, 14), 90, 2.2f);
        Models.Stump(Root, new Vector3(6.5f, 0, 24.5f));
        Models.Stump(Root, new Vector3(-14.5f, 0, 14.5f));
        Models.Flowers(Root, new Vector3(5.5f, 0, 12.5f), 0);
        Models.Flowers(Root, new Vector3(-5, 0, 10.5f), 1);
        Models.Flowers(Root, new Vector3(1.5f, 0, 22), 2);
        Models.Flowers(Root, new Vector3(12, 0, 14.5f), 3);
        Models.Flowers(Root, new Vector3(-7.5f, 0, 25.5f), 1);
        Models.Signpost(Root, new Vector3(3f, 0, 0.5f), 0);
        var sc = Art.Node("Crates", Root, new Vector3(-8.8f, 0, 17.8f));
        Models.Crate(sc, Art.Hex("#B08050"));
        var sc2 = Art.Node("Crate2", sc, new Vector3(0.15f, 0.86f, 0.05f));
        sc2.localEulerAngles = new Vector3(0, 20, 0);
        sc2.localScale = Vector3.one * 0.75f;
        Models.Crate(sc2, Art.Hex("#C8955D"));

        DayNight.NightLights.Add(Art.PointLight(Models.LampPost(Root, new Vector3(-3.5f, 0, 4)), new Vector3(0, 2.6f, 0), Art.Hex("#FFE0A0"), 10, 2));
        DayNight.NightLights.Add(Art.PointLight(Models.LampPost(Root, new Vector3(3.5f, 0, 24)), new Vector3(0, 2.6f, 0), Art.Hex("#FFE0A0"), 10, 2));

        Ruin("workbench", "Workbench", new Vector3(-6, 0, 16), 0, Data.C(wood: 10, stone: 5), 2.4f, 1.4f,
            t => Models.Workbench(t), true, StationType.Workbench, null, null, null, null);
        Ruin("house1", "House", new Vector3(9, 0, 19), -30, Data.C(wood: 20, stone: 12, scrap: 4), 4.2f, 3.6f,
            t => Models.Cabin(t, Art.Hex("#C0504D")), false, StationType.Workbench, null, null, null,
            () => G.Toast("Room for 2 more survivors!"));
        Ruin("house2", "House", new Vector3(13, 0, 9), -80, Data.C(wood: 25, stone: 15, scrap: 8), 4.2f, 3.6f,
            t => Models.Cabin(t, Art.Hex("#4F81BD")), false, StationType.Workbench, null, () => G.Built("house1"), "Rebuild the first house first",
            () => G.Toast("Room for 2 more survivors!"));
        Ruin("gunsmith", "Gunsmith Stand", new Vector3(-11, 0, 8), 60, Data.C(wood: 15, stone: 5, scrap: 10), 3f, 1.8f,
            t => Models.Stall(t, Art.Hex("#B03A2E")), true, StationType.Gunsmith, "rook", null, null, null);
        Ruin("workshop", "Workshop", new Vector3(-10, 0, 21), 30, Data.C(wood: 20, stone: 10, scrap: 20), 3f, 1.8f,
            t => Models.Stall(t, Art.Hex("#2E86C1")), true, StationType.Workshop, "ada", null, null, null);
        Ruin("radio", "Radio Mast", new Vector3(3, 0, 26), 0, Data.C(wood: 10, stone: 5, scrap: 15), 0, 0,
            null, false, StationType.Workbench, null, () => G.S.zonesUnlocked >= 2, "Explore further first",
            () => G.Toast("Map unlocked! Press M (or the Map button) to fast travel."));
    }

    void Ruin(string id, string title, Vector3 pos, float rot, int[] cost, float w, float d,
        System.Func<Transform, Transform> built, bool station, StationType type, string survivor,
        System.Func<bool> canBuild, string reason, System.Action onBuilt)
    {
        var t = Art.Node(title, Root, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Transform ruinT, builtT;
        if (built == null) { ruinT = Models.RadioMast(t, false); builtT = Models.RadioMast(t, true); builtT.GetChild(4).gameObject.AddComponent<Blinker>(); }
        else { ruinT = Models.BrokenThing(t, w, d); builtT = built(t); }
        var rb = t.gameObject.AddComponent<RuinBuilding>();
        rb.id = id; rb.title = title; rb.cost = cost; rb.hasStation = station; rb.station = type; rb.needsSurvivor = survivor;
        rb.canBuild = canBuild; rb.lockedReason = reason; rb.onBuilt = onBuilt; rb.range = 3.2f;
        rb.ruinVis = ruinT.gameObject; rb.builtVis = builtT.gameObject;
        rb.Refresh();
        spots[id] = pos + t.forward * 1.6f;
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
    }

    void Scatter(int zone, int count, float r, System.Action<Vector3> make, float zMin = -1)
    {
        for (int i = 0; i < count; i++) if (TryPlace(zone, r, out var p, true, zMin)) make(p);
    }

    void BuildSuburb()
    {
        Color[] walls = { Art.Hex("#E6D3B3"), Art.Hex("#C8DDE6"), Art.Hex("#E6C8C8"), Art.Hex("#D8E6C8") };
        Color[] roofs = { Art.Hex("#8E4B3A"), Art.Hex("#4A5A7A"), Art.Hex("#6A4A3A") };
        int h = 0;
        Scatter(0, 7, 4f, p => Models.RuinedHouse(Root, p, rng.Next(0, 4) * 90, walls[h % 4], roofs[h++ % 3]), 30);
        Models.Car(Root, new Vector3(12, 0, 46), 35, Art.Hex("#4F7CAC"));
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

        // ranger shack where log #2 is
        var shack = Art.Node("RangerShack", Root, new Vector3(-23, 0, 110));
        Models.RuinedHouse(shack, Vector3.zero, 90, Art.Hex("#8B6B4A"), Art.Hex("#4A3A2A"));
        Crate(new Vector3(22, 0, 120));
        Crate(new Vector3(-10, 0, 90));
    }

    void BuildCity()
    {
        Scatter(2, 9, 4.5f, p => Models.Building(Root, p, new Vector3(R(5, 8), R(6, 14), R(5, 8)), rng.Next(0, 4) * 90), 146);
        Scatter(2, 8, 2f, p => Models.Car(Root, p, R(0, 360), new[] { Art.Hex("#7A7A7A"), Art.Hex("#A05A3A"), Art.Hex("#3A5A7A") }[rng.Next(0, 3)]), 146);
        Scatter(2, 10, 1.2f, p => Models.Rubble(Root, p, rng), 146);
        for (int i = 0; i < 16; i++) Node(2, Res.Scrap, 6, 0.9f, t => Models.ScrapPile(t));
        for (int i = 0; i < 8; i++) Node(2, Res.Stone, 7, 0.9f, t => Models.Rock(t));
        for (int i = 0; i < 5; i++) Node(2, Res.Wood, 6, 0.5f, t => Models.DeadTree(t));
        for (int i = 0; i < 5; i++) Node(2, Res.Fiber, 5, 0.5f, t => Models.FiberBush(t));

        // the crater + living crystal
        var crater = Art.Node("Crater", Root, CraterCenter);
        Art.P(PrimitiveType.Cylinder, crater, new Vector3(0, 0.02f, 0), new Vector3(16, 0.03f, 16), Art.Hex("#4A3F55"));
        for (int i = 0; i < 14; i++)
        {
            float a = i * (360f / 14) * Mathf.Deg2Rad;
            Art.P(PrimitiveType.Cube, crater, new Vector3(Mathf.Sin(a) * 8.5f, 0.5f, Mathf.Cos(a) * 8.5f), new Vector3(R(1.5f, 2.5f), R(0.6f, 1.4f), 1.2f),
                new Vector3(R(-15, 15), -i * (360f / 14), R(-20, 20)), Art.Hex("#5A5060"), true);
        }
        Art.P(PrimitiveType.Sphere, crater, new Vector3(0, 0.3f, 0), new Vector3(3, 1.6f, 3), Art.Hex("#2E2438"));
        Art.PointLight(crater, new Vector3(0, 2, 0), Models.Crystal, 16, 2);
        for (int i = 0; i < 7; i++)
        {
            float a = i * (360f / 7) * Mathf.Deg2Rad;
            Vector3 p = CraterCenter + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 5f;
            var go = new GameObject("Crystal node");
            go.transform.SetParent(Root);
            go.transform.position = p;
            var vis = Models.CrystalCluster(go.transform);
            go.AddComponent<ResourceNode>().Init(Res.Crystal, 3, 2, vis, 0.8f, false);
        }
        Crate(new Vector3(-24, 0, 150));
        Crate(new Vector3(25, 0, 165));
        Crate(new Vector3(-6, 0, 200));
    }

    void Crate(Vector3 p)
    {
        var t = Art.Node("SupplyCrate", Root, p);
        Models.Crate(t, Art.Hex("#5C8A4E"));
        var lid = t.GetChild(2);
        var lc = t.gameObject.AddComponent<LootCrate>();
        lc.lid = lid;
        Mark(p, 1f);
    }

    void BuildGates()
    {
        // gate into the forest: fallen trees
        var g1 = Art.Node("Gate Forest", Root, new Vector3(0, 0, ZoneLen));
        var b1 = Art.Node("blocker", g1, Vector3.zero);
        for (int i = -3; i <= 3; i++) Models.Log(b1, new Vector3(i * 9.5f, 0, R(-0.5f, 0.5f)), R(-10, 10), 10f);
        Models.Log(b1, new Vector3(0, 0.6f, 0), 10, 8f);
        b1.gameObject.AddComponent<BoxCollider>().size = new Vector3(HalfW * 2, 4, 2);
        MakeGate(g1, b1, 1, 10, "Fallen trees block the road. Help out around camp first.", "Chop through the fallen trees");

        // gate into the city: rubble + crashed bus
        var g2 = Art.Node("Gate City", Root, new Vector3(0, 0, ZoneLen * 2));
        var b2 = Art.Node("blocker", g2, Vector3.zero);
        for (int i = -6; i <= 6; i++) Models.Rubble(b2, new Vector3(i * 5f, 0, R(-1, 1)), rng);
        Models.Car(b2, new Vector3(-2, 0, 0), 90, Art.Hex("#E0B040"));
        Models.Car(b2, new Vector3(2, 0, 0.3f), 95, Art.Hex("#E0B040"));
        b2.gameObject.AddComponent<BoxCollider>().size = new Vector3(HalfW * 2, 4, 2.5f);
        MakeGate(g2, b2, 2, 18, "A wall of rubble. Maybe a radio can find another way...", "Clear the rubble (Rook shows you the weak spot)");
    }

    void MakeGate(Transform t, Transform blocker, int index, int quest, string blocked, string open)
    {
        var gate = Art.Node("GateInteract", t, new Vector3(0, 0, -2f)).gameObject.AddComponent<ZoneGate>();
        gate.index = index; gate.requiredQuest = quest; gate.blockedText = blocked; gate.openText = open;
        gate.blocker = blocker.gameObject; gate.range = 5f;
        gate.Refresh();
        gates.Add(gate);
        spots["gate" + index] = gate.transform.position;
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
        AddSurvivor("ada", "Ada", new Vector3(-20, 0, 160), true, "workshop", 5, 3, 1, 2,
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
        if (special) s.station = id == "rook" ? StationType.Gunsmith : StationType.Workshop;
        s.BuildModel(Models.Character(go.transform, Models.Skins[skin % Models.Skins.Length], Models.Shirts[shirt % Models.Shirts.Length],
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
        s.id = id; s.displayName = "Robot #" + id.Substring(5); s.robot = true; s.foundPos = go.transform.position;
        s.BuildModel(Models.Robot(go.transform));
        survivors[id] = s;
        G.survivors.Add(s);
        s.PlaceFromSave();
    }

    // notes ---------------------------------------------------------------
    void BuildNotes()
    {
        Note("note1", "Crumpled evacuation flyer", new Vector3(14, 0, 42),
            "EVACUATION NOTICE\nAll residents report to the stadium immediately.\nDo NOT touch the purple stones. Repeat: do NOT touch the stones.\n\n(scribbled on the back)\nMom - we went north with the Hendersons. Wait for us. - J");
        Note("note2", "Ranger's log", new Vector3(-20, 0, 108),
            "Day 12. The crystals up in the hills are growing. I measured one yesterday - it's 4 cm bigger.\nThe deer won't go near them anymore. The wolves do. Their eyes glow now.\nSomething hums at night. I'm heading to the city to find the research team.");
        Note("note3", "Research log #3", new Vector3(5, 0, 184),
            "It isn't a mineral.\nThe crystal reacts to heat, to sound... to us. It is ALIVE, and it is spreading out from the crater.\nThe meteor wasn't the disaster. What it carried is.\nIf anyone finds this: don't let it reach the forest.");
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

    // runtime spawns ------------------------------------------------------
    public void SpawnLootBag(Vector3 pos, int[] res, int arrows, int bullets)
    {
        var t = Art.Node("LootBag", Root, new Vector3(pos.x, 0, pos.z));
        var vis = Art.Node("vis", t, Vector3.zero);
        Art.P(PrimitiveType.Sphere, vis, Vector3.zero, new Vector3(0.7f, 0.6f, 0.7f), Art.Hex("#B5894E"), false, 0.4f);
        Art.P(PrimitiveType.Cylinder, vis, new Vector3(0, 0.35f, 0), new Vector3(0.25f, 0.08f, 0.25f), Art.Hex("#7A5A30"));
        var b = t.gameObject.AddComponent<LootBag>();
        b.res = (int[])res.Clone(); b.arrows = arrows; b.bullets = bullets;
    }

    public bool CanPlaceDecor(Vector3 p) => InBase(p, -1.5f) && (p - BaseCenter).magnitude > 2.5f;

    public void SpawnDecor(int type, Vector3 p, float rot, bool save)
    {
        switch (type)
        {
            case 0:
                var fire = Art.Node("Fire", Root, p);
                fire.gameObject.AddComponent<Campfire>().fireLight = Models.Campfire(fire, Vector3.zero);
                break;
            case 1: Models.Fence(Root, p, rot); break;
            case 2: DayNight.NightLights.Add(Art.PointLight(Models.LampPost(Root, p), new Vector3(0, 2.6f, 0), Art.Hex("#FFE0A0"), 10, 2)); break;
            case 3: Models.Planter(Root, p); break;
            case 4: Models.Bench(Root, p, rot); break;
        }
        if (save) G.S.decor.Add(new DecorSave { type = type, x = p.x, z = p.z, rot = rot });
    }
}

public class ZoneManager : MonoBehaviour
{
    public int Current { get; private set; } = -1;

    void Update()
    {
        var g = GameManager.I;
        if (g.player == null) return;
        int z = World.ZoneAt(g.player.transform.position.z);
        if (z == Current) return;
        bool first = Current < 0;
        Current = z;
        if (first) return;
        g.Toast("Entering the " + World.ZoneNames[z]);
        g.ads.Interstitial();
    }
}
