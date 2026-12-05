using System.Collections.Generic;
using UnityEngine;

// the world map (v0.22): the illustrated map with a pin on every place. Pin colour = how dangerous it is for you
// right now (green / yellow / red); a soft green glow = you can travel there from where you are.
// Tap a pin: what's there, what you'll find, who's there, and how to get there (travel, walk, send a team).
public partial class HUD
{
    static Texture2D mapTex;
    static bool mapTexTried;
    string mapSel;
    MapNode travelTo;
    float travelT, travelDur;
    Vector2 travelA, travelB;
    public Vector3? waypoint;
    public string waypointName;
    bool pinEdit;
    Rect mapImg, mapPanel;

    public static readonly Color RiskGreen = new Color(0.42f, 0.82f, 0.36f), RiskYellow = new Color(1f, 0.8f, 0.25f), RiskRed = new Color(0.92f, 0.32f, 0.26f), Locked = new Color(0.4f, 0.37f, 0.34f);
    public static readonly string[] RiskNames = { "Easy for you", "A fair fight", "Dangerous" };

    public static Texture2D MapTexture
    {
        get
        {
            if (!mapTexTried) { mapTexTried = true; mapTex = Resources.Load<Texture2D>("WorldMap"); }
            return mapTex;
        }
    }

    // how far along you are, in "zones" (the Heart counts as one more)
    float Progress => G.S.zonesUnlocked - 1 + (G.HasFlag("boss_Heart") ? 1f : 0f);

    float DangerOf(MapNode n)
    {
        if (n.kind == PinKind.Camp) return -9;
        float d = n.zone;
        if (n.kind == PinKind.Cave) d += 0.5f;
        if (n.kind == PinKind.Gate) d = n.done() ? n.zone : n.zone + 1f; // the boss fight is the next zone's difficulty
        if (n.kind == PinKind.Coast) d = 5f;
        if (n.kind == PinKind.Dungeon) d = 5.5f;
        if (n.id == "sinkhole") d = 5f;
        if (n.id == "heart") d = n.done() ? 4f : 5f;
        if ((n.kind == PinKind.Dungeon || n.kind == PinKind.Coast) && n.done()) d -= 1f;
        return d;
    }

    // 0 green, 1 yellow, 2 red
    public int Risk(MapNode n)
    {
        float r = DangerOf(n) - Progress;
        return r <= -0.75f ? 0 : r < 0.75f ? 1 : 2;
    }
    static Color RiskColor(int r) => r == 0 ? RiskGreen : r == 1 ? RiskYellow : RiskRed;

    public bool ZoneOpen(MapNode n) => n.zone == 5 ? G.HasFlag("area_coast") || G.HasFlag("boss_Heart") : n.zone < G.S.zonesUnlocked;

    // can you travel there right now? null = yes, otherwise why not
    public string WhyNotTravel(MapNode n)
    {
        if (G.InArena) return "Not from the Crystal Storm.";
        if (n.exp != null || n.id == "sinkhole") return WhyNotLeave() ?? (!G.Built("scout") ? "Build the Expedition Table at camp first." : null);
        if (n.where == null) return "You can't go there directly.";
        if (!ZoneOpen(n)) return "You haven't reached this part of the map yet.";
        if (!n.found()) return "Find it on foot first. After that you can travel back any time.";
        if (!G.Built("radio")) return "Rebuild the Radio Mast at camp to start the travel network.";
        int z = n.zone == 5 ? 4 : n.zone;
        if (z > 0) { var t = TravelTower.InZone(z); if (t == null || !t.IsBuilt) return $"Rebuild the travel tower in the {World.ZoneNames[z]} first."; }
        var leave = WhyNotLeave();
        if (leave != null) return leave;
        var w = n.where();
        if (w.HasValue && Vector3.Distance(w.Value, G.player.transform.position) < 10f) return "You're already here.";
        return null;
    }

