using System.Collections.Generic;
using UnityEngine;

// v0.45 playtest ("make more complex layouts and add some more objects, like Last Day on Earth; not every biome a square"):
// a cave is carved out of solid rock: rooms joined by tunnels. A 1 m grid says where you can stand; everything else is rock
// (solid boxes the player bumps into and enemies and shots respect), lined with boulders so the walls aren't straight.
public class CaveLayout
{
    public const float Cell = 1f;
    public readonly float x0, z0;
    public readonly int nx, nz;
    readonly bool[,] open;
    public readonly List<Vector4> tunnels = new List<Vector4>(); // (u0, v0, u1, v1) in local metres, for timber frames and rails

    public CaveLayout(Area a)
    {
        x0 = a.x0; z0 = a.z0;
        nx = Mathf.RoundToInt((a.x1 - a.x0) / Cell); nz = Mathf.RoundToInt((a.z1 - a.z0) / Cell);
        open = new bool[nx, nz];
    }

    void Carve(System.Func<float, float, bool> inside)
    {
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
                if (inside((i + 0.5f) * Cell, (j + 0.5f) * Cell)) open[i, j] = true;
    }
    // shapes in local metres: u across the cave (0 = west wall), v along it (0 = the way in)
    public void Room(float u0, float v0, float u1, float v1) => Carve((u, v) => u >= u0 && u <= u1 && v >= v0 && v <= v1);
    public void Ellipse(float cu, float cv, float ru, float rv) => Carve((u, v) => (u - cu) * (u - cu) / (ru * ru) + (v - cv) * (v - cv) / (rv * rv) <= 1f);
    public void Tunnel(float ua, float va, float ub, float vb, float w)
    {
        tunnels.Add(new Vector4(ua, va, ub, vb));
        var a = new Vector2(ua, va); var b = new Vector2(ub, vb); var ab = b - a;
        float len2 = Mathf.Max(1e-4f, ab.sqrMagnitude), r = w / 2f;
        Carve((u, v) =>
        {
            var p = new Vector2(u, v);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
            return (a + ab * t - p).sqrMagnitude <= r * r;
        });
    }

    public int I(float x) => Mathf.FloorToInt((x - x0) / Cell);
    public int J(float z) => Mathf.FloorToInt((z - z0) / Cell);
    public bool InGrid(int i, int j) => i >= 0 && j >= 0 && i < nx && j < nz;
    public bool OpenCell(int i, int j) => InGrid(i, j) && open[i, j];
    public bool Open(Vector3 p) => OpenCell(I(p.x), J(p.z));
    public Vector3 At(float u, float v) => new Vector3(x0 + u, 0, z0 + v);

    // every cell within r of p is open (cells past the cave's edge don't count: the edge has its own wall)
    public bool Clear(Vector3 p, float r)
    {
        if (!Open(p)) return false;
        int ri = Mathf.CeilToInt(r / Cell);
        for (int di = -ri; di <= ri; di++)
            for (int dj = -ri; dj <= ri; dj++)
            {
                int i = I(p.x) + di, j = J(p.z) + dj;
                if (!InGrid(i, j) || open[i, j]) continue;
                // nearest point of that cell to p
                float cx = Mathf.Clamp(p.x, x0 + i * Cell, x0 + (i + 1) * Cell), cz = Mathf.Clamp(p.z, z0 + j * Cell, z0 + (j + 1) * Cell);
                if ((cx - p.x) * (cx - p.x) + (cz - p.z) * (cz - p.z) < r * r) return false;
            }
        return true;
    }

    // the nearest spot with room to stand (old saves: you or your loot bag were where the rock is now)
    public Vector3 NearestOpen(Vector3 p, float clear)
    {
        if (Clear(p, clear)) return p;
        int ci = I(p.x), cj = J(p.z);
        for (int r = 1; r < 40; r++)
        {
            float best = float.MaxValue; Vector3 at = p;
            for (int di = -r; di <= r; di++)
                for (int dj = -r; dj <= r; dj++)
                {
                    if (Mathf.Abs(di) != r && Mathf.Abs(dj) != r) continue;
                    var c = new Vector3(x0 + (ci + di + 0.5f) * Cell, 0, z0 + (cj + dj + 0.5f) * Cell);
                    if (!Clear(c, clear)) continue;
                    float d = (c - p).sqrMagnitude;
                    if (d < best) { best = d; at = c; }
                }
            if (best < float.MaxValue) return at;
        }
        return RandomOpen(() => 0.5f, clear);
    }

    public Vector3 RandomOpen(System.Func<float> rnd01, float clear)
    {
        for (int k = 0; k < 300; k++)
        {
            var p = new Vector3(x0 + rnd01() * nx * Cell, 0, z0 + rnd01() * nz * Cell);
            if (Clear(p, clear)) return p;
        }
        for (int k = 0; k < 2000; k++) { var p = new Vector3(x0 + rnd01() * nx * Cell, 0, z0 + rnd01() * nz * Cell); if (Open(p)) return p; }
        return At(nx * Cell / 2, 4f);
    }

