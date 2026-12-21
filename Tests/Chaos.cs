using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// dotnet run -- chaos [seed] [steps]
// Plays the real game at random like a very confused player: clicks random buttons in every menu,
// presses keys, walks, gathers, fights, uses whatever is nearby, travels, dies, skips time, unlocks zones.
// After every step it checks the game is still sane. Any problem is printed with the last steps that led to it.
public static partial class Program
{
    static string Diff(string a, string b)
    {
        int i = 0; while (i < a.Length && i < b.Length && a[i] == b[i]) i++;
        int k = a.LastIndexOf('"', Math.Max(0, Math.Min(i, a.Length - 1)));
        k = Math.Max(0, a.LastIndexOf('"', Math.Max(0, k - 1)));
        return $"...{a.Substring(k, Math.Min(60, a.Length - k))} vs ...{b.Substring(k, Math.Min(60, b.Length - k))}";
    }

    static int Chaos(int seed, int steps)
    {
        var rng = new System.Random(seed);
        GUILayout.Strict = true;
        bool story = Environment.GetEnvironmentVariable("CHAOS_STORY") != "0";
        var gmGo = new GameObject("Game");
        GameObject.RunLifecycle = true;
        gmGo.AddComponent<GameManager>();
        var G = GameManager.I;
        G.SetFlag("intro"); G.SetFlag("customized");
        typeof(GameManager).GetField("newGame", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G, false);
        G.S.loginClaimed = true;
        Frames(10);
        GUI.skin = new GUISkin { label = new GUIStyle(), box = new GUIStyle(), button = new GUIStyle() };
        GUIStyle.none = new GUIStyle();
        var hud = G.hud;
        var uiRects = Priv<List<Rect>>(hud, "uiRects");
        var sField = typeof(HUD).GetField("s", BindingFlags.Instance | BindingFlags.NonPublic);
        var onGui = typeof(HUD).GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.NonPublic);
        var mobGui = G.mobile.GetType().GetMethod("OnGUI", BindingFlags.Instance | BindingFlags.NonPublic);

        var log = new List<string>();
        string State()
        {
            var pl = G.player;
            return $"dead {pl.dead} deadTimer {Priv<float>(pl, "deadTimer"):0.0} enabled {pl.enabled} active {pl.gameObject.activeInHierarchy} inArena {G.InArena} arenaRunning {G.arena.Running} " +
                   $"cutscene {G.cutscene.Playing} win {hud.win} modal {hud.Modal} fade {Priv<int>(hud, "fadeDir")} area {World.AreaAt(pl.transform.position)?.id ?? "-"} heartFlag {G.HasFlag("boss_Heart")}";
        }
        var problems = new Dictionary<string, string>(); // problem -> steps that led to it
        var seen = new HashSet<string>();
        void Problem(string what)
        {
            var key = System.Text.RegularExpressions.Regex.Replace(what, @"-?\d+(\.\d+)?", "#");
            if (seen.Add(key)) problems[what] = string.Join("\n      ", log.Skip(Math.Max(0, log.Count - 25))) + "\n      state: " + State();
        }

        void Gui(EventType t, Vector2 m)
        {
            Event.current = new Event { type = t, mousePosition = m };
            foreach (var (o, mi) in new[] { ((object)hud, onGui), (G.mobile, mobGui) })
            {
                if (mi == null || (o == (object)G.mobile && !GameInput.UsingTouch)) continue;
                GUILayout.Reset(); GUILayout.BeginPass(o);
                try { mi.Invoke(o, null); }
                catch (TargetInvocationException e) when (e.InnerException is ExitGUIException) { }
                catch (TargetInvocationException e)
                {
                    var ex = e.InnerException;
                    var where = ex.StackTrace?.Split('\n').Where(l => l.Contains("/Assets/Scripts/")).Take(2).Select(l => l.Trim().Replace("/home/claude/gathering-game/", "")) ?? new string[0];
                    string key = $"{o.GetType().Name}.OnGUI({t}) in {hud.win}: {ex.GetType().Name}: {ex.Message} @ {string.Join(" <- ", where)}";
                    errors[key] = errors.TryGetValue(key, out var n) ? n + 1 : 1;
                }
            }
            Event.current = null;
        }
        void Draw() { Gui(EventType.Layout, new Vector2(-50, -50)); Gui(EventType.Repaint, new Vector2(-50, -50)); }
        string Click()
        {
            Draw();
            if (uiRects.Count == 0) return "nothing to click";
            var r = uiRects[rng.Next(uiRects.Count)];
            float s = (float)sField.GetValue(hud);
            var c = new Vector2((r.x + r.width * (0.2f + 0.6f * (float)rng.NextDouble())) / s, (r.y + r.height * (0.2f + 0.6f * (float)rng.NextDouble())) / s);
            string before = hud.win.ToString();
            Gui(EventType.Layout, c); Gui(EventType.MouseDown, c); Gui(EventType.Layout, c); Gui(EventType.MouseUp, c); Gui(EventType.Layout, c); Gui(EventType.Repaint, c);
            Frames(2);
            return $"click ({c.x:0},{c.y:0}) in {before} -> {hud.win}";
        }
        void Key(KeyCode k) { Input.pressed.Add(k); Frames(1); Input.pressed.Clear(); Draw(); }

