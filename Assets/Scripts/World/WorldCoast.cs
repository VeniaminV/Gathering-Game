using System.Collections.Generic;
using UnityEngine;

// Act VI (v0.16): the Coast, past the Crystal Hollow - a ruined harbor town, a lighthouse, a shipwreck,
// a pier out to the Tide Warden - and the dungeons under it (several dark floors with keys and a guardian at the bottom).
public partial class World
{
    public const float CoastX = 1000f, DungeonX = 1300f;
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
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.5f, z0 + land / 2), new Vector3(W + 160, 1, land + 120), Art.Hex("#B8A878")).name = "Coast surroundings";
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.48f, z0 + land / 2), new Vector3(W, 1, land), Art.Hex("#CDBB8A"), true).name = "Ground The Coast";
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, 0.01f, shore - 9), new Vector3(W, 0.02f, 18), Art.Hex("#E6D5A4"));               // beach
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, -0.1f, shore + 40), new Vector3(W + 200, 0.2f, 80), Art.Hex("#3F7FB0"));         // sea
        for (int i = 0; i < 12; i++) Art.P(PrimitiveType.Cube, Root, new Vector3(x0 + 5 + i * 10, 0.02f, shore + 0.6f + (i % 2) * 0.4f), new Vector3(6, 0.02f, 0.5f), Color.white); // surf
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
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, 0.1f, shore + 11), new Vector3(3.6f, 0.2f, 22.4f), Models.Wood, true);
        for (float z = shore + 1; z < shore + 22; z += 1.1f) Art.P(PrimitiveType.Cube, Root, new Vector3(cx, 0.21f, z), new Vector3(3.6f, 0.02f, 0.06f), Models.DarkWood);
        for (float z = shore + 3; z < shore + 22; z += 4f) for (int s = -1; s <= 1; s += 2) Art.P(PrimitiveType.Cylinder, Root, new Vector3(cx + s * 1.9f, 0.4f, z), new Vector3(0.22f, 0.5f, 0.22f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, Root, new Vector3(cx, 0.1f, shore + 28), new Vector3(14, 0.2f, 13), Art.Hex("#7E776E"), true);          // the old concrete jetty
        for (int i = 0; i < 4; i++) Art.P(PrimitiveType.Cylinder, Root, new Vector3(cx + (i < 2 ? -6 : 6), 0.5f, shore + (i % 2 == 0 ? 23 : 33)), new Vector3(0.4f, 0.4f, 0.4f), Art.Hex("#3D3D3D")); // bollards

        var local = new List<Vector3> { new Vector3(cx, z0 + 4, 6f) };
        bool Spot(float r, out Vector3 p)
        {
            for (int i = 0; i < 80; i++)
            {
                p = new Vector3(R(x0 + 2 + r, x0 + W - 2 - r), 0, R(z0 + 2 + r, shore - 2 - r));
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
        Art.PointLight(tower, new Vector3(0, 13.6f, 0), Art.Hex("#FFE7A0"), 30, 2.5f);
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
        Obstacles.Add(Art.Node("solid", Root, sw), Vector3.zero, 3f, 5.5f);
        Note("note_ship", "Captain's log, R/V Albatross", sw + new Vector3(4.2f, 0, -3f),
            "Day 41. The fragment we tracked came down in the bay, not on land like the first.\n" +
            "It doesn't glow. It sleeps. Dr. Ilse's readings say it's twin to the one inland.\n" +
            "We sealed our samples in the lab under the harbor and sank the boat to hide them.\n" +
            "If the inland crystal ever dies, the twin will wake. God help whoever is here then.");

        // the harbor town: two rows of shut-up houses, boats pulled up on the sand, nets and crates
        Color[] walls = { Art.Hex("#E6D3B3"), Art.Hex("#C8DDE6"), Art.Hex("#E6C8C8"), Art.Hex("#F2E8D5") };
        for (int i = 0; i < 6; i++)
        {
            var hp = new Vector3(x0 + 30 + (i % 3) * 22, 0, z0 + 18 + (i / 3) * 16);
            Hold(hp, 5f);
            Box(hp, new Vector3(7, 3.2f, 5.5f), walls[i % 4]);
            Art.P(PrimitiveType.Cube, Root, hp + new Vector3(0, 3.7f, 0), new Vector3(7.4f, 1f, 6f), i % 2 == 0 ? Art.Hex("#4A5A7A") : Art.Hex("#8E4B3A"));
            Art.P(PrimitiveType.Cube, Root, hp + new Vector3(0, 1f, -2.78f), new Vector3(1f, 2f, 0.06f), Models.DarkWood);
        }
        var hatch = new Vector3(cx + 8, 0, z0 + 28);
        Hold(hatch, 2f);
        Art.P(PrimitiveType.Cylinder, Root, hatch + Vector3.up * 0.1f, new Vector3(1.6f, 0.1f, 1.6f), Art.Hex("#8C99A6"));
        Art.P(PrimitiveType.Cylinder, Root, hatch + Vector3.up * 0.2f, new Vector3(1.1f, 0.03f, 1.1f), Art.Hex("#3D3D3D"));
        for (int b = 0; b < 4; b++)
            if (Spot(1.8f, out var bp))
            {
                var boat = Art.Node("Boat", Root, bp);
                boat.localEulerAngles = new Vector3(0, R(0, 360), R(-8, 8));
                Art.P(PrimitiveType.Cube, boat, new Vector3(0, 0.35f, 0), new Vector3(1.3f, 0.7f, 3.4f), new[] { Art.Hex("#C0504D"), Art.Hex("#4F81BD"), Art.Hex("#F2E8D5") }[b % 3], true);
                Art.P(PrimitiveType.Cube, boat, new Vector3(0, 0.72f, 0), new Vector3(1.1f, 0.05f, 3.1f), Models.Wood);
            }
        for (int n = 0; n < 5; n++) if (Spot(0.8f, out var np)) { Models.Crate(Art.Node("crate", Root, np), Art.Hex("#B08050")); Art.P(PrimitiveType.Cube, Root, np + new Vector3(0.7f, 0.05f, 0.3f), new Vector3(1f, 0.05f, 0.8f), Art.Hex("#6B8E7A")); }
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
        var labEntry = BuildDungeon("lab", "Flooded Lab", 3, Art.Hex("#2E5A5E"), Art.Hex("#5A8A8E"), new[] { EnemyKind.SeaMutant, EnemyKind.Crawler, EnemyKind.SeaMutant }, 1, hatch + new Vector3(0, 0, -1.6f));
        Stairs(Art.Node("Lab hatch", Root, hatch), labEntry, "Climb down the hatch", "dboss_lighthouse", "The hatch is rusted shut. Maybe there's a way to open it from below the lighthouse...");
        spots["lighthouse"] = cellar.position; spots["labhatch"] = hatch; spots["tide"] = TidePlatform;
    }

    static StairsDoor Stairs(Transform at, Vector3 target, string label, string needFlag, string lockedText)
    {
        var d = at.gameObject.AddComponent<StairsDoor>();
        d.target = target; d.label = label; d.needFlag = needFlag; d.lockedText = lockedText; d.range = 2.4f;
        return d;
    }

    // a dungeon: a few dark floors, each a 3x3 grid of rooms with a winding way through (a random maze with a fixed seed).
    // The key for the stairs down is somewhere on each floor; a guardian waits at the bottom. Returns where you arrive.
    Vector3 BuildDungeon(string id, string name, int floors, Color floorC, Color wallC, EnemyKind[] mobs, int index, Vector3 exitTo)
    {
        const float Cell = 12f; const int N = 3;
        var dr = new System.Random(id.GetHashCode() & 0xffff);
        float RR(float lo, float hi) => lo + (float)dr.NextDouble() * (hi - lo);
        Vector3 prevExit = exitTo;
        Vector3 firstEntry = Vector3.zero;
        StairsDoor prevDown = null;
        for (int f = 0; f < floors; f++)
        {
            float x0 = DungeonX + index * 220 + f * 60, z0 = 4 * ZoneLen + 10;
            var a = new Area { id = $"dun_{id}_{f}", name = f == 0 ? name : $"{name} - level {f + 1}", zone = 4, cave = true, x0 = x0, x1 = x0 + Cell * N, z0 = z0, z1 = z0 + Cell * N };
            Areas.Add(a);
            float W = Cell * N;
            Art.P(PrimitiveType.Cube, Root, new Vector3(x0 + W / 2, -0.5f, z0 + W / 2), new Vector3(W + 30, 1, W + 30), new Color(0.02f, 0.02f, 0.025f));
            Art.P(PrimitiveType.Cube, Root, new Vector3(x0 + W / 2, -0.48f, z0 + W / 2), new Vector3(W, 1, W), floorC, true).name = "Dungeon floor " + id + f;
            Wall(new Vector3(x0 - 0.5f, 2, z0 + W / 2), new Vector3(1, 4, W + 2));
            Wall(new Vector3(x0 + W + 0.5f, 2, z0 + W / 2), new Vector3(1, 4, W + 2));
            Wall(new Vector3(x0 + W / 2, 2, z0 - 0.5f), new Vector3(W + 2, 4, 1));
            Wall(new Vector3(x0 + W / 2, 2, z0 + W + 0.5f), new Vector3(W + 2, 4, 1));
            void WallBox(Vector3 c, float sx, float sz)
            {
                Art.P(PrimitiveType.Cube, Root, c + Vector3.up * 1.4f, new Vector3(sx, 2.8f, sz), wallC, true);
                Obstacles.Add(Art.Node("dwall", Root, c), Vector3.zero, sx / 2, sz / 2);
            }
            WallBox(new Vector3(x0 + W / 2, 0, z0 - 0.3f), W + 1, 0.6f);
            WallBox(new Vector3(x0 + W / 2, 0, z0 + W + 0.3f), W + 1, 0.6f);
            WallBox(new Vector3(x0 - 0.3f, 0, z0 + W / 2), 0.6f, W);
            WallBox(new Vector3(x0 + W + 0.3f, 0, z0 + W / 2), 0.6f, W);

            // maze: a random spanning tree over the 3x3 rooms, plus one extra opening
            var open = new HashSet<int>(); // edge key = a*16+b with a<b, rooms numbered r*N+c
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
            open.Add(dr.Next(2) == 0 ? (1 * 16 + 2) : (3 * 16 + 6));
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                {
                    int cur = r * N + c;
                    Vector3 cc = new Vector3(x0 + (c + 0.5f) * Cell, 0, z0 + (r + 0.5f) * Cell);
                    if (c < N - 1) // wall to the east
                    {
                        var wc = cc + new Vector3(Cell / 2, 0, 0);
                        if (open.Contains(cur * 16 + cur + 1)) { WallBox(wc + new Vector3(0, 0, -3.75f), 0.6f, 4.5f); WallBox(wc + new Vector3(0, 0, 3.75f), 0.6f, 4.5f); }
                        else WallBox(wc, 0.6f, Cell);
                    }
                    if (r < N - 1) // wall to the north
                    {
                        var wc = cc + new Vector3(0, 0, Cell / 2);
                        if (open.Contains(cur * 16 + cur + N)) { WallBox(wc + new Vector3(-3.75f, 0, 0), 4.5f, 0.6f); WallBox(wc + new Vector3(3.75f, 0, 0), 4.5f, 0.6f); }
                        else WallBox(wc, Cell, 0.6f);
                    }
                }
            // the farthest room from the entrance (room 0) holds the stairs / the guardian
            var dist = new int[N * N];
            for (int i = 0; i < dist.Length; i++) dist[i] = -1;
            var q = new Queue<int>(); q.Enqueue(0); dist[0] = 0;
            while (q.Count > 0)
            {
                int cur = q.Dequeue();
                foreach (int nx in new[] { cur - N, cur + N, cur - 1, cur + 1 })
                {
                    if (nx < 0 || nx >= N * N || dist[nx] >= 0) continue;
                    if ((nx == cur - 1 || nx == cur + 1) && nx / N != cur / N) continue;
                    if (!open.Contains(Mathf.Min(cur, nx) * 16 + Mathf.Max(cur, nx))) continue;
                    dist[nx] = dist[cur] + 1; q.Enqueue(nx);
                }
            }
            int far = 0; for (int i = 0; i < dist.Length; i++) if (dist[i] > dist[far]) far = i;
            Vector3 Room(int i) => new Vector3(x0 + (i % N + 0.5f) * Cell, 0, z0 + (i / N + 0.5f) * Cell);
            Vector3 Jit(int i) => Room(i) + new Vector3(RR(-3.5f, 3.5f), 0, RR(-3.5f, 3.5f));

            // in and out
            var entry = Room(0) + new Vector3(-3f, 0, -3f);
            a.inside = entry; a.outside = f == 0 ? exitTo : prevExit;
            if (f == 0) firstEntry = entry;
            if (prevDown != null) prevDown.target = entry;
            var up = Art.Node("Stairs up", Root, Room(0) + new Vector3(-4.6f, 0, -4.6f));
            Art.P(PrimitiveType.Cube, up, new Vector3(0, 0.25f, 0), new Vector3(1.6f, 0.5f, 1.6f), wallC);
            Art.P(PrimitiveType.Cube, up, new Vector3(0, 0.55f, 0.3f), new Vector3(1.6f, 0.1f, 1f), Art.Hex("#FFF2B0"), false, 0.8f);
            Stairs(up, f == 0 ? exitTo : prevExit, f == 0 ? "Climb back up" : "Go back up a level", null, null);
            Art.PointLight(up, new Vector3(0, 2f, 0), Art.Hex("#FFE0A0"), 7, 1.2f);
            // dim wall lamps
            for (int i = 0; i < N * N; i += 2) Art.PointLight(Root, Room(i) + new Vector3(0, 2.4f, 0), floorC * 1.8f + new Color(0.2f, 0.2f, 0.15f), 8, 0.7f);
            // what's in the rooms
            int keyRoom = -1;
            if (f < floors - 1) { do keyRoom = 1 + dr.Next(N * N - 1); while (keyRoom == far); }
            for (int i = 1; i < N * N; i++)
            {
                if (i == far) continue;
                int mobsHere = dr.Next(3);
                for (int m = 0; m < mobsHere; m++) { var k = mobs[dr.Next(mobs.Length)]; a.pop.Add(k); Enemy.Spawn(k, Jit(i), 4, false); }
                if (i == keyRoom && !G.HasFlag($"dkey_{id}_{f}"))
                {
                    var kp = Art.Node("Key", Root, Jit(i));
                    Art.P(PrimitiveType.Cube, kp, new Vector3(0, 0.7f, 0), new Vector3(0.12f, 0.5f, 0.08f), Models.GoldC, false, 1.5f);
                    Art.P(PrimitiveType.Cylinder, kp, new Vector3(0, 1f, 0), new Vector3(0.28f, 0.04f, 0.28f), new Vector3(90, 0, 0), Models.GoldC, false, 1.5f);
                    Art.PointLight(kp, new Vector3(0, 1f, 0), Models.GoldC, 4, 1.4f);
                    var kpu = kp.gameObject.AddComponent<KeyPickup>(); kpu.flag = $"dkey_{id}_{f}"; kpu.range = 2f;
                }
                else if (dr.Next(3) == 0)
                {
                    var c = Art.Node("Cache", Root, Jit(i));
                    Models.Crate(c, Art.Hex("#6A5A45"));
                    var k = c.gameObject.AddComponent<Cache>(); k.id = $"dun_{id}_{f}_{i}"; k.label = "old supply crate"; k.main = (Res)(dr.Next(2) == 0 ? (int)Res.Scrap : (int)Res.Copper); k.lid = c.GetChild(2);
                }
                if (dr.Next(2) == 0) Art.P(PrimitiveType.Cylinder, Root, Jit(i) + Vector3.up * 0.4f, new Vector3(0.6f, 0.4f, 0.6f), Art.Hex("#6B5A3A"), true); // barrels / tanks
            }
            if (f < floors - 1)
            {
                var down = Art.Node("Stairs down", Root, Room(far));
                Art.P(PrimitiveType.Cube, down, new Vector3(0, 0.05f, 0), new Vector3(2.2f, 0.1f, 2.2f), new Color(0.05f, 0.05f, 0.06f));
                for (int s = 0; s < 3; s++) Art.P(PrimitiveType.Cube, down, new Vector3(0, 0.12f, -0.8f + s * 0.5f), new Vector3(2f, 0.06f, 0.3f), wallC);
                prevDown = Stairs(down, Vector3.zero, "Go down a level", $"dkey_{id}_{f}", "Locked. The key must be somewhere on this level.");
                prevExit = Room(far) + new Vector3(0, 0, -2.2f);
            }
            else
            {
                // the guardian, and the way out once it's beaten
                if (!G.HasFlag("dboss_" + id))
                {
                    var boss = Enemy.Spawn(EnemyKind.DrownedSentinel, Room(far), 4, false);
                    boss.bossFlag = "dboss_" + id;
                    if (index == 1) { boss.scale = 2f; boss.hp = boss.maxHp = boss.maxHp * 1.3f; }
                }
                var ex = Art.Node("Way out", Root, Room(far) + new Vector3(3.5f, 0, 3.5f));
                Art.P(PrimitiveType.Cylinder, ex, new Vector3(0, 0.05f, 0), new Vector3(1.6f, 0.05f, 1.6f), Models.Crystal, false, 1.5f);
                Art.PointLight(ex, new Vector3(0, 1.2f, 0), Models.Crystal, 6, 1.5f);
                Stairs(ex, exitTo, "Climb out", "dboss_" + id, "Beat the guardian first.");
                var rc = Art.Node("Cache", Root, Room(far) + new Vector3(-3.5f, 0, 3.5f));
                Models.Crate(rc, Models.GoldC);
                var rk = rc.gameObject.AddComponent<Cache>(); rk.id = $"dun_{id}_reward"; rk.label = "guardian's hoard"; rk.main = Res.Gold; rk.lid = rc.GetChild(2);
            }
        }
        return firstEntry;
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
