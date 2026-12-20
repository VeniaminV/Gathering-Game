using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// "can you actually get to it?" - a flood fill over the walkable ground (real collider shapes, the player's size),
// started from camp and from the door of every instanced place, then a check that every interactable and every
// resource node can be reached and picked. The stand-in has no physics, so this is the closest thing to walking it.
public static class Sweep
{
    const float Cell = 0.5f, PlayerR = 0.32f;

    struct Col { public Transform t; public int kind; public Vector3 size, center; } // kind 0 box, 1 sphere, 2 capsule
    static List<Col> cols, floors;
    static Dictionary<(int, int), List<int>> grid;
    const float GridCell = 4f;

    static (int, int) Key(float x, float z) => ((int)Mathf.Floor(x / GridCell), (int)Mathf.Floor(z / GridCell));

    public static void Reindex() => Index();
    static void Index()
    {
        cols = new List<Col>(); floors = new List<Col>();
        grid = new Dictionary<(int, int), List<int>>();
        foreach (var go in GameObject.Everything)
        {
            if (!go.activeInHierarchy) continue;
            if (go.GetComponent<Player>() != null || go.GetComponent<Enemy>() != null) continue;
            foreach (var c in go.components.OfType<Collider>().ToList())
            {
                if (!c.enabled || c is CharacterController) continue;
                var col = new Col { t = go.transform };
                float ext;
                var ls = go.transform.lossyScale;
                if (c is BoxCollider b)
                {
                    col.kind = 0; col.size = b.size; col.center = b.center;
                    ext = 0.5f * new Vector3(b.size.x * Mathf.Abs(ls.x), b.size.y * Mathf.Abs(ls.y), b.size.z * Mathf.Abs(ls.z)).magnitude + b.center.magnitude * Mathf.Max(Mathf.Abs(ls.x), Mathf.Abs(ls.z));
                }
                else
                {
                    col.kind = go.primitive == PrimitiveType.Sphere ? 1 : 2; // Unity: sphere -> SphereCollider, cylinder/capsule -> CapsuleCollider
                    ext = Mathf.Max(Mathf.Abs(ls.x), Mathf.Max(Mathf.Abs(ls.y), Mathf.Abs(ls.z))) * 1.1f;
                }
                // ground slabs, floors and anything the real CharacterController steps onto (step offset 0.4) never block
                var p = go.transform.position;
                if (col.kind == 0)
                {
                    float top = p.y + (b2(c).center.y + b2(c).size.y * 0.5f) * Mathf.Abs(ls.y);
                    if (top <= 0.42f && Mathf.Abs(go.transform.eulerAngles.x) < 1 && Mathf.Abs(go.transform.eulerAngles.z) < 1) { floors.Add(col); continue; }
                }
                int idx = cols.Count;
                cols.Add(col);
                var a = Key(p.x - ext, p.z - ext); var z = Key(p.x + ext, p.z + ext);
                for (int i = a.Item1; i <= z.Item1; i++)
                    for (int j = a.Item2; j <= z.Item2; j++)
                    {
                        if (!grid.TryGetValue((i, j), out var l)) grid[(i, j)] = l = new List<int>();
                        l.Add(idx);
                    }
            }
        }
    }
    static BoxCollider b2(Collider c) => (BoxCollider)c;

