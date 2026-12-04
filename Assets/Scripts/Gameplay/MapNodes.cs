using System;
using System.Collections.Generic;
using UnityEngine;

// the world map (v0.22): every place you can go, pinned onto the illustrated map (Resources/WorldMap.jpg).
// `at` is where the pin sits on the picture (0..1, from the bottom-left), so a new picture only needs new numbers
// (the developer menu can drag pins around and copy the numbers out).
public enum PinKind { Camp, Place, Cave, Site, Side, Gate, Expedition, Dungeon, Event, Coast }

public class MapNode
{
    public string id, name, blurb;
    public int zone;               // 0-4 = road zones, 5 = the Coast, -1 = off the road (expeditions)
    public Vector2 at;
    public PinKind kind;
    public Res[] loot = new Res[0];
    public string extra;           // boss / keycard / who's there
    public Func<Vector3?> where;   // where in the world (null: you can't walk there, e.g. expeditions)
    public Func<bool> found;       // shows its name and can be travelled to
    public Func<bool> done;        // a tick on the pin (boss beaten, site searched...)
    public ExpeditionDef exp;
}

public static class MapNodes
{
    public static readonly string[] Danger = { "Safe", "Easy", "Normal", "Tough", "Dangerous", "Dangerous" };
    public static readonly List<MapNode> All = new List<MapNode>();
    static GameManager G => GameManager.I;

    public static MapNode Get(string id) => All.Find(n => n.id == id);

