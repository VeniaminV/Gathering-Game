using System.Collections.Generic;
using UnityEngine;

// v0.45 playtest ("not every biome a square", "more complex layouts"): the side areas get a wavy, solid edge instead of
// running straight to their invisible walls: hedges and boulders round the orchard, big pines and logs in the deep woods,
// containers, rubble and fences round the rail yard, ice and snow drifts on the glacier. Nooks and bulges come from a few
// waves along each wall, so the walkable shape is a blob, not a rectangle. Own random numbers: nothing else moves.
public partial class World
{
    // returns "is this spot in the edge band" for placing things inside the area
    System.Func<Vector3, float, bool> SideEdges(Area a, string id, int side, float xIn, float xOut, float z0, float z1)
    {
        var er = new System.Random(RoomDecor.Seed(id) * 7 + 3);
        float Re(float lo, float hi) => lo + (float)er.NextDouble() * (hi - lo);
        var root = Art.Node("Edge " + id, Root, Vector3.zero);
        float maxIn = id == "railyard" ? 3.4f : 6.2f, maxEnd = id == "railyard" ? 2.6f : 5.6f;

        // how far the edge comes in, along each wall (t in metres along it)
        System.Func<float, float> Wave(float lo, float hi, float taperFrom)
        {
            float p1 = Re(0, 6.28f), p2 = Re(0, 6.28f), f1 = Re(0.22f, 0.34f), f2 = Re(0.08f, 0.13f);
            var nooks = new List<Vector3>();
            for (int k = 0; k < 3; k++) nooks.Add(new Vector3(Re(4, 60), Re(2.5f, 4f), Re(-1.6f, 2.4f))); // centre, width, depth (+ bulge, - nook)
            return t =>
            {
                float w = 0.5f + 0.5f * Mathf.Sin(t * f1 + p1) * (0.65f + 0.35f * Mathf.Sin(t * f2 + p2));
                float v = Mathf.Lerp(lo, hi, w);
                foreach (var n in nooks) v += n.z * Mathf.Exp(-(t - n.x) * (t - n.x) / (n.y * n.y));
                if (taperFrom > 0 && t < taperFrom) v = Mathf.Lerp(0.6f, v, t / taperFrom); // the end walls thin out toward the road
                return Mathf.Clamp(v, 0.6f, hi + 1.2f);
            };
        }
        var outer = Wave(1.6f, maxIn, 0);
        var endA = Wave(1.2f, maxEnd, 7f);
        var endB = Wave(1.2f, maxEnd, 7f);
        float depth = Mathf.Abs(xOut - xIn);

        // outer wall: runs along z at x = xOut, the area is on the -side of it
        Lay(t => new Vector3(xOut, 0, z0 + t), new Vector3(-side, 0, 0), z1 - z0, outer);
        // the end walls run from the road (t = 0 at xIn) out to the outer wall
        Lay(t => new Vector3(xIn + side * t, 0, z0), Vector3.forward, depth, endA);
        Lay(t => new Vector3(xIn + side * t, 0, z1), Vector3.back, depth, endB);

        void Lay(System.Func<float, Vector3> along, Vector3 inward, float len, System.Func<float, float> inset)
        {
            float t = 1f;
            while (t < len)
            {
                int kind = er.Next(100);
                float seg = SegLen(id, kind, Re);
                float mid = Mathf.Min(t + seg / 2, len - 0.5f);
                float d = inset(mid) + 0.6f;               // reaches a little past the wall
                var wallP = along(mid);
                var p = wallP + inward * (d / 2 - 0.6f);
                var n = Art.Node("edge", root, p);
                n.rotation = Quaternion.LookRotation(inward);  // local z points into the area, x along the wall
                EdgeThing(n, id, kind, seg, d, Re);
                if (inward.z > 0.5f) SeeThrough(n);
                Art.Solid(n, new Vector3(0, 1.2f, 0), new Vector3(seg * 0.92f, 2.4f, d));
                Obstacles.Add(n, Vector3.zero, seg * 0.46f, d / 2);
                t += seg;
            }
        }

        return (p, r) =>
        {
            float m = r + 0.7f;
            if (Mathf.Abs(p.x - xOut) < outer(p.z - z0) + m) return true;
            float tx = Mathf.Abs(p.x - xIn);
            if (Mathf.Abs(p.z - z0) < endA(tx) + m) return true;
            if (Mathf.Abs(p.z - z1) < endB(tx) + m) return true;
            return false;
        };
    }