    string WhyNotLeave()
    {
        var p = G.player.transform.position;
        if (G.player.dead) return "Not right now.";
        var a = World.AreaAt(p);
        if (a != null && a.cave && a.id != "coast") return "Walk out of here first.";
        if (G.raids != null && G.raids.Active) return "Not during a raid! Your camp needs you.";
        if (Enemy.BossFightNear(p)) return "Not in the middle of a boss fight!";
        foreach (var e in Enemy.All) if (e.Hostile && (e.transform.position - p).magnitude < 12f) return "Not with enemies on you!";
        return null;
    }

    public bool CanTravel(MapNode n) => WhyNotTravel(n) == null;

    // which pin you're standing at
    public MapNode YouAreHere()
    {
        var p = G.player.transform.position;
        var a = World.AreaAt(p);
        if (a != null && a.cave && a.id != "coast")
        {
            string id = a.id.StartsWith("vault_") ? a.id.Substring(6) : a.id.StartsWith("dun_lighthouse") ? "lighthouse" : a.id.StartsWith("dun_lab") ? "lab"
                : a.id.StartsWith("dun_mall") ? "exp_mall" : a.id == "dive" ? "sinkhole" : a.id;
            return MapNodes.Get(id);
        }
        MapNode best = null; float bd = float.MaxValue;
        int zone = a != null && a.id == "coast" ? 5 : World.ZoneAt(p.z);
        foreach (var n in MapNodes.All)
        {
            if (n.where == null || n.zone != zone) continue;
            var w = n.where();
            if (!w.HasValue) continue;
            float d = Vector3.Distance(w.Value, p);
            if (d < bd) { bd = d; best = n; }
        }
        return best;
    }

    Vector2 PinPos(MapNode n) => new Vector2(mapImg.x + n.at.x * mapImg.width, mapImg.y + (1f - n.at.y) * mapImg.height);

    void DrawMap()
    {
        if (MapNodes.All.Count == 0) MapNodes.Build();
        var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (Event.current.type == EventType.Layout) return;
        // fit the picture (16:9) into the window
        float aspect = MapTexture != null ? (float)MapTexture.width / MapTexture.height : 16f / 9f;
        float iw = area.width, ih = iw / aspect;
        if (ih > area.height) { ih = area.height; iw = ih * aspect; }
        mapImg = new Rect(area.x + (area.width - iw) / 2, area.y + (area.height - ih) / 2, iw, ih);
        if (MapTexture != null) GUI.DrawTexture(mapImg, MapTexture);
        else DrawMapFallback(mapImg);

        var you = YouAreHere();
        var sel = mapSel != null ? MapNodes.Get(mapSel) : null;
        if (sel == null && travelTo == null) sel = null;

        // dotted line from you to the selected place
        if (you != null && sel != null && sel != you && travelTo == null) DottedLine(PinPos(you), PinPos(sel), sel.exp != null || CanTravel(sel) ? Gold : new Color(1, 1, 1, 0.55f));

        // supply drop: a red flag by the nearest pin
        if (G.drops != null && G.drops.Where.HasValue)
        {
            MapNode near = null; float nd = float.MaxValue;
            foreach (var n in MapNodes.All)
            {
                if (n.where == null) continue;
                var w = n.where(); if (!w.HasValue) continue;
                float d = Vector3.Distance(w.Value, G.drops.Where.Value);
                if (d < nd) { nd = d; near = n; }
            }
            if (near != null)
            {
                var fp = PinPos(near) + new Vector2(18, -26);
                RR(new Rect(fp.x - 1, fp.y, 3, 22), new Color(0.3f, 0.25f, 0.2f), 1);
                RR(new Rect(fp.x + 1, fp.y, 16, 10), Bad, 2);
                Txt(new Rect(fp.x + 20, fp.y - 4, 130, 18), "Supply drop!", tiny, new Color(1f, 0.7f, 0.6f), true);
            }
        }

        // the info panel goes on the side away from the picked pin, so it doesn't cover it
        mapPanel = sel == null ? new Rect(0, 0, 0, 0) : new Rect(sel.at.x > 0.5f ? mapImg.x + 12 : mapImg.xMax - 412, mapImg.yMax - 236, 400, 224);
        // the pins
        foreach (var n in MapNodes.All) DrawPin(n, n == you, n == sel);

        // travelling: a little marker walking the line
        if (travelTo != null)
        {
            if (Repaint) travelT += Time.unscaledDeltaTime; // OnGUI runs several times a frame in Unity: count frames, not events
            float k = Mathf.Clamp01(travelT / travelDur);
            var a = new Vector2(mapImg.x + travelA.x * mapImg.width, mapImg.y + (1 - travelA.y) * mapImg.height);
            var b = new Vector2(mapImg.x + travelB.x * mapImg.width, mapImg.y + (1 - travelB.y) * mapImg.height);
            DottedLine(a, b, Gold);
            var at = Vector2.Lerp(a, b, Mathf.SmoothStep(0, 1, k)) + new Vector2(0, -Mathf.Abs(Mathf.Sin(travelT * 10f)) * 4f);
            Dot(at + new Vector2(0, 3), 11, ShadowC);
            Dot(at, 11, Color.white);
            Dot(at, 8, Blue);
            var bar = new Rect(mapImg.center.x - 170, mapImg.yMax - 70, 340, 52);
            Card(bar, 16);
            Txt(new Rect(bar.x, bar.y + 6, bar.width, 22), $"Travelling to {travelTo.name}...", new GUIStyle(h2) { alignment = TextAnchor.UpperCenter }, Cream, true);
            Bar(new Rect(bar.x + 20, bar.y + 34, bar.width - 40, 8), k, Gold);
            if (Event.current.type == EventType.MouseDown) { travelT = travelDur; Event.current.Use(); } // tap to skip
            if (k >= 1f && Repaint) Arrive();
            return;
        }

        DrawMapLegend();
        if (sel != null) DrawPinPanel(sel, you);
        else
        {
            var hint = new Rect(mapImg.x + 14, mapImg.yMax - 44, 330, 30);
            RR(hint, new Color(0.16f, 0.1f, 0.06f, 0.85f), 12);
            Txt(new Rect(hint.x + 12, hint.y + 6, hint.width - 20, 20), GameInput.PadActive ? "Pick a place with the D-pad, A to see it." : "Tap a pin to see what's there.", small, Cream);
        }
        // developer: drag pins to line them up with a new picture
        if (pinEdit && sel != null && Event.current.type == EventType.MouseDrag)
        {
            var m = Event.current.mousePosition;
            sel.at = new Vector2(Mathf.Clamp01((m.x - mapImg.x) / mapImg.width), Mathf.Clamp01(1f - (m.y - mapImg.y) / mapImg.height));
            Event.current.Use();
        }
    }