    static bool Inside(Col c, Vector3 w)
    {
        var t = c.t;
        if (c.kind == 0)
        {
            var l = t.InverseTransformPoint(w) - c.center;
            return Mathf.Abs(l.x) <= c.size.x * 0.5f && Mathf.Abs(l.y) <= c.size.y * 0.5f && Mathf.Abs(l.z) <= c.size.z * 0.5f;
        }
        var s = t.lossyScale;
        if (c.kind == 1) return (w - t.position).magnitude <= 0.5f * Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
        float r = 0.5f * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z)), h = Mathf.Max(Mathf.Abs(s.y), r);
        Vector3 up = t.TransformPoint(Vector3.up) - t.position; up = up.sqrMagnitude > 1e-6f ? up.normalized : Vector3.up;
        float along = Mathf.Clamp(Vector3.Dot(w - t.position, up), -(h - r), h - r);
        return (w - (t.position + up * along)).magnitude <= r;
    }

    // is there room for the player standing here?
    public static bool Free(Vector3 p)
    {
        if (!grid.TryGetValue(Key(p.x, p.z), out var l)) return true;
        foreach (var h in new[] { 0.6f, 1.3f })
            foreach (var o in new[] { Vector3.zero, new Vector3(PlayerR, 0, 0), new Vector3(-PlayerR, 0, 0), new Vector3(0, 0, PlayerR), new Vector3(0, 0, -PlayerR) })
            {
                var w = p + o + Vector3.up * h;
                foreach (var i in l) if (Inside(cols[i], w)) return false;
            }
        return true;
    }

    public static bool Reached(Vector3 p) => reach != null && reach.Contains(((int)Mathf.Round(p.x / Cell), (int)Mathf.Round(p.z / Cell)));
    static bool InBounds(Vector3 p)
    {
        var a = World.AreaAt(p);
        if (a != null) return !a.cave || (a.Clamp(p, PlayerR) - p).sqrMagnitude < 0.01f; // open side areas: the edge walls do the job
        if (Mathf.Abs(p.x) > World.HalfW + 30f) return false; // out past the side areas
        if (p.z < -12f || p.z > World.WorldEnd + 6f) return false;
        return true;
    }

    public class Result { public int cells, unsupported; public List<string> problems = new List<string>(); public int interactables, nodes; }

    // is there solid ground under this spot? (a collider just below the surface)
    public static bool Supported(Vector3 p)
    {
        foreach (var y in new[] { 0.08f, -0.03f, -0.15f })
        {
            var w = new Vector3(p.x, y, p.z);
            foreach (var f in floors) if (Inside(f, w)) return true;
        }
        return false;
    }

    static HashSet<(int, int)> reach;
    public static bool CanReach(Vector3 at, float range)
    {
        int rr = (int)Math.Ceiling(range / Cell);
        int cx = (int)Mathf.Round(at.x / Cell), cz = (int)Mathf.Round(at.z / Cell);
        for (int dx = -rr; dx <= rr; dx++)
            for (int dz = -rr; dz <= rr; dz++)
            {
                if (!reach.Contains((cx + dx, cz + dz))) continue;
                var p = new Vector3((cx + dx) * Cell, 0, (cz + dz) * Cell) - at; p.y = 0;
                if (p.magnitude < range - 0.05f) return true;
            }
        return false;
    }
    public static List<Vector3> ReachableCells(int every)
    {
        var l = new List<Vector3>(); int i = 0;
        foreach (var c in reach) if (i++ % every == 0) l.Add(new Vector3(c.Item1 * Cell, 0, c.Item2 * Cell));
        return l;
    }

    public static Result Run(IEnumerable<Vector3> starts)
    {
        Index();
        reach = new HashSet<(int, int)>();
        var q = new Queue<(int, int)>();
        (int, int) C(Vector3 p) => ((int)Mathf.Round(p.x / Cell), (int)Mathf.Round(p.z / Cell));
        Vector3 P((int, int) c) => new Vector3(c.Item1 * Cell, 0, c.Item2 * Cell);
        var startList = starts.ToList();
        var res = new Result();
        foreach (var s in startList)
        {
            // nudge onto a free cell if the start point itself is tight
            (int, int) best = C(s); bool ok = false;
            for (int r = 0; r <= 6 && !ok; r++)
                for (int dx = -r; dx <= r && !ok; dx++)
                    for (int dz = -r; dz <= r && !ok; dz++)
                    {
                        var c = (C(s).Item1 + dx, C(s).Item2 + dz);
                        if (Free(P(c)) && InBounds(P(c))) { best = c; ok = true; }
                    }
            if (!ok) { res.problems.Add($"start point {s} has no room to stand"); continue; }
            if (reach.Add(best)) q.Enqueue(best);
        }
        var dirs = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        while (q.Count > 0 && reach.Count < 3_000_000)
        {
            var c = q.Dequeue();
            var pc = P(c);
            var areaHere = World.AreaAt(pc);
            foreach (var d in dirs)
            {
                var n = (c.Item1 + d.Item1, c.Item2 + d.Item2);
                if (reach.Contains(n)) continue;
                var pn = P(n);
                var areaN = World.AreaAt(pn);
                if (areaN != areaHere && ((areaHere != null && areaHere.cave) || (areaN != null && areaN.cave))) continue; // can't walk into or out of an instanced place
                if (!InBounds(pn) || !Free(pn)) continue;
                reach.Add(n); q.Enqueue(n);
            }
        }
        res.cells = reach.Count;
        // ground under every walkable spot (a missing ground collider = you fall through the world)
        var holes = new List<Vector3>();
        int every = 0;
        foreach (var c in reach) { if (every++ % 3 != 0) continue; var pc = P(c); if (!Supported(pc)) holes.Add(pc); }
        res.unsupported = holes.Count;
        if (Environment.GetEnvironmentVariable("HOLES") != null) System.IO.File.WriteAllLines("/tmp/holes.txt", holes.Select(h => $"{h.x} {h.z}"));
        foreach (var h in holes.Take(6)) res.problems.Add($"no ground under ({h.x:0.0}, {h.z:0.0}){Where(h)}");

        bool CanUse(Vector3 at, float range, Func<Vector3, bool> wins)
        {
            int rr = (int)Math.Ceiling(range / Cell);
            var c0 = C(at);
            for (int dx = -rr; dx <= rr; dx++)
                for (int dz = -rr; dz <= rr; dz++)
                {
                    var c = (c0.Item1 + dx, c0.Item2 + dz);
                    if (!reach.Contains(c)) continue;
                    var p = P(c); var d = p - at; d.y = 0;
                    if (d.magnitude < range - 0.05f && wins(p)) return true;
                }
            return false;
        }

        var inters = Interactable.All.Where(i => i != null && i.gameObject.activeInHierarchy && i.Available).ToList();
        res.interactables = inters.Count;
        foreach (var it in inters)
        {
            var at = it.transform.position;
            bool used = CanUse(at, it.range, p =>
            {
                // the player picks the nearest one in range: make sure something else doesn't always win
                float mine = Flat(p - at);
                foreach (var o in inters) if (o != it && Flat(o.transform.position - p) < o.range && Flat(o.transform.position - p) < mine) return false;
                return true;
            });
            if (!used) res.problems.Add($"can't use: {it.GetType().Name} \"{Safe(it)}\" at ({at.x:0.0}, {at.z:0.0}){Where(at)}");
        }
        var nodes = ResourceNode.All.Where(n => n != null && n.gameObject.activeInHierarchy).ToList();
        res.nodes = nodes.Count;
        foreach (var n in nodes)
        {
            var at = n.transform.position;
            if (!CanUse(at, n.radius + 1.3f, p => !Obstacles.Blocked(p, at))) res.problems.Add($"can't gather: {n.name} ({n.res}) at ({at.x:0.0}, {at.z:0.0}){Where(at)}");
        }
        return res;
    }

    public static void Explain(Vector3 at)
    {
        Console.WriteLine($"   around ({at.x:0.0}, {at.z:0.0}):");
        for (int dz = 3; dz >= -3; dz--)
        {
            var line = "     ";
            for (int dx = -3; dx <= 3; dx++) { var p = at + new Vector3(dx, 0, dz); line += Free(p) ? (InBounds(p) ? ". " : "o ") : "# "; }
            Console.WriteLine(line);
        }
        if (grid.TryGetValue(Key(at.x, at.z), out var l))
            foreach (var i in l)
            {
                var c = cols[i]; var d = c.t.position - at; d.y = 0;
                if (d.magnitude < 4f) Console.WriteLine($"     {(c.kind == 0 ? "box" : c.kind == 1 ? "sphere" : "capsule")} {Path(c.t)} at ({c.t.position.x:0.0}, {c.t.position.y:0.0}, {c.t.position.z:0.0}) scale {c.t.lossyScale}");
            }
    }
    static string Path(Transform t) { var s = t.name; for (var p = t.parent; p != null && s.Length < 90; p = p.parent) s = p.name + "/" + s; return s; }

    static float Flat(Vector3 v) { v.y = 0; return v.magnitude; }
    static string Where(Vector3 p) { var a = World.AreaAt(p); return a != null ? " in " + a.id : $" zone {World.ZoneAt(p.z)}"; }
    static string Safe(Interactable i) { try { return i.Prompt; } catch { return i.name; } }

    // colliders low enough that the real CharacterController (step offset 0.4) could climb them, or use as a step
    public static void StepAudit()
    {
        var groups = new Dictionary<string, (int n, Vector3 at, float top)>();
        foreach (var go in GameObject.Everything)
        {
            if (!go.activeInHierarchy || go.GetComponent<Player>() != null || go.GetComponent<Enemy>() != null) continue;
            foreach (var c in go.components.OfType<Collider>())
            {
                if (!c.enabled || c is CharacterController) continue;
                float top;
                if (c is BoxCollider b)
                {
                    top = float.MinValue;
                    for (int k = 0; k < 8; k++)
                    {
                        var corner = b.center + Vector3.Scale(b.size * 0.5f, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                        top = Mathf.Max(top, go.transform.TransformPoint(corner).y);
                    }
                }
                else
                {
                    var ls = go.transform.lossyScale;
                    Vector3 up = go.transform.TransformPoint(Vector3.up) - go.transform.position;
                    float r = 0.5f * Mathf.Max(Mathf.Abs(ls.x), Mathf.Abs(ls.z));
                    top = go.transform.position.y + (go.primitive == PrimitiveType.Sphere ? 0.5f * Mathf.Max(Mathf.Abs(ls.x), Mathf.Abs(ls.y)) : Mathf.Abs(up.y) + r);
                }
                if (top <= 0.05f || top > 0.85f) continue;
                string path = go.name; var t = go.transform.parent;
                for (int d = 0; d < 3 && t != null; d++, t = t.parent) path = t.name + "/" + path;
                path = System.Text.RegularExpressions.Regex.Replace(path, @"\d+", "#");
                var key = $"{path} [{(c is BoxCollider ? "box" : go.primitive.ToString())}] top {Mathf.Round(top * 20) / 20:0.00}";
                groups[key] = groups.TryGetValue(key, out var g) ? (g.n + 1, g.at, g.top) : (1, go.transform.position, top);
            }
        }
        foreach (var kv in groups.OrderBy(k => k.Value.top)) Console.WriteLine($"  {kv.Value.n,4}x  {kv.Key}   e.g. ({kv.Value.at.x:0.0},{kv.Value.at.z:0.0})");
    }
}