    // v0.46 (deep check): the camera looks north, so a pine or a container on an area's south edge stood between it and you.
    // Those pieces fade see-through when they hide you, like trees and buildings do
    static void SeeThrough(Transform n)
    {
        var fa = n.gameObject.AddComponent<Fader>();
        fa.occludeAlpha = 0.35f;
        fa.Add(n);
    }

    static float SegLen(string id, int kind, System.Func<float, float, float> Re)
    {
        switch (id)
        {
            case "railyard": return kind < 35 ? 6.2f : kind < 60 ? Re(2.2f, 3f) : kind < 80 ? 3f : 2.5f;
            case "glacier": return kind < 30 ? 6f : Re(2f, 3f);
            case "hollow": return Re(2f, 3f);
            case "deepwoods": return Re(2.2f, 3.2f);
            default: return Re(2f, 3f);
        }
    }

    // what one piece of the edge looks like (local x along the wall, z into the area, depth d)
    void EdgeThing(Transform n, string id, int kind, float seg, float d, System.Func<float, float, float> Re)
    {
        Transform M(string key, Vector3 at, Vector3 size, float yaw, NewArt.Fit fit = NewArt.Fit.Stretch) => NewArt.Box(n, key, at, size, yaw, fit);
        void Block(Vector3 at, Vector3 size, Color c, float yaw = 0) { Art.P(PrimitiveType.Cube, n, at + Vector3.up * size.y / 2, size, new Vector3(0, yaw, 0), c); }
        void Blob(Vector3 at, Vector3 size, Color c) { Art.P(PrimitiveType.Sphere, n, at + Vector3.up * size.y * 0.35f, size, c); }
        switch (id)
        {
            case "orchard":
                if (kind < 50) // a hedge, lumpy on top
                {
                    Block(Vector3.zero, new Vector3(seg, 1.5f, d), Art.Hex("#5C8A3A"));
                    for (int k = 0; k < 3; k++) Blob(new Vector3(Re(-seg / 2, seg / 2), 1.1f, Re(-d / 3, d / 3)), new Vector3(1.3f, 1f, 1.3f), Art.Hex("#679A42"));
                }
                else if (kind < 75) { if (M("MossBoulder", Vector3.zero, new Vector3(seg, 1.7f, d), Re(0, 360)) == null) Blob(Vector3.zero, new Vector3(seg, 1.8f, d), Art.Hex("#7A7D6A")); }
                else
                {
                    Block(new Vector3(0, 0, -d / 4), new Vector3(seg, 1.1f, d / 2), Art.Hex("#557F35"));
                    if (M(kind % 2 == 0 ? "AppleTree" : "OakTree", new Vector3(0, 0, -d * 0.15f), new Vector3(3f, 4.2f, 3f), Re(0, 360), NewArt.Fit.Height) == null)
                        Blob(new Vector3(0, 2.4f, 0), new Vector3(3f, 2.4f, 3f), Art.Hex("#5E9A3C"));
                }
                break;
            case "deepwoods":
                Block(new Vector3(0, 0, 0), new Vector3(seg, 1f, d), Art.Hex("#2F5A2C")); // undergrowth
                if (kind < 55) { if (M("PineTree", new Vector3(Re(-0.5f, 0.5f), 0, Re(-d / 4, d / 4)), new Vector3(3f, Re(6.5f, 8.5f), 3f), Re(0, 360), NewArt.Fit.Height) == null) Blob(new Vector3(0, 3f, 0), new Vector3(2.6f, 5f, 2.6f), Art.Hex("#2E6B3A")); }
                else if (kind < 80) { if (M("MossBoulder", Vector3.zero, new Vector3(seg, 1.9f, d), Re(0, 360)) == null) Blob(Vector3.zero, new Vector3(seg, 2f, d), Art.Hex("#6E7466")); }
                else { M("FallenLog", new Vector3(0, 0, 0), new Vector3(seg * 1.1f, 0.8f, 0.8f), Re(-10, 10)); M("Stump", new Vector3(Re(-seg / 3, seg / 3), 0, d / 4), new Vector3(0.9f, 0.7f, 0.9f), Re(0, 360)); }
                break;
            case "railyard":
                Block(Vector3.zero, new Vector3(seg, 0.05f, d), Art.Hex("#6B6A66")); // gravel
                if (kind < 35) { if (M("Container", new Vector3(0, 0, Mathf.Max(0f, d / 2 - 1.5f)), new Vector3(6f, 2.6f, 2.5f), 0) == null) Block(new Vector3(0, 0, d / 2 - 1.3f), new Vector3(6f, 2.6f, 2.5f), Art.Hex("#A0522D")); }
                else if (kind < 60) { if (M(kind % 2 == 0 ? "Rubble" : "ScrapPile", Vector3.zero, new Vector3(seg, 1.3f, d), Re(0, 360)) == null) Blob(Vector3.zero, new Vector3(seg, 1.3f, d), Art.Hex("#7A6E60")); }
                else if (kind < 80) { if (M("Barricade", new Vector3(0, 0, d / 2 - 0.4f), new Vector3(seg, 1.2f, 0.7f), 0) == null) Block(new Vector3(0, 0, d / 2 - 0.4f), new Vector3(seg, 1.1f, 0.3f), Art.Hex("#8A5A3A")); }
                else { for (int k = 0; k < 3; k++) Models.Crate(Art.Node("crate", n, new Vector3(-0.6f + (k % 2) * 1.1f, k == 2 ? 0.8f : 0f, d / 2 - 0.7f)), Art.Hex("#7A5E40"), true); }
                break;
            case "hollow": // dark rock and crystal
                Blob(Vector3.zero, new Vector3(seg * 1.05f, 1.4f, d * 1.05f), Art.Hex("#4A4058"));
                if (kind < 55) { if (M("CrystalRock", Vector3.zero, new Vector3(seg, 1.8f, d * 0.8f), Re(0, 360)) == null) Blob(Vector3.zero, new Vector3(seg, 1.8f, d), Art.Hex("#5A4E6E")); }
                else for (int k = 0; k < 3; k++) Art.P(PrimitiveType.Cube, n, new Vector3(Re(-seg / 3, seg / 3), 0.8f, Re(-d / 4, d / 4)), new Vector3(0.35f, Re(1f, 2f), 0.35f), new Vector3(Re(-20, 20), Re(0, 90), Re(-20, 20)), Models.Crystal, false, 1.2f);
                break;
            default: // glacier
                Blob(Vector3.zero, new Vector3(seg * 1.05f, 1.1f, d * 1.05f), Art.Hex("#EEF4F8")); // drift
                if (kind < 30) { if (M("IceWall", new Vector3(0, 0, Mathf.Max(0f, d / 2 - 1.3f)), new Vector3(6f, Re(2.4f, 3.2f), 2.4f), Re(-6, 6)) == null) Block(new Vector3(0, 0, d / 2 - 1.2f), new Vector3(6f, 2.6f, 2.2f), Models.Ice); }
                else if (kind < 70) { if (M("IcyRock", Vector3.zero, new Vector3(seg, 1.8f, d * 0.8f), Re(0, 360)) == null) Blob(Vector3.zero, new Vector3(seg, 1.8f, d), Art.Hex("#B8D2E0")); }
                else M("SnowyPine", new Vector3(0, 0, Re(-d / 4, d / 4)), new Vector3(2.6f, Re(4.5f, 6f), 2.6f), Re(0, 360), NewArt.Fit.Height);
                break;
        }
    }