    // the rock as few boxes as possible (greedy rectangles of closed cells)
    public List<(int x, int y, int width, int height)> RockBoxes()
    {
        var used = new bool[nx, nz];
        var list = new List<(int x, int y, int width, int height)>();
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                if (open[i, j] || used[i, j]) continue;
                int w = 1; while (i + w < nx && !open[i + w, j] && !used[i + w, j]) w++;
                int h = 1;
                while (j + h < nz)
                {
                    bool row = true;
                    for (int k = 0; k < w && row; k++) if (open[i + k, j + h] || used[i + k, j + h]) row = false;
                    if (!row) break;
                    h++;
                }
                for (int a = 0; a < w; a++) for (int b = 0; b < h; b++) used[i + a, j + b] = true;
                list.Add((i, j, w, h));
            }
        return list;
    }

    // rock cells that touch the open space, and which way the open side is
    public IEnumerable<(int i, int j, Vector2 toOpen)> Edge()
    {
        for (int i = 0; i < nx; i++)
            for (int j = 0; j < nz; j++)
            {
                if (open[i, j]) continue;
                var d = Vector2.zero;
                if (OpenCell(i - 1, j)) d.x -= 1; if (OpenCell(i + 1, j)) d.x += 1;
                if (OpenCell(i, j - 1)) d.y -= 1; if (OpenCell(i, j + 1)) d.y += 1;
                if (d != Vector2.zero) yield return (i, j, d.normalized);
            }
    }
}

public partial class World
{
    // the shapes of each cave, in local metres (40 m across, 58 m deep; you come in at (20, 1.6), the vault is at the far end)
    static CaveLayout CaveShape(Area a, string id)
    {
        var L = new CaveLayout(a);
        switch (id)
        {
            case "oldmine":
                // a timbered mine: an entry hall, tunnels out to two ore chambers, a big central cavern, a dead end with
                // a store, a side gallery, and the vault chamber at the back
                L.Room(14, 0, 26, 9);
                L.Tunnel(18, 7, 9, 16, 4f); L.Ellipse(8, 22, 6.5f, 7f);
                L.Tunnel(22, 7, 31, 14, 4f); L.Ellipse(31, 20, 6.5f, 6f);
                L.Ellipse(20, 31, 8.5f, 7.5f);
                L.Tunnel(9, 24, 15, 29, 3.6f); L.Tunnel(30, 22, 25, 28, 3.6f);
                L.Tunnel(13, 34, 6, 41, 3.4f); L.Ellipse(5.5f, 44, 3.8f, 3.6f);
                L.Tunnel(27, 34, 33, 41, 3.4f); L.Ellipse(33, 45, 5, 4.5f);
                L.Tunnel(20, 37, 21, 47, 4f); L.Room(13, 46, 27, 58);
                break;
            case "metro":
                // a station: stairs down into a concourse, the long platform hall with its tracks on the west side,
                // a service tunnel on the east with two maintenance rooms, a cross passage, and the vault's antechamber
                L.Room(15, 0, 25, 8);
                L.Tunnel(20, 6, 20, 14, 5f); L.Room(11, 11, 24, 17);
                L.Room(1, 11, 15, 49);
                L.Tunnel(22, 14, 34, 14, 4f); L.Tunnel(34, 14, 34, 45, 4f);
                L.Room(25, 19, 31, 27); L.Tunnel(30, 23, 34, 23, 2.8f);
                L.Room(25, 32, 31, 39); L.Tunnel(30, 35.5f, 34, 35.5f, 2.8f);
                L.Tunnel(14, 44, 34, 44, 4f);
                L.Tunnel(20, 44, 20, 48, 4f); L.Room(14, 47, 26, 58);
                break;
            default: // crystal mine: round caverns joined by narrow passages, a geode in the middle
                L.Room(17, 0, 23, 4); L.Ellipse(20, 6, 7, 5);
                L.Tunnel(18, 9, 12, 16, 3.4f); L.Ellipse(10, 20.5f, 6.5f, 6);
                L.Tunnel(22, 9, 29, 17, 3f); L.Ellipse(30, 22, 6, 6.5f);
                L.Ellipse(20, 32, 8, 7);
                L.Tunnel(12, 24, 16, 28, 3.4f); L.Tunnel(28, 26, 25, 29, 3f);
                L.Tunnel(15, 36, 11, 39, 3f); L.Ellipse(8.5f, 42.5f, 6, 6);
                L.Tunnel(25, 36, 29, 38, 3f); L.Ellipse(31, 41.5f, 6, 5.5f);
                L.Tunnel(20, 38, 20, 48, 3.4f); L.Ellipse(20, 52, 7, 5.5f); L.Room(15, 50, 25, 58);
                break;
        }
        return L;
    }