    void DrawPin(MapNode n, bool here, bool selected)
    {
        var c = PinPos(n);
        bool open = ZoneOpen(n) || n.kind == PinKind.Camp;
        bool found = open && n.found();
        int risk = Risk(n);
        Color fill = !open ? Locked : RiskColor(risk);
        if (open && !found) fill = Color.Lerp(fill, Locked, 0.45f);
        bool can = open && CanTravel(n);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f + n.at.x * 9f);
        // the green glow: you can go there from here
        if (can && !here)
        {
            Dot(c, 22 + pulse * 4, new Color(0.45f, 1f, 0.45f, 0.16f + 0.1f * pulse));
            Dot(c, 17 + pulse * 2, new Color(0.45f, 1f, 0.45f, 0.3f));
        }
        if (here)
        {
            float pr = Mathf.Repeat(Time.unscaledTime, 1.4f) / 1.4f;
            Outline(new Rect(c.x - 16 - pr * 14, c.y - 16 - pr * 14, 32 + pr * 28, 32 + pr * 28), new Color(0.6f, 1f, 0.6f, 1f - pr), 2.5f, 40);
        }
        if (selected) Outline(new Rect(c.x - 17, c.y - 17, 34, 34), Color.white, 3, 18);
        float rad = n.kind == PinKind.Camp || n.kind == PinKind.Gate && n.id == "heart" ? 13 : 11;
        Dot(c + new Vector2(0, 2.5f), rad, ShadowC);
        Dot(c, rad, new Color(0.18f, 0.12f, 0.08f));
        Dot(c, rad - 2.2f, fill);
        string g = !open ? "?" : n.kind == PinKind.Camp ? "★" : n.kind == PinKind.Gate ? (n.done() ? "✓" : "!") : n.kind == PinKind.Cave ? "▲" : n.kind == PinKind.Site ? "◆"
            : n.kind == PinKind.Expedition ? "★" : n.kind == PinKind.Dungeon ? "▼" : n.kind == PinKind.Event ? "◎" : n.kind == PinKind.Side ? "♣" : "●";
        if (open && n.kind != PinKind.Gate && n.done()) g = "✓";
        Txt(new Rect(c.x - 12, c.y - 12, 24, 24), g, new GUIStyle(centerS) { fontSize = 12 }, new Color(0.22f, 0.13f, 0.06f));
        if (n.kind == PinKind.Expedition && open) Outline(new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2), Gold, 2, rad);
        // name
        string label = !open ? "???" : n.name;
        var lr = new Rect(c.x - 80, c.y + rad + 1, 160, 16);
        Txt(lr, here ? "YOU ARE HERE" : label, new GUIStyle(tiny) { alignment = TextAnchor.UpperCenter, fontSize = here ? 11 : 10 }, here ? new Color(0.7f, 1f, 0.6f) : found ? Color.white : new Color(1, 1, 1, 0.7f), true);
        // tap to select (also works with a controller: it's a button)
        if (travelTo == null && !mapPanel.Contains(c) && Hit(new Rect(c.x - 17, c.y - 17, 34, 34))) { mapSel = selected ? null : n.id; }
    }

    void DrawMapLegend()
    {
        var r = new Rect(mapImg.xMax - 222, mapImg.y + 10, 212, 112);
        RR(r, new Color(0.16f, 0.1f, 0.06f, 0.85f), 12);
        float y = r.y + 8;
        void Row(Color c, string t) { Dot(new Vector2(r.x + 18, y + 8), 6, c); Txt(new Rect(r.x + 32, y, r.width - 36, 18), t, tiny, Cream); y += 18; }
        Row(RiskGreen, "easy for you");
        Row(RiskYellow, "a fair fight");
        Row(RiskRed, "dangerous");
        Row(Locked, "not reached yet");
        Dot(new Vector2(r.x + 18, y + 8), 9, new Color(0.45f, 1f, 0.45f, 0.35f));
        Txt(new Rect(r.x + 32, y, r.width - 36, 18), "glow: you can travel there", tiny, Cream);
        y += 18;
        // the travel network, zone by zone
        string net = "Travel: ";
        for (int z = 0; z < World.ZoneCount && z < G.S.zonesUnlocked; z++)
        {
            bool ok = z == 0 ? G.Built("radio") : TravelTower.InZone(z) != null && TravelTower.InZone(z).IsBuilt;
            net += (ok ? "<color=#8fe07a>●</color>" : "<color=#7a6e64>○</color>");
        }
        Txt(new Rect(r.x + 12, y, r.width - 20, 18), net + (G.Built("radio") ? "" : " (Radio Mast)"), tiny, Muted);
    }

    void DrawPinPanel(MapNode n, MapNode you)
    {
        bool open = ZoneOpen(n) || n.kind == PinKind.Camp;
        bool found = open && n.found();
        var r = mapPanel;
        Card(r, 18);
        int risk = Risk(n);
        string zoneName = n.zone == 5 ? "The Coast" : n.exp != null ? "Expedition" : n.id == "sinkhole" ? "Event" : n.zone >= 0 ? World.ZoneNames[n.zone] : "";
        Txt(new Rect(r.x + 16, r.y + 10, r.width - 60, 26), open ? n.name : "Somewhere you haven't reached", h2, Cream, true);
        if (Button(new Rect(r.xMax - 40, r.y + 10, 28, 28), "×", Dim)) { mapSel = null; return; }
        Txt(new Rect(r.x + 16, r.y + 36, r.width - 32, 18), zoneName, small, Muted);
        if (open)
        {
            var chip = new Rect(r.x + 16 + Mathf.Min(220, zoneName.Length * 7.2f + 10), r.y + 36, 110, 18);
            if (n.kind != PinKind.Camp)
            {
                RR(chip, RiskColor(risk), 9);
                Txt(chip, RiskNames[risk], new GUIStyle(tiny) { alignment = TextAnchor.MiddleCenter }, new Color(0.2f, 0.12f, 0.05f));
            }
        }
        float y = r.y + 58;
        Txt(new Rect(r.x + 16, y, r.width - 32, 34), open ? n.blurb : "Beat the boss at the gate to open the road further north.", new GUIStyle(small) { wordWrap = true }, Cream);
        y += 34;
        if (open && !string.IsNullOrEmpty(n.extra)) { Txt(new Rect(r.x + 16, y, r.width - 32, 18), n.extra, small, Gold); y += 18; }
        if (open && n.loot.Length > 0)
        {
            float x = r.x + 16;
            Txt(new Rect(x, y + 1, 60, 18), "Find:", small, Muted);
            x += 42;
            foreach (var res in n.loot)
            {
                ResIcon(new Vector2(x + 7, y + 10), 7, (int)res);
                Txt(new Rect(x + 17, y + 1, 80, 18), Data.ResNames[(int)res], tiny, Cream);
                x += 22 + Data.ResNames[(int)res].Length * 6.2f;
            }
            y += 22;
        }
        if (open && !found && n.exp == null && n.id != "sinkhole") { Txt(new Rect(r.x + 16, y, r.width - 32, 18), "Not found yet: walk there to put it on your map.", small, Muted); y += 18; }

        // what you can do
        var bt = new Rect(r.x + 14, r.yMax - 46, 120, 34);
        string why = WhyNotTravel(n);
        if (n.exp != null)
        {
            var d = n.exp;
            bool unl = Expeditions.Unlocked(d);
            if (Button(bt, "Go yourself", GoldBtn, unl && why == null)) { var dd = d; mapSel = null; G.expeditions.GoYourself(dd); return; }
            bt.x += 128;
            if (Button(bt, "Send a team", Blue, unl && G.Built("scout"))) { expPick = d.id; expTeam.Clear(); OpenBuilding("scout"); return; }
            if (!unl) why = $"Opens once you reach the {World.ZoneNames[Mathf.Min(d.zone, World.ZoneCount - 1)]}.";
        }
        else if (n.id == "sinkhole")
        {
            bool openNow = World.DiveOpen;
            if (Button(bt, "Go down", Bad, openNow && why == null)) { mapSel = null; win = Win.None; G.world.EnterDive(); return; }
            if (why == null && !openNow) why = $"Closed today. It opens one day in five (next in {World.DiveNextIn} day{(World.DiveNextIn == 1 ? "" : "s")}).";
        }
        else
        {
            if (Button(bt, "Travel", GoldBtn, why == null)) { StartTravel(n, you); return; }
            bt.x += 128;
            bool canWalk = open && n.where != null && n.kind != PinKind.Camp || n.kind == PinKind.Camp;
            bool isWay = waypointName == n.name && waypoint.HasValue;
            if (Button(bt, isWay ? "Clear marker" : "Walk there", Dim, canWalk))
            {
                if (isWay) { waypoint = null; waypointName = null; }
                else { waypoint = n.where(); waypointName = n.name; Toast($"Marked {n.name}. Follow the blue marker."); win = Win.None; mapSel = null; }
                return;
            }
        }
        if (pinEdit)
        {
            if (Button(new Rect(r.xMax - 134, r.yMax - 46, 120, 34), "Copy pins", Purple))
            {
                var sb = new System.Text.StringBuilder();
                foreach (var m in MapNodes.All) sb.AppendLine($"{m.id}: {m.at.x:0.000}f, {m.at.y:0.000}f");
                GUIUtility.systemCopyBuffer = sb.ToString();
                Toast("Pin positions copied");
            }
        }
        if (why != null && why != "You're already here." || why == "You're already here.")
            Txt(new Rect(r.x + 16, r.yMax - 70, r.width - 32, 20), why ?? "", tiny, why == "You're already here." ? new Color(0.7f, 1f, 0.6f) : new Color(1f, 0.75f, 0.65f));
        else if (why == null && n.exp == null && n.id != "sinkhole")
            Txt(new Rect(r.x + 16, r.yMax - 70, r.width - 32, 20), "The travel network can take you there now.", tiny, new Color(0.7f, 1f, 0.6f));
    }

    void StartTravel(MapNode n, MapNode you)
    {
        if (WhyNotTravel(n) != null) return;
        travelTo = n;
        travelT = 0;
        travelA = you != null ? you.at : n.at;
        travelB = n.at;
        travelDur = Mathf.Clamp((travelB - travelA).magnitude * 5f, 1.2f, 3f);
        mapSel = null;
        Sfx.Play(Sfx.Whoosh, 0.5f);
    }

    void Arrive()
    {
        var n = travelTo;
        travelTo = null;
        if (n == null || n.where == null) return;
        var w = n.where();
        win = Win.None;
        if (!w.HasValue) return;
        var to = MapNodes.FreeSpot(w.Value);
        FadeThrough(() => { G.player.Teleport(to); G.S.AddStat("map_travel"); });
        Sfx.Play(Sfx.Build, 0.4f);
        if (waypointName == n.name) { waypoint = null; waypointName = null; }
    }

    // map travel without the animation (tests, and the controller skipping it)
    public void TravelNow(MapNode n)
    {
        if (WhyNotTravel(n) != null) return;
        travelTo = n;
        Arrive();
    }

    void DottedLine(Vector2 a, Vector2 b, Color c)
    {
        float len = (b - a).magnitude;
        int steps = Mathf.Max(1, (int)(len / 11f));
        float off = Mathf.Repeat(Time.unscaledTime * 18f, 11f) / len;
        for (int i = 0; i < steps; i++)
        {
            float t = i / (float)steps + off;
            if (t > 1f) continue;
            Dot(Vector2.Lerp(a, b, t), 2.6f, ShadowC);
            Dot(Vector2.Lerp(a, b, t) + new Vector2(0, -1), 2.2f, c);
        }
    }

    // if the picture is missing: plain bands for the zones (pins still work)
    void DrawMapFallback(Rect r)
    {
        RR(r, new Color(0.22f, 0.45f, 0.6f), 14);
        Color[] cols = { new Color(0.52f, 0.75f, 0.35f), new Color(0.3f, 0.55f, 0.32f), new Color(0.55f, 0.56f, 0.6f), new Color(0.82f, 0.88f, 0.92f), new Color(0.48f, 0.36f, 0.6f) };
        float[] top = { 0.22f, 0.40f, 0.58f, 0.74f, 0.92f };
        float prev = 0;
        for (int z = 0; z < 5; z++)
        {
            RR(new Rect(r.x + r.width * 0.06f, r.y + (1 - top[z]) * r.height, r.width * 0.88f, (top[z] - prev) * r.height), cols[z], 8);
            prev = top[z];
        }
    }

    // the blue marker you get from "Walk there"
    void DrawWaypoint()
    {
        if (!waypoint.HasValue || !Repaint || G.InArena) return;
        float dist = Vector3.Distance(waypoint.Value, G.player.transform.position);
        if (dist < 5f) { Toast($"You've reached {waypointName}."); waypoint = null; waypointName = null; return; }
        bool front = ToGui(waypoint.Value + Vector3.up * 2.8f, out var p);
        if (!front) p = new Vector2(VW - p.x, VH - p.y);
        float minX = 300, maxX = VW - 340, minY = 100, maxY = VH - 160;
        bool off = !front || p.x < minX || p.x > maxX || p.y < minY || p.y > maxY;
        p.x = Mathf.Clamp(p.x, minX, maxX);
        p.y = Mathf.Clamp(p.y, minY, maxY);
        Dot(p + new Vector2(0, 2), 14, ShadowC);
        Dot(p, 14, new Color(0.2f, 0.35f, 0.55f));
        Dot(p, 10.5f, Blue);
        Txt(new Rect(p.x - 14, p.y - 14, 28, 28), off ? "»" : "◆", new GUIStyle(centerS) { fontSize = 15 }, Color.white);
        var dr = new Rect(p.x - 70, p.y + 17, 140, 20);
        RR(dr, new Color(0, 0, 0, 0.5f), 10);
        Txt(dr, $"{waypointName} · {Mathf.RoundToInt(dist)} m", new GUIStyle(centerS) { fontSize = 11 }, new Color(0.75f, 0.88f, 1f));
    }
}