    // v0.45 playtest ("the main zones' edges: wavier borders and nooks instead of straight walls"): the same kind of solid,
    // wavy edge along both sides of the road zones, themed per zone. A piece only goes where nothing else is: not over a
    // side area's opening, a cave mouth, a gate, a road, a lane, a lot or a pad, and clear of every node, door, den and
    // building, so it can't cut anything off. Last thing built, on its own random numbers.
    void MainEdges()
    {
        var er = new System.Random(6161);
        float Re(float lo, float hi) => lo + (float)er.NextDouble() * (hi - lo);
        var root = Art.Node("Main edges", Root, Vector3.zero);
        string[] theme = { "orchard", "deepwoods", "railyard", "glacier", "hollow" };
        var caveMouths = new List<Vector3>();
        foreach (var cd in Root.GetComponentsInChildren<CaveDoor>(true)) if (cd.enter) caveMouths.Add(cd.transform.position);
        foreach (var hd in Root.GetComponentsInChildren<StairsDoor>(true)) caveMouths.Add(hd.transform.position);
        for (int side = -1; side <= 1; side += 2)
        {
            float p1 = Re(0, 6.28f), p2 = Re(0, 6.28f);
            float Inset(float z) => Mathf.Lerp(0.9f, 4f, 0.5f + 0.5f * Mathf.Sin(z * 0.21f + p1) * (0.6f + 0.4f * Mathf.Sin(z * 0.07f + p2)));
            float z = 1.5f;
            while (z < WorldEnd - 2f)
            {
                int zone = ZoneAt(z), kind = er.Next(100);
                float seg = SegLen(theme[zone], kind, Re), mid = z + seg / 2f, d = Inset(mid) + 0.6f;
                z += seg;
                bool skip = false;
                foreach (var g in wallGaps) if ((int)g.x == side && mid + seg / 2 > g.y - 1.5f && mid - seg / 2 < g.z + 1.5f) skip = true;
                for (int k = 1; k < ZoneCount && !skip; k++) if (Mathf.Abs(mid - k * ZoneLen) < seg / 2 + 4f) skip = true;
                if (skip) continue;
                var p = new Vector3(side * (HalfW + 0.6f - d / 2f), 0, mid);
                float hx = d / 2f, hz = seg / 2f;
                bool Hits(float bx0, float bx1, float bz0, float bz1, float m) => p.x + hx + m > bx0 && p.x - hx - m < bx1 && p.z + hz + m > bz0 && p.z - hz - m < bz1;
                float Dist(Vector3 q) { float dx = Mathf.Max(0, Mathf.Abs(q.x - p.x) - hx), dz = Mathf.Max(0, Mathf.Abs(q.z - p.z) - hz); return Mathf.Sqrt(dx * dx + dz * dz); }
                foreach (var b in keepOut) if (Hits(b.x0, b.x1, b.z0, b.z1, 0.5f)) { skip = true; break; }
                if (!skip) foreach (var b in Lanes) if (Hits(b.x0, b.x1, b.z0, b.z1, 0.8f)) { skip = true; break; }
                if (!skip) foreach (var m in MapRoads) if (Hits(m.x - m.w / 2, m.x + m.w / 2, m.z - m.d / 2, m.z + m.d / 2, 0.8f)) { skip = true; break; }
                if (!skip) foreach (var q in placed) if (Dist(new Vector3(q.x, 0, q.y)) < q.z + 0.5f) { skip = true; break; }
                if (!skip) foreach (var n in ResourceNode.All) if (Dist(n.transform.position) < n.radius + 1f) { skip = true; break; }
                if (!skip) foreach (var it in Interactable.All) if (Dist(it.transform.position) < 2.6f) { skip = true; break; }
                if (!skip) foreach (var dn in Den.All) if (Dist(dn.transform.position) < 5f) { skip = true; break; }
                if (!skip) foreach (var cm in caveMouths) if (Dist(cm) < 7f) { skip = true; break; }
                if (!skip && (Obstacles.Resolve(p, Mathf.Max(hx, hz) + 0.6f) - p).sqrMagnitude > 0.0004f) skip = true;
                if (skip) continue;
                var n2 = Art.Node("edge", root, p);
                n2.rotation = Quaternion.LookRotation(new Vector3(-side, 0, 0));
                EdgeThing(n2, theme[zone], kind, seg, d, Re);
                Art.Solid(n2, new Vector3(0, 1.2f, 0), new Vector3(seg * 0.92f, 2.4f, d));
                Obstacles.Add(n2, Vector3.zero, seg * 0.46f, d / 2);
            }
        }
    }