    // the rock round the rooms: solid boxes (darker tops) and boulders along every wall
    void CaveWalls(Area a, CaveLayout L, Color rock, Vector3 exitAt, System.Func<float, float, float> Rc)
    {
        var mass = Art.Node("Cave rock " + a.id, Root, Vector3.zero);
        var top = rock * 0.55f; top.a = 1f;
        foreach (var r in L.RockBoxes())
        {
            var c = new Vector3(L.x0 + (r.x + r.width / 2f) * CaveLayout.Cell, 0, L.z0 + (r.y + r.height / 2f) * CaveLayout.Cell);
            var n = Art.Node("rock", mass, c);
            var g = Art.P(PrimitiveType.Cube, n, Vector3.up * 0.5f, new Vector3(r.width * CaveLayout.Cell, 1f, r.height * CaveLayout.Cell), top, true);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Obstacles.Add(n, Vector3.zero, r.width * CaveLayout.Cell / 2f, r.height * CaveLayout.Cell / 2f);
        }
        // boulders along the walls, about every 1.9 m, leaning out over the edge so it isn't a straight line
        var placed = new List<Vector2>();
        Vector3 vault = new Vector3((a.x0 + a.x1) / 2, 0, a.z1 - 1.6f);
        foreach (var (i, j, toOpen) in L.Edge())
        {
            var p = new Vector2(L.x0 + (i + 0.5f) * CaveLayout.Cell, L.z0 + (j + 0.5f) * CaveLayout.Cell);
            bool near = false;
            foreach (var q in placed) if ((q - p).sqrMagnitude < 1.9f * 1.9f) { near = true; break; }
            if (near) continue;
            placed.Add(p);
            var at = new Vector3(p.x - toOpen.x * 0.55f, 0, p.y - toOpen.y * 0.55f);
            if ((at - exitAt).sqrMagnitude < 4.6f * 4.6f) continue;   // the way out stays clear
            // v0.46 (deep check): the camera looks north from above, so a tall wall on the south side of a tunnel hid you and
            // what was biting you (the rock mass was 3.2 m tall). South walls are low rubble now, the far walls stay tall
            bool camSide = toOpen.y > 0.3f;
            var size = camSide ? new Vector3(Rc(1.9f, 2.7f), Rc(0.7f, 1.1f), Rc(1.9f, 2.7f)) : new Vector3(Rc(1.9f, 2.7f), Rc(1.8f, 3f), Rc(1.9f, 2.7f));
            CaveRock(Art.P(PrimitiveType.Sphere, Root, at + Vector3.up * (camSide ? Rc(0.15f, 0.35f) : Rc(0.6f, 1.1f)), size, rock), 1f);
        }
    }

    // timber frames across the mine's tunnels, rails and the odd cart along them
    void MineTimbers(CaveLayout L, System.Func<float, float, float> Rc)
    {
        int n = 0;
        foreach (var t in L.tunnels)
        {
            var a = L.At(t.x, t.y); var b = L.At(t.z, t.w); var d = b - a; float len = d.magnitude;
            if (len < 4f) continue;
            var dir = d / len; float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            for (float s = 2.5f; s < len - 1.5f; s += 4.5f)
            {
                var p = a + dir * s;
                var f = Art.Node("Timber frame", Root, p); f.localEulerAngles = new Vector3(0, yaw, 0);
                for (int k = -1; k <= 1; k += 2) Art.P(PrimitiveType.Cube, f, new Vector3(k * 1.75f, 1.2f, 0), new Vector3(0.22f, 2.4f, 0.22f), Models.DarkWood);
                Art.P(PrimitiveType.Cube, f, new Vector3(0, 2.4f, 0), new Vector3(3.9f, 0.22f, 0.26f), Models.DarkWood);
                if (n++ % 3 == 0) { Art.P(PrimitiveType.Cube, f, new Vector3(0, 2.15f, 0.16f), new Vector3(0.16f, 0.2f, 0.16f), Art.Hex("#FFD58A"), false, 2f); Art.PointLight(f, new Vector3(0, 2f, 0.6f), Art.Hex("#FFC870"), 7f, 1.2f); }
            }
            // rails down the middle
            var rails = Art.Node("Rails", Root, (a + b) / 2); rails.localEulerAngles = new Vector3(0, yaw, 0);
            for (int k = -1; k <= 1; k += 2) Art.P(PrimitiveType.Cube, rails, new Vector3(k * 0.45f, 0.05f, 0), new Vector3(0.06f, 0.06f, len), Models.Rust);
            for (float s = -len / 2 + 0.3f; s < len / 2; s += 0.6f) Art.P(PrimitiveType.Cube, rails, new Vector3(0, 0.02f, s), new Vector3(1.3f, 0.04f, 0.14f), Models.DarkWood);
        }
    }

