using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

// Tests that run the real game scripts outside Unity, on a small stand-in for the engine (UnityStandIn.cs).
//   dotnet run                -> builds every walk-in building and checks walls, doors, furniture, fading, searching
//   dotnet run -- sim         -> boots the whole game, checks the world layout, then simulates ~3500 frames
//   add "--dump <folder>"     -> also writes scene snapshots as JSON
//   dotnet run -- sweep       -> opens every zone and checks everything can be reached and used (real collider shapes)
//   dotnet run -- profile     -> which scripts cost the most per frame
public static partial class Program
{
    static int fails, passes;
    // v0.26: containers open a chest window; take everything in it (like tapping "Take all") and close it
    static int TakeOpen()
    {
        var G = GameManager.I;
        if (G.hud.win != HUD.Win.Chest) return 0;
        var id = (string)typeof(HUD).GetField("chestId", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(G.hud);
        int n = Chests.TakeAll(Chests.Find(id));
        G.hud.win = HUD.Win.None;
        return n;
    }
    static void GuiEvent(object owner, EventType t, Vector2 m)
    {
        if (GUI.skin == null) { GUI.skin = new GUISkin { label = new GUIStyle(), box = new GUIStyle(), button = new GUIStyle() }; GUIStyle.none = new GUIStyle(); }
        Event.current = new Event { type = t, mousePosition = m };
        GUILayout.Reset(); GUILayout.BeginPass(owner);
        try { owner.GetType().GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(owner, null); }
        catch (TargetInvocationException e) when (e.InnerException is ExitGUIException) { }
        Event.current = null;
    }
    // a whole tap the way Unity sends it: layout, press, layout, release, layout, repaint
    static void GuiClick(object owner, Vector2 m)
    {
        foreach (var t in new[] { EventType.Layout, EventType.MouseDown, EventType.Layout, EventType.MouseUp, EventType.Layout, EventType.Repaint }) GuiEvent(owner, t, m);
    }
    // where a label was drawn (needs a repaint)
    // every label that reads exactly text, in drawing order
    static List<Rect> GuiFindAll(object owner, string text)
    {
        GUI.Rec = new List<string>();
        GuiEvent(owner, EventType.Layout, new Vector2(-9, -9)); GuiEvent(owner, EventType.Repaint, new Vector2(-9, -9));
        var rec = GUI.Rec; GUI.Rec = null;
        var all = new List<Rect>();
        foreach (var e in rec)
        {
            if (!e.Contains("\"s\":\"" + text + "\"")) continue;
            var m = System.Text.RegularExpressions.Regex.Match(e, @"""r"":\[([^\]]+)\]");
            var v = m.Groups[1].Value.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            all.Add(new Rect(v[0], v[1], v[2], v[3]));
        }
        return all;
    }
    // v0.42: every Resources path the game asked for has a file under Assets/Resources (any extension)
    public static List<string> MissingAssets()
    {
        var files = new HashSet<string>(System.IO.Directory.GetFiles("../Assets/Resources", "*", System.IO.SearchOption.AllDirectories)
            .Where(f => !f.EndsWith(".meta")).Select(f => System.IO.Path.ChangeExtension(System.IO.Path.GetRelativePath("../Assets/Resources", f), null).Replace('\\', '/')));
        // expected misses: low-poly models have no texture of their own (they use Models/Textures/Palette), and a
        // recoloured skin ("StoneNode_1") is a texture, not a model
        bool Expected(string a) => (a.StartsWith("Models/Textures/") && files.Contains("Models/" + a.Substring(16)) && files.Contains("Models/Textures/Palette"))
                                   || (a.StartsWith("Models/") && !a.StartsWith("Models/Textures/") && files.Contains("Models/Textures/" + a.Substring(7)));
        return Resources.Asked.Where(a => !files.Contains(a) && !Expected(a)).OrderBy(a => a).ToList();
    }
    static Rect? GuiFind(object owner, string text)
    {
        GUI.Rec = new List<string>();
        GuiEvent(owner, EventType.Layout, new Vector2(-9, -9)); GuiEvent(owner, EventType.Repaint, new Vector2(-9, -9));
        var rec = GUI.Rec; GUI.Rec = null;
        foreach (var e in rec)
        {
            if (!e.Contains("\"s\":\"" + text + "\"")) continue;
            var m = System.Text.RegularExpressions.Regex.Match(e, @"""r"":\[([^\]]+)\]");
            var v = m.Groups[1].Value.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return new Rect(v[0], v[1], v[2], v[3]);
        }
        return null;
    }
    static string[] args0 = new string[0];
    static string dumpDir; // optional: write scene snapshots (JSON) for a 3D preview
    static bool verbose = Environment.GetEnvironmentVariable("VERBOSE") == "1";
    static void Check(bool ok, string what)
    {
        if (ok) { passes++; if (verbose) Console.WriteLine("  ok: " + what); } else { fails++; Console.WriteLine("  FAIL: " + what); }
    }

    static T Priv<T>(object o, string field) => (T)o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(o);
    static void Call(object o, string m) => o.GetType().GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(o, null);

    class Built { public string name; public WalkIn w; public Transform root; public Vector3 doorLocal; }

    public static int Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        dumpDir = args.SkipWhile(a => a != "--dump").Skip(1).FirstOrDefault();
        if (args.Contains("sim")) return Sim();
        if (args.Contains("feeldbg")) return FeelDbg();
        if (args.Contains("limbs")) return LimbDbg();
        if (args.Contains("sweep")) { args0 = args; return SweepWorld(); }
        if (args.Contains("profile")) return Profile();
        if (args.Contains("loadspots")) return LoadSpots();
        if (args.Contains("modelcount")) return ModelCount();
        if (args.Contains("layout")) return Layout();
        if (args.Contains("chaos")) { var nums = args.Where(a => int.TryParse(a, out _)).Select(int.Parse).ToArray(); return Chaos(nums.Length > 0 ? nums[0] : 1, nums.Length > 1 ? nums[1] : 1500); }
        // v0.36: every thing you can carry, craft or build has a painted icon
        {
            string dir = System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../Assets/Resources/Icons");
            if (!System.IO.Directory.Exists(dir)) dir = "../Assets/Resources/Icons";
            bool Has(string k) => k != null && System.IO.File.Exists(System.IO.Path.Combine(dir, k + ".png"));
            var missing = new List<string>();
            foreach (Res r in Enum.GetValues(typeof(Res))) if (!Has(Icons.Of(r))) missing.Add(r.ToString());
            foreach (Item it in Enum.GetValues(typeof(Item))) if (it != Item.None && it != Item.Bat && it != Item.Bow && !Has(Icons.Of(it))) missing.Add(it.ToString());
            for (int i = 0; i < Data.BatTiers.Length; i++) if (!Has("bat_" + i)) missing.Add(Data.BatTiers[i]);
            for (int i = 0; i < Data.BowTiers.Length; i++) if (!Has("bow_" + i)) missing.Add(Data.BowTiers[i]);
            for (int i = 0; i < Data.DecorNames.Length; i++) if (!Has(Icons.OfDecor(i))) missing.Add(Data.DecorNames[i]);
            foreach (var c in Collections.All) if (!c.trophy && !Has(c.id)) missing.Add(c.name);
            if (!Has("coins")) missing.Add("gold");
            Check(missing.Count == 0, $"every resource, item, weapon tier, decor piece and relic has an icon (missing: {string.Join(", ", missing)})");
            var noPic = Data.Recipes.Where(rc => !Has(Icons.OfRecipe(rc))).Select(rc => rc.name).ToList();
            Check(noPic.Count == 0, $"every recipe shows a picture of what it makes (missing: {string.Join(", ", noPic)})");
        }

        var scene = new GameObject("Scene").transform;
        var list = new List<Built>();

        // a little street of everything
        Color[] walls = { Art.Hex("#E6D3B3"), Art.Hex("#C8DDE6"), Art.Hex("#E6C8C8"), Art.Hex("#D8E6C8") };
        Color[] roofs = { Art.Hex("#8E4B3A"), Art.Hex("#4A5A7A"), Art.Hex("#6A4A3A") };
        for (int i = 0; i < 4; i++)
        {
            var pos = new Vector3(-14 + i * 11, 0, 8);
            list.Add(new Built { name = "maple v" + i, w = Houses.SuburbHouse(scene, pos, i == 3 ? 90 : 0, i, i, walls[i], roofs[i % 3]), doorLocal = new Vector3(1.5f * (i % 2 == 0 ? 1 : -1), 0, -3.2f) });
        }
        list.Add(new Built { name = "ranger cabin", w = Houses.LogCabin(scene, new Vector3(-14, 0, -6), -90, "ranger", "Ranger's cabin", true), doorLocal = new Vector3(0f, 0, -2.3f) });
        list.Add(new Built { name = "store", w = Houses.Shop(scene, new Vector3(-3, 0, -6), 0, "store", false), doorLocal = new Vector3(0, 0, -3.2f) });
        list.Add(new Built { name = "pharmacy", w = Houses.Shop(scene, new Vector3(8, 0, -6), 0, "pharmacy", true), doorLocal = new Vector3(0, 0, -3.2f) });
        list.Add(new Built { name = "research hut", w = Houses.ResearchHut(scene, new Vector3(19, 0, -6), 0, "hut"), doorLocal = new Vector3(1.8f, 0, -2.5f) });
        var ruin = Art.Node("House", scene, new Vector3(30, 0, 8));
        ruin.localEulerAngles = new Vector3(0, -30, 0);
        var built = Houses.CampHouse(ruin, Art.Hex("#C0504D"), "camp_house1");
        var lv2 = Art.Node("lv2", built, Vector3.zero);
        Models.Porch(lv2);
        Houses.Cot(lv2);
        var camp = built.GetComponentsInChildren<WalkIn>()[0];
        list.Add(new Built { name = "camp house", w = camp, doorLocal = new Vector3(0, 0, -2.2f) });
        // nicer props too, so they show up in the preview
        Models.Car(scene, new Vector3(-20, 0, -16), 30, Art.Hex("#4F7CAC"));
        Models.Building(scene, new Vector3(-6, 0, -20), new Vector3(7, 12, 6), 0, true);
        Models.Stall(Art.Node("stall", scene, new Vector3(6, 0, -18)), Art.Hex("#B03A2E"));
        Models.Workbench(Art.Node("wb", scene, new Vector3(12, 0, -18)));
        Models.RadioMast(Art.Node("radio", scene, new Vector3(18, 0, -18)), true);
        Models.BrokenThing(Art.Node("ruin", scene, new Vector3(24, 0, -18)), 4.2f, 3.6f);
        Models.StreetLamp(scene, new Vector3(-24, 0, 2), 90);
        Models.PowerPole(scene, new Vector3(-24, 0, -4));
        Models.BusStop(scene, new Vector3(30, 0, -6), 0);

        // tree variety: a grove of each kind, every tree must keep a trunk collider
        var grove = Art.Node("Grove", scene, new Vector3(0, 0, 40));
        string[] kinds = { "round", "pine", "snow", "dead" };
        for (int k = 0; k < 4; k++)
        {
            var looks = new HashSet<int>();
            for (int i = 0; i < 12; i++)
            {
                var n = Art.Node("tree", grove, new Vector3(-30 + i * 5.2f, 0, k * 7));
                var v = k == 0 ? Models.RoundTree(n) : k == 1 ? Models.PineTree(n) : k == 2 ? Models.SnowPine(n) : Models.DeadTree(n);
                Check(v.GetComponentsInChildren<Collider>().Length >= 1, $"{kinds[k]} tree {i} has a trunk collider");
                looks.Add(v.GetComponentsInChildren<Renderer>().Length);
            }
            Check(looks.Count >= 3, $"{kinds[k]} trees come in several looks ({looks.Count})");
        }
        // workshop row: workbench at each level, both stalls, every placeable decor
        var shop = Art.Node("Workshop", scene, new Vector3(0, 0, 75));
        for (int lv = 1; lv <= 3; lv++)
        {
            var wb = Art.Node("wb" + lv, shop, new Vector3(-22 + lv * 7, 0, 0));
            var bt = Models.Workbench(wb);
            if (lv >= 2) Models.WorkbenchLv2(Art.Node("lv2", bt, Vector3.zero));
            if (lv >= 3) Models.WorkbenchLv3(Art.Node("lv3", bt, Vector3.zero));
        }
        Models.Stall(Art.Node("gunsmith", shop, new Vector3(9, 0, 0)), Art.Hex("#B03A2E"), 0);
        Models.Stall(Art.Node("workshop", shop, new Vector3(16, 0, 0)), Art.Hex("#2E86C1"), 1);
        var deco = Art.Node("Decor", scene, new Vector3(0, 0, 66));
        Models.Campfire(deco, new Vector3(-20, 0, 0));
        Models.Fence(deco, new Vector3(-16, 0, 0), 0);
        Models.Fence(deco, new Vector3(-14, 0, 0), 0);
        Models.LampPost(deco, new Vector3(-11, 0, 0));
        Models.Planter(deco, new Vector3(-8, 0, 0));
        Models.Bench(deco, new Vector3(-5, 0, 0), 180);
        Models.WallSegment(deco, new Vector3(-1.5f, 0, 0), 0);
        Models.Spikes(deco, new Vector3(2, 0, 0));
        Models.Turret(deco, new Vector3(5, 0, 0), out _);
        Models.PicnicTable(deco, new Vector3(9, 0, 0), 0);
        Models.VeggieGarden(deco, new Vector3(13, 0, 0), 0);
        Models.Well(deco, new Vector3(17, 0, 0), 0);
        Models.Scarecrow(deco, new Vector3(20.5f, 0, 0), 0);
        Check(Data.DecorNames.Length == Data.DecorNotes.Length && Data.DecorNames.Length == Data.DecorCosts.Length
            && Data.DecorNames.Length == Data.DecorNeedsBuilding.Length && Data.DecorNames.Length == Data.DecorNeedsLevel.Length, "decor tables line up");

        Console.WriteLine($"Built {list.Count} walk-in buildings, {Obstacles.Count} wall boxes, {Interactable.All.Count} interactables");

        // ------------------------------------------------------------ tests
        foreach (var b in list)
        {
            var w = b.w;
            var root = w.transform;
            Console.WriteLine($"[{b.name}] '{w.title}' id={w.id} spots={w.spots.Count}");
            Check(w.Contains(root.position), b.name + ": centre counts as inside");
            Check(!w.Contains(root.TransformPoint(new Vector3(0, 0, 6))), b.name + ": 6m behind is outside");
            Check(!w.Contains(root.TransformPoint(b.doorLocal + new Vector3(0, 0, -0.6f))), b.name + ": in front of the door is outside");
            Check(w.Contains(root.TransformPoint(b.doorLocal + new Vector3(0, 0, 0.6f))), b.name + ": just past the door is inside");

            // walk in through the door (player-size and enemy-size), and try to walk in through the back wall
            foreach (float r in new[] { 0.35f, 0.5f })
            {
                Vector3 p = root.TransformPoint(b.doorLocal + new Vector3(0, 0, -2.5f));
                Vector3 goal = root.TransformPoint(new Vector3(b.doorLocal.x, 0, 0));
                for (int i = 0; i < 400; i++) { var d = goal - p; d.y = 0; if (d.magnitude < 0.05f) break; p = Obstacles.Resolve(p + d.normalized * 0.05f, r); }
                Check(w.Contains(p), $"{b.name}: radius {r} walks in through the door (ended at local {root.InverseTransformPoint(p)})");
            }
            {
                Vector3 p = root.TransformPoint(new Vector3(0, 0, 6f));
                Vector3 goal = root.position;
                for (int i = 0; i < 400; i++) { var d = goal - p; d.y = 0; if (d.magnitude < 0.05f) break; p = Obstacles.Resolve(p + d.normalized * 0.05f, 0.4f); }
                Check(!w.Contains(p), $"{b.name}: back wall blocks walking through (ended at local {root.InverseTransformPoint(p)})");
            }

            // searchable spots: inside the room, reachable (not inside a wall), unique ids
            foreach (var s in w.spots)
            {
                var sp = s.transform.position;
                Check(w.Contains(sp, -0.2f), $"{b.name}: '{s.label}' search point is inside the room ({root.InverseTransformPoint(sp)})");
                var res = Obstacles.Resolve(sp, 0.3f);
                Check((res - sp).magnitude < 0.01f, $"{b.name}: '{s.label}' search point isn't in a wall");
            }
            Check(w.spots.Select(s => s.id).Distinct().Count() == w.spots.Count, b.name + ": search ids are unique");

            // furniture stays inside the walls
            var room = root.Find("room");
            int poking = 0;
            foreach (var rend in room.GetComponentsInChildren<Renderer>(true))
            {
                var m = root.worldToLocalMatrix * rend.transform.localToWorldMatrix;
                float hy = rend.gameObject.primitive == PrimitiveType.Cylinder ? 1f : 0.5f;
                for (int c = 0; c < 8; c++)
                {
                    var l = m.MultiplyPoint3x4(new Vector3((c & 1) == 0 ? -0.5f : 0.5f, (c & 2) == 0 ? -hy : hy, (c & 4) == 0 ? -0.5f : 0.5f));
                    if (Math.Abs(l.x) > w.halfX + 0.03f || Math.Abs(l.z) > w.halfZ + 0.03f || l.y < -0.01f)
                    {
                        if (poking < 3) Console.WriteLine($"    pokes out: {Path(rend.transform, root)} local {l}");
                        poking++;
                        break;
                    }
                }
            }
            Check(poking == 0, $"{b.name}: no furniture pokes through the walls ({poking})");

            // fade: walk in -> roof/upper walls go see-through, walk out -> back to normal
            var f = w.fader;
            int nFade = f.rends.Count;
            var orig = f.rends.Select(r2 => r2.sharedMaterial).ToArray();
            f.inside = true;
            for (int i = 0; i < 90; i++) { Time.time += 1 / 60f; Call(f, "LateUpdate"); }
            Check(Math.Abs(f.Alpha - f.insideAlpha) < 0.001f, $"{b.name}: fades to {f.insideAlpha} inside (alpha {f.Alpha})");
            Check(f.rends.All(r2 => r2.sharedMaterial.color.a < 0.2f && r2.sharedMaterial.renderQueue == 3000), b.name + ": every fading part uses a transparent material");
            Check(f.rends.All(r2 => r2.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off), b.name + ": faded parts stop casting shadows");
            f.inside = false;
            for (int i = 0; i < 90; i++) { Time.time += 1 / 60f; Call(f, "LateUpdate"); }
            Check(f.Alpha == 1f && f.rends.Select(r2 => r2.sharedMaterial).SequenceEqual(orig), b.name + ": opaque materials restored when you leave");
            // v0.44: seen through from outside (the camera behind it), it keeps its shadow - no shadows blinking on and off
            for (int i = 0; i < 20; i++) { f.Occlude(); Time.time += 1 / 60f; Call(f, "LateUpdate"); }
            Check(f.Alpha < 0.9f && f.rends.All(r2 => r2.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.On), b.name + ": seen through from outside, it keeps its shadow");
            for (int i = 0; i < 90; i++) { Time.time += 1 / 60f; Call(f, "LateUpdate"); }
            Console.WriteLine($"    fading parts: {nFade}, total parts: {root.GetComponentsInChildren<Renderer>(true).Length}");
        }

        // camera occlusion: standing behind a house (seen from the game camera) fades it, standing in front doesn't
        {
            var house = list[0].w;
            var blocks = typeof(Occlusion).GetMethod("Blocks", BindingFlags.NonPublic | BindingFlags.Static);
            var bounds = house.fader.WorldBounds;
            Vector3 behind = house.transform.position + new Vector3(0, 0, 4.2f), front = house.transform.position + new Vector3(0, 0, -6f);
            Vector3 offset = new Vector3(0, 14f, -11f);
            bool Bl(Vector3 p) => (bool)blocks.Invoke(null, new object[] { bounds, p + offset, p + Vector3.up * 0.9f });
            Check(Bl(behind), "occlusion: house fades when the player is behind it");
            Check(!Bl(front), "occlusion: house stays solid when the player is in front of it");
        }

        // searchable drawers/doors actually move when opened
        {
            var s = list[0].w.spots.First(x => x.label == "Wardrobe");
            var movers = Priv<System.Collections.IList>(s, "movers");
            var t = Priv<Transform>(movers[0], "t");
            var before = t.localRotation;
            s.GetType().GetField("open", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(s, 1f);
            Call(s, "Apply");
            Check(Quaternion.Dot(before, t.localRotation) < 0.99f, "wardrobe door swings open when searched");
        }

        // quaternion/euler sanity of the stand-in engine itself
        {
            var q = Quaternion.Euler(20, 75, -10);
            var e = q.eulerAngles;
            var q2 = Quaternion.Euler(e);
            Check(Math.Abs(Math.Abs(Quaternion.Dot(q, q2)) - 1) < 1e-4f, $"engine: euler round trip ({e})");
            var r = Quaternion.Euler(0, 90, 0) * new Vector3(1, 0, 0);
            Check((r - new Vector3(0, 0, -1)).magnitude < 1e-4f, "engine: yaw 90 maps +x to -z like Unity");
        }

        Console.WriteLine($"\n{passes} passed, {fails} failed");
        if (dumpDir != null) Dump(scene, System.IO.Path.Combine(dumpDir, "scene.json"));
        return fails == 0 ? 0 : 1;
    }


    // ------------------------------------------------------------------ whole-game simulation
    static readonly Dictionary<string, int> errors = new Dictionary<string, int>();
    static readonly HashSet<object> started = new HashSet<object>();

    // the old way (every box), to compare the grid against
    static bool SlowBlocked(Vector3 a, Vector3 b)
    {
        var boxes = (System.Collections.IList)typeof(Obstacles).GetField("boxes", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var seg = typeof(Obstacles).GetMethod("SegHitsBox", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (var o in boxes)
        {
            var t = (Transform)o.GetType().GetField("t").GetValue(o);
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            var c = (Vector3)o.GetType().GetField("c").GetValue(o);
            float hx = (float)o.GetType().GetField("hx").GetValue(o), hz = (float)o.GetType().GetField("hz").GetValue(o);
            Vector3 la = t.InverseTransformPoint(a) - c, lb = t.InverseTransformPoint(b) - c;
            if ((bool)seg.Invoke(null, new object[] { la.x, la.z, lb.x, lb.z, hx - 0.05f, hz - 0.05f })) return true;
        }
        return false;
    }
    static Vector3 SlowResolve(Vector3 p, float r)
    {
        var boxes = (System.Collections.IList)typeof(Obstacles).GetField("boxes", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        foreach (var o in boxes)
        {
            var t = (Transform)o.GetType().GetField("t").GetValue(o);
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            var c = (Vector3)o.GetType().GetField("c").GetValue(o);
            float hx = (float)o.GetType().GetField("hx").GetValue(o), hz = (float)o.GetType().GetField("hz").GetValue(o);
            var l = t.InverseTransformPoint(p) - c;
            float cx = Mathf.Clamp(l.x, -hx, hx), cz = Mathf.Clamp(l.z, -hz, hz);
            float ex = l.x - cx, ez = l.z - cz, d2 = ex * ex + ez * ez;
            if (d2 >= r * r) continue;
            Vector3 push;
            if (d2 > 1e-6f) { float d = Mathf.Sqrt(d2); push = new Vector3(ex / d * (r - d), 0, ez / d * (r - d)); }
            else { float px = hx - Mathf.Abs(l.x) + r, pz = hz - Mathf.Abs(l.z) + r; push = px < pz ? new Vector3((l.x >= 0 ? 1 : -1) * px, 0, 0) : new Vector3(0, 0, (l.z >= 0 ? 1 : -1) * pz); }
            p += t.TransformDirection(push);
        }
        return p;
    }

    static Dictionary<string, long> profile;
    static void Invoke(object o, string m)
    {
        for (var t = o.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
        {
            var mi = t.GetMethod(m, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (mi == null || mi.GetParameters().Length != 0) continue;
            long t0 = profile != null ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
            try { mi.Invoke(o, null); }
            catch (TargetInvocationException e)
            {
                var ex = e.InnerException;
                string key = $"{o.GetType().Name}.{m}: {ex.GetType().Name}: {ex.Message} @ {ex.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains(".cs:"))?.Trim()}";
                errors[key] = errors.TryGetValue(key, out var n) ? n + 1 : 1;
            }
            if (profile != null) { var k = o.GetType().Name + "." + m; profile[k] = (profile.TryGetValue(k, out var pv) ? pv : 0) + (System.Diagnostics.Stopwatch.GetTimestamp() - t0); }
            return;
        }
    }

    static void Frames(int n)
    {
        for (int f = 0; f < n; f++)
        {
            Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f;
            Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.frameCount++;
            var mbs = new List<MonoBehaviour>();
            foreach (var go in GameObject.Everything.ToArray())
                if (go.activeInHierarchy) mbs.AddRange(go.GetComponentsInChildren<MonoBehaviour>(false).Where(c => c.gameObject == go && c.enabled));
            foreach (var mb in mbs) if (started.Add(mb)) Invoke(mb, "Start");
            foreach (var mb in mbs) if (mb) Invoke(mb, "Update");
            foreach (var mb in mbs) if (mb) Invoke(mb, "LateUpdate");
            MonoBehaviour.StepCoroutines();
        }
    }

    // record the HUD's draw calls in a few states, to render them in the browser preview
    static void RecordUi(GameManager G, string dir)
    {
        void Snap(string name)
        {
            if (GUI.skin == null) { GUI.skin = new GUISkin { label = new GUIStyle(), box = new GUIStyle(), button = new GUIStyle() }; GUIStyle.none = new GUIStyle(); }
            Event.current = new Event { type = EventType.Layout, mousePosition = new Vector2(-50, -50) };
            Invoke(G.hud, "OnGUI");
            GUI.Rec = new List<string>();
            Event.current = new Event { type = EventType.Repaint, mousePosition = new Vector2(-50, -50) };
            Invoke(G.hud, "OnGUI");
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, name + ".json"), "[" + string.Join(",\n", GUI.Rec) + "]");
            Console.WriteLine($"recorded {name}: {GUI.Rec.Count} draws");
            GUI.Rec = null; Event.current = null;
        }
        foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
        GameInput.simulateTouch = false;
        G.hud.win = HUD.Win.None;
        G.player.Teleport(World.BaseCenter + new Vector3(-2, 0, -3)); Frames(10);
        G.S.quest = 14; G.S.coins = 248; G.player.health = 72;
        for (int i = 0; i < Data.ResCount; i++) { G.S.discovered[i] = true; G.S.carried[i] = 3 + i * 4; }
        G.S.weapon = (int)Item.Bat; G.S.batTier = 2; G.S.buffSprint = 120; G.S.fedTime = 400;
        G.hud.Toast("Found a Box of Nails! Upgrade your Metal Bat at the Workbench.");
        Frames(20);
        Snap("ui_hud");
        G.hud.StartPlacing(5); Frames(5);
        Snap("ui_build");
        G.hud.StopBuilding(); Frames(2);
        G.S.flags.Remove("chapter_1");
        G.cutscene.Chapter(1);
        Frames(75);
        Snap("ui_title");
        int guard = 0;
        while (G.cutscene.Line == null && guard++ < 600) Frames(1);
        Frames(40);
        Snap("ui_line");
        guard = 0;
        while (G.cutscene.Playing && guard++ < 60 * 40) Frames(1);
        if (G.Built("scout"))
        {
            var av = G.expeditions.Available();
            if (av.Count > 0 && G.S.trips.Count == 0) G.expeditions.Send(Data.Expedition("campground"), av.Take(2).ToList());
            G.hud.OpenBuilding("scout"); Frames(3);
            Snap("ui_exp");
            G.hud.win = HUD.Win.None;
        }
    }

    static void DrawHud(GameManager G)
    {
        if (GUI.skin == null) { GUI.skin = new GUISkin { label = new GUIStyle(), box = new GUIStyle(), button = new GUIStyle() }; GUIStyle.none = new GUIStyle(); }
        foreach (var et in new[] { EventType.Layout, EventType.Repaint })
        {
            Event.current = new Event { type = et, mousePosition = new Vector2(300, 300) };
            Invoke(G.hud, "OnGUI");
        }
        Event.current = null;
    }

    // draws every window and HUD state (IMGUI) to catch crashes in UI code
    static void GuiPass(GameManager G)
    {
        GUI.skin = new GUISkin { label = new GUIStyle(), box = new GUIStyle(), button = new GUIStyle() };
        GUIStyle.none = new GUIStyle();
        var hud = G.hud;
        var mobile = G.mobile;
        void Draw(string what)
        {
            foreach (var et in new[] { EventType.Layout, EventType.Repaint, EventType.MouseDown })
            {
                Event.current = new Event { type = et, mousePosition = new Vector2(300, 300) };
                Invoke(hud, "OnGUI");
                if (GameInput.UsingTouch) Invoke(mobile, "OnGUI");
            }
            Frames(1);
        }
        var sv = G.survivors.FirstOrDefault();
        foreach (var touch in new[] { false, true })
        {
            GameInput.simulateTouch = touch;
            Draw("hud");
            foreach (HUD.Win w in Enum.GetValues(typeof(HUD.Win)))
            {
                switch (w)
                {
                    case HUD.Win.Craft: hud.OpenCraft(StationType.Workbench, "Workbench"); break;
                    case HUD.Win.Survivor: if (sv == null) continue; hud.OpenSurvivor(sv); break;
                    case HUD.Win.Note: hud.OpenNote("t", "b"); break;
                    case HUD.Win.Building: hud.OpenBuilding("workbench"); break;
                    case HUD.Win.Offline: hud.ShowOffline(new int[Data.ResCount], 3600); break;
                    default: hud.Open(w); break;
                }
                DevTools.Unlocked = w == HUD.Win.Dev && touch; // draw both the keypad and the unlocked menu
                for (int tab = 0; tab < 5; tab++)
                {
                    typeof(HUD).GetField("tab", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hud, tab);
                    Draw(w + " tab " + tab);
                }
            }
            DevTools.Unlocked = false;
            foreach (var b in new[] { "stash", "house1", "gunsmith", "workshop", "radio", "lab", "campfire" }) { hud.OpenBuilding(b); Draw("building " + b); }
            foreach (var s2 in G.survivors) { hud.OpenSurvivor(s2); Draw("survivor " + s2.id); }
            hud.win = HUD.Win.None;
        }
        GameInput.simulateTouch = false;
        Event.current = null;
        Check(Priv<bool>(hud, "init"), "the HUD actually drew (styles initialised)");
        Check(Priv<System.Collections.IList>(hud, "uiRects").Count > 0, "HUD registered clickable areas while drawing");
    }

    // dotnet run -- sweep: boot, open every zone, and check everything can be reached and used
    static int SweepWorld()
    {
        var gmGo = new GameObject("Game");
        GameObject.RunLifecycle = true;
        gmGo.AddComponent<GameManager>();
        var G = GameManager.I;
        G.SetFlag("intro"); G.SetFlag("customized");
        for (int c = 1; c <= 5; c++) G.SetFlag("chapter_" + c);
        typeof(GameManager).GetField("newGame", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G, false);
        G.S.loginClaimed = true;
        Frames(5);
        G.S.zonesUnlocked = World.ZoneCount;
        foreach (var g in G.world.gates) if (g.blocker != null)
            {
                float top = 0;
                foreach (var t in g.blocker.GetComponentsInChildren<Transform>(true))
                    foreach (var bc in t.gameObject.components.OfType<BoxCollider>()) top = Mathf.Max(top, t.position.y + (bc.center.y + bc.size.y * 0.5f) * Mathf.Abs(t.lossyScale.y));
                Check(top >= 1f, $"gate {g.index} blocker is solid and tall ({top:0.0} m)");
                g.blocker.SetActive(false);
            }
        // and everything you'd have opened by then: debris cleared, keycard doors unlocked
        // every junk pile and boss gate is a solid block you can't step over (the real controller climbs 0.4 m)
        float SolidTop(GameObject root)
        {
            float best = 0;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                foreach (var bc in t.gameObject.components.OfType<BoxCollider>())
                    best = Mathf.Max(best, t.position.y + (bc.center.y + bc.size.y * 0.5f) * Mathf.Abs(t.lossyScale.y));
            return best;
        }
        var piles = GameObject.Everything.Select(o => o.GetComponent<Debris>()).Where(d => d != null && d.blocker != null).ToList();
        int low = piles.Count(d => SolidTop(d.blocker) < 1f);
        Check(piles.Count > 100 && low == 0, $"every junk pile has a solid block at least 1 m tall ({piles.Count} piles, {low} too low)");
        foreach (var d in GameObject.Everything.Select(o => o.GetComponent<Debris>()).Where(d => d != null).ToList()) if (d.blocker != null) d.blocker.SetActive(false);
        foreach (var k in GameObject.Everything.Select(o => o.GetComponent<KeycardDoor>()).Where(k => k != null).ToList()) G.SetFlag((string)typeof(KeycardDoor).GetProperty("Flag", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(k));
        Frames(30);
        if (args0.Contains("steps")) { Sweep.StepAudit(); return 0; }
        RunSweep(G, "every zone open");

        // v0.44 playtest: you could walk into a hill in the Old Orchard. Hills, cliffs, ruined houses, city blocks and mine
        // adits past the edges have no walls, so none may reach into a side area or the main strip
        {
            int into = 0;
            foreach (var e in World.EdgeBig)
            {
                var c = new Vector2(e.x, e.y); float rr = e.z;
                bool hit = Mathf.Abs(c.x) - rr < World.HalfW && c.y + rr > 0 && c.y - rr < World.WorldEnd;
                foreach (var a in World.Areas)
                {
                    if (a.cave) continue;
                    float dx = Mathf.Max(Mathf.Max(a.x0 - c.x, 0), c.x - a.x1), dz = Mathf.Max(Mathf.Max(a.z0 - c.y, 0), c.y - a.z1);
                    if (dx * dx + dz * dz < rr * rr) { hit = true; Console.WriteLine($"   edge {(new[] { "hill", "ruined house", "city block", "mine adit" })[(int)e.w]} at ({c.x:0.0}, {c.y:0.0}) reaches {rr:0.0} m into {a.name}"); }
                }
                if (hit) into++;
            }
            Check(World.EdgeBig.Count > 20 && into == 0, $"no hill or ruin past the edge reaches into a place you can walk ({World.EdgeBig.Count} of them, {into} reaching in)");
            // v0.44 playtest (Metro): the way out of every cave is clear - no boulder within 2.6 m either side of it, 3.5 m deep
            int doorsChecked = 0, crowded = 0;
            foreach (var cd in G.world.Root.GetComponentsInChildren<CaveDoor>(true))
            {
                if (cd.enter || cd.area == null || !cd.area.cave || cd.area.id.StartsWith("exp_")) continue;
                if (cd.transform.parent != G.world.Root || cd.name != "Exit") continue;
                doorsChecked++;
                var dp = cd.transform.position;
                foreach (var rk in World.CaveRocks)
                    if (Mathf.Abs(rk.x - dp.x) < 2.6f + rk.z && rk.y - rk.w < dp.z + 2f && rk.y + rk.w > dp.z - 1.6f) { crowded++; Console.WriteLine($"    rock at ({rk.x:0.0}, {rk.y:0.0}) crowds the way out of {cd.area.id}"); }
            }
            Check(doorsChecked >= 3 && crowded == 0, $"the way out of every cave is clear of boulders ({doorsChecked} caves, {crowded} rocks in the way)");
        }

        // the world map: every place you can travel to drops you somewhere you can stand and walk from
        foreach (var n in MapNodes.All.Where(n => n.where != null))
        {
            var w = n.where();
            if (!w.HasValue) { Check(false, $"map pin {n.id} knows where it is"); continue; }
            var land = MapNodes.FreeSpot(w.Value);
            bool ok = Sweep.Free(land) && Sweep.CanReach(land, 1.2f);
            if (!ok) { Console.WriteLine($"   map pin {n.id}: landing spot {land} isn't reachable"); Sweep.Explain(land); }
            Check(ok, $"map travel to {n.name} lands somewhere you can walk from");
        }

        // supply drops: 40 drop days, every crate lands somewhere you can walk to
        int bad = 0, made = 0;
        for (int k = 0; k < 40; k++)
        {
            G.S.nights = 5 + k * 4; Frames(70);
            var d = G.drops.Current;
            if (d == null) continue;
            made++;
            if (!Sweep.CanReach(d.transform.position, 2.3f)) { bad++; Console.WriteLine($"   supply drop out of reach at {d.transform.position}"); Sweep.Explain(d.transform.position); }
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
        }
        Check(made >= 35 && bad == 0, $"supply drops always land where you can get to them ({made} drops, {bad} out of reach)");

        // Scout's digs, from all over the map
        G.S.dogState = 1; G.S.dogHp = 999; G.dog.Place();
        var sniff = typeof(Dog).GetField("sniffT", BindingFlags.Instance | BindingFlags.NonPublic);
        var point = typeof(Dog).GetField("pointing", BindingFlags.Instance | BindingFlags.NonPublic);
        var digF = typeof(Dog).GetField("dig", BindingFlags.Instance | BindingFlags.NonPublic);
        int digs = 0, badDigs = 0;
        var rnd = new System.Random(7);
        var cells = Sweep.ReachableCells(97);
        for (int k = 0; k < 400 && digs < 150; k++)
        {
            var at = cells[rnd.Next(cells.Count)];
            if (World.InBase(at, 4f) || World.AreaAt(at)?.id == "arena") continue; // (Scout never goes into the Crystal Storm)
            G.hud.win = HUD.Win.None;
            G.player.Teleport(at); Frames(2);
            point.SetValue(G.dog, null); digF.SetValue(G.dog, null);
            foreach (var old2 in Interactable.All.OfType<DigSpot>().ToList()) UnityEngine.Object.Destroy(old2.gameObject);
            Frames(1);
            for (int tries = 0; tries < 4; tries++)
            {
                sniff.SetValue(G.dog, 0f); Frames(1);
                if (point.GetValue(G.dog) != null) { point.SetValue(G.dog, null); continue; }
                break;
            }
            var spot = Interactable.All.OfType<DigSpot>().FirstOrDefault();
            if (spot == null) continue;
            digs++;
            if (!Sweep.CanReach(spot.transform.position, 1.9f)) { badDigs++; if (badDigs <= 3) { Console.WriteLine($"   dig spot out of reach at {spot.transform.position}"); Sweep.Explain(spot.transform.position); } }
        }
        foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
        Check(digs >= 100 && badDigs == 0, $"Scout only digs where you can get to it ({digs} digs, {badDigs} out of reach)");
        Console.WriteLine($"{passes} passed, {fails} failed");
        return fails == 0 ? 0 : 1;
    }

    // dotnet run -- profile: which scripts cost the most per frame (camp, out in a zone with enemies, a raid-ish crowd)
    static int Profile()
    {
        var gmGo = new GameObject("Game");
        GameObject.RunLifecycle = true;
        gmGo.AddComponent<GameManager>();
        var G = GameManager.I;
        G.SetFlag("intro"); G.SetFlag("customized");
        for (int c = 1; c <= 5; c++) G.SetFlag("chapter_" + c);
        typeof(GameManager).GetField("newGame", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G, false);
        G.S.loginClaimed = true; G.S.zonesUnlocked = World.ZoneCount;
        Frames(120);
        void Measure(string what, int frames)
        {
            G.hud.win = HUD.Win.None;
            profile = new Dictionary<string, long>();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Frames(frames);
            double total = sw.Elapsed.TotalMilliseconds / frames;
            double scripts = profile.Values.Sum() * 1000.0 / System.Diagnostics.Stopwatch.Frequency / frames;
            Console.WriteLine($"-- {what}: {scripts:0.00} ms of game scripts per frame ({total:0.0} ms with the test engine), {Enemy.All.Count} enemies, {GameObject.Everything.Count} objects");
            foreach (var kv in profile.OrderByDescending(k => k.Value).Take(12))
                Console.WriteLine($"   {kv.Key,-34} {kv.Value * 1000.0 / System.Diagnostics.Stopwatch.Frequency / frames:0.000} ms");
            profile = null;
        }
        G.player.Teleport(World.BaseCenter + new Vector3(0, 0, -3));
        Frames(5);
        Measure("camp", 300);
        G.player.Teleport(World.ZoneEntry(2) + new Vector3(0, 0, 20));
        for (int i = 0; i < 12; i++) Enemy.Spawn(EnemyKind.Raider, G.player.transform.position + new Vector3(i - 6, 0, 8), 2, false);
        DevTools.God = true;
        Measure("city ruins, 12 raiders on you", 300);
        G.player.Teleport(World.BaseCenter + new Vector3(0, 0, -3));
        for (int i = 0; i < 30; i++) { var e = Enemy.Spawn(EnemyKind.Raider, World.BaseCenter + new Vector3(i - 15, 0, -30), 0, false); e.raid = true; }
        Measure("raid on camp, 30 raiders", 300);
        return 0;
    }

    static void RunSweep(GameManager G, string when)
    {
        var starts = new List<Vector3> { World.BaseCenter + new Vector3(0, 0, -4) };
        starts.AddRange(World.Areas.Where(a => a.cave).Select(a => a.inside));
        var r = Sweep.Run(starts);
        Console.WriteLine($"-- sweep ({when}): {r.cells} walkable cells, {r.interactables} things to use, {r.nodes} resource nodes --");
        foreach (var p in r.problems) Console.WriteLine("   " + p);
        foreach (var p in r.problems.Take(3))
        {
            var m = System.Text.RegularExpressions.Regex.Match(p, @"at \((-?[\d.]+), (-?[\d.]+)\)");
            if (m.Success) Sweep.Explain(new Vector3(float.Parse(m.Groups[1].Value), 0, float.Parse(m.Groups[2].Value)));
        }
        Check(r.problems.Count == 0, $"everything can be reached and used ({when}): {r.problems.Count} problems");
        Check(r.unsupported == 0, $"solid ground under every walkable spot ({r.unsupported} holes)");
        var zf = ZFights(G.world.Root);
        foreach (var z in zf.Take(8)) Console.WriteLine("   flicker: " + z);
        Check(zf.Count == 0, $"no two flat things of different colours overlap at the same height (they flicker): {zf.Count}");
        Check(new[] { -4f, 0f, 2f, 4.2f, 8f }.All(x => Sweep.Supported(new Vector3(x, 0, -2.5f))), "solid ground by the Wayfarer caravan and the envoy (you used to fall through there)");
        // every door between places drops you somewhere you can stand (and inside the place it says)
        foreach (var a in World.Areas.Where(a => a.cave))
        {
            Check(Sweep.Free(a.inside) && a.Contains(a.inside), $"{a.id}: you arrive somewhere with room to stand");
            if (a.outside != Vector3.zero && !a.id.StartsWith("dun_") && a.id != "dive") Check(Sweep.Free(a.outside), $"{a.id}: and leave somewhere with room to stand ({a.outside})");
        }
        // nothing starts stuck in a wall (you couldn't hit it)
        foreach (var e in Enemy.All) Check((Obstacles.Resolve(e.transform.position, e.radius * 0.8f) - e.transform.position).magnitude < 0.6f, $"{e.kind} at {e.transform.position} isn't stuck in a wall");
        // v0.42: every map pin lands you (Travel / Walk there) somewhere you can stand and walk on from
        foreach (var n in MapNodes.All)
        {
            var w = n.where?.Invoke();
            if (!w.HasValue) continue;
            var land = MapNodes.FreeSpot(w.Value);
            Check(Sweep.Free(land) && Sweep.CanReach(land, 1.5f), $"map pin {n.id}: lands you somewhere you can walk from ({land})");
        }
    }

    // v0.44: characters whose model has a skeleton get arms and legs that follow the game's swings
    static void LimbChecks(GameManager G)
    {
        GameObject FakeRigged(string key, int seed)
        {
            // bones where a chibi's joints are, each turned some random way (like a real export's bone axes)
            var rnd = new System.Random(seed);
            Quaternion R() => Quaternion.Euler((float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 360f);
            var root = new GameObject("fake " + key);
            // a skinned mesh like the real exports (no MeshFilter: NewArt has to size it from the skinned mesh)
            var body = new GameObject(key);
            body.transform.SetParent(root.transform, false); body.transform.localPosition = new Vector3(0, 0.6f, 0); body.transform.localScale = new Vector3(0.7f, 1.2f, 0.5f);
            var skin = body.AddComponent<SkinnedMeshRenderer>(); skin.sharedMesh = new Mesh(); skin.localBounds = skin.sharedMesh.bounds;
            var arm = Art.Node("Armature", root.transform, Vector3.zero); arm.localRotation = R();
            Transform Bn(string n, Transform par, Vector3 at) { var b = new GameObject(n).transform; b.SetParent(par, false); b.position = at; b.rotation = R(); return b; }
            var hips = Bn("Hips", arm, new Vector3(0, 0.32f, 0)); var spine = Bn("Spine", hips, new Vector3(0, 0.48f, 0));
            var chest = Bn("Chest", spine, new Vector3(0, 0.6f, 0)); Bn("Head", chest, new Vector3(0, 0.7f, 0));
            foreach (var sd in new[] { ("L", -1f), ("R", 1f) })
            {
                var ua = Bn("UpperArm." + sd.Item1, chest, new Vector3(0.15f * sd.Item2, 0.6f, 0));
                var la = Bn("LowerArm." + sd.Item1, ua, new Vector3(0.26f * sd.Item2, 0.47f, 0));
                var ha = Bn("Hand." + sd.Item1, la, new Vector3(0.33f * sd.Item2, 0.38f, 0));
                Bn("Grip." + sd.Item1, ha, new Vector3(0.37f * sd.Item2, 0.33f, 0));
                var ul = Bn("UpperLeg." + sd.Item1, hips, new Vector3(0.1f * sd.Item2, 0.32f, 0));
                var ll = Bn("LowerLeg." + sd.Item1, ul, new Vector3(0.1f * sd.Item2, 0.16f, 0));
                Bn("Foot." + sd.Item1, ll, new Vector3(0.1f * sd.Item2, 0.06f, 0));
            }
            root.SetActive(false);
            Resources.Fake["Models/" + key] = root;
            return root;
        }
        void ClearCache() { var c = typeof(NewArt).GetField("cache", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null); c.GetType().GetMethod("Clear").Invoke(c, null); }
        Transform Bone(Transform under, string n) => under.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == n);
        FakeRigged("Player", 1); FakeRigged("PlayerGirl", 2); ClearCache();
        int body0 = G.S.body, weapon0 = G.S.weapon;
        var results = new List<Vector3[]>();
        for (int girl = 0; girl < 2; girl++)
        {
            G.S.body = girl; G.player.BuildModel(); Frames(2);
            var prig = Priv<Models.Rig>(G.player, "rig");
            var ppup = Puppet.Of(prig);
            var limbs = ppup != null ? ppup.limbs : null;
            Check(limbs != null, $"a model with a skeleton gets arms and legs ({(girl == 1 ? "girl" : "boy")})");
            if (limbs == null) continue;
            G.player.enabled = false; // hold the player's own animation still while we pose the block rig by hand
            Vector3 Dir(string a, string b) => limbs.transform.InverseTransformDirection(Bone(prig.root, b).position - Bone(prig.root, a).position).normalized;
            void PoseIt(Vector3 aL, Vector3 aR, Vector3 lL, Vector3 lR)
            {
                prig.armL.localEulerAngles = aL; prig.armR.localEulerAngles = aR; prig.legL.localEulerAngles = lL; prig.legR.localEulerAngles = lR;
                for (int i = 0; i < 40; i++) limbs.Pose(0.05f);
            }
            var rec = new List<Vector3>();
            PoseIt(Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero);
            var mdl = prig.root.GetComponentsInChildren<Transform>(true).First(t => t.name == "model " + (girl == 1 ? "PlayerGirl" : "Player"));
            var blocksP = prig.root.GetComponentsInChildren<Renderer>(true).Where(r => !r.transform.IsChildOf(mdl) && r.GetComponent<MeshFilter>() != null && r.transform.IsChildOf(prig.root) && !r.transform.IsChildOf(prig.hand)).ToList();
            var skinB = NewArt.LocalBounds(prig.root, mdl.GetComponentsInChildren<Renderer>(true).ToList());
            Check(skinB.size.y > 1.2f && skinB.size.y < 2.2f && skinB.min.y > -0.05f && skinB.min.y < 0.2f, $"the skinned model is sized and stood on the ground like the blocks ({skinB.size.y:0.00} tall, from {skinB.min.y:0.00})");
            Check(mdl.GetComponentsInChildren<SkinnedMeshRenderer>(true).All(k => k.localBounds.size.y > 1.5f * 1.2f), "and its box is widened so a raised arm isn't cut off");
            var restR = Dir("UpperArm.R", "LowerArm.R");
            Check(restR.y < -0.8f, $"standing still the arms hang down, closer in than the model's A pose ({restR})");
            rec.Add(restR);
            PoseIt(Vector3.zero, new Vector3(-90, 0, 0), Vector3.zero, Vector3.zero);
            var up = Dir("UpperArm.R", "LowerArm.R");
            Check(up.z > 0.8f, $"when the game raises the right arm in front, the model's arm comes up in front ({up})");
            Check(limbs.Elbow(1) > 20f && Dir("LowerArm.R", "Hand.R").y > up.y + 0.1f, $"and the elbow bends ({limbs.Elbow(1):0} degrees)");
            Check((prig.hand.position - Bone(prig.root, "Grip.R").position).magnitude < 1e-3f, "what you hold sits in the model's hand");
            rec.Add(up); rec.Add(Dir("LowerArm.R", "Hand.R"));
            PoseIt(Vector3.zero, new Vector3(-165, 0, 0), Vector3.zero, Vector3.zero);
            Check(limbs.Twist < -10f, $"winding up a swing over your head turns the chest ({limbs.Twist:0})");
            var over = Dir("UpperArm.R", "LowerArm.R");
            Check(over.y > 0.5f, $"and the arm goes up over the head ({over})");
            rec.Add(over);
            PoseIt(new Vector3(0, 0, -140), Vector3.zero, Vector3.zero, Vector3.zero);
            var wave = Dir("UpperArm.L", "LowerArm.L");
            Check(wave.y > 0.3f && wave.x < -0.1f, $"a wave (the arm up and out to the side) works too ({wave})");
            PoseIt(Vector3.zero, Vector3.zero, new Vector3(-30, 0, 0), new Vector3(30, 0, 0));
            var lf = Dir("UpperLeg.L", "LowerLeg.L"); var lb = Dir("UpperLeg.R", "LowerLeg.R");
            Check(lf.z > 0.3f && lb.z < -0.3f, $"legs step forward and back ({lf.z:0.00}, {lb.z:0.00})");
            var footR = Dir("LowerLeg.R", "Foot.R");
            rec.Add(lf); rec.Add(lb);
            // a leg swinging forward lifts its foot: the knee bends
            float maxKnee = 0f;
            for (int i = 0; i < 12; i++) { prig.legL.localEulerAngles = new Vector3(30 - i * 5, 0, 0); limbs.Pose(1f / 60f); maxKnee = Mathf.Max(maxKnee, limbs.Knee(0)); }
            Check(maxKnee > 8f, $"a leg swinging forward bends its knee ({maxKnee:0} degrees)");
            PoseIt(Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero);
            Check(Dir("UpperArm.R", "LowerArm.R") == restR || (Dir("UpperArm.R", "LowerArm.R") - restR).magnitude < 0.02f, "and it all settles back");
            results.Add(rec.ToArray());
            // walking for real: the player's own walk swings the model's legs and arms
            G.player.enabled = true;
            G.player.Teleport(World.BaseCenter + new Vector3(-6, 0, -4)); Frames(2);
            G.hud.win = HUD.Win.None;
            var walkFrom = G.player.transform.position;
            float minZ = 1, maxZ = -1, kneeMax = 0;
            Input.held.Add(KeyCode.W);
            for (int i = 0; i < 90; i++) { Frames(1); float zz = Dir("UpperLeg.L", "LowerLeg.L").z; minZ = Mathf.Min(minZ, zz); maxZ = Mathf.Max(maxZ, zz); kneeMax = Mathf.Max(kneeMax, Mathf.Max(limbs.Knee(0), limbs.Knee(1))); }
            Input.held.Remove(KeyCode.W);
            Check(maxZ - minZ > 0.3f && kneeMax > 8f, $"walking swings the model's legs ({minZ:0.00}..{maxZ:0.00}) and bends its knees ({kneeMax:0}; walked {(G.player.transform.position - walkFrom).magnitude:0.0} m, blocked {G.Blocked})");
            Frames(30);
        }
        // the bones' own axes don't matter: two exports with the bones turned different ways pose the same
        if (results.Count == 2)
        {
            float worst = 0; for (int i = 0; i < results[0].Length; i++) worst = Mathf.Max(worst, (results[0][i] - results[1][i]).magnitude);
            Check(worst < 0.01f, $"poses come out the same whichever way the bones' axes point ({worst:0.0000})");
        }
        G.S.body = body0; G.S.weapon = weapon0;
        // enemies too: a raider's bat goes in the model's hand, and its swing moves the model's arm
        FakeRigged("Raider", 3); ClearCache();
        var rd = Enemy.Spawn(EnemyKind.Raider, World.BaseCenter + new Vector3(32, 0, 26), 0, false); Frames(2);
        var rrig = Priv<Models.Rig>(rd, "rig");
        var rl = Puppet.Of(rrig)?.limbs;
        Check(rl != null && (rrig.hand.position - Bone(rrig.root, "Grip.R").position).magnitude < 1e-3f, "a raider's weapon is in its model's hand");
        var rw = Puppet.Of(Priv<Models.Rig>(Enemy.All.First(e => e.kind == EnemyKind.Wolf), "rig"));
        Check(rw == null || rw.limbs == null, "one-piece models (no skeleton) carry on as before");
        UnityEngine.Object.Destroy(rd.gameObject);
        Resources.Fake.Remove("Models/Player"); Resources.Fake.Remove("Models/PlayerGirl"); Resources.Fake.Remove("Models/Raider"); ClearCache();
        G.player.BuildModel(); Frames(2);
    }

    static int LimbDbg()
    {
        var gmGo = new GameObject("Game");
        GameObject.RunLifecycle = true;
        gmGo.AddComponent<GameManager>();
        var G = GameManager.I;
        G.SetFlag("intro"); G.SetFlag("customized");
        typeof(GameManager).GetField("newGame", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G, false);
        Frames(3);
        Settings.NewModels = true;
        Enemy.Spawn(EnemyKind.Wolf, World.BaseCenter + new Vector3(30, 0, 30), 0, false); Frames(1);
        LimbChecks(G);
        Console.WriteLine($"{passes} passed, {fails} failed");
        return fails;
    }

    // v0.46: flat things (ground, roads, lanes, pools, rugs) whose tops sit at the same height and overlap fight over the
    // same pixels: a flicker that comes and goes as the camera moves. Lists each pair of different colours (by name).
    public static List<string> ZFights(Transform root, float tol = 0.0006f)
    {
        var flats = new List<(Renderer r, Bounds b, float top, Color c)>();
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.gameObject.activeInHierarchy || !r.enabled) continue;
            var b = r.bounds;
            if (b.size.x < 0.3f || b.size.z < 0.3f || b.max.y > 1.2f) continue;
            if (b.size.y > 0.12f && !(b.size.x > 20f && b.size.z > 20f)) continue; // a thin slab, or a big ground block
            var e = r.transform.eulerAngles;
            bool level = Mathf.Abs(Mathf.DeltaAngle(e.x, 0)) < 1f && Mathf.Abs(Mathf.DeltaAngle(e.z, 0)) < 1f;
            bool square = Mathf.Abs(Mathf.DeltaAngle(e.y, Mathf.Round(e.y / 90f) * 90f)) < 1f; // turned any other way, its box is bigger than it is
            if (!level || !square) continue;
            flats.Add((r, b, b.max.y, r.sharedMaterial != null ? r.sharedMaterial.color : Color.white));
        }
        flats.Sort((a1, a2) => a1.b.min.x.CompareTo(a2.b.min.x));
        var found = new Dictionary<string, (int n, Vector3 at, float area)>();
        for (int i = 0; i < flats.Count; i++)
            for (int j = i + 1; j < flats.Count; j++)
            {
                var A = flats[i]; var B = flats[j];
                if (B.b.min.x > A.b.max.x) break;
                if (Mathf.Abs(A.top - B.top) > tol) continue;
                float ox = Mathf.Min(A.b.max.x, B.b.max.x) - Mathf.Max(A.b.min.x, B.b.min.x), oz = Mathf.Min(A.b.max.z, B.b.max.z) - Mathf.Max(A.b.min.z, B.b.min.z);
                if (ox < 0.05f || oz < 0.05f) continue;
                if (Mathf.Abs(A.c.r - B.c.r) + Mathf.Abs(A.c.g - B.c.g) + Mathf.Abs(A.c.b - B.c.b) < 0.03f) continue; // same colour: a fight you can't see
                string Name(Renderer r) => (r.transform.parent?.name ?? "-") + "/" + r.name;
                string key = string.Join(" vs ", new[] { Name(A.r), Name(B.r) }.OrderBy(x => x));
                var at = new Vector3((Mathf.Max(A.b.min.x, B.b.min.x) + Mathf.Min(A.b.max.x, B.b.max.x)) / 2, A.top, (Mathf.Max(A.b.min.z, B.b.min.z) + Mathf.Min(A.b.max.z, B.b.max.z)) / 2);
                found[key] = found.TryGetValue(key, out var f) ? (f.n + 1, f.at, f.area + ox * oz) : (1, at, ox * oz);
            }
        return found.OrderByDescending(k => k.Value.area).Select(kv => $"{kv.Key}: {kv.Value.n}x, {kv.Value.area:0.0} m2, e.g. {kv.Value.at}").ToList();
    }

    static int FeelDbg()
    {
        var gmGo = new GameObject("Game");
        GameObject.RunLifecycle = true;
        gmGo.AddComponent<GameManager>();
        var G = GameManager.I;
        G.SetFlag("intro"); G.SetFlag("customized");
        typeof(GameManager).GetField("newGame", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G, false);
        Frames(3);
        var t2 = ResourceNode.All.First(n => n.res == Res.Wood && !n.berries && n.Active && n.amount > 1);
        Console.WriteLine($"node {t2.name} active {t2.gameObject.activeInHierarchy} enabled {t2.enabled} vis {t2.Vis?.name} visParent {t2.Vis?.parent?.name}");
        var r0 = t2.Vis.localRotation;
        t2.Hit(t2.transform.position + new Vector3(-3f, 0, 0));
        for (int i = 0; i < 6; i++) { Frames(1); Console.WriteLine($"  f{i} angle {Quaternion.Angle(t2.Vis.localRotation, r0):0.00} up {t2.Vis.up}"); }
        return 0;
    }

    static int Sim()
    {
        var gmGo = new GameObject("Game");
        GameObject.RunLifecycle = true;
        GameManager gm;
        try { gm = gmGo.AddComponent<GameManager>(); }
        catch (TargetInvocationException e) { Console.WriteLine("Awake crashed: " + e.InnerException); return 1; }
        var G = GameManager.I;
        G.SetFlag("intro"); G.SetFlag("customized");
        G.S.stashBonus = 1000000; // the tests pile up resources; the Stash limit has its own test (v0.36)
        for (int c = 1; c <= 5; c++) G.SetFlag("chapter_" + c); // story scenes are tested on their own below
        typeof(GameManager).GetField("newGame", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G, false);
        Console.WriteLine($"world: {ExploreSite.All.Count} sites ({string.Join(", ", ExploreSite.All.Select(x => x.id + " " + x.room.ToString("0.0")))}), {TravelTower.All.Count} towers, {GameObject.Everything.Count} objects, {WalkIn.All.Count} walk-ins ({string.Join(" ", WalkIn.All.Select(w => w.id))}), {Obstacles.Count} wall boxes, {Fader.All.Count} faders, {ResourceNode.All.Count} nodes");

        // layout checks
        LayoutChecks(); // v0.38: the rules for the hand-laid zones (Tests/Layout.cs)
        var pages = new List<int>();
        foreach (var w in WalkIn.All)
        {
            var p = w.transform.position;
            Console.WriteLine($"  {w.id,-12} {w.title,-18} at ({p.x:0.0}, {p.z:0.0}) rot {w.transform.eulerAngles.y:0}  spots {w.spots.Count}  zone {World.ZoneAt(p.z)}");
            pages.AddRange(w.spots.Where(x => x.page >= 0).Select(x => x.page));
            for (int c = 0; c < 4; c++)
            {
                var corner = w.transform.TransformPoint(new Vector3((c & 1) == 0 ? -w.halfX - 0.3f : w.halfX + 0.3f, 0, (c & 2) == 0 ? -w.halfZ - 0.3f : w.halfZ + 0.3f));
                Check(Math.Abs(corner.x) < World.HalfW && corner.z > 0 && corner.z < World.WorldEnd, $"{w.id}: corner inside the map ({corner})");
            }
            foreach (var n in ResourceNode.All)
                Check(!w.Contains(n.transform.position, n.radius + 0.3f), $"{w.id}: resource node {n.name} isn't inside the building ({n.transform.position})");
            Vector3 door = w.transform.TransformPoint(new Vector3(0, 0, -w.halfZ - 1.6f));
            foreach (var n in ResourceNode.All)
            {
                var d = n.transform.position - door; d.y = 0;
                if (d.magnitude < n.radius + 0.5f) Console.WriteLine($"    note: {n.name} right in front of {w.id}'s door");
            }
            foreach (var o in WalkIn.All)
                if (o != w) Check((o.transform.position - w.transform.position).magnitude > 7f, $"{w.id} and {o.id} don't overlap");
        }
        pages.Sort();
        Check(pages.SequenceEqual(Enumerable.Range(0, Diary.Pages.Length)), $"each diary page is hidden exactly once ({string.Join(",", pages)})");
        var ranger = WalkIn.All.FirstOrDefault(w => w.id == "ranger");
        var note2 = UnityEngine.Object.FindObjectsByType<NotePickup>(FindObjectsSortMode.None);
        Check(ranger != null && ranger.Contains(World.RangerCabin + new Vector3(1.6f, 0, 0)), "ranger's log lies inside the ranger's cabin");

        Frames(5);
        G.S.loginClaimed = true; // skip the daily calendar popup so the game isn't paused
        Frames(300);

        // walk into a Maple Street house, search a cupboard, walk out
        var house = WalkIn.All.First(w => w.id.StartsWith("maple"));
        G.player.Teleport(house.transform.position);
        Frames(60);
        Check(WalkIn.Current == house, "standing in a house makes it the current building");
        Check(house.fader.Alpha < 0.2f, $"its roof faded (alpha {house.fader.Alpha:0.00})");
        var spot = house.spots[0];
        G.player.Teleport(spot.transform.position);
        Frames(2);
        int coins = G.S.coins, items = G.S.items.Sum(), carried = G.CarriedCount, stored = G.S.stored.Sum();
        Check(spot.Available, "the search spot is available when you're inside");
        G.DepositAll(); carried = 0;
        spot.Interact(G.player);
        Frames(90);
        Check(spot.Searched, "searching finishes and is remembered");
        TakeOpen();
        var lc = Chests.Find("loot_" + spot.id); if (lc != null) Chests.TakeAll(lc); // a diary page can open instead of the chest window
        Check(lc == null || lc.items.Count == 0 || G.CarriedCount >= G.S.backpackCap, "what was in it is in your backpack now");
        Check(G.S.coins != coins || G.S.items.Sum() != items || G.CarriedCount != carried || G.S.stored.Sum() != stored || G.S.Stat("searched") == 1, "searching gave something (or an empty message)");
        Check(!spot.Available, "a searched spot can't be searched again");
        Check(G.S.flags.Contains("loot_" + spot.id), "the searched flag is in the save");
        if (spot.page >= 0) Check(G.HasFlag("page_" + spot.page), "the diary page was found");
        G.hud.win = HUD.Win.None;
        G.player.Teleport(house.transform.TransformPoint(new Vector3(0, 0, -house.halfZ - 4f)));
        Frames(90);
        Check(WalkIn.Current == null, "leaving the house clears it");
        Check(house.fader.Alpha == 1f, "roof is solid again outside");

        // smooth movement: ease in/out, legs follow steps without popping, fall-over animation, respawn
        {
            G.hud.win = HUD.Win.None;
            G.player.Teleport(World.BaseCenter + new Vector3(-4, 0, 4));
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            Frames(30);
            G.mobile.enabled = false; // we drive the joystick value directly
            var rig = Priv<Models.Rig>(G.player, "rig");
            var pt = G.player.transform;
            float LegAngle() { float a = rig.legL.localEulerAngles.x; return a > 180 ? a - 360 : a; }
            var speeds = new List<float>(); var legs = new List<float>();
            Vector3 last = pt.position;
            for (int i = 0; i < 90; i++)
            {
                GameInput.touchMove = i < 60 ? new Vector2(1, 0.3f).normalized : Vector2.zero;
                Frames(1);
                speeds.Add((pt.position - last).magnitude * 60f); last = pt.position;
                legs.Add(LegAngle());
            }
            Check(speeds[0] < 3f, $"starts moving gently (first frame {speeds[0]:0.0} m/s)");
            Check(speeds[40] > 6f, $"reaches full speed ({speeds[40]:0.0} m/s)");
            Check(speeds[61] > 1f && speeds[61] < speeds[59], $"slows down instead of stopping dead ({speeds[59]:0.0} -> {speeds[61]:0.0})");
            Check(speeds[89] < 0.05f, "comes to rest");
            float maxJump = 0; for (int i = 1; i < legs.Count; i++) maxJump = Math.Max(maxJump, Math.Abs(legs[i] - legs[i - 1]));
            Check(maxJump < 14f, $"legs never pop (biggest change per frame {maxJump:0.0} deg)");
            Check(Math.Abs(legs[0]) < 5f, $"first step starts from standing ({legs[0]:0.0} deg)");
            Check(Math.Abs(legs[89]) < 6f, $"feet settle back together ({legs[89]:0.0} deg)");
            Check(legs.Skip(20).Take(40).Max() > 25f, "legs swing properly while running");
            // a full circle of turning keeps the body banking within reason
            float maxRoll = 0;
            for (int i = 0; i < 120; i++)
            {
                float a = i / 120f * Mathf.PI * 2;
                GameInput.touchMove = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Frames(1);
                float r = rig.root.localEulerAngles.z; if (r > 180) r -= 360;
                maxRoll = Math.Max(maxRoll, Math.Abs(r));
            }
            GameInput.touchMove = Vector2.zero;
            Check(maxRoll > 2f && maxRoll < 20f, $"banks into turns ({maxRoll:0.0} deg)");
            Frames(40);
            G.player.Damage(9999);
            Frames(10);
            float x10 = rig.root.localEulerAngles.x;
            Frames(30);
            float x40 = rig.root.localEulerAngles.x;
            Check(x10 > 5f && x10 < 80f && x40 > 80f, $"falls over over time, not in one frame ({x10:0} then {x40:0} deg)");
            Frames(200);
            Check(!G.player.dead && Math.Abs(rig.root.localScale.x - 1f) < 0.01f && rig.root.localEulerAngles.x < 1f, "gets back up and pops back to normal size");
            G.mobile.enabled = true;
        }

        // this round of fixes: sprint, E closes menus, walls block hits, weapon upgrades, dev menu, slower gathering/offline
        {
            Console.WriteLine("\n-- sprint / E-close / walls / weapon tiers / dev menu --");
            void Press(KeyCode k) { Input.pressed.Add(k); Frames(1); Input.pressed.Clear(); }
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            G.player.Teleport(World.ZoneEntry(0) + new Vector3(0, 0, 4));
            Frames(30);
            G.mobile.enabled = false;
            var pt = G.player.transform;

            // sprint: faster, runs out after a few seconds, then comes back
            Vector3 last = pt.position; float walk = 0, sprint = 0, later = 0;
            GameInput.touchMove = new Vector2(1, 0); Frames(50); last = pt.position; Frames(10); walk = (pt.position - last).magnitude * 6f;
            Input.held.Add(KeyCode.LeftShift);
            Frames(20); last = pt.position; Frames(10); sprint = (pt.position - last).magnitude * 6f;
            Check(G.player.Sprinting && sprint > walk * 1.25f, $"Shift sprints ({walk:0.0} -> {sprint:0.0} m/s)");
            Frames(60 * 4);
            last = pt.position; Frames(10); later = (pt.position - last).magnitude * 6f;
            Check(!G.player.Sprinting && G.player.stamina < 0.2f && later < walk * 1.15f, $"sprint runs out after a few seconds (stamina {G.player.stamina:0.00}, {later:0.0} m/s)");
            Input.held.Clear();
            GameInput.touchMove = Vector2.zero;
            Frames(60 * 6);
            Check(G.player.stamina > 0.99f, "stamina refills while resting");
            GameInput.touchMove = new Vector2(0, -1); GameInput.touchSprint = true; Frames(20);
            Check(G.player.Sprinting, "pushing the stick all the way out sprints on mobile");
            GameInput.touchSprint = false; GameInput.touchMove = Vector2.zero; Frames(30);
            G.mobile.enabled = true;

            // E closes a window (but not the press that opened it)
            G.hud.Open(HUD.Win.Journal); Frames(20);
            Press(KeyCode.E);
            Check(G.hud.win == HUD.Win.None, "E closes the journal");
            G.hud.ShowOffline(new int[Data.ResCount], 3600); Frames(20);
            Press(KeyCode.E);
            Check(G.hud.win == HUD.Win.None, "E collects the welcome-back window");

            // walls block hits both ways
            var mhouse = WalkIn.All.First(w => w.id == "maple2");
            Vector3 inside = mhouse.transform.position, outside = mhouse.transform.TransformPoint(new Vector3(mhouse.halfX + 1.6f, 0, 0));
            Check(Obstacles.Blocked(inside, outside), "line of sight through a house wall is blocked");
            Check(!Obstacles.Blocked(World.ZoneEntry(0) + new Vector3(-2, 0, 3), World.ZoneEntry(0) + new Vector3(2, 0, 3)), "open ground isn't blocked");
            G.player.Teleport(inside);
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject); // only this wolf (a roaming one can walk in the door)
            Frames(10);
            var wolf = Enemy.Spawn(EnemyKind.Wolf, outside, 0, false);
            typeof(Enemy).GetField("angry", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(wolf, true);
            G.player.health = G.player.maxHealth;
            float hp0 = wolf.hp;
            G.S.weapon = (int)Item.None;
            for (int i = 0; i < 150; i++) { wolf.transform.position = outside; Frames(1); }
            Check(G.player.health >= G.player.maxHealth, $"wolf can't bite through the wall (health {G.player.health:0})");
            Invoke(G.player, "Attack");
            Check(wolf.hp >= hp0, "player can't hit the wolf through the wall either");
            UnityEngine.Object.Destroy(wolf.gameObject);
            Frames(5);

            // weapon upgrade line: needs the part, goes up one tier at a time
            G.S.items[(int)Item.Bat] = 1; G.S.batTier = 0; G.S.bowTier = 0;
            foreach (var id in new[] { "workbench", "gunsmith", "workshop" }) DevTools.Level(id, 3);
            int Up(string name) => Data.Recipes.FindIndex(r => r.name == name);
            var spiked = Data.Recipes[Up("Upgrade: Spiked Bat")];
            Check(spiked.show(), "Spiked Bat upgrade shows at the workbench");
            DevTools.AddRes(200);
            G.Craft(Up("Upgrade: Spiked Bat"));
            Check(G.S.batTier == 0, "can't upgrade without the part");
            Check(G.GivePart(Item.Nails, 1f, Vector3.zero) && G.Has(Item.Nails), "nails drop while you need them");
            Check(!G.GivePart(Item.Nails, 1f, Vector3.zero), "but only one at a time");
            G.Craft(Up("Upgrade: Spiked Bat"));
            Check(G.S.batTier == 1 && !G.Has(Item.Nails) && Data.Name(Item.Bat) == "Spiked Bat" && Data.Weapon(Item.Bat).dmg > 16, "bat -> spiked bat, nails used up");
            Check(!spiked.show() && Data.Recipes[Up("Upgrade: Metal Bat")].show(), "next upgrade replaces the old one in the list");
            Check(!G.GivePart(Item.Nails, 1f, Vector3.zero), "nails stop dropping once you're past that tier");
            string[] batRecipes = { "Upgrade: Metal Bat", "Upgrade: Machete", "Upgrade: Fighter Axe", "Upgrade: Twin Daggers", "Upgrade: War Spear", "Upgrade: Sword", "Upgrade: Crystal Sword" };
            float Dps() => Data.Weapon(Item.Bat).dmg / Data.Weapon(Item.Bat).rate;
            float lastDmg = Dps();
            foreach (var rn in batRecipes)
            {
                var rc = Data.Recipes[Up(rn)];
                G.S.items[(int)rc.needItem] = 1;
                G.Craft(Up(rn));
                foreach (var j in G.S.jobs) j.endTicks = 0;
                Frames(2);
                Check(Data.Name(Item.Bat) == rn.Substring(9) && Dps() > lastDmg, $"{rn.Substring(9)}: more damage per second ({Data.Weapon(Item.Bat).dmg} dmg / {Data.Weapon(Item.Bat).rate}s = {Dps():0})");
                lastDmg = Dps();
            }
            Check(G.S.batTier == 8 && Data.Name(Item.Bat) == "Crystal Sword" && Data.Weapon(Item.Bat).crystal, "bat line ends at the Crystal Sword (full damage vs mutants)");
            G.S.items[(int)Item.Bow] = 1;
            G.Craft(Up("Upgrade: Hunting Bow"));
            Check(G.S.bowTier == 0, "bow needs sinew first");
            foreach (var rn in new[] { "Upgrade: Hunting Bow", "Upgrade: Longbow" })
            {
                G.S.items[(int)Data.Recipes[Up(rn)].needItem] = 1;
                G.Craft(Up(rn)); foreach (var j in G.S.jobs) j.endTicks = 0; Frames(2);
            }
            Check(Data.Recipes[Up("Pulley Set")].show(), "Ada can build the pulley set for the last bow upgrade");
            G.Craft(Up("Pulley Set")); foreach (var j in G.S.jobs) j.endTicks = 0; Frames(2);
            G.Craft(Up("Upgrade: Compound Bow")); foreach (var j in G.S.jobs) j.endTicks = 0; Frames(2);
            Check(G.S.bowTier == 3 && Data.Name(Item.Bow) == "Compound Bow" && Data.Weapon(Item.Bow).dmg > 40, "bow line: hunting -> long -> compound");
            G.player.SelectWeapon(Item.Bat); Frames(2);
            Check(Priv<string>(G.player, "heldKey") == "Bat8", "the crystal sword model is what's in your hand");
            foreach (var p in Data.Parts) Check(!string.IsNullOrEmpty(Data.PartWhere(p)), "hint for where to find " + Data.Name(p));

            // offline gathering is capped
            DevTools.Recruit("mara"); G.world.SurvivorById("mara").Save.assigned = 0;
            G.S.lastSaveTicks = DateTime.UtcNow.AddHours(-10).Ticks;
            int wood0 = G.S.stored[0];
            Invoke(G, "GiveOfflineEarnings");
            var got = Priv<int[]>(G.hud, "offline");
            Check(got != null && got[0] > 0 && got[0] <= 60, $"10 hours away with one worker is a small top-up ({got?[0]} wood)");
            G.hud.win = HUD.Win.None;

            // dev menu: password, lockout, story jumps
            Check(!DevTools.TryPassword("123") && !DevTools.Unlocked, "wrong password stays locked");
            DevTools.TryPassword("000"); DevTools.TryPassword("999");
            Check(!DevTools.TryPassword("132"), "three wrong tries lock it for a while");
            Time.unscaledTime += 31f;
            Check(DevTools.TryPassword("132") && DevTools.Unlocked, "132 unlocks the dev menu");
            G.quests.JumpTo(QuestManager.NorthPassStep);
            Frames(5);
            Check(G.S.quest == QuestManager.NorthPassStep, $"jumped to '{G.quests.Current.title}'");
            Check(G.S.zonesUnlocked >= 3 && G.Built("radio") && G.Built("workshop") && G.world.SurvivorById("ada").Recruited && G.Has(Item.MetalPickaxe),
                "jumping fills in everything before it (gates, buildings, survivors, tools)");
            DevTools.TeleportToQuest(); Frames(5);
            Check(Vector3.Distance(G.player.transform.position, G.world.Spot("gate3")) < 6f, "teleport to the quest marker");
            G.quests.JumpTo(G.quests.steps.Count - 1); Frames(5);
            Check(G.S.zonesUnlocked == 5 && G.HasFlag("boss_Heart") && G.world.SurvivorById("ilse").Recruited, "jump to the end opens the whole map");
            int coins0 = G.S.coins; G.hud.Open(HUD.Win.Dev); DevTools.AddRes(10000); G.S.coins += 1000;
            Check(G.S.stored[2] >= 10000 && G.S.coins == coins0 + 1000, "loot buttons add as much as you want");
            G.player.health = G.player.maxHealth; DevTools.God = true; G.player.Damage(50); Check(G.player.health >= G.player.maxHealth, "god mode takes no damage");
            DevTools.God = false; G.hud.win = HUD.Win.None;
            Frames(10);
        }

        // round 3: workers, aim help, food, build mode, raids, bosses, renamed engineer, loot pins
        {
            Console.WriteLine("\n-- workers / aim / food / build mode / raids / bosses --");
            G.S.adFree = true; // the placeholder interstitials pause the game when you change zones
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            G.S.quest = G.quests.steps.Count - 1; // free play: everything open
            Check(G.world.SurvivorById("ada").displayName == "Ruvim", "the engineer is called Ruvim now");

            // old saves: Fighter Axe / Sword map onto the longer line
            var old = new SaveData { batTier = 4, meleeVer = 0 };
            typeof(SaveSystem).GetMethod("Fix", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { old });
            Check(old.batTier == 7 && old.meleeVer == 1, "an old save's Sword is still a Sword");

            // workers: only gather in daylight
            var mara = G.world.SurvivorById("mara");
            mara.Save.assigned = 0; G.S.fedTime = 0;
            G.S.time = 0.9f; Frames(5);
            int w0 = G.S.stored[0]; Frames(60 * 30);
            Check(G.S.stored[0] == w0, "workers rest at night (nothing gathered)");
            G.S.time = 0.4f; Frames(5);
            w0 = G.S.stored[0]; Frames(60 * 60);
            int perMin = G.S.stored[0] - w0;
            Check(perMin >= 1 && perMin <= 4, $"a worker brings in a few wood a minute by day ({perMin}/min)");

            // food: feed workers, buffs, bait
            G.S.items[(int)Item.Berries] = 4;
            Check(!G.FeedWorkers(Item.Berries), "feeding workers berries takes 5 of them");
            G.S.items[(int)Item.Berries] = 10;
            float m0 = G.WorkerMult;
            Check(G.FeedWorkers(Item.Berries) && G.S.items[(int)Item.Berries] == 5 && G.WorkerMult > m0 * 1.3f, "fed workers gather 40% faster");
            G.S.items[(int)Item.BerryJuice] = 1; G.S.items[(int)Item.MeatSkewer] = 1; G.S.items[(int)Item.Stew] = 1;
            G.player.Eat(Item.BerryJuice); G.player.Eat(Item.MeatSkewer); G.player.Eat(Item.Stew);
            Check(G.S.buffSprint > 0 && G.S.buffDmg > 0 && G.S.buffGather > 0 && G.player.DamageMult > 1.2f, "juice, skewer and stew give their buffs");
            int jr = Data.Recipes.FindIndex(x => x.name == "Berry Juice");
            G.S.items[(int)Item.Berries] = 8; int juice0 = G.S.items[(int)Item.BerryJuice];
            G.Craft(jr);
            Check(G.S.items[(int)Item.BerryJuice] == juice0 + 1 && G.S.items[(int)Item.Berries] == 4, "berry juice is made at the campfire from 4 berries");
            G.S.buffDmg = G.S.buffSprint = G.S.buffGather = 0;

            G.player.Teleport(World.ZoneEntry(1) + new Vector3(0, 0, 12));
            Frames(5);
            G.player.health = G.player.maxHealth;
            var wolf = Enemy.Spawn(EnemyKind.Wolf, G.player.transform.position + new Vector3(6, 0, 0), 1, false);
            Bait.Throw(Item.RawMeat, G.player.transform.position + new Vector3(10, 0, 4));
            for (int i = 0; i < 180; i++) Frames(1);
            Check(G.player.health >= G.player.maxHealth && Vector3.Distance(wolf.transform.position, Bait.All[0].transform.position) < 2f, "a wolf goes for thrown meat instead of you");
            UnityEngine.Object.Destroy(wolf.gameObject); foreach (var b in Bait.All.ToArray()) UnityEngine.Object.Destroy(b.gameObject);
            Frames(2);

            // aim help: line shows while aiming a weapon, shots snap to an enemy near the line
            G.mobile.enabled = false;
            GameInput.simulateTouch = true;
            G.S.items[(int)Item.Bow] = 1; G.S.weapon = (int)Item.Bow;
            var pp = G.player.transform.position;
            var foe = Enemy.Spawn(EnemyKind.Boar, pp + Quaternion.Euler(0, 8, 0) * new Vector3(0, 0, 9), 1, false);
            foe.enabled = false; // v0.43: hold it still (it used to wander off the line now and then, and the check flaked)
            foreach (var other in Enemy.All.ToArray()) if (other != foe && Vector3.Distance(other.transform.position, pp) < 30f) UnityEngine.Object.Destroy(other.gameObject); // v0.46: and no roaming wolf near the line either
            GameInput.touchAim = new Vector2(0, 1);
            Frames(2);
            pp = G.player.transform.position;
            var line = G.world.Root.Find("AimLine");
            Check(line != null && line.gameObject.activeSelf, "aim line shows while you aim");
            var dir = G.player.AssistedAim(Data.Weapon(Item.Bow), out var locked);
            Check(locked == foe && Vector3.Angle(dir, foe.transform.position - pp) < 1f, $"aim assist snaps the shot to the enemy next to the line (locked {(locked == null ? "nothing" : locked.kind.ToString())})");
            Check(!G.player.AimOnSnow, "the aim line is white on grass");
            // v0.44 playtest: "the aiming should be red in snowy biomes, it's hard to see"
            // (no frames run out there: walking into the Frozen Station for the first time plays its arrival scene)
            var ppA = G.player.transform.position;
            G.player.transform.position = World.ZoneEntry(3) + new Vector3(0, 0, 12);
            typeof(Player).GetMethod("UpdateAimGuide", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(G.player, new object[] { false });
            var lineCol = line.GetComponent<Renderer>().sharedMaterial.color;
            Check(G.player.AimOnSnow && lineCol.r > 0.8f && lineCol.g < 0.3f && World.Snowy(World.ZoneEntry(3) + new Vector3(0, 0, 12)) && !World.Snowy(World.BaseCenter), $"on the snow of the Frozen Station the aim line turns red ({lineCol})");
            G.player.transform.position = ppA; Frames(2);
            GameInput.touchAim = Vector2.zero; Frames(2);
            Check(!line.gameObject.activeSelf, "and hides when you stop aiming");
            UnityEngine.Object.Destroy(foe.gameObject);
            GameInput.simulateTouch = false;
            G.mobile.enabled = true;

            // bosses shrug off ranged hits and charge
            var boss = Enemy.Spawn(EnemyKind.AlphaWolf, G.player.transform.position + new Vector3(0, 0, 14), 1, false);
            float bh = boss.hp;
            boss.Damage(100, false, false);
            Check(bh - boss.hp < 60f && Priv<float>(boss, "rageT") > 0, $"bosses take less from arrows and charge when shot from far ({bh - boss.hp:0} of 100)");
            UnityEngine.Object.Destroy(boss.gameObject); Frames(2);

            // the crystal brute's slam and shard volley actually land, even right next to its crystal wall
            var gate3 = G.world.gates.First(g => g.index == 3);
            G.player.Teleport(gate3.transform.position + new Vector3(0, 0, -7)); Frames(3);
            var brute = G.world.SpawnBoss(EnemyKind.CrystalBrute, gate3.transform.position + new Vector3(0, 0, -4.5f));
            G.player.health = G.player.maxHealth; DevTools.God = false;
            float lowest = G.player.health;
            for (int i = 0; i < 60 * 12; i++)
            {
                G.player.Teleport(brute.transform.position + new Vector3(0, 0, -2.6f)); // stand in the slam circle
                Frames(1);
                lowest = Math.Min(lowest, G.player.health);
                if (G.player.dead) break;
                if (G.player.health < 40) G.player.health = G.player.maxHealth;
            }
            Check(lowest < G.player.maxHealth - 25, $"standing next to the Crystal Brute hurts (lowest health {lowest:0})");
            float hitByShards = 0;
            G.player.health = G.player.maxHealth;
            G.player.Teleport(brute.transform.position + new Vector3(0, 0, -9f)); Frames(2);
            for (int i = 0; i < 60 * 10; i++)
            {
                float h0 = G.player.health;
                G.player.Teleport(brute.transform.position + new Vector3(0, 0, -9f));
                Frames(1);
                if (G.player.health < h0) hitByShards += h0 - G.player.health;
                if (G.player.health < 40) G.player.health = G.player.maxHealth;
            }
            Check(hitByShards > 0, $"its shard volleys hit you from range ({hitByShards:0} damage)");
            G.player.Teleport(brute.transform.position + new Vector3(0, 0, -12f)); Frames(1);
            brute.Damage(80, false, false);
            Check(Priv<float>(brute, "rageT") > 0, "sniping it makes it charge");
            UnityEngine.Object.Destroy(brute.gameObject); Frames(2);
            G.player.health = G.player.maxHealth;

            // build mode at camp: preview, place, mobs leave you alone, demolish for 80%
            G.player.Teleport(World.BaseCenter + new Vector3(6, 0, -3));
            G.player.aimDir = new Vector3(1, 0, 0);
            Frames(5);
            GameInput.simulateTouch = true; G.mobile.enabled = false;
            DevTools.AddRes(200);
            int placed0 = Placed.All.Count, wood0 = G.S.stored[0];
            G.hud.StartPlacing(5); // wooden wall
            Frames(3);
            var ghost = G.world.Root.Find("BuildGhost");
            Check(G.hud.BuildMode && ghost != null && ghost.gameObject.activeSelf, "build mode shows a see-through preview");
            Check(ghost.GetComponentsInChildren<Collider>(true).Length == 0, "the preview doesn't block anything");
            Check(G.hud.GhostOk, "open camp ground is a valid spot");
            Check(G.hud.PlaceNow() && Placed.All.Count == placed0 + 1 && G.S.stored[0] < wood0, "green button places it and pays for it");
            Frames(2);
            Check(!G.hud.GhostOk, "can't stack two things on the same spot");
            var mut = Enemy.Spawn(EnemyKind.Wolf, G.player.transform.position + new Vector3(-1.5f, 0, 0), 0, false);
            typeof(Enemy).GetField("angry", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(mut, true);
            mut.raid = true;
            G.player.health = G.player.maxHealth;
            for (int i = 0; i < 120; i++) { mut.transform.position = G.player.transform.position + new Vector3(-1.5f, 0, 0); Frames(1); }
            Check(G.player.health >= G.player.maxHealth, "enemies don't hurt you while you're building");
            UnityEngine.Object.Destroy(mut.gameObject);
            mara.Save.assigned = -1;
            var wall = Placed.All.Last();
            int[] before = (int[])G.S.stored.Clone();
            G.hud.StartDemolish();
            G.hud.DemolishPickAt(wall.Pos);
            Check(G.hud.DemolishPick == wall && G.hud.DemolishNow(), "pick it in demolish mode and take it down");
            Frames(2);
            var cost = Data.DecorCosts[5];
            bool refunded = true;
            for (int i = 0; i < cost.Length; i++) if (G.S.stored[i] - before[i] != Mathf.FloorToInt(cost[i] * 0.8f)) refunded = false;
            Check(refunded && !Placed.All.Contains(wall) && !G.S.decor.Contains(wall.save), "demolishing gives back 80% and removes it from the save");
            G.hud.StopBuilding(); GameInput.simulateTouch = false; G.mobile.enabled = true;
            G.player.Teleport(World.BaseCenter + new Vector3(30, 0, 40)); Frames(5);
            Check(!G.hud.BuildMode, "build mode is off");

            // raids: buildings take damage when you're not around
            foreach (var id in new[] { "workbench", "house1", "house2", "gunsmith", "workshop", "radio", "lab" }) DevTools.Build(id);
            G.S.bdmg.Clear();
            var w1 = G.world.PlaceDecor(5, World.BaseCenter + new Vector3(-9, 0, -6), 0);
            var t1 = G.world.PlaceDecor(7, World.BaseCenter + new Vector3(9, 0, 8), 0);
            G.player.Teleport(World.ZoneEntry(1) + new Vector3(0, 0, 20)); Frames(5);
            G.S.time = 0.85f; G.S.nextRaid = (int)Raids.Kind.Siege * 10;
            G.raids.StartRaid();
            Check(G.raids.Active && G.raids.Type == Raids.Kind.Siege, "a siege raid starts");
            var kinds = new HashSet<EnemyKind>();
            float dmgSeen = 0;
            for (int i = 0; i < 60 * 70; i++)
            {
                Frames(1);
                foreach (var e in Enemy.All) if (e.raid) kinds.Add(e.kind);
                if (i % 60 == 0)
                {
                    float d = 0;
                    foreach (var id in GameManager.RaidableBuildings) d += G.BuildingDamage(id);
                    foreach (var pl in Placed.All) d += pl.maxHp - pl.hp;
                    dmgSeen = Math.Max(dmgSeen, d);
                }
            }
            Check(kinds.Contains(EnemyKind.RaiderBrute) || kinds.Contains(EnemyKind.Bomber), $"siege brings brutes and bombers ({string.Join(", ", kinds)})");
            Check(dmgSeen > 50, $"raiders attack buildings and defenses ({dmgSeen:0} damage done)");
            bool anyWrecked = GameManager.RaidableBuildings.Any(id => G.Wrecked(id));
            Console.WriteLine($"  after the siege: {string.Join(", ", GameManager.RaidableBuildings.Where(id => G.BuildingDamage(id) > 0).Select(id => id + " " + G.BuildingDamage(id)))}");
            if (anyWrecked)
            {
                var wid = GameManager.RaidableBuildings.First(id => G.Wrecked(id));
                DevTools.AddRes(100);
                G.Repair(wid);
                Check(!G.Wrecked(wid) && G.BuildingDamage(wid) == 0, "a wrecked building can be repaired");
            }
            {   // v0.44 playtest: "no button to fix it" - the Build menu lists every damaged building with a Repair button
                var wid = G.Built("workshop") ? "workshop" : GameManager.RaidableBuildings.FirstOrDefault(b => G.Built(b));
                if (wid != null) {
                G.S.bdmg.Clear(); // (the siege above left others damaged too: their rows would come first)
                G.DamageBuilding(wid, 99999); DevTools.AddRes(100);
                var pp0 = G.player.transform.position; G.player.Teleport(World.BaseCenter); Frames(2);
                G.hud.Open(HUD.Win.Build); Frames(1);
                var rep = GuiFind(G.hud, "Repair");
                Check(G.Wrecked(wid) && rep.HasValue, $"the Build menu shows a Repair button for the wrecked {wid}");
                if (rep.HasValue) GuiClick(G.hud, rep.Value.center);
                Check(!G.Wrecked(wid) && G.BuildingDamage(wid) == 0, "and tapping it repairs it");
                G.hud.win = HUD.Win.None;
                // v0.44 playtest: "Ruvim's hut / Rook's workstation has no fix button" - E talks to them (they stand in front)
                foreach (var (sid, bid) in new[] { ("ada", "workshop"), ("rook", "gunsmith") })
                {
                    var keeper = G.world.SurvivorById(sid);
                    if (keeper == null) continue;
                    DevTools.Build(bid); int st0 = keeper.Save.state; keeper.Save.state = 2;
                    G.DamageBuilding(bid, 99999); DevTools.AddRes(100);
                    var rbK = Interactable.All.OfType<RuinBuilding>().First(b => b.id == bid);
                    Check(rbK.ruinVis.activeSelf && !rbK.builtVis.activeSelf, $"the wrecked {bid} looks wrecked (its ruin shows)");
                    Check(keeper.Prompt.Contains("repair"), $"{keeper.displayName}'s E prompt says the {bid} needs repairing ({keeper.Prompt})");
                    G.hud.OpenSurvivor(keeper); Frames(1);
                    var kr = GuiFind(G.hud, "Repair");
                    Check(kr.HasValue, $"{keeper.displayName}'s window has a Repair button when the {bid} is wrecked");
                    if (kr.HasValue) GuiClick(G.hud, kr.Value.center);
                    Check(!G.Wrecked(bid) && rbK.builtVis.activeSelf && !rbK.ruinVis.activeSelf, $"and it repairs the {bid} (built look back)");
                    G.hud.win = HUD.Win.None; keeper.Save.state = st0;
                }
                G.player.Teleport(pp0); Frames(2);
                }
            }
            G.S.time = 0.4f; Frames(5);
            Check(!G.raids.Active && !Enemy.All.Any(e => e.raid), "dawn ends the raid");

            // v0.44 playtest ("they disappeared when they hit the campfire"): thieves go to the stash, grab a sack and run
            {
                var pp1 = G.player.transform.position; G.player.Teleport(new Vector3(-22, 0, 50)); Frames(2); // (same zone: other zones' enemies sleep)
                var stashAt = G.world.Spot("stash");
                for (int r = 0; r < Data.BasicRes; r++) G.S.stored[r] = r == (int)Res.Wood ? 100 : 0;
                var thief = Enemy.Spawn(EnemyKind.Raider, World.BaseCenter + new Vector3(24, 0, 8), 0, false); thief.raid = true; // at the camp's edge, where raids come from
                thief.hp = thief.maxHp = 1e6f; // (turrets and guards from earlier tests are still about)
                float nearFire = 99f, grabbedAt = 99f;
                for (int i = 0; i < 60 * 40 && !thief.CarryingLoot && Enemy.All.Contains(thief); i++)
                {
                    G.hud.win = HUD.Win.None; // (a quest window popping up would pause everything)
                    Frames(1);
                    nearFire = Mathf.Min(nearFire, Vector3.Distance(thief.transform.position, World.BaseCenter));
                    if (thief.CarryingLoot) grabbedAt = Vector3.Distance(thief.transform.position, stashAt);
                }
                Check(thief.CarryingLoot && G.S.stored[(int)Res.Wood] < 100 && grabbedAt < 4f, $"a raid thief walks to the stash and grabs a sack of loot ({G.S.stored[(int)Res.Wood]} wood left, {grabbedAt:0.0} m from the stash)"
                    + (thief.CarryingLoot ? "" : $" [thief at {thief.transform.position}, stash {stashAt}, alive {Enemy.All.Contains(thief)}, enabled {thief.enabled}, blocked {G.Blocked}, win {G.hud.win}, cutscene {G.cutscene?.Playing}, raid {thief.raid}, hp {thief.hp}, dying {Priv<bool>(thief, "dying")}, stuck {Priv<float>(thief, "stuckT"):0.0}, target {Priv<Raids.Target>(thief, "raidTarget").pos}]"));
                Check(Enemy.All.Contains(thief), "and doesn't vanish on the spot");
                for (int i = 0; i < 30; i++) { G.hud.win = HUD.Win.None; Frames(1); }
                thief.hp = 1f; thief.Damage(9999f, true, false); Frames(3);
                Check(G.S.stored[(int)Res.Wood] == 100, "kill it before it gets away and the loot goes back in the stash");
                var thief2 = Enemy.Spawn(EnemyKind.Raider, World.BaseCenter + new Vector3(-24, 0, 8), 0, false); thief2.raid = true;
                thief2.hp = thief2.maxHp = 1e6f;
                bool grabbed2 = false; int t2 = 0;
                for (; t2 < 60 * 90 && Enemy.All.Contains(thief2); t2++) { G.hud.win = HUD.Win.None; Frames(1); grabbed2 |= thief2.CarryingLoot; }
                Check(grabbed2 && !Enemy.All.Contains(thief2) && G.S.stored[(int)Res.Wood] < 100, $"let it run and it gets away with the sack ({G.S.stored[(int)Res.Wood]} wood left, gone after {t2 / 60f:0} s)");
                G.player.Teleport(pp1); Frames(2);
            }

            // v0.44 playtest ("the boss doesn't follow me out of the biome"): enemies follow you over the zone line, then give up
            {
                var ppF = G.player.transform.position; int zuF = G.S.zonesUnlocked; G.S.zonesUnlocked = World.ZoneCount;
                var gates = G.world.Root.GetComponentsInChildren<ZoneGate>(true).Where(zg => zg.blocker.activeSelf).ToList();
                foreach (var zg in gates) zg.blocker.SetActive(false);
                bool god0 = DevTools.God; DevTools.God = true;
                var start = new Vector3(6, 0, World.ZoneLen + 9);
                G.player.Teleport(start); Frames(2);
                var chaser = Enemy.Spawn(EnemyKind.Boar, start + new Vector3(0, 0, 5), 1, false);
                for (int i = 0; i < 40; i++) { G.hud.win = HUD.Win.None; Frames(1); }
                Check(chaser.Pursuing, "an enemy that sees you comes after you");
                float minZ = 999f;
                for (int k = 0; k < 44; k++) { G.player.Teleport(G.player.transform.position + new Vector3(0, 0, -0.55f)); for (int i = 0; i < 10; i++) { G.hud.win = HUD.Win.None; Frames(1); minZ = Mathf.Min(minZ, chaser.transform.position.z); } }
                for (int i = 0; i < 60; i++) { G.hud.win = HUD.Win.None; Frames(1); minZ = Mathf.Min(minZ, chaser.transform.position.z); }
                Check(minZ < World.ZoneLen - 1f && chaser.Pursuing, $"and follows you over the line into the next zone (got to z {minZ:0.0}, the line is at {World.ZoneLen})");
                var home = start + new Vector3(0, 0, 5);
                G.player.Teleport(new Vector3(-24, 0, 30)); Frames(2);
                bool gaveUp = false;
                for (int i = 0; i < 60 * 6 && !gaveUp; i++) { G.hud.win = HUD.Win.None; Frames(1); gaveUp = chaser.GivingUp; }
                Check(gaveUp, "run far enough away and it loses interest after a few seconds");
                for (int i = 0; i < 60 * 40 && chaser.GivingUp; i++) { G.hud.win = HUD.Win.None; Frames(1); }
                Check(!chaser.GivingUp && Vector3.Distance(chaser.transform.position, home) < 4f && chaser.hp > chaser.maxHp * 0.9f, $"then it walks back home and heals ({Vector3.Distance(chaser.transform.position, home):0.0} m from home, {chaser.hp:0}/{chaser.maxHp:0} hp)");
                UnityEngine.Object.Destroy(chaser.gameObject);
                foreach (var zg in gates) zg.blocker.SetActive(true);
                DevTools.God = god0; G.S.zonesUnlocked = zuF; G.player.Teleport(ppF); Frames(2);
            }

            // archers keep their distance and shoot
            for (int w = 0; w < 600 && G.player.dead; w++) Frames(1); // wait out a knock-out from the fights above
            // a spot with a clear line to the archer (trees move whenever the world layout changes)
            Vector3 lane = World.ZoneEntry(1) + new Vector3(-10, 0, 30);
            foreach (var off in new[] { new Vector3(-10, 0, 30), new Vector3(10, 0, 30), new Vector3(-10, 0, 20), new Vector3(10, 0, 20), new Vector3(-14, 0, 40), new Vector3(14, 0, 40), new Vector3(-6, 0, 45), new Vector3(6, 0, 45), new Vector3(-18, 0, 25), new Vector3(18, 0, 25) })
            {
                var a0 = World.ZoneEntry(1) + off; var b0 = a0 + new Vector3(0, 0, 11);
                bool clear = !Obstacles.Blocked(a0, b0) && World.AreaAt(a0) == null && World.AreaAt(b0) == null
                    && ResourceNode.All.All(n => Mathf.Abs(n.transform.position.x - a0.x) > n.radius + 1.2f || n.transform.position.z < a0.z - 1.5f || n.transform.position.z > b0.z + 1.5f);
                if (clear) { lane = a0; break; }
            }
            G.player.Teleport(lane); Frames(5);
            DevTools.God = true;
            var archer = Enemy.Spawn(EnemyKind.RaiderArcher, G.player.transform.position + new Vector3(0, 0, 11), 1, false);
            // (not a raider: a raid archer heads for camp, and gets pulled back into the suburb right away)
            int arrowsSeen = 0;
            for (int i = 0; i < 60 * 6; i++) { Frames(1); arrowsSeen = Math.Max(arrowsSeen, GameObject.Everything.Count(g => g.GetComponent<EnemyProjectile>() != null)); }
            Check(arrowsSeen > 0, "raider archers shoot at you");
            Check(Vector3.Distance(archer.transform.position, G.player.transform.position) > 5f, "and keep their distance");
            UnityEngine.Object.Destroy(archer.gameObject);
            DevTools.God = false;
            G.S.bdmg.Clear();
            foreach (var pl in Placed.All.ToArray()) if (pl == w1 || pl == t1) UnityEngine.Object.Destroy(pl.gameObject);
            Frames(200);
        }

        // round 4: hauler trips + breakdowns, scarce deposits, explore sites, travel towers
        {
            Console.WriteLine("\n-- hauler / deposits / sites / towers --");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true;
            if (G.player.dead) { Console.WriteLine("  (the player was still knocked out from the boss fights - back up)"); G.player.Revive(G.player.maxHealth); }
            G.S.time = 0.3f;

            // spare parts at Ruvim's workshop
            DevTools.Level("workshop", 2); DevTools.Recruit("ada"); DevTools.AddRes(300);
            int sp0 = G.S.items[(int)Item.SpareParts];
            G.Craft(Data.Recipes.FindIndex(x => x.name == "Spare Parts x2")); foreach (var j in G.S.jobs) j.endTicks = 0; Frames(2);
            Check(G.S.items[(int)Item.SpareParts] == sp0 + 2, "Ruvim makes Spare Parts at the Workshop");
            Check(Data.Recipes.First(x => x.name == "Hauler Bot").needItem == Item.SpareParts, "robots need Spare Parts");

            // hauler: only goes when the backpack is full, walks home, rests, comes back
            G.AddRobot(1);
            var hauler = G.survivors.Last(x => x.robot && x.Role == 1);
            G.player.Teleport(World.ZoneEntry(1) + new Vector3(-6, 0, 14)); Frames(30);
            for (int i = 0; i < Data.ResCount; i++) G.S.carried[i] = 0;
            G.S.carried[1] = 10; Frames(60);
            Check(hauler.Save.haul == Survivor.HFollow && G.S.carried[1] == 10, "hauler leaves a half-empty backpack alone");
            G.S.carried[1] = G.S.backpackCap;
            int stone0 = G.S.stored[1];
            Frames(2);
            Check(hauler.Save.haul == Survivor.HHome && G.S.carried[1] == 0 && hauler.Save.cargo[1] == G.S.backpackCap, "full backpack: the hauler takes the whole load");
            typeof(Survivor).GetField("breakAt", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hauler, -1f); // this trip goes fine
            int tHome = 0;
            while (hauler.Save.haul == Survivor.HHome && tHome < 60 * 90) { Frames(1); tHome++; }
            Check(hauler.Save.haul == Survivor.HRest && G.S.stored[1] >= stone0 + G.S.backpackCap, $"it walks the load home ({tHome / 60f:0}s)");
            Check(Vector3.Distance(hauler.transform.position, World.BaseCenter) < 5f, "and is actually at camp");
            Frames(60 * 10);
            Check(hauler.Save.haul == Survivor.HRest, "rests at camp for a while");
            int tBack = 0;
            while (hauler.Save.haul != Survivor.HFollow && tBack < 60 * 120) { Frames(1); tBack++; }
            Check(hauler.Save.haul == Survivor.HFollow && Vector3.Distance(hauler.transform.position, G.player.transform.position) < 4f, $"then walks back to you ({tBack / 60f:0}s after resting)");
            // breakdown
            G.S.carried[2] = G.S.backpackCap; Frames(2);
            typeof(Survivor).GetMethod("BreakDown", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hauler, null);
            Frames(60 * 5);
            Check(hauler.Broken && hauler.Save.cargo[2] > 0, "sometimes it breaks down with your stuff");
            Check(hauler.Prompt.Contains("Spare Parts"), "it tells you it needs Spare Parts");
            G.S.items[(int)Item.SpareParts] = 0;
            hauler.Interact(G.player);
            Check(hauler.Broken, "can't fix it without Spare Parts");
            G.S.items[(int)Item.SpareParts] = 1;
            hauler.Interact(G.player);
            Check(!hauler.Broken && hauler.Save.haul == Survivor.HHome && G.S.items[(int)Item.SpareParts] == 0, "a Spare Part gets it going again");

            // robot limits, and robots don't grab the E prompt (managed from the Workshop)
            G.AddRobot(1);
            Check(G.RobotCount(1) == 1, "only one Hauler Bot");
            for (int i = 0; i < 5; i++) G.AddRobot(0);
            Check(G.RobotCount(0) == 3, $"at most 3 Helper Robots ({G.RobotCount(0)})");
            Check(!Data.Recipes.First(x => x.name == "Helper Robot").show(), "the Helper Robot recipe disappears at the limit");
            Check(!G.survivors.Any(x => x.robot && !x.Broken && x.Available), "robots can't be interacted with in the world");
            G.hud.OpenBuilding("workshop"); Frames(2); G.hud.win = HUD.Win.None;

            // mined-out stone stays gone for a couple of nights
            var rock = ResourceNode.All.First(n => n.res == Res.Stone && n.zone == 0 && n.Active);
            while (rock.Active) rock.Hit();
            G.S.time = 0.3f;
            Frames(60 * 130);
            Check(!rock.Active && G.S.depleted.Any(k => k.k == rock.Key), "a mined-out rock doesn't grow back in minutes");
            G.S.nights += 2; Frames(2);
            Check(rock.Active && !G.S.depleted.Any(k => k.k == rock.Key), "it's back after two nights");
            var tree = ResourceNode.All.First(n => n.res == Res.Wood && !n.berries && n.Active);
            while (tree.Active) tree.Hit();
            Frames(60 * 125);
            Check(tree.Active, "trees still grow back on their own");
            Check(tree.Showing && !tree.Falling && tree.Vis.up.y > 0.95f, "and it's standing up again when it does");

            // v0.43: game feel - a swing makes it lean away, running it dry plays a little show
            {
                var t2 = ResourceNode.All.First(n => n.res == Res.Wood && !n.berries && n.Active && n != tree && n.amount > 1);
                var r0 = t2.Vis.localRotation;
                var from = t2.transform.position + new Vector3(-3f, 0, 0);
                t2.Hit(from); Frames(4);
                Check(Quaternion.Angle(t2.Vis.localRotation, r0) > 1.5f, "a hit makes a tree lean");
                Frames(90);
                Check(Quaternion.Angle(t2.Vis.localRotation, r0) < 0.5f, "and it springs back upright");
                while (t2.Active) t2.Hit(from);
                Check(t2.Showing && t2.Falling, "a felled tree is still there for a moment, falling over");
                Check(t2.GetComponentsInChildren<Collider>(true).All(c => !c.enabled), "but it stops blocking you straight away");
                Frames(40);
                var up = t2.Vis.up;
                Check(up.x > 0.85f, $"it falls away from where you hit it from ({up.x:0.00}, {up.y:0.00}, {up.z:0.00})");
                Frames(40);
                Check(!t2.Showing && !t2.Falling, "after about a second it's gone");
                var rk = ResourceNode.All.First(n => n.res == Res.Stone && n.Active);
                while (rk.Active) rk.Hit(rk.transform.position + Vector3.forward);
                Check(rk.Showing && rk.Falling, "a mined-out rock crumbles rather than vanishing");
                Frames(35);
                Check(!rk.Showing && !rk.Falling, "and then it's gone too");
                var bush = ResourceNode.All.FirstOrDefault(n => n.berries && n.Active);
                if (bush != null) { while (bush.Active) bush.Hit(G.player.transform.position); Frames(25); Check(!bush.Showing, "picked-clean bushes pop and go"); }

                // pops add up, the backpack bonks, sounds get their own source, the camera settles
                G.hud.PopupAdd(G.player.transform.position, "Wood", Color.white);
                G.hud.PopupAdd(G.player.transform.position, "Wood", Color.white);
                G.hud.PopupAdd(G.player.transform.position, "Wood", Color.white);
                Check(G.hud.HasPopup("+3 Wood") && !G.hud.HasPopup("+1 Wood"), "three quick +1 Wood pops add up to one +3 Wood");
                Frames(100); // (gone from the screen, but a slow swing by hand still adds on)
                G.hud.PopupAdd(G.player.transform.position, "Wood", Color.white);
                Check(G.hud.HasPopup("+4 Wood"), "slow swings by hand still add up (1.7 s apart)");
                Frames(150);
                G.hud.PopupAdd(G.player.transform.position, "Wood", Color.white);
                Check(G.hud.HasPopup("+1 Wood"), "after a real pause it starts counting again");
                G.hud.BagBonk();
                Check(G.hud.Bonking > 0.9f, "a full backpack shakes its row");
                Frames(40);
                Check(G.hud.Bonking == 0f, "and stops shaking");
                Frames(60);
                bool wasMuted = Sfx.Muted; Sfx.Muted = false;
                int busy0 = Sfx.Busy;
                Sfx.Play(Sfx.Chop, 0.5f, 1f); Sfx.Play(Sfx.Hurt, 0.5f, 1.3f);
                Check(Sfx.Busy - busy0 == 2, $"two sounds at once use two more sources ({busy0} -> {Sfx.Busy})");
                Sfx.Muted = wasMuted;
                G.cam.Shake(0.6f); Frames(2);
                Check(!Settings.Shake || G.cam.Shaking > 0.3f, "camera shake starts");
                Frames(120); var rest0 = G.cam.Rest;
                G.cam.Kick(Vector3.right, 0.1f); Frames(3);
                Check(!Settings.Shake || G.cam.Kicked > 0.01f, "a melee kick nudges the camera");
                // v0.44: the follow used to ease from the shaken spot, so a kick dragged the camera's resting place along
                Check((G.cam.Rest - rest0).magnitude < 0.002f && (G.cam.transform.position - G.cam.Rest - G.cam.KickOffset).magnitude < 0.02f,
                    $"the kick is an offset on top of the follow, not a push to it ({(G.cam.Rest - rest0).magnitude:0.0000})");
                Frames(60);
                Check(G.cam.Shaking == 0f && G.cam.Kicked < 0.002f, "and both settle back to nothing");
            }

            // explore sites
            Check(ExploreSite.All.Count == 5, $"one explore site per zone ({ExploreSite.All.Count})");
            foreach (var site in ExploreSite.All)
            {
                var sp = site.transform.position;
                Check(Math.Abs(sp.x) < World.HalfW - 4 && World.ZoneAt(sp.z) == site.zone && !World.InsideBuilding(sp, 2f), $"{site.title} sits inside its zone, clear of buildings ({sp.x:0}, {sp.z:0})");
            }
            var junk = ExploreSite.All.First(x => x.id == "junkyard");
            G.player.Teleport(junk.transform.position + new Vector3(0, 0, -6)); Frames(5);
            Check(junk.Found, "walking up to a site discovers it");
            var cache = junk.GetComponentsInChildren<Cache>()[0];
            G.DepositAll();
            Check(cache.Ready, "its cache is full");
            cache.Interact(G.player);
            Check(G.hud.win == HUD.Win.Chest, "opening it shows what's inside (v0.26)");
            TakeOpen();
            Check(G.S.carried[2] >= 8 && !cache.Ready, "you take the loot into your backpack");
            G.S.nights += Cache.RefillNights * 4; Frames(2);
            Check(!cache.Ready && !cache.Available, "v0.44: a crate at a place like this is searched once - it doesn't refill");
            {
                // but a den's hoard out in the wild still comes back after a few nights
                // (one out on the road: the Old Orchard's dens are in a side area, where crates come back with the place)
                var hoard = Interactable.All.OfType<Cache>().FirstOrDefault(k => k.id.StartsWith("den_") && World.AreaAt(k.transform.position) == null);
                if (hoard != null)
                {
                    G.S.caches.RemoveAll(k => k.k == hoard.id); G.S.chests.RemoveAll(ch => ch.id == hoard.id);
                    hoard.Interact(G.player); TakeOpen(); G.hud.win = HUD.Win.None;
                    bool emptied = !hoard.Ready;
                    G.S.nights += Cache.RefillNights; Frames(2);
                    Check(emptied && hoard.Ready, $"a den's {hoard.label} out in the wild refills after a few nights");
                }
            }
            int richScrap = ResourceNode.All.Count(n => n.res == Res.Scrap && Vector3.Distance(n.transform.position, junk.transform.position) < 8f);
            Check(richScrap >= 4, $"the junkyard has rich scrap piles ({richScrap})");

            // travel towers
            Check(TravelTower.All.Count == 4, $"a travel tower ruin in each outer zone ({TravelTower.All.Count})");
            DevTools.Build("radio");
            var tw = TravelTower.InZone(2);
            G.player.Teleport(tw.transform.position + new Vector3(0, 0, -2)); Frames(3);
            Check(!TravelTower.AtTravelPoint(G.player.transform.position), "a ruined tower can't be used");
            DevTools.AddRes(200);
            tw.Interact(G.player);
            Check(tw.IsBuilt && TravelTower.AtTravelPoint(G.player.transform.position), "rebuild it and you can travel from it");
            Check(!TravelTower.AtTravelPoint(World.ZoneEntry(2) + new Vector3(20, 0, 40)), "but not from the middle of nowhere");
            Check(TravelTower.AtTravelPoint(G.world.Spot("radio")), "the Radio Mast at camp is the home stop");
            Check(!Obstacles.Blocked(tw.Arrive, tw.Arrive + new Vector3(0.1f, 0, 0.1f)) && !World.InsideBuilding(tw.Arrive), "you arrive next to the tower, not inside something");
            G.hud.Open(HUD.Win.Map); Frames(2); G.hud.win = HUD.Win.None;
            DevTools.God = false;
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, 6)); Frames(30);
        }

        // round 6: story scenes, lighting
        {
            Console.WriteLine("\n-- story scenes / lighting --");
            Check(RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Trilight && RenderSettings.ambientGroundColor.r < RenderSettings.ambientSkyColor.r,
                "three-tone ambient light (sides of things get shaded)");
            var cs = G.cutscene;
            G.S.flags.Remove("chapter_3");
            G.player.Teleport(World.ZoneEntry(3) + new Vector3(0, 0, 3)); Frames(2);
            cs.Chapter(3);
            Frames(60);
            Check(cs.Playing && cs.Title == "CHAPTER IV" && cs.Bars > 0.99f && G.Blocked && G.cam.cinematic, "a chapter scene: bars in, title card up, game paused");
            DrawHud(G);
            Frames(60 * 3);
            Check(cs.Line != null && cs.Shown < cs.Line.Length || cs.LineDone, "then the lines type themselves out");
            int shown0 = cs.Shown; Frames(10);
            Check(cs.LineDone || cs.Shown > shown0, "typing keeps going");
            DrawHud(G);
            int guard = 0;
            while (cs.Playing && guard++ < 60 * 40) Frames(1);
            Check(!cs.Playing && !G.cam.cinematic && G.cam.focus == null && !G.Blocked, $"it finishes on its own ({guard / 60f:0}s) and gives control back");
            Check(G.HasFlag("chapter_3"), "and only plays once");
            cs.Chapter(3); Frames(5);
            Check(!cs.Playing, "entering the zone again doesn't replay it");
            // tapping through
            G.S.flags.Remove("chapter_4");
            cs.Chapter(4);
            guard = 0;
            while (cs.Playing && guard++ < 60 * 40) { if (guard % 20 == 0) Input.pressed.Add(KeyCode.Space); Frames(1); Input.pressed.Clear(); }
            Check(!cs.Playing && guard < 60 * 8, $"space skips through quickly ({guard / 60f:0.0}s)");
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, 6)); Frames(5);
        }

        // round 5: walled areas behind debris, act 6, no z-fighting at the crater
        {
            Console.WriteLine("\n-- debris / walled areas / act 6 --");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true;
            Check(G.cam.Cam.nearClipPlane >= 1f, "camera near plane is 1m (depth precision)");
            var debris = G.world.Root.GetComponentsInChildren<Debris>(true);
            Check(debris.Length >= 12, $"lots of blocked areas to clear ({debris.Length})");
            foreach (var id in World.SiteIds) Check(debris.Any(d => d.id == "site_" + id), $"the {id} site is walled in behind debris");
            Check(debris.Count(d => d.id.StartsWith("stash")) >= 8, $"hidden stashes in every zone ({debris.Count(d => d.id.StartsWith("stash"))})");

            // the quarry: logs at the entrance, need an axe
            var quarry = ExploreSite.All.First(x => x.id == "quarry");
            var qd = debris.First(d => d.id == "site_quarry");
            // earlier tests jumped the story to the end (which clears every site): put the debris back
            foreach (var d in debris) { G.S.flags.Remove("cleared_" + d.id); d.blocker.SetActive(true); }
            Vector3 qc = quarry.transform.position, gate = qd.transform.position;
            Vector3 outside = gate + (gate - qc).normalized * 2f;
            Check(Obstacles.Blocked(outside, qc), "the logs block the way in");
            Vector3 side = qc + new Vector3(qc.x > 0 ? -6 : 6, 0, 0);
            Check(Obstacles.Blocked(side, qc), "and the wall blocks the sides");
            int axe1 = G.S.items[(int)Item.StoneAxe], axe2 = G.S.items[(int)Item.MetalAxe];
            G.S.items[(int)Item.StoneAxe] = G.S.items[(int)Item.MetalAxe] = 0;
            G.player.Teleport(outside); Frames(3);
            qd.Interact(G.player); Frames(60 * 5);
            Check(!qd.Cleared && qd.Prompt.Contains("axe"), "no axe, no clearing (and it says what you need)");
            G.S.items[(int)Item.StoneAxe] = axe1; G.S.items[(int)Item.MetalAxe] = Math.Max(1, axe2);
            // v0.46: with a full backpack the wood used to be lost; now it's left in a sack by the gate
            var carried0 = (int[])G.S.carried.Clone();
            G.S.carried[(int)Res.Stone] += Math.Max(0, G.S.backpackCap - G.CarriedCount);
            int bags0 = G.S.bags.Count;
            qd.Interact(G.player);
            Frames(60 * 2);
            Check(qd.Clearing && !qd.Cleared, "clearing takes a few seconds");
            Frames(60 * 3);
            Check(qd.Cleared && !qd.blocker.activeSelf && G.HasFlag("cleared_site_quarry"), "then the logs are gone for good");
            var sack = G.S.bags.Skip(bags0).FirstOrDefault();
            Check(sack != null && sack.res[(int)Res.Wood] > 0 && new Vector3(sack.x, 0, sack.z).magnitude > 0 && Vector3.Distance(new Vector3(sack.x, 0, sack.z), gate) < 6f,
                "and you get some wood out of it (a full backpack: it's left in a sack by the logs)");
            G.S.carried = carried0;
            foreach (var lb in G.world.Root.GetComponentsInChildren<LootBag>(true).Where(l => l.save == sack)) UnityEngine.Object.Destroy(lb.gameObject);
            if (sack != null) G.S.bags.Remove(sack);
            Check(!Obstacles.Blocked(outside, qc), "the way in is open");
            Check(Obstacles.Blocked(side, qc), "the rest of the wall still stands");
            // walk in
            G.mobile.enabled = false;
            for (int i = 0; i < 60 * 4; i++)
            {
                Vector3 to = qc - G.player.transform.position; to.y = 0;
                GameInput.touchMove = to.magnitude > 1f ? new Vector2(to.x, to.z).normalized : Vector2.zero;
                Frames(1);
            }
            GameInput.touchMove = Vector2.zero; G.mobile.enabled = true;
            Check(Vector3.Distance(G.player.transform.position, qc) < 2.5f, $"you can walk inside now ({Vector3.Distance(G.player.transform.position, qc):0.0}m from the middle)");

            // a hidden stash
            var sd = debris.First(d => d.id.StartsWith("stash1"));
            G.player.Teleport(sd.transform.position + (sd.transform.position - sd.transform.parent.position).normalized * 1.5f); Frames(3);
            sd.Interact(G.player); Frames(60 * 4);
            var sc = sd.transform.parent.GetComponentInChildren<Cache>();
            int st0 = G.S.Stat("stashes");
            Check(sd.Cleared && sc != null && sc.hidden && sc.Ready, "a cleared pocket has a hidden stash");
            sc.Interact(G.player); TakeOpen();
            Check(G.S.Stat("stashes") == st0 + 1 && !sc.Ready, "searching it counts as a found stash");

            // v0.23: no fences, a closed ring of junk piles, and any pile is a way in
            {
                var gas = ExploreSite.All.First(x => x.id == "gas");
                var gc = gas.transform.position;
                var piles = gas.GetComponentsInChildren<Debris>(true);
                Check(gas.GetComponentsInChildren<Transform>(true).All(t => t.name != "Wall"), "the Old Gas Station has no fence round it");
                Check(piles.Length >= 10 && piles.All(d => d.ring == "site_gas") && piles.Any(d => d.kind == Debris.Kind.Junk) && piles.Any(d => d.kind == Debris.Kind.Rubble),
                    $"it's ringed with scrap and rubble piles ({piles.Length})");
                foreach (var d in piles) { G.S.flags.Remove("cleared_" + d.id); d.blocker.SetActive(true); }
                Frames(2);
                float ringR = (piles[0].transform.position - gc).magnitude;
                int closed = 0;
                for (int k = 0; k < 24; k++)
                {
                    var outP = gc + new Vector3(Mathf.Sin(k * 15f * Mathf.Deg2Rad), 0, Mathf.Cos(k * 15f * Mathf.Deg2Rad)) * (ringR + 1.6f);
                    if (Obstacles.Blocked(outP, gc)) closed++;
                }
                Check(closed == 24, $"the ring is closed all the way round ({closed}/24)");
                Check(!Debris.RingOpen("site_gas") && G.quests.SitesCleared() < World.SiteIds.Length, "not open yet");
                var sidePile = piles.First(d => d.id != "site_gas" && d.kind == Debris.Kind.Junk);
                G.DepositAll(); // room in the backpack for what the pile gives
                int cl0 = G.S.Stat("cleared"), scrap0 = G.S.carried[(int)Res.Scrap] + G.S.stored[(int)Res.Scrap];
                var spOut = sidePile.transform.position + (sidePile.transform.position - gc).normalized * 1.4f;
                G.player.Teleport(spOut); Frames(3);
                sidePile.Interact(G.player); Frames(60 * 4);
                Check(sidePile.Cleared && !sidePile.blocker.activeSelf && Debris.RingOpen("site_gas"), "clearing a junk pile on the side opens a way in");
                Check(G.S.carried[(int)Res.Scrap] + G.S.stored[(int)Res.Scrap] > scrap0, "and gives you scrap");
                Check(!Obstacles.Blocked(spOut, gc) && !piles.First(d => d.id == "site_gas").Cleared, "you can get in there, and the front pile is still up");
                var another = piles.First(d => d.id != "site_gas" && d != sidePile);
                G.player.Teleport(another.transform.position + (another.transform.position - gc).normalized * 1.4f); Frames(3);
                another.Interact(G.player); Frames(60 * 4);
                Check(another.Cleared && G.S.Stat("cleared") == cl0 + 1, "a ring counts once for the 'clear the way' tasks, however many piles you clear");
                G.player.Teleport(World.BaseCenter + new Vector3(0, 0, 6)); Frames(3);
            }

            // act 6
            var aft = G.quests.steps.FindIndex(q => q.title.StartsWith("Aftermath"));
            Check(aft == QuestManager.HeartStep + 1 + QuestManager.CoastSteps && G.quests.steps.Last().title == "Free play", $"the Aftermath comes after the Heart and the Coast ({G.quests.steps.Count} story steps)");
            G.quests.JumpTo(aft); Frames(3);
            Check(G.S.quest >= aft && G.S.quest < G.quests.steps.Count - 1, $"finished saves land in the new chapter ({G.quests.Current.title})");
            G.quests.JumpTo(G.quests.steps.Count - 1); Frames(3);
            Check(World.SiteIds.All(id => G.HasFlag("cleared_site_" + id)) && G.S.batTier == Data.BatTiers.Length - 1, "jumping to the end clears every site and forges the Crystal Sword");
            Check(G.sideQuests.all.Count >= 13, $"more side quests ({G.sideQuests.all.Count})");
            DevTools.God = false;
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, 6)); Frames(30);
        }