    public static void Build()
    {
        All.Clear();
        // ---- Zone 1: the Overgrown Suburb
        Add("camp", "Maple Street Camp", 0, 0.238f, 0.095f, PinKind.Camp, "Home. The Stash, the stations, the people.", null, () => G.world.Spot("radio") + new Vector3(0, 0, -2.5f), () => true, null, Res.Wood, Res.Stone);
        Add("maple", "Maple Street houses", 0, 0.375f, 0.155f, PinKind.Place, "Seven houses to search. Ellie's diary pages are in here somewhere.", null, () => WalkInDoor("maple0"), () => true, null, Res.Wood, Res.Scrap);
        Add("oldmine", "Old Mine", 0, 0.110f, 0.170f, PinKind.Cave, "A dark mine west of camp. Iron and coal inside.", "Red keycard vault", () => CaveDoor("oldmine"), () => Cave("oldmine"), null, Res.Iron, Res.Coal, Res.Stone);
        Add("gas", "Old Gas Station", 0, 0.547f, 0.145f, PinKind.Site, "Ringed with scrap and rubble, crates inside. Clear a pile to get in.", null, () => SiteDoor("gas"), () => Site("gas"), () => Site("gas"), Res.Scrap, Res.Wood);
        Add("orchard", "Old Orchard", 0, 0.647f, 0.090f, PinKind.Side, "Fruit trees and bushes off the east side of the road.", "Nell the cook", () => AreaSpot("orchard"), () => SideArea("orchard"), null, Res.Wood, Res.Fiber);
        // ---- Zone 2: the Whispering Forest
        Gate(1, 0.502f, 0.288f, "Fallen logs across the river bridge");
        Add("cabins", "Ranger's cabin", 1, 0.200f, 0.335f, PinKind.Place, "The ranger's and the hunter's cabins in the woods.", null, () => WalkInDoor("ranger"), () => Visited("ranger"), null, Res.Wood, Res.Fiber);
        Add("quarry", "Old Quarry", 1, 0.700f, 0.285f, PinKind.Site, "A stone pit full of old machinery.", null, () => SiteDoor("quarry"), () => Site("quarry"), () => Site("quarry"), Res.Stone, Res.Iron);
        Add("deepwoods", "Deep Woods", 1, 0.885f, 0.320f, PinKind.Side, "Huge pines and a wolf den.", "Kai the mapmaker · a hurt dog", () => AreaSpot("deepwoods"), () => SideArea("deepwoods"), () => G.S.dogState > 0, Res.Wood, Res.Iron, Res.Fiber);
        // ---- Zone 3: the City Ruins
        Gate(2, 0.548f, 0.378f, "A wall of rubble where the road meets the city");
        Add("apartments", "Apartment blocks", 2, 0.355f, 0.505f, PinKind.Place, "Tall ruins on the west side of the city.", null, () => World.ZoneEntry(2) + new Vector3(-6, 0, 16), () => G.S.zonesUnlocked > 2, null, Res.Scrap, Res.Stone);
        Add("store", "Corner Store & Pharmacy", 2, 0.506f, 0.355f, PinKind.Place, "Two shops still worth searching.", null, () => WalkInDoor("store"), () => Visited("store") || Visited("pharmacy"), null, Res.Scrap);
        Add("crater", "Meteor Crater", 2, 0.560f, 0.470f, PinKind.Place, "Where it landed. The crystal is still alive in there.", null, () => World.CraterCenter + new Vector3(0, 0, -12.5f), () => G.S.zonesUnlocked > 2, null, Res.Crystal);
        Add("railyard", "Rail Yard", 2, 0.655f, 0.400f, PinKind.Side, "Rusting trains and freight crates.", null, () => AreaSpot("railyard"), () => SideArea("railyard"), null, Res.Scrap, Res.Copper, Res.Iron);
        Add("junkyard", "Junkyard", 2, 0.733f, 0.452f, PinKind.Site, "Mountains of scrap, ringed with wrecks and junk.", null, () => SiteDoor("junkyard"), () => Site("junkyard"), () => Site("junkyard"), Res.Scrap, Res.Copper);
        Add("metro", "Metro Tunnels", 2, 0.703f, 0.525f, PinKind.Cave, "Dark tunnels under the city.", "Green keycard vault · Priya the nurse", () => CaveDoor("metro"), () => Cave("metro"), null, Res.Copper, Res.Scrap);
        // ---- Zone 4: the Frozen Research Station
        Gate(3, 0.536f, 0.560f, "A wall of living crystal on the north road");
        Add("hut", "Research hut", 3, 0.540f, 0.650f, PinKind.Place, "Dr. Ilse's old station, buried in snow.", null, () => WalkInDoor("hut"), () => Visited("hut"), null, Res.Scrap, Res.Crystal);
        Add("plane", "Crashed Cargo Plane", 3, 0.625f, 0.648f, PinKind.Site, "A cargo plane in the snow, crates still in the hold.", null, () => SiteDoor("plane"), () => Site("plane"), () => Site("plane"), Res.Scrap, Res.Iron);
        Add("glacier", "Glacier Field", 3, 0.700f, 0.728f, PinKind.Side, "Ice cliffs, coal seams and frost wolves.", null, () => AreaSpot("glacier"), () => SideArea("glacier"), null, Res.Stone, Res.Iron, Res.Coal);
        Add("lake", "Frozen Lake", 3, 0.390f, 0.625f, PinKind.Place, "An ice hole for fishing.", null, () => IceHole(), () => G.S.zonesUnlocked > 3, null, Res.Wood);
        // ---- Zone 5: the Crystal Hollow
        Gate(4, 0.476f, 0.700f, "Solid ice on the road to the Hollow");
        Add("grotto", "Crystal Grotto", 4, 0.435f, 0.862f, PinKind.Site, "A crystal cave site, glowing purple.", null, () => SiteDoor("grotto"), () => Site("grotto"), () => Site("grotto"), Res.Crystal, Res.Gold);
        Add("crystalmine", "Crystal Mine", 4, 0.595f, 0.822f, PinKind.Cave, "Crystal and gold, deep underground.", "Blue keycard vault", () => CaveDoor("crystalmine"), () => Cave("crystalmine"), null, Res.Crystal, Res.Gold);
        Add("heart", "The Crystal Heart", 4, 0.495f, 0.892f, PinKind.Gate, "The center of it all.", "Boss: the Crystal Heart", () => World.HeartCenter + new Vector3(0, 0, -12), () => G.S.zonesUnlocked > 4, () => G.HasFlag("boss_Heart"), Res.Crystal);
        // ---- The Coast (Act VI)
        Add("harbor", "Harbor Town", 5, 0.205f, 0.770f, PinKind.Coast, "A ruined harbor at the end of the Coast Road.", "Marisol, the lighthouse keeper", () => CoastSpot(null), Coast, null, Res.Wood, Res.Scrap);
        Add("pier", "The Pier", 5, 0.238f, 0.818f, PinKind.Coast, "Out past the pier, the Tide Warden guards the bay.", "Boss: the Tide Warden", () => CoastSpot("tide"), Coast, () => G.HasFlag("boss_TideWarden"), Res.Scrap);
        Add("lighthouse", "Lighthouse Cellar", 5, 0.333f, 0.912f, PinKind.Dungeon, "Three dark levels under the lighthouse.", "Red keycard vaults · guardian at the bottom", () => CoastSpot("lighthouse"), Coast, () => G.HasFlag("dboss_lighthouse"), Res.Gold, Res.Crystal);
        Add("lab", "Flooded Lab", 5, 0.170f, 0.865f, PinKind.Dungeon, "The wreck of the Albatross. Its lab is underwater.", "Blue keycard vaults · guardian at the bottom", () => CoastSpot("labhatch"), Coast, () => G.HasFlag("dboss_lab"), Res.Crystal, Res.Gold);
        // ---- Expeditions (far off the road: send a team, or take the truck)
        foreach (var d in Data.Expeditions)
        {
            Vector2 at = d.id == "farmhouse" ? new Vector2(0.110f, 0.690f) : d.id == "campground" ? new Vector2(0.145f, 0.478f) : d.id == "mall" ? new Vector2(0.770f, 0.795f)
                : d.id == "checkpoint" ? new Vector2(0.856f, 0.616f) : new Vector2(0.911f, 0.800f);
            var dd = d;
            string who = d.recruit == "jonah" ? "Jonah the farmer" : d.recruit == "dana" ? "Dana the corporal" : null;
            if (d.id == "mall") who = "Mall Basement dungeon (green keycards)";
            var n = Add("exp_" + d.id, d.name, -1, at.x, at.y, PinKind.Expedition, d.desc, who, null, () => Expeditions.Unlocked(dd), () => G.HasFlag("exp_" + dd.id), ExpLoot(d));
            n.exp = d;
            n.zone = d.zone;
        }
        Add("sinkhole", "The Sinkhole", -1, 0.885f, 0.490f, PinKind.Event, "A pit that opens one day in five. New layout every time, richer the deeper you go.", null, null, () => G.Built("scout"), () => G.S.Stat("dive_best") >= 4, Res.Gold, Res.Crystal);
    }

