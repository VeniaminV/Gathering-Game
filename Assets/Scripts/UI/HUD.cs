using System;
using System.Collections.Generic;
using UnityEngine;

// all the UI, done with IMGUI so there's zero scene setup. swap for uGUI/UI Toolkit later if you want it prettier.
public class HUD : MonoBehaviour
{
    public enum Win { None, Inventory, Craft, Survivor, Note, Map, Build, Shop, Pause, Customize, Offline }
    public Win win;

    public bool Modal => win != Win.None || (G.ads != null && G.ads.Showing);

    GameManager G => GameManager.I;

    class Toaster { public string text; public float t; }
    class PopupText { public Vector3 pos; public string text; public Color c; public float t; }
    readonly List<Toaster> toasts = new List<Toaster>();
    readonly List<PopupText> popups = new List<PopupText>();
    readonly List<Rect> uiRects = new List<Rect>();

    StationType craftStation;
    string craftTitle;
    Survivor survivor;
    string noteTitle, noteBody;
    int[] offline;
    float offlineSecs;
    bool confirmNew;
    Vector2 scroll;

    float s, VW;
    const float VH = 720f;
    bool init;
    GUIStyle box, label, small, title, center, big, button, bad, good, tiny;

    // public api ------------------------------------------------------------
    public void Toast(string msg)
    {
        toasts.Add(new Toaster { text = msg, t = Time.unscaledTime });
        if (toasts.Count > 5) toasts.RemoveAt(0);
    }

    readonly Dictionary<string, float> onceTimes = new Dictionary<string, float>();
    public void ToastOnce(string msg)
    {
        if (onceTimes.TryGetValue(msg, out float t) && Time.unscaledTime - t < 3f) return;
        onceTimes[msg] = Time.unscaledTime;
        Toast(msg);
    }

    public void Popup(Vector3 pos, string text, Color c)
    {
        popups.Add(new PopupText { pos = pos + Vector3.up * 2f + UnityEngine.Random.insideUnitSphere * 0.3f, text = text, c = c, t = Time.time });
    }

    public void Open(Win w) { win = w; scroll = Vector2.zero; confirmNew = false; }
    public void OpenCraft(StationType st, string t) { craftStation = st; craftTitle = t; Open(Win.Craft); }
    public void OpenSurvivor(Survivor sv) { survivor = sv; Open(Win.Survivor); }
    public void OpenNote(string t, string b) { noteTitle = t; noteBody = b; Open(Win.Note); }
    public void ShowOffline(int[] got, float secs) { offline = got; offlineSecs = secs; Open(Win.Offline); }

    // screenPos = pixels, bottom-left origin (like Input.mousePosition)
    public bool PointerOverUI(Vector2 screenPos)
    {
        if (Modal) return true;
        var p = new Vector2(screenPos.x, Screen.height - screenPos.y);
        foreach (var r in uiRects) if (r.Contains(p)) return true;
        return false;
    }

    // hotkeys ---------------------------------------------------------------
    void Update()
    {
        if (GameInput.Down(KeyCode.F1))
        {
            GameInput.simulateTouch = !GameInput.simulateTouch;
            Toast(GameInput.simulateTouch ? "Touch controls ON (mouse = finger). F1 to turn off." : "Touch controls OFF");
        }
        if (G.cutscene.Playing || G.ads.Showing) return;
        if (GameInput.Down(KeyCode.Escape)) { if (win != Win.None && win != Win.Offline) win = Win.None; else if (win == Win.None) Open(Win.Pause); }
        if (win == Win.Customize || win == Win.Offline) return;
        if (GameInput.Down(KeyCode.I) || GameInput.Down(KeyCode.Tab)) Toggle(Win.Inventory);
        if (GameInput.Down(KeyCode.B)) Toggle(Win.Build);
        if (GameInput.Down(KeyCode.M)) Toggle(Win.Map);
        if (GameInput.Down(KeyCode.G)) Toggle(Win.Shop);
    }

    void Toggle(Win w) { if (win == w) win = Win.None; else Open(w); }