        // let the world run for a while in a few places (enemies, survivors, raids, weather...)
        foreach (var z in new[] { 1, 2, 3, 4, 0 })
        {
            G.S.zonesUnlocked = 5;
            G.player.Teleport(World.ZoneEntry(z) + new Vector3(6, 0, 10));
            Frames(400);
        }
        G.S.time = 0.85f; // night
        Frames(600);

        {
            Console.WriteLine("\n-- ores / forge / caves / side areas / camp layout --");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true;
            G.S.time = 0.3f;
            Check(World.Areas.Count(a => !a.cave) == 4 && World.Areas.Count(a => a.cave && !a.lit && !a.id.StartsWith("dun_") && !a.id.StartsWith("vault_")) == 3, $"4 side areas and 3 caves ({string.Join(", ", World.Areas.Select(a => a.id))})");
            foreach (var r in new[] { Res.Iron, Res.Copper, Res.Coal, Res.Gold })
                Check(ResourceNode.All.Any(n => n.res == r && World.InCave(n.transform.position)), $"{Data.ResNames[(int)r]} can be mined in a cave");
            Check(!ResourceNode.All.Any(n => Data.IsOre(n.res) && !World.InCave(n.transform.position) && World.AreaAt(n.transform.position) == null && n.zone == 0), "no ore lying around on the main road at the start");
            foreach (var a in World.Areas.Where(a => !a.cave))
            {
                int nodes = ResourceNode.All.Count(n => a.Contains(n.transform.position));
                Check(nodes >= 6, $"{a.name} has things to gather ({nodes})");
            }

            // walls: a gap into each side area, closed everywhere else along the edge
            var walls = GameObject.Everything.Where(g => g.name == "InvisibleWall" && g.GetComponent<BoxCollider>() != null).ToList();
            bool WallAt(Vector3 p) => walls.Any(w =>
            {
                var c = w.transform.position; var sz = w.GetComponent<BoxCollider>().size;
                return Mathf.Abs(p.x - c.x) <= sz.x / 2 + 0.05f && Mathf.Abs(p.z - c.z) <= sz.z / 2 + 0.05f;
            });
            foreach (var a in World.Areas.Where(a => !a.cave))
            {
                float side = a.x0 >= 0 ? 1 : -1, x = side * (World.HalfW + 0.5f);
                int open = 0;
                for (float z = a.z0 + 1; z < a.z1 - 1; z += 0.5f) if (!WallAt(new Vector3(x, 0, z))) open++;
                Check(open >= 6, $"there's a way into the {a.name} ({open / 2f:0.#}m gap)");
            }
            int leaks = 0;
            for (float z = 2; z < World.WorldEnd - 2; z += 1f)
                foreach (float x in new[] { -World.HalfW - 0.5f, World.HalfW + 0.5f })
                    if (!WallAt(new Vector3(x, 0, z)) && World.AreaAt(new Vector3(x + Mathf.Sign(x) * 1.5f, 0, z)) == null) leaks++;
            Check(leaks == 0, $"the edge of the map is closed where there's no side area ({leaks} holes)");
            Check(GameObject.Everything.Count(g => g.name == "Ground " + "Old Orchard") == 1, "side areas have ground to walk on");

            // caves: in through the door, dark, lamp, out again
            var mine = World.Areas.First(a => a.id == "oldmine");
            var doors = GameObject.Everything.Select(g => g.GetComponent<CaveDoor>()).Where(d => d != null && d.area == mine).ToList();
            var inDoor = doors.FirstOrDefault(d => d.enter); var outDoor = doors.FirstOrDefault(d => !d.enter);
            Check(inDoor != null && outDoor != null, "the Old Mine has a way in and a way out");
            mine.refillAt = 0; // the earlier tests cleared every enemy and it's been under a minute: let the cave fill up again
            G.player.Teleport(mine.outside); Frames(60 * 4);
            inDoor.Interact(G.player);
            Check(G.Blocked, "going in fades to black (and you can't move meanwhile)");
            Frames(60);
            Check(World.InCave(G.player.transform.position) && World.AreaAt(G.player.transform.position) == mine, "you end up inside the mine");
            Check(!G.Blocked, "and can move again once the fade is done");
            Check(G.HasFlag("cave_oldmine"), "first visit is remembered");
            Frames(90);
            var sun = GameObject.Everything.Select(g => g.GetComponent<Light>()).First(l => l != null && l.type == LightType.Directional);
            Check(sun.intensity < 0.1f, $"it's dark in there (sun {sun.intensity:0.00})");
            var lamp = G.player.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.type == LightType.Point);
            Check(lamp != null && lamp.enabled && lamp.range < 9, "you carry a little light of your own");
            G.S.items[(int)Item.MinersLamp] = 1; Frames(2);
            Check(lamp.range >= 14, "a Miner's Lamp lights much further");
            G.S.items[(int)Item.MinersLamp] = 0;
            var bats = Enemy.All.Where(e => e.kind == EnemyKind.CaveBat && mine.Contains(e.transform.position)).ToList();
            Check(bats.Count > 0 && mine.pop.Contains(EnemyKind.CaveBat), $"cave bats live in the mine, and come back while you're away ({bats.Count})");
            var bat = bats.FirstOrDefault();
            if (bat != null)
            {
                bat.transform.position = G.player.transform.position + new Vector3(2, 0, 0);
                for (int i = 0; i < 120 && bat.hp > 0; i++) { bat.Damage(4, true, false); Frames(2); }
                Check(bat.hp <= 0, "and go down quickly");
            }
            // mining ore needs a pickaxe, gold a metal one
            var iron = ResourceNode.All.First(n => n.res == Res.Iron && mine.Contains(n.transform.position) && n.Active);
            var ironCarried0 = G.S.carried[(int)Res.Iron];
            while (iron.Active) iron.Hit();
            Check(G.S.carried[(int)Res.Iron] > ironCarried0 || G.S.stored[(int)Res.Iron] > 0, "iron ore comes out of iron rocks");
            Check(iron.Days == 3, "an iron vein takes a few nights to come back");
            Frames(60 * 125); G.S.nights += 3; Frames(2);
            Check(iron.Active, "and does come back");
            outDoor.Interact(G.player); Frames(60);
            Check(!World.InCave(G.player.transform.position) && Vector3.Distance(G.player.transform.position, mine.outside) < 2f, "leaving puts you back at the entrance");
            Frames(90);
            Check(sun.intensity > 0.3f, "and it's daylight again outside");
            // workers don't go caving
            Check(ResourceNode.Nearest(World.BaseCenter, Res.Iron, 4) == null || !World.InCave(ResourceNode.Nearest(World.BaseCenter, Res.Iron, 4).transform.position), "workers never get sent into caves");

