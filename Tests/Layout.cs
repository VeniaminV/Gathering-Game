using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// layout report: what stands where in each zone, which way doors face, and what's in the way
public static partial class Program
{
    static string Face(Vector3 d)
    {
        float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        string[] n = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        return n[((int)Mathf.Round(((a % 360) + 360) % 360 / 45f)) % 8];
    }

    struct OBox { public string name; public Vector3 c; public float hx, hz; public Transform t; }

    static List<OBox> ObstacleBoxes()
    {
        var f = typeof(Obstacles).GetField("boxes", BindingFlags.Static | BindingFlags.NonPublic);
        var list = (System.Collections.IList)f.GetValue(null);
        var res = new List<OBox>();
        foreach (var b in list)
        {
            var bt = b.GetType();
            var t = (Transform)bt.GetField("t").GetValue(b);
            if (t == null) continue;
            res.Add(new OBox { t = t, c = (Vector3)bt.GetField("wc").GetValue(b), hx = (float)bt.GetField("hx").GetValue(b), hz = (float)bt.GetField("hz").GetValue(b), name = t.name });
        }
        return res;
    }

    static string Owner(Transform t)
    {
        var w = t.GetComponentInParent<WalkIn>();
        if (w != null) return "walkin:" + w.id;
        for (var p = t; p != null; p = p.parent) if (p.parent != null && p.parent.name == "World") return p.name;
        return t.name;
    }