    // drawing helpers ---------------------------------------------------------
    void Init()
    {
        if (init) return;
        init = true;
        box = new GUIStyle(GUI.skin.box);
        box.normal.background = Art.Tex(new Color(0.13f, 0.11f, 0.09f, 0.85f));
        box.border = new RectOffset(0, 0, 0, 0);
        label = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, richText = true };
        label.normal.textColor = Color.white;
        small = new GUIStyle(label) { fontSize = 14 };
        tiny = new GUIStyle(label) { fontSize = 12 };
        tiny.normal.textColor = new Color(1, 1, 1, 0.7f);
        title = new GUIStyle(label) { fontSize = 22, fontStyle = FontStyle.Bold };
        title.normal.textColor = new Color(1f, 0.85f, 0.5f);
        center = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
        big = new GUIStyle(center) { fontSize = 26, fontStyle = FontStyle.Bold };
        bad = new GUIStyle(small);
        bad.normal.textColor = new Color(1f, 0.55f, 0.5f);
        good = new GUIStyle(small);
        good.normal.textColor = new Color(0.6f, 1f, 0.6f);
        button = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = true };
        button.border = new RectOffset(0, 0, 0, 0);
        button.normal.background = Art.Tex(new Color(0.85f, 0.55f, 0.25f));
        button.hover.background = Art.Tex(new Color(0.95f, 0.65f, 0.3f));
        button.active.background = Art.Tex(new Color(0.7f, 0.42f, 0.18f));
        button.normal.textColor = button.hover.textColor = button.active.textColor = Color.white;
    }

    bool Repaint => Event.current.type == EventType.Repaint;
    void Reg(Rect r) { if (Repaint) uiRects.Add(new Rect(r.x * s, r.y * s, r.width * s, r.height * s)); }
    void Panel(Rect r) { Reg(r); GUI.Box(r, GUIContent.none, box); }
    bool Btn(Rect r, string text) { Reg(r); return GUI.Button(r, text, button); }
    bool LBtn(string text, float w = 0) => w > 0 ? GUILayout.Button(text, button, GUILayout.Width(w), GUILayout.Height(32)) : GUILayout.Button(text, button, GUILayout.Height(32));

    void Bar(Rect r, float f, Color c)
    {
        GUI.DrawTexture(r, Art.Tex(new Color(0, 0, 0, 0.5f)));
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(f), r.height), Art.Tex(c));
    }

    bool ToGui(Vector3 world, out Vector2 p)
    {
        var sp = G.cam.Cam.WorldToScreenPoint(world);
        p = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
        return sp.z > 0;
    }

    Rect Center(float w, float h) => new Rect((VW - w) / 2, (VH - h) / 2, w, h);

    // main ------------------------------------------------------------------
    void OnGUI()
    {
        if (G == null || G.player == null) return;
        Init();
        if (Repaint) uiRects.Clear();
        s = Screen.height / VH;
        VW = Screen.width / s;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1));

        if (G.cutscene.Playing) { DrawCutscene(); return; }

        DrawWorldMarkers();
        DrawHUD();
        DrawToasts();
        if (G.player.dead) GUI.Label(new Rect(0, VH / 2 - 40, VW, 80), "Knocked out...\nwaking up at camp", big);
        if (win != Win.None) DrawWindow();
        if (G.ads.Showing) DrawAd();
    }

    void DrawCutscene()
    {
        GUI.DrawTexture(new Rect(0, 0, VW, 90), Art.Tex(Color.black));
        GUI.DrawTexture(new Rect(0, VH - 120, VW, 120), Art.Tex(Color.black));
        if (G.cutscene.Line != null) GUI.Label(new Rect(40, VH - 110, VW - 80, 80), G.cutscene.Line, big);
        GUI.Label(new Rect(VW - 220, VH - 30, 210, 24), "tap / space to skip", tiny);
    }

    void DrawWorldMarkers()
    {
        // floating numbers
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            var pt = popups[i];
            float age = Time.time - pt.t;
            if (age > 1.1f) { popups.RemoveAt(i); continue; }
            if (!ToGui(pt.pos + Vector3.up * age * 1.2f, out var p)) continue;
            var st = new GUIStyle(center) { fontSize = 16, fontStyle = FontStyle.Bold };
            st.normal.textColor = new Color(pt.c.r, pt.c.g, pt.c.b, 1f - age / 1.1f);
            GUI.Label(new Rect(p.x - 60, p.y - 12, 120, 24), pt.text, st);
        }

        // enemy health bars
        foreach (var e in Enemy.All)
        {
            if (e.hp >= e.maxHp) continue;
            if (!ToGui(e.transform.position + Vector3.up * 1.9f, out var p)) continue;
            Bar(new Rect(p.x - 25, p.y, 50, 6), e.hp / e.maxHp, e.IsMutant ? new Color(0.75f, 0.4f, 1f) : new Color(1f, 0.35f, 0.3f));
        }

        // survivors waiting for help get a "!"
        foreach (var sv in G.survivors)
        {
            if (sv.Save.state != 0) continue;
            if (Vector3.Distance(sv.transform.position, G.player.transform.position) > 30f) continue;
            if (!ToGui(sv.transform.position + Vector3.up * 2.3f, out var p)) continue;
            var st = new GUIStyle(big);
            st.normal.textColor = new Color(1f, 0.85f, 0.2f);
            GUI.Label(new Rect(p.x - 20, p.y - 20 + Mathf.Sin(Time.time * 4f) * 4f, 40, 40), "!", st);
        }

        // quest marker
        var q = G.quests.Current;
        var tgt = q != null && q.target != null ? q.target() : null;
        if (tgt.HasValue)
        {
            float dist = Vector3.Distance(tgt.Value, G.player.transform.position);
            if (dist > 3f)
            {
                bool front = ToGui(tgt.Value + Vector3.up * 2.5f, out var p);
                if (!front) p = new Vector2(VW - p.x, VH - p.y);
                bool off = !front || p.x < 30 || p.x > VW - 30 || p.y < 30 || p.y > VH - 30;
                p.x = Mathf.Clamp(p.x, 30, VW - 30);
                p.y = Mathf.Clamp(p.y, 60, VH - 40);
                var st = new GUIStyle(center) { fontSize = 15, fontStyle = FontStyle.Bold };
                st.normal.textColor = new Color(1f, 0.9f, 0.3f);
                GUI.DrawTexture(new Rect(p.x - 14, p.y - 14, 28, 28), Art.Circle, ScaleMode.StretchToFill, true, 0, new Color(0.9f, 0.6f, 0.1f, 0.9f), 0, 0);
                GUI.Label(new Rect(p.x - 14, p.y - 14, 28, 28), off ? ">" : "!", st);
                GUI.Label(new Rect(p.x - 40, p.y + 14, 80, 20), Mathf.RoundToInt(dist) + "m", st);
            }
        }
    }

    void DrawHUD()
    {
        var S = G.S;
        var p = G.player;

        // top-left: health + resources (only the ones you've discovered)
        int rows = 0;
        for (int i = 0; i < Data.ResCount; i++) if (S.discovered[i]) rows++;
        float h = 80 + rows * 22 + 54;
        Panel(new Rect(10, 10, 270, h));
        GUI.Label(new Rect(20, 14, 250, 20), $"Health  {Mathf.CeilToInt(p.health)}/{p.maxHealth:0}", small);
        Bar(new Rect(20, 36, 250, 12), p.health / p.maxHealth, Color.Lerp(new Color(0.9f, 0.3f, 0.25f), new Color(0.35f, 0.85f, 0.4f), p.health / p.maxHealth));
        GUI.Label(new Rect(20, 54, 250, 20), $"Backpack  {G.CarriedCount}/{S.backpackCap}" + (G.BagFull ? "  <color=#ff8080>FULL</color>" : ""), small);
        float y = 78;
        for (int i = 0; i < Data.ResCount; i++)
        {
            if (!S.discovered[i]) continue;
            GUI.DrawTexture(new Rect(22, y + 4, 12, 12), Art.Tex(Data.ResColors[i]));
            GUI.Label(new Rect(42, y, 230, 22), $"{Data.ResNames[i]}  <b>{S.carried[i]}</b>   <color=#bbbbbb>camp: {S.stored[i]}</color>", small);
            y += 22;
        }
        if (rows == 0) { GUI.Label(new Rect(22, y, 240, 22), "<color=#bbbbbb>(nothing discovered yet)</color>", small); y += 22; }

        // weapon + heal line
        var w = Data.Weapon(p.Weapon);
        string ammo = w.ranged ? $" ({S.items[(int)w.ammo]})" : "";
        int heals = 0;
        foreach (var it in Data.Heals) heals += S.items[(int)it];
        GUI.Label(new Rect(20, y + 4, 250, 22), $"<b>{Data.Name(p.Weapon)}</b>{ammo}   <color=#bbbbbb>[Q] swap</color>", small);
        GUI.Label(new Rect(20, y + 26, 250, 22), $"Food/meds: {heals}   <color=#bbbbbb>[F] heal</color>", small);

        // top-center: zone + clock
        Panel(new Rect(VW / 2 - 130, 10, 260, 50));
        GUI.Label(new Rect(VW / 2 - 130, 12, 260, 24), World.ZoneNames[Mathf.Max(0, G.zones.Current)], new GUIStyle(center) { fontStyle = FontStyle.Bold });
        GUI.Label(new Rect(VW / 2 - 130, 34, 260, 22), G.dayNight.Clock, new GUIStyle(center) { fontSize = 13 });

        // top-right: coins + menu buttons
        float bx = VW - 10;
        string[] names = { "Menu", "Shop", "Map", "Build", "Bag" };
        Win[] wins = { Win.Pause, Win.Shop, Win.Map, Win.Build, Win.Inventory };
        for (int i = 0; i < names.Length; i++)
        {
            bx -= 72;
            if (Btn(new Rect(bx, 10, 68, 36), names[i])) Toggle(wins[i]);
        }
        Panel(new Rect(bx - 110, 10, 104, 36));
        GUI.Label(new Rect(bx - 104, 16, 100, 24), $"<color=#ffd84a><b>{S.coins}</b></color> gold", small);

        // quest tracker
        var q = G.quests.Current;
        if (q != null)
        {
            var qr = new Rect(VW - 330, 56, 320, 96);
            Panel(qr);
            GUI.Label(new Rect(qr.x + 10, qr.y + 6, 300, 24), "<color=#ffd27a><b>" + q.title + "</b></color>" + (G.S.quest == 9 ? $"  ({G.S.stepKills}/3)" : ""), label);
            GUI.Label(new Rect(qr.x + 10, qr.y + 30, 300, 64), q.hint, tiny);
        }

        // bottom: what you can do right here
        string prompt = null;
        if (p.focusInteract != null) prompt = (GameInput.UsingTouch ? "Use: " : "[E] ") + p.focusInteract.Prompt;
        else if (p.focusNode != null)
            prompt = (GameInput.UsingTouch ? "Hold Gather: " : "Hold Space / click: ") + (p.focusNode.berries ? "pick berries" : "gather " + Data.ResNames[(int)p.focusNode.res]);
        if (prompt != null)
        {
            var pr = new Rect(VW / 2 - 260, VH - (GameInput.UsingTouch ? 120 : 70), 520, 40);
            Panel(pr);
            GUI.Label(pr, prompt, center);
        }
        if (!GameInput.UsingTouch)
            GUI.Label(new Rect(10, VH - 26, VW, 22), "WASD move · mouse aim · click attack/gather · Space gather · E use · Q swap · F heal · I bag · B build · M map · G shop · F1 touch mode", tiny);
    }

    void DrawToasts()
    {
        float y = 160;
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            float age = Time.unscaledTime - toasts[i].t;
            if (age > 4f) { toasts.RemoveAt(i); continue; }
            var st = new GUIStyle(center) { fontStyle = FontStyle.Bold };
            st.normal.textColor = new Color(1, 1, 1, Mathf.Clamp01(4f - age));
            GUI.DrawTexture(new Rect(VW / 2 - 250, y, 500, 28), Art.Tex(new Color(0, 0, 0, 0.45f * Mathf.Clamp01(4f - age))));
            GUI.Label(new Rect(VW / 2 - 250, y, 500, 28), toasts[i].text, st);
            y += 32;
        }
    }

    void DrawAd()
    {
        GUI.DrawTexture(new Rect(0, 0, VW, VH), Art.Tex(new Color(0.05f, 0.05f, 0.08f, 0.97f)));
        GUI.Label(new Rect(0, VH / 2 - 80, VW, 40), G.ads.ShowingRewarded ? "REWARDED AD" : "ADVERTISEMENT", big);
        GUI.Label(new Rect(0, VH / 2 - 30, VW, 30), "(placeholder - plug in Unity LevelPlay / Unity Ads here)", center);
        GUI.Label(new Rect(0, VH / 2 + 10, VW, 30), $"closes in {Mathf.CeilToInt(G.ads.TimeLeft)}", center);
        if (!G.S.adFree && !G.ads.ShowingRewarded) GUI.Label(new Rect(0, VH / 2 + 50, VW, 30), "Tired of ads? Grab the Ad-Free Pass in the Shop.", tiny);
    }

    // windows ---------------------------------------------------------------
    void DrawWindow()
    {
        float w = 660, h = 540;
        if (win == Win.Note || win == Win.Offline || win == Win.Pause || win == Win.Customize) { w = 520; h = 420; }
        var r = Center(w, h);
        Panel(new Rect(0, 0, VW, VH)); // blocks clicks behind it
        GUI.DrawTexture(new Rect(0, 0, VW, VH), Art.Tex(new Color(0, 0, 0, 0.35f)));
        GUI.Box(r, GUIContent.none, box);
        GUI.Box(r, GUIContent.none, box);
        if (win != Win.Offline && win != Win.Customize && GUI.Button(new Rect(r.xMax - 44, r.y + 8, 36, 32), "X", button)) { win = Win.None; return; }

        GUILayout.BeginArea(new Rect(r.x + 18, r.y + 12, r.width - 70, 40));
        GUILayout.Label(WindowTitle(), title);
        GUILayout.EndArea();
        GUILayout.BeginArea(new Rect(r.x + 18, r.y + 52, r.width - 36, r.height - 64));
        switch (win)
        {
            case Win.Inventory: DrawInventory(); break;
            case Win.Craft: DrawCraftList(craftStation); break;
            case Win.Survivor: DrawSurvivor(); break;
            case Win.Note: DrawNote(); break;
            case Win.Map: DrawMap(); break;
            case Win.Build: DrawBuild(); break;
            case Win.Shop: DrawShop(); break;
            case Win.Pause: DrawPause(); break;
            case Win.Customize: DrawCustomize(); break;
            case Win.Offline: DrawOffline(); break;
        }
        GUILayout.EndArea();
    }

    string WindowTitle()
    {
        switch (win)
        {
            case Win.Inventory: return "Backpack";
            case Win.Craft: return craftTitle;
            case Win.Survivor: return survivor != null ? survivor.displayName : "";
            case Win.Note: return noteTitle;
            case Win.Map: return "Map";
            case Win.Build: return "Build (camp decor)";
            case Win.Shop: return "Shop";
            case Win.Pause: return "Paused";
            case Win.Customize: return "Create your survivor";
            case Win.Offline: return "Welcome back!";
        }
        return "";
    }

    void DrawInventory()
    {
        var S = G.S;
        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label("<b>Resources</b>  (backpack / camp storage, skill level)", label);
        for (int i = 0; i < Data.ResCount; i++)
        {
            if (!S.discovered[i]) continue;
            GUILayout.Label($"  {Data.ResNames[i]}: {S.carried[i]} / {S.stored[i]}   skill Lv {G.Level((Res)i)}", small);
        }
        GUILayout.Label($"  Backpack capacity: {S.backpackCap} (upgrade at the Workbench)", tiny);

        GUILayout.Space(8);
        GUILayout.Label("<b>Tools</b>  (used automatically)", label);
        bool anyTool = false;
        foreach (var t in new[] { Item.StoneAxe, Item.StonePickaxe, Item.MetalAxe, Item.MetalPickaxe })
            if (G.Has(t)) { GUILayout.Label("  " + Data.Name(t), small); anyTool = true; }
        if (!anyTool) GUILayout.Label("  none yet - craft some at the Workbench", tiny);

        GUILayout.Space(8);
        GUILayout.Label("<b>Weapons</b>", label);
        foreach (var wpn in Data.Weapons)
        {
            if (wpn != Item.None && !G.Has(wpn)) continue;
            GUILayout.BeginHorizontal();
            var info = Data.Weapon(wpn);
            string extra = info.ranged ? $"  ammo: {S.items[(int)info.ammo]}" : wpn == Item.CrystalBlade ? "  (hurts mutants fully)" : "  (weak vs mutants)";
            GUILayout.Label($"  {Data.Name(wpn)}  dmg {info.dmg:0}{extra}", small, GUILayout.Width(420));
            if (G.player.Weapon == wpn) GUILayout.Label("equipped", good);
            else if (LBtn("Equip", 90)) G.player.SelectWeapon(wpn);
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>Special items</b>", label);
        foreach (var it in Data.Heals)
        {
            if (!G.Has(it)) continue;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"  {Data.Name(it)} x{S.items[(int)it]}  (+{Data.Heal(it)} HP)", small, GUILayout.Width(420));
            if (LBtn("Use", 90))
            {
                if (G.player.health >= G.player.maxHealth) Toast("Already at full health");
                else { S.items[(int)it]--; G.player.Heal(Data.Heal(it)); }
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(8);
        GUILayout.Label("<b>Journal</b>", label);
        bool anyNote = false;
        foreach (var n in FindObjectsByType<NotePickup>(FindObjectsSortMode.None))
        {
            if (!G.HasFlag(n.id)) continue;
            anyNote = true;
            if (LBtn("Read: " + n.title)) OpenNote(n.title, n.body);
        }
        if (!anyNote) GUILayout.Label("  no notes found yet", tiny);
        GUILayout.EndScrollView();
    }

    void DrawCraftList(StationType st)
    {
        var job = G.JobAt(st);
        if (job != null)
        {
            var jr = Data.Recipes[job.recipe];
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Crafting <b>{jr.name}</b> - {Mathf.CeilToInt(GameManager.Remaining(job))}s left", label, GUILayout.Width(380));
            if (LBtn($"Finish now ({GameManager.SkipCost(job)} gold)", 200)) G.Skip(job);
            GUILayout.EndHorizontal();
            GUILayout.Space(6);
        }
        GUILayout.Label("<color=#bbbbbb>Uses camp storage first, then your backpack. Simple items are instant; special items take time.</color>", tiny);
        scroll = GUILayout.BeginScrollView(scroll);
        for (int i = 0; i < Data.Recipes.Count; i++)
        {
            var r = Data.Recipes[i];
            if (r.station != st) continue;
            if (r.show != null && !r.show()) continue;
            bool owned = r.single && r.item != Item.None && G.Has(r.item);
            bool afford = G.CanAfford(r.cost);
            GUILayout.BeginHorizontal(box);
            GUILayout.BeginVertical(GUILayout.Width(440));
            GUILayout.Label($"<b>{r.name}</b>  <color=#bbbbbb>{(r.time > 0 ? r.time + "s" : "instant")}</color>", label);
            GUILayout.Label(Data.CostText(r.cost), afford ? good : bad);
            GUILayout.EndVertical();
            GUI.enabled = !owned && afford;
            if (LBtn(owned ? "Owned" : "Craft", 120)) G.Craft(i);
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
    }

    void DrawSurvivor()
    {
        var sv = survivor;
        if (sv == null) { win = Win.None; return; }
        var save = sv.Save;

        if (save.state == 0)
        {
            foreach (var l in sv.intro) GUILayout.Label("\"" + l + "\"", label);
            GUILayout.Space(10);
            GUILayout.Label("<b>Task:</b> " + sv.taskText, label);
            bool met = sv.taskMet();
            GUILayout.Label(met ? "You have what they need!" : "You don't have it yet.", met ? good : bad);
            if (!sv.special) GUILayout.Label($"Camp beds: {G.UsedHousing}/{G.HousingSlots}", tiny);
            GUILayout.Space(10);
            GUI.enabled = met;
            if (LBtn("Give it to " + sv.displayName, 260) && sv.TryRecruit()) { }
            GUI.enabled = true;
            return;
        }

        if (sv.special)
        {
            if (save.state == 1)
            {
                string stationName = sv.station == StationType.Gunsmith ? "Gunsmith Stand" : "Workshop";
                GUILayout.Label($"\"Thanks, friend. Build me a {stationName} at your camp and I'll move in and set up shop.\"", label);
                return;
            }
            GUILayout.Label(sv.station == StationType.Gunsmith ? "\"What can I make for you?\"" : "\"Let's build something incredible.\"", label);
            DrawCraftList(sv.station);
            return;
        }

        // worker management
        GUILayout.Label(sv.robot ? "Beep boop. Ready to work." : "\"What should I work on, boss?\"", label);
        GUILayout.Label(save.assigned >= 0 ? $"Currently gathering: <b>{Data.ResNames[save.assigned]}</b>" : "Not assigned yet.", small);
        GUILayout.Space(6);
        GUILayout.Label("Assign to (units per minute):", small);
        for (int i = 0; i < Data.ResCount; i++)
        {
            if (!G.S.discovered[i]) continue;
            GUI.enabled = save.assigned != i;
            if (LBtn($"{Data.ResNames[i]}  ({sv.RatePerMin(i):0.#}/min)")) sv.Assign(i);
            GUI.enabled = true;
        }
        if (save.assigned >= 0 && LBtn("Take a break (unassign)")) sv.Assign(-1);

        GUILayout.Space(10);
        GUILayout.Label($"<b>All workers</b> - level {G.S.workerLevel}, offline gathering up to {G.OfflineCapSeconds / 3600f:0}h" + (G.Boosted ? "  <color=#7CFC00>BOOSTED x2</color>" : ""), small);
        var cost = Data.C(wood: 15 * G.S.workerLevel, scrap: 10 * G.S.workerLevel);
        GUILayout.BeginHorizontal();
        GUI.enabled = G.CanAfford(cost);
        if (LBtn($"Upgrade workers ({Data.CostText(cost)})", 380)) { G.Pay(cost); G.S.workerLevel++; Toast("Workers upgraded! They gather faster now."); }
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (LBtn("Boost x2 for 10 min (30 gold)", 300))
        {
            if (G.S.coins >= 30) { G.S.coins -= 30; G.Boost(10); } else { Toast("Not enough gold"); Open(Win.Shop); }
        }
        if (Ads.Platform && LBtn("Watch ad: boost 5 min", 240)) { win = Win.None; G.ads.Rewarded(() => G.Boost(5)); }
        GUILayout.EndHorizontal();
    }

    void DrawNote()
    {
        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label(noteBody, label);
        GUILayout.EndScrollView();
        if (LBtn("Close")) win = Win.None;
    }

    void DrawMap()
    {
        bool canTravel = G.Built("radio");
        GUILayout.Label(canTravel ? "Tap a zone to travel there instantly." : "<color=#bbbbbb>Rebuild the Radio Mast at camp to unlock fast travel.</color>", small);
        var area = new Rect(0, 30, 400, 420);
        for (int z = 2; z >= 0; z--)
        {
            var zr = new Rect(area.x + 20, area.y + (2 - z) * 140, 360, 130);
            bool unlocked = G.S.zonesUnlocked > z;
            Color[] cols = { new Color(0.55f, 0.78f, 0.35f), new Color(0.3f, 0.55f, 0.3f), new Color(0.55f, 0.55f, 0.6f) };
            GUI.DrawTexture(zr, Art.Tex(unlocked ? cols[z] : new Color(0.25f, 0.25f, 0.25f)));
            GUI.Label(new Rect(zr.x + 10, zr.y + 8, 340, 24), "<b>" + World.ZoneNames[z] + "</b>" + (unlocked ? "" : "  (locked)"), label);
            if (z == 0) GUI.DrawTexture(new Rect(zr.x + zr.width / 2 - 20, zr.yMax - 50, 40, 40), Art.Circle, ScaleMode.StretchToFill, true, 0, new Color(0.85f, 0.65f, 0.35f), 0, 0);
            if (z == 2 && unlocked) GUI.DrawTexture(new Rect(zr.x + zr.width / 2 - 12, zr.y + 30, 24, 24), Art.Circle, ScaleMode.StretchToFill, true, 0, Models.Crystal, 0, 0);
            GUI.enabled = canTravel && unlocked;
            if (GUI.Button(new Rect(zr.xMax - 110, zr.yMax - 40, 100, 32), "Travel", button))
            {
                G.player.Teleport(World.ZoneEntry(z));
                win = Win.None;
            }
            GUI.enabled = true;
        }
        // player dot
        var pp = G.player.transform.position;
        float fx = Mathf.InverseLerp(-World.HalfW, World.HalfW, pp.x), fz = Mathf.InverseLerp(0, World.ZoneLen * 3, pp.z);
        GUI.DrawTexture(new Rect(area.x + 20 + fx * 360 - 7, area.y + (1 - fz) * 410 - 7, 14, 14), Art.Circle, ScaleMode.StretchToFill, true, 0, Color.white, 0, 0);
        GUI.Label(new Rect(430, 60, 190, 300), "<b>Legend</b>\nwhite dot = you\nbrown = your camp\npurple = the crater\n\nZones open as you\nfollow the story.", small);
    }

    void DrawBuild()
    {
        bool inCamp = G.world.CanPlaceDecor(G.player.transform.position + G.player.aimDir * 2f);
        GUILayout.Label(inCamp ? "Places the item in front of you." : "<color=#ff9090>Stand inside your camp (the dirt circle) to build.</color>", small);
        GUILayout.Label("<color=#bbbbbb>Big buildings (houses, stations) are rebuilt from the ruins around camp - walk up and press E.</color>", tiny);
        GUILayout.Space(6);
        for (int i = 0; i < Data.DecorNames.Length; i++)
        {
            var c = Data.DecorCosts[i];
            GUILayout.BeginHorizontal(box);
            GUILayout.BeginVertical(GUILayout.Width(440));
            GUILayout.Label("<b>" + Data.DecorNames[i] + "</b>" + (i == 0 ? "  <color=#bbbbbb>(heals you nearby)</color>" : i == 2 ? "  <color=#bbbbbb>(lights up at night)</color>" : ""), label);
            GUILayout.Label(Data.CostText(c), G.CanAfford(c) ? good : bad);
            GUILayout.EndVertical();
            GUI.enabled = inCamp && G.CanAfford(c);
            if (LBtn("Place", 120))
            {
                G.Pay(c);
                Vector3 pos = G.player.transform.position + G.player.aimDir * 2f;
                pos = new Vector3(Mathf.Round(pos.x), 0, Mathf.Round(pos.z));
                float rot = Mathf.Round(Quaternion.LookRotation(G.player.aimDir).eulerAngles.y / 90f) * 90f;
                G.world.SpawnDecor(i, pos, rot, true);
                Toast(Data.DecorNames[i] + " placed!");
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
    }

    // placeholder store: every "purchase" just grants the item. hook Unity IAP into Buy() later.
    void Buy(string what, Action grant)
    {
        grant();
        Toast("Purchased (test): " + what);
    }

    void DrawShop()
    {
        var S = G.S;
        GUILayout.Label($"You have <color=#ffd84a><b>{S.coins}</b></color> gold coins.   <color=#bbbbbb>(test store - nothing is charged)</color>", label);
        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label("<b>Gold coins</b>", label);
        GUILayout.BeginHorizontal();
        if (LBtn("100 gold - $0.99")) Buy("100 gold", () => S.coins += 100);
        if (LBtn("550 gold - $4.99")) Buy("550 gold", () => S.coins += 550);
        if (LBtn("1200 gold - $9.99")) Buy("1200 gold", () => S.coins += 1200);
        GUILayout.EndHorizontal();
        if (Ads.Platform && LBtn("Watch an ad: +10 gold")) { win = Win.None; G.ads.Rewarded(() => { S.coins += 10; Toast("+10 gold"); }); }

        GUILayout.Space(8);
        GUILayout.Label("<b>Packs & passes</b>", label);
        GUI.enabled = !G.HasFlag("starter");
        if (LBtn(G.HasFlag("starter") ? "Starter Pack (owned)" : "Starter Pack - $1.99: 200 gold + 30 Wood/Stone, 15 Scrap/Fiber"))
            Buy("Starter Pack", () =>
            {
                G.SetFlag("starter"); S.coins += 200;
                G.AddStored(Res.Wood, 30); G.AddStored(Res.Stone, 30); G.AddStored(Res.Scrap, 15); G.AddStored(Res.Fiber, 15);
            });
        GUI.enabled = !S.adFree;
        if (LBtn(S.adFree ? "Ad-Free Pass (owned)" : "Ad-Free Pass - $2.99 (removes forced ads on mobile)")) Buy("Ad-Free Pass", () => S.adFree = true);
        GUI.enabled = true;

        GUILayout.Space(8);
        GUILayout.Label("<b>Spend gold</b>", label);
        if (LBtn("Resource Crate - 40 gold: +25 Wood, +25 Stone, +10 Scrap, +15 Fiber (to camp)"))
        {
            if (S.coins < 40) Toast("Not enough gold");
            else { S.coins -= 40; G.AddStored(Res.Wood, 25); G.AddStored(Res.Stone, 25); G.AddStored(Res.Scrap, 10); G.AddStored(Res.Fiber, 15); Toast("Crate delivered to camp!"); }
        }
        if (LBtn("Worker Boost x2 for 10 min - 30 gold"))
        {
            if (S.coins < 30) Toast("Not enough gold"); else { S.coins -= 30; G.Boost(10); }
        }
        bool hasGold = G.HasFlag("goldoutfit");
        if (LBtn(hasGold ? "Golden Outfit (owned - pick it in Customize)" : "Golden Outfit (cosmetic) - 80 gold") && !hasGold)
        {
            if (S.coins < 80) Toast("Not enough gold");
            else { S.coins -= 80; G.SetFlag("goldoutfit"); S.shirt = Models.GoldShirt; G.player.BuildModel(); Toast("Looking shiny!"); }
        }
        GUILayout.EndScrollView();
    }

    void DrawPause()
    {
        if (LBtn("Resume")) win = Win.None;
        if (LBtn("Customize character")) Open(Win.Customize);
        if (LBtn(GameInput.simulateTouch ? "Touch controls: ON" : "Touch controls: OFF")) GameInput.simulateTouch = !GameInput.simulateTouch;
        if (LBtn("Save game")) { G.Save(); Toast("Saved!"); }
        GUILayout.Space(10);
        if (!confirmNew) { if (LBtn("New game (deletes save)")) confirmNew = true; }
        else
        {
            GUILayout.Label("<color=#ff9090>Are you sure? All progress will be lost.</color>", label);
            GUILayout.BeginHorizontal();
            if (LBtn("Yes, start over")) { win = Win.None; G.NewGame(); }
            if (LBtn("Cancel")) confirmNew = false;
            GUILayout.EndHorizontal();
        }
        if (LBtn("Quit")) { G.Save(); Application.Quit(); }
    }

    void DrawCustomize()
    {
        var S = G.S;
        int shirts = G.HasFlag("goldoutfit") ? Models.Shirts.Length : Models.Shirts.Length - 1;
        Row("Skin", ref S.skin, Models.Skins.Length);
        Row("Shirt", ref S.shirt, shirts);
        Row("Pants", ref S.pants, Models.Pants.Length);
        Row("Hair", ref S.hair, Models.Hairs.Length);
        GUILayout.Space(16);
        if (LBtn("Done")) { G.SetFlag("customized"); win = Win.None; }
    }

    void Row(string name, ref int v, int count)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(name, label, GUILayout.Width(120));
        if (LBtn("<", 60)) { v = (v - 1 + count) % count; G.player.BuildModel(); }
        GUILayout.Label($"{v % count + 1} / {count}", center, GUILayout.Width(100));
        if (LBtn(">", 60)) { v = (v + 1) % count; G.player.BuildModel(); }
        GUILayout.EndHorizontal();
    }

    void DrawOffline()
    {
        var t = TimeSpan.FromSeconds(offlineSecs);
        GUILayout.Label($"You were away for {(int)t.TotalHours}h {t.Minutes}m. Your workers gathered:", label);
        for (int i = 0; i < Data.ResCount; i++) if (offline[i] > 0) GUILayout.Label($"   +{offline[i]} {Data.ResNames[i]}", good);
        GUILayout.Space(14);
        if (LBtn("Collect")) { Collect(1); }
        if (Ads.Platform && LBtn("Watch an ad to collect x2"))
        {
            var got = offline;
            win = Win.None;
            G.ads.Rewarded(() => { for (int i = 0; i < Data.ResCount; i++) if (got[i] > 0) G.AddStored((Res)i, got[i] * 2); Toast("Collected x2!"); });
        }
    }

    void Collect(int mult)
    {
        for (int i = 0; i < Data.ResCount; i++) if (offline[i] > 0) G.AddStored((Res)i, offline[i] * mult);
        win = Win.None;
        Toast("Resources added to camp storage");
    }
}