            // the forge: needs iron found first, smelts, makes tools and the lamp
            var forgeRuin = Interactable.All.OfType<RuinBuilding>().First(b => b.id == "forge");
            bool d0 = G.S.discovered[(int)Res.Iron];
            G.S.discovered[(int)Res.Iron] = false;
            Check(!forgeRuin.canBuild(), "the Forge waits until you've found iron");
            G.S.discovered[(int)Res.Iron] = d0 || true;
            Check(forgeRuin.canBuild(), "find iron and you can build it");
            DevTools.Level("forge", 2); DevTools.AddRes(200);
            foreach (var bid in GameManager.RaidableBuildings) if (G.Wrecked(bid)) G.Repair(bid); // whatever the siege above happened to smash
            int Rec(string n) => Data.Recipes.FindIndex(x => x.name == n);
            void Make(string n) { G.Craft(Rec(n)); foreach (var j in G.S.jobs) j.endTicks = 0; Frames(2); }
            Make("Iron Bar"); Make("Iron Bar"); Make("Iron Bar");
            Check(G.S.items[(int)Item.IronBar] >= 3, "the Forge smelts iron ore into bars");
            // v0.44 playtest: craft a batch (like Last Day on Earth) instead of one bar every 8 seconds
            {
                G.S.jobs.RemoveAll(j => Data.Recipes[j.recipe].station == StationType.Forge);
                int bars0 = G.S.items[(int)Item.IronBar];
                G.S.stored[(int)Res.Iron] = 7; G.S.carried[(int)Res.Iron] = 0; G.S.stored[(int)Res.Coal] = 10; G.S.carried[(int)Res.Coal] = 0;
                Check(G.MaxCraft(Data.Recipes[Rec("Iron Bar")]) == 2, $"how many you can make goes by what you have (7 iron, 3 a bar: {G.MaxCraft(Data.Recipes[Rec("Iron Bar")])})");
                G.S.stored[(int)Res.Iron] = 40;
                G.hud.OpenBuilding("forge"); Frames(1);
                Check(GuiFind(G.hud, "Max").HasValue, "the Forge's recipes have an amount picker (- n + Max)");
                G.hud.win = HUD.Win.None;
                G.Craft(Rec("Iron Bar"), 5);
                var bj = G.JobAt(StationType.Forge);
                Check(bj != null && bj.left == 4 && G.S.stored[(int)Res.Iron] == 25 && G.S.stored[(int)Res.Coal] == 5, $"Craft x5 pays for all five up front and starts the batch (iron {G.S.stored[(int)Res.Iron]}, coal {G.S.stored[(int)Res.Coal]})");
                if (bj != null)
                {
                    bj.endTicks = DateTime.UtcNow.Ticks - 1; Frames(2);
                    Check(G.S.items[(int)Item.IronBar] == bars0 + 1 && G.JobAt(StationType.Forge) == bj && bj.left == 3, "one comes out, and the station carries on with the next");
                    bj.endTicks = DateTime.UtcNow.Ticks - TimeSpan.FromSeconds(bj.each * 3 + 1).Ticks; Frames(2);
                    Check(G.S.items[(int)Item.IronBar] == bars0 + 5 && G.JobAt(StationType.Forge) == null, $"come back later and the whole batch is done ({G.S.items[(int)Item.IronBar] - bars0} bars)");
                }
                DevTools.AddRes(200);
                // random play: a Metal Pickaxe finishing at the Workbench after the Iron one came out of the Forge left both
                var metalRec = Data.Recipes.FirstOrDefault(rr => rr.item == Item.MetalPickaxe);
                if (metalRec != null && G.Has(Item.IronPickaxe))
                {
                    typeof(GameManager).GetMethod("Give", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(G, new object[] { metalRec, false });
                    Check(G.S.items[(int)Item.MetalPickaxe] == 0 && G.S.items[(int)Item.IronPickaxe] > 0, "a lower tier finishing after a better one isn't kept (one per chain, like a reload)");
                }
            }
            Make("Iron Pickaxe");
            Check(G.Has(Item.IronPickaxe) && G.PickTier == 3, "iron bars make an Iron Pickaxe (best pick)");
            Make("Copper Wire x2"); Make("Copper Wire x2");
            Make("Miner's Lamp");
            Check(G.Has(Item.MinersLamp), "copper wire + coal make a Miner's Lamp");
            Make("Gold Ingot");
            int gold0 = G.S.coins;
            DevTools.Build("gunsmith");
            Make("Sell a Gold Ingot (+6 gold)");
            Check(G.S.coins == gold0 + 6, "gold ingots sell at the Gunsmith");
            Check(Data.Recipes.FindLastIndex(x => x.name == "Hauler Bot") < Rec("Iron Bar"), "new recipes were added at the end (old saves keep their crafting jobs)");

            // camp layout: nothing overlaps, everything sits inside the fence, paths don't block
            var stationIds = new[] { "workshop", "workbench", "forge", "gunsmith", "house1", "house2", "lab", "radio", "stash", "tent", "campfire", "scout", "tannery" };
            var pts = stationIds.Select(id => (id, p: G.world.Spot(id))).ToList();
            Check(pts.All(x => World.InBase(x.p, -1f)), "every camp building sits inside the fence");
            var close = pts.SelectMany((a, i) => pts.Skip(i + 1).Where(b => Vector3.Distance(a.p, b.p) < 4.5f).Select(b => a.id + "/" + b.id)).ToList();
            Check(close.Count == 0, "camp buildings have room between them " + string.Join(" ", close));
            Check(Obstacles.Blocked(World.BaseCenter, World.BaseCenter + new Vector3(0, 0, 15)) == false && Obstacles.Blocked(World.BaseCenter, World.BaseCenter + new Vector3(0, 0, -15)) == false, "the road through camp is clear");
            Check(G.world.CanPlaceDecor(new Vector3(-3f, 0, 18f)), "there's still open ground for your own decor");
        }