    // v0.38: the layout rules for the places that have been laid out by hand so far (camp + Overgrown Suburb).
    // Later zones join this list as they're redone.
    static void LayoutChecks()
    {
        var W = GameManager.I.world;
        var boxes = ObstacleBoxes();
        bool Hits(OBox b, Vector3 p, float r)
        {
            var l = b.t.InverseTransformPoint(p) - b.t.InverseTransformPoint(b.c);
            return Mathf.Abs(l.x) < b.hx + r && Mathf.Abs(l.z) < b.hz + r;
        }
        OBox HitAny(Vector3 p, float r, Transform except) => boxes.FirstOrDefault(b => b.t.gameObject.activeInHierarchy && (except == null || !b.t.IsChildOf(except)) && Hits(b, p, r));
        bool Redone(Vector3 p) => p.z < World.WorldEnd && Mathf.Abs(p.x) < World.HalfW + 1; // v0.40: every zone

        var walks = WalkIn.All.Where(w => w.shell != null && Redone(w.shell.root.position)).ToList();
        Check(walks.Count(w => w.id.StartsWith("maple")) == 7, $"layout: all 7 Maple Street houses are there ({walks.Count(w => w.id.StartsWith("maple"))})");
        foreach (var w in walks)
        {
            var s = w.shell; var root = s.root; var front = -root.forward;
            var pos = root.position;
            var door = root.TransformPoint(new Vector3(w.id.StartsWith("maple") ? 1.5f * s.mx : w.id == "hut" ? 1.8f : 0, 0, -s.D / 2));
            bool south = front.z < -0.5f;
            if (!World.InBase(pos)) Check(south || Vector3.Dot(front, new Vector3(-Mathf.Sign(pos.x), 0, 0)) > 0.7f, $"layout: {w.id}'s door faces the road or south (faces {Face(front)})");
            // a clear porch / approach pad in front of the door
            var pad = door + front * 1.8f;
            var hp = HitAny(pad, 0.6f, root);
            Check(hp.t == null, $"layout: {w.id} has a clear spot in front of its door ({pad}{(hp.t != null ? ", blocked by " + Owner(hp.t) : "")})");
            Check(!ResourceNode.All.Any(n => (n.transform.position - pad).magnitude < n.radius + 1f), $"layout: no tree or rock in front of {w.id}'s door");
            // the walk from the door to the road (or, facing south, out onto its lane) runs into nothing
            if (!World.InBase(pos))
            {
                var end = south ? door + front * 3f : new Vector3(Mathf.Sign(door.x) * 3.1f, 0, door.z);
                string hit = null;
                for (float t = 0.1f; t < 0.96f && hit == null; t += 0.04f)
                {
                    var q = Vector3.Lerp(door + front * 0.8f, end, t);
                    var hb = HitAny(q, 0.4f, root);
                    if (hb.t != null) hit = Owner(hb.t) + $" at {q}";
                }
                Check(hit == null, $"layout: {w.id}'s path out runs into nothing ({hit})");
            }
            // no other building in front of it, none overlapping it
            foreach (var o in walks)
            {
                if (o == w) continue;
                var d = o.shell.root.position - pos; d.y = 0;
                Check(!(d.magnitude < 22f && Vector3.Dot(d.normalized, front) > 0.75f), $"layout: {o.id} isn't standing in front of {w.id}'s door");
                if (string.CompareOrdinal(w.id, o.id) < 0)
                {
                    float rw = Mathf.Max(s.W, s.D) / 2, ro = Mathf.Max(o.shell.W, o.shell.D) / 2;
                    // the footprints (turned to world axes): overlapping boxes?
                    Vector3 Ext(Shell sh) { var a = sh.root.TransformDirection(new Vector3(sh.W / 2, 0, 0)); var b = sh.root.TransformDirection(new Vector3(0, 0, sh.D / 2)); return new Vector3(Mathf.Abs(a.x) + Mathf.Abs(b.x), 0, Mathf.Abs(a.z) + Mathf.Abs(b.z)); }
                    var ea = Ext(s); var eb = Ext(o.shell);
                    Check(Mathf.Abs(d.x) >= ea.x + eb.x + 0.8f || Mathf.Abs(d.z) >= ea.z + eb.z + 0.8f, $"layout: {w.id} and {o.id} don't overlap (and leave a gap)");
                }
            }
        }
        // landmarks (sites, the shed, caves) don't sit on houses
        foreach (var es in W.Root.GetComponentsInChildren<ExploreSite>(true).Where(x => Redone(x.transform.position)))
            foreach (var w in walks)
                Check(!w.Contains(es.transform.position, es.room + 0.5f), $"layout: {es.title} keeps clear of {w.id}");

        // v0.40, every zone past the Suburb: nothing solid on the road, nothing random in the kept-clear places
        foreach (var b in boxes.Where(b => b.t.gameObject.activeInHierarchy && b.c.z > World.ZoneLen + 1 && b.c.z < World.WorldEnd && Mathf.Abs(b.c.x) < World.HalfW))
        {
            string own = Owner(b.t);
            if (own.Contains("Gate") || own.Contains("gate") || b.t.GetComponentInParent<Vehicle>() != null) continue;
            Check(Mathf.Abs(b.c.x) - Mathf.Max(b.hx, b.hz) > World.RoadHalf[World.ZoneAt(b.c.z)] + 0.3f, $"layout: {own} at ({b.c.x:0.0}, {b.c.z:0.0}) keeps off the road");
        }
        foreach (var n in ResourceNode.All.Where(n => Redone(n.transform.position) && n.transform.position.z > World.ZoneLen && (n.transform.position - World.CraterCenter).magnitude > 7f))
            Check(!W.IsKeptOut(n.transform.position, 0f), $"layout: {n.name} at {n.transform.position} isn't on a road shoulder, lane, yard, pad, clearing or side-area way in");
        foreach (float gz2 in new[] { 140f, 210f, 280f })
        {
            int blocked = 0;
            for (float x = -6; x <= 6; x += 1f) for (float z = gz2 - 12; z <= gz2 - 2; z += 1f) if (HitAny(new Vector3(x, 0, z), 0.5f, null).t != null) blocked++;
            Check(blocked <= 6, $"layout: the boss clearing south of the gate at z {gz2} is open ({blocked} blocked metres)");
            Check(!ResourceNode.All.Any(n => Mathf.Abs(n.transform.position.x) < 9 && n.transform.position.z > gz2 - 13 && n.transform.position.z < gz2 - 1), $"layout: no tree or rock in the boss clearing at z {gz2}");
        }
        // every travel tower: a clear pad on its road side, nothing growing or waiting on it
        for (int z = 1; z < World.ZoneCount; z++)
        {
            var pad = World.TowerPad(z);
            var hb = HitAny(pad, 1.2f, null);
            Check(hb.t == null, $"layout: the zone {z} tower pad is clear ({(hb.t != null ? Owner(hb.t) : "")})");
            Check(!ResourceNode.All.Any(n => (n.transform.position - pad).magnitude < n.radius + 1.8f), $"layout: no tree or rock on the zone {z} tower pad");
            Check(!Enemy.All.Any(e => (e.transform.position - pad).magnitude < 4f), $"layout: no enemy waits on the zone {z} tower pad");
            Check((W.Root.GetComponentsInChildren<TravelTower>(true).First(t => t.zone == z).transform.position - World.TowerSpots[z]).magnitude < 0.1f, $"layout: the zone {z} tower is on its lot");
        }
        foreach (var (name, c) in new[] { ("Metro truck pad", World.MetroPad), ("Crystal Mine truck pad", World.CrystalMinePad) })
        {
            var hb = HitAny(c, 1.6f, null);
            Check(hb.t == null, $"layout: the {name} is clear ({(hb.t != null ? Owner(hb.t) : "")})");
            Check(!ResourceNode.All.Any(n => (n.transform.position - c).magnitude < n.radius + 2f), $"layout: no tree or rock on the {name}");
            Check(!Enemy.All.Any(e => (e.transform.position - c).magnitude < 4f), $"layout: no enemy waits on the {name}");
        }
        // dens: a clean circle round the hoard
        foreach (var d in Den.All.Where(d => Redone(d.transform.position)))
        {
            Check(!ResourceNode.All.Any(n => (n.transform.position - d.transform.position).magnitude < 3.5f), $"layout: den {d.id} has no tree or rock pinching its fight circle");
            int solid = 0;
            for (int k = 0; k < 16; k++) { float a = k * 22.5f * Mathf.Deg2Rad; var q = d.transform.position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 4.5f; if (HitAny(q, 0.4f, d.transform).t != null) solid++; }
            Check(solid <= 3, $"layout: den {d.id}'s fight circle is mostly open ({solid}/16 blocked)");
        }
        // lanes, streets and trails (main world, the Coast, the expedition maps): walkable from end to end
        var allLanes = World.Lanes.Select(b => (b, "lane")).Concat(World.CoastLanes.Select(b => (b, "Coast street"))).Concat(World.ExpLanes.Select(b => (b, "expedition trail")));
        foreach (var (b, what) in allLanes)
        {
            bool alongX = b.x1 - b.x0 > b.z1 - b.z0;
            string hit = null;
            for (float t = 0.02f; t <= 0.98f && hit == null; t += 0.02f)
            {
                var q = alongX ? new Vector3(Mathf.Lerp(b.x0, b.x1, t), 0, (b.z0 + b.z1) / 2) : new Vector3((b.x0 + b.x1) / 2, 0, Mathf.Lerp(b.z0, b.z1, t));
                var hb = HitAny(q, 0.5f, W.Root.GetComponentInChildren<Vehicle>(true)?.transform);
                if (hb.t != null && !Owner(hb.t).StartsWith("Junk") && hb.t.GetComponentInParent<ExploreSite>() == null && hb.t.GetComponentInParent<Debris>() == null) hit = Owner(hb.t) + $" at ({q.x:0.0}, {q.z:0.0})";
                else if (ResourceNode.All.Any(n => (n.transform.position - q).magnitude < n.radius + 0.5f)) hit = $"a tree or rock at ({q.x:0.0}, {q.z:0.0})";
            }
            Check(hit == null, $"layout: {what} ({b.x0:0}..{b.x1:0}, {b.z0:0}..{b.z1:0}) is walkable end to end ({hit})");
        }
        // v0.42: the truck (radius 1.15) can drive from the road to every truck pad and tower pad in each zone
        {
            const float TR = 1.15f, cell = 0.5f;
            var truckPads = new List<(string, Vector3)> { ("camp truck pad", Vehicle.HomeSpot), ("Old Mine pad", World.MinePad), ("gas station spur", World.SiteFixed[0].c - new Vector3(World.SiteFixed[0].room + 1.8f, 0, 0)),
                ("Metro pad", World.MetroPad), ("Crystal Mine pad", World.CrystalMinePad), ("the back street", new Vector3(World.BackStreetX, 0, 190f)), ("the rail yard street", new Vector3(26f, 0, 166f)) };
            for (int z = 1; z < World.ZoneCount; z++) truckPads.Add(($"zone {z} tower pad", World.TowerPad(z)));
            var truck = W.Root.GetComponentInChildren<Vehicle>(true)?.transform;
            for (int zone = 0; zone < World.ZoneCount; zone++)
            {
                float z0 = zone * World.ZoneLen + 0.5f, z1 = (zone + 1) * World.ZoneLen - 0.5f;
                var near = boxes.Where(b => b.t.gameObject.activeInHierarchy && (truck == null || !b.t.IsChildOf(truck)) && b.c.z > z0 - 8 && b.c.z < z1 + 8 && !Owner(b.t).StartsWith("Gate")).ToList();
                bool Free(int ix, int iz)
                {
                    var p = new Vector3(ix * cell, 0, iz * cell);
                    if (Mathf.Abs(p.x) > World.HalfW - TR || p.z < z0 || p.z > z1) return false;
                    foreach (var b in near) if (Hits(b, p, TR)) return false;
                    return true;
                }
                var seen = new HashSet<(int, int)>(); var q = new Queue<(int, int)>();
                var start = (0, (int)Mathf.Round((zone == 0 ? World.BaseCenter.z + World.BaseHalfZ + 3f : zone * World.ZoneLen + 4f) / cell));
                if (Free(start.Item1, start.Item2)) { seen.Add(start); q.Enqueue(start); }
                while (q.Count > 0)
                {
                    var (cx, cz) = q.Dequeue();
                    foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        var n = (cx + dx, cz + dz);
                        if (seen.Contains(n) || !Free(n.Item1, n.Item2)) continue;
                        seen.Add(n); q.Enqueue(n);
                    }
                }
                foreach (var (name, at) in truckPads.Where(pp => World.ZoneAt(pp.Item2.z) == zone))
                {
                    bool ok = false;
                    int r = 3;
                    for (int dx = -r; dx <= r && !ok; dx++) for (int dz = -r; dz <= r && !ok; dz++) ok = seen.Contains(((int)Mathf.Round(at.x / cell) + dx, (int)Mathf.Round(at.z / cell) + dz));
                    Check(ok, $"layout: the truck can drive from the road to the {name}");
                }
            }
        }
        // the Coast: both rows of harbor houses open onto Harbor Street (none faces another's back yard)
        float street = World.CoastLanes.Count > 1 ? (World.CoastLanes[1].z0 + World.CoastLanes[1].z1) / 2 : 0;
        foreach (Transform h in W.Root) if (h.name.StartsWith("Harbor house"))
        {
            var front = h.forward; // the HarborHouse / NetShed models' door is on +z (v0.41: the blocks' too)
            Check(Mathf.Sign(street - h.position.z) == Mathf.Sign(front.z) && Mathf.Abs(front.z) > 0.9f, $"layout: {h.name}'s door faces Harbor Street");
            var doorBlock = h.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => Mathf.Abs(r.transform.localScale.x - 1f) < 0.01f && Mathf.Abs(r.transform.localScale.y - 2f) < 0.01f && r.transform.localScale.z < 0.1f);
            Check(doorBlock != null && Vector3.Dot(doorBlock.transform.position - h.position, front) > 2f, $"layout: {h.name}'s block door is on the same side as the model's");
        }

        // nothing parked or growing on the main road, its sidewalks or the Maple Street front yards
        foreach (var b in boxes.Where(b => b.t.gameObject.activeInHierarchy && Mathf.Abs(b.c.x) < World.HalfW && !World.InBase(b.c) && b.c.z > World.BaseCenter.z + World.BaseHalfZ && b.c.z < World.ZoneLen - 1.5f))
            Check(Mathf.Abs(b.c.x) - Mathf.Max(b.hx, b.hz) > 4.4f || b.t.GetComponentInParent<Vehicle>() != null, $"layout: {Owner(b.t)} at ({b.c.x:0.0}, {b.c.z:0.0}) keeps off the road and sidewalk");
        foreach (var n in ResourceNode.All.Where(n => Redone(n.transform.position) && n.transform.position.z < World.ZoneLen && !World.InBase(n.transform.position)))
            Check(Mathf.Abs(n.transform.position.x) > World.MapleX + 3.4f || n.transform.position.z < World.BaseCenter.z + World.BaseHalfZ, $"layout: {n.name} at {n.transform.position} isn't in Maple Street's front yards or on the road");

        // the Alpha Wolf fights you in the open: the street between the two rows, south of the gate
        float gz = World.ZoneLen;
        foreach (var n in ResourceNode.All) Check(!(Mathf.Abs(n.transform.position.x) < World.MapleX - 3.4f && n.transform.position.z > gz - 14 && n.transform.position.z < gz), $"layout: the Alpha Wolf's clearing has no {n.name} in it");
        int stuck = 0;
        for (float x = -World.MapleX + 4f; x <= World.MapleX - 4f; x += 1f)
            for (float z = gz - 12; z <= gz - 3; z += 1f)
                { var hb = HitAny(new Vector3(x, 0, z), 0.5f, null); if (hb.t != null) { stuck++; if (verbose) Console.WriteLine($"    clearing blocked at {x},{z} by {Owner(hb.t)}"); } }
        Check(stuck <= 8, $"layout: the Alpha Wolf's clearing is open, a few posts at most ({stuck} blocked metres)");

        // the camp's fence ring snaps all the way round: nothing standing on it
        var ringBlocked = new List<Vector3>();
        float step = 2.05f, ex = World.BaseHalfX - 1.6f, ez = World.BaseHalfZ - 1.6f;
        var ring = new List<Vector3>();
        for (float x = -ex; x <= ex + 0.01f; x += step) foreach (int sz in new[] { -1, 1 }) if (Mathf.Abs(x) > 3.2f) ring.Add(World.BaseCenter + new Vector3(x, 0, sz * ez));
        for (float z = -ez + step; z <= ez - step + 0.01f; z += step) foreach (int sx in new[] { -1, 1 }) ring.Add(World.BaseCenter + new Vector3(sx * ex, 0, z));
        foreach (var p in ring) if (!W.CanPlaceDecor(p)) ringBlocked.Add(p);
        Check(ringBlocked.Count == 0, $"layout: every piece of the camp fence ring has room ({ringBlocked.Count} blocked: {string.Join(" ", ringBlocked.Take(6))})");

        // truck pads: the one outside camp and the Old Mine's are clear, with nothing growing or waiting on them
        var mine = W.Root.GetComponentsInChildren<CaveDoor>(true).FirstOrDefault(c => c.enter && c.area.id == "oldmine");
        var pads = new List<(string, Vector3, float)> { ("camp truck pad", Vehicle.HomeSpot, 2f) };
        if (mine != null) pads.Add(("Old Mine truck pad", new Vector3(-(World.HalfW - 2.2f) + 6.3f, 0, 25f), 2f));
        foreach (var (name, c, r) in pads)
        {
            var hb = HitAny(c, r, W.Root.GetComponentInChildren<Vehicle>(true)?.transform);
            Check(hb.t == null, $"layout: {name} is free of walls ({(hb.t != null ? Owner(hb.t) : "")})");
            Check(!ResourceNode.All.Any(n => (n.transform.position - c).magnitude < r + n.radius + 0.5f), $"layout: no tree or rock on the {name}");
            Check(!Enemy.All.Any(e => (e.transform.position - c).magnitude < r + 3f), $"layout: no enemy waits on the {name}");
        }
        // the back lane and the gas station spur: walkable end to end
        foreach (var (a, b, what) in new[] { (new Vector3(-4.8f, 0, World.LaneZ), new Vector3(World.LaneX, 0, World.LaneZ), "the lane off the road"), (new Vector3(World.LaneX, 0, 28f), new Vector3(World.LaneX, 0, 58f), "the back lane"),
                                              (Vehicle.HomeSpot + new Vector3(2.4f, 0, 1.5f), World.SiteFixed[0].c - new Vector3(World.SiteFixed[0].room + 1.6f, 0, 0), "the gas station spur (up to its junk ring)") })
        {
            string hit = null;
            for (float t = 0; t <= 1.001f && hit == null; t += 0.02f)
            {
                var q = Vector3.Lerp(a, b, t);
                var hb = HitAny(q, 0.9f, W.Root.GetComponentInChildren<Vehicle>(true)?.transform);
                if (hb.t != null) hit = Owner(hb.t) + $" at {q}";
                else if (ResourceNode.All.Any(n => (n.transform.position - q).magnitude < n.radius + 0.9f)) hit = $"a tree or rock at {q}";
            }
            Check(hit == null, $"layout: {what} is clear all the way ({hit})");
        }
    }

    static int Layout()
    {
        var gmGo = new GameObject("Game");
        GameObject.RunLifecycle = true;
        gmGo.AddComponent<GameManager>();
        GameManager.I.SetFlag("intro"); GameManager.I.SetFlag("customized");
        Frames(5);
        var W = GameManager.I.world;
        var boxes = ObstacleBoxes();
        int issues = 0;
        void Issue(string s) { issues++; Console.WriteLine("    ! " + s); }

        bool Blocked(Vector3 p, float r, Transform except)
        {
            foreach (var b in boxes)
            {
                if (except != null && (b.t.IsChildOf(except))) continue;
                if (!b.t.gameObject.activeInHierarchy) continue;
                var l = b.t.InverseTransformPoint(p) - b.t.InverseTransformPoint(b.c);
                if (Mathf.Abs(l.x) < b.hx + r && Mathf.Abs(l.z) < b.hz + r) return true;
            }
            return false;
        }

        bool Blocked1(OBox b, Vector3 p, float r)
        {
            var l = b.t.InverseTransformPoint(p) - b.t.InverseTransformPoint(b.c);
            return Mathf.Abs(l.x) < b.hx + r && Mathf.Abs(l.z) < b.hz + r;
        }
        var caveDump = Environment.GetEnvironmentVariable("CAVEMAP"); // v0.45: each carved cave's grid + what's in it, for a picture
        if (caveDump != null)
        {
            Sweep.Reindex();
            foreach (var a in World.Areas.Where(x => x.layout != null || !x.cave || x.id.StartsWith("exp_")))
            {
                var L = a.layout;
                int nx = L != null ? L.nx : Mathf.RoundToInt(a.x1 - a.x0), nz = L != null ? L.nz : Mathf.RoundToInt(a.z1 - a.z0);
                var o = new List<string> { $"{a.id}\t{(L != null ? L.x0 : a.x0)}\t{(L != null ? L.z0 : a.z0)}\t{nx}\t{nz}" };
                for (int j = 0; j < nz; j++)
                {
                    var row = new char[nx];
                    for (int i = 0; i < nx; i++) row[i] = L != null ? (L.OpenCell(i, j) ? '.' : '#') : (Sweep.Free(new Vector3(a.x0 + i + 0.5f, 0, a.z0 + j + 0.5f)) ? '.' : '#');
                    o.Add(new string(row));
                }
                foreach (var n in ResourceNode.All.Where(n => a.Contains(n.transform.position))) o.Add($"node	{n.transform.position.x}	{n.transform.position.z}	{n.res}");
                foreach (var it in Interactable.All.Where(i => a.Contains(i.transform.position))) o.Add($"use	{it.transform.position.x}	{it.transform.position.z}	{it.GetType().Name}");
                foreach (var e in Enemy.All.Where(e => a.Contains(e.transform.position))) o.Add($"enemy	{e.transform.position.x}	{e.transform.position.z}	{e.kind}");
                foreach (var c in W.Root.GetComponentsInChildren<BoxCollider>().Where(c => a.Contains(c.transform.position) && c.transform.parent?.name != "rock" && c.size.y > 0.3f && !c.name.StartsWith("Cave floor") && !c.name.StartsWith("Ground") && Vector3.Scale(c.size, c.transform.lossyScale).x < 30f))
                { var bc = c.transform.TransformPoint(c.center); var sz = Vector3.Scale(c.size, c.transform.lossyScale); o.Add($"solid	{bc.x}	{bc.z}	{sz.x}	{sz.z}	{c.transform.eulerAngles.y}"); }
                foreach (var rk in World.CaveRocks.Where(r => a.Contains(new Vector3(r.x, 0, r.y)))) o.Add($"boulder	{rk.x}	{rk.y}	{rk.z}	{rk.w}");
                System.IO.File.WriteAllLines(System.IO.Path.Combine(caveDump, a.id + ".tsv"), o);
            }
        }
        var dump = Environment.GetEnvironmentVariable("PLAN");
        if (dump != null)
        {
            var o = new List<string>();
            foreach (var m in World.MapRoads) o.Add($"road\t{m.x}\t{m.z}\t{m.w}\t{m.d}\t0\t-");
            foreach (var b in boxes.Where(b => b.t.gameObject.activeInHierarchy))
            {
                var ang = b.t.eulerAngles.y;
                o.Add($"{(b.t.GetComponentInParent<WalkIn>() != null ? "walk" : "box")}\t{b.c.x}\t{b.c.z}\t{b.hx * 2}\t{b.hz * 2}\t{ang}\t{Owner(b.t).Replace('\t', ' ')}");
            }
            foreach (var n in ResourceNode.All) o.Add($"node\t{n.transform.position.x}\t{n.transform.position.z}\t{n.radius}\t{n.res}\t0\t-");
            foreach (var w in WalkIn.All.Where(w => w.shell != null)) { var f = -w.shell.root.forward; var d = w.shell.root.position + f * (w.shell.D / 2); o.Add($"door\t{d.x}\t{d.z}\t{f.x}\t{f.z}\t0\t{w.id}"); }
            foreach (var es in W.Root.GetComponentsInChildren<ExploreSite>(true)) o.Add($"site\t{es.transform.position.x}\t{es.transform.position.z}\t{es.room}\t0\t0\t{es.title}");
            foreach (var cd in W.Root.GetComponentsInChildren<CaveDoor>(true).Where(c => c.enter)) o.Add($"cave\t{cd.transform.position.x}\t{cd.transform.position.z}\t0\t0\t0\t{cd.area.name}");
            foreach (var n in W.Root.GetComponentsInChildren<NotePickup>(true)) o.Add($"note\t{n.transform.position.x}\t{n.transform.position.z}\t0\t0\t0\t{n.title}");
            o.Add($"truck\t{Vehicle.HomeSpot.x}\t{Vehicle.HomeSpot.z}\t0\t0\t0\t-");
            System.IO.File.WriteAllLines(dump, o);
        }
        Console.WriteLine("ROADS (centre x, z, width x length)");
        foreach (var m in World.MapRoads) Console.WriteLine($"  ({m.x,6:0.0},{m.z,6:0.0})  {m.w:0.0} x {m.d:0.0}");

        // walk-ins
        var walks = WalkIn.All.Where(w => w.shell != null).ToList();
        Console.WriteLine("\nWALK-IN BUILDINGS (centre, size, door facing, door point)");
        foreach (var w in walks.OrderBy(w => w.transform.position.z))
        {
            var s = w.shell; var root = s.root;
            var front = -root.forward;
            var door = root.position + front * (s.D / 2);
            var pos = root.position;
            Console.WriteLine($"  z{World.ZoneAt(pos.z)} {w.id,-14} ({pos.x,6:0.0},{pos.z,6:0.0})  {s.W:0.0}x{s.D:0.0}  faces {Face(front),-2}  door ({door.x:0.0},{door.z:0.0})");
            // faces the road (x=0) or south?
            var toRoad = new Vector3(-Mathf.Sign(pos.x), 0, 0);
            if (Mathf.Abs(pos.x) < 100 && Vector3.Dot(front, toRoad) < 0.3f && front.z > -0.5f) Issue($"{w.id}: door faces {Face(front)}, away from the road");
            // clear approach pad 2.5 m out from the door
            var pad = door + front * 2.2f;
            if (Blocked(pad, 0.7f, root)) Issue($"{w.id}: something stands right in front of the door ({pad.x:0.0},{pad.z:0.0})");
            // the walk from the door to the road: does it run into anything?
            var roadPt = new Vector3(Mathf.Sign(door.x) * 3.1f, 0, door.z);
            if (front.z < -0.5f) roadPt = door + front * 3f; // faces south onto its own lane
            for (float t = 0.1f; t < 0.95f; t += 0.05f)
            {
                var q = Vector3.Lerp(door + front * 0.8f, roadPt, t);
                var hit = boxes.FirstOrDefault(b => b.t.gameObject.activeInHierarchy && !b.t.IsChildOf(root) && Blocked1(b, q, 0.4f));
                if (hit.t != null) { Issue($"{w.id}: its path to the road runs into {Owner(hit.t)} at ({q.x:0.0},{q.z:0.0})"); break; }
            }
            // another building in front within 10 m (stacked behind)
            foreach (var o in walks)
            {
                if (o == w) continue;
                var d = o.shell.root.position - pos; d.y = 0;
                if (d.magnitude < 22f && Vector3.Dot(d.normalized, front) > 0.75f) Issue($"{w.id}: {o.id} sits in front of its door ({d.magnitude:0.0} m)");
                if (Mathf.Abs(d.x) < (s.W + o.shell.W) / 2 * 0.9f && Mathf.Abs(d.z) < (s.D + o.shell.D) / 2 * 0.9f && string.CompareOrdinal(w.id, o.id) < 0) Issue($"{w.id} overlaps {o.id}");
            }
        }

        // big solid things in the main world (not walk-ins), by owner
        Console.WriteLine("\nSOLID LANDMARKS (owner, centre, half size)");
        var big = boxes.Where(b => Mathf.Abs(b.c.x) < 60 && b.hx * b.hz > 2.5f && b.t.GetComponentInParent<WalkIn>() == null).GroupBy(b => Owner(b.t) + "@" + Mathf.Round(b.c.x) + "," + Mathf.Round(b.c.z)).Select(g => g.First()).OrderBy(b => b.c.z).ToList();
        foreach (var b in big) Console.WriteLine($"  z{World.ZoneAt(b.c.z)} {Owner(b.t),-26} ({b.c.x,6:0.0},{b.c.z,6:0.0})  {b.hx * 2:0.0}x{b.hz * 2:0.0}");

        // what's on the road
        Console.WriteLine("\nTHINGS ON OR AT THE EDGE OF THE MAIN ROAD");
        foreach (var b in boxes)
        {
            if (!b.t.gameObject.activeInHierarchy || b.c.z < -4 || b.c.z > World.WorldEnd || Mathf.Abs(b.c.x) > 40) continue;
            int z = World.ZoneAt(b.c.z);
            float half = new[] { 3f, 2f, 4f, 2f, 1.5f }[z] + 1.2f;
            if (Mathf.Abs(b.c.x) - Mathf.Max(b.hx, b.hz) < half && !World.InBase(b.c) && !b.t.name.Contains("blocker") && Owner(b.t) != "Gate Forest" && !Owner(b.t).StartsWith("Gate"))
                Issue($"{Owner(b.t)} ({b.c.x:0.0},{b.c.z:0.0}) is within {half:0.0} m of the road centre");
        }

        Console.WriteLine("\nPLACES");
        foreach (var es in W.Root.GetComponentsInChildren<ExploreSite>(true)) Console.WriteLine($"  site   {es.title,-22} ({es.transform.position.x,6:0.0},{es.transform.position.z,6:0.0}) room {es.room:0.0}");
        foreach (var tt in W.Root.GetComponentsInChildren<TravelTower>(true))
        {
            var p = tt.transform.position;
            Console.WriteLine($"  tower  zone {tt.zone,-17} ({p.x,6:0.0},{p.z,6:0.0})");
            if (Blocked(p + new Vector3(-Mathf.Sign(p.x) * 3f, 0, 0), 1.2f, tt.transform)) Issue($"tower {tt.zone}: no clear pad on its road side");
        }
        foreach (var g in W.gates) Console.WriteLine($"  gate   {g.boss,-22} (z {g.transform.position.z:0})");
        foreach (var d in Den.All) Console.WriteLine($"  den    {d.title + " " + d.id,-22} ({d.transform.position.x,6:0.0},{d.transform.position.z,6:0.0}) r {d.radius}");
        foreach (var cd in W.Root.GetComponentsInChildren<CaveDoor>(true).Where(c => c.enter && Mathf.Abs(c.transform.position.x) < 60))
        {
            var p = cd.transform.position;
            Console.WriteLine($"  cave   {cd.area.name,-22} ({p.x,6:0.0},{p.z,6:0.0})");
        }
        foreach (var a in World.Areas.Where(a => !a.cave)) Console.WriteLine($"  side   {a.name,-22} x {a.x0:0}..{a.x1:0}, z {a.z0:0}..{a.z1:0}");
        foreach (var r in W.Root.GetComponentsInChildren<RuinBuilding>(true)) Console.WriteLine($"  camp   {r.title,-22} ({r.transform.position.x,6:0.0},{r.transform.position.z,6:0.0}) faces {Face(r.transform.forward)}");

        // gate boss clearings: how open is the 14 x 10 m south of each gate
        Console.WriteLine("\nGATE CLEARINGS (solid things in the 16 x 12 m south of each gate)");
        foreach (var g in W.gates)
        {
            float gz = g.transform.position.z + 2;
            var inside = boxes.Where(b => b.t.gameObject.activeInHierarchy && Mathf.Abs(b.c.x) < 8 + b.hx && b.c.z < gz - 1.5f && b.c.z > gz - 13 - b.hz && !Owner(b.t).StartsWith("Gate")).Select(b => Owner(b.t)).Distinct().ToList();
            Console.WriteLine($"  {g.boss,-12} {inside.Count} : {string.Join(", ", inside.Take(8))}");
        }
        Console.WriteLine($"\n{issues} layout issues (whole world)\n\nchecks for the zones laid out so far:");
        verbose = Environment.GetEnvironmentVariable("V") != null;
        LayoutChecks();
        Console.WriteLine($"{passes} passed, {fails} failed");
        return fails == 0 ? 0 : 1;
    }
}