    static MapNode Add(string id, string name, int zone, float x, float y, PinKind kind, string blurb, string extra, Func<Vector3?> where, Func<bool> found, Func<bool> done, params Res[] loot)
    {
        var n = new MapNode { id = id, name = name, zone = zone, at = new Vector2(x, y), kind = kind, blurb = blurb, extra = extra, where = where, found = found, done = done ?? (() => false), loot = loot };
        All.Add(n);
        return n;
    }

    static void Gate(int index, float x, float y, string what)
    {
        Add("gate" + index, World.ZoneNames[index] + " gate", index - 1, x, y, PinKind.Gate, what + ".", null,
            () => G.world.Spot("gate" + index) + new Vector3(0, 0, -5f), () => G.S.zonesUnlocked >= index, () => G.S.zonesUnlocked > index);
        var n = All[All.Count - 1];
        var g = G.world.gates.Find(x2 => x2.index == index);
        if (g != null) n.extra = "Boss: " + Data.Enemy(g.boss).name;
    }

    static Res[] ExpLoot(ExpeditionDef d)
    {
        var l = new List<Res>();
        for (int i = 0; i < d.hi.Length && l.Count < 4; i++) if (d.hi[i] > 0) l.Add((Res)i);
        return l.ToArray();
    }

    // ---- what counts as found ----
    static bool Cave(string id) => G.HasFlag("cave_" + id);
    static bool SideArea(string id) => G.HasFlag("area_" + id);
    static bool Site(string id) => G.HasFlag("site_" + id);
    static bool Visited(string walkIn) => G.HasFlag("visit_" + walkIn);
    static bool Coast() => G.HasFlag("area_coast");

    // ---- where to put you when you travel there: a free spot near the place ----
    static Vector3? CaveDoor(string id) { var a = World.Areas.Find(x => x.id == id); return a != null ? a.outside : (Vector3?)null; }
    static Vector3? AreaSpot(string id)
    {
        var a = World.Areas.Find(x => x.id == id);
        if (a == null) return null;
        // the side of the area that faces the road (that's where you'd walk in)
        bool east = a.x0 >= 0;
        return new Vector3(east ? a.x0 + 5f : a.x1 - 5f, 0, (a.z0 + a.z1) / 2f);
    }
    static Vector3? SiteDoor(string id)
    {
        foreach (var s in ExploreSite.All)
            if (s.id == id) { var p = s.transform.position; return new Vector3(p.x - Mathf.Sign(p.x) * (s.room + 2.5f), 0, p.z); }
        return null;
    }
    static Vector3? WalkInDoor(string id)
    {
        foreach (var w in WalkIn.All) if (w.id == id) return w.transform.TransformPoint(new Vector3(0, 0, -w.halfZ - 2.2f));
        return null;
    }
    static Vector3? IceHole()
    {
        foreach (var it in Interactable.All)
            if (it is FishingSpot f && World.ZoneAt(f.transform.position.z) == 3 && World.AreaAt(f.transform.position) == null) return f.transform.position;
        return World.ZoneEntry(3) + new Vector3(0, 0, 20);
    }
    static Vector3? CoastSpot(string spot)
    {
        var a = World.Areas.Find(x => x.id == "coast");
        if (a == null) return null;
        return spot == null ? a.inside : G.world.Spot(spot) + new Vector3(0, 0, -3.5f);
    }

    // somewhere you can actually stand near p (no wall, no tree, not inside a building)
    public static Vector3 FreeSpot(Vector3 p)
    {
        var area = World.AreaAt(p);
        for (int k = 0; k < 60; k++)
        {
            float a = k * 137.5f * Mathf.Deg2Rad, r = k == 0 ? 0 : 0.8f + k * 0.18f;
            var c = p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
            if (area != null) { if (World.AreaAt(c) != area) continue; c = area.Clamp(c, 1f); }
            else c = World.ClampToZone(c, World.ZoneAt(c.z));
            if ((Obstacles.Resolve(c, 0.6f) - c).sqrMagnitude > 0.001f || World.InsideBuilding(c, 0.6f)) continue;
            bool near = false;
            foreach (var n in ResourceNode.All) { var d = n.transform.position - c; d.y = 0; if (d.magnitude < n.radius + 0.9f) { near = true; break; } }
            if (near) continue;
            foreach (var it in Interactable.All) { var d = it.transform.position - c; d.y = 0; if (d.magnitude < 1.1f) { near = true; break; } }
            if (!near) return c;
        }
        return p;
    }
}