        {
            Console.WriteLine("\n-- expeditions / new survivors / camp mood --");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true;
            G.S.time = 0.3f;
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, -3)); Frames(5);
            Survivor Sv(string id) => G.world.SurvivorById(id);
            foreach (var (id, where) in new[] { ("nell", "orchard"), ("kai", "deepwoods"), ("priya", "metro"), ("jonah", "exp_farmhouse"), ("dana", "exp_checkpoint") })
                Check(Sv(id) != null && World.AreaAt(Sv(id).transform.position)?.id == where, $"{id} waits in {where}");
            foreach (var id in new[] { "nell", "kai", "priya", "jonah", "dana" })
                Check(G.sideQuests.all.Count(q => q.giver == id) == 2 && Data.Perks.ContainsKey(id) && Data.Bios.ContainsKey(id), $"{id} has a perk, a bio and two personal quests");

            // beds: houses + bunk beds
            DevTools.Level("house1", 2); DevTools.Level("house2", 2);
            int beds0 = G.HousingSlots;
            Vector3 FreeSpot()
            {
                for (float r = 6; r < 17; r += 1.3f)
                    for (int k = 0; k < 24; k++)
                    {
                        var p = World.BaseCenter + Quaternion.Euler(0, k * 15f, 0) * Vector3.forward * r;
                        if (G.world.CanPlaceDecor(p)) return p;
                    }
                return Vector3.zero;
            }
            Check(G.world.DecorUnlocked(Data.BunkBed, out _), "Bunk Beds unlock with the first house");
            G.world.PlaceDecor(Data.BunkBed, FreeSpot(), 0);
            G.world.PlaceDecor(Data.BunkBed, FreeSpot(), 0);
            Check(G.HousingSlots == beds0 + 2, $"each Bunk Bed is one more bed ({beds0} -> {G.HousingSlots})");
            for (int i = 0; i < 4; i++) G.world.PlaceDecor(Data.BunkBed, FreeSpot(), 0);

            // recruiting out in the world, and the perks
            G.S.items[(int)Item.RawMeat] = 3;
            Check(Sv("nell").TryRecruit() && G.S.items[(int)Item.RawMeat] == 0, "Nell joins for 3 Raw Meat");
            G.S.items[(int)Item.Stew] = 1; G.S.buffGather = 0;
            G.player.Eat(Item.Stew);
            Check(Mathf.Abs(G.S.buffGather - 450f) < 1f, $"with Nell, food buffs last 50% longer ({G.S.buffGather:0}s)");
            G.S.items[(int)Item.Arrow] = 10; Check(Sv("kai").TryRecruit(), "Kai joins for 10 Arrows");
            G.S.items[(int)Item.Bandage] = 3; Check(Sv("priya").TryRecruit(), "Priya joins for 3 Bandages");
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, -3)); Frames(5);
            G.player.health = 30; Frames(120);
            Check(G.player.health > 31.5f, $"with Priya, you heal slowly in camp ({G.player.health:0.0})");
            Check(Mathf.Approximately(G.DefenseMult, 1f), "no defense bonus before Dana");

            // camp mood
            G.S.fedNight = -99; G.S.fedTime = 0;
            int moodHungry = G.Mood;
            G.S.items[(int)Item.Berries] = 20;
            G.FeedWorkers(Item.Berries);
            Check(G.MoodFood == 30 && G.Mood == moodHungry + 30, $"a shared meal lifts the camp mood ({moodHungry} -> {G.Mood})");
            Check(G.MoodComfort == 20, "upgraded houses make camp comfier");
            G.S.nights += 3;
            Check(G.MoodFood == 0, "a few nights later they're hungry for company again");
            G.S.fedNight = G.S.nights;
            float wm = G.WorkerMult;
            Check(G.Mood >= 70 ? wm > 1.1f : true, $"a happy camp gathers faster (mood {G.Mood}, x{G.MoodMult})");

            // the Expedition Table and trips
            DevTools.Build("scout");
            Check(G.world.Spot("scout") != World.BaseCenter && World.InBase(G.world.Spot("scout")), "the Expedition Table stands in camp");
            var farm = Data.Expedition("farmhouse");
            var team = G.expeditions.Available().Where(x => x.id == "mara" || x.id == "nell").ToList();
            if (team.Count < 2) { DevTools.Recruit("mara"); team = G.expeditions.Available().Where(x => x.id == "mara" || x.id == "nell").ToList(); }
            float kaiMin = G.expeditions.Minutes(farm);
            Check(Mathf.Approximately(kaiMin, farm.minutes * 0.75f), $"with Kai, trips are 25% shorter ({kaiMin:0} min)");
            int wood0 = G.S.stored[(int)Res.Wood];
            Check(G.expeditions.Send(farm, team), "send a team of two to the Old Farmhouse");
            Check(team.All(x => x.Away && !x.IsWorker), "they're away and don't gather");
            Frames(3);
            Check(team.All(x => !x.Available), "and you can't talk to them while they're gone");
            Check(!G.expeditions.Send(farm, G.expeditions.Available().Take(1).ToList()), "only one team at a time at level 1");
            var trip = G.S.trips[0];
            trip.endTicks = DateTime.UtcNow.AddMinutes(-1).Ticks;
            Frames(90);
            Check(G.S.trips.Count == 0 && team.All(x => !x.Away), "they come back when the time is up");
            Check(G.S.stored[(int)Res.Wood] > wood0 && G.S.tripLog.Count > 0, "with loot, and a line in the log: " + (G.S.tripLog.Count > 0 ? G.S.tripLog[0] : ""));
            // someone at the farm: a few trips and Jonah comes home with them
            for (int i = 0; i < 4 && !Sv("jonah").Met; i++)
            {
                G.expeditions.Send(farm, G.expeditions.Available().Take(1).ToList());
                G.S.trips[0].endTicks = 0; Frames(70);
            }
            Check(Sv("jonah").Met && World.InBase(Sv("jonah").transform.position, 2f), "after a few trips Jonah comes back with the team");
            Check(Sv("jonah").TaskDone && Sv("jonah").TryRecruit(), "and joins without a task");
            G.S.Set(G.S.levels, "scout", 2);
            Check(G.expeditions.MaxTrips == 2, "an upgraded table sends two teams at once");

            // going yourself
            var cp = Data.Expedition("checkpoint");
            G.S.zonesUnlocked = Math.Max(G.S.zonesUnlocked, 3);
            var area = Expeditions.AreaFor(cp);
            Check(area != null && area.lit, "the Military Checkpoint is a place you can go");
            G.player.Teleport(G.world.Spot("scout")); Frames(5);
            G.expeditions.GoYourself(cp); Frames(60);
            Check(area.Contains(G.player.transform.position) && World.Instanced(G.player.transform.position) && !World.InCave(G.player.transform.position), "Go yourself takes you there (daylight, not a cave)");
            Frames(90);
            var sunE = GameObject.Everything.Select(g => g.GetComponent<Light>()).First(l => l != null && l.type == LightType.Directional);
            Check(sunE.intensity > 0.3f, "and it's not dark");
            Check(ResourceNode.All.Count(n => area.Contains(n.transform.position)) >= 8 && GameObject.Everything.Count(g => g.GetComponent<Cache>() != null && area.Contains(g.transform.position)) >= 2 && area.pop.Count > 0, "there's loot, gathering and trouble there");
            G.S.items[(int)Item.Bullet] = 20;
            Check(Sv("dana").TryRecruit(), "Dana joins you at the checkpoint for 20 Bullets");
            Check(Mathf.Approximately(G.DefenseMult, 1.25f), "and turrets and guards hit 25% harder");
            var truck = GameObject.Everything.Select(g => g.GetComponent<CaveDoor>()).First(dd => dd != null && dd.area == area && dd.home);
            Check(truck.Prompt.Contains("camp"), "the truck takes you home");
            truck.Interact(G.player); Frames(60);
            Check(Vector3.Distance(G.player.transform.position, G.world.Spot("scout")) < 2f, "back at the Expedition Table");
            foreach (var d in Data.Expeditions) Check(Expeditions.AreaFor(d) != null && ResourceNode.All.Count(n => Expeditions.AreaFor(d).Contains(n.transform.position)) >= 6, $"{d.name} is built");
            Check(!ResourceNode.All.Any(n => World.Instanced(n.transform.position) && ResourceNode.Nearest(World.BaseCenter, n.res, 4) == n), "workers never walk off to an expedition place");

            // side areas count as found when you walk in
            var orchard = World.Areas.First(x => x.id == "orchard");
            G.player.Teleport(orchard.Center); Frames(60 * 4);
            Check(G.HasFlag("area_orchard"), "walking into a side area marks it found (for Kai's quest)");
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, -3)); Frames(5);
        }

        {
            Console.WriteLine("\n-- farming / seasons / weather --");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true;
            G.S.time = 0.5f;
            int nights0 = G.S.nights;
            int baseN = (nights0 / 16 + 1) * 16; // start of a spring
            G.S.nights = baseN + 4; Frames(2);   // summer
            Check(G.climate.Season == 1 && G.climate.SeasonName == "Summer" && G.climate.DayOfSeason == 1, "seasons follow the days (4 each)");
            // the weather changes, but the same half-day always has the same weather
            var seen = new HashSet<Climate.Sky>();
            for (int i = 0; i < 48; i++) { G.S.nights = baseN + i; G.climate.Unforce(); Frames(1); seen.Add(G.climate.Now); }
            Check(seen.Contains(Climate.Sky.Rain) && seen.Contains(Climate.Sky.Clear) && seen.Contains(Climate.Sky.Snow) && seen.Contains(Climate.Sky.Fog), "over a year there's clear days, rain, fog and snow: " + string.Join(", ", seen));
            G.S.nights = baseN + 5; G.climate.Unforce(); Frames(1); var w1 = G.climate.Now;
            G.climate.Unforce(); Frames(1);
            Check(G.climate.Now == w1, "the weather for a day doesn't change on a reload");
            // trees change colour
            var leaf = Art.Mat(Models.Leaf);
            G.S.nights = baseN + 4; Frames(2);
            var summer = leaf.color;
            Check(Mathf.Abs(summer.g - Models.Leaf.g) < 0.01f, "summer leaves are their normal green");
            G.S.nights = baseN + 8; Frames(2);
            Check(leaf.color.r > leaf.color.g, $"autumn leaves turn orange ({leaf.color.r:0.00},{leaf.color.g:0.00},{leaf.color.b:0.00})");
            G.S.nights = baseN + 12; Frames(2);
            Check(leaf.color.b > Models.Leaf.b + 0.2f, "winter frosts them over");
            var rock = Art.Mat(Models.Stone);
            Check(Mathf.Abs(rock.color.r - Models.Stone.r) < 0.01f, "grey rocks stay grey");
            G.S.nights = baseN + 4; Frames(2);
            Check(G.hud != null && G.climate.Label.StartsWith("Summer"), "the clock pill shows the season: " + G.climate.Label);

            // weather on the light
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, -3)); Frames(2);
            var sun = GameObject.Everything.Select(g => g.GetComponent<Light>()).First(l => l != null && l.type == LightType.Directional);
            G.climate.Force(Climate.Sky.Clear); Frames(300);
            float clearSun = sun.intensity;
            G.climate.Force(Climate.Sky.Storm); Frames(300);
            // (between lightning flashes: a flash on the sampled frame would brighten it)
            typeof(Climate).GetField("flash", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G.climate, 0f);
            typeof(Climate).GetField("flashT", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G.climate, 99f);
            Frames(1);
            Check(G.climate.Stormy && sun.intensity < clearSun * 0.8f, $"storms darken the sky ({clearSun:0.00} -> {sun.intensity:0.00})");
            G.climate.Force(Climate.Sky.Clear); Frames(300);

            // farm plots at camp
            var plots = FarmPlot.All.Where(f => f.id.StartsWith("camp")).ToList();
            Check(plots.Count == 3 && plots.All(f => World.InBase(f.transform.position)), "three farm plots at camp");
            var plot = plots[0];
            var P = plot.P;
            var jonahS = G.world.SurvivorById("jonah"); if (jonahS != null) jonahS.enabled = false; // he'd water/harvest this plot mid-test
            var tendF = typeof(Farm).GetField("tend", BindingFlags.Instance | BindingFlags.NonPublic);
            tendF.SetValue(G.farm, 9999f); // his perk tends the plots on its own timer too
            P.crop = -1; P.grow = 0; P.wet = 0;
            Check(plot.Prompt == "Plant something", "an empty plot asks you to plant something");
            G.S.items[(int)Item.Carrot] = 2;
            Check(G.farm.Plant(P, 0) && G.S.items[(int)Item.Carrot] == 1 && P.crop == 0, "plant a carrot (uses one)");
            Frames(60);
            Check(Mathf.Abs(P.grow - 1f / 480f) < 0.0006f, $"it grows over real time ({P.grow:0.0000} after 1s, 8 min to ripen)");
            Check(plot.transform.Find("plants") != null, "you can see the little plants");
            foreach (var w in Placed.All.Where(x => x.Type == 10).ToArray()) w.Demolish();
            Check(!G.farm.Water(P), "watering needs a Water Well");
            Vector3 FreeSpot2()
            {
                for (float r = 6; r < 17; r += 1.3f)
                    for (int k = 0; k < 24; k++)
                    {
                        var pp = World.BaseCenter + Quaternion.Euler(0, k * 15f, 0) * Vector3.forward * r;
                        if (G.world.CanPlaceDecor(pp) && Vector3.Distance(pp, World.BaseCenter) > 5) return pp;
                    }
                return Vector3.zero;
            }
            G.world.PlaceDecor(10, FreeSpot2(), 0);
            Check(G.farm.Water(P) && G.farm.Wet(P), "with a well you can water it");
            float wetRate = G.farm.RatePerSec(P);
            P.wet = 0;
            Check(Mathf.Abs(wetRate / G.farm.RatePerSec(P) - 1.5f) < 0.01f, "watered crops grow 50% faster");
            G.climate.Force(Climate.Sky.Rain); Frames(2);
            Check(G.farm.Wet(P), "rain waters them for free");
            G.climate.Force(Climate.Sky.Clear); Frames(2);
            G.S.nights = baseN + 12; Frames(2);
            float winterRate = G.farm.RatePerSec(P);
            G.S.nights = baseN; Frames(2);
            Check(G.farm.RatePerSec(P) > winterRate * 2.4f, "spring crops grow much faster than winter ones");
            G.S.nights = baseN + 4; Frames(2);
            P.grow = 0.9999f; Frames(30);
            if (!Farm.Ripe(P)) Console.WriteLine($"   ripen debug: grow {P.grow:0.0000} crop {P.crop} blocked {G.Blocked} win {G.hud.win} modal {G.hud.Modal} cut {G.cutscene.Playing}");
            Check(Farm.Ripe(P) && plot.Prompt.StartsWith("Harvest"), "it ripens");
            int c0 = G.S.items[(int)Item.Carrot];
            plot.Interact(G.player);
            int got = G.S.items[(int)Item.Carrot] - c0;
            Check(got >= 4 && got <= 6 && P.crop == -1, $"harvest gives a few back, +1 in summer ({got})");
            // offline growth
            G.S.items[(int)Item.Potato] = 3;
            G.farm.Plant(P, 1, true);
            long saved = G.S.lastSaveTicks;
            G.S.lastSaveTicks = DateTime.UtcNow.AddMinutes(-6).Ticks;
            G.farm.ApplyOffline();
            G.S.lastSaveTicks = saved;
            Check(P.grow > 0.45f && P.grow < 0.55f, $"crops keep growing while the game is closed ({P.grow:0.00} after 6 of 12 min)");
            // Jonah looks after it
            if (jonahS != null) jonahS.enabled = true;
            tendF.SetValue(G.farm, 0f);
            Check(G.HasPerk("jonah"), "Jonah is at camp");
            P.grow = 1f; int pot0 = G.S.items[(int)Item.Potato];
            Frames(60 * 6);
            Check(P.crop == 1 && P.grow < 0.5f && G.S.items[(int)Item.Potato] >= pot0 + 2, "Jonah harvests and replants on his own");
            Check(P.wet > 0, "and waters it from the well");
            // a farm plot of your own
            int fp0 = FarmPlot.All.Count;
            Check(G.world.DecorUnlocked(Data.FarmPlotDecor, out _), "Farm Plots are in the Build menu");
            G.world.PlaceDecor(Data.FarmPlotDecor, FreeSpot2(), 0); Frames(2);
            Check(FarmPlot.All.Count == fp0 + 1, "a built Farm Plot can be planted too");

            // cooking and weaving
            int Rec(string n) => Data.Recipes.FindIndex(x => x.name == n);
            void Make(string n) { G.Craft(Rec(n)); foreach (var j in G.S.jobs) j.endTicks = 0; Frames(2); }
            DevTools.Level("workbench", 2);
            G.S.items[(int)Item.Carrot] = 2; G.S.items[(int)Item.Potato] = 2; G.S.items[(int)Item.VeggieSoup] = 0;
            Make("Veggie Soup");
            Check(G.S.items[(int)Item.VeggieSoup] == 1 && G.S.items[(int)Item.Carrot] == 0, "carrots + potatoes make Veggie Soup at the campfire");
            Check(Data.FeedSeconds(Item.VeggieSoup) > Data.FeedSeconds(Item.Stew), "workers love Veggie Soup");
            G.S.items[(int)Item.Cotton] = 2; G.S.items[(int)Item.Cloth] = 0; G.S.items[(int)Item.Herb] = 1; int band0 = G.S.items[(int)Item.Bandage];
            Make("Cloth (from cotton)"); Make("Herbal Bandages x3");
            Check(G.S.items[(int)Item.Bandage] == band0 + 3, "cotton -> cloth -> herbal bandages");
            Check(Data.Recipes.First(x => x.name == "Herbal Tonic").show(), "Priya's Herbal Tonic shows up (she's at camp)");
            G.S.items[(int)Item.PumpkinPie] = 1; G.S.buffGather = 0;
            G.player.Eat(Item.PumpkinPie);
            Check(G.S.buffGather > 0 && G.S.buffSprint > 0, "Pumpkin Pie gives a gathering and sprint buff");

            G.climate.Unforce();
            G.S.nights = nights0; Frames(2);
        }

        {
            Console.WriteLine("\n-- leather / armor / ammo / mods / power / fishing --");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true;
            G.S.time = 0.5f;
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, -3)); Frames(5);
            int Rec(string n) => Data.Recipes.FindIndex(x => x.name == n);
            void Make(string n) { G.Craft(Rec(n)); foreach (var j in G.S.jobs) j.endTicks = 0; Frames(2); }
            // hides from animals
            G.S.items[(int)Item.Hide] = 0;
            var boar = Enemy.Spawn(EnemyKind.Boar, G.player.transform.position + new Vector3(6, 0, 6), 0, false);
            boar.Damage(9999, true, false); Frames(5);
            Check(G.S.items[(int)Item.Hide] == 1, "boars drop a hide");
            int wolves = 0;
            while (G.S.items[(int)Item.Hide] < 2 && wolves++ < 20) { var w = Enemy.Spawn(EnemyKind.Wolf, G.player.transform.position + new Vector3(6, 0, 6), 0, false); w.Damage(9999, true, false); Frames(3); }
            Check(G.S.items[(int)Item.Hide] >= 2 && wolves > 0, $"wolves sometimes do ({wolves} wolves)");
            // tanning
            var rack = Interactable.All.OfType<RuinBuilding>().First(b => b.id == "tannery");
            Check(rack.canBuild(), "with a hide you can build the Tanning Rack");
            DevTools.Build("tannery");
            G.S.items[(int)Item.Leather] = 0; G.S.items[(int)Item.Hide] = 2;
            Make("Leather");
            Check(G.S.items[(int)Item.Leather] == 1 && G.S.items[(int)Item.Hide] == 0, "2 hides tan into leather");
            // armor: each tier is better, the best one goes on by itself
            DevTools.Level("workbench", 2); DevTools.Level("forge", 2); DevTools.Build("lab"); DevTools.AddRes(100);
            foreach (var g in Data.Gear) G.S.items[(int)g.item] = 0;
            G.S.gear = new int[3];
            G.S.items[(int)Item.Cloth] = 10;
            Make("Wool Cap"); Make("Padded Jacket"); Make("Wrapped Boots");
            Check(G.S.gear.All(x => Data.GearOf((Item)x)?.tier == 1), "cloth armor goes on as soon as it's made");
            float cloth = G.ArmorReduction;
            G.S.items[(int)Item.Leather] = 20; G.S.items[(int)Item.IronBar] = 20;
            Make("Leather Cap"); Make("Leather Vest"); Make("Leather Boots");
            Make("Iron Helmet"); Make("Iron Chestplate"); Make("Iron Boots");
            Make("Crystal Circlet"); Make("Crystal Armor"); Make("Crystal Greaves");
            Check(G.S.gear.All(x => Data.GearOf((Item)x)?.tier == 4) && G.ArmorReduction > cloth * 3, $"crystal armor is the best ({cloth:P0} -> {G.ArmorReduction:P0} off every hit)");
            Check(Mathf.Approximately(G.GearSpeed, 0.08f), "crystal greaves make you faster");
            DevTools.God = false; G.player.health = 100;
            G.player.Damage(10);
            Check(Mathf.Abs(G.player.health - (100 - 10 * (1 - G.ArmorReduction))) < 0.01f, $"armor takes its share off a hit ({100 - G.player.health:0.0} of 10)");
            DevTools.God = true; G.player.health = G.player.maxHealth;
            Frames(2);
            var gearVis = G.player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Gear");
            Check(gearVis != null && gearVis.childCount >= 2 && G.player.GetComponentsInChildren<Transform>(true).Count(t => t.name == "GearBoot") == 2, "you can see the armor on your character");
            // (since v0.36 the circlet replaced the Wool Cap, so take it off and put it back on; v0.43: asking for the Wool Cap
            // keeps the circlet on, the piece you actually have)
            G.Unequip(0); Frames(2);
            Check(G.S.gear[0] == 0 && G.player.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Gear") == 1, "take a piece off from the Bag (old visuals cleaned up)");
            G.Equip(Item.WoolCap); Frames(2);
            Check(G.S.gear[0] == (int)Item.CrystalCirclet && G.player.GetComponentsInChildren<Transform>(true).Count(t => t.name == "Gear") == 1, "and put it back on");
            // backpacks
            G.S.backpackCap = 140; G.S.items[(int)Item.Leather] = 10; G.S.items[(int)Item.Cloth] = 10;
            Make("Leather Backpack (+30)");
            Check(G.S.backpackCap == 170, "a Leather Backpack holds 30 more");
            G.S.backpackCap = 200; Make("Iron-frame Pack (+40)");
            Check(G.S.backpackCap == 240, "an Iron-frame Pack holds 40 more");
            // special ammo
            DevTools.Level("gunsmith", 2);
            G.S.items[(int)Item.Arrow] = 30; G.S.items[(int)Item.Herb] = 4; G.S.items[(int)Item.FireArrow] = 0; G.S.items[(int)Item.PoisonArrow] = 0;
            Make("Fire Arrows x10"); Make("Poison Arrows x10");
            Check(G.S.items[(int)Item.FireArrow] >= 10 && G.S.items[(int)Item.PoisonArrow] >= 10, "Rook makes fire and poison arrows");
            G.S.items[(int)Item.Bow] = 1; G.player.SelectWeapon(Item.Bow); G.S.arrowType = 0;
            G.player.CycleAmmo();
            Check(G.S.arrowType == 1 && G.player.AmmoFor(Data.Weapon(Item.Bow)) == Item.FireArrow, "X switches the bow to fire arrows");
            G.player.CycleAmmo(); G.player.CycleAmmo();
            Check(G.S.arrowType == 0, "and back round to normal ones");
            var target = Enemy.Spawn(EnemyKind.Boar, G.player.transform.position + new Vector3(0, 0, 8), 0, false);
            target.aggro = 0; float hp0 = target.hp;
            target.burnT = 4f; Frames(60 * 2);
            Check(target.hp < hp0 - 6f, $"burning enemies keep taking damage ({hp0 - target.hp:0.0} in 2s)");
            UnityEngine.Object.Destroy(target.gameObject);
            G.S.items[(int)Item.CrystalBullet] = 0; G.S.items[(int)Item.Bullet] = 20;
            Make("Crystal Bullets x10");
            Check(G.S.items[(int)Item.CrystalBullet] >= 10, "crystal bullets at an upgraded Gunsmith");
            // mods
            Make("Scope"); Make("Steady Grip"); Make("Crystal Edge");
            Check(G.Has(Item.Scope) && G.Has(Item.Grip) && G.Has(Item.CrystalEdge), "weapon mods: Scope, Steady Grip, Crystal Edge");
            // power
            foreach (var pl in Placed.All.Where(x => x.Type >= Data.Generator).ToArray()) pl.Demolish();
            G.S.genFuel = 0;
            Vector3 Spot3()
            {
                for (float r = 6; r < 17; r += 1.3f)
                    for (int k = 0; k < 24; k++)
                    {
                        var pp = World.BaseCenter + Quaternion.Euler(0, k * 15f, 0) * Vector3.forward * r;
                        if (G.world.CanPlaceDecor(pp) && Vector3.Distance(pp, World.BaseCenter) > 5) return pp;
                    }
                return Vector3.zero;
            }
            Check(!G.Powered, "no power without a generator or panels");
            G.world.PlaceDecor(Data.Generator, Spot3(), 0); Frames(2);
            Check(!G.Powered, "a generator needs coal");
            var genBox = GameObject.Everything.Select(g => g.GetComponent<GeneratorBox>()).First(g => g != null);
            G.S.stored[(int)Res.Coal] = 10;
            genBox.Interact(G.player);
            Check(G.Powered && G.S.genFuel > 800, "3 coal = 15 minutes of power");
            var forgeRec = Data.Recipes[Rec("Iron Bar")];
            Check(Mathf.Approximately(G.CraftTime(forgeRec), forgeRec.time * 0.75f), "power makes the Forge and Workshop 25% faster");
            var fenceAt = Spot3();
            G.world.PlaceDecor(Data.ElectricFence, fenceAt, 0); Frames(2);
            var fenceC = GameObject.Everything.Select(g => g.GetComponent<ElectricFence>()).FirstOrDefault(g => g != null);
            var raider = Enemy.Spawn(EnemyKind.Raider, (fenceC != null ? fenceC.transform.position : fenceAt) + new Vector3(0.5f, 0, 0.5f), 0, false);
            raider.aggro = 0; raider.speed = 0; raider.raid = true; float rhp = raider.hp; // (non-raid enemies get nudged out of camp)
            Frames(70);
            Check(raider.hp < rhp, $"the electric fence zaps enemies when the camp has power (fence {(fenceC != null ? fenceC.transform.position.ToString() : "missing")}, at {fenceAt}, raider {raider.transform.position}, powered {G.Powered}, alive {Enemy.All.Contains(raider)}, hp {raider.hp}/{rhp})");
            UnityEngine.Object.Destroy(raider.gameObject);
            G.S.genFuel = 0; Frames(2);
            Check(!G.Powered, "out of coal, out of power");
            G.world.PlaceDecor(Data.SolarPanel, Spot3(), 0); G.S.time = 0.5f; Frames(2);
            Check(G.Powered, "solar panels power the camp by day");
            G.S.time = 0.95f; Frames(2);
            Check(!G.Powered, "but not at night");
            G.S.time = 0.5f;
            // fishing
            var fspot = FishingSpot.All.OfType<FishingSpot>().FirstOrDefault(f => World.AreaAt(f.transform.position)?.id == "orchard");
            Check(fspot != null && FishingSpot.All.OfType<FishingSpot>().Count() >= 4, "there are places to fish (orchard and woods ponds, an ice hole, the lake dock)");
            G.player.Teleport(fspot.transform.position + new Vector3(0, 0, -2.4f)); Frames(3);
            G.S.items[(int)Item.FishingRod] = 0;
            fspot.Interact(G.player); Frames(60 * 7);
            int fish0 = G.S.Stat("fish");
            Check(fish0 == G.S.Stat("fish") && fspot.Prompt.Contains("Fishing Rod"), "no rod, no fishing");
            Make("Fishing Rod");
            int f0 = G.S.Stat("fish");
            fspot.Interact(G.player);
            Check(fspot.Prompt.StartsWith("Fishing"), "cast the line");
            Frames(60 * 7);
            Check(G.S.Stat("fish") == f0 + 1, "something bites within a few seconds");
            G.S.items[(int)Item.Fish] = 2; G.S.items[(int)Item.Potato] = 1;
            Make("Fish Stew");
            Check(G.S.items[(int)Item.FishStew] >= 1, "fish + potato make Fish Stew");
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, -3)); Frames(5);
        }

        {
            Console.WriteLine("\n-- caravan / factions --");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true;
            G.S.time = 0.5f;
            int n0 = G.S.nights;
            var f = G.factions;
            int baseN = (n0 / 4 + 2) * 4;
            G.S.nights = baseN + 1; Frames(3);
            Check(!f.caravan.activeSelf && !Interactable.All.OfType<TraderStall>().Any(), "no caravan most days");
            G.S.nights = baseN + 2; Frames(3);
            Check(f.caravan.activeSelf && Interactable.All.OfType<TraderStall>().Any() && World.InBase(f.caravan.transform.position), "every 4th day the Wayfarer caravan stops at camp");
            var stock = f.Stock();
            Check(stock.Count >= 5, $"it sells a handful of things ({string.Join(", ", stock.Select(o => o.count + " " + o.name + " " + o.price + "g"))})");
            G.S.coins = 200;
            var o0 = stock[0]; int have0 = G.S.items[(int)o0.item];
            Check(f.Buy(0) && G.S.items[(int)o0.item] == have0 + o0.count && G.S.coins == 200 - o0.price, "buy something for gold");
            Check(!f.Buy(0) && f.Bought(0), "each offer once per visit");
            G.S.nights = baseN + 6; Frames(2);
            Check(!f.Bought(0), "new stock next visit");
            int coinsB = G.S.coins; G.S.stored[(int)Res.Wood] = 30;
            Check(f.SellRes(Res.Wood) && G.S.coins == coinsB + 1 && G.S.stored[(int)Res.Wood] == 20, "sell 10 wood for 1 gold (gold stays rare)");
            // jobs
            G.S.wayStep = 0; int scav0 = G.S.repScav;
            G.S.stored[(int)Res.Wood] = 30; G.S.stored[(int)Res.Fiber] = 30;
            Check(f.JobReady(0), "the first Wayfarer job: wood and fiber");
            f.TurnInJob();
            Check(G.S.wayStep == 1 && G.S.repScav == Mathf.Min(100, scav0 + 15), "hand it in: Wayfarers like you more");
            Check(!f.JobReady(1) && f.JobProgress(1).StartsWith("0/6"), "next: clear raiders off the road");
            // raiders: truce and feud
            G.S.repRaid = 35;
            Check(f.Truce && f.RaidEvery == 7, "a truce spaces raids out to every 7th night (v0.36: 5 normally)");
            bool gang = false;
            for (int i = 0; i < 40; i++) { G.raids.Pick(); if (G.S.nextRaid / 10 == (int)Raids.Kind.Gang || G.S.nextRaid / 10 == (int)Raids.Kind.Siege) gang = true; }
            Check(!gang, "and no raider gangs or sieges during it");
            G.S.nextRaid = -1;
            G.S.repRaid = -70;
            Check(f.RaidEvery == 3, "a feud brings them every 3rd night");
            G.S.repRaid = -10;
            // the envoy
            G.S.nights = baseN + 4; G.S.envoyNight = -1; Frames(3);
            Check(f.envoy.activeSelf && Interactable.All.OfType<EnvoyNPC>().Any(), "on other days a raider envoy waits at the gate");
            G.S.raidStep = 0; G.S.stored[(int)Res.Scrap] = 40; int raid0 = G.S.repRaid, sc1 = G.S.repScav;
            f.AnswerEnvoy(true);
            Frames(3);
            Check(G.S.repRaid == raid0 + 15 && G.S.repScav == sc1 - 5 && !f.envoy.activeSelf, "pay the tribute: raiders +15, Wayfarers -5, and the envoy leaves");
            G.S.envoyNight = -1; Frames(2);
            int raid1 = G.S.repRaid;
            f.AnswerEnvoy(false);
            Check(G.S.repRaid == raid1 - 10, "or refuse: raiders -10");
            // Wayfarer allies in a raid
            G.S.repScav = 60;
            G.S.nextRaid = 0; G.raids.StartRaid();
            Check(f.AllyCount == 2, "Wayfarer friends come to help in a raid");
            Frames(5);
            var ally = GameObject.Everything.Select(g => g.GetComponent<Ally>()).First(a => a != null);
            var foe = Enemy.Spawn(EnemyKind.Mutant, ally.transform.position + new Vector3(0, 0, 6), 0, false);
            foe.raid = true; foe.speed = 0; float fhp = foe.hp;
            Frames(120);
            Check(foe.hp < fhp || !Enemy.All.Contains(foe), "and they shoot at raid enemies");
            typeof(Raids).GetMethod("EndRaid", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(G.raids, null);
            Frames(2);
            Check(f.AllyCount == 0, "and go home when it's over");
            G.S.nights = n0; G.S.envoyNight = n0; Frames(2);
        }

        {
            Console.WriteLine("\n-- the coast / act VI / dungeons --");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true;
            G.S.time = 0.5f;
            int q0 = G.S.quest;
            var coast = World.Areas.FirstOrDefault(a => a.id == "coast");
            Check(coast != null && coast.lit && coast.cave, "the Coast is its own place, in daylight");
            Check(G.quests.steps[QuestManager.HeartStep + 1].title == "A signal from the sea" && G.quests.steps[QuestManager.TideStep].title == "Defeat the Tide Warden", "Act VI comes right after the Heart");
            // old saves past the Heart move along so they don't replay the coast
            var old = new SaveData { quest = QuestManager.HeartStep + 3 };
            typeof(SaveSystem).GetMethod("Fix", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { old });
            Check(old.quest == QuestManager.HeartStep + 3 + QuestManager.CoastSteps && old.questVer == 1, "a save that was already in the Aftermath stays there");
            var fresh = new SaveData { quest = 4 };
            typeof(SaveSystem).GetMethod("Fix", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { fresh });
            Check(fresh.quest == 4, "earlier saves aren't touched");
            // the road
            var road = Interactable.All.OfType<CoastRoad>().First();
            G.S.flags.Remove("boss_Heart");
            Check(!road.Available, "the Coast Road is closed while the Heart lives");
            G.SetFlag("boss_Heart");
            Check(road.Available, "and opens once it's gone");
            G.player.Teleport(World.CoastRoad + new Vector3(0, 0, -1.5f)); Frames(3);
            road.Interact(G.player); Frames(60);
            Check(coast.Contains(G.player.transform.position) && G.HasFlag("area_coast"), "take the road and you're on the Coast");
            Check(G.hud.Modal == false && World.AreaAt(G.player.transform.position).name == "The Coast", "the zone pill says where you are");
            Check(ResourceNode.All.Count(n => coast.Contains(n.transform.position)) >= 20 && coast.pop.Contains(EnemyKind.Crab) && coast.pop.Contains(EnemyKind.SeaMutant), "beaches, a harbor, crabs and sea mutants");
            var mar = G.world.SurvivorById("marisol");
            Check(mar != null && coast.Contains(mar.foundPos), "Marisol keeps the lighthouse");
            G.S.items[(int)Item.GrilledFish] = 2;
            Check(mar.TryRecruit(), "she joins for 2 Grilled Fish");
            Check(G.HasPerk("marisol") && G.sideQuests.all.Count(x => x.giver == "marisol") == 2, "with a perk and two quests of her own");
            // the lighthouse cellar: 3 levels, keys, a guardian
            var cellarDoor = Interactable.All.OfType<StairsDoor>().First(d => d.label.Contains("lighthouse cellar"));
            G.player.Teleport(cellarDoor.transform.position + new Vector3(0, 0, -1.2f)); Frames(3);
            cellarDoor.Interact(G.player); Frames(60);
            var lv0 = World.AreaAt(G.player.transform.position);
            Check(lv0 != null && lv0.id == "dun_lighthouse_0" && World.InCave(G.player.transform.position), "down into the dark cellar");
            for (int f = 0; f < 2; f++)
            {
                var here = World.AreaAt(G.player.transform.position);
                var down = Interactable.All.OfType<StairsDoor>().First(d => here.Contains(d.transform.position) && d.needFlag == $"dkey_lighthouse_{f}");
                down.Interact(G.player); Frames(60);
                Check(here.Contains(G.player.transform.position), $"level {f + 1}: the stairs down are locked without the key");
                var key = Interactable.All.OfType<KeyPickup>().FirstOrDefault(k => here.Contains(k.transform.position));
                Check(key != null, $"level {f + 1}: there's a key somewhere");
                key.Interact(G.player); Frames(2);
                down.Interact(G.player); Frames(60);
                Check(World.AreaAt(G.player.transform.position)?.id == $"dun_lighthouse_{f + 1}", $"level {f + 1}: with the key you go down");
            }
            var bottom = World.AreaAt(G.player.transform.position);
            G.S.flags.Remove("dboss_lighthouse"); // (the dev skip earlier set it, and every test section clears out enemies)
            var guard = Enemy.All.FirstOrDefault(e => e.kind == EnemyKind.DrownedSentinel && bottom.Contains(e.transform.position));
            if (guard == null) { guard = Enemy.Spawn(EnemyKind.DrownedSentinel, bottom.Center, 4, false); guard.bossFlag = "dboss_lighthouse"; }
            Check(guard.boss && guard.bossFlag == "dboss_lighthouse", "a Drowned Sentinel guards the bottom");
            var outDoor = Interactable.All.OfType<StairsDoor>().First(d => bottom.Contains(d.transform.position) && d.needFlag == "dboss_lighthouse");
            Check(!G.HasFlag("dboss_lighthouse"), "you can't leave the bottom until it's beaten");
            guard.Damage(99999, true, true); Frames(30);
            Check(G.HasFlag("dboss_lighthouse"), "beat it");
            outDoor.Interact(G.player); Frames(60);
            Check(coast.Contains(G.player.transform.position), "and climb straight out to the Coast");
            var hatchDoor = Interactable.All.OfType<StairsDoor>().First(d => d.label.Contains("hatch"));
            Check(hatchDoor.needFlag == "dboss_lighthouse", "which opens the hatch to the Flooded Lab");
            var labBottom = World.Areas.First(a => a.id == "dun_lab_2");
            Check(Interactable.All.OfType<StairsDoor>().Any(d => labBottom.Contains(d.transform.position) && d.needFlag == "dboss_lab"), "the lab has its own guardian to beat");
            // the Tide Warden
            G.S.flags.Remove("boss_TideWarden"); G.S.flags.Remove("talk_ilse_twin"); // (set by the dev skip in an earlier section)
            G.quests.JumpTo(QuestManager.TideStep); Frames(2);
            G.player.Teleport(World.TidePlatform + new Vector3(0, 0, -4f)); Frames(10);
            var tw = Enemy.All.FirstOrDefault(e => e.kind == EnemyKind.TideWarden);
            Check(tw != null && tw.boss, "the Tide Warden climbs out at the end of the pier");
            tw.Damage(99999, true, true); Frames(30);
            Check(G.HasFlag("boss_TideWarden") && G.S.quest == QuestManager.TideStep + 1, "beat it and the story moves on");
            var fs = Interactable.All.OfType<FishingSpot>().FirstOrDefault(x => coast.Contains(x.transform.position));
            Check(fs != null, "you can fish off the pier");
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, -3)); Frames(5);
            G.S.quest = q0;
        }

        {
            Console.WriteLine("\n-- vaults / mall basement / the sinkhole --");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true;
            G.S.time = 0.5f;
            int n0 = G.S.nights;
            var doors = Interactable.All.OfType<KeycardDoor>().ToList();
            var levels = World.Areas.Where(a => a.id.StartsWith("dun_")).ToList();
            Check(levels.Count == 9 && doors.Count >= 4, $"most dungeon levels have a keycard vault ({doors.Count} of {levels.Count})");
            Check(doors.Any(d => d.card == Item.KeycardRed) && doors.Any(d => d.card == Item.KeycardBlue) && doors.Any(d => d.card == Item.KeycardGreen), "red in the lighthouse, blue in the lab, green in the mall basement");
            var vd = doors.First();
            var lvl = World.AreaAt(vd.transform.position);
            G.player.Teleport(lvl.inside); Frames(3);
            G.S.items[(int)vd.card] = 0;
            vd.Interact(G.player); Frames(2);
            Check(vd.barrier.activeSelf, "no keycard, no way in");
            G.S.items[(int)vd.card] = 1;
            vd.Interact(G.player); Frames(2);
            Check(!vd.barrier.activeSelf && G.S.items[(int)vd.card] == 0 && !vd.Available, "a keycard opens the vault (and is used up)");
            var vaultCrates = GameObject.Everything.Select(g => g.GetComponent<Cache>()).Where(c => c != null && lvl.Contains(c.transform.position) && c.label == "vault locker").ToList();
            Check(vaultCrates.Count == 2 && vaultCrates.All(c => c.lootMult >= 2f), "inside: two vault lockers with double loot");
            G.S.nights += 3; Frames(2);
            Check(vd.barrier.activeSelf && vd.Available, "a few nights later it's locked again (like the crates, it resets)");
            var crate = GameObject.Everything.Select(g => g.GetComponent<Cache>()).First(c => c != null && c.id.StartsWith("dun_") && c.bonus != Item.None && c.Ready);
            crate.bonusChance = 1f; int had = G.S.items[(int)crate.bonus];
            crate.Interact(G.player); TakeOpen();
            Check(G.S.items[(int)crate.bonus] == had + 1, "supply crates down here sometimes hold a keycard");
            int cards0 = G.S.items[(int)lvl.keycard], tries = 0;
            while (G.S.items[(int)lvl.keycard] == cards0 && tries++ < 80) { var c = Enemy.Spawn(EnemyKind.CaveBat, lvl.Center, 4, false); c.Damage(9999, true, true); Frames(1); }
            Check(G.S.items[(int)lvl.keycard] > cards0, $"and enemies sometimes drop one ({tries} kills)");
            // the mall basement
            var mallStairs = Interactable.All.OfType<StairsDoor>().FirstOrDefault(d => d.label.Contains("Mall Basement"));
            Check(mallStairs != null && World.AreaAt(mallStairs.transform.position)?.id == "exp_mall", "stairs in the Abandoned Mall lead down to the Mall Basement");
            G.player.Teleport(mallStairs.transform.position + new Vector3(0, 0, -1.4f)); Frames(3);
            mallStairs.Interact(G.player); Frames(60);
            Check(World.AreaAt(G.player.transform.position)?.id == "dun_mall_0" && World.InCave(G.player.transform.position), "down into the dark basement");
            Check(Interactable.All.OfType<StairsDoor>().Any(d => World.AreaAt(d.transform.position)?.id == "dun_mall_2" && d.needFlag == "dboss_mall"), "with a guardian at the bottom");
            // the sinkhole
            G.S.nights = (n0 / 5 + 2) * 5 + 1; Frames(2);
            Check(!World.DiveOpen && World.DiveNextIn == 2, "the Sinkhole isn't always open");
            G.S.nights += 2; Frames(2);
            Check(World.DiveOpen, "one day in five it is");
            G.player.Teleport(G.world.Spot("scout")); Frames(3);
            int run0 = G.S.diveRun;
            G.world.EnterDive(); Frames(60);
            var dive = World.Areas.First(a => a.id == "dive");
            Check(G.S.diveRun == run0 + 1 && dive.Contains(G.player.transform.position) && World.InCave(G.player.transform.position) && G.world.DiveDepth == 1, "go down: depth 1, dark");
            var stairs = Interactable.All.OfType<DiveStairs>().First();
            Vector3 stairs1 = stairs.transform.position;
            stairs.Interact(G.player); Frames(60);
            Check(G.world.DiveDepth == 1, "the way deeper needs this level's key");
            Interactable.All.OfType<KeyPickup>().First(k => dive.Contains(k.transform.position)).Interact(G.player); Frames(2);
            stairs.Interact(G.player); Frames(60);
            Check(G.world.DiveDepth == 2 && dive.Contains(G.player.transform.position) && G.S.Stat("dive_best") >= 2, "deeper: depth 2 (best depth remembered)");
            Check(!G.HasFlag("divekey") && Interactable.All.OfType<DiveStairs>().Count() == 1, "a fresh level with its own key");
            Check(GameObject.Everything.Select(g => g.GetComponent<Cache>()).Where(c => c != null && dive.Contains(c.transform.position)).All(c => c.id.StartsWith("dive_")), "its crates are fresh every run");
            var outUp = Interactable.All.OfType<StairsDoor>().First(d => dive.Contains(d.transform.position));
            outUp.Interact(G.player); Frames(60);
            Check(Vector3.Distance(G.player.transform.position, G.world.Spot("scout")) < 2f, "climb out any time, straight back to camp");
            G.world.EnterDive(); Frames(60);
            Check(G.world.DiveDepth == 1 && Interactable.All.OfType<DiveStairs>().Count() == 1, "next time it's a new layout from the top");
            Interactable.All.OfType<StairsDoor>().First(d => dive.Contains(d.transform.position)).Interact(G.player); Frames(60);
            G.S.nights = n0; Frames(2);
        }

        // v0.18 replay: collections, Scout, the Crystal Storm, New Game+
        {
            void WaitScene() { int g2 = 0; while (G.cutscene.Playing && g2++ < 60 * 60) { Input.pressed.Add(KeyCode.Space); Frames(1); Input.pressed.Clear(); Frames(1); } }
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            G.hud.win = HUD.Win.None; Frames(2);
            // collections
            G.S.collection.Clear(); Collections.Version++;
            G.S.flags.Remove("boss_AlphaWolf"); Frames(70);
            Check(!G.collections.Has("t_alpha"), "no trophy before the fight");
            G.SetFlag("boss_AlphaWolf"); Frames(70);
            Check(G.collections.Has("t_alpha"), "beat the Alpha Wolf: its fang goes in the collection");
            int relics0 = G.collections.RelicCount;
            Check(G.collections.TryRelic(1f, G.player.transform.position) && G.collections.RelicCount == relics0 + 1, "relics turn up in crates (never one you already have)");
            Vector3 shelfAt = Vector3.zero; bool found = false;
            for (int k = 0; k < 200 && !found; k++) { var c = World.BaseCenter + new Vector3((k % 20 - 10) * 0.9f, 0, (k / 20 - 5) * 1.2f); if (G.world.CanPlaceDecor(c) && Placed.All.All(pl => (pl.Pos - c).magnitude > 2.5f)) { shelfAt = c; found = true; } }
            Check(found, "room for a Trophy Shelf in camp");
            var shelfPl = G.world.PlaceDecor(Data.TrophyShelf, shelfAt, 0); Frames(3);
            var shelf = shelfPl.GetComponentInChildren<TrophyShelf>();
            var shelfItems = shelf != null ? shelf.transform.Find("Items") : null;
            Check(shelf != null && shelfItems != null && shelfItems.childCount == Mathf.Min(G.S.collection.Count, 6) && shelfItems.childCount >= 2, $"the shelf shows what you've collected ({shelfItems?.childCount})");
            G.collections.Add("r_duck"); G.collections.Add("r_teddy"); Frames(2);
            Check(shelf.transform.Find("Items").childCount == Mathf.Min(G.S.collection.Count, 6), "and updates when you find more");
            Check(!Data.IsDefenseOrPower(Data.TrophyShelf) && !Data.IsDefenseOrPower(Data.DogBed), "shelves and dog beds count as camp decor (mood)");

            // Scout
            var dog = G.dog;
            var dw = World.Areas.First(a => a.id == "deepwoods");
            Check(dog != null && !dog.Rescued && dw.Contains(dog.transform.position), "a hurt dog is waiting in the Deep Woods");
            G.player.Teleport(dog.transform.position + new Vector3(0, 0, -1.5f)); Frames(4);
            Check(G.player.focusInteract == dog, "you can walk up to him");
            G.S.items[(int)Item.CookedMeat] = 0; dog.Interact(G.player);
            Check(!dog.Rescued, "he needs food and a bandage first");
            G.S.items[(int)Item.CookedMeat] = 2; G.S.items[(int)Item.Bandage] = 1;
            dog.Interact(G.player); WaitScene();
            Check(dog.Rescued && dog.Following && G.S.items[(int)Item.CookedMeat] == 0, "fed and patched up: Scout follows you");
            var fieldPos = World.ZoneEntry(1) + new Vector3(0, 0, 12);
            G.player.Teleport(fieldPos); Frames(30);
            Check(Vector3.Distance(dog.transform.position, G.player.transform.position) < 6f, "he keeps up (even when you travel)");
            var calm = Enemy.Spawn(EnemyKind.Boar, G.player.transform.position + new Vector3(-6, 0, 4), 1, false);
            var wolf = Enemy.Spawn(EnemyKind.Wolf, G.player.transform.position + new Vector3(3, 0, 2), 1, false);
            wolf.Damage(1f, true, false); // you started it
            float w0 = wolf.hp, c0 = calm.hp; Frames(120);
            Check(!wolf || wolf.hp < w0 || !Enemy.All.Contains(wolf), "he bites whatever comes for you");
            Check(!calm || calm.hp >= c0 || calm.Hostile, "but leaves the peaceful ones alone");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            Frames(2);
            typeof(Dog).GetField("sniffT", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dog, 0f);
            Frames(3);
            var digSpot = Interactable.All.OfType<DigSpot>().FirstOrDefault();
            var pointed = typeof(Dog).GetField("pointing", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(dog);
            Check(digSpot != null || pointed != null, "now and then he sniffs something out");
            if (digSpot == null) { typeof(Dog).GetField("pointing", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dog, null); for (int k = 0; k < 6 && digSpot == null; k++) { typeof(Dog).GetField("sniffT", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dog, 0f); Frames(3); digSpot = Interactable.All.OfType<DigSpot>().FirstOrDefault(); } }
            int digs0 = G.S.Stat("digs");
            if (digSpot == null) digSpot = DigSpot.Make(G.player.transform.position + new Vector3(3, 0, 0)); // he kept pointing at a crate or a car instead
            if (digSpot != null) { digSpot.Interact(G.player); Frames(2); }
            Check(G.S.Stat("digs") == digs0 + 1 && !Interactable.All.OfType<DigSpot>().Any(), "dig it up for a little something");
            G.S.dogHp = 3f;
            var boar = Enemy.Spawn(EnemyKind.Boar, G.player.transform.position + new Vector3(2, 0, 2), 1, false);
            int gd = 0; while (G.S.dogRest <= 0 && gd++ < 600) Frames(1);
            Check(G.S.dogRest > 0 && Vector3.Distance(dog.transform.position, dog.Home) < 1.5f, "if he gets hurt he limps home and rests");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            G.S.dogRest = 0.05f; Frames(10);
            Check(dog.Following, "then comes back to you");
            dog.SendHome(); Frames(2);
            Check(G.S.dogState == 2 && !dog.Following, "send him home from the backpack");
            G.S.dogState = 1;

            // the Crystal Storm
            G.player.Teleport(World.BaseCenter + new Vector3(3, 0, -3)); Frames(5);
            G.S.flags.Remove("storm_unlocked"); G.S.flags.Remove("boss_Heart");
            Check(G.arena.WhyNot != null, "the Crystal Storm opens after the Heart");
            G.SetFlag("storm_unlocked");
            var before = (int[])G.S.items.Clone(); int bat0 = G.S.batTier, quest0 = G.S.quest, kills0 = G.S.Stat("kills"); float t0 = G.S.time;
            Vector3 from = G.player.transform.position;
            G.arena.Begin(0); Frames(60);
            var arenaA = World.Areas.First(a => a.id == "arena");
            Check(G.InArena && arenaA.Contains(G.player.transform.position), "into the arena");
            Check(G.Has(Item.Bat) && G.S.batTier == Data.BatTiers.Length - 1 && G.S.items[(int)Item.IronChestplate] == 1 && G.S.items[(int)Item.Arrow] == 0, "with the Brawler kit instead of your own stuff");
            int[] savedItems = null; int savedBat = -1; Vector3 savedAt = Vector3.zero;
            G.arena.WithStory(() => { savedItems = (int[])G.S.items.Clone(); savedBat = G.S.batTier; savedAt = new Vector3(G.S.px, 0, G.S.pz); });
            Check(savedItems.SequenceEqual(before) && savedBat == bat0 && Vector3.Distance(savedAt, from) < 0.5f, "saving in there writes your real backpack and spot to disk");
            Check(G.S.batTier == Data.BatTiers.Length - 1 && G.Has(Item.IronChestplate), "and you keep the kit while you play");
            Frames(60 * 6);
            Check(G.arena.Wave == 1 && Enemy.All.Any(e => arenaA.Contains(e.transform.position) && e.hunt), "wave 1 comes through the rifts");
            int guard2 = 0;
            while (G.arena.Wave < 3 && guard2++ < 60 * 90) { foreach (var e in Enemy.All.ToArray()) if (arenaA.Contains(e.transform.position)) e.Damage(99999, true, true); G.player.Heal(999); Frames(10); }
            Check(G.arena.Wave >= 3, $"waves keep coming (wave {G.arena.Wave})");
            Check(G.S.quest == quest0 && G.S.Stat("kills") == kills0 && Mathf.Abs(G.S.time - t0) < 0.001f, "nothing in there counts for the story, and the world's clock waits");
            int best0 = G.S.Stat("storm_best");
            DevTools.God = false; G.hud.win = HUD.Win.None; if (G.hud.BuildMode) G.hud.StopBuilding(); Frames(1);
            Check(!G.Blocked, "(nothing in the way)");
            G.player.Damage(99999); Frames(60 * 5);
            Check(!G.InArena && !G.player.dead && Vector3.Distance(G.player.transform.position, from) < 1f, "go down and you're back where you were");
            Check(G.S.items.SequenceEqual(before) && G.S.batTier == bat0, "with your own backpack, untouched");
            Check(G.S.Stat("storm_best") >= 2 && G.hud.win == HUD.Win.Storm && G.arena.ShowResults, $"best wave saved ({G.S.Stat("storm_best")}), results shown");
            Check(!Enemy.All.Any(e => arenaA.Contains(e.transform.position)), "the arena empties out");
            G.hud.win = HUD.Win.None;
            G.arena.Begin(1); Frames(60);
            Check(G.InArena && G.Has(Item.Bow) && G.S.items[(int)Item.Arrow] == 150, "Ranger kit");
            G.arena.Leave(); Frames(60);
            Check(!G.InArena && G.S.items.SequenceEqual(before), "leave any time from the pause menu");
            G.hud.win = HUD.Win.None;

            // New Game+
            G.SetFlag("talk_ilse_twin"); G.SetFlag("ach_first_wood"); G.SetFlag("boss_RaiderBoss");
            G.S.Set(G.S.levels, "workbench", 3); if (!G.S.built.Contains("workbench")) G.S.built.Add("workbench");
            var ng = G.NewGamePlusSave();
            Check(ng.ngLoop == G.S.ngLoop + 1 && ng.coins == G.S.coins && ng.quest == 0 && ng.built.Count == 0, "New Game+: loop up, gold kept, story from the top");
            Check(ng.collection.SequenceEqual(G.S.collection) && ng.dogState == 1 && ng.Get(ng.ngLevels, "workbench") == 3, "keeps the collection, Scout and what you unlocked");
            Check(ng.flags.Contains("ach_first_wood") && ng.flags.Contains("storm_unlocked") && !ng.flags.Contains("boss_RaiderBoss") && !ng.flags.Contains("talk_ilse_twin"), "achievements stay, story flags don't");
            Check(ng.Stat("storm_best") == G.S.Stat("storm_best") && ng.Stat("kills") == 0, "best runs stay, other counters start over");
            var realLevels = G.S.ngLevels; var realLv = G.S.Get(G.S.levels, "workbench");
            G.S.ngLevels = new List<KV>(); G.S.Set(G.S.ngLevels, "workbench", 3); G.S.Set(G.S.levels, "workbench", 1);
            var blade = Data.Recipes.First(r => r.item == Item.CrystalBlade);
            Check(G.Unlocked(blade), "rebuild the Workbench and its level 3 recipes are already there");
            G.S.ngLevels = realLevels; G.S.Set(G.S.levels, "workbench", realLv);
            Check(!G.Unlocked(blade) || realLv >= 3, "(only in New Game+)");
            int loop0 = G.S.ngLoop; G.S.ngLoop = 1;
            var tough = Enemy.Spawn(EnemyKind.Wolf, World.ZoneEntry(1) + new Vector3(5, 0, 20), 1, false);
            Check(Mathf.Abs(tough.maxHp - 30f * 1.4f * new[] { 0.7f, 1f, 1.35f }[G.S.difficulty]) < 0.1f, $"enemies are tougher each loop ({tough.maxHp})");
            UnityEngine.Object.Destroy(tough.gameObject);
            G.S.ngLoop = loop0;
            G.S.flags.Remove("talk_ilse_twin");
            Frames(2);
        }

        // v0.19 polish: controller, tutorial tips, difficulty, save slots, sounds
        {
            GUI.skin = new GUISkin { label = new GUIStyle(), box = new GUIStyle(), button = new GUIStyle() };
            GUIStyle.none = new GUIStyle();
            var onGui = typeof(HUD).GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.NonPublic);
            void Gui()
            {
                foreach (var et in new[] { EventType.Layout, EventType.Repaint })
                {
                    Event.current = new Event { type = et, mousePosition = new Vector2(-50, -50) };
                    try { onGui.Invoke(G.hud, null); }
                    catch (TargetInvocationException e) when (e.InnerException is ExitGUIException) { }
                }
                Event.current = null;
            }
            void Press(KeyCode k) { Input.pressed.Add(k); Frames(1); Input.pressed.Clear(); }
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = false; G.hud.win = HUD.Win.None; Frames(2);
            Press(KeyCode.JoystickButton7);
            Check(GameInput.PadActive && G.hud.win == HUD.Win.Pause, "controller: Start opens the menu");
            for (int k = 0; k < 3; k++) { Gui(); Frames(1); }
            int focus = Priv<int>(G.hud, "padFocus");
            Check(focus >= 0, $"a menu button is outlined ({focus})");
            Press(KeyCode.JoystickButton0); Gui(); Frames(1);
            Check(G.hud.win == HUD.Win.None, "A presses it (Resume)");
            Press(KeyCode.JoystickButton7); Gui(); Frames(1); Gui();
            Press(KeyCode.JoystickButton1);
            Check(G.hud.win == HUD.Win.None, "B backs out of a menu");
            Vector3 fp = G.player.transform.position;
            Press(KeyCode.JoystickButton1); // B outside menus = heal; nothing to break
            Check(G.hud.win == HUD.Win.None, "B outside menus doesn't open anything");

            // tutorial
            Tutorial.Enabled = true;
            G.tutorial.Replay(); Frames(120);
            Check(G.tutorial.Current != null && G.tutorial.Current.id == "move", $"tips come back from the start ({G.tutorial.Current?.id})");
            Check(G.tutorial.Current.Text.Contains("stick"), "and they talk about the controller when you're on one");
            G.player.Teleport(G.player.transform.position + new Vector3(8, 0, 0)); Frames(30);
            Check(G.HasFlag("tut_move") && G.tutorial.Current?.id != "move", "do the thing and the tip goes away");
            Frames(400);
            if (G.tutorial.Current != null) { var id = G.tutorial.Current.id; G.tutorial.Dismiss(); Check(G.HasFlag("tut_" + id), "Got it dismisses a tip for good"); }
            Tutorial.Enabled = false; Frames(10);
            Check(G.tutorial.Current == null, "tips can be turned off");
            Tutorial.Enabled = true;
            G.hud.Open(HUD.Win.Map); G.hud.win = HUD.Win.None;
            Check(G.HasFlag("tut_map_open"), "opening the map counts for its tip");

            // difficulty
            int d0 = G.S.difficulty;
            G.S.difficulty = 0;
            var soft = Enemy.Spawn(EnemyKind.Wolf, World.ZoneEntry(1) + new Vector3(6, 0, 20), 1, false);
            Check(Mathf.Abs(soft.maxHp - 30f * 0.7f * (1f + 0.4f * G.S.ngLoop)) < 0.1f && Mathf.Abs(soft.dmg - 7f * 0.6f * (1f + 0.25f * G.S.ngLoop)) < 0.1f, $"Cozy: weaker enemies ({soft.maxHp}, {soft.dmg})");
            UnityEngine.Object.Destroy(soft.gameObject);
            G.player.Teleport(World.ZoneEntry(1) + new Vector3(0, 0, 10)); Frames(2);
            G.S.carried[(int)Res.Wood] = 5; int bags = GameObject.Everything.Count(g => g.GetComponent<LootBag>() != null);
            G.player.Damage(99999); Frames(2);
            Check(G.player.dead && G.S.carried[(int)Res.Wood] == 5 && GameObject.Everything.Count(g => g.GetComponent<LootBag>() != null) == bags, "Cozy: getting knocked out costs nothing");
            Frames(60 * 4);
            Check(!G.player.dead, "and you wake up at camp as usual");
            G.S.difficulty = 2;
            var hard = Enemy.Spawn(EnemyKind.Wolf, World.ZoneEntry(1) + new Vector3(6, 0, 20), 1, false);
            Check(hard.maxHp > 30f * 1.3f, "Hard: tougher enemies");
            UnityEngine.Object.Destroy(hard.gameObject);
            G.S.difficulty = d0;

            // save slots
            var fpProp = typeof(SaveSystem).GetProperty("FilePath", BindingFlags.Static | BindingFlags.NonPublic);
            int slot0 = SaveSystem.Slot;
            string p0 = (string)fpProp.GetValue(null);
            SaveSystem.Slot = 2;
            string p2 = (string)fpProp.GetValue(null);
            Check(p0.EndsWith("survivalcraft_save.json") && p2.EndsWith("survivalcraft_save_3.json"), "three save slots (slot 1 keeps the old file)");
            SaveSystem.Slot = slot0;
            Check(SaveSystem.Peek(1) == null || SaveSystem.Peek(1).items != null, "peeking at a slot is safe");

            // sounds and music
            Check(new[] { Sfx.Bark, Sfx.Thunder, Sfx.Dig, Sfx.Horn, Sfx.Step, Sfx.Splash, Sfx.Howl, Sfx.Zap, Sfx.Crunch, Sfx.Whoosh, Sfx.Bird, Sfx.Cricket, Sfx.Wave, Sfx.Wind }.All(c => c != null), "new sound effects are all generated");
            var clips = Priv<AudioClip[]>(G.music, "clips");
            var compose = typeof(Music).GetMethod("Compose", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (Music.Mood md in Enum.GetValues(typeof(Music.Mood))) { var en = (System.Collections.IEnumerator)compose.Invoke(G.music, new object[] { md }); while (en.MoveNext()) { } }
            Check(clips.Length == 6 && clips.All(c => c != null), "six music moods (coast and cave added)");
            Check(G.GetComponent<Ambience>() != null, "ambient sounds running");
            Frames(2);
        }

        // v0.20 extras: cave vaults, supply drops, merged scenery
        {
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            DevTools.God = true; G.hud.win = HUD.Win.None; Frames(2);
            foreach (var (cid, card) in new[] { ("oldmine", Item.KeycardRed), ("metro", Item.KeycardGreen), ("crystalmine", Item.KeycardBlue) })
            {
                var cave = World.Areas.First(a => a.id == cid);
                var vault = World.Areas.FirstOrDefault(a => a.id == "vault_" + cid);
                var hatch = Interactable.All.OfType<VaultHatch>().FirstOrDefault(h => cave.Contains(h.transform.position));
                Check(cave.keycard == card && vault != null && hatch != null, $"{cave.name}: a {Data.Name(card)} vault door");
                if (hatch == null || vault == null) continue;
                Check(World.Areas.Count(a => a.Contains(vault.Center)) == 1 && World.InCave(vault.Center), $"{cave.name}: the vault is its own dark room");
                var caveCaches = GameObject.Everything.Select(g => g.GetComponent<Cache>()).Where(c => c != null && cave.Contains(c.transform.position)).ToList();
                Check(caveCaches.Count > 0 && caveCaches.All(c => c.bonus == card), $"{cave.name}: its crates can hold the keycard");
                G.S.zonesUnlocked = Math.Max(G.S.zonesUnlocked, cave.zone + 1);
                G.player.Teleport(hatch.transform.position + new Vector3(0, 0, -1.8f)); Frames(3);
                Check(G.player.focusInteract == hatch, $"{cave.name}: you can walk up to the vault door");
                G.S.items[(int)card] = 0; hatch.Interact(G.player); Frames(40);
                Check(cave.Contains(G.player.transform.position) && !hatch.Unlocked, $"{cave.name}: locked without a keycard");
                G.S.items[(int)card] = 1; hatch.Interact(G.player); Frames(40);
                Check(vault.Contains(G.player.transform.position) && G.S.items[(int)card] == 0 && hatch.Unlocked, $"{cave.name}: a keycard opens it (used up) and in you go");
                var lockers = GameObject.Everything.Select(g => g.GetComponent<Cache>()).Where(c => c != null && vault.Contains(c.transform.position)).ToList();
                Check(lockers.Count == 2 && lockers.All(l => l.lootMult >= 2f), $"{cave.name}: two vault lockers with double loot");
                var exit = Interactable.All.OfType<StairsDoor>().First(d => vault.Contains(d.transform.position));
                exit.Interact(G.player); Frames(40);
                Check(cave.Contains(G.player.transform.position), $"{cave.name}: and back out into the cave");
                hatch.Interact(G.player); Frames(40);
                Check(vault.Contains(G.player.transform.position), $"{cave.name}: stays open until the next reset");
                exit.Interact(G.player); Frames(40);
            }
            // supply drops
            int n0 = G.S.nights;
            G.player.Teleport(World.BaseCenter + new Vector3(2, 0, -2)); Frames(5);
            G.S.nights = (n0 / 4 + 2) * 4 + 3; Frames(70);
            Check(!SupplyDrops.Open && G.drops.Current == null, "no supply drop most days");
            G.S.nights += 2; Frames(70);
            var drop = G.drops.Current;
            Check(SupplyDrops.Open && drop != null && G.drops.Where.HasValue, "one day in four a supply drop comes down");
            if (drop != null)
            {
                var dp = drop.transform.position;
                Check(!World.InBase(dp, 5f) && World.AreaAt(dp) == null && World.ZoneAt(dp.z) < G.S.zonesUnlocked, "somewhere up the road you've opened");
                Check(Enemy.All.Count(e => (e.transform.position - dp).magnitude < 9f) >= 3, "guards show up for it");
                Check(!drop.Available, "it floats down first");
                Frames(150);
                Check(drop.Available, "then you can open it");
                int coins0 = G.S.coins, drops0 = G.S.Stat("drops");
                G.DepositAll(); drop.Interact(G.player); TakeOpen(); Frames(5);
                Check(G.S.Stat("drops") == drops0 + 1 && G.S.coins > coins0 && !G.drops.Where.HasValue, "good loot, and it's gone from the map");
                G.S.nights += 0; Frames(70);
                Check(G.drops.Current == null || !G.drops.Where.HasValue, "only one per drop day");
            }
            G.S.nights = n0; Frames(70);
            Check(!SupplyDrops.Open || G.drops.Current != null || G.HasFlag("drop_" + G.S.nights), "the drop leaves when the day's over");
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            Check(G.world.Batched > 2000, $"still scenery gets merged ({G.world.Batched} pieces)");
            Check(Settings.CamScales.Length == 3, "camera distance setting");
            Frames(2);
        }

        // v0.21: feedback to the dev, error catcher, zone change in the arena, tidy flags
        {
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            G.hud.win = HUD.Win.None; DevTools.God = true; Frames(2);
            // errors get remembered for bug reports
            int err0 = Diagnostics.Errors;
            Application.FireLog("NullReferenceException: test", "Enemy.Update () (at Assets/Scripts/Gameplay/Enemy.cs:42)\nmore", LogType.Exception);
            Application.FireLog("just a log line", "", LogType.Log);
            Check(Diagnostics.Errors == err0 + 1 && Diagnostics.Recent.Last().msg.Contains("test") && Diagnostics.Report().Contains("Recent errors"), "errors are remembered for bug reports (plain logs aren't)");
            Check(Diagnostics.Report().Contains(GameManager.Version) && Diagnostics.Report().Contains("story step"), "the report says which version and where you are");
            // the feedback window
            G.hud.Open(HUD.Win.Feedback); Frames(1);
            Input.pressed.Add(KeyCode.I); Frames(1); Input.pressed.Clear();
            Check(G.hud.win == HUD.Win.Feedback, "typing an I in the note doesn't open the bag");
            typeof(HUD).GetField("fbText", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G.hud, "The dog walked through a wall\nnear the quarry");
            typeof(HUD).GetField("fbKind", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G.hud, 1);
            try { System.IO.File.Delete(HUD.FeedbackFile); } catch { }
            Application.opened.Clear();
            int fb0 = G.S.Stat("feedback");
            typeof(HUD).GetMethod("SendFeedback", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(G.hud, new object[] { true });
            var mail = Application.opened.FirstOrDefault() ?? "";
            Check(mail.StartsWith("mailto:" + HUD.DevEmail) && mail.Contains(Uri.EscapeDataString("Issue: The dog walked through a wall")) && mail.Contains("NullReferenceException"), "Send opens an email to the dev with the note, the game info and recent errors");
            Check(System.IO.File.Exists(HUD.FeedbackFile) && System.IO.File.ReadAllText(HUD.FeedbackFile).Contains("near the quarry"), "and the note is saved on the device too");
            Check(G.S.Stat("feedback") == fb0 + 1 && GUIUtility.systemCopyBuffer.Contains("[Issue]"), "and copied to the clipboard");
            Input.pressed.Add(KeyCode.Escape); Frames(1); Input.pressed.Clear(); Frames(1);
            Check(G.hud.win == HUD.Win.None, "Esc closes it");
            // the Crystal Storm doesn't count as changing zones
            G.SetFlag("storm_unlocked");
            G.player.Teleport(World.ZoneEntry(3) + new Vector3(0, 0, 15)); Frames(10);
            int z0 = G.S.Stat("zone_0"), z3 = G.S.Stat("zone_3");
            G.arena.Begin(0); Frames(60);
            Check(G.InArena && G.S.Stat("zone_0") == z0, "going into the Crystal Storm from up north isn't 'entering the Suburb' (no ad, no toast)");
            // the ring keeps enemies in
            var stray = Enemy.Spawn(EnemyKind.Wolf, World.ArenaCenter + new Vector3(23f, 0, 23f), 0, false); Frames(2);
            Check(!stray || (stray.transform.position - World.ArenaCenter).magnitude <= World.ArenaR, "nothing ends up outside the arena's ring");
            G.arena.Leave(); Frames(60);
            Check(!G.InArena && G.S.Stat("zone_3") == z3, "and coming back out isn't a zone change either");
            G.hud.win = HUD.Win.None;
            // old per-period flags get tidied
            G.SetFlag("drop_1"); G.SetFlag("dropg_1"); G.SetFlag("vault_lighthouse_0_0"); G.SetFlag("cvault_oldmine_0"); G.SetFlag("drop_" + G.S.nights); G.SetFlag("boss_AlphaWolf");
            G.S.nights += 9; G.PruneFlags();
            Check(!G.HasFlag("drop_1") && !G.HasFlag("dropg_1") && !G.HasFlag("vault_lighthouse_0_0") && !G.HasFlag("cvault_oldmine_0") && G.HasFlag("boss_AlphaWolf"), "old vault and drop flags are tidied, story flags stay");
            G.S.nights -= 9;
            // the wall grid answers exactly like checking every wall
            var rnd = new System.Random(3); int same = 0, tried = 0;
            var boxesF = typeof(Obstacles).GetField("boxes", BindingFlags.Static | BindingFlags.NonPublic);
            for (int k = 0; k < 400; k++)
            {
                var a = new Vector3((float)rnd.NextDouble() * 60 - 30, 0, (float)rnd.NextDouble() * 350);
                var b = a + new Vector3((float)rnd.NextDouble() * 20 - 10, 0, (float)rnd.NextDouble() * 20 - 10);
                tried++;
                if (Obstacles.Blocked(a, b) == SlowBlocked(a, b) && (Obstacles.Resolve(a, 0.5f) - SlowResolve(a, 0.5f)).magnitude < 1e-4f) same++;
            }
            Check(same == tried, $"the faster wall checks give the same answers ({same}/{tried})");
            Frames(2);
        }

        // v0.22: the world map
        {
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            G.hud.win = HUD.Win.None; DevTools.God = true; Frames(2);
            var nodes = MapNodes.All;
            Check(nodes.Count >= 34 && nodes.Select(n => n.id).Distinct().Count() == nodes.Count, $"{nodes.Count} pins on the map, no duplicates");
            Check(nodes.All(n => n.at.x > 0.02f && n.at.x < 0.98f && n.at.y > 0.02f && n.at.y < 0.98f), "every pin is on the picture");
            foreach (var d in Data.Expeditions) Check(nodes.Any(n => n.exp == d), $"expedition {d.name} has a pin");
            foreach (var a in World.Areas.Where(a => !a.id.StartsWith("exp_") && !a.id.StartsWith("dun_") && !a.id.StartsWith("vault_") && a.id != "dive" && a.id != "arena" && a.id != "coast"))
                Check(nodes.Any(n => n.id == a.id), $"{a.name} has a pin");
            foreach (var es in ExploreSite.All) Check(nodes.Any(n => n.id == es.id), $"{es.title} has a pin");
            for (int i = 1; i <= 4; i++) { var gn = MapNodes.Get("gate" + i); var gg = G.world.gates.First(x => x.index == i); Check(gn != null && gn.extra.Contains(Data.Enemy(gg.boss).name), $"gate {i} pin names its boss ({gn?.extra})"); }
            // danger colours follow your progress
            int zu = G.S.zonesUnlocked; bool heart = G.HasFlag("boss_Heart");
            G.S.zonesUnlocked = 1; G.S.flags.Remove("boss_Heart");
            Check(G.hud.Risk(MapNodes.Get("camp")) == 0 && G.hud.Risk(MapNodes.Get("gas")) == 1 && G.hud.Risk(MapNodes.Get("quarry")) == 2 && G.hud.Risk(MapNodes.Get("gate1")) == 2, "early on: camp green, the Suburb yellow, the forest and its boss red");
            G.S.zonesUnlocked = 5;
            bool lhDone = G.HasFlag("dboss_lighthouse"); G.S.flags.Remove("dboss_lighthouse");
            Check(G.hud.Risk(MapNodes.Get("gas")) == 0 && G.hud.Risk(MapNodes.Get("grotto")) == 1 && G.hud.Risk(MapNodes.Get("lighthouse")) == 2, "later: the Suburb green, the Hollow yellow, the Coast dungeons red");
            G.SetFlag("dboss_lighthouse");
            Check(G.hud.Risk(MapNodes.Get("lighthouse")) == 1, "a cleared dungeon gets a step easier");
            if (!lhDone) G.S.flags.Remove("dboss_lighthouse");
            // travelling
            G.player.Teleport(World.BaseCenter + new Vector3(2, 0, -3)); Frames(3);
            Check(G.hud.YouAreHere()?.id == "camp", "at camp, the map says you're at camp");
            var q = MapNodes.Get("quarry");
            bool radio = G.Built("radio"), t1 = G.Built("tower1"), qf = G.HasFlag("site_quarry");
            G.S.built.Remove("tower1"); G.S.flags.Remove("site_quarry");
            Check(G.hud.WhyNotTravel(q).Contains("Find it"), "you have to find a place on foot before you can travel there");
            G.SetFlag("site_quarry"); if (!radio) G.S.built.Add("radio");
            Check(G.hud.WhyNotTravel(q).Contains("travel tower"), "and rebuild that zone's travel tower");
            G.S.built.Add("tower1");
            Check(G.hud.CanTravel(q), "then you can travel there from anywhere");
            var wolf2 = Enemy.Spawn(EnemyKind.Wolf, G.player.transform.position + new Vector3(4, 0, 0), 0, false); wolf2.Damage(1f, true, false);
            Check(G.hud.WhyNotTravel(q).Contains("enemies"), "but not with enemies on you");
            UnityEngine.Object.Destroy(wolf2.gameObject); Frames(2);
            // a boss you walked away from (or that knocked you out) doesn't lock travel everywhere (v0.24)
            var farBoss = G.world.SpawnBoss(EnemyKind.AlphaWolf, G.player.transform.position + new Vector3(0, 0, 60)); Frames(2);
            Check(Enemy.ActiveBoss == farBoss && G.hud.CanTravel(q), "a boss far away doesn't stop map travel");
            var stoodAt = G.player.transform.position;
            G.player.Teleport(farBoss.transform.position + new Vector3(6, 0, 0)); Frames(1);
            Check((G.hud.WhyNotTravel(q) ?? "").Contains("boss"), "but a boss right next to you does");
            UnityEngine.Object.Destroy(farBoss.gameObject); Frames(2);
            G.player.Teleport(stoodAt); Frames(2);
            G.hud.TravelNow(q); Frames(60);
            Check(Vector3.Distance(G.player.transform.position, q.where().Value) < 8f && G.hud.win == HUD.Win.None, "travel takes you there");
            Check(G.hud.YouAreHere() == q, "and the map knows where you are");
            // walk there: a marker that clears when you arrive
            var orch = MapNodes.Get("orchard");
            G.hud.waypoint = orch.where(); G.hud.waypointName = orch.name;
            G.player.Teleport(orch.where().Value); Frames(2);
            G.hud.win = HUD.Win.None;
            var onGui2 = typeof(HUD).GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.NonPublic);
            GUI.skin = new GUISkin { label = new GUIStyle(), box = new GUIStyle(), button = new GUIStyle() }; GUIStyle.none = new GUIStyle();
            foreach (var et in new[] { EventType.Layout, EventType.Repaint }) { Event.current = new Event { type = et }; try { onGui2.Invoke(G.hud, null); } catch (TargetInvocationException ex) when (ex.InnerException is ExitGUIException) { } }
            Event.current = null;
            Check(!G.hud.waypoint.HasValue, "the walk-there marker clears when you get there");
            // the screen draws (pins, panel, every kind) without errors
            G.hud.Open(HUD.Win.Map);
            int errs = errors.Count;
            foreach (var n in nodes)
            {
                typeof(HUD).GetField("mapSel", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G.hud, n.id);
                foreach (var et in new[] { EventType.Layout, EventType.Repaint }) { Event.current = new Event { type = et }; try { onGui2.Invoke(G.hud, null); } catch (TargetInvocationException ex) when (ex.InnerException is ExitGUIException) { } catch (TargetInvocationException ex) { errors["map " + n.id + ": " + ex.InnerException.Message] = 1; } }
            }
            Event.current = null;
            Check(errors.Count == errs, "the map screen draws every pin's panel without errors");
            G.hud.win = HUD.Win.None;
            if (!t1) G.S.built.Remove("tower1"); if (!radio) G.S.built.Remove("radio"); if (!qf) G.S.flags.Remove("site_quarry");
            G.S.zonesUnlocked = zu; if (heart) G.SetFlag("boss_Heart");
            G.player.Teleport(World.BaseCenter + new Vector3(2, 0, -3)); Frames(30);
        }

        // v0.31: dens (a pack guarding a hoard) and the explore sites' daily features
        {
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            G.hud.win = HUD.Win.None; Frames(2);
            Check(Den.All.Count >= 8, $"there are dens out in the zones ({Den.All.Count})");
            var den = Den.All.FirstOrDefault(d => d.zone == 0) ?? Den.All.FirstOrDefault();
            if (den != null)
            {
                int zu = G.S.zonesUnlocked; G.S.zonesUnlocked = Mathf.Max(zu, den.zone + 1);
                var dir = (den.transform.position - World.BaseCenter); dir.y = 0;
                G.player.Teleport(Obstacles.Resolve(den.transform.position - dir.normalized * 30f, 0.5f)); Frames(90);
                Check(den.Alive == den.pack.Length, $"walking near a den, its pack is there ({den.Alive}/{den.pack.Length})");
                var guards = Enemy.All.Where(e => e.den == den).ToList();
                var g0 = guards.Select(e => e.transform.position).ToList();
                Frames(180);
                Check(guards.All(e => (e.transform.position - den.transform.position).magnitude < den.radius + 3f), "the pack stays round its den while you keep your distance");
                G.player.Teleport(Obstacles.Resolve(den.transform.position - dir.normalized * (den.radius + 1.5f), 0.5f)); Frames(120);
                float closest = guards.Min(e => (e.transform.position - G.player.transform.position).magnitude);
                Check(closest < 3.5f, $"come close and they come for you ({closest:0.0} m)");
                G.player.Teleport(World.BaseCenter + new Vector3(2, 0, -3)); Frames(240);
                Check(guards.All(e => e == null || (e.transform.position - den.transform.position).magnitude < den.radius + 4f), "run off and they go back to the den");
                foreach (var e in guards) if (e != null) typeof(Enemy).GetMethod("Die", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(e, null);
                Frames(150);
                Check(den.Cleared && den.Alive == 0, "kill the pack and the den is cleared");
                var hoard = den.GetComponentInChildren<Cache>();
                Check(hoard != null && hoard.lootMult > 1.5f, "it guards a hoard with better loot than a crate");
                G.player.Teleport(Obstacles.Resolve(den.transform.position - dir.normalized * 30f, 0.5f)); Frames(90);
                Check(den.Alive == 0, "the pack doesn't come straight back");
                G.S.nights += Den.BackAfterNights; Frames(90);
                Check(den.Alive == den.pack.Length, "two nights later it has moved back in");
                foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
                G.S.nights -= Den.BackAfterNights; G.S.zonesUnlocked = zu;
                G.player.Teleport(World.BaseCenter + new Vector3(2, 0, -3)); Frames(30);
            }
            var feat = Interactable.All.OfType<SiteFeature>().FirstOrDefault(f => f.site == 1);
            Check(Interactable.All.OfType<SiteFeature>().Count() == 5, "every explore site has something to use");
            if (feat != null)
            {
                G.S.flags.Remove("cleared_site_quarry");
                Check(!feat.Available, "you have to get through the junk ring first");
                G.SetFlag("cleared_site_quarry");
                Check(feat.Available, "then the quarry's rock face is there to use");
                int st0 = G.S.carried[(int)Res.Stone] + G.S.stored[(int)Res.Stone]; G.DepositAll();
                feat.Interact(G.player); Frames(2);
                TakeOpen();
                Check(G.S.carried[(int)Res.Stone] > 0, $"it gives stone and ore ({G.S.carried[(int)Res.Stone]} stone, {G.S.carried[(int)Res.Iron]} iron)");
                Check(!feat.Available, "once a day");
                G.S.nights++; Check(feat.Available, "and again the next day"); G.S.nights--;
            }
        }

        // v0.34: a dungeon guardian that isn't a "boss" kind (the Mall Basement's raider brute) still opens the way out
        {
            var gb = Enemy.Spawn(EnemyKind.RaiderBrute, World.BaseCenter + new Vector3(30, 0, 40), 0, false); Frames(1);
            gb.bossFlag = "dboss_testmall"; G.S.flags.Remove("dboss_testmall");
            typeof(Enemy).GetMethod("Die", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(gb, null); Frames(2);
            Check(G.HasFlag("dboss_testmall"), "beating the Mall Basement's guardian (a raider brute) opens the way out");
            var stairsOut = Interactable.All.OfType<StairsDoor>().FirstOrDefault(sd => sd.needFlag == "dboss_mall");
            Check(stairsOut != null, "the Mall Basement's way out waits for its guardian");
            G.S.flags.Remove("dboss_testmall");
            // nothing solid sits on a dungeon's stairs up, and you can travel by map from inside one
            var ups = G.world.Root.GetComponentsInChildren<StairsDoor>(true).Where(sd => sd.label == "Climb back up" || sd.label == "Go back up a level").ToList();
            Check(ups.Count > 0 && ups.All(sd => (Obstacles.Resolve(sd.transform.position + new Vector3(1.2f, 0, 1.2f), 0.5f) - (sd.transform.position + new Vector3(1.2f, 0, 1.2f))).magnitude < 0.05f),
                $"the dungeons' stairs up aren't blocked by barrels or shelves ({ups.Count})");
            // v0.35: a place you cleared stays cleared for 4 hours (mobs, guardian, crates), then it all comes back
            {
                var topUp = typeof(Spawner).GetMethod("TopUpAreas", BindingFlags.NonPublic | BindingFlags.Static);
                var die = typeof(Enemy).GetMethod("Die", BindingFlags.Instance | BindingFlags.NonPublic);
                int Count(Area ar) => Enemy.All.Count(e => !e.raid && ar.Contains(e.transform.position));
                var lvA = World.Areas.Where(ar => ar.id.StartsWith("dun_mall_") && ar.pop.Count >= 2).OrderByDescending(Count).First();
                var bossA = World.Areas.First(ar => ar.id == "dun_mall_2");
                G.S.areaResets.Clear(); AreaReset.SkipHours = 0;
                int zonesWas = G.S.zonesUnlocked; G.S.zonesUnlocked = Math.Max(G.S.zonesUnlocked, 5);
                G.player.Teleport(World.BaseCenter); Frames(1);
                for (int k = 0; k < 12 && Count(lvA) < lvA.pop.Count; k++) { lvA.refillAt = 0; topUp.Invoke(null, new object[] { G }); } // earlier tests cleared the place out
                if (!Enemy.All.Any(e => e.bossFlag == "dboss_mall")) bossA.onReset?.Invoke();
                int full = Count(lvA);
                Check(full >= 2, $"the Mall Basement level has its enemies ({full})");
                die.Invoke(Enemy.All.First(e => lvA.Contains(e.transform.position) && string.IsNullOrEmpty(e.bossFlag)), null);
                die.Invoke(Enemy.All.First(e => lvA.Contains(e.transform.position) && string.IsNullOrEmpty(e.bossFlag)), null);
                var guard = Enemy.All.FirstOrDefault(e => e.bossFlag == "dboss_mall");
                Check(guard != null, "the Mall Basement's guardian waits at the bottom");
                if (guard != null) die.Invoke(guard, null);
                var crate = Interactable.All.OfType<Cache>().FirstOrDefault(c => World.AreaAt(c.transform.position) is Area ca && ca.id.StartsWith("dun_mall_"));
                Check(crate != null, "the Mall Basement has crates");
                if (crate != null) { G.S.caches.RemoveAll(k => k.k == crate.id); crate.Interact(G.player); G.hud.win = HUD.Win.None; }
                Frames(2);
                Check(AreaReset.Cleared(lvA) && AreaReset.BossDown(bossA), "killing things in a dungeon level starts its 4-hour clock");
                for (int k = 0; k < 3; k++) { foreach (var ar in World.Areas) ar.refillAt = 0; topUp.Invoke(null, new object[] { G }); }
                Check(Count(lvA) == full - 2, $"what you killed stays dead before the 4 hours are up ({Count(lvA)} of {full})");
                Check(crate == null || !crate.Ready, "a looted dungeon crate stays empty before the 4 hours are up");
                Check(!Enemy.All.Any(e => e.bossFlag == "dboss_mall"), "the guardian stays beaten before the 4 hours are up");
                AreaReset.SkipHours = 3; foreach (var ar in World.Areas) ar.refillAt = 0; topUp.Invoke(null, new object[] { G });
                Check(Count(lvA) == full - 2, "still cleared after 3 hours");
                AreaReset.SkipHours = 4.1; foreach (var ar in World.Areas) ar.refillAt = 0; topUp.Invoke(null, new object[] { G });
                Check(Count(lvA) >= full, $"after 4 hours the level is full again ({Count(lvA)} of {full})");
                Check(Enemy.All.Any(e => e.bossFlag == "dboss_mall"), "after 4 hours the guardian is back");
                Check(crate == null || crate.Ready, "after 4 hours the dungeon's crates are full again");
                Check(G.HasFlag("dboss_mall"), "the way out stays open once you've beaten the guardian");
                // on a reload, the dead stay dead: the world spawns everyone, then the ones you'd killed go away
                AreaReset.SkipHours = 0;
                die.Invoke(Enemy.All.First(e => lvA.Contains(e.transform.position) && string.IsNullOrEmpty(e.bossFlag)), null); Frames(1);
                int before = Count(lvA);
                AreaReset.OnLoad(); Frames(1);
                Check(Count(lvA) == before - 1, "a reload doesn't bring back what you killed");
                G.S.areaResets.Clear(); G.S.zonesUnlocked = zonesWas;
                foreach (var e in Enemy.All.Where(e => e.bossFlag == "dboss_mall").ToList()) { e.gameObject.SetActive(false); }
                // a dropped loot bag is in the save until you pick it up
                int bags0 = G.S.bags.Count;
                var res = new int[Data.ResCount]; res[0] = 5;
                G.world.SpawnLootBag(G.player.transform.position + new Vector3(2, 0, 0), res, 3, 0);
                Check(G.S.bags.Count == bags0 + 1 && G.S.bags.Last().res[0] == 5, "your dropped loot bag is saved (it used to vanish on a reload)");
                var lb = G.world.Root.GetComponentsInChildren<LootBag>(true).Last();
                for (int i = 0; i < Data.ResCount; i++) G.S.carried[i] = 0;
                lb.Interact(G.player); Frames(1);
                Check(G.S.bags.Count == bags0, "picking up your bag takes it out of the save");
            }
            // v0.36: hover (PC) or press and hold (phone) a backpack tile to see what it is
            {
                for (int i = 0; i < Data.ResCount; i++) G.S.carried[i] = 0;
                G.S.carried[(int)Res.Wood] = 37;
                G.hud.Open(HUD.Win.Inventory); Frames(2);
                // (v0.41: another count can read 37 too - 37 arrows after picking up a loot bag - so try each "37")
                Rect? lab = null;
                foreach (var cand in GuiFindAll(G.hud, "37"))
                {
                    var probe = new Vector2(cand.xMax - 20, cand.y - 18);
                    GuiEvent(G.hud, EventType.Layout, probe); GuiEvent(G.hud, EventType.Repaint, probe);
                    if (Priv<bool>(G.hud, "tipSet") && Priv<string>(G.hud, "tipTitle") == "Wood") { lab = cand; break; }
                }
                Check(lab.HasValue, "the backpack shows the 37 wood");
                if (lab.HasValue)
                {
                    var at = new Vector2(lab.Value.xMax - 20, lab.Value.y - 18);
                    GuiEvent(G.hud, EventType.Layout, at); GuiEvent(G.hud, EventType.Repaint, at);
                    Check(Priv<bool>(G.hud, "tipSet") && Priv<string>(G.hud, "tipTitle") == "Wood", $"hovering the wood shows its tooltip ({Priv<string>(G.hud, "tipTitle")})");
                    GameInput.simulateTouch = true;
                    GuiEvent(G.hud, EventType.Layout, at); GuiEvent(G.hud, EventType.Repaint, at);
                    Check(!Priv<bool>(G.hud, "tipSet"), "on a phone a quick look doesn't pop a tooltip");
                    GuiEvent(G.hud, EventType.Layout, at); GuiEvent(G.hud, EventType.MouseDown, at);
                    Time.unscaledTime += 0.6f;
                    GuiEvent(G.hud, EventType.Layout, at); GuiEvent(G.hud, EventType.Repaint, at);
                    Check(Priv<bool>(G.hud, "tipSet") && Priv<string>(G.hud, "tipTitle") == "Wood", "pressing and holding the wood shows its tooltip");
                    GuiEvent(G.hud, EventType.Layout, at); GuiEvent(G.hud, EventType.MouseUp, at);
                    GameInput.simulateTouch = false;
                }
                G.hud.win = HUD.Win.None; G.S.carried[(int)Res.Wood] = 0;
            }
            // v0.36: tools and armour upgrade in place; the Stash holds a set amount, more with Storage Crates
            {
                var keepItems = (int[])G.S.items.Clone(); var keepGear = (int[])G.S.gear.Clone();
                G.S.items[(int)Item.StoneAxe] = 1; G.S.items[(int)Item.MetalAxe] = 0; G.S.items[(int)Item.IronAxe] = 0;
                G.S.items[(int)Item.MetalAxe] = 1; G.UpgradeChain(Item.MetalAxe);
                Check(G.S.items[(int)Item.StoneAxe] == 0 && G.S.items[(int)Item.MetalAxe] == 1, "crafting a Metal Axe upgrades your Stone Axe (one axe in the bag)");
                Check(G.Has(Item.StoneAxe) && G.AxeTier == 2, "a Metal Axe still counts as having a Stone Axe (quests, recipes)");
                // v0.42: getting one from a chest, the caravan or a search follows the same rule as crafting and loading
                G.Gain(Item.StoneAxe);
                Check(G.S.items[(int)Item.StoneAxe] == 0 && G.S.items[(int)Item.MetalAxe] == 1, "a Stone Axe you pick up next to your Metal Axe isn't kept (it used to vanish on the next load instead)");
                G.Gain(Item.IronAxe);
                Check(G.S.items[(int)Item.MetalAxe] == 0 && G.S.items[(int)Item.IronAxe] == 1, "an Iron Axe you pick up replaces the Metal Axe");
                var rt = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(G.S));
                var fixM = typeof(SaveSystem).GetMethod("Fix", BindingFlags.Static | BindingFlags.NonPublic); fixM.Invoke(null, new object[] { rt });
                Check(new[] { Item.StoneAxe, Item.MetalAxe, Item.IronAxe }.All(x => rt.items[(int)x] == G.S.items[(int)x]), "and loading the save doesn't change your axes");
                G.S.items[(int)Item.IronAxe] = 0; G.S.items[(int)Item.MetalAxe] = 1;
                G.S.items[(int)Item.WoolCap] = 0; G.S.items[(int)Item.CrystalCirclet] = 0;
                G.S.items[(int)Item.LeatherCap] = 1; G.S.gear[0] = (int)Item.LeatherCap;
                G.S.items[(int)Item.IronHelmet] = 1; G.UpgradeChain(Item.IronHelmet);
                Check(G.S.items[(int)Item.LeatherCap] == 0 && G.S.gear[0] == (int)Item.IronHelmet, "upgrading the cap you wear puts the Iron Helmet on");
                // v0.43: random play found you could put on the Leather Cap the helmet stands in for; the next load swapped it back
                G.Equip(Item.LeatherCap);
                Check(G.S.gear[0] == (int)Item.IronHelmet, "asking to wear a lower tier you no longer have keeps the Iron Helmet on");
                var rt2 = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(G.S)); fixM.Invoke(null, new object[] { rt2 });
                Check(rt2.gear[0] == G.S.gear[0], "and loading the save doesn't change what you wear");
                var old = new SaveData { items = new int[Data.ItemCount], gear = new int[3] };
                old.items[(int)Item.StonePickaxe] = 1; old.items[(int)Item.MetalPickaxe] = 1; old.items[(int)Item.WoolCap] = 1; old.items[(int)Item.LeatherCap] = 1; old.gear[0] = (int)Item.WoolCap;
                typeof(SaveSystem).GetMethod("Fix", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { old });
                Check(old.items[(int)Item.StonePickaxe] == 0 && old.items[(int)Item.MetalPickaxe] == 1 && old.items[(int)Item.WoolCap] == 0 && old.gear[0] == (int)Item.LeatherCap,
                    "an old save keeps the best tool and armour of each kind, and wears the better cap");
                G.S.items = keepItems; G.S.gear = keepGear;

                int keepBonus = G.S.stashBonus; G.S.stashBonus = 0;
                int cap = G.StashCap, keepWood = G.S.stored[(int)Res.Wood], keepCarried = G.S.carried[(int)Res.Wood];
                G.S.stored[(int)Res.Wood] = cap - 10; G.S.carried[(int)Res.Wood] = 30;
                G.DepositAll();
                Check(G.S.stored[(int)Res.Wood] == cap && G.S.carried[(int)Res.Wood] == 20, $"a full Stash leaves the rest in your backpack ({G.S.stored[(int)Res.Wood]}/{cap}, {G.S.carried[(int)Res.Wood]} left)");
                var crate = new DecorSave { type = Data.StorageCrate };
                G.S.decor.Add(crate);
                Check(G.StashCap == cap + Data.StashPerCrate, "a Storage Crate gives the Stash more room");
                G.DepositAll();
                Check(G.S.carried[(int)Res.Wood] == 0, "then the rest fits");
                G.S.decor.Remove(crate); G.S.stored[(int)Res.Wood] = keepWood; G.S.carried[(int)Res.Wood] = keepCarried;
                // an old save with more than the limit keeps room for all of it
                G.S.stored[(int)Res.Wood] = 2000; G.FitStash();
                Check(G.StashCap >= 2300 && G.StashRoom(Res.Wood) >= 300, $"an old save with 2000 wood gets room for it all, and more ({G.StashCap})");
                G.S.stored[(int)Res.Wood] = keepWood; G.S.stashBonus = keepBonus;
            }
            // v0.36: raids every 5th night, a warning the evening before, small first raids
            if (!G.raids.Active)
            {
                int qWas = G.S.quest, nWas = G.S.nights, raidsWas = G.S.Stat("raids"); float tWas = G.S.time; int repWas = G.S.repRaid;
                G.S.quest = Math.Max(G.S.quest, 11); G.S.repRaid = 0;
                Check(G.factions.RaidEvery == 5, "raids come every 5th night (was every 3rd)");
                G.S.nights = 13; G.S.time = 0.65f; // tomorrow night is a raid night
                typeof(Raids).GetField("wasNight", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G.raids, false);
                Check(G.raids.NightsUntil == 1, $"the raid is tomorrow night ({G.raids.NightsUntil})");
                typeof(Raids).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(G.raids, null);
                var toasts = Priv<System.Collections.IList>(G.hud, "toasts");
                bool early = false; foreach (var t in toasts) if (((string)t.GetType().GetField("text").GetValue(t)).Contains("tomorrow night")) early = true;
                Check(early, "you're warned the evening before a raid");
                G.S.Set(G.S.stats, "raids", 0);
                foreach (var e in Enemy.All.Where(e => e.raid).ToList()) e.gameObject.SetActive(false);
                G.raids.StartRaid();
                typeof(Raids).GetMethod("SpawnWave", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(G.raids, null);
                int first = Enemy.All.Count(e => e.raid);
                Check(first <= 4 && G.raids.Remaining <= 4 + 5, $"your first raid starts small ({first} raiders in the first wave)");
                typeof(Raids).GetMethod("EndRaid", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(G.raids, null);
                G.S.quest = qWas; G.S.nights = nWas; G.S.time = tWas; G.S.Set(G.S.stats, "raids", raidsWas); G.S.repRaid = repWas;
            }
            // v0.37: the truck - fix it, fill it, drive it, ram things, travel with it, get out
            {
                var v = Vehicle.I;
                Check(v != null && (v.transform.position - Vehicle.HomeSpot).magnitude < 0.5f, "a broken-down truck waits just north of camp");
                bool fixedWas = G.S.carFixed; G.S.carFixed = false; G.S.carFuel = 0;
                G.S.items[(int)Item.SpareParts] = 0; G.S.items[(int)Item.CopperWire] = 0;
                Check(v.Prompt.StartsWith("Fix the truck"), $"it needs fixing first ({v.Prompt})");
                v.Interact(G.player);
                Check(!G.S.carFixed, "without the parts it stays broken");
                G.S.items[(int)Item.SpareParts] = 4; G.S.items[(int)Item.CopperWire] = 2; DevTools.AddRes(100);
                int coal0 = G.Total(Res.Coal);
                v.Interact(G.player);
                Check(G.S.carFixed && G.S.items[(int)Item.SpareParts] == 0 && G.S.items[(int)Item.CopperWire] == 0, "4 spare parts, 2 copper wire and some scrap fix it");
                G.S.carFuel = 0; v.Refuel();
                Check(G.S.carFuel >= Vehicle.TankSize - 0.01f && G.Total(Res.Coal) == coal0 - 4, $"4 coal fill the tank ({G.S.carFuel:0})");
                G.player.Teleport(v.transform.position + v.transform.right * 2.5f); Frames(2);
                v.Interact(G.player); Frames(2);
                Check(v.Driving && G.player.driving == v && !Priv<Models.Rig>(G.player, "rig").root.gameObject.activeSelf, "get in: you're in the driver's seat");
                v.MoveTo(new Vector3(0, 0, 40)); Frames(1); // out on the open road
                var start = v.transform.position; float fuel0 = G.S.carFuel;
                float yaw0 = v.transform.eulerAngles.y;
                Check(Mathf.Abs(Mathf.DeltaAngle(yaw0, 0)) < 1f, "it's parked facing up the road");
                v.steer = new Vector2(0, 1); Frames(120); // straight up the road
                float went = (v.transform.position - start).magnitude;
                Check(went > 8f && v.speed > 6f, $"push forward and it drives off ({went:0.0} m in 2 s, {v.speed:0.0} m/s)");
                Check((G.player.transform.position - v.transform.position).magnitude < 0.5f, "you ride along");
                Check(G.S.carFuel < fuel0, "driving uses fuel");
                // ram a wolf
                var wolfR = Enemy.Spawn(EnemyKind.Wolf, v.transform.position + v.Forward * 6f, 0, false); Frames(1);
                float wHp = wolfR.hp;
                for (int k = 0; k < 90 && Enemy.All.Contains(wolfR) && wolfR.hp >= wHp; k++) { v.steer = new Vector2(v.Forward.x, v.Forward.z); Frames(1); }
                Check(!Enemy.All.Contains(wolfR) || wolfR.hp < wHp, "running into a wolf hurts it");
                float yawA = v.transform.eulerAngles.y;
                v.steer = new Vector2(Mathf.Sin((yaw0 + 90) * Mathf.Deg2Rad), Mathf.Cos((yaw0 + 90) * Mathf.Deg2Rad)); Frames(60);
                Check(Mathf.Abs(Mathf.DeltaAngle(v.transform.eulerAngles.y, yaw0 + 90)) < 30f, $"steer toward where you push ({v.transform.eulerAngles.y:0} vs {yaw0 + 90:0})");
                v.steer = Vector2.zero; Frames(60);
                // map travel brings the truck
                var dest = World.BaseCenter + new Vector3(-8, 0, 30);
                G.player.Teleport(dest); Frames(2);
                Check(v.Driving && (v.transform.position - dest).magnitude < 3f, "travel by map while driving and the truck comes too");
                v.steer = null; v.Exit(); Frames(2);
                Check(!v.Driving && G.player.driving == null && (G.player.transform.position - v.transform.position).magnitude > 1.5f && Priv<Models.Rig>(G.player, "rig").root.gameObject.activeSelf, "get out: you step out beside it");
                Check(Mathf.Abs(G.S.carX - v.transform.position.x) < 0.01f && Mathf.Abs(G.S.carZ - v.transform.position.z) < 0.01f, "it stays parked where you left it (saved)");
                G.S.carFixed = fixedWas;
                if (!fixedWas) { G.S.carX = G.S.carZ = 0; v.MoveTo(Vehicle.HomeSpot); G.S.carX = G.S.carZ = 0; }
            }
            // the rail yard's train cars stand on the tracks; dungeon rooms have things on their walls
            var cars = G.world.Root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Train car").ToList();
            Check(cars.Count == 3 && cars.All(t => Mathf.Abs(t.localEulerAngles.y) < 0.1f), $"the train cars stand on the rail yard's tracks ({cars.Count})");
            Check(G.world.Root.GetComponentsInChildren<Transform>(true).Count(t => t.name == "shelf") > 10, "dungeon rooms and vaults have shelves and things along their walls");
        }

        // v0.31: sleep in the tent through the night; cave entrances face the road
        {
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            G.hud.win = HUD.Win.None; Frames(2);
            var tent = Interactable.All.OfType<SleepSpot>().FirstOrDefault();
            Check(tent != null, "the camp tent is a place to sleep");
            if (tent != null)
            {
                G.S.time = 0.5f; Frames(1);
                Check(!tent.Available, "you can only sleep at night");
                G.S.time = 0.9f; Frames(2);
                if (G.raids.Active) typeof(Raids).GetMethod("EndRaid", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(G.raids, null);
                foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
                Frames(2);
                int n0 = G.S.nights;
                Check(tent.Available && tent.Prompt == "Sleep until morning", $"at night the tent says Sleep ({tent.Prompt})");
                tent.Interact(G.player); Frames(120);
                Check(G.S.time > 0.23f && G.S.time < 0.3f && !G.dayNight.IsNight, $"sleeping skips to morning ({G.S.time:0.00})");
                Check(G.S.nights == n0, "without counting an extra night");
                G.S.time = 0.9f; Frames(2);
                var wolfN = Enemy.Spawn(EnemyKind.Wolf, tent.transform.position + new Vector3(6, 0, 0), 0, false); Frames(1);
                float t0 = G.S.time;
                tent.Interact(G.player); Frames(60);
                Check(G.dayNight.IsNight && G.S.time >= t0, "with an animal close by you can't sleep");
                UnityEngine.Object.Destroy(wolfN.gameObject);
                G.S.time = 0.4f; Frames(2);
            }
            // the camp is a rectangle with no fence to start; "Fence the camp" puts one round it
            Check(World.InBase(World.BaseCenter + new Vector3(16.5f, 0, 16.5f)) && !World.InBase(World.BaseCenter + new Vector3(18.5f, 0, 0)), "the camp is a rectangle (its corners count as camp)");
            Check(!Placed.All.Any(pl => pl.Type == 1 || pl.Type == 5) || G.S.decor.Count > 0, "a new camp has no fence round it");
            int canFence = G.world.FenceCamp(1, true);
            Check(canFence >= 20, $"there's room for a fence all round ({canFence} pieces)");
            G.S.stored[(int)Res.Wood] += 500;
            int fenced = G.world.FenceCamp(1, false);
            Check(fenced == canFence && Placed.All.Count(pl => pl.Type == 1) >= fenced, $"Fence the camp builds it in one go ({fenced})");
            Check(G.world.FenceCamp(1, true) == 0, "and then there's nothing left to fence");
            Check(!Obstacles.Blocked(World.BaseCenter + new Vector3(0, 0, World.BaseHalfZ - 4f), World.BaseCenter + new Vector3(0, 0, World.BaseHalfZ + 4f)) && !Obstacles.Blocked(World.BaseCenter - new Vector3(0, 0, World.BaseHalfZ - 4f), World.BaseCenter - new Vector3(0, 0, World.BaseHalfZ + 2f)), "the road out of camp stays open");
            foreach (var pl in Placed.All.Where(pl => pl.Type == 1).ToArray()) pl.Demolish();
            foreach (var d in Interactable.All.OfType<CaveDoor>().Where(d => d.enter && d.area != null && d.gameObject.name.EndsWith(" entrance")))
            {
                var to = d.area.outside - d.transform.position; to.y = 0;
                Check(Vector3.Dot(d.transform.forward, to) > 0, $"{d.area.name}: the entrance opens toward the road, where you stand to go in");
            }
        }

        // v0.26: Last Day on Earth style containers, backpack screen, quick slots and the F food
        {
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            G.hud.win = HUD.Win.None; Frames(2);
            var box = GameObject.Everything.Select(o => o.GetComponent<LootCrate>()).First(c => c != null);
            G.player.Teleport(Obstacles.Resolve(box.transform.position + new Vector3(0, 0, -1.4f), 0.45f)); Frames(3);
            G.S.caches.RemoveAll(k => k.k.StartsWith("crate_"));
            box.Interact(G.player);
            Check(G.hud.win == HUD.Win.Chest, "opening a supply crate opens its window");
            var cid = (string)typeof(HUD).GetField("chestId", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(G.hud);
            var ch = Chests.Fresh(cid);
            Chests.Put(ch, Chests.K(Res.Stone), 20); Chests.Put(ch, Chests.K(Item.Bandage), 2); Chests.Put(ch, Chests.GoldKey, 5);
            G.DepositAll(); G.S.carried[(int)Res.Wood] = G.S.backpackCap - 5;
            int band0 = G.S.items[(int)Item.Bandage], gold0 = G.S.coins;
            Chests.TakeAll(ch);
            Check(G.S.carried[(int)Res.Stone] == 5 && G.S.items[(int)Item.Bandage] == band0 + 2 && G.S.coins == gold0 + 5, "Take all: items and gold always fit, resources only as far as the backpack has room");
            Check(ch.items.Count == 1 && ch.items[0].v == 15 && box.Available, "what didn't fit stays in the crate, and you can come back for it");
            G.hud.win = HUD.Win.None; G.DepositAll();
            box.Interact(G.player);
            Check(G.hud.win == HUD.Win.Chest && Chests.Find(cid).items[0].v == 15, "opening it again shows the leftovers (no refill yet)");
            {   // v0.29: tap the real "Take all" button (the quick bar under the window used to grab the click)
                G.DepositAll(); int stone0 = G.S.carried[(int)Res.Stone];
                var take = GuiFind(G.hud, "Take all");
                Check(take.HasValue, "the chest window has a Take all button");
                if (take.HasValue) GuiClick(G.hud, take.Value.center);
                Check(G.S.carried[(int)Res.Stone] == stone0 + 15 && !Chests.HasLoot(cid), $"tapping Take all takes everything ({G.S.carried[(int)Res.Stone] - stone0} stone)");
                G.S.carried[(int)Res.Stone] -= 15; Chests.Put(Chests.Find(cid) ?? Chests.Fresh(cid), Chests.K(Res.Stone), 15);
                box.Interact(G.player);
                // a full backpack: the button says so (the "backpack full" message used to hide behind the window)
                G.S.carried[(int)Res.Wood] = G.S.backpackCap;
                Check(GuiFind(G.hud, "Take all") == null && GuiFind(G.hud, "Backpack full") != null, "with a full backpack the button says Backpack full");
                G.S.carried[(int)Res.Wood] = 0;
            }
            G.S.carried[(int)Res.Scrap] = 4;
            Chests.PutBack(Chests.Find(cid), Res.Scrap);
            Check(G.S.carried[(int)Res.Scrap] == 0 && Chests.Find(cid).items.Exists(k => k.k == "r:Scrap" && k.v == 4), "you can leave something of yours in it to make room");
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(G.S));
            Check(back.chests.Exists(c => c.id == cid && c.items.Count == 2), "what's left in containers is saved");
            // the screens draw (both backpack tabs and the chest), with things selected
            var onGui3 = typeof(HUD).GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.NonPublic);
            GUI.skin = new GUISkin { label = new GUIStyle(), box = new GUIStyle(), button = new GUIStyle() }; GUIStyle.none = new GUIStyle();
            int errs = errors.Count;
            void Pass() { foreach (var et in new[] { EventType.Layout, EventType.Repaint }) { Event.current = new Event { type = et, mousePosition = new Vector2(-9, -9) }; GUILayout.Reset(); try { onGui3.Invoke(G.hud, null); } catch (TargetInvocationException ex) when (ex.InnerException is ExitGUIException) { } catch (TargetInvocationException ex) { errors["backpack ui: " + ex.InnerException.Message] = 1; } } Event.current = null; }
            Pass();
            G.hud.Open(HUD.Win.Inventory);
            G.S.items[(int)Item.LeatherVest] = 1; G.Equip(Item.LeatherVest); G.S.items[(int)Item.CookedMeat] += 2; G.S.carried[(int)Res.Wood] = 3;
            foreach (var sel in new[] { null, "r:Wood", "i:CookedMeat", "i:LeatherVest", "slot:0", "slot:1", "i:Bat", "i:Arrow" })
            {
                typeof(HUD).GetField("invSel", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G.hud, sel);
                Pass();
            }
            typeof(HUD).GetField("tab", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G.hud, 1); Pass();
            Check(errors.Count == errs, "the backpack screen (you in your armour, the grid, details, quick slots) and the chest window draw without errors");
            G.hud.win = HUD.Win.None; Frames(2);
            // quick slots
            G.S.hotbar.Clear(); G.S.hotbarSeen.Clear();
            G.S.items[(int)Item.Bat] = 1; G.S.items[(int)Item.Bow] = 1;
            Hotbar.Noticed();
            Check(Hotbar.Bar[0] == (int)Item.Bat && Hotbar.Bar[1] == (int)Item.Bow, "your weapons go on the quick slots by themselves");
            Hotbar.Set(-1, Item.Bow); Hotbar.Noticed();
            Check(Hotbar.SlotOf(Item.Bow) < 0, "take one off the bar and it stays off");
            Hotbar.Set(2, Item.Bandage);
            G.S.items[(int)Item.Bandage] = 3; G.player.health = G.player.maxHealth * 0.5f;
            Input.pressed.Add(KeyCode.Alpha3); Frames(1); Input.pressed.Clear(); Frames(1);
            Check(G.S.items[(int)Item.Bandage] == 2, "pressing 3 uses the bandage in slot 3");
            G.player.SelectWeapon(Item.None);
            Input.pressed.Add(KeyCode.Alpha1); Frames(1); Input.pressed.Clear(); Frames(1);
            Check(G.player.Weapon == Item.Bat, "pressing 1 takes out the bat in slot 1");
            // F eats the food you picked; foods stay separate
            foreach (var f in Data.Heals) G.S.items[(int)f] = 0;
            G.S.items[(int)Item.Berries] = 5; G.S.items[(int)Item.CookedMeat] = 1;
            G.S.quickFood = (int)Item.CookedMeat;
            G.player.health = G.player.maxHealth * 0.3f; G.player.UseHeal();
            Check(G.S.items[(int)Item.CookedMeat] == 0 && G.S.items[(int)Item.Berries] == 5, "F eats the food you picked (Cooked Meat), not the first thing in the bag");
            G.player.health = G.player.maxHealth * 0.3f; G.player.UseHeal();
            Check(G.S.items[(int)Item.Berries] == 4, "when that runs out, F falls back to something else (and tells you)");
            G.S.quickFood = -1;
            G.hud.win = HUD.Win.None; Frames(2);
        }

        // v0.25: the CellCog 3D models replace the blocks (sized and placed like the blocks; the blocks' colliders stay)
        {
            GameObject FakeModel(string key, Vector3 size, Vector3 offset)
            {
                var root = new GameObject("fake " + key);
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = offset; part.transform.localScale = size;
                root.SetActive(false);
                Resources.Fake["Models/" + key] = root;
                return root;
            }
            var fakes = new[] { FakeModel("Wolf", new Vector3(1, 3, 2), new Vector3(5, 1.5f, 0)), FakeModel("BaseballBat", new Vector3(0.2f, 2f, 0.2f), new Vector3(0, 1, 0)), FakeModel("OakTree", new Vector3(4, 10, 4), Vector3.zero) };
            typeof(NewArt).GetField("cache", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null).GetType().GetMethod("Clear").Invoke(typeof(NewArt).GetField("cache", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null), null);
            Settings.NewModels = true;
            var wolfTex = new Texture2D(4, 4); Resources.Fake["Models/Textures/Wolf"] = wolfTex; // v0.29: each model's colour
            var paintCache = typeof(NewArt).GetField("paint", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            paintCache.GetType().GetMethod("Clear").Invoke(paintCache, null);
            var wolf = Enemy.Spawn(EnemyKind.Wolf, World.BaseCenter + new Vector3(30, 0, 30), 0, false); Frames(1);
            var model = wolf.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "model Wolf");
            Check(model != null && model.GetComponentsInChildren<Renderer>().All(r => r.sharedMaterial != null && r.sharedMaterial.mainTexture == wolfTex), "the model is painted with its own texture (they came out white before)");
            var palTex = new Texture2D(4, 4); Resources.Fake["Models/Textures/Palette"] = palTex; // v0.39: low-poly models share the palette
            var batMat = NewArt.Paint("BaseballBat", null);
            Check(batMat != null && batMat.mainTexture == palTex && batMat != NewArt.Paint("Wolf", null), "a low-poly model with no texture of its own is painted with the shared palette");
            var blocks = Priv<Models.Rig>(wolf, "rig").root.GetComponentsInChildren<Renderer>(true).Where(r => model == null || !r.transform.IsChildOf(model)).ToList();
            Check(model != null && blocks.Count > 3 && blocks.All(r => !r.enabled), $"a wolf gets its 3D model and the blocks are hidden ({blocks.Count} blocks)");
            if (model != null)
            {
                if (model.parent.GetComponent<Puppet>() != null) { model.parent.localPosition = Vector3.zero; model.parent.localRotation = Quaternion.identity; model.parent.localScale = Vector3.one; } // measure it standing still, not mid-breath
                var ob = NewArt.LocalBounds(Priv<Models.Rig>(wolf, "rig").root, blocks);
                var mb = NewArt.LocalBounds(Priv<Models.Rig>(wolf, "rig").root, model.GetComponentsInChildren<Renderer>().ToList());
                Check(Mathf.Abs(mb.size.y - ob.size.y) < 0.02f && Mathf.Abs(mb.min.y - ob.min.y) < 0.02f && Mathf.Abs(mb.center.x - ob.center.x) < 0.02f && Mathf.Abs(mb.center.z - ob.center.z) < 0.02f,
                    $"same height and spot as the blocks (model {mb.size.y:0.00} tall at {mb.center}, blocks {ob.size.y:0.00} at {ob.center})");
                var wrig = Priv<Models.Rig>(wolf, "rig");
                var pup = model.parent.GetComponent<Puppet>();
                Check(pup != null && pup.follow == wrig.body && model.parent.parent == wrig.root, "and it hangs off a puppet node that follows the body (v0.31)");
                var ls = model.lossyScale;
                Check(Mathf.Abs(ls.x - ls.y) < 0.01f * ls.y && Mathf.Abs(ls.z - ls.y) < 0.01f * ls.y, $"the model keeps its own shape, not squashed by the body cube's scale ({ls})");
                if (pup != null)
                {
                    // v0.31: wind up (rear back, glow), then lunge into the bite, then settle
                    wolf.enabled = false; // v0.33: hold its own AI still, so a bite of its own can't land in the middle of these checks
                    pup.Attack(Puppet.Move.Bite, 0.4f); Frames(18);
                    var wind = pup.transform.localRotation.eulerAngles.x; float windX = wind > 180 ? wind - 360 : wind;
                    var rends = model.GetComponentsInChildren<Renderer>();
                    Check(pup.Winding && windX < -4f && pup.transform.localPosition.z < 0f && rends.All(r => r.block != null), $"a wind-up rears back and glows before the bite (pitch {windX:0.0}, z {pup.transform.localPosition.z:0.00})");
                    Frames(9);
                    Check(!pup.Winding && pup.transform.localPosition.z > 0.05f, $"then it lunges forward into the bite (z {pup.transform.localPosition.z:0.00})");
                    Frames(120);
                    Check(pup.transform.localPosition.magnitude < 0.03f && rends.All(r => r.block == null), $"and settles back, glow gone ({pup.transform.localPosition})");
                    pup.Hit(wolf.transform.position + wrig.root.forward * 3f); Frames(4);
                    var hx = pup.transform.localRotation.eulerAngles.x; float hitX = hx > 180 ? hx - 360 : hx;
                    Check(hitX < -2f && rends.All(r => r.block != null), $"struck from the front, it flinches back and flashes (pitch {hitX:0.0})");
                    Frames(60);
                    wolf.enabled = true;
                    // a real attack: the wind-up shows on the model, and the blow leaves a slash where it lands
                    var pp0 = G.player.transform.position;
                    wolf.raid = true; wolf.transform.position = pp0 + new Vector3(1.6f, 0, 0);
                    bool wound = false, slash = false;
                    for (int i = 0; i < 90 && !(wound && slash); i++)
                    {
                        Frames(1);
                        if (pup.Winding) wound = true;
                        if (G.world.Root.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Slash")) slash = true;
                    }
                    Check(wound && slash, $"an enemy's attack winds up on the model first, then a slash shows where it hits (wind-up {wound}, slash {slash})");
                    wolf.raid = false;
                }
            }
            UnityEngine.Object.Destroy(wolf.gameObject);
            var tn = Art.Node("test tree", G.world.Root, World.BaseCenter + new Vector3(40, 0, 40));
            Models.RoundTree(tn);
            var tm = tn.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "model OakTree");
            var cols = tn.GetComponentsInChildren<Collider>(true).Where(c => tm == null || !c.transform.IsChildOf(tm)).ToList();
            Check(!tn.GetComponentsInChildren<Transform>(true).Any(t => t.name == "model OakTree") && cols.Count > 0 && cols.All(c => c.enabled), "oak trees keep their blocks and colliders (v0.31 playtest: the model was blobby)");
            UnityEngine.Object.Destroy(tn.gameObject);
            var hand = Art.Node("test hand", G.world.Root, new Vector3(0, 1, 0));
            int bt = G.S.batTier; G.S.batTier = 0;
            var bat = Models.Held(hand, Item.Bat, false, false, 0);
            var bm = bat.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "model BaseballBat");
            var bb = NewArt.LocalBounds(bat.transform, bat.GetComponentsInChildren<Renderer>(true).Where(r => bm == null || !r.transform.IsChildOf(bm)).ToList());
            var mbb = bm == null ? new Bounds() : NewArt.LocalBounds(bat.transform, bm.GetComponentsInChildren<Renderer>().ToList());
            Check(bm != null && mbb.size.z > mbb.size.y && Mathf.Abs(mbb.size.z - bb.size.z) < 0.05f, $"a held bat lies along the arm like the blocky one ({mbb.size} vs {bb.size})");
            G.S.batTier = bt;
            UnityEngine.Object.Destroy(hand.gameObject);
            // a turned model (the research hut is 9 degrees off square) is straightened before it's sized, so it isn't skewed
            // (v0.39: the low-poly models are built square, so only CellCog ones like this are still in the table)
            var fakeW = FakeModel("ResearchHut", new Vector3(1, 2, 0.6f), Vector3.zero);
            var wn = Art.Node("test wardrobe", G.world.Root, World.BaseCenter + new Vector3(44, 0, 44));
            Art.P(PrimitiveType.Cube, wn, new Vector3(0, 1, 0), new Vector3(1.2f, 2f, 0.6f), new Color(.5f, .5f, .5f));
            var wm = NewArt.Apply(wn, "ResearchHut", NewArt.Fit.Stretch);
            var mesh = wm == null ? null : wm.Find("mesh");
            Check(mesh != null && Mathf.Abs(Mathf.DeltaAngle(mesh.localEulerAngles.y, 9f)) < 0.1f, $"a turned model is turned square first ({(mesh != null ? mesh.localEulerAngles.y : -1):0.00} deg)");
            UnityEngine.Object.Destroy(wn.gameObject); UnityEngine.Object.Destroy(fakeW);
            // v0.31 playtest fixes
            {
                var fb = FakeModel("Bed", new Vector3(1.1f, 0.9f, 2.1f), new Vector3(0, 0.45f, 0)); // v0.39: the low-poly bed is built along z, headboard at +z
                var bn = Art.Node("test bed", G.world.Root, World.BaseCenter + new Vector3(44, 0, 40));
                Houses.Bed(bn, new Color(0.3f, 0.4f, 0.8f));
                var bedM = bn.Find("model Bed")?.Find("mesh");
                Check(bedM != null && Mathf.Abs(Mathf.DeltaAngle(bedM.localEulerAngles.y, 0f)) < 0.5f, "the bed model needs no turn: its headboard is where the blocky bed's is (v0.39)");
                UnityEngine.Object.Destroy(bn.gameObject); UnityEngine.Object.Destroy(fb);
                var fs = FakeModel("ShopShelf", new Vector3(1.55f, 1.6f, 0.7f), new Vector3(0, 0.8f, 0));
                var sn = Art.Node("test shelf", G.world.Root, World.BaseCenter + new Vector3(44, 0, 36));
                Art.P(PrimitiveType.Cube, sn, new Vector3(0, 0.8f, 0), new Vector3(3.45f, 1.6f, 0.62f), new Color(.5f, .5f, .5f));
                var sm = NewArt.Apply(sn, "ShopShelf", NewArt.Fit.Stretch);
                int copies = sm == null ? 0 : sm.GetComponentsInChildren<Renderer>().Length;
                Check(copies == 2, $"a long shop shelf is two shelf models side by side, not one stretched ({copies})");
                UnityEngine.Object.Destroy(sn.gameObject); UnityEngine.Object.Destroy(fs);
                var fp = FakeModel("PowerPole", Vector3.one, Vector3.zero);
                Check(!NewArt.Has("PowerPole") && !NewArt.Has("OakTree"), "power poles and oak trees keep their blocks (playtest)");
                UnityEngine.Object.Destroy(fp);
                var mats = new HashSet<Material>();
                var pn = Art.Node("test paint", G.world.Root, World.BaseCenter + new Vector3(44, 0, 32));
                Art.P(PrimitiveType.Cube, pn, new Vector3(0, 0.5f, 0), Vector3.one, new Color(.5f, .5f, .5f));
                var pm = NewArt.Apply(pn, "Wolf");
                if (pm != null) foreach (var r in pm.GetComponentsInChildren<Renderer>()) mats.Add(r.sharedMaterial);
                UnityEngine.Object.Destroy(pn.gameObject);
                Check(mats.Count > 0, "(a painted model to look at)");
                Check(mats.All(m => m != null && m.shader != null && m.shader.name == "SurvivalCraft/Model"), "models use the matte two-sided shader");
                var fade = mats.Count > 0 ? Art.FadeMat(mats.First()) : null;
                Check(fade != null && fade.shader.name == "SurvivalCraft/ModelFade" && fade.mainTexture == wolfTex, "and fade with its see-through twin, keeping the texture");
            }
            LimbChecks(G); // v0.44 (Tests/Program.cs, below)
            Settings.NewModels = false;
            var wolf2 = Enemy.Spawn(EnemyKind.Wolf, World.BaseCenter + new Vector3(30, 0, 30), 0, false); Frames(1);
            Check(wolf2.GetComponentsInChildren<Transform>(true).All(t => !t.name.StartsWith("model")) && Priv<Models.Rig>(wolf2, "rig").root.GetComponentsInChildren<Renderer>(true).All(r => r.enabled), "with 3D models off in Settings you get the blocks");
            UnityEngine.Object.Destroy(wolf2.gameObject);
            Settings.NewModels = true;
            Resources.Fake.Clear(); foreach (var f in fakes) UnityEngine.Object.Destroy(f);
            typeof(NewArt).GetField("cache", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null).GetType().GetMethod("Clear").Invoke(typeof(NewArt).GetField("cache", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null), null);
            Frames(2);
        }

        // v0.26: walk-in houses: the CellCog model is the outside, walking in through the door shows the room
        {
            var fakes = new List<GameObject>();
            void Fake(string key, Vector3 size)
            {
                var root = new GameObject("fake " + key);
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = new Vector3(0, size.y / 2, 0); part.transform.localScale = size;
                root.SetActive(false);
                Resources.Fake["Models/" + key] = root; fakes.Add(root);
            }
            Fake("HouseRebuilt", new Vector3(4.08f, 4.0f, 3.58f)); Fake("HouseUpgraded", new Vector3(5.28f, 4.5f, 4.74f));
            var cache = typeof(NewArt).GetField("cache", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            cache.GetType().GetMethod("Clear").Invoke(cache, null);
            Settings.NewModels = true;
            var hsp = Art.Node("test camp house", G.world.Root, World.BaseCenter + new Vector3(-40, 0, 40));
            hsp.localEulerAngles = new Vector3(0, -90, 0);
            Houses.CampHouse(hsp, Art.Hex("#C0504D"), "test_house");
            var walk = hsp.GetComponentInChildren<WalkIn>(true);
            var s = walk.shell;
            bool upgraded = false;
            // v0.36 playtest: the camp houses are back to the old block look - even with the models there, none is used
            var ex = NewArt.Outside(walk, s, null, ("HouseUpgraded", () => upgraded), ("HouseRebuilt", null));
            Frames(2);
            var holds = s.root.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("model House")).ToList();
            Check(holds.Count == 0 && s.up.GetComponentsInChildren<Renderer>(true).All(r => r.enabled), $"a camp house keeps its old block look outside ({holds.Count} models)");
            var pp = G.player.transform.position;
            G.player.Teleport(s.root.TransformPoint(new Vector3(0, 0, 0.3f))); Frames(40);
            Check(walk.PlayerInside && walk.fader.Alpha < 0.5f, $"step inside: the roof goes see-through (alpha {walk.fader.Alpha:0.00})");
            Check(s.yard.childCount > 10, "and it has a yard outside (path stones, rain barrel, log pile, flowers, washing line)");
            G.player.Teleport(pp); Frames(2);
            UnityEngine.Object.Destroy(hsp.gameObject);
            Resources.Fake.Clear(); foreach (var f in fakes) UnityEngine.Object.Destroy(f);
            cache.GetType().GetMethod("Clear").Invoke(cache, null);
            Frames(2);
        }

        // v0.24: a brand-new save loads back exactly as it was (it used to get "upgraded" like an ancient save)
        {
            var fresh = SaveData.Fresh();
            fresh.quest = QuestManager.HeartStep + 2; fresh.batTier = 3;
            var back = SaveSystem.Import(SaveSystem.Export(fresh));
            Check(back != null && back.quest == fresh.quest && back.batTier == 3, $"a new game's save reloads unchanged (quest {back?.quest} vs {fresh.quest}, bat {back?.batTier})");
            var old = new SaveData { quest = QuestManager.HeartStep + 2, batTier = 3 };
            var up = SaveSystem.Import(SaveSystem.Export(old));
            Check(up.quest == old.quest + QuestManager.CoastSteps && up.batTier == 4, "a really old save still gets upgraded");
            // v0.33 (found by chaos): a new save past step 14 with a level-1 workbench got a free Lv 2 on every load
            var wb = SaveData.Fresh(); wb.quest = 15; wb.built.Add("workbench");
            var wb2 = SaveSystem.Import(SaveSystem.Export(wb));
            Check(wb2.Get(wb2.levels, "workbench") == 0 && wb2.hotbar.Count == Hotbar.Slots && wb.hotbar.Count == Hotbar.Slots,
                "a new save keeps its workbench level and its 5 quick slots when it's reloaded");
            var oldWb = new SaveData { quest = 15 }; oldWb.built = new List<string> { "workbench" };
            var ow = SaveSystem.Import(SaveSystem.Export(oldWb));
            Check(ow.Get(ow.levels, "workbench") == 2, "an old save from before workbench levels still gets Lv 2");
        }

        // v0.23: playtest fixes (trader fall, sprint, hand gathering)
        {
            foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
            Frames(2);
            Check(Player.SprintMult <= 1.4f && Player.SprintMult >= 1.25f, $"sprinting is a bit slower ({Player.SprintMult}x)");
            var gs = typeof(Player).GetMethod("GatherSpeed", BindingFlags.Instance | BindingFlags.NonPublic);
            int ax = G.S.items[(int)Item.StoneAxe], ax2 = G.S.items[(int)Item.MetalAxe], pk = G.S.items[(int)Item.StonePickaxe], pk2 = G.S.items[(int)Item.MetalPickaxe];
            int ax3 = G.S.items[(int)Item.IronAxe], pk3 = G.S.items[(int)Item.IronPickaxe];
            G.S.items[(int)Item.StoneAxe] = G.S.items[(int)Item.MetalAxe] = G.S.items[(int)Item.StonePickaxe] = G.S.items[(int)Item.MetalPickaxe] = G.S.items[(int)Item.IronAxe] = G.S.items[(int)Item.IronPickaxe] = 0;
            float Speed(System.Func<ResourceNode, bool> f) { var n = ResourceNode.All.First(f); return (float)gs.Invoke(G.player, new object[] { n }) / (1f + 0.04f * (G.Level(n.res) - 1)) / (G.S.buffGather > 0 ? 1.3f : 1f); }
            float wood = Speed(n => n.res == Res.Wood && !n.berries), stone = Speed(n => n.res == Res.Stone), fiber = Speed(n => n.res == Res.Fiber), berry = Speed(n => n.berries);
            Check(G.AxeTier == 0 && G.PickTier == 0, "bare hands");
            Check(wood >= 0.8f && wood < 0.9f && stone >= 0.63f && stone < 0.7f, $"wood and stone by hand are a tiny bit faster ({wood:0.00}, {stone:0.00} hits/s)");
            Check(fiber >= 1.35f && berry >= 1.55f, $"fiber and berries by hand are a good bit faster ({fiber:0.00}, {berry:0.00})");
            G.S.items[(int)Item.StoneAxe] = 1;
            Check(Speed(n => n.res == Res.Wood && !n.berries) > wood * 1.4f, "an axe is still clearly better than fists");
            G.S.items[(int)Item.StoneAxe] = ax; G.S.items[(int)Item.MetalAxe] = ax2; G.S.items[(int)Item.StonePickaxe] = pk; G.S.items[(int)Item.MetalPickaxe] = pk2; G.S.items[(int)Item.IronAxe] = ax3; G.S.items[(int)Item.IronPickaxe] = pk3;
            // the caravan spot has solid ground under it now
            var ground = GameObject.Everything.FirstOrDefault(o => o.name == "Ground behind camp");
            Check(ground != null && ground.GetComponent<Collider>() != null, "the ground behind camp (where the caravan parks) is solid");
            // and if you ever do slip through, you pop back up
            var stood = new Vector3(4.2f, 0, -3.2f);
            G.player.Teleport(stood); Frames(5);
            G.player.transform.position = stood + new Vector3(1.5f, -12f, 0); Frames(2);
            Check(G.player.transform.position.y > -1f && Vector3.Distance(G.player.transform.position, stood) < 1f, "falling through the ground puts you back where you were standing");
            G.player.Teleport(World.BaseCenter + new Vector3(0, 0, 6)); Frames(5);
        }

        // snapshots for the 3D preview (real generated world, fade state from the simulation)
        foreach (var e in Enemy.All.ToArray()) UnityEngine.Object.Destroy(e.gameObject);
        G.S.time = 0.4f;
        foreach (var id in new[] { "workbench", "house1", "house2", "radio", "gunsmith", "workshop" }) if (!G.S.built.Contains(id)) G.S.built.Add(id);
        G.S.Set(G.S.levels, "workbench", 3);
        G.world.RefreshBuilding("workbench");
        foreach (var rb in G.world.Root.GetComponentsInChildren<RuinBuilding>(true)) rb.Refresh();
        void Snap(string name, Vector3 at)
        {
            G.player.Teleport(at);
            Frames(90);
            if (dumpDir != null) DumpNear(G.world.Root, G.player.transform, at, 34f, System.IO.Path.Combine(dumpDir, name + ".json"));
        }
        Snap("w_camp", G.world.Spot("house1") + new Vector3(0.3f, 0, 0.2f));
        Snap("w_camp2", new Vector3(-7, 0, 13));
        Snap("w_ring", World.BaseCenter + new Vector3(0, 0, -1));
        var m4 = WalkIn.All.First(w => w.id == "maple4");
        Snap("w_suburb", m4.transform.position + m4.transform.TransformDirection(new Vector3(1.5f, 0, 0.5f)));
        var st = WalkIn.All.First(w => w.id == "store");
        Snap("w_city", st.transform.position + st.transform.TransformDirection(new Vector3(0.5f, 0, -0.6f)));
        var hut = WalkIn.All.First(w => w.id == "hut");
        Snap("w_frozen", hut.transform.position);

        if (dumpDir != null)
        {
            // every weapon tier lined up, for a look in the 3D preview
            var shelf = Art.Node("WeaponShelf", G.world.Root, new Vector3(300, 0, 30));
            Art.P(PrimitiveType.Cube, shelf, new Vector3(0, -0.05f, 0.4f), new Vector3(6f, 0.1f, 3.2f), Art.Hex("#cdb99a"));
            for (int t = 0; t < 9; t++)
            {
                G.S.batTier = t;
                var h = Art.Node("bat" + t, shelf, new Vector3(-2.6f + t * 0.65f, 0.05f, 1.2f));
                h.localEulerAngles = new Vector3(-90, 0, 0);
                Models.Held(h, Item.Bat, false, false, 0);
            }
            for (int t = 0; t < 4; t++)
            {
                G.S.bowTier = t;
                var h = Art.Node("bow" + t, shelf, new Vector3(-2.1f + t * 1.4f, 0.65f, -0.3f));
                h.localEulerAngles = new Vector3(0, 90, 0);
                Models.Held(h, Item.Bow, false, false, 0);
            }
            G.player.Teleport(new Vector3(300, 0, 22));
            DumpNear(G.world.Root, G.player.transform, new Vector3(300, 0, 30), 6f, System.IO.Path.Combine(dumpDir, "w_weapons.json"));
            // the junkyard and a rebuilt travel tower
            var jy = ExploreSite.All.First(x => x.id == "junkyard");
            G.player.Teleport(jy.transform.position + new Vector3(0, 0, -7)); Frames(5);
            DumpNear(G.world.Root, G.player.transform, jy.transform.position, 14f, System.IO.Path.Combine(dumpDir, "w_site.json"));
            var qy = ExploreSite.All.First(x => x.id == "quarry");
            G.player.Teleport(qy.transform.position + new Vector3(0, 0, -7)); Frames(5);
            DumpNear(G.world.Root, G.player.transform, qy.transform.position, 14f, System.IO.Path.Combine(dumpDir, "w_quarry.json"));
            var tw1 = TravelTower.InZone(1);
            if (!tw1.IsBuilt) { G.S.built.Add(tw1.Id); tw1.Refresh(); }
            G.player.Teleport(tw1.Arrive); Frames(5);
            DumpNear(G.world.Root, G.player.transform, tw1.transform.position, 10f, System.IO.Path.Combine(dumpDir, "w_tower.json"));
            foreach (var (aid, nm) in new[] { ("oldmine", "w_cave"), ("orchard", "w_side"), ("crystalmine", "w_cave2"), ("railyard", "w_side2"), ("exp_farmhouse", "w_exp"), ("exp_checkpoint", "w_exp2"), ("exp_mall", "w_exp3"), ("coast", "w_coast"), ("dun_lighthouse_0", "w_dun"), ("dun_mall_0", "w_dun2") })
            {
                var ar = World.Areas.First(x => x.id == aid);
                var c = ar.Center;
                bool dark = ar.cave && !ar.lit;
                G.player.Teleport(dark ? ar.inside : c); Frames(5);
                DumpNear(G.world.Root, G.player.transform, dark ? ar.inside + new Vector3(0, 0, 8) : c, 30f, System.IO.Path.Combine(dumpDir, nm + ".json"));
            }
            G.player.Teleport(new Vector3(0, 0, 60)); Frames(5);
            DumpNear(G.world.Root, G.player.transform, new Vector3(0, 0, 60), 70f, System.IO.Path.Combine(dumpDir, "w_edge.json"));
        }

        if (dumpDir != null) RecordUi(G, dumpDir);
        GuiPass(G);

        Console.WriteLine($"\nsimulated {Time.frameCount} frames, {Enemy.All.Count} enemies alive");
        if (errors.Count == 0) Console.WriteLine("no runtime exceptions");
        { var miss = MissingAssets().Where(m => !m.StartsWith("SurvivalCraft/")).ToList(); Console.WriteLine($"assets asked for: {Resources.Asked.Count}, without a file: {miss.Count} {string.Join(" ", miss)}"); }
        foreach (var kv in errors.OrderByDescending(k => k.Value).Take(25)) Console.WriteLine($"  x{kv.Value}  {kv.Key}");
        Console.WriteLine($"{passes} passed, {fails} failed");
        return fails == 0 && errors.Count == 0 ? 0 : 1;
    }


    static string Path(Transform t, Transform root)
    {
        var parts = new List<string>();
        for (var x = t; x != null && x != root; x = x.parent) parts.Add(x.name);
        parts.Reverse();
        return string.Join("/", parts);
    }

    static void DumpNear(Transform root, Transform player, Vector3 at, float radius, string file)
    {
        var sb = new StringBuilder("{\"at\":[" + F(at.x) + "," + F(at.z) + "],\"objs\":[");
        bool first = true;
        var all = root.GetComponentsInChildren<Renderer>(false).Concat(player.GetComponentsInChildren<Renderer>(false));
        foreach (var r in all)
        {
            var m = r.transform.localToWorldMatrix.m;
            var d = new Vector3(m[3], 0, m[11]) - at;
            bool big = r.transform.lossyScale.x > 20 || r.transform.lossyScale.z > 20;
            if (!big && d.magnitude > radius) continue;
            var mat = r.sharedMaterial;
            float a = mat.renderQueue == 3000 ? mat.color.a : 1f;
            if (!first) sb.Append(",");
            first = false;
            sb.Append("{\"p\":\"").Append(r.gameObject.primitive).Append("\",\"a\":").Append(F(a)).Append(",\"e\":").Append(mat.keywords.Contains("_EMISSION") ? 1 : 0)
              .Append(",\"c\":[").Append(F(mat.color.r)).Append(",").Append(F(mat.color.g)).Append(",").Append(F(mat.color.b))
              .Append("],\"m\":[").Append(string.Join(",", m.Select(F))).Append("]}");
        }
        sb.Append("]}");
        File.WriteAllText(file, sb.ToString());
        Console.WriteLine("dumped " + file);
    }
    static string F(float v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    // every renderer: primitive, world matrix, colour, and whether it belongs to a fading group
    static void Dump(Transform scene, string file)
    {
        var sb = new StringBuilder("[");
        bool first = true;
        foreach (var r in scene.GetComponentsInChildren<Renderer>(false))
        {
            var m = r.transform.localToWorldMatrix.m;
            var c = r.sharedMaterial.color;
            string grp = "solid";
            for (var t = r.transform; t != null; t = t.parent)
                if ((t.name == "up" || t.name == "roof") && t.parent != null && t.parent.GetComponent<WalkIn>() != null) { grp = "fade"; break; }
            float glow = r.sharedMaterial.keywords.Contains("_EMISSION") ? 1 : 0;
            if (!first) sb.Append(",");
            first = false;
            sb.Append("{\"p\":\"").Append(r.gameObject.primitive).Append("\",\"g\":\"").Append(grp).Append("\",\"e\":").Append(glow.ToString(CultureInfo.InvariantCulture))
              .Append(",\"c\":[").Append(string.Join(",", new[] { c.r, c.g, c.b }.Select(v => v.ToString("0.###", CultureInfo.InvariantCulture))))
              .Append("],\"m\":[").Append(string.Join(",", m.Select(v => v.ToString("0.####", CultureInfo.InvariantCulture)))).Append("]}");
        }
        sb.Append("]");
        File.WriteAllText(file, sb.ToString());
        Console.WriteLine("scene dumped: " + file);
    }
}