    // v0.45 playtest (the expedition trips too): each trip map gets a wavy, solid edge round all four walls, themed to the
    // place, laid last and only where nothing is (trail, buildings, nodes, crates, enemies, the truck), on its own seed.
    void ExpEdges(Area a, string id, List<Vector3> local, int firstLane)
    {
        var er = new System.Random(RoomDecor.Seed(a.id) * 5 + 1);
        float Re(float lo, float hi) => lo + (float)er.NextDouble() * (hi - lo);
        string theme = id == "farmhouse" ? "orchard" : id == "campground" ? "deepwoods" : id == "radio" ? "glacier" : "railyard";
        var root = Art.Node("Edge " + a.id, Root, Vector3.zero);
        float W = a.x1 - a.x0, L = a.z1 - a.z0;
        var walls = new[]
        {
            (new Vector3(a.x0, 0, a.z0), Vector3.right, Vector3.forward, W),
            (new Vector3(a.x1, 0, a.z0), Vector3.forward, new Vector3(-1, 0, 0), L),
            (new Vector3(a.x1, 0, a.z1), new Vector3(-1, 0, 0), Vector3.back, W),
            (new Vector3(a.x0, 0, a.z1), Vector3.back, Vector3.right, L),
        };
        foreach (var (start, along, inward, len) in walls)
        {
            float p1 = Re(0, 6.28f), p2 = Re(0, 6.28f), f1 = Re(0.24f, 0.36f);
            float Inset(float u) => Mathf.Lerp(0.8f, theme == "railyard" ? 2.8f : 3.8f, 0.5f + 0.5f * Mathf.Sin(u * f1 + p1) * (0.65f + 0.35f * Mathf.Sin(u * 0.1f + p2)));
            float t = 0.5f;
            while (t < len - 1f)
            {
                int kind = er.Next(100);
                float seg = SegLen(theme, kind, Re), mid = t + seg / 2f;
                t += seg;
                if (mid + seg / 2 > len + 0.5f) break;
                float d = Inset(mid) + 0.6f;
                var p = start + along * mid + inward * (d / 2f - 0.6f);
                float hx = Mathf.Abs(along.x) * seg / 2 + Mathf.Abs(inward.x) * d / 2, hz = Mathf.Abs(along.z) * seg / 2 + Mathf.Abs(inward.z) * d / 2;
                float Dist(float qx, float qz) { float dx = Mathf.Max(0, Mathf.Abs(qx - p.x) - hx), dz = Mathf.Max(0, Mathf.Abs(qz - p.z) - hz); return Mathf.Sqrt(dx * dx + dz * dz); }
                bool skip = false;
                for (int i = firstLane; i < ExpLanes.Count && !skip; i++) { var b = ExpLanes[i]; if (p.x + hx + 0.6f > b.x0 && p.x - hx - 0.6f < b.x1 && p.z + hz + 0.6f > b.z0 && p.z - hz - 0.6f < b.z1) skip = true; }
                if (!skip) foreach (var q in local) if (Dist(q.x, q.y) < q.z + 0.4f) { skip = true; break; }
                if (!skip) foreach (var n in ResourceNode.All) if (Dist(n.transform.position.x, n.transform.position.z) < n.radius + 1f) { skip = true; break; }
                if (!skip) foreach (var it in Interactable.All) if (a.Contains(it.transform.position) && Dist(it.transform.position.x, it.transform.position.z) < 2.6f) { skip = true; break; }
                if (!skip) foreach (var e in Enemy.All) if (Dist(e.transform.position.x, e.transform.position.z) < 2f) { skip = true; break; }
                if (!skip && (Obstacles.Resolve(p, Mathf.Max(hx, hz) + 0.5f) - p).sqrMagnitude > 0.0004f) skip = true;
                if (skip) continue;
                var n2 = Art.Node("edge", root, p);
                n2.rotation = Quaternion.LookRotation(inward);
                EdgeThing(n2, theme, kind, seg, d, Re);
                if (inward.z > 0.5f) SeeThrough(n2);
                Art.Solid(n2, new Vector3(0, 1.2f, 0), new Vector3(seg * 0.92f, 2.4f, d));
                Obstacles.Add(n2, Vector3.zero, seg * 0.46f, d / 2);
            }
        }
    }
}