        KeyCode[] keys = { KeyCode.E, KeyCode.Tab, KeyCode.M, KeyCode.B, KeyCode.J, KeyCode.Escape, KeyCode.Q, KeyCode.R, KeyCode.F, KeyCode.G, KeyCode.H, KeyCode.I, KeyCode.T, KeyCode.X,
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Return, KeyCode.Space, KeyCode.Backspace };
        HUD.Win[] wins = { HUD.Win.Inventory, HUD.Win.Map, HUD.Win.Build, HUD.Win.Pause, HUD.Win.Journal, HUD.Win.Tasks, HUD.Win.Settings, HUD.Win.Collection, HUD.Win.Feedback };
        string[] buildings = { "stash", "workbench", "campfire", "workshop", "gunsmith", "forge", "lab", "radio", "scout", "house1", "farm", "tanning", "well", "generator" };
        var kinds = Enum.GetValues(typeof(EnemyKind)).Cast<EnemyKind>().ToArray();

        int startObjects = GameObject.Everything.Count, peakObjects = startObjects;
        float deadSince = -1, sceneSince = -1, stillSince = -1; Vector3 lastPos = G.player.transform.position;
        int errs0 = 0, baseEnemies = Enemy.All.Count, reboots = 0;
        for (int step = 0; step < steps; step++)
        {
            // switching save slots / loading / New Game+ reboots the whole game: follow it
            if (GameManager.I != null && GameManager.I != G)
            {
                G = GameManager.I; hud = G.hud; uiRects = Priv<List<Rect>>(hud, "uiRects");
                log.Add($"#{step} (the game rebooted: slot {SaveSystem.Slot})"); reboots++;
                Frames(30); deadSince = sceneSince = -1;
            }
            if (GameManager.I == null) { Frames(5); if (GameManager.I == null) { Problem("the game didn't come back after a reboot"); break; } continue; }
            string what;
            int a = rng.Next(100);
            try
            {
                if (G.cutscene.Playing && a < 50) { Key(KeyCode.Space); Click(); Frames(30); what = "skip through cutscene"; }
                else if (hud.win != HUD.Win.None && a < 45) what = Click();
                else if (a < 52) { var w = wins[rng.Next(wins.Length)]; hud.Open(w); Draw(); what = "open " + w; }
                else if (a < 56) { var b = buildings[rng.Next(buildings.Length)]; hud.OpenBuilding(b); Draw(); what = "open building " + b; }
                else if (a < 64) { var k = keys[rng.Next(keys.Length)]; Key(k); what = "key " + k; }
                else if (a < 74)
                {
                    if (rng.Next(10) < 7) hud.win = HUD.Win.None;
                    float ang = (float)rng.NextDouble() * Mathf.PI * 2;
                    GameInput.touchMove = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    bool sprint = rng.Next(3) == 0; if (sprint) Input.held.Add(KeyCode.LeftShift);
                    bool act = rng.Next(2) == 0; if (act) { if (rng.Next(2) == 0) GameInput.touchGather = true; else GameInput.touchAttack = true; }
                    int n = 20 + rng.Next(120);
                    for (int f = 0; f < n; f += 10) { Frames(10); Draw(); }
                    GameInput.touchMove = Vector2.zero; GameInput.touchGather = GameInput.touchAttack = false; Input.held.Clear();
                    what = $"walk {n} frames{(sprint ? " sprinting" : "")}{(act ? " gathering/attacking" : "")}";
                }
                else if (a < 82)
                {
                    // go use something: a random interactable that's switched on
                    var all = Interactable.All.Where(i => i != null && i.enabled && i.gameObject.activeInHierarchy).ToList();
                    if (all.Count == 0) { what = "nothing to use"; }
                    else
                    {
                        var it = all[rng.Next(all.Count)];
                        var p = it.transform.position;
                        // stand somewhere you could walk to: same area, a clear line to it, not inside anything
                        var itArea = World.AreaAt(p);
                        Vector3? spot = null;
                        int a0 = rng.Next(8);
                        for (int k = 0; k < 8 && spot == null; k++)
                        {
                            float ang = (a0 + k) * Mathf.PI / 4;
                            var c = p + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * (it.range * 0.6f);
                            if (World.AreaAt(c) == itArea && (Obstacles.Resolve(c, 0.45f) - c).magnitude < 0.05f && !Obstacles.Blocked(c, p)) spot = c;
                        }
                        if (G.cutscene.Playing || G.player.dead) what = "busy";
                        else if (spot == null) what = $"no spot to stand by {it.GetType().Name} '{it.name}'";
                        else
                        {
                            G.player.Teleport(spot.Value); Frames(3);
                            Key(KeyCode.E); Frames(20); Draw();
                            what = $"use {it.GetType().Name} '{it.name}' at ({p.x:0},{p.z:0}) -> {hud.win}";
                        }
                    }
                }
                else if (a < 85)
                {
                    var n = MapNodes.All[rng.Next(MapNodes.All.Count)];
                    string why = hud.WhyNotTravel(n);
                    if (why == null && n.where != null) { hud.TravelNow(n); Frames(60); }
                    what = $"map travel to {n.id}: {why ?? "ok"}";
                }
                else if (a < 88)
                {
                    int n = 1 + rng.Next(3);
                    for (int k = 0; k < n; k++)
                    {
                        var kind = kinds[rng.Next(kinds.Length)];
                        var e = Enemy.Spawn(kind, G.player.transform.position + new Vector3(rng.Next(-8, 9), 0, rng.Next(-8, 9)), Mathf.Min(G.S.zonesUnlocked - 1, 4), false);
                    }
                    GameInput.touchAttack = true; Frames(60 + rng.Next(240)); GameInput.touchAttack = false;
                    what = $"fight {n} enemies";
                }
                else if (a < 91) { G.S.time = (float)rng.NextDouble(); Frames(30); what = $"time -> {G.S.time:0.00}"; }
                else if (a < 92) { G.player.Damage(9999); Frames(60 * 6); what = "die"; }
                else if (a < 97)
                {
                    int g = rng.Next(story ? 8 : 7);
                    if (g >= 6) { int to = Mathf.Min(G.S.quest + 1 + rng.Next(8), G.quests.steps.Count - 1); G.quests.JumpTo(to); Frames(30); what = $"story jump to step {to} ({G.quests.Current?.title})"; } else
                    if (g == 0) { DevTools.AddRes(30 + rng.Next(100)); what = "get resources"; }
                    else if (g == 1) { var it = (Item)rng.Next(1, Data.ItemCount); G.Gain(it, 1 + rng.Next(3)); what = "get " + it; } // (v0.42: through the game's own rule, one tool/armour piece per chain)
                    else if (g == 2) { G.S.coins += rng.Next(50); what = "get coins"; }
                    else if (g == 3 && G.S.zonesUnlocked < World.ZoneCount) { DevTools.OpenGate(G.S.zonesUnlocked); Frames(5); what = "open zone " + G.S.zonesUnlocked; }
                    else if (g == 4) { var b = buildings[rng.Next(buildings.Length)]; DevTools.Build(b); Frames(5); what = "build " + b; }
                    else { G.S.nights++; G.S.time = 0.77f; Frames(120); what = "next night (" + G.S.nights + ")"; }
                }
                else { Frames(60 + rng.Next(300)); Draw(); what = "wait"; }
            }
            catch (Exception ex) { what = "harness: " + ex.GetType().Name + " " + ex.Message; }
            Input.pressed.Clear(); Input.held.Clear();
            var pp = G.player.transform.position;
            log.Add($"#{step} {what} | at ({pp.x:0.0},{pp.y:0.0},{pp.z:0.0}) zone {World.ZoneAt(pp.z)} hp {G.player.health:0} win {hud.win}");

            // ---- is the game still sane?
            if (errors.Count > errs0) { foreach (var k in errors.Keys.Skip(errs0)) Problem("error: " + k); errs0 = errors.Count; }
            if (float.IsNaN(pp.x) || float.IsNaN(pp.z) || float.IsInfinity(pp.x)) Problem("player position is NaN");
            if (pp.y < -2f || pp.y > 6f) Problem($"player at a strange height ({pp.y:0.0})");
            var area = World.AreaAt(pp);
            if (area == null && (Mathf.Abs(pp.x) > World.HalfW + 1.5f || pp.z < -6.5f || pp.z > World.WorldEnd + 1.5f) && !G.InArena) Problem($"player outside the world ({pp.x:0.0}, {pp.z:0.0})");
            if (!G.player.dead && !G.cutscene.Playing && (Obstacles.Resolve(pp, 0.3f) - pp).magnitude > 0.25f) Problem($"player stuck inside something at ({pp.x:0.0}, {pp.z:0.0})");
            for (int i = 0; i < Data.ResCount; i++) if (G.S.carried[i] < 0 || G.S.stored[i] < 0) Problem($"negative {(Res)i}");
            for (int i = 0; i < Data.ItemCount; i++) if (G.S.items[i] < 0) Problem($"negative {(Item)i}");
            if (G.S.coins < 0) Problem("negative coins");
            if (G.player.health > G.player.maxHealth + 0.01f || float.IsNaN(G.player.health)) Problem($"health {G.player.health} > max {G.player.maxHealth}");
            if (Enemy.All.Count > baseEnemies + 80) Problem($"too many enemies ({Enemy.All.Count})");
            if (G.player.dead) { if (deadSince < 0) deadSince = Time.time; else if (Time.time - deadSince > 30f) Problem("dead for 30+ seconds (no respawn?)"); } else deadSince = -1;
            if (G.cutscene.Playing) { if (sceneSince < 0) sceneSince = Time.time; else if (Time.time - sceneSince > 180f) Problem("a cutscene ran for 3+ minutes"); } else sceneSince = -1;
            if (step % 100 == 50)
            {
                string j1 = JsonUtility.ToJson(G.S);
                var back = SaveSystem.Import(SaveSystem.Export(G.S));
                if (back == null) Problem("the transfer code didn't load back");
                else if (JsonUtility.ToJson(back) != JsonUtility.ToJson(G.S)) Problem("save -> transfer code -> load changed the save: " + Diff(JsonUtility.ToJson(G.S), JsonUtility.ToJson(back)));
                var j2 = JsonUtility.ToJson(JsonUtility.FromJson<SaveData>(j1));
                if (j2 != j1) Problem("save -> load changed the save: " + Diff(j1, j2));
            }
            peakObjects = Mathf.Max(peakObjects, GameObject.Everything.Count);
            lastPos = pp;
            // clean up enemies now and then so the run keeps moving
            if (step % 40 == 39) foreach (var e in Enemy.All.ToArray()) if ((e.transform.position - pp).magnitude > 30) UnityEngine.Object.Destroy(e.gameObject);
            if (step % 250 == 249) Console.WriteLine($"  ...step {step + 1}: zone {G.S.zonesUnlocked}, quest {G.S.quest}, objects {GameObject.Everything.Count}, problems {problems.Count}");
        }
        Console.WriteLine($"\nchaos seed {seed}: {steps} steps, {reboots} reboots, objects {startObjects} -> {GameObject.Everything.Count} (peak {peakObjects})");
        if (GameObject.Everything.Count > startObjects * 2 + 2000) Problem($"objects keep piling up ({startObjects} -> {GameObject.Everything.Count})");
        foreach (var kv in problems) Console.WriteLine($"\n  PROBLEM: {kv.Key}\n    last steps:\n      {kv.Value}");
        { var miss = MissingAssets().Where(m => !m.StartsWith("SurvivalCraft/")).ToList(); Console.WriteLine($"assets asked for: {Resources.Asked.Count}, without a file: {miss.Count} {string.Join(" ", miss)}"); }
        Console.WriteLine($"\n{problems.Count} problems");
        return problems.Count == 0 ? 0 : 1;
    }

    // dotnet run -- loadspots: quit and reload inside every kind of place (caves, dungeons, the Sinkhole, expeditions, the Coast...)
    // through the game's own reboot path, and check you come back somewhere you can stand
    static int LoadSpots()
    {
        var gmGo = new GameObject("Game");
        GameObject.RunLifecycle = true;
        gmGo.AddComponent<GameManager>();
        var G = GameManager.I;
        G.SetFlag("intro"); G.SetFlag("customized");
        for (int c = 1; c <= 5; c++) G.SetFlag("chapter_" + c);
        typeof(GameManager).GetField("newGame", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(G, false);
        G.S.loginClaimed = true;
        G.S.zonesUnlocked = World.ZoneCount;
        Frames(10);
        var spots = new List<(string, Vector3)> { ("camp", World.BaseCenter), ("the road", World.ZoneEntry(2) + new Vector3(0, 0, 10)), ("the Sinkhole (rebuilt every run)", new Vector3(World.DiveX + 9, 0, 19)) };
        foreach (var a in World.Areas.ToList())
        {
            if (a.id == "arena") continue; // the Storm always saves the story position
            spots.Add((a.id, a.cave ? a.inside : MapNodes.FreeSpot(a.Center)));
        }
        int errs = errors.Count, bad = 0;
        foreach (var (name, at) in spots)
        {
            var d = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(G.S));
            d.px = at.x; d.pz = at.z;
            G.LoadOther(d);
            Frames(6);
            G = GameManager.I;
            if (G == null) { Check(false, $"{name}: the game came back after reloading"); bad++; break; }
            Frames(60);
            Sweep.Reindex();
            var p = G.player.transform.position;
            var here = World.AreaAt(p);
            bool ground = Sweep.Supported(p), stuck = (Obstacles.Resolve(p, 0.3f) - p).magnitude > 0.25f;
            bool ok = ground && !stuck && errors.Count == errs && p.y > -1f;
            if (!ok) { bad++; Console.WriteLine($"   {name}: at ({p.x:0.0},{p.z:0.0}) area {here?.id ?? "-"} ground {ground} stuck {stuck}"); foreach (var k in errors.Keys.Skip(errs)) Console.WriteLine("     error: " + k); }
            if (verbose) Console.WriteLine($"   {name}: saved at ({at.x:0.0},{at.z:0.0}) -> back at ({p.x:0.0},{p.z:0.0}) in {here?.id ?? "-"}, game #{G.GetHashCode()}");
            Check(ok, $"quit and reload in {name}: you're back on solid ground, not stuck, no errors");
            errs = errors.Count;
        }
        // v0.41: an old save from before the world was laid out again: you, your truck and a loot bag were where city
        // blocks stand now. You wake up beside the block, the truck is back on its pad, the bag is pushed out
        {
            var d = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(G.S));
            var b1 = World.CityBlocks[0].c; var b2 = World.CityBlocks[6].c; var b3 = World.CityBlocks[3].c;
            d.px = b1.x; d.pz = b1.z;
            d.carFixed = true; d.carX = b2.x; d.carZ = b2.z;
            var res = new int[Data.ResCount]; res[0] = 7;
            d.bags.Add(new BagSave { x = b3.x, z = b3.z, res = res });
            G.LoadOther(d);
            Frames(6);
            G = GameManager.I;
            Frames(30);
            var p = G.player.transform.position;
            Check((Obstacles.Resolve(p, 0.3f) - p).magnitude < 0.25f && (p - b1).magnitude < 8f, $"an old save inside what's a city block now: you wake up beside it, not stuck in it ({p})");
            Check(Vehicle.I != null && (Vehicle.I.transform.position - Vehicle.HomeSpot).magnitude < 0.5f, $"a truck saved where a block stands now goes back to its pad ({Vehicle.I?.transform.position})");
            var bag = G.world.Root.GetComponentsInChildren<LootBag>(true).FirstOrDefault(l => (l.transform.position - b3).magnitude < 9f);
            Check(bag != null && (Obstacles.Resolve(bag.transform.position, 0.5f) - bag.transform.position).magnitude < 0.1f, $"a loot bag saved where a block stands now is pushed out where you can reach it ({bag?.transform.position})");
        }
        // v0.46: an old save from before the v0.45 caves and edges: you were where the Old Mine's rock is now, your loot bag
        // in the Metro's rock, and another bag where a hedge now stands on the Old Orchard's edge
        {
            var d = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(G.S));
            var mine = World.Areas.First(a => a.id == "oldmine"); var metro = World.Areas.First(a => a.id == "metro"); var orchard = World.Areas.First(a => a.id == "orchard");
            Vector3 Rock(Area a) { for (int i = 0; i < a.layout.nx; i++) for (int j = 0; j < a.layout.nz; j++) { var c = a.layout.At(i + 0.5f, j + 0.5f); if (!a.layout.Open(c) && a.layout.NearestOpen(c, 0.8f) != c && (a.layout.NearestOpen(c, 0.8f) - c).magnitude < 4f) return c; } return a.Center; }
            var inRock = Rock(mine); var bagRock = Rock(metro);
            var hedge = G.world.Root.GetComponentsInChildren<Transform>(true).First(t => t.name == "edge" && t.parent != null && t.parent.name == "Edge orchard").position;
            d.px = inRock.x; d.pz = inRock.z;
            var res = new int[Data.ResCount]; res[0] = 7;
            d.bags.Add(new BagSave { x = bagRock.x, z = bagRock.z, res = res });
            d.bags.Add(new BagSave { x = hedge.x, z = hedge.z, res = (int[])res.Clone() });
            G.LoadOther(d);
            Frames(6);
            G = GameManager.I;
            Frames(30);
            var p = G.player.transform.position;
            Check(mine.Contains(p) && mine.layout.Clear(p, 0.5f) && (p - inRock).magnitude < 6f, $"an old save inside what's the Old Mine's rock now: you wake up on the floor next to it ({inRock} -> {p})");
            mine = World.Areas.First(a => a.id == "oldmine"); metro = World.Areas.First(a => a.id == "metro");
            var bags = G.world.Root.GetComponentsInChildren<LootBag>(true).ToList();
            var b1 = bags.FirstOrDefault(l => (l.transform.position - bagRock).magnitude < 6f);
            Check(b1 != null && metro.layout.Clear(b1.transform.position, 0.6f), $"a loot bag saved where the Metro's rock is now is moved onto the floor ({b1?.transform.position})");
            var b2 = bags.FirstOrDefault(l => (l.transform.position - hedge).magnitude < 8f);
            Check(b2 != null && !Obstacles.Touches(b2.transform.position, 0.5f), $"a loot bag saved where an orchard hedge stands now is pushed out where you can reach it ({b2?.transform.position})");
        }
        Console.WriteLine($"\n{passes} passed, {fails} failed ({spots.Count} places, {bad} bad)");
        return fails == 0 ? 0 : 1;
    }

    // dotnet run -- modelcount: how many of each 3D model the world places (with stand-in models for every key)
    // things you're meant to brush through (plants, a snow drift, a rug of a campfire) - not "sinking into the graphics"
    // walked onto or through on purpose: stairs and rifts you use, a swing frame, the truck (you drive it), the ice-fishing spot.
    // FallenLog: its round collider does stop you (the probe at 0.6 m slips over the curve of a 0.7 m log)
    static readonly HashSet<string> WalkOnModels = new HashSet<string> { "StairsDown", "StormRift", "Backyard", "PickupTruck", "IceHole", "FallenLog" };
    static readonly HashSet<string> SoftModels = new HashSet<string> { "BerryBush", "FiberBush", "Reeds", "Flowers", "GrassTuft", "Mushrooms", "SnowPile" };
    static int ModelCount()
    {
        // SIZES=file with "name<TAB>x<TAB>y<TAB>z" (Blender sizes): fakes get the real model sizes, and stretched models are listed
        var sizes = new Dictionary<string, Vector3>();
        var sunk = new Dictionary<string, float>(); // v0.41: models built partly below their origin (5th column: lowest point)
        var sp = Environment.GetEnvironmentVariable("SIZES");
        if (sp != null)
        {
            foreach (var line in System.IO.File.ReadAllLines(sp))
            {
                var c = line.Split('\t'); var ci = System.Globalization.CultureInfo.InvariantCulture;
                sizes[c[0]] = new Vector3(float.Parse(c[1], ci), float.Parse(c[3], ci), float.Parse(c[2], ci));
                if (c.Length > 4 && float.Parse(c[4], ci) < -0.05f) sunk[c[0]] = float.Parse(c[4], ci);
            }
            NewArt.StretchLog = new List<(string, Vector3, Vector3)>();
        }
        foreach (var f in System.IO.Directory.GetFiles("../Assets/Resources/Models", "*.fbx"))
        {
            var root = new GameObject("fake"); var part = GameObject.CreatePrimitive(PrimitiveType.Cube); part.transform.SetParent(root.transform, false); root.SetActive(false);
            var key = System.IO.Path.GetFileNameWithoutExtension(f);
            if (sizes.TryGetValue(key, out var sz)) { part.transform.localScale = sz; part.transform.localPosition = new Vector3(0, sz.y / 2 + (sunk.TryGetValue(key, out var lo) ? lo : 0f), 0); }
            Resources.Fake["Models/" + key] = root;
        }
        var gmGo = new GameObject("Game");
        GameObject.RunLifecycle = true;
        gmGo.AddComponent<GameManager>();
        GameManager.I.SetFlag("intro"); GameManager.I.SetFlag("customized");
        Frames(10);
        foreach (var kv in NewArt.Placed.OrderByDescending(k => k.Value)) Console.WriteLine($"  {kv.Value,5}  {kv.Key}");
        { var miss = MissingAssets().Where(m => !m.StartsWith("SurvivalCraft/")).ToList(); Console.WriteLine($"  models/assets asked for: {Resources.Asked.Count}, without a file: {miss.Count} {string.Join(" ", miss)}"); }
        Console.WriteLine($"  total {NewArt.Placed.Values.Sum()}, dens {Den.All.Count}");
        // models built sunk into the ground should stand on their origin: where it ends up, against the ground (y 0)
        foreach (var kv in (Environment.GetEnvironmentVariable("ALLGROUND") != null ? sizes.Keys.ToDictionary(k => k, k => sunk.TryGetValue(k, out var v) ? v : 0f) : sunk))
        {
            var piv = new List<float>();
            void Walk(Transform t) { foreach (Transform ch in t) { if ((ch.name == "model " + kv.Key && ch.Find("mesh") == null) || (ch.name == "mesh" && ch.parent.name == "model " + kv.Key)) piv.Add(ch.position.y - (ch.GetComponentInParent<Placed>() != null ? 0 : 0)); Walk(ch); } }
            Walk(GameManager.I.world.Root);
            if (piv.Count == 0) continue;
            if (Environment.GetEnvironmentVariable("WHERE") == kv.Key)
            {
                void W2(Transform t) { foreach (Transform ch in t) { if (ch.name == "model " + kv.Key) { var path = ""; for (var q = ch; q != null; q = q.parent) path = q.name + "/" + path; Console.WriteLine($"    {path} pos {ch.position} root y {ch.parent.position.y}"); } W2(ch); } }
                W2(GameManager.I.world.Root);
            }
            piv.Sort();
            Console.WriteLine($"  ground {kv.Key,-16} x{piv.Count,-3} built {kv.Value:0.00} below its origin; origin stands at y {piv[piv.Count / 2]:0.00} (median), {piv[0]:0.00}..{piv[piv.Count - 1]:0.00}");
        }
        // v0.41: buildings face their way in (the low-poly models' front is +z; a few blocks had theirs on -z)
        Vector3 Front(Transform m) { var mesh = m.Find("mesh"); return ((mesh != null ? mesh : m).rotation * Vector3.forward); }
        IEnumerable<Transform> Models(string key) { var l = new List<Transform>(); void W3(Transform t) { foreach (Transform ch in t) { if (ch.name == "model " + key) l.Add(ch); W3(ch); } } W3(GameManager.I.world.Root); return l; }
        int faceFails = 0, walkFails = 0;
        void Faces(string what, Transform m, Vector3 want) { if (m == null) return; var f = Front(m); bool ok = Vector3.Dot(f, want.normalized) > 0.9f; if (!ok) faceFails++; Console.WriteLine($"  facing {(ok ? "ok  " : "FAIL")} {what}: front {f} (should be {want})"); }
        foreach (var k in new[] { "Farmhouse", "Hospital", "Lighthouse", "RadioStation" }) foreach (var m in Models(k)) Faces(k, m, Vector3.back);
        foreach (var m in Models("GasStation")) Faces("GasStation", m, m.parent.rotation * Vector3.back);
        foreach (var m in Models("Container")) Faces("Container", m, m.parent.rotation * Vector3.back);
        foreach (var m in Models("CampCabin")) { var exp = World.Areas.First(a => a.id == "exp_campground"); float mid = exp.z0 + 26f; Faces("CampCabin", m, new Vector3(0, 0, Mathf.Sign(mid - m.parent.position.z - (m.position.z - m.parent.position.z)))); }
        foreach (Transform h in GameManager.I.world.Root) if (h.name.StartsWith("Harbor house")) { var m = h.Find("model HarborHouse") ?? h.Find("model NetShed"); Faces(h.name, m, h.forward); }
        foreach (var m in Models("RuinedHouse")) if (m.parent.name == "Old shed") Faces("Old shed", m, Vector3.right);
        foreach (var k in new[] { "Forge", "GunsmithStall" }) foreach (var m in Models(k)) Faces(k, m, Vector3.right);
        Console.WriteLine($"  facing: {faceFails} wrong");
        // v0.44 playtest ("I sink into the graphics" at the meteor crater): low models you can walk onto with nothing to
        // step on: a walkable spot inside the model's middle where the model stands more than 0.3 m above the ground
        if (sizes.Count > 0)
        {
            GameManager.I.S.zonesUnlocked = World.ZoneCount; Frames(2);
            foreach (var zg in GameManager.I.world.Root.GetComponentsInChildren<ZoneGate>(true)) zg.blocker.SetActive(false);
            var starts = new List<Vector3> { World.BaseCenter + new Vector3(0, 0, -4) };
            starts.AddRange(World.Areas.Where(a => a.cave).Select(a => a.inside));
            Sweep.Run(starts);
            var into = new Dictionary<string, List<string>>();
            void W4(Transform t)
            {
                foreach (Transform ch in t)
                {
                    if (ch.name.StartsWith("model ") && ch.gameObject.activeInHierarchy && ch.GetComponentInParent<ResourceNode>() == null
                        && ch.GetComponentInParent<Survivor>() == null && ch.GetComponentInParent<Enemy>() == null && !SoftModels.Contains(ch.name.Substring(6)))
                    {
                        string key = ch.name.Substring(6);
                        var rs = ch.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToList();
                        if (rs.Count > 0)
                        {
                            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                            if (b.max.y > 0.3f && b.max.y < 2.2f && b.min.y < 0.25f && b.size.x * b.size.z > 1.5f)
                            {
                                int n = 0, walk = 0;
                                for (float fx = -0.3f; fx <= 0.301f; fx += 0.15f)
                                    for (float fz = -0.3f; fz <= 0.301f; fz += 0.15f)
                                    {
                                        var p = new Vector3(b.center.x + fx * b.size.x, 0, b.center.z + fz * b.size.z); n++;
                                        if (Sweep.Reached(p)) walk++; // the player is kept out by colliders (CharacterController), so that is what counts
                                    }
                                if (walk * 3 > n)
                                {
                                    // (the camp's own fire sits on BaseCenter, where lots of things put you, so it isn't solid on purpose)
                                    if (walk * 2 > n && b.max.y > 0.5f && !WalkOnModels.Contains(key) && !(key == "Campfire" && (b.center - World.BaseCenter).sqrMagnitude < 4f)) walkFails++;
                                    if (!into.TryGetValue(key, out var l)) into[key] = l = new List<string>();
                                    var ar = World.AreaAt(b.center);
                                    string par = ch.parent != null ? ch.parent.name : "";
                                    if (par.StartsWith("box ") && ch.parent.parent != null) par = ch.parent.parent.name;
                                    l.Add($"({b.center.x:0},{b.center.z:0}) top {b.max.y:0.00} walk {walk}/{n} in {(ar != null ? ar.id : "main")} under '{par}'");
                                }
                            }
                        }
                    }
                    W4(ch);
                }
            }
            W4(GameManager.I.world.Root);
            foreach (var kv in into.OrderByDescending(k => k.Value.Count)) { Console.WriteLine($"  walk-into {kv.Key,-16} x{kv.Value.Count,-3}"); foreach (var e in kv.Value.Take(Environment.GetEnvironmentVariable("ALLWALK") != null ? 999 : 4)) Console.WriteLine("      " + e); }
            Console.WriteLine($"  walk-into: {into.Count} kinds of model you can partly walk into; {walkFails} you'd sink into (over half the middle walkable, over 0.5 m tall) {(walkFails == 0 ? "ok" : "FAIL")}");
        }
        if (NewArt.StretchLog != null)
            foreach (var g in NewArt.StretchLog.GroupBy(e => e.key))
            {
                var e = g.First();
                float rb = e.blocks.x / Mathf.Max(e.blocks.z, 1e-3f), rm = e.model.x / Mathf.Max(e.model.z, 1e-3f);
                bool crossed = (rb > 1.25f && rm < 0.8f) || (rb < 0.8f && rm > 1.25f);
                Console.WriteLine($"  stretch {e.key,-16} x{g.Count(),-3} blocks {e.blocks.x:0.00} x {e.blocks.y:0.00} x {e.blocks.z:0.00}   model {e.model.x:0.00} x {e.model.y:0.00} x {e.model.z:0.00}{(crossed ? "   <-- long sides cross" : "")}");
            }
        return faceFails > 0 || walkFails > 0 ? 1 : 0;
    }
}