    // a mine cart on the rails, a lantern, a pick, barrels and stacked crates: things to look at (nothing to search)
    void MineProps(Transform root, Vector3 p, float yaw, int kind)
    {
        var t = Art.Node("Mine props", root, p); t.localEulerAngles = new Vector3(0, yaw, 0);
        switch (kind % 4)
        {
            case 0: // ore cart
                Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.55f, 0), new Vector3(1f, 0.6f, 1.4f), Models.Rust, true);
                Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.9f, 0), new Vector3(0.8f, 0.2f, 1.1f), Art.Hex("#3A3530"));
                for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) Art.P(PrimitiveType.Cylinder, t, new Vector3(a * 0.52f, 0.18f, b * 0.45f), new Vector3(0.3f, 0.04f, 0.3f), new Vector3(0, 0, 90), Art.Hex("#2E2E2E"));
                break;
            case 1: // barrels and a lantern
                Models.Barrel(t, new Vector3(-0.4f, 0, 0), Art.Hex("#6A4A2E")); Models.Barrel(t, new Vector3(0.45f, 0, 0.2f), Art.Hex("#4E5A3A"));
                Art.P(PrimitiveType.Cube, t, new Vector3(0.45f, 1.0f, 0.2f), new Vector3(0.18f, 0.24f, 0.18f), Art.Hex("#FFD58A"), false, 2f);
                break;
            case 2: // stacked crates and a pick against them
                for (int i = 0; i < 3; i++) Models.Crate(Art.Node("crate", t, new Vector3((i % 2) * 0.85f - 0.4f, i == 2 ? 0.8f : 0, 0)), Art.Hex("#7A5E40"), true);
                Art.P(PrimitiveType.Cube, t, new Vector3(0.9f, 0.6f, 0.45f), new Vector3(0.06f, 1.2f, 0.06f), new Vector3(0, 0, 18), Models.DarkWood);
                Art.P(PrimitiveType.Cube, t, new Vector3(1.08f, 1.15f, 0.45f), new Vector3(0.6f, 0.08f, 0.08f), new Vector3(0, 0, 18), Art.Hex("#5A6470"));
                break;
            default: // a cave-in: a heap of rubble and broken timber
                for (int i = 0; i < 5; i++) Art.P(PrimitiveType.Sphere, t, new Vector3(-0.8f + i * 0.4f, 0.25f, (i % 2) * 0.4f - 0.2f), new Vector3(0.9f, 0.5f, 0.8f), Art.Hex("#5E554B"));
                Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.45f, 0.1f), new Vector3(2.2f, 0.18f, 0.2f), new Vector3(0, 20, 14), Models.DarkWood);
                Art.Solid(t, new Vector3(0, 0.4f, 0), new Vector3(2f, 0.8f, 1.1f));
                break;
        }
    }

    // the metro station's fittings: tiled pillars on the platform, benches, a ticket hall, signs, lights
    void MetroFittings(Area a, CaveLayout L)
    {
        var st = Art.Node("Station", Root, Vector3.zero);
        Color tile = Art.Hex("#C8C4B8"), tile2 = Art.Hex("#2E5A9C"), steel = Art.Hex("#6B6F75");
        // tracks: two rails and sleepers in the trench, the platform edge, the car on the tracks
        Art.P(PrimitiveType.Cube, st, L.At(3.5f, 30) + Vector3.up * 0.025f, new Vector3(5f, 0.02f, 37f), Art.Hex("#26282B")); // (top 0.035: above the cave floor)
        for (int k = -1; k <= 1; k += 2) Art.P(PrimitiveType.Cube, st, L.At(3.5f + k * 0.75f, 30) + Vector3.up * 0.06f, new Vector3(0.08f, 0.08f, 37f), Art.Hex("#8A8F96"));
        for (float v = 12f; v < 48.5f; v += 0.7f) Art.P(PrimitiveType.Cube, st, L.At(3.5f, v) + Vector3.up * 0.03f, new Vector3(2.2f, 0.05f, 0.16f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, st, L.At(6.6f, 30) + Vector3.up * 0.02f, new Vector3(0.3f, 0.025f, 37f), Art.Hex("#C9B458")); // the yellow line at the platform edge (it was a 0.5 m kerb you walked through)
        // pillars along the platform (solid), each with a lamp
        for (float v = 15f; v < 47f; v += 6f)
        {
            var p = Art.Node("Pillar", st, L.At(11.5f, v));
            Art.P(PrimitiveType.Cube, p, new Vector3(0, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), tile, true);
            Art.P(PrimitiveType.Cube, p, new Vector3(0, 1.4f, 0), new Vector3(0.72f, 0.3f, 0.72f), tile2);
            Art.P(PrimitiveType.Cube, p, new Vector3(0, 2.6f, -0.37f), new Vector3(0.3f, 0.1f, 0.05f), Art.Hex("#E8F0D8"), false, 1.6f);
            Art.PointLight(p, new Vector3(0, 2.4f, -1.2f), Art.Hex("#DDE8C8"), 7f, 0.9f);
        }
        Models.Bench(st, L.At(14.2f, 20f), 90); Models.Bench(st, L.At(14.2f, 33f), 90); Models.Bench(st, L.At(14.2f, 41f), 90);
        // the ticket gates across the way down from the stairs (a wide gap in the middle), a ticket machine, a station sign
        foreach (float u in new[] { 17.9f, 19.0f, 21.0f, 22.1f })
        {
            Art.P(PrimitiveType.Cube, st, L.At(u, 10f) + Vector3.up * 0.5f, new Vector3(0.25f, 1f, 0.9f), steel, true);
            Art.P(PrimitiveType.Cube, st, L.At(u + (u < 20f ? 0.42f : -0.42f), 10f) + Vector3.up * 0.85f, new Vector3(0.6f, 0.05f, 0.05f), Art.Hex("#9AA3AD"));
        }
        Art.P(PrimitiveType.Cube, st, L.At(23.4f, 16.5f) + Vector3.up * 0.9f, new Vector3(0.8f, 1.8f, 0.6f), Art.Hex("#B5342B"), true);
        Art.P(PrimitiveType.Cube, st, L.At(23.4f, 16.18f) + Vector3.up * 1.2f, new Vector3(0.4f, 0.5f, 0.05f), Art.Hex("#9AE36F"), false, 1.3f);
        Art.P(PrimitiveType.Cube, st, L.At(8f, 48.6f) + Vector3.up * 2.4f, new Vector3(4f, 0.6f, 0.1f), tile2);
        Art.P(PrimitiveType.Cube, st, L.At(8f, 48.52f) + Vector3.up * 2.4f, new Vector3(3f, 0.16f, 0.02f), Color.white);
        // the maintenance rooms: lockers and pipes along the back walls
        foreach (float v in new[] { 26.4f, 38.4f })
        {
            for (int i = 0; i < 3; i++) Art.P(PrimitiveType.Cube, st, L.At(25.8f + i * 0.7f, v) + Vector3.up * 0.95f, new Vector3(0.62f, 1.9f, 0.5f), Art.Hex("#5C6B78"), true);
            Art.P(PrimitiveType.Cylinder, st, L.At(28f, v + 0.35f) + Vector3.up * 2.3f, new Vector3(0.18f, 3f, 0.18f), new Vector3(0, 0, 90), Models.Rust);
        }
        // pipes along the service tunnel ceiling
        Art.P(PrimitiveType.Cylinder, st, L.At(35.6f, 29.5f) + Vector3.up * 2.5f, new Vector3(0.22f, 15.5f, 0.22f), new Vector3(90, 0, 0), Art.Hex("#4E5A3A"));
        Art.P(PrimitiveType.Cylinder, st, L.At(35.9f, 29.5f) + Vector3.up * 2.2f, new Vector3(0.14f, 15.5f, 0.14f), new Vector3(90, 0, 0), Models.Rust);
    }

    // crystal growths on the cave walls and glowing pools in the floor
    void CrystalCaveDressing(CaveLayout L, System.Func<float, float, float> Rc)
    {
        var root = Art.Node("Crystal growths", Root, Vector3.zero);
        int n = 0;
        foreach (var (i, j, toOpen) in L.Edge())
        {
            if ((i * 7 + j * 13) % 9 != 0) continue;
            var p = new Vector3(L.x0 + (i + 0.5f) * CaveLayout.Cell + toOpen.x * 0.5f, 0, L.z0 + (j + 0.5f) * CaveLayout.Cell + toOpen.y * 0.5f);
            if (!L.Open(p)) continue;
            for (int k = 0; k < 3; k++)
                Art.P(PrimitiveType.Cube, root, p + new Vector3(Rc(-0.3f, 0.3f), 0.5f, Rc(-0.3f, 0.3f)), new Vector3(0.28f, Rc(0.7f, 1.6f), 0.28f),
                    new Vector3(Rc(-25, 25) - toOpen.y * 20f, Rc(0, 90), Rc(-25, 25) + toOpen.x * 20f), k == 0 ? Models.Crystal : Art.Hex("#A98BE0"), false, 1.2f);
            if (n++ % 4 == 0) Art.PointLight(root, p + Vector3.up * 1f, Art.Hex("#C77DFF"), 5f, 0.9f);
        }
        // glowing pools
        foreach (var (u, v) in new[] { (20f, 32f), (10f, 21f), (31f, 41f) })
        {
            Art.P(PrimitiveType.Cylinder, root, L.At(u + 2.2f, v - 1.5f) + Vector3.up * 0.025f, new Vector3(2.2f, 0.01f, 1.6f), Art.Hex("#4FD8E8"), false, 0.9f); // above the floor (it was level with it and flickered)
            Art.PointLight(root, L.At(u + 2.2f, v - 1.5f) + Vector3.up * 0.6f, Art.Hex("#4FD8E8"), 4.5f, 0.8f);
        }
        // the geode's heart: a ring of tall crystals (solid) round the middle of the central cavern
        for (int k = 0; k < 7; k++)
        {
            float ang = k * Mathf.PI * 2f / 7f;
            var p = L.At(20f + Mathf.Cos(ang) * 1.3f, 32f + Mathf.Sin(ang) * 1.3f);
            Art.P(PrimitiveType.Cube, root, p + Vector3.up * 1f, new Vector3(0.45f, Rc(1.8f, 2.8f), 0.45f), new Vector3(Mathf.Sin(ang) * 18f, k * 40f, -Mathf.Cos(ang) * 18f), Models.Crystal, false, 1.4f);
        }
        Art.Solid(root, L.At(20f, 32f) + Vector3.up * 1f, new Vector3(2.6f, 2f, 2.6f));
        Obstacles.Add(Art.Node("geode", root, L.At(20f, 32f)), Vector3.zero, 1.4f, 1.4f);
        Art.PointLight(root, L.At(20f, 32f) + Vector3.up * 2.5f, Art.Hex("#C77DFF"), 9f, 1.4f);
    }

    // v0.45 playtest ("an underground mine with structures there, kinda like LDoE"): the Old Mine is a worked mine - a
    // headframe with a lift cage over a shaft in the entry hall, a foreman's shack, scaffolding up the ore chamber's wall,
    // a conveyor feeding an ore hopper, a generator with cables and bulbs, and a TNT store in the dead end.
    // Each one is solid and kept out of the way of the tunnels; returns where they stand (u, v, radius) so nothing lands on them.
    List<Vector3> MineStructures(CaveLayout L)
    {
        var used = new List<Vector3>();
        var root = Art.Node("Mine structures", Root, Vector3.zero);
        Color wood = Models.DarkWood, plank = Art.Hex("#8A6A45"), steel = Art.Hex("#5A6470"), rust = Models.Rust;
        Transform At(string name, float u, float v, float yaw, float r) { var t = Art.Node(name, root, L.At(u, v)); t.localEulerAngles = new Vector3(0, yaw, 0); used.Add(new Vector3(L.At(u, v).x, L.At(u, v).z, r)); return t; }

        // 1. headframe and lift cage over the shaft, east side of the entry hall
        var hf = At("Headframe", 23.6f, 5.2f, 0, 2.2f);
        Art.P(PrimitiveType.Cube, hf, new Vector3(0, 0.02f, 0), new Vector3(2.6f, 0.04f, 2.6f), new Color(0.04f, 0.04f, 0.05f)); // the shaft
        for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) Art.P(PrimitiveType.Cube, hf, new Vector3(a * 1.3f, 1.8f, b * 1.3f), new Vector3(0.2f, 3.6f, 0.2f), wood);
        for (int b = -1; b <= 1; b += 2) Art.P(PrimitiveType.Cube, hf, new Vector3(0, 3.55f, b * 1.3f), new Vector3(2.8f, 0.22f, 0.22f), wood);
        Art.P(PrimitiveType.Cylinder, hf, new Vector3(0, 3.75f, 0), new Vector3(0.7f, 1.4f, 0.7f), new Vector3(90, 0, 0), steel);            // the wheel
        var cage = Art.Node("cage", hf, Vector3.zero);
        for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) Art.P(PrimitiveType.Cube, cage, new Vector3(a * 0.85f, 1.1f, b * 0.85f), new Vector3(0.07f, 2.2f, 0.07f), rust);
        Art.P(PrimitiveType.Cube, cage, new Vector3(0, 2.2f, 0), new Vector3(1.8f, 0.08f, 1.8f), rust);
        Art.P(PrimitiveType.Cube, cage, new Vector3(0, 0.06f, 0), new Vector3(1.8f, 0.1f, 1.8f), steel);
        for (int k = 0; k < 4; k++) Art.P(PrimitiveType.Cube, cage, new Vector3(-0.85f, 0.5f + k * 0.45f, 0), new Vector3(0.04f, 0.04f, 1.7f), rust);
        Art.P(PrimitiveType.Cube, cage, new Vector3(0, 2.95f, 0), new Vector3(0.04f, 1.5f, 0.04f), Art.Hex("#2E2E2E"));                    // cable
        Art.P(PrimitiveType.Cube, hf, new Vector3(-1.7f, 0.5f, -1.1f), new Vector3(0.6f, 1f, 0.5f), Art.Hex("#B5342B"));                      // lift control box
        Art.P(PrimitiveType.Cube, hf, new Vector3(-1.98f, 0.75f, -1.1f), new Vector3(0.04f, 0.14f, 0.14f), new Color(0.4f, 1f, 0.5f), false, 1.6f);
        Art.Solid(hf, new Vector3(0, 1.2f, 0), new Vector3(2.8f, 2.4f, 2.8f));
        Obstacles.Add(hf, Vector3.zero, 1.45f, 1.45f);
        Art.PointLight(hf, new Vector3(0, 3f, -1.6f), Art.Hex("#FFC870"), 7f, 1.1f);

        // 2. the foreman's shack in the vault chamber: plank walls, a tin roof, a window with light, a sign
        var sh = At("Foreman's shack", 16.4f, 51.5f, 90, 2.4f);
        Art.P(PrimitiveType.Cube, sh, new Vector3(0, 1.2f, 0), new Vector3(3f, 2.4f, 2.4f), plank, true);
        for (int k = 0; k < 6; k++) Art.P(PrimitiveType.Cube, sh, new Vector3(-1.25f + k * 0.5f, 1.2f, 1.21f), new Vector3(0.04f, 2.4f, 0.02f), wood);
        Art.P(PrimitiveType.Cube, sh, new Vector3(0, 2.55f, 0), new Vector3(3.4f, 0.08f, 2.9f), new Vector3(8, 0, 0), rust);
        Art.P(PrimitiveType.Cube, sh, new Vector3(-0.6f, 1f, 1.22f), new Vector3(0.8f, 2f, 0.04f), Art.Hex("#5A3E26"));                    // door
        Art.P(PrimitiveType.Cube, sh, new Vector3(0.7f, 1.5f, 1.22f), new Vector3(0.8f, 0.6f, 0.03f), Art.Hex("#FFD58A"), false, 1.4f);     // lit window
        Art.P(PrimitiveType.Cube, sh, new Vector3(0, 2.25f, 1.24f), new Vector3(1.4f, 0.3f, 0.03f), Art.Hex("#C9B98A"));                    // FOREMAN sign
        Art.P(PrimitiveType.Cube, sh, new Vector3(0, 2.25f, 1.26f), new Vector3(1.1f, 0.08f, 0.01f), Art.Hex("#3A2E28"));
        Obstacles.Add(sh, Vector3.zero, 1.5f, 1.2f);
        Art.PointLight(sh, new Vector3(0.7f, 1.6f, 2.2f), Art.Hex("#FFD58A"), 6f, 1f);
        Houses.Table(Art.Node("table", sh, new Vector3(1.6f, 0, 2.3f)), false, 1f);                                                       // a table with plans outside
        Art.P(PrimitiveType.Cube, sh, new Vector3(1.6f, 0.8f, 2.3f), new Vector3(0.7f, 0.01f, 0.5f), Art.Hex("#D8CBA8"));
        used.Add(new Vector3(sh.TransformPoint(new Vector3(1.6f, 0, 2.3f)).x, sh.TransformPoint(new Vector3(1.6f, 0, 2.3f)).z, 1.3f));

        // 3. scaffolding up the west ore chamber's wall: two levels of planks, a ladder, a bucket on a rope
        var sc = At("Scaffolding", 2.6f, 22f, 90, 2f);
        for (int a = -1; a <= 1; a += 2) for (int b = 0; b < 3; b++) Art.P(PrimitiveType.Cube, sc, new Vector3(-1.4f + b * 1.4f, 1.6f, a * 0.55f), new Vector3(0.12f, 3.2f, 0.12f), wood);
        for (int l = 1; l <= 2; l++) Art.P(PrimitiveType.Cube, sc, new Vector3(0, l * 1.4f, 0), new Vector3(3f, 0.08f, 1.2f), plank);
        for (int k = 0; k < 2; k++) Art.P(PrimitiveType.Cube, sc, new Vector3(0, 0.8f + k * 1.4f, 0), new Vector3(2.9f, 0.06f, 0.06f), new Vector3(0, 0, k == 0 ? 25 : -25), wood); // braces
        for (int k = 0; k < 6; k++) Art.P(PrimitiveType.Cube, sc, new Vector3(1.7f, 0.35f + k * 0.45f, 0.68f), new Vector3(0.36f, 0.04f, 0.04f), wood);   // ladder rungs
        for (int a = -1; a <= 1; a += 2) Art.P(PrimitiveType.Cube, sc, new Vector3(1.7f + a * 0.18f, 1.4f, 0.68f), new Vector3(0.04f, 2.8f, 0.04f), wood);
        Art.P(PrimitiveType.Cylinder, sc, new Vector3(-0.8f, 1.65f, 0.3f), new Vector3(0.3f, 0.15f, 0.3f), rust);
        Art.Solid(sc, new Vector3(0, 1.2f, 0), new Vector3(3.2f, 2.4f, 1.3f));
        Obstacles.Add(sc, Vector3.zero, 1.6f, 0.65f);

        // 4. a conveyor down the east chamber's wall into an ore hopper
        var cv = At("Conveyor", 35.4f, 18.6f, 0, 2.6f);
        var belt = Art.Node("belt", cv, new Vector3(0, 0.9f, 0)); belt.localEulerAngles = new Vector3(-10, 0, 0);
        Art.P(PrimitiveType.Cube, belt, Vector3.zero, new Vector3(0.8f, 0.12f, 4.6f), Art.Hex("#2A2A2A"));
        for (int k = 0; k < 6; k++) Art.P(PrimitiveType.Cylinder, belt, new Vector3(0, -0.06f, -2f + k * 0.8f), new Vector3(0.14f, 0.45f, 0.14f), new Vector3(0, 0, 90), steel);
        for (int k = 0; k < 5; k++) Art.P(PrimitiveType.Sphere, belt, new Vector3(Random01(k) * 0.4f - 0.2f, 0.14f, -1.8f + k * 0.85f), new Vector3(0.22f, 0.16f, 0.2f), Art.Hex("#5A4A3A"));
        for (int k = 0; k < 3; k++) for (int a = -1; a <= 1; a += 2) Art.P(PrimitiveType.Cube, cv, new Vector3(a * 0.4f, 0.45f + k * 0.15f, -1.8f + k * 1.8f), new Vector3(0.08f, 0.9f + k * 0.3f, 0.08f), steel);
        var hop = Art.Node("hopper", cv, new Vector3(0, 0, -3.1f));
        Art.P(PrimitiveType.Cube, hop, new Vector3(0, 1.1f, 0), new Vector3(1.6f, 0.9f, 1.6f), rust);
        Art.P(PrimitiveType.Cube, hop, new Vector3(0, 0.45f, 0), new Vector3(0.7f, 0.5f, 0.7f), rust);
        for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) Art.P(PrimitiveType.Cube, hop, new Vector3(a * 0.7f, 0.5f, b * 0.7f), new Vector3(0.1f, 1f, 0.1f), steel);
        Art.Solid(cv, new Vector3(0, 0.9f, -0.6f), new Vector3(1.6f, 1.8f, 6.2f));
        Obstacles.Add(Art.Node("cv box", cv, new Vector3(0, 0, -0.6f)), Vector3.zero, 0.8f, 3.1f);
        used.Add(new Vector3(cv.TransformPoint(new Vector3(0, 0, -3f)).x, cv.TransformPoint(new Vector3(0, 0, -3f)).z, 1.6f));

        // 5. a generator in the north-east room, cables up the wall with bulbs strung down the tunnel to the cavern
        var gen = At("Mine generator", 36.2f, 46.8f, -90, 1.6f);
        Models.Generator(gen, Vector3.zero, 0);
        Art.Solid(gen, new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1f, 0.9f));
        var gp = L.At(36.2f, 46.8f); var cablesTo = L.At(26.5f, 34.5f);
        for (int k = 0; k <= 8; k++)
        {
            float t = k / 8f; var p = Vector3.Lerp(gp, cablesTo, t);
            Art.P(PrimitiveType.Cube, root, p + Vector3.up * (2.5f - Mathf.Sin(t * Mathf.PI * 4f) * 0.15f), new Vector3(0.04f, 0.04f, (cablesTo - gp).magnitude / 8f), new Vector3(0, Mathf.Atan2(cablesTo.x - gp.x, cablesTo.z - gp.z) * Mathf.Rad2Deg, 0), Art.Hex("#2E2E2E"));
            if (k % 2 == 1) { Art.P(PrimitiveType.Sphere, root, p + Vector3.up * 2.25f, Vector3.one * 0.16f, Art.Hex("#FFE7A0"), false, 2f); if (k % 4 == 1) Art.PointLight(root, p + Vector3.up * 2f, Art.Hex("#FFE0A0"), 5f, 0.9f); }
        }

        // 6. the TNT store in the dead end: red boxes, a warning sign, a detonator
        var tnt = At("TNT store", 7.6f, 41.8f, 40, 1.2f);
        for (int k = 0; k < 3; k++) Art.P(PrimitiveType.Cube, tnt, new Vector3(-0.35f + (k % 2) * 0.7f, 0.2f + (k / 2) * 0.4f, 0), new Vector3(0.65f, 0.38f, 0.45f), Art.Hex("#B5342B"), k < 2);
        for (int k = 0; k < 2; k++) Art.P(PrimitiveType.Cube, tnt, new Vector3(-0.35f + k * 0.7f, 0.2f, -0.23f), new Vector3(0.4f, 0.12f, 0.01f), Art.Hex("#F2E8D5"));
        Art.P(PrimitiveType.Cube, tnt, new Vector3(0.9f, 0.6f, 0.2f), new Vector3(0.05f, 1.2f, 0.05f), wood);
        Art.P(PrimitiveType.Cube, tnt, new Vector3(0.9f, 1.15f, 0.17f), new Vector3(0.45f, 0.45f, 0.02f), new Vector3(0, 0, 45), Art.Hex("#E0B040"));
        Art.P(PrimitiveType.Cube, tnt, new Vector3(-0.9f, 0.15f, 0.3f), new Vector3(0.3f, 0.3f, 0.25f), Art.Hex("#5A3E26"));
        Art.P(PrimitiveType.Cube, tnt, new Vector3(-0.9f, 0.38f, 0.3f), new Vector3(0.03f, 0.25f, 0.03f), steel);
        return used;
    }

    static float Random01(int k) => (k * 0.618034f) % 1f;
}
