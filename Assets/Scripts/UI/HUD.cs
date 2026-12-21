using System;
using System.Collections.Generic;
using UnityEngine;

// all the UI, drawn with IMGUI (zero scene setup). rounded cards, cozy palette.
public partial class HUD : MonoBehaviour
{
    public enum Win { None, Inventory, Craft, Survivor, Note, Map, Build, Shop, Pause, Customize, Offline, Building, Journal, Tasks, Settings, Dev, Plant, Trade, Envoy, Storm, Collection, NewGamePlus, Feedback, Chest }
    public Win win;

    // a quick fade to black and back, with something happening in the dark (going into a cave)
    float fadeA; int fadeDir; System.Action fadeMid;
    // two fades at once (say, the Storm sending you home while a door fades you somewhere) used to drop the first
    // one's action - the one that revives you and ends the Storm. Now both run in the dark (v0.24)
    public void FadeThrough(System.Action mid) { if (fadeDir == 1 && fadeMid != null) fadeMid += mid; else fadeMid = mid; fadeDir = 1; }
    void UpdateFade()
    {
        if (fadeDir == 0) return;
        fadeA = Mathf.Clamp01(fadeA + fadeDir * Time.unscaledDeltaTime / 0.3f);
        if (fadeDir == 1 && fadeA >= 1f) { var m = fadeMid; fadeMid = null; m?.Invoke(); G.cam.Snap(); fadeDir = -1; }
        else if (fadeDir == -1 && fadeA <= 0f) fadeDir = 0;
    }

    public bool Modal => win != Win.None || (G.ads != null && G.ads.Showing) || fadeDir != 0;
    public Survivor TalkingTo => win == Win.Survivor ? survivor : null;

    GameManager G => GameManager.I;

    // palette
    public static readonly Color PanelC = new Color(0.17f, 0.135f, 0.11f, 0.93f), Panel2 = new Color(0.25f, 0.205f, 0.165f, 0.96f), Line = new Color(1, 1, 1, 0.08f),
        Cream = new Color(1f, 0.96f, 0.88f), Muted = new Color(0.8f, 0.72f, 0.62f), Accent = new Color(0.96f, 0.64f, 0.26f),
        Good = new Color(0.5f, 0.82f, 0.45f), Bad = new Color(0.93f, 0.4f, 0.33f), Gold = new Color(1f, 0.83f, 0.38f),
        Blue = new Color(0.38f, 0.68f, 0.92f), Purple = new Color(0.72f, 0.45f, 1f), ShadowC = new Color(0, 0, 0, 0.35f),
        Dim = new Color(0.36f, 0.31f, 0.26f), GoldBtn = new Color(0.85f, 0.6f, 0.15f);

    class Toaster { public string text; public float t; }
    class PopupText { public Vector3 pos; public string text, key; public Color c; public float t; public int n; }
    readonly List<Toaster> toasts = new List<Toaster>();
    readonly List<PopupText> popups = new List<PopupText>();
    readonly List<Rect> uiRects = new List<Rect>();
    readonly Dictionary<string, float> onceTimes = new Dictionary<string, float>();

    StationType craftStation;
    string craftTitle, buildingId;
    Survivor survivor;
    string noteTitle, noteBody, talkReply;
    int[] offline;
    float offlineSecs, hurt, openedAt, playTime;
    bool confirmNew, showHelp = true, dailyShown;
    int tab;
    Vector2 scroll;

    float s, VW, VH = 720f;
    bool init;
    GUIStyle h1, h2, body, small, tiny, centerS, bigS;

    // public api ------------------------------------------------------------
    public void Toast(string msg)
    {
        toasts.Add(new Toaster { text = msg, t = Time.unscaledTime });
        if (toasts.Count > 4) toasts.RemoveAt(0);
    }

    public void ToastOnce(string msg)
    {
        if (onceTimes.TryGetValue(msg, out float t) && Time.unscaledTime - t < 3f) return;
        onceTimes[msg] = Time.unscaledTime;
        Toast(msg);
    }

    public void Popup(Vector3 pos, string text, Color c)
    {
        popups.Add(new PopupText { pos = pos + Vector3.up * 2f + Cosmetic.InsideUnitSphere * 0.3f, text = text, c = c, t = Time.time });
    }

    // v0.43: "+1 Wood" again and again becomes one "+4 Wood" that bumps each time it grows
    // (v0.44: the count carries on for 2.2 s, not 0.9 s: by hand a swing takes up to 1.8 s, so early on it never added up)
    string runKey; int runN; float runT = -9f;
    public void PopupAdd(Vector3 pos, string name, Color c)
    {
        bool goingOn = runKey == name && Time.time - runT < 2.2f;
        runN = goingOn ? runN + 1 : 1; runKey = name; runT = Time.time;
        foreach (var pt in popups)
            if (pt.key == name && goingOn)
            {
                pt.n = runN; pt.text = "+" + pt.n + " " + name; pt.t = Time.time; pt.pos = pos + Vector3.up * 2f; pt.c = c;
                return;
            }
        popups.Add(new PopupText { pos = pos + Vector3.up * 2f + Cosmetic.InsideUnitSphere * 0.3f, text = "+" + runN + " " + name, key = name, n = runN, c = c, t = Time.time });
    }

    public bool HasPopup(string text) => popups.Exists(p => p.text == text);
    public float Bonking => bonk;
    // v0.43: the backpack row shakes and goes red with a bonk when there's no room
    float bonk, lastBonk = -9f;
    public void BagBonk()
    {
        bonk = 1f;
        if (Time.unscaledTime - lastBonk > 0.35f) { Sfx.Play(Sfx.Bonk, 0.5f); lastBonk = Time.unscaledTime; }
    }
    // and each resource count pops a little when it goes up
    int[] lastCarried;
    float[] bump;

    public void Hurt() { hurt = 1f; }

    public void Open(Win w)
    {
        win = w; scroll = Vector2.zero; confirmNew = false; tab = 0; talkReply = null; openedAt = Time.unscaledTime; Sfx.Play(Sfx.Whoosh, 0.35f);
        if (w == Win.Map) G.SetFlag("tut_map_open");
        if (w == Win.Journal) G.SetFlag("tut_journal_open");
    }
    public void OpenCraft(StationType st, string t) { craftStation = st; craftTitle = t; Open(Win.Craft); }
    public void OpenSurvivor(Survivor sv) { survivor = sv; Open(Win.Survivor); }
    public void OpenNote(string t, string b) { noteTitle = t; noteBody = b; Open(Win.Note); }
    public void OpenBuilding(string id) { buildingId = id; Open(Win.Building); }
    public void ShowOffline(int[] got, float secs) { offline = got; offlineSecs = secs; Open(Win.Offline); }

    // screenPos = pixels, bottom-left origin (like Input.mousePosition)
    public bool PointerOverUI(Vector2 screenPos)
    {
        if (Modal) return true;
        var p = new Vector2(screenPos.x, Screen.height - screenPos.y);
        foreach (var r in uiRects) if (r.Contains(p)) return true;
        return false;
    }

    void Update()
    {
        playTime += Time.unscaledDeltaTime;
        UpdateFade();
        hurt = Mathf.Max(0, hurt - Time.deltaTime * 2.5f);
        bonk = Mathf.Max(0, bonk - Time.unscaledDeltaTime * 2.2f);
        if (G != null && G.S != null)
        {
            var cur = G.S.carried;
            if (lastCarried == null || lastCarried.Length != cur.Length) { lastCarried = (int[])cur.Clone(); bump = new float[cur.Length]; }
            for (int i = 0; i < cur.Length; i++)
            {
                if (cur[i] > lastCarried[i]) bump[i] = 1f;
                lastCarried[i] = cur[i];
                bump[i] = Mathf.Max(0, bump[i] - Time.unscaledDeltaTime * 4f);
            }
        }
        if (GameInput.Down(KeyCode.F1))
        {
            GameInput.simulateTouch = !GameInput.simulateTouch;
            Toast(GameInput.simulateTouch ? "Touch controls ON (mouse = finger)" : "Touch controls OFF");
        }
        if (G.cutscene.Playing || G.ads.Showing) return;
        if (BuildMode && UpdateBuild()) return;
        PadUpdate();
        if (win == Win.Feedback) { if (GameInput.Down(KeyCode.Escape)) Close(); return; } // typing: letters aren't shortcuts here
        if (GameInput.Down(KeyCode.F9) && (win == Win.None || win == Win.Pause)) { Open(Win.Dev); return; }
        if (win == Win.Dev) DevKeys();
        if (GameInput.Down(KeyCode.Escape)) { if (win != Win.None && win != Win.Offline) Close(); else if (win == Win.None) Open(Win.Pause); }
        // E closes whatever's open (same key you used to open it). Ignore the press that opened it.
        if (GameInput.Down(KeyCode.E) && win != Win.None && Time.unscaledTime - openedAt > 0.15f)
        {
            if (win == Win.Offline) Collect(1);
            else if (win == Win.Customize) { G.SetFlag("customized"); Close(); }
            else if (win != Win.Dev) Close();
            return;
        }
        if (win == Win.Customize || win == Win.Offline) return;
        if (GameInput.Down(KeyCode.I) || GameInput.Down(KeyCode.Tab)) Toggle(Win.Inventory);
        if (GameInput.Down(KeyCode.B)) Toggle(Win.Build);
        if (GameInput.Down(KeyCode.M)) Toggle(Win.Map);
        if (GameInput.Down(KeyCode.G)) Toggle(Win.Shop);
        if (GameInput.Down(KeyCode.J)) Toggle(Win.Journal);
        if (GameInput.Down(KeyCode.T)) Toggle(Win.Tasks);
        if (GameInput.Down(KeyCode.H)) showHelp = !showHelp;

        // first visit of the day: show the login calendar once
        if (!dailyShown && win == Win.None && !G.S.loginClaimed && playTime > 2f && G.HasFlag("customized"))
        {
            dailyShown = true;
            Open(Win.Tasks);
            tab = 2;
        }
    }

    void Toggle(Win w)
    {
        if (win == w) { Close(); return; }
        if (G.InArena && (w == Win.Map || w == Win.Build)) { ToastOnce("Not in the middle of the storm!"); return; }
        Open(w);
    }
    void Close() { win = Win.None; Sfx.Play(Sfx.Click); }

    // drawing primitives ----------------------------------------------------
    void Init()
    {
        if (init) return;
        init = true;
        Font f = null;
        try { f = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Helvetica Neue", "Roboto", "Arial" }, 16); } catch { }
        GUIStyle Mk(int size, bool bold, TextAnchor a = TextAnchor.UpperLeft)
        {
            var st = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal, alignment = a, wordWrap = true, richText = true, clipping = TextClipping.Overflow };
            if (f != null) st.font = f;
            Paint(st, Cream);
            st.padding = new RectOffset(0, 0, 0, 0);
            return st;
        }
        h1 = Mk(24, true); h2 = Mk(17, true); body = Mk(15, false); small = Mk(13, false); tiny = Mk(11, false);
        Paint(tiny, Muted);
        centerS = Mk(15, true, TextAnchor.MiddleCenter); bigS = Mk(28, true, TextAnchor.MiddleCenter);
    }

    bool Repaint => Event.current.type == EventType.Repaint;
    void Reg(Rect r) { if (Repaint) uiRects.Add(new Rect(r.x * s, r.y * s, r.width * s, r.height * s)); }

    static void RR(Rect r, Color c, float radius)
    {
        if (Event.current.type != EventType.Repaint || c.a <= 0) return;
        radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2f);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, radius);
    }

    static void Outline(Rect r, Color c, float w, float radius)
    {
        if (Event.current.type != EventType.Repaint) return;
        radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2f);
        GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, w, radius);
    }


    static void Dot(Vector2 c, float rad, Color col) { RR(new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2), col, rad); }

    // v0.36: a painted icon, centred on c, s across (false when there's no picture for it)
    static bool Pic(Vector2 c, float s, string key)
    {
        var t = Icons.Get(key);
        if (t == null) return false;
        GUI.DrawTexture(new Rect(c.x - s / 2, c.y - s / 2, s, s), t, ScaleMode.ScaleToFit, true, 0, GUI.color, 0, 0);
        return true;
    }

    static void ResIcon(Vector2 c, float rad, int res)
    {
        if (Pic(c, rad * 2.5f, Icons.Of((Res)res))) return;
        Dot(c, rad, Data.ResColors[res] * 0.7f + new Color(0, 0, 0, 0.3f));
        Dot(c + new Vector2(0, -rad * 0.12f), rad * 0.8f, Data.ResColors[res]);
        Dot(c + new Vector2(-rad * 0.3f, -rad * 0.35f), rad * 0.25f, new Color(1, 1, 1, 0.45f));
    }

    // IMGUI draws a label with its hover/active colours while the mouse is over it, so every state gets the same colour
    // (otherwise text under the cursor turns invisible)
    static void Paint(GUIStyle st, Color c)
    {
        st.normal.textColor = c;
        st.hover.textColor = c;
        st.active.textColor = c;
        st.focused.textColor = c;
        st.onNormal.textColor = c;
        st.onHover.textColor = c;
    }

    void Txt(Rect r, string t, GUIStyle st, Color? c = null, bool shadow = false)
    {
        var old = st.normal.textColor;
        var col = c ?? old;
        if (shadow)
        {
            Paint(st, new Color(0, 0, 0, 0.55f * col.a));
            GUI.Label(new Rect(r.x + 1, r.y + 1.5f, r.width, r.height), t, st);
        }
        Paint(st, col);
        GUI.Label(r, t, st);
        Paint(st, old);
    }

    void Bar(Rect r, float f, Color c)
    {
        f = Mathf.Clamp01(f);
        RR(r, new Color(0, 0, 0, 0.45f), r.height / 2);
        if (f <= 0) return;
        var fr = new Rect(r.x, r.y, Mathf.Max(r.height, r.width * f), r.height);
        RR(fr, c, r.height / 2);
        RR(new Rect(fr.x + 3, fr.y + 2, fr.width - 6, r.height * 0.3f), new Color(1, 1, 1, 0.22f), r.height * 0.15f);
    }

    bool under; // drawing the play screen beneath an open window: show it, but its buttons mustn't take the window's clicks
    bool Button(Rect r, string label, Color c, bool enabled = true, GUIStyle st = null)
    {
        Reg(r);
        bool pad = !under && PadButton(r);
        bool hover = enabled && r.Contains(Event.current.mousePosition);
        Color fill = !enabled ? new Color(0.35f, 0.32f, 0.3f, 0.9f) : hover ? Color.Lerp(c, Color.white, 0.15f) : c;
        RR(new Rect(r.x, r.y + 3, r.width, r.height), new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, (enabled ? 1f : 0.5f) * c.a), 10);
        RR(r, fill, 10);
        RR(new Rect(r.x + 4, r.y + 3, r.width - 8, r.height * 0.35f), new Color(1, 1, 1, enabled ? 0.15f : 0.05f), 8);
        Txt(r, label, st ?? centerS, enabled ? Color.white : new Color(1, 1, 1, 0.45f), enabled);
        if (under) return false;
        if ((GUI.Button(r, GUIContent.none, GUIStyle.none) || pad) && enabled) { Sfx.Play(Sfx.Click); clickedNow = true; return true; }
        return false;
    }

    bool Hit(Rect r)
    {
        if (under) return false;
        Reg(r);
        if (PadButton(r)) { Sfx.Play(Sfx.Click); return true; }
        if (r.Contains(Event.current.mousePosition)) RR(r, new Color(1, 1, 1, 0.06f), 12);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.Play(Sfx.Click); clickedNow = true; return true; }
        return false;
    }

    // a button inside GUILayout areas
    bool LBtn(string label, Color c, bool enabled = true, float w = 0, float h = 36)
    {
        Rect r = w > 0 ? GUILayoutUtility.GetRect(w, h, GUILayout.Width(w), GUILayout.Height(h)) : GUILayoutUtility.GetRect(10, h, GUILayout.ExpandWidth(true), GUILayout.Height(h));
        return Button(r, label, c, enabled);
    }

    Rect Row(float h)
    {
        var r = GUILayoutUtility.GetRect(10, h, GUILayout.ExpandWidth(true), GUILayout.Height(h));
        RR(r, Panel2, 12);
        GUILayout.Space(6);
        return r;
    }

    void Header(string t) { GUILayout.Space(4); GUILayout.Label(t.ToUpper(), tiny); GUILayout.Space(2); }
    void Line1(string t, GUIStyle st = null, Color? c = null) { Txt(GUILayoutUtility.GetRect(10, 22, GUILayout.ExpandWidth(true)), t, st ?? small, c); }

    bool ToGui(Vector3 world, out Vector2 p)
    {
        var sp = G.cam.Cam.WorldToScreenPoint(world);
        p = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
        return sp.z > 0;
    }

    Rect Center(float w, float h) => new Rect((VW - w) / 2, (VH - h) / 2, w, h);

    // cost chips: colored dot + amount, red when you don't have enough of that one
    float CostChips(float x, float y, int[] cost, Item needItem = Item.None, int needCount = 0, Item needItem2 = Item.None, int needCount2 = 0)
    {
        bool any = false;
        for (int i = 0; i < Data.ResCount; i++)
        {
            if (cost[i] <= 0) continue;
            any = true;
            bool ok = G.Total((Res)i) >= cost[i];
            string t = $"{cost[i]} {Data.ResNames[i]}";
            float w = 34 + t.Length * 7f;
            var r = new Rect(x, y, w, 24);
            RR(r, ok ? new Color(0.3f, 0.45f, 0.28f, 0.8f) : new Color(0.5f, 0.22f, 0.2f, 0.8f), 12);
            ResIcon(new Vector2(x + 13, y + 12), 7, i);
            Txt(new Rect(x + 25, y + 3, w - 26, 20), t, small, ok ? Cream : new Color(1f, 0.8f, 0.75f));
            TipThing(r, Chests.K((Res)i));
            x += w + 6;
        }
        x = ItemChip(x, y, needItem, needCount, ref any);
        x = ItemChip(x, y, needItem2, needCount2, ref any);
        if (!any) Txt(new Rect(x, y + 3, 100, 20), "free", small, Muted);
        return x;
    }

    float ItemChip(float x, float y, Item it, int n, ref bool any)
    {
        if (n <= 0) return x;
        any = true;
        bool ok = G.S.items[(int)it] >= n;
        string t = $"{n} {Data.Name(it)}";
        bool pic = Icons.Get(Icons.Of(it)) != null;
        float w = (pic ? 34 : 22) + t.Length * 7f;
        var cr = new Rect(x, y, w, 24);
        RR(cr, ok ? new Color(0.3f, 0.45f, 0.28f, 0.8f) : new Color(0.5f, 0.22f, 0.2f, 0.8f), 12);
        if (pic) Pic(new Vector2(x + 13, y + 12), 20, Icons.Of(it));
        Txt(new Rect(x + (pic ? 25 : 11), y + 3, w - 12, 20), t, small, ok ? Cream : new Color(1f, 0.8f, 0.75f));
        TipThing(cr, Chests.K(it));
        return x + w + 6;
    }

    // main ------------------------------------------------------------------
    // a click that changes the screen (a new tab, an item used up, a window closing) makes the rest of this pass
    // ask for different layout controls than Unity measured before the click. Unity then throws "Getting control N's
    // position..." / "Mismatched LayoutGroup". That's harmless, so end the pass cleanly instead (v0.24).
    bool clickedNow;
    void OnGUI()
    {
        clickedNow = false;
        TrackPress();
        under = false; // never carried over from an earlier event (an exception mid-draw would leave every button dead)
        try { DrawGui(); }
        catch (ArgumentException e) when (clickedNow && (e.Message.Contains("position in a group") || e.Message.StartsWith("GUILayout: Mismatched"))) { GUIUtility.ExitGUI(); }
    }

    void DrawGui()
    {
        if (G == null || G.player == null) return;
        Init();
        if (Repaint) uiRects.Clear();
        s = Screen.height / 720f * Settings.UiScale;
        VW = Screen.width / s;
        VH = Screen.height / s;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1));
        PadBeginGui();

        if (G.cutscene.Playing) { DrawCutscene(); return; }

        under = win != Win.None || G.ads.Showing;
        DrawVignette();
        DrawWorldMarkers();
        DrawHUD();
        if (G.InArena) DrawArenaHud(); else { DrawQuestMarker(); DrawWaypoint(); }
        if (Settings.ShowFps) Txt(new Rect(VW - 96, VH - 22, 90, 18), $"{Diagnostics.Fps:0} fps", new GUIStyle(tiny) { alignment = TextAnchor.UpperRight }, Diagnostics.Fps < 25 ? Bad : Muted, true);
        DrawTip();
        DrawBossBar();
        DrawAchievement();
        if (G.player.dead)
        {
            RR(new Rect(0, 0, VW, VH), new Color(0.1f, 0, 0, 0.35f), 0);
            Txt(new Rect(0, VH / 2 - 50, VW, 60), "Knocked out...", bigS, Cream, true);
            Txt(new Rect(0, VH / 2, VW, 30), G.InArena ? "the storm passes over you" : "waking up at camp", centerS, Muted, true);
        }
        if (BuildMode) DrawBuildBar();
        under = false;
        if (win != Win.None) DrawWindow();
        DrawToasts(); // on top, so messages like "Backpack full" show over an open window
        DrawItemTip();
        if (G.ads.Showing) DrawAd();
        DrawCrosshair();
        if (fadeA > 0) RR(new Rect(0, 0, VW, VH), new Color(0, 0, 0, fadeA), 0);
        PadEndGui();
    }

    // mouse crosshair while playing (the normal arrow comes back in menus)
    void DrawCrosshair()
    {
        bool cross = !GameInput.UsingTouch && win == Win.None && !G.player.dead && !G.ads.Showing && !PointerOverUI(GameInput.MousePos);
        if (Event.current.type == EventType.Repaint) Cursor.visible = !cross;
        if (!cross) return;
        var m = Event.current.mousePosition;
        bool locked = G.player.aimTarget != null;
        bool snow = World.Snowy(G.player.transform.position); // v0.44: red on snow (white vanished there); locked on = orange
        Color c = snow ? (locked ? new Color(1f, 0.6f, 0.05f) : new Color(0.92f, 0.1f, 0.08f)) : locked ? new Color(1f, 0.45f, 0.4f) : Color.white;
        var sh = new Color(0, 0, 0, 0.45f);
        float gap = locked ? 5 : 7, len = 7;
        foreach (var d in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
        {
            Vector2 a = m + d * gap, b = m + d * (gap + len);
            var r = new Rect(Mathf.Min(a.x, b.x) - 1.5f, Mathf.Min(a.y, b.y) - 1.5f, Mathf.Abs(a.x - b.x) + 3f, Mathf.Abs(a.y - b.y) + 3f);
            RR(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), sh, 1);
            RR(r, c, 1);
        }
        Dot(m, 2.6f, sh);
        Dot(m, 1.8f, c);
    }

    void DrawVignette()
    {
        float low = 1f - Mathf.Clamp01(G.player.health / (G.player.maxHealth * 0.35f));
        float a = Mathf.Max(hurt * 0.7f, low * (0.35f + Mathf.Sin(Time.time * 4f) * 0.12f));
        if (a <= 0.01f || !Repaint) return;
        GUI.DrawTexture(new Rect(0, 0, VW, VH), Art.Vignette, ScaleMode.StretchToFill, true, 0, new Color(0.85f, 0.1f, 0.1f, a), 0, 0);
    }

    void DrawWorldMarkers()
    {
        // names of explore sites and travel towers when you're near
        foreach (var site in ExploreSite.All)
        {
            float dd = Vector3.Distance(site.transform.position, G.player.transform.position);
            if (dd > 26f || !ToGui(site.transform.position + new Vector3(0, 2.6f, -3f), out var lp)) continue;
            var lr = new Rect(lp.x - 90, lp.y - 12, 180, 24);
            RR(lr, new Color(0.13f, 0.1f, 0.08f, 0.8f), 12);
            Txt(lr, site.title, new GUIStyle(centerS) { fontSize = 13 }, Gold);
        }

        // broken hauler: a red wrench-pin you can see from far away
        foreach (var sv in G.survivors)
        {
            if (!sv.Broken) continue;
            var wp = sv.transform.position + Vector3.up * 2.4f;
            if (!ToGui(wp, out var bp)) continue;
            bp.y += Mathf.Sin(Time.time * 4f) * 4f;
            Dot(bp + new Vector2(0, 2), 15, ShadowC);
            Dot(bp, 15, Bad);
            Txt(new Rect(bp.x - 15, bp.y - 15, 30, 30), "!", new GUIStyle(centerS) { fontSize = 20 }, Color.white);
            Txt(new Rect(bp.x - 60, bp.y + 16, 120, 18), "Broken", new GUIStyle(tiny) { alignment = TextAnchor.UpperCenter }, Cream, true);
        }

        // inside a house: a pin over every spot you haven't searched yet
        var inHouse = WalkIn.Current;
        if (inHouse != null)
            foreach (var lootSpot in inHouse.spots)
            {
                if (lootSpot.Searched || lootSpot.Searching) continue;
                if (!ToGui(lootSpot.transform.position + Vector3.up * 1.7f, out var pp)) continue;
                pp.y += Mathf.Sin(Time.time * 3f + lootSpot.transform.position.x) * 3f;
                LootPin(pp, G.player.focusInteract == lootSpot);
            }

        if (!Repaint) return;
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            var pt = popups[i];
            float age = Time.time - pt.t;
            if (age > 1.1f) { popups.RemoveAt(i); continue; }
            if (!ToGui(pt.pos + Vector3.up * age * 1.2f, out var p)) continue;
            float pop = 1f + Mathf.Max(0, 0.25f - age) * 2f;
            var st = new GUIStyle(centerS) { fontSize = Mathf.RoundToInt(17 * pop) };
            Txt(new Rect(p.x - 80, p.y - 14, 160, 28), pt.text, st, new Color(pt.c.r, pt.c.g, pt.c.b, 1f - age / 1.1f), true);
        }

        foreach (var e in Enemy.All)
        {
            if (e.hp >= e.maxHp || e.boss) continue;
            float hgt = e.kind == EnemyKind.Mutant ? 2.6f : e.kind == EnemyKind.Raider ? 2.2f : e.kind == EnemyKind.Crawler ? 1.1f : 1.6f;
            if (!ToGui(e.transform.position + Vector3.up * hgt, out var p)) continue;
            var r = new Rect(p.x - 28, p.y, 56, 8);
            RR(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0, 0, 0, 0.5f), 6);
            Bar(r, e.hp / e.maxHp, e.IsMutant ? Purple : Bad);
        }

        // health of damaged things you built, and of camp buildings raiders are hitting
        foreach (var b in Placed.All)
        {
            if (b.hp >= b.maxHp) continue;
            if (!ToGui(b.Pos + Vector3.up * 2.2f, out var p)) continue;
            Bar(new Rect(p.x - 22, p.y, 44, 6), b.hp / b.maxHp, Accent);
        }
        foreach (var id in GameManager.RaidableBuildings)
        {
            if (!G.Built(id) || G.BuildingDamage(id) <= 0) continue;
            if (!ToGui(G.world.Spot(id) + Vector3.up * 3.6f, out var p)) continue;
            bool wrecked = G.Wrecked(id);
            Bar(new Rect(p.x - 36, p.y, 72, 8), 1f - G.BuildingDamage(id) / G.BuildingMaxHp(id), wrecked ? Bad : Gold);
            if (wrecked) Txt(new Rect(p.x - 60, p.y - 22, 120, 20), "WRECKED - repair it", new GUIStyle(tiny) { alignment = TextAnchor.UpperCenter }, Bad, true);
        }

        // stamina over your head while sprinting / catching your breath
        var me = G.player;
        if (me.stamina < 0.999f && !me.dead && ToGui(me.transform.position + Vector3.up * 2.35f, out var sp0))
        {
            var sr0 = new Rect(sp0.x - 26, sp0.y, 52, 8);
            RR(new Rect(sr0.x - 2, sr0.y - 2, sr0.width + 4, sr0.height + 4), new Color(0, 0, 0, 0.45f), 6);
            Bar(sr0, me.stamina, me.stamina < 0.35f && !me.Sprinting ? Bad : new Color(0.55f, 0.85f, 1f));
        }

        // searching a cupboard: progress ring
        var sr = Searchable.Active;
        if (sr != null && sr.Searching && ToGui(sr.transform.position + Vector3.up * 1.1f, out var sp))
        {
            Dot(sp + new Vector2(0, 2), 22, ShadowC);
            Dot(sp, 22, PanelC);
            int segs = 20;
            for (int i = 0; i < segs; i++)
            {
                float a = (i + 0.5f) / segs * Mathf.PI * 2f - Mathf.PI / 2f;
                bool on = (i + 0.5f) / segs <= sr.progress;
                Dot(sp + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 16f, 3.2f, on ? Gold : new Color(1, 1, 1, 0.15f));
            }
            Txt(new Rect(sp.x - 20, sp.y - 11, 40, 22), "?", new GUIStyle(centerS) { fontSize = 16 }, Cream);
        }
        var db = Debris.Active;
        if (db != null && db.Clearing && ToGui(db.transform.position + Vector3.up * 1.6f, out var dp))
        {
            Dot(dp + new Vector2(0, 2), 22, ShadowC);
            Dot(dp, 22, PanelC);
            for (int i = 0; i < 20; i++)
            {
                float a = (i + 0.5f) / 20 * Mathf.PI * 2f - Mathf.PI / 2f;
                Dot(dp + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 16f, 3.2f, (i + 0.5f) / 20 <= db.progress ? Accent : new Color(1, 1, 1, 0.15f));
            }
        }

        // survivors with something to say
        foreach (var sv in G.survivors)
        {
            bool waiting = sv.Save.state == 0;
            bool hasQuest = !waiting && (G.quests.TalkStepFor(sv.id) != null || HasSideNews(sv.id));
            if (!waiting && !hasQuest) continue;
            if (Vector3.Distance(sv.transform.position, G.player.transform.position) > 30f) continue;
            if (!ToGui(sv.transform.position + Vector3.up * 2.4f, out var p)) continue;
            p.y += Mathf.Sin(Time.time * 4f) * 4f;
            Dot(p + new Vector2(0, 2), 15, ShadowC);
            Dot(p, 15, hasQuest ? Blue : Gold);
            Txt(new Rect(p.x - 15, p.y - 15, 30, 30), hasQuest ? "?" : "!", new GUIStyle(centerS) { fontSize = 20 }, hasQuest ? Color.white : new Color(0.35f, 0.22f, 0.05f));
        }
    }

    bool HasSideNews(string id)
    {
        foreach (var q in G.sideQuests.ForGiver(id))
            if (G.sideQuests.CanOffer(q) || G.sideQuests.Ready(q)) return true;
        return false;
    }

    void DrawQuestMarker()
    {
        var q = G.quests.Current;
        var tgt = q != null && q.target != null ? q.target() : null;
        if (!tgt.HasValue || !Repaint) return;
        float dist = Vector3.Distance(tgt.Value, G.player.transform.position);
        if (dist <= 3f) return;
        bool front = ToGui(tgt.Value + Vector3.up * 2.8f, out var p);
        if (!front) p = new Vector2(VW - p.x, VH - p.y);
        float minX = 300, maxX = VW - 340, minY = 100, maxY = VH - 160;
        bool off = !front || p.x < minX || p.x > maxX || p.y < minY || p.y > maxY;
        p.x = Mathf.Clamp(p.x, minX, maxX);
        p.y = Mathf.Clamp(p.y, minY, maxY);
        float pulse = Mathf.Repeat(Time.time, 1.2f) / 1.2f;
        Outline(new Rect(p.x - 16 - pulse * 10, p.y - 16 - pulse * 10, 32 + pulse * 20, 32 + pulse * 20), new Color(Gold.r, Gold.g, Gold.b, 1f - pulse), 2, 30);
        Dot(p + new Vector2(0, 2), 16, ShadowC);
        Dot(p, 16, Accent);
        Dot(p, 12, Gold);
        Txt(new Rect(p.x - 16, p.y - 16, 32, 32), off ? "»" : "!", new GUIStyle(centerS) { fontSize = 18 }, new Color(0.4f, 0.22f, 0.02f));
        var dr = new Rect(p.x - 28, p.y + 19, 56, 20);
        RR(dr, new Color(0, 0, 0, 0.5f), 10);
        Txt(dr, Mathf.RoundToInt(dist) + " m", new GUIStyle(centerS) { fontSize = 12 }, Gold);
    }

    void DrawBossBar()
    {
        var b = Enemy.ActiveBoss;
        var r = new Rect(VW / 2 - 230, 74, 460, 46);
        if (b != null && Vector3.Distance(b.transform.position, G.player.transform.position) < 45f)
        {
            Card(r, 14);
            Txt(new Rect(r.x + 16, r.y + 5, 300, 20), Data.Enemy(b.kind).name.ToUpper(), new GUIStyle(small) { fontStyle = FontStyle.Bold }, b.IsMutant ? Purple : Bad);
            Txt(new Rect(r.xMax - 116, r.y + 5, 100, 20), $"{Mathf.CeilToInt(b.hp)}", new GUIStyle(small) { alignment = TextAnchor.UpperRight }, Muted);
            Bar(new Rect(r.x + 16, r.y + 26, r.width - 32, 12), b.hp / b.maxHp, b.IsMutant ? Purple : Bad);
            return;
        }
        if (G.raids.Active)
        {
            float pulse = 0.75f + Mathf.Sin(Time.time * 5f) * 0.25f;
            Card(r, 14, new Color(0.35f, 0.1f, 0.1f, 0.92f));
            Txt(r, $"RAID ON CAMP  ·  {G.raids.Remaining} raiders left", centerS, new Color(1f, 0.8f, 0.7f, pulse));
            return;
        }
        if (G.raids.RaidTonight && !G.dayNight.IsNight && G.S.time > 0.6f)
        {
            var rr = new Rect(VW / 2 - 150, 74, 300, 32);
            Card(rr, 16, new Color(0.3f, 0.12f, 0.12f, 0.9f));
            Txt(rr, "Raid tonight - build defenses!", new GUIStyle(centerS) { fontSize = 13 }, new Color(1f, 0.8f, 0.7f));
            return;
        }
        foreach (var sv in G.survivors)
        {
            if (!sv.Broken) continue;
            float far = Vector3.Distance(sv.transform.position, G.player.transform.position);
            var br = new Rect(VW / 2 - 190, 74, 380, 32);
            Card(br, 16, new Color(0.35f, 0.18f, 0.1f, 0.92f));
            Txt(br, $"Hauler Bot broke down {far:0}m away - bring it Spare Parts", new GUIStyle(centerS) { fontSize = 13 }, new Color(1f, 0.85f, 0.65f));
            return;
        }
        var house = WalkIn.Current;
        if (house != null)
        {
            int left = house.Left;
            string t = house.spots.Count == 0 ? house.title : left > 0 ? $"{house.title}  ·  <color=#ffd461>{left} left to search</color>" : $"{house.title}  ·  <color=#9be37a>searched</color>";
            float w = Mathf.Min(460, 70 + StripTags(t).Length * 7.6f);
            var hr = new Rect(VW / 2 - w / 2, 74, w, 34);
            Card(hr, 17);
            DrawHouseIcon(new Vector2(hr.x + 22, hr.y + 17), 9, left > 0 ? Accent : Good);
            Txt(new Rect(hr.x + 38, hr.y + 8, w - 46, 20), t, new GUIStyle(small) { fontStyle = FontStyle.Bold });
        }
    }

    // little map-pin: round head with a magnifying glass, pointy tip underneath
    void LootPin(Vector2 p, bool focused)
    {
        float r = focused ? 13f : 10f;
        Color c = focused ? Good : Gold;
        for (int k = 0; k < 4; k++) // tip
        {
            float w = r * (0.9f - k * 0.22f);
            RR(new Rect(p.x - w / 2, p.y + r * 0.55f + k * r * 0.22f, w, r * 0.26f), c, 1f);
        }
        Dot(p + new Vector2(0, 2), r + 1.5f, ShadowC);
        Dot(p, r + 1.5f, new Color(0.2f, 0.14f, 0.08f));
        Dot(p, r, c);
        Dot(p + new Vector2(-1.5f, -1.5f), r * 0.42f, new Color(0.2f, 0.14f, 0.08f)); // magnifier lens
        Dot(p + new Vector2(-1.5f, -1.5f), r * 0.26f, c);
        var h = new Rect(p.x + r * 0.12f, p.y + r * 0.12f, r * 0.42f, r * 0.18f);
        RR(h, new Color(0.2f, 0.14f, 0.08f), 1f);
    }

    static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");

    static void DrawHouseIcon(Vector2 c, float r, Color col)
    {
        RR(new Rect(c.x - r * 0.75f, c.y - r * 0.1f, r * 1.5f, r), col, 1.5f);
        for (int i = 0; i < 4; i++) // stepped roof
        {
            float w = r * (1.9f - i * 0.45f);
            RR(new Rect(c.x - w / 2, c.y - r * 0.2f - i * r * 0.22f, w, r * 0.26f), col, 1f);
        }
        RR(new Rect(c.x - r * 0.18f, c.y + r * 0.35f, r * 0.36f, r * 0.55f), new Color(0, 0, 0, 0.45f), 1f);
    }

    void DrawHUD()
    {
        var S = G.S;
        var p = G.player;
        bool touch = GameInput.UsingTouch;

        // status card (top-left)
        int rows = 0, ores = 0;
        for (int i = 0; i < Data.ResCount; i++) if (S.discovered[i]) { if (i < Data.BasicRes) rows++; else ores++; }
        int oreRows = (ores + 1) / 2;
        float ch = 96 + Mathf.Max(1, rows) * 26 + (oreRows > 0 ? oreRows * 22 + 8 : 0) + 8;
        var card = new Rect(12, 12, 268, ch);
        Card(card);
        var av = new Vector2(card.x + 30, card.y + 30);
        Dot(av, 20, Models.Shirts[S.shirt % Models.Shirts.Length]);
        Dot(av + new Vector2(0, -3), 11, Models.Skins[S.skin % Models.Skins.Length]);
        Dot(av + new Vector2(-4, -5), 1.8f, new Color(0.1f, 0.1f, 0.1f));
        Dot(av + new Vector2(4, -5), 1.8f, new Color(0.1f, 0.1f, 0.1f));
        float hf = p.health / p.maxHealth;
        Glyph("heart", new Vector2(card.x + 68, card.y + 19), 12, hf < 0.35f ? Bad : new Color(0.95f, 0.45f, 0.42f));
        Txt(new Rect(card.x + 78, card.y + 10, 120, 18), "Health", small, Muted);
        Txt(new Rect(card.x + 150, card.y + 10, 100, 18), $"<b>{Mathf.CeilToInt(p.health)}</b> / {p.maxHealth:0}", new GUIStyle(small) { alignment = TextAnchor.UpperRight });
        Bar(new Rect(card.x + 60, card.y + 29, 192, 12), hf, Color.Lerp(Bad, Good, hf));
        float bf = (float)G.CarriedCount / S.backpackCap;
        float bkx = bonk > 0 ? Mathf.Sin(bonk * 38f) * 5f * bonk : 0f; // the shake when it bonks
        Color bagC = G.BagFull ? Color.Lerp(Bad, Color.white, bonk * 0.6f) : Accent;
        Glyph("bag", new Vector2(card.x + 68 + bkx, card.y + 55), 12 * (1f + bonk * 0.3f), G.BagFull ? Bad : Accent);
        Txt(new Rect(card.x + 78 + bkx, card.y + 46, 120, 18), "Backpack", small, Muted);
        Txt(new Rect(card.x + 150 + bkx, card.y + 46, 100, 18), G.BagFull ? "<color=#ff8a7a><b>FULL</b></color>" : $"<b>{G.CarriedCount}</b> / {S.backpackCap}", new GUIStyle(small) { alignment = TextAnchor.UpperRight });
        Bar(new Rect(card.x + 60 + bkx, card.y + 65, 192, 8), bf, bagC);
        RR(new Rect(card.x + 14, card.y + 86, card.width - 28, 1), Line, 0);
        float y = card.y + 94;
        if (rows == 0) Txt(new Rect(card.x + 18, y + 4, 240, 20), "Nothing found yet - go explore!", small, Muted);
        for (int i = 0; i < Data.BasicRes; i++)
        {
            if (!S.discovered[i]) continue;
            ResIcon(new Vector2(card.x + 26, y + 11), 8, i);
            Txt(new Rect(card.x + 42, y + 2, 120, 20), Data.ResNames[i], body);
            float bp = bump != null && i < bump.Length ? bump[i] : 0f;
            var cs = new GUIStyle(body) { alignment = TextAnchor.UpperRight };
            if (bp > 0) cs.fontSize = Mathf.RoundToInt(body.fontSize * (1f + bp * bp * 0.35f));
            Txt(new Rect(card.x + 120, y + 2 - bp * bp * 3f, 60, 20), $"<b>{S.carried[i]}</b>", cs);
            bool stashFull = S.stored[i] >= G.StashCap;
            Txt(new Rect(card.x + 186, y + 4, 70, 20), $"camp {S.stored[i]}", small, stashFull ? new Color(1f, 0.6f, 0.5f) : Muted); // v0.36: red when the Stash can't take more
            y += 26;
        }
        // ores: a compact two-column grid
        if (ores > 0)
        {
            RR(new Rect(card.x + 14, y + 2, card.width - 28, 1), Line, 0);
            y += 8;
            int col = 0;
            for (int i = Data.BasicRes; i < Data.ResCount; i++)
            {
                if (!S.discovered[i]) continue;
                float ox = card.x + 14 + col * 124;
                ResIcon(new Vector2(ox + 10, y + 10), 6.5f, i);
                Txt(new Rect(ox + 22, y + 2, 70, 18), Data.ResNames[i].Replace(" Ore", ""), small, Cream);
                Txt(new Rect(ox + 58, y + 2, 60, 18), $"<b>{S.carried[i]}</b> <color=#a89a86>/ {S.stored[i]}</color>", new GUIStyle(small) { alignment = TextAnchor.UpperRight });
                if (++col == 2) { col = 0; y += 22; }
            }
            if (col == 1) y += 22;
        }
        // active food buffs
        float bxp = card.x, byp = card.yMax + 6;
        void Pill(string t, Color c)
        {
            float w = t.Length * 6.6f + 20;
            var pr = new Rect(bxp, byp, w, 22);
            RR(pr, new Color(0.13f, 0.1f, 0.08f, 0.85f), 11);
            Dot(new Vector2(pr.x + 11, pr.y + 11), 4, c);
            Txt(new Rect(pr.x + 18, pr.y + 3, w - 20, 18), t, tiny, Cream);
            bxp += w + 5;
            if (bxp > card.xMax - 40) { bxp = card.x; byp += 26; }
        }
        string Mins(float sec) => sec >= 60 ? $"{Mathf.CeilToInt(sec / 60f)}m" : $"{Mathf.CeilToInt(sec)}s";
        if (S.buffSprint > 0) Pill("Long sprint " + Mins(S.buffSprint), Blue);
        if (S.buffDmg > 0) Pill("+25% dmg " + Mins(S.buffDmg), Bad);
        if (S.buffGather > 0) Pill("Fast gather " + Mins(S.buffGather), Gold);
        if (p.regen > 0) Pill("Healing " + Mins(p.regen), Good);
        if (S.fedTime > 0) Pill("Workers fed " + Mins(S.fedTime), Accent);
        if (G.dog != null && G.dog.Rescued && !G.InArena)
            Pill(S.dogRest > 0 ? $"{Dog.Name} resting {Mins(S.dogRest)}" : S.dogState == 2 ? $"{Dog.Name} at camp" : $"{Dog.Name} {Mathf.CeilToInt(100 * Mathf.Clamp01(S.dogHp / G.dog.MaxHp))}%", S.dogRest > 0 ? Muted : new Color(0.75f, 0.52f, 0.3f));

        // zone + clock pill
        var zr = new Rect(card.xMax + 12, 12, 320, 54);
        Card(zr, 27);
        bool night = G.dayNight.IsNight;
        var ic = new Vector2(zr.x + 30, zr.y + 27);
        if (night) { Dot(ic, 11, new Color(0.9f, 0.92f, 1f)); Dot(ic + new Vector2(5, -4), 10, PanelC); }
        else { Dot(ic, 12, new Color(1f, 0.85f, 0.35f, 0.35f)); Dot(ic, 9, new Color(1f, 0.8f, 0.3f)); }
        var here = World.AreaAt(G.player.transform.position); // side areas, caves, expedition places and the Coast show their own name
        Txt(new Rect(zr.x + 50, zr.y + 8, 264, 22), here != null ? here.name : World.ZoneNames[Mathf.Max(0, G.zones.Current)], h2);
        string sub = G.dayNight.Clock + (G.climate != null ? "  ·  " + G.climate.Label : "");
        if (G.raids.NightsUntil == 0 && !G.raids.Active) sub += "  ·  <color=#ff9a8a>raid tonight</color>";
        else if (G.raids.NightsUntil == 1 && !G.raids.Active) sub += "  ·  <color=#ffc08a>raid tomorrow night</color>"; // v0.36
        Txt(new Rect(zr.x + 50, zr.y + 30, 264, 18), sub, small, Muted);

        // gold + menu buttons (top-right)
        float bx = VW - 12;
        string[] names = { "Menu", "Shop", "Tasks", "Journal", "Map", "Build", "Bag" };
        string[] keys = { "Esc", "G", "T", "J", "M", "B", "I" };
        string[] icons = { "menu", "coin", "tasks", "book", "map", "hammer", "bag" };
        Win[] wins = { Win.Pause, Win.Shop, Win.Tasks, Win.Journal, Win.Map, Win.Build, Win.Inventory };
        for (int i = 0; i < names.Length; i++)
        {
            bx -= 62;
            var br = new Rect(bx, 12, 58, 50);
            bool open = win == wins[i];
            if (Button(br, "", i == 1 ? GoldBtn : open ? new Color(0.5f, 0.36f, 0.2f, 0.97f) : new Color(0.3f, 0.25f, 0.2f, 0.95f))) Toggle(wins[i]);
            Glyph(icons[i], new Vector2(br.center.x, br.y + 17), 20, i == 1 ? new Color(1f, 0.95f, 0.75f) : Cream);
            Txt(new Rect(br.x, br.y + 30, br.width, 16), names[i], new GUIStyle(centerS) { fontSize = 11 }, Color.white);
            if (!touch)
            {
                var kr = new Rect(br.xMax - 17, br.y + 3, 14, 13);
                RR(kr, new Color(0, 0, 0, 0.3f), 4);
                Txt(kr, keys[i].Length > 1 ? keys[i].Substring(0, 1) : keys[i], new GUIStyle(centerS) { fontSize = 9, fontStyle = FontStyle.Bold }, new Color(1, 1, 1, 0.6f));
            }
            if (wins[i] == Win.Tasks && G.tasks.AnythingToClaim) { Dot(new Vector2(br.x + 7, br.y + 7), 6, Bad); Dot(new Vector2(br.x + 7, br.y + 7), 2.5f, Color.white); }
        }
        var gr = new Rect(bx - 110, 12, 102, 50);
        Card(gr, 25);
        Glyph("coin", new Vector2(gr.x + 25, gr.y + 25), 26, Gold);
        Txt(new Rect(gr.x + 46, gr.y + 14, 56, 22), $"<b>{S.coins}</b>", h2, Gold);

        // quest card + side quests
        float qy = 70;
        var q = G.quests.Current;
        if (q != null)
        {
            var qr = new Rect(VW - 332, qy, 320, 98);
            Card(qr);
            RR(new Rect(qr.x, qr.y, 6, qr.height), Accent, 3);
            int actIdx = ActOf(S.quest);
            int a0 = ActStarts[actIdx], a1 = actIdx + 1 < ActStarts.Length ? ActStarts[actIdx + 1] : G.quests.steps.Count - 1;
            Txt(new Rect(qr.x + 20, qr.y + 10, 220, 16), ActNames[actIdx].ToUpper(), new GUIStyle(tiny) { fontStyle = FontStyle.Bold }, Accent);
            float af = a1 > a0 ? Mathf.Clamp01((S.quest - a0) / (float)(a1 - a0)) : 1f;
            Bar(new Rect(qr.xMax - 92, qr.y + 13, 76, 6), af, Accent);
            string extra = S.quest == 9 ? $"  ({S.stepKills}/3)" : "";
            Txt(new Rect(qr.x + 20, qr.y + 26, 290, 24), q.title + extra, h2);
            Txt(new Rect(qr.x + 20, qr.y + 52, 290, 44), q.hint, small, Muted);
            qy = qr.yMax + 8;
        }
        var act = G.sideQuests.Active();
        for (int i = 0; i < act.Count && i < 2; i++)
        {
            var sq = act[i];
            var sr = new Rect(VW - 332, qy, 320, 46);
            Card(sr, 12);
            RR(new Rect(sr.x, sr.y, 5, sr.height), Blue, 3);
            bool ready = G.sideQuests.Ready(sq);
            Txt(new Rect(sr.x + 18, sr.y + 6, 290, 18), sq.title, new GUIStyle(small) { fontStyle = FontStyle.Bold });
            Txt(new Rect(sr.x + 18, sr.y + 24, 290, 18), ready ? $"<color=#9be37a>Done! Return to {G.sideQuests.Giver(sq)}</color>" : G.sideQuests.Progress(sq), tiny);
            qy = sr.yMax + 6;
        }

        // interaction prompt
        string key = null, prompt = null;
        if (BuildMode) { }
        else if (p.driving != null) { key = touch ? "Use" : "E"; prompt = $"Get out of the truck   ·   fuel {Mathf.RoundToInt(G.S.carFuel)}%   ·   {Mathf.RoundToInt(Mathf.Abs(p.driving.speed) * 3.6f)} km/h"; } // v0.37
        else if (p.focusInteract != null) { key = touch ? "Use" : "E"; prompt = p.focusInteract.Prompt; }
        else if (p.focusNode != null) { key = touch ? "Gather" : "Space"; prompt = p.focusNode.berries ? "Pick berries" : "Gather " + Data.ResNames[(int)p.focusNode.res]; }
        if (prompt != null)
        {
            float w = Mathf.Min(580, 90 + prompt.Length * 8.2f);
            var pr = new Rect(VW / 2 - w / 2, VH - (touch ? 130 : 150), w, 42);
            Card(pr, 21);
            float kw = key.Length * 9 + 22;
            var kr = new Rect(pr.x + 8, pr.y + 7, kw, 28);
            RR(new Rect(kr.x, kr.y + 2, kr.width, kr.height), new Color(0.6f, 0.4f, 0.1f), 8);
            RR(kr, Accent, 8);
            Txt(kr, key, new GUIStyle(centerS) { fontSize = 13 }, Color.white);
            Txt(new Rect(kr.xMax + 10, pr.y + 11, w - kw - 24, 24), prompt, body);
        }

        if (!touch)
        {
            if (!BuildMode) DrawQuickBar(false);
            if (Settings.Minimap) DrawMinimap(VW - 184, VH - 184);
            if (showHelp && playTime < 120f)
            {
                float hw = Mathf.Min(390, VW / 2 - 250);
                var hr = new Rect(12, VH - 64, hw, 52);
                RR(hr, new Color(0, 0, 0, 0.35f), 12);
                Txt(new Rect(hr.x + 12, hr.y + 7, hr.width - 24, 44), "WASD move · Shift sprint · mouse aim · click attack/gather · Space gather · E use/close · Q swap · F heal · H hide help · F1 touch mode", tiny, new Color(1, 1, 1, 0.8f));
            }
        }
        else
        {
            var w = Data.Weapon(p.Weapon);
            string ammo = w.ranged ? $"  ·  {S.items[(int)w.ammo]} {Data.Name(w.ammo)}" : "";
            var wr = new Rect(12, card.yMax + 10, 268, 32);
            Card(wr, 16);
            var qf = Hotbar.QuickFood();
            Txt(new Rect(wr.x + 14, wr.y + 7, 250, 20), $"<b>{Data.Name(p.Weapon)}</b>{ammo}  ·  heal: {(qf != Item.None ? Data.Name(qf) + " x" + S.items[(int)qf] : "none")}", small);
            if (!BuildMode) DrawQuickBar(true);
            if (Settings.Minimap) DrawMinimap(12, wr.yMax + 8, 130);
        }
    }

    int HealCount()
    {
        int n = 0;
        foreach (var it in Data.Heals) n += G.S.items[(int)it];
        return n;
    }

    static string Abbrev(Item i)
    {
        switch (i)
        {
            case Item.None: return "Fist";
            case Item.Bat: return Data.BatShort[Data.BatTier];
            case Item.Bow: return new[] { "Bow", "Hunt", "Long", "Comp" }[Data.BowTier];
            case Item.Pistol: return "Gun";
            case Item.CrystalBlade: return "Blade";
            case Item.CrystalRifle: return "Rifle";
        }
        return "?";
    }

    void DrawMinimap(float x, float y, float size = 170)
    {
        float range = 40f;
        var r = new Rect(x, y, size, size);
        Card(r, 18);
        if (!Repaint) return;
        var inner = new Rect(r.x + 6, r.y + 6, size - 12, size - 12);
        Color[] ground = { new Color(0.48f, 0.68f, 0.33f), new Color(0.3f, 0.52f, 0.28f), new Color(0.5f, 0.5f, 0.48f), new Color(0.82f, 0.88f, 0.92f), new Color(0.35f, 0.3f, 0.42f) };
        var pp = G.player.transform.position;
        RR(inner, World.InCave(pp) ? new Color(0.13f, 0.12f, 0.14f) : ground[World.ZoneAt(pp.z)], 13);
        float k = inner.width / (range * 2);
        Func<Vector3, Vector2> map = w => new Vector2(inner.center.x + (w.x - pp.x) * k, inner.center.y - (w.z - pp.z) * k);
        bool In(Vector2 v) => v.x > inner.x + 3 && v.x < inner.xMax - 3 && v.y > inner.y + 3 && v.y < inner.yMax - 3;

        // v0.36 playtest: every region in its own shade, and the roads and paths on top
        if (!World.InCave(pp))
        {
            void Box(float x0, float z0, float x1, float z1, Color col)
            {
                var a = map(new Vector3(x0, 0, z1)); var b = map(new Vector3(x1, 0, z0));
                float rx0 = Mathf.Max(a.x, inner.x + 2), ry0 = Mathf.Max(a.y, inner.y + 2), rx1 = Mathf.Min(b.x, inner.xMax - 2), ry1 = Mathf.Min(b.y, inner.yMax - 2);
                if (rx1 > rx0 && ry1 > ry0) RR(new Rect(rx0, ry0, rx1 - rx0, ry1 - ry0), col, 0);
            }
            for (int z = 0; z < World.ZoneCount; z++) Box(-World.HalfW, z * World.ZoneLen, World.HalfW, (z + 1) * World.ZoneLen, ground[z]);
            Box(-World.HalfW - 200, -20, -World.HalfW, World.WorldEnd, ground[World.ZoneAt(pp.z)] * 0.72f + new Color(0, 0, 0, 0.28f)); // past the edge: darker
            Box(World.HalfW, -20, World.HalfW + 200, World.WorldEnd, ground[World.ZoneAt(pp.z)] * 0.72f + new Color(0, 0, 0, 0.28f));
            foreach (var ar in World.Areas)
                if (!ar.cave) Box(ar.x0, ar.z0, ar.x1, ar.z1, Color.Lerp(ground[Mathf.Clamp(ar.zone, 0, ground.Length - 1)], new Color(0.95f, 0.9f, 0.7f), 0.22f));
            foreach (var rd in World.MapRoads) Box(rd.x - rd.w / 2, rd.z - rd.d / 2, rd.x + rd.w / 2, rd.z + rd.d / 2, rd.c);
        }
        var bc = map(World.BaseCenter);
        if (In(bc)) { float hw = Mathf.Min(World.BaseHalfX * k, 30), hh = Mathf.Min(World.BaseHalfZ * k, 30); RR(new Rect(bc.x - hw, bc.y - hh, hw * 2, hh * 2), new Color(0.85f, 0.7f, 0.45f, 0.8f), 3); } // the camp (a rectangle since v0.32)
        foreach (var w in WalkIn.All)
        {
            if (w.spots.Count == 0) continue;
            var v = map(w.transform.position);
            if (In(v)) DrawHouseIcon(v, 6, w.Left > 0 ? new Color(0.95f, 0.75f, 0.45f) : new Color(0.6f, 0.6f, 0.6f));
        }
        foreach (var n in ResourceNode.All)
        {
            if (!n.Active) continue;
            var v = map(n.transform.position);
            if (In(v)) Dot(v, 2f, n.berries ? new Color(0.9f, 0.25f, 0.3f) : Data.ResColors[(int)n.res]);
        }
        foreach (var sv in G.survivors)
        {
            var v = map(sv.transform.position);
            if (In(v)) Dot(v, 3.5f, sv.Save.state == 0 ? Gold : Blue);
        }
        foreach (var e in Enemy.All)
        {
            var v = map(e.transform.position);
            if (In(v)) Dot(v, e.boss ? 6f : 3.5f, e.IsMutant ? Purple : Bad);
        }
        foreach (var sq in G.sideQuests.Active())
        {
            var t = G.sideQuests.Target(sq);
            if (!t.HasValue) continue;
            var v = map(t.Value);
            v.x = Mathf.Clamp(v.x, inner.x + 6, inner.xMax - 6);
            v.y = Mathf.Clamp(v.y, inner.y + 6, inner.yMax - 6);
            Dot(v, 4.5f, Blue);
        }
        var drop = G.drops != null ? G.drops.Where : null;
        if (drop.HasValue && !World.Instanced(pp))
        {
            var v = map(drop.Value);
            v.x = Mathf.Clamp(v.x, inner.x + 6, inner.xMax - 6);
            v.y = Mathf.Clamp(v.y, inner.y + 6, inner.yMax - 6);
            RR(new Rect(v.x - 5, v.y - 5, 10, 10), new Color(0.3f, 0.45f, 0.25f), 2);
            Dot(v, 2.5f, Bad);
        }
        var q = G.quests.Current;
        var tgt = q != null && q.target != null ? q.target() : null;
        if (tgt.HasValue)
        {
            var v = map(tgt.Value);
            v.x = Mathf.Clamp(v.x, inner.x + 6, inner.xMax - 6);
            v.y = Mathf.Clamp(v.y, inner.y + 6, inner.yMax - 6);
            Dot(v, 5.5f, Accent);
            Dot(v, 3, Gold);
        }
        var c = inner.center;
        var aim = G.player.aimDir;
        Dot(c + new Vector2(aim.x, -aim.z) * 7f, 2.5f, Color.white);
        Dot(c, 5, Color.white);
        Dot(c, 3.5f, Blue);
        Txt(new Rect(r.x, r.y + 4, size, 14), "N", new GUIStyle(centerS) { fontSize = 10 }, new Color(1, 1, 1, 0.6f));
    }

    void DrawToasts()
    {
        float y = Enemy.ActiveBoss != null || G.raids.Active ? 128 : WalkIn.Current != null ? 116 : 78;
        for (int i = toasts.Count - 1; i >= 0; i--)
            if (Time.unscaledTime - toasts[i].t > 4f) toasts.RemoveAt(i);
        foreach (var t in toasts)
        {
            float age = Time.unscaledTime - t.t;
            float a = Mathf.Clamp01((4f - age) * 2f) * Mathf.Clamp01(age * 6f);
            float slide = (1f - Mathf.Clamp01(age * 6f)) * -12f;
            float w = Mathf.Min(560, 40 + t.text.Length * 8.3f);
            var r = new Rect(VW / 2 - w / 2, y + slide, w, 32);
            RR(new Rect(r.x - 1, r.y + 4, r.width + 2, r.height), new Color(0, 0, 0, 0.28f * a), 16);
            Fill(r, new Color(0.17f, 0.135f, 0.11f, 0.93f * a), 16);
            Outline(r, new Color(Accent.r, Accent.g, Accent.b, 0.35f * a), 1.2f, 16);
            Dot(new Vector2(r.x + 18, r.y + 16), 5, new Color(Accent.r, Accent.g, Accent.b, 0.35f * a));
            Dot(new Vector2(r.x + 18, r.y + 16), 3, new Color(Accent.r, Accent.g, Accent.b, a));
            Txt(new Rect(r.x + 30, r.y + 6, w - 40, 22), t.text, new GUIStyle(body) { fontStyle = FontStyle.Bold }, new Color(1, 1, 1, a));
            y += 38;
        }
    }

    void DrawAchievement()
    {
        var a = G.achievements.lastUnlocked;
        if (a == null) return;
        float age = Time.unscaledTime - G.achievements.lastUnlockTime;
        if (age > 4.5f) return;
        float k = Mathf.Clamp01(age * 5f) * Mathf.Clamp01((4.5f - age) * 3f);
        var r = new Rect(VW / 2 - 190, VH - 230 + (1f - k) * 30f, 380, 70);
        Card(r, 18, new Color(0.3f, 0.22f, 0.08f, 0.95f * k));
        Outline(r, new Color(Gold.r, Gold.g, Gold.b, k), 2f, 18);
        Dot(new Vector2(r.x + 36, r.y + 35), 20, new Color(Gold.r, Gold.g, Gold.b, k));
        Txt(new Rect(r.x + 16, r.y + 15, 40, 40), "★", new GUIStyle(centerS) { fontSize = 22 }, new Color(0.45f, 0.28f, 0.02f, k));
        Txt(new Rect(r.x + 68, r.y + 10, 300, 16), "ACHIEVEMENT UNLOCKED", tiny, new Color(Gold.r, Gold.g, Gold.b, k));
        Txt(new Rect(r.x + 68, r.y + 26, 300, 22), a.name, h2, new Color(1, 1, 1, k));
        Txt(new Rect(r.x + 68, r.y + 48, 300, 18), a.desc + (a.gold > 0 ? $"  ·  +{a.gold} gold" : ""), small, new Color(Muted.r, Muted.g, Muted.b, k));
    }

    void DrawAd()
    {
        RR(new Rect(0, 0, VW, VH), new Color(0.03f, 0.03f, 0.06f, 0.96f), 0);
        var r = Center(460, 220);
        Card(r, 20, Panel2);
        Txt(new Rect(r.x, r.y + 30, r.width, 34), G.ads.ShowingRewarded ? "Rewarded ad" : "Advertisement", bigS, Cream);
        Txt(new Rect(r.x + 30, r.y + 80, r.width - 60, 40), "Placeholder - the real ad SDK plugs into Ads.cs", new GUIStyle(small) { alignment = TextAnchor.UpperCenter }, Muted);
        float f = 1f - G.ads.TimeLeft / Ads.AdLength;
        Bar(new Rect(r.x + 40, r.y + 130, r.width - 80, 10), f, Accent);
        Txt(new Rect(r.x, r.y + 150, r.width, 20), $"closes in {Mathf.CeilToInt(G.ads.TimeLeft)}", new GUIStyle(small) { alignment = TextAnchor.UpperCenter }, Muted);
        if (!G.S.adFree && !G.ads.ShowingRewarded) Txt(new Rect(r.x, r.y + 180, r.width, 20), "Tired of ads? Grab the Ad-Free Pass in the Shop.", new GUIStyle(tiny) { alignment = TextAnchor.UpperCenter });
    }

    // windows ---------------------------------------------------------------
    void DrawWindow()
    {
        float w = 700, h = 580;
        if (win == Win.Note || win == Win.Offline || win == Win.Pause || win == Win.Customize || win == Win.NewGamePlus) { w = 520; h = win == Win.Pause ? 600 : win == Win.Customize ? 560 : 470; }
        if (win == Win.Map) { w = VW - 24; h = VH - 24; } // the world map gets the whole screen
        if (win == Win.Inventory || win == Win.Chest) { w = Mathf.Min(VW - 24, 1060); h = VH - 24; } // LDoE-style screens (v0.26)
        w = Mathf.Min(w, VW - 24);
        h = Mathf.Min(h, VH - 24);
        float pop = Mathf.Clamp01((Time.unscaledTime - openedAt) * 7f);
        var r = Center(w, h);
        r.y += (1f - pop) * 18f;
        PadWindowStart(r);
        Reg(new Rect(0, 0, VW, VH));
        RR(new Rect(0, 0, VW, VH), new Color(0.05f, 0.03f, 0.02f, 0.5f * pop), 0);
        Card(r, 20);
        Fill(new Rect(r.x, r.y, r.width, 64), Panel2, 20);
        RR(new Rect(r.x, r.y + 44, r.width, 20), Panel2, 0);
        // accent underline that fades out toward the right
        for (int k = 0; k < 8; k++) RR(new Rect(r.x + k * r.width / 8f, r.y + 64, r.width / 8f + 1, 2), new Color(Accent.r, Accent.g, Accent.b, 0.75f * (1f - k / 8f)), 0);
        var icon = WindowGlyph(win);
        float tx = r.x + 26;
        if (icon != null)
        {
            Dot(new Vector2(r.x + 44, r.y + 33), 20, new Color(0, 0, 0, 0.25f));
            Glyph(icon, new Vector2(r.x + 44, r.y + 33), 22, Gold);
            tx = r.x + 74;
        }
        Txt(new Rect(tx, r.y + 16, r.width - 140, 34), WindowTitle(), h1, Cream, true);
        if (win != Win.Offline && win != Win.Customize)
        {
            var xr = new Rect(r.xMax - 52, r.y + 15, 34, 34);
            if (Button(xr, "", new Color(0.62f, 0.27f, 0.22f))) { win = Win.None; return; }
            Rotated(45, xr.center, () => { RR(new Rect(xr.center.x - 8, xr.center.y - 1.5f, 16, 3), Color.white, 1.5f); RR(new Rect(xr.center.x - 1.5f, xr.center.y - 8, 3, 16), Color.white, 1.5f); });
        }

        GUILayout.BeginArea(new Rect(r.x + 22, r.y + 80, r.width - 44, r.height - 96));
        switch (win)
        {
            case Win.Inventory: Tabs("Backpack", "List"); if (tab == 0) DrawBackpack(); else DrawInventory(); break;
            case Win.Chest: DrawChest(); break;
            case Win.Craft: DrawCraftList(craftStation); break;
            case Win.Survivor: DrawSurvivor(); break;
            case Win.Note: DrawNote(); break;
            case Win.Map: DrawMap(); break;
            case Win.Plant: DrawPlant(); break;
            case Win.Trade: DrawTrade(); break;
            case Win.Envoy: DrawEnvoy(); break;
            case Win.Build: DrawBuild(); break;
            case Win.Shop: DrawShop(); break;
            case Win.Pause: DrawPause(); break;
            case Win.Customize: DrawCustomize(); break;
            case Win.Offline: DrawOffline(); break;
            case Win.Building: DrawBuilding(); break;
            case Win.Journal: DrawJournal(); break;
            case Win.Tasks: DrawTasks(); break;
            case Win.Settings: DrawSettings(); break;
            case Win.Dev: DrawDev(); break;
            case Win.Storm: DrawStorm(); break;
            case Win.Collection: DrawCollection(); break;
            case Win.NewGamePlus: DrawNewGamePlus(); break;
            case Win.Feedback: DrawFeedback(); break;
        }
        GUILayout.EndArea();
    }

    string WindowTitle()
    {
        switch (win)
        {
            case Win.Inventory: return "Backpack";
            case Win.Chest: return chestTitle ?? "Container";
            case Win.Craft: return craftTitle;
            case Win.Survivor: return survivor != null ? survivor.displayName : "";
            case Win.Note: return noteTitle;
            case Win.Map: return "Map";
            case Win.Plant: return "Farm plot";
            case Win.Trade: return "Wayfarer caravan";
            case Win.Envoy: return "Raider envoy";
            case Win.Build: return "Build";
            case Win.Shop: return "Shop";
            case Win.Pause: return "Paused";
            case Win.Customize: return "Create your survivor";
            case Win.Offline: return "Welcome back!";
            case Win.Building: return Data.Buildings.TryGetValue(buildingId ?? "", out var d) ? d.title : "";
            case Win.Journal: return "Journal";
            case Win.Tasks: return "Daily & weekly";
            case Win.Settings: return "Settings";
            case Win.Dev: return DevTools.Unlocked ? "Developer tools" : "Developer access";
            case Win.Storm: return G.arena.ShowResults ? "The storm passes" : "The Crystal Storm";
            case Win.Collection: return "Collection";
            case Win.NewGamePlus: return "New Game+";
            case Win.Feedback: return "Send a note to the dev";
        }
        return "";
    }

    void Tabs(params string[] names)
    {
        var r = GUILayoutUtility.GetRect(10, 36, GUILayout.ExpandWidth(true));
        float w = r.width / names.Length;
        for (int i = 0; i < names.Length; i++)
        {
            var tr = new Rect(r.x + i * w + 2, r.y, w - 4, 32);
            if (Button(tr, names[i], tab == i ? Accent : Dim, true, new GUIStyle(centerS) { fontSize = 13 })) { tab = i; scroll = Vector2.zero; }
        }
        GUILayout.Space(6);
    }

    void DrawInventory()
    {
        var S = G.S;
        scroll = GUILayout.BeginScrollView(scroll);
        DogRow();
        Header("Resources");
        for (int i = 0; i < Data.ResCount; i++)
        {
            if (!S.discovered[i]) continue;
            var r = Row(40);
            ResIcon(new Vector2(r.x + 22, r.y + 20), 10, i);
            Txt(new Rect(r.x + 42, r.y + 10, 160, 22), Data.ResNames[i], h2);
            Txt(new Rect(r.x + 200, r.y + 11, 150, 22), $"bag <b>{S.carried[i]}</b>   camp <b>{S.stored[i]}</b>", body);
            int lvl = G.Level((Res)i);
            Txt(new Rect(r.xMax - 150, r.y + 12, 60, 20), "Lv " + lvl, small, Gold);
            float into = Mathf.InverseLerp(8 * (lvl - 1) * (lvl - 1), 8 * lvl * lvl, S.xp[i]);
            Bar(new Rect(r.xMax - 100, r.y + 16, 84, 8), into, Gold);
        }
        Line1($"Backpack holds {S.backpackCap}. Upgrade it at the Workbench.", tiny);

        Header("Tools (used automatically)");
        bool anyTool = false;
        foreach (var t in new[] { Item.StoneAxe, Item.StonePickaxe, Item.MetalAxe, Item.MetalPickaxe, Item.CrystalLantern })
        {
            if (!G.Has(t)) continue;
            anyTool = true;
            var r = Row(36);
            Txt(new Rect(r.x + 16, r.y + 8, 400, 22), Data.Name(t) + (t == Item.CrystalLantern ? "  <color=#c9b89e><size=12>quiets the crystal</size></color>" : ""), body);
        }
        if (!anyTool) Line1("None yet - craft some at the Workbench.", small, Muted);

        DrawGear();
        Header("Weapons");
        foreach (var wpn in Data.Weapons)
        {
            if (wpn != Item.None && !G.Has(wpn)) continue;
            var r = Row(46);
            var info = Data.Weapon(wpn);
            Txt(new Rect(r.x + 16, r.y + 6, 200, 22), Data.Name(wpn), h2);
            string extra = info.ranged ? $"ammo {S.items[(int)info.ammo]}" : "";
            extra += info.crystal ? (extra.Length > 0 ? "  ·  " : "") + "full damage vs mutants" : !info.ranged ? "weak vs mutants" : "";
            Txt(new Rect(r.x + 16, r.y + 26, 360, 18), $"damage {info.dmg:0}  ·  {extra}", small, Muted);
            if (G.player.Weapon == wpn) Txt(new Rect(r.xMax - 110, r.y + 13, 100, 20), "Equipped", new GUIStyle(small) { fontStyle = FontStyle.Bold }, Good);
            else if (Button(new Rect(r.xMax - 106, r.y + 7, 94, 32), "Equip", Accent)) G.player.SelectWeapon(wpn);
            if (wpn == Item.Bat || wpn == Item.Bow) UpgradeHint(wpn == Item.Bat);
        }

        bool anyPart = false;
        foreach (var part in Data.Parts) if (G.Has(part)) anyPart = true;
        if (anyPart)
        {
            Header("Upgrade parts");
            foreach (var part in Data.Parts)
            {
                if (!G.Has(part)) continue;
                var r = Row(36);
                bool bat = System.Array.IndexOf(Data.BatParts, part) >= 0;
                Txt(new Rect(r.x + 16, r.y + 8, 460, 22), $"{Data.Name(part)}  <color=#c9b89e><size=12>for your {(bat ? "bat" : "bow")} - use it at the {(bat ? "Workbench" : "Gunsmith")}</size></color>", body);
            }
        }

        Header("Food & meds");
        Line1("Eat it, share it with your workers (they gather 40% faster), or throw meat and berries as bait for animals.", tiny);
        bool anyHeal = false, workers = false;
        foreach (var sv in G.survivors) if (sv.IsWorker) workers = true;
        if (S.fedTime > 0) Line1($"Workers are well fed for {Mathf.CeilToInt(S.fedTime / 60f)} more min", small, Good);
        var foods = new System.Collections.Generic.List<Item>(Data.Heals);
        foods.Insert(0, Item.RawMeat);
        foreach (var it in foods)
        {
            if (!G.Has(it)) continue;
            anyHeal = true;
            var r = Row(52);
            Txt(new Rect(r.x + 16, r.y + 6, 260, 22), $"{Data.Name(it)}  <color=#c9b89e>x{S.items[(int)it]}</color>", h2);
            string what = it == Item.RawMeat ? "cook it at the campfire first" : $"+{Data.Heal(it)} health";
            var buff = Data.FoodBuff(it);
            if (buff != null) what += "  ·  " + buff;
            Txt(new Rect(r.x + 16, r.y + 28, r.width - 300, 18), what, small, it == Item.RawMeat ? Muted : Good);
            float bx = r.xMax - 12;
            var st = new GUIStyle(centerS) { fontSize = 13 };
            if (Data.IsBait(it))
            {
                bx -= 76;
                if (Button(new Rect(bx, r.y + 9, 70, 34), "Bait", new Color(0.6f, 0.4f, 0.3f), true, st))
                {
                    S.items[(int)it]--;
                    Bait.Throw(it, G.player.transform.position + G.player.aimDir * 2.2f);
                    Toast(it == Item.RawMeat ? "Meat thrown - wolves and boars will go for it" : "Berries dropped - boars will go for them");
                    Close();
                    return;
                }
            }
            if (Data.FeedSeconds(it) > 0)
            {
                bx -= 76;
                int n = Data.FeedCount(it);
                if (Button(new Rect(bx, r.y + 9, 70, 34), n > 1 ? $"Feed {n}" : "Feed", Blue, workers && S.items[(int)it] >= n, st)) G.FeedWorkers(it);
            }
            if (it != Item.RawMeat)
            {
                bx -= 76;
                bool hasBuff = buff != null;
                if (Button(new Rect(bx, r.y + 9, 70, 34), "Eat", Good, hasBuff || G.player.health < G.player.maxHealth, st)) G.player.Eat(it);
            }
        }
        if (!anyHeal) Line1("Pick berries, hunt animals for meat, or craft bandages.", small, Muted);
        DrawFarmGoods();
        GUILayout.EndScrollView();
    }

    // one line under the bat / bow: what it turns into next and which part that takes
    void UpgradeHint(bool bat)
    {
        int tier = bat ? Data.BatTier : Data.BowTier;
        var names = bat ? Data.BatTiers : Data.BowTiers;
        var parts = bat ? Data.BatParts : Data.BowParts;
        var r = Row(40);
        string lvl = $"<color=#ffd166>Lv {tier + 1}/{names.Length}</color>   ";
        if (tier >= parts.Length) { Txt(new Rect(r.x + 28, r.y + 10, 520, 20), lvl + "Fully upgraded!", small, Good); return; }
        var part = parts[tier];
        bool have = G.Has(part);
        Txt(new Rect(r.x + 28, r.y + 2, 560, 20), lvl + $"Next: <b>{names[tier + 1]}</b>  needs a {Data.Name(part)} " + (have ? "<color=#8fd65e>(you have it!)</color>" : "<color=#e8a0a0>(missing)</color>"), small, Cream);
        Txt(new Rect(r.x + 28, r.y + 20, 560, 18), have ? $"Go to the {(bat ? "Workbench" : "Gunsmith")} to upgrade." : "Find it: " + Data.PartWhere(part), tiny, Muted);
    }

    void RecipeRow(int i, Recipe rc)
    {
        bool unlocked = G.Unlocked(rc);
        bool owned = rc.single && rc.item != Item.None && G.Has(rc.item);
        bool afford = G.HasIngredients(rc);
        var r = Row(rc.desc != null ? 82 : 70);
        var icon = new Rect(r.x + 12, r.y + 12, 46, 46);
        RR(icon, !unlocked ? new Color(0.3f, 0.28f, 0.26f) : rc.time > 0 ? new Color(0.45f, 0.35f, 0.6f) : new Color(0.55f, 0.4f, 0.25f), 12);
        string ab = rc.name.Length > 2 ? rc.name.Substring(0, 2) : rc.name;
        string ik = Icons.OfRecipe(rc);
        var oldC = GUI.color; if (!unlocked) GUI.color = new Color(1, 1, 1, 0.35f);
        bool drew = Pic(icon.center, 46, ik);
        GUI.color = oldC;
        if (!drew || !unlocked) Txt(drew ? new Rect(icon.x, icon.yMax - 18, icon.width, 18) : icon, unlocked ? ab : "Lv" + rc.minLevel, new GUIStyle(centerS) { fontSize = drew ? 11 : unlocked ? 16 : 13 }, Color.white, true);
        if (rc.item != Item.None) TipThing(icon, Chests.K(rc.item)); else Tip(icon, ik, rc.name, rc.desc ?? "");
        var chain = Data.ChainOf(rc.item, out int ci);
        string label = chain != null && ci > 0 && G.Has(chain[ci - 1]) ? "Upgrade: " + rc.name : rc.name; // v0.36: replaces the one you have
        Txt(new Rect(r.x + 70, r.y + 8, 300, 22), label, h2, unlocked ? Cream : Muted);
        float t = G.CraftTime(rc);
        Txt(new Rect(r.x + 70 + label.Length * 9.5f + 10, r.y + 11, 120, 18), t > 0 ? $"{t:0}s" : "instant", small, t > 0 ? new Color(0.8f, 0.7f, 1f) : Muted);
        if (!unlocked)
        {
            Txt(new Rect(r.x + 70, r.y + 38, 400, 20), $"Upgrade this station to level {rc.minLevel} to unlock", small, Muted);
            return;
        }
        CostChips(r.x + 70, r.y + 36, rc.cost, rc.needItem, rc.needCount, rc.needItem2, rc.needCount2);
        if (rc.desc != null) Txt(new Rect(r.x + 70, r.y + 62, 420, 18), rc.desc, tiny);
        if (owned) { Txt(new Rect(r.xMax - 110, r.y + 24, 100, 22), "Owned", new GUIStyle(body) { fontStyle = FontStyle.Bold }, Good); return; }
        if (rc.single) { if (Button(new Rect(r.xMax - 112, r.y + 17, 100, 36), "Craft", Accent, afford)) G.Craft(i); return; }
        // v0.44 playtest ("let me pick how many to craft", like Last Day on Earth): - n + / Max, then Craft xN.
        // Paid up front; a timed recipe makes them one after another at the station, also while you're away.
        int max = G.MaxCraft(rc);
        int n = Mathf.Clamp(craftN.TryGetValue(i, out var cn) ? cn : 1, 1, Mathf.Max(1, max));
        float bx = r.xMax - 284;
        if (Button(new Rect(bx, r.y + 19, 32, 32), "-", Muted, n > 1)) n--;
        Txt(new Rect(bx + 34, r.y + 24, 40, 22), n.ToString(), new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });
        if (Button(new Rect(bx + 76, r.y + 19, 32, 32), "+", Muted, n < max)) n++;
        if (Button(new Rect(bx + 112, r.y + 19, 52, 32), "Max", Muted, max > 1)) n = max;
        craftN[i] = n;
        if (n > 1 && t > 0) Txt(new Rect(bx, r.y + 52, 170, 16), $"{n} x {t:0}s = {(t * n >= 60 ? $"{Mathf.FloorToInt(t * n / 60)}m {Mathf.CeilToInt(t * n % 60)}s" : $"{t * n:0}s")}", tiny, Muted);
        if (Button(new Rect(r.xMax - 112, r.y + 17, 100, 36), n > 1 ? $"Craft x{n}" : "Craft", Accent, afford)) G.Craft(i, n);
    }
    readonly Dictionary<int, int> craftN = new Dictionary<int, int>();

    void DrawCraftList(StationType st, bool withScroll = true)
    {
        var job = G.JobAt(st);
        if (job != null)
        {
            var jr = Data.Recipes[job.recipe];
            var r = GUILayoutUtility.GetRect(10, 62, GUILayout.ExpandWidth(true));
            RR(r, new Color(0.3f, 0.24f, 0.14f), 12);
            int batch = job.left > 0 ? job.left + 1 : 1;
            Txt(new Rect(r.x + 16, r.y + 8, 400, 22), batch > 1 ? $"Crafting <b>{jr.name}</b>  <color=#c9b89e>{batch} to go</color>" : $"Crafting <b>{jr.name}</b>", body);
            float total = Mathf.Max(1, job.each > 0 ? job.each : G.CraftTime(jr));
            Bar(new Rect(r.x + 16, r.y + 36, r.width - 260, 12), 1f - GameManager.RemainingThis(job) / total, Accent);
            float rem = GameManager.Remaining(job);
            Txt(new Rect(r.xMax - 236, r.y + 32, 64, 20), rem >= 60 ? $"{Mathf.FloorToInt(rem / 60)}m {Mathf.CeilToInt(rem % 60)}s" : Mathf.CeilToInt(rem) + "s", small, Muted);
            if (Button(new Rect(r.xMax - 170, r.y + 14, 156, 34), $"Finish · {GameManager.SkipCost(job)} gold", GoldBtn)) G.Skip(job);
            GUILayout.Space(8);
        }
        Line1("Uses camp storage first, then your backpack. Simple items are instant; special items take time.", tiny);
        if (withScroll) scroll = GUILayout.BeginScrollView(scroll);
        for (int i = 0; i < Data.Recipes.Count; i++)
        {
            var rc = Data.Recipes[i];
            if (rc.station != st) continue;
            if (rc.show != null && !rc.show()) continue;
            if (rc.single && Data.ChainOf(rc.item, out _) != null && G.Has(rc.item)) continue; // v0.36: already upgraded past this
            RecipeRow(i, rc);
        }
        if (withScroll) GUILayout.EndScrollView();
    }

    // building window: level + upgrade, then whatever the building does
    void DrawBuilding()
    {
        if (buildingId == null || !Data.Buildings.TryGetValue(buildingId, out var def)) { win = Win.None; return; }
        scroll = GUILayout.BeginScrollView(scroll);
        int lvl = G.BLevel(buildingId);
        var r = Row(def.maxLevel > 1 ? 112 : 70);
        Txt(new Rect(r.x + 16, r.y + 10, 300, 22), $"Level {lvl}" + (def.maxLevel > 1 ? $" / {def.maxLevel}" : ""), h2, Gold);
        for (int i = 0; i < def.maxLevel; i++) Dot(new Vector2(r.x + 140 + i * 18, r.y + 21), 6, i < lvl ? Gold : new Color(1, 1, 1, 0.15f));
        Txt(new Rect(r.x + 16, r.y + 36, r.width - 32, 20), def.effects[Mathf.Clamp(lvl - 1, 0, def.effects.Length - 1)], small, Muted);
        if (G.CanUpgrade(buildingId, out var cost))
        {
            Txt(new Rect(r.x + 16, r.y + 58, r.width - 160, 20), $"<b>Next:</b> {def.effects[lvl]}", small);
            CostChips(r.x + 16, r.y + 80, cost);
            if (Button(new Rect(r.xMax - 132, r.y + 62, 118, 38), "Upgrade", Accent, G.CanAfford(cost) && !G.Wrecked(buildingId)))
                G.Upgrade(buildingId, G.world.Spot(buildingId));
        }
        else if (def.maxLevel > 1) Txt(new Rect(r.x + 16, r.y + 62, 300, 20), "Fully upgraded!", small, Good);

        if (RepairRow(buildingId)) { Line1("Can't use it until it's repaired.", small, Muted); GUILayout.EndScrollView(); return; }

        switch (buildingId)
        {
            case "stash":
                Header("Camp storage");
                for (int i = 0; i < Data.ResCount; i++)
                {
                    if (!G.S.discovered[i]) continue;
                    var rr = Row(34);
                    ResIcon(new Vector2(rr.x + 20, rr.y + 17), 8, i);
                    Txt(new Rect(rr.x + 38, rr.y + 8, 200, 20), Data.ResNames[i], body);
                    Txt(new Rect(rr.xMax - 116, rr.y + 8, 100, 20), $"<b>{G.S.stored[i]}</b>", new GUIStyle(body) { alignment = TextAnchor.UpperRight });
                }
                Line1($"Workers gather offline for up to {G.OfflineCapSeconds / 3600f:0} hours.", tiny);
                break;
            case "house1":
            case "house2":
                Line1($"Camp beds: {G.UsedHousing} used / {G.HousingSlots} total" + (G.Bunks > 0 ? $"  ({G.Bunks} bunk bed{(G.Bunks > 1 ? "s" : "")})" : ""), body);
                Line1("Need more? Build Bunk Beds in camp (Build menu).", small, Muted);
                DrawMood();
                break;
            case "scout":
                DrawExpeditions();
                break;
            case "workshop":
                if (G.survivors.Exists(x => x.robot))
                {
                    Header("Your robots");
                    foreach (var rb in G.survivors)
                    {
                        if (!rb.robot) continue;
                        var rr = Row(44);
                        string job = rb.Role == 0 ? (rb.Save.assigned >= 0 ? "gathering " + Data.ResNames[rb.Save.assigned] : "idle") : rb.Role == 1 ? (rb.Broken ? "<color=#ff8a7a>broken down!</color>" : new[] { "following you", "carrying a load home", "resting", "coming back to you", "" }[Mathf.Clamp(rb.Save.haul, 0, 4)]) : "guarding camp";
                        Txt(new Rect(rr.x + 16, rr.y + 12, 400, 22), $"{rb.displayName}  <color=#c9b89e><size=12>{job}</size></color>", body);
                        if (Button(new Rect(rr.xMax - 106, rr.y + 5, 94, 34), "Manage", Accent)) OpenSurvivor(rb);
                    }
                    Line1($"Helpers {G.RobotCount(0)}/{GameManager.MaxRobots[0]}  ·  Hauler {G.RobotCount(1)}/{GameManager.MaxRobots[1]}  ·  Guards {G.RobotCount(2)}/{GameManager.MaxRobots[2]}", tiny);
                }
                goto default;
            case "radio":
                if (LBtn("Open the map (fast travel)", Accent)) Open(Win.Map);
                break;
            default:
                if (def.station.HasValue)
                {
                    string runner = buildingId == "gunsmith" ? "rook" : buildingId == "workshop" ? "ada" : buildingId == "lab" ? "ilse" : null;
                    var sv = runner != null ? G.world.SurvivorById(runner) : null;
                    Header("Crafting");
                    if (runner != null && (sv == null || sv.Save.state < 2))
                        Line1("Nobody's running this station yet. Find the right survivor and they'll move in.", small, Muted);
                    else DrawCraftList(def.station.Value, false);
                }
                break;
        }
        GUILayout.EndScrollView();
    }

    void Portrait(Rect r, Survivor sv)
    {
        Dot(r.center, r.width / 2, Panel2);
        Dot(r.center, r.width / 2 - 3, sv.shirtColor);
        Dot(r.center + new Vector2(0, -4), r.width * 0.3f, sv.skinColor);
        var eye = sv.robot ? new Color(0.3f, 0.95f, 1f) : new Color(0.1f, 0.1f, 0.1f);
        Dot(r.center + new Vector2(-5, -6), 2, eye);
        Dot(r.center + new Vector2(5, -6), 2, eye);
    }

    void Say(Survivor sv, string line)
    {
        var r = GUILayoutUtility.GetRect(10, 70, GUILayout.ExpandWidth(true));
        Portrait(new Rect(r.x, r.y + 6, 56, 56), sv);
        var b = new Rect(r.x + 70, r.y, r.width - 70, 66);
        RR(b, Panel2, 14);
        Txt(new Rect(b.x + 14, b.y + 10, b.width - 28, b.height - 16), line, body);
        GUILayout.Space(6);
    }

    // a raided building's damage + Repair button; true if it's wrecked (can't be used until repaired).
    // Shown in the building's window and (v0.44 playtest) in its keeper's window: Ruvim and Rook stand right in front
    // of their stations, so E usually talks to them and the building's own window never opened.
    bool RepairRow(string bid)
    {
        if (bid == null || System.Array.IndexOf(GameManager.RaidableBuildings, bid) < 0 || G.BuildingDamage(bid) <= 0) return false;
        bool wrecked = G.Wrecked(bid);
        var dr = Row(70);
        float hpf = 1f - G.BuildingDamage(bid) / G.BuildingMaxHp(bid);
        string what = Data.Buildings.TryGetValue(bid, out var bd) && win != Win.Building ? bd.title + ": " : "";
        Txt(new Rect(dr.x + 16, dr.y + 8, dr.width - 150, 22), what + (wrecked ? "Wrecked by raiders!" : "Damaged in a raid"), h2, wrecked ? Bad : Gold);
        Bar(new Rect(dr.x + 16, dr.y + 34, 200, 10), hpf, wrecked ? Bad : Gold);
        var rc = G.RepairCost(bid);
        CostChips(dr.x + 230, dr.y + 30, rc);
        if (Button(new Rect(dr.xMax - 120, dr.y + 16, 106, 38), "Repair", Good, G.CanAfford(rc))) G.Repair(bid);
        return wrecked;
    }

    void DrawSurvivor()
    {
        var sv = survivor;
        if (sv == null) { win = Win.None; return; }
        var save = sv.Save;
        scroll = GUILayout.BeginScrollView(scroll);

        if (talkReply != null) Say(sv, talkReply);

        if (save.state == 0)
        {
            foreach (var l in sv.intro) Say(sv, l);
            GUILayout.Space(6);
            var r = Row(64);
            Txt(new Rect(r.x + 16, r.y + 8, 300, 20), "TASK", tiny, Accent);
            Txt(new Rect(r.x + 16, r.y + 26, 360, 24), sv.TaskText, h2);
            bool met = sv.TaskDone;
            Txt(new Rect(r.xMax - 190, r.y + 24, 180, 20), met ? "You have it!" : "Not yet", new GUIStyle(body) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight }, met ? Good : Bad);
            if (!sv.special) Line1($"Camp beds used: {G.UsedHousing}/{G.HousingSlots}", small, Muted);
            GUILayout.Space(8);
            if (LBtn("Give it to " + sv.displayName, Good, met)) sv.TryRecruit();
            GUILayout.EndScrollView();
            return;
        }

        // main-quest conversation
        var talk = G.quests.TalkStepFor(sv.id);
        if (talk != null && LBtn("» " + talk.talkButton, Blue)) { talkReply = talk.talkLine; G.quests.CompleteTalk(talk); }

        // personal side quests
        var mine = G.sideQuests.ForGiver(sv.id);
        if (mine.Count > 0)
        {
            Header("Personal quest");
            foreach (var q in mine)
            {
                if (!G.sideQuests.IsOn(q))
                {
                    if (talkReply == null) Say(sv, q.offer);
                    var r = Row(46);
                    Txt(new Rect(r.x + 16, r.y + 6, 300, 20), q.title, h2);
                    Txt(new Rect(r.x + 16, r.y + 26, 360, 18), "Reward: " + q.rewardText, small, Gold);
                    if (Button(new Rect(r.xMax - 112, r.y + 6, 100, 34), "Accept", Blue)) { G.sideQuests.Accept(q); talkReply = null; }
                }
                else
                {
                    bool ready = G.sideQuests.Ready(q);
                    var r = Row(46);
                    Txt(new Rect(r.x + 16, r.y + 6, 300, 20), q.title, h2);
                    Txt(new Rect(r.x + 16, r.y + 26, 360, 18), ready ? "Ready to hand in!" : G.sideQuests.Progress(q), small, ready ? Good : Muted);
                    if (Button(new Rect(r.xMax - 112, r.y + 6, 100, 34), "Hand in", Good, ready)) { talkReply = q.thanks; G.sideQuests.TurnIn(q); }
                }
            }
        }

        if (sv.special)
        {
            if (save.state == 1)
            {
                string stationName = sv.station == StationType.Gunsmith ? "Gunsmith Stand" : sv.station == StationType.Lab ? "Lab" : "Workshop";
                Say(sv, $"Thanks, friend. Build me a {stationName} at your camp and I'll move in and set up shop.");
            }
            else
            {
                string sb = Data.StationBuilding(sv.station);
                if (G.Wrecked(sb))
                {
                    if (talkReply == null) Say(sv, sv.station == StationType.Gunsmith ? "Raiders smashed my stand. Help me fix it and I'll get back to work." : sv.station == StationType.Lab ? "They wrecked the lab! Everything's broken. We have to repair it." : "Raiders wrecked my workshop! Fix it up and I'll get right back to building.");
                    RepairRow(sb);
                    GUILayout.EndScrollView();
                    return;
                }
                if (talkReply == null && mine.Count == 0) Say(sv, sv.station == StationType.Gunsmith ? "What can I make for you?" : sv.station == StationType.Lab ? "The crystal can be tuned... let me show you." : "Let's build something incredible.");
                RepairRow(sb);
                Header($"{Data.Buildings[sb].title} (level {G.StationLevel(sv.station)})");
                DrawCraftList(sv.station, false);
            }
            GUILayout.EndScrollView();
            return;
        }

        if (sv.robot && sv.Role != 0)
        {
            Say(sv, sv.Role == 1 ? "HAULER ONLINE. I will follow you. When your backpack is full I will carry the load home, rest, and come back. Keep Spare Parts handy." : "GUARD ONLINE. Patrolling camp. Hostiles in range will be engaged.");
            GUILayout.EndScrollView();
            return;
        }

        if (talkReply == null && mine.Count == 0)
            Say(sv, sv.robot ? "Beep boop. Ready to work." : save.assigned >= 0 ? $"Gathering {Data.ResNames[save.assigned]}, boss. Want me on something else?" : "What should I work on, boss?");
        if (sv.Bonus) Line1("<color=#9be37a>Motivated: gathers 50% faster</color>", small);
        if (sv.Perk != null) Line1($"<color=#ffd461>Camp perk: {sv.Perk}</color>", small);
        Header("Assign to (per minute)");
        GUILayout.BeginHorizontal();
        int shownRes = 0;
        for (int i = 0; i < Data.ResCount; i++)
        {
            if (!G.S.discovered[i]) continue;
            if (shownRes++ == 5) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); } // 5 per row
            bool cur = save.assigned == i;
            var r = GUILayoutUtility.GetRect(110, 64, GUILayout.Width(118), GUILayout.Height(64));
            if (Button(r, "", cur ? new Color(0.35f, 0.55f, 0.3f) : new Color(0.32f, 0.27f, 0.22f))) sv.Assign(i);
            ResIcon(new Vector2(r.x + 18, r.y + 20), 8, i);
            Txt(new Rect(r.x + 32, r.y + 10, r.width - 34, 20), Data.ResNames[i], new GUIStyle(body) { fontStyle = FontStyle.Bold }, Color.white);
            Txt(new Rect(r.x + 12, r.y + 36, r.width - 14, 18), $"{sv.RatePerMin(i):0.#}/min", small, cur ? Cream : Muted);
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        if (save.assigned >= 0 && LBtn("Take a break (unassign)", new Color(0.4f, 0.34f, 0.28f), true, 0, 32)) sv.Assign(-1);

        Header("All workers");
        Line1($"Camp mood: <b>{G.MoodName}</b> ({G.Mood}/100)" + (G.MoodMult > 1 ? "  <color=#9be37a>+15% gathering</color>" : G.MoodMult < 1 ? "  <color=#ff8a7a>-20% gathering</color>" : "") + "  ·  details in a House", small);
        var wr = Row(52);
        Txt(new Rect(wr.x + 16, wr.y + 8, 400, 20), $"Level {G.S.workerLevel}" + (G.Boosted ? "  <color=#9be37a>BOOSTED x2</color>" : ""), h2);
        Txt(new Rect(wr.x + 16, wr.y + 28, 400, 18), $"Offline gathering up to {G.OfflineCapSeconds / 3600f:0}h", small, Muted);
        var cost = Data.C(wood: 15 * G.S.workerLevel, scrap: 10 * G.S.workerLevel);
        GUILayout.BeginHorizontal();
        if (LBtn($"Upgrade ({Data.CostText(cost)})", Accent, G.CanAfford(cost), 300)) { G.Pay(cost); G.S.workerLevel++; G.S.AddStat("upgrades"); Toast("Workers upgraded! They gather faster now."); }
        GUILayout.Space(8);
        if (LBtn("Boost x2 · 10 min · 30 gold", GoldBtn))
        {
            if (G.S.coins >= 30) { G.S.coins -= 30; G.Boost(10); } else { Toast("Not enough gold"); Open(Win.Shop); }
        }
        GUILayout.EndHorizontal();
        if (Ads.Platform) { GUILayout.Space(6); if (LBtn("Watch ad: boost 5 min", Blue)) { win = Win.None; G.ads.Rewarded(() => G.Boost(5)); } }
        GUILayout.EndScrollView();
    }

    void DrawNote()
    {
        var r = GUILayoutUtility.GetRect(10, 290, GUILayout.ExpandWidth(true));
        RR(r, new Color(0.96f, 0.92f, 0.8f), 10);
        for (float y = r.y + 34; y < r.yMax - 8; y += 24) RR(new Rect(r.x + 14, y, r.width - 28, 1), new Color(0.6f, 0.7f, 0.85f, 0.4f), 0);
        Txt(new Rect(r.x + 20, r.y + 16, r.width - 40, r.height - 24), noteBody, new GUIStyle(body) { fontSize = 15 }, new Color(0.25f, 0.2f, 0.15f));
        GUILayout.Space(10);
        if (LBtn("Close", Accent)) Close();
    }


    void DrawBuild()
    {
        bool inCamp = World.InBase(G.player.transform.position, 6f) || World.InHomeBiome(G.player.transform.position); // v0.36: the Suburb round camp too
        Line1(inCamp ? "Pick something, then place it where you want (green = it fits). Enemies leave you alone while you build."
                     : "<color=#ff9a8a>Go back to your camp to build.</color>", body);
        Line1("Big buildings are rebuilt and upgraded from the ruins around camp - walk up and press E.", tiny);
        // v0.44 playtest: after a raid there was no obvious way to fix a wrecked building (only walking up to it and
        // pressing E). Every damaged building can be repaired from here too
        foreach (var bid in GameManager.RaidableBuildings)
        {
            if (!G.Built(bid) || G.BuildingDamage(bid) <= 0) continue;
            bool wrecked = G.Wrecked(bid);
            var rr = Row(58);
            Glyph("hammer", new Vector2(rr.x + 24, rr.y + 29), 13, wrecked ? Bad : Gold);
            Txt(new Rect(rr.x + 44, rr.y + 7, 330, 22), $"{Data.Buildings[bid].title}: " + (wrecked ? "<color=#ff8a7a>wrecked</color>" : "damaged"), h2);
            Bar(new Rect(rr.x + 44, rr.y + 34, 130, 8), 1f - G.BuildingDamage(bid) / G.BuildingMaxHp(bid), wrecked ? Bad : Gold);
            var rc = G.RepairCost(bid);
            CostChips(rr.x + 190, rr.y + 28, rc);
            if (Button(new Rect(rr.xMax - 112, rr.y + 11, 100, 36), "Repair", Good, inCamp && G.CanAfford(rc))) G.Repair(bid);
        }
        GUILayout.BeginHorizontal();
        if (LBtn($"Demolish mode (get {Mathf.RoundToInt(Placed.Refund * 100)}% back)", new Color(0.6f, 0.35f, 0.3f), inCamp && Placed.All.Count > 0)) StartDemolish();
        GUILayout.EndHorizontal();
        // v0.31: the camp starts open; fence or wall its whole edge in one go (the road stays open)
        GUILayout.BeginHorizontal();
        foreach (int ft in new[] { 1, 5 })
        {
            int need = inCamp ? G.world.FenceCamp(ft, true) : 0;
            string what = ft == 1 ? "Fence" : "Wall";
            if (LBtn(need > 0 ? $"{what} the camp ({need} pieces, {Data.CostText(Data.DecorCosts[ft])} each)" : $"{what} the camp (done)", ft == 1 ? GoldBtn : new Color(0.6f, 0.35f, 0.3f), inCamp && need > 0 && G.CanAfford(Data.DecorCosts[ft])))
            {
                int n = G.world.FenceCamp(ft, false);
                Sfx.Play(Sfx.Build, 0.7f);
                Toast(n >= need ? $"Built {n} {what.ToLower()} pieces round the camp" : $"Built {n} {what.ToLower()} pieces - not enough materials for the rest");
            }
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        scroll = GUILayout.BeginScrollView(scroll);
        for (int i = 0; i < Data.DecorNames.Length; i++)
        {
            var c = Data.DecorCosts[i];
            bool unlocked = G.world.DecorUnlocked(i, out var why);
            var r = Row(70);
            var icon = new Rect(r.x + 12, r.y + 12, 46, 46);
            RR(icon, !unlocked ? new Color(0.3f, 0.28f, 0.26f) : i >= 5 && i <= 7 ? new Color(0.6f, 0.35f, 0.3f) : new Color(0.4f, 0.55f, 0.35f), 12);
            var oc = GUI.color; if (!unlocked) GUI.color = new Color(1, 1, 1, 0.35f);
            bool dp = Pic(icon.center, 50, Icons.OfDecor(i));
            GUI.color = oc;
            if (!dp) Txt(icon, Data.DecorNames[i].Substring(0, 2), new GUIStyle(centerS) { fontSize = 16 }, Color.white, true);
            Tip(icon, Icons.OfDecor(i), Data.DecorNames[i], Data.DecorNotes[i]);
            Txt(new Rect(r.x + 70, r.y + 8, 440, 22), Data.DecorNames[i] + $"  <color=#c9b89e><size=12>{Data.DecorNotes[i]}</size></color>", h2, unlocked ? Cream : Muted);
            if (!unlocked) { Txt(new Rect(r.x + 70, r.y + 38, 400, 20), why, small, Muted); continue; }
            var part = Data.DecorPart(i);
            CostChips(r.x + 70, r.y + 36, c, part, part != Item.None ? 1 : 0);
            if (Button(new Rect(r.xMax - 112, r.y + 17, 100, 36), "Build", Accent, inCamp && G.CanAfford(c) && (part == Item.None || G.Has(part)))) StartPlacing(i);
        }
        GUILayout.EndScrollView();
    }

    void ShopCard(Rect r, string title, string sub, string price, Color c, bool enabled, Action onBuy)
    {
        RR(r, Panel2, 14);
        RR(new Rect(r.x, r.y, r.width, 6), c, 3);
        Txt(new Rect(r.x + 14, r.y + 14, r.width - 28, 22), title, h2);
        Txt(new Rect(r.x + 14, r.y + 38, r.width - 28, 40), sub, small, Muted);
        if (Button(new Rect(r.x + 12, r.yMax - 46, r.width - 24, 34), price, c, enabled)) onBuy();
    }

    void ProductCard(Rect r, string id, Color c)
    {
        var p = G.store.Get(id);
        if (p == null) return;
        bool owned = G.store.Owned(p);
        ShopCard(r, p.title, p.desc, owned ? "Owned" : p.price, c, !owned, () => G.store.Purchase(id));
    }

    void DrawShop()
    {
        var S = G.S;
        Line1($"You have <color=#ffd461><b>{S.coins}</b></color> gold" + (G.store.TestMode ? "   <color=#c9b89e><size=12>(test store - nothing is charged)</size></color>" : ""), body);
        scroll = GUILayout.BeginScrollView(scroll);
        Header("Gold coins");
        var row = GUILayoutUtility.GetRect(10, 130, GUILayout.ExpandWidth(true));
        float cw = (row.width - 20) / 3f;
        ProductCard(new Rect(row.x, row.y, cw, 126), "coins_100", GoldBtn);
        ProductCard(new Rect(row.x + cw + 10, row.y, cw, 126), "coins_550", GoldBtn);
        ProductCard(new Rect(row.x + (cw + 10) * 2, row.y, cw, 126), "coins_1200", GoldBtn);
        if (Ads.Platform) { GUILayout.Space(4); if (LBtn("Watch an ad: +10 gold", Blue)) { win = Win.None; G.ads.Rewarded(() => { S.coins += 10; Toast("+10 gold"); }); } }

        Header("Packs & passes");
        row = GUILayoutUtility.GetRect(10, 130, GUILayout.ExpandWidth(true));
        float hw = (row.width - 10) / 2f;
        ProductCard(new Rect(row.x, row.y, hw, 126), "starter_pack", Good);
        ProductCard(new Rect(row.x + hw + 10, row.y, hw, 126), "ad_free", Blue);

        Header("Spend gold");
        row = GUILayoutUtility.GetRect(10, 130, GUILayout.ExpandWidth(true));
        bool hasGoldOutfit = G.HasFlag("goldoutfit");
        ShopCard(new Rect(row.x, row.y, cw, 126), "Resource Crate", "+25 Wood, +25 Stone, +10 Scrap, +15 Fiber", "40 gold", Accent, S.coins >= 40, () =>
        {
            S.coins -= 40; G.AddStored(Res.Wood, 25); G.AddStored(Res.Stone, 25); G.AddStored(Res.Scrap, 10); G.AddStored(Res.Fiber, 15);
            Sfx.Play(Sfx.Coin); Toast("Crate delivered to camp!");
        });
        ShopCard(new Rect(row.x + cw + 10, row.y, cw, 126), "Worker Boost", "All workers x2 for 10 minutes", "30 gold", Accent, S.coins >= 30, () => { S.coins -= 30; G.Boost(10); });
        ShopCard(new Rect(row.x + (cw + 10) * 2, row.y, cw, 126), "Golden Outfit", "Shiny cosmetic shirt", hasGoldOutfit ? "Owned" : "80 gold", Gold, !hasGoldOutfit && S.coins >= 80, () =>
        {
            S.coins -= 80; G.SetFlag("goldoutfit"); S.shirt = Models.GoldShirt; G.player.BuildModel(); Toast("Looking shiny!");
        });
        GUILayout.Space(6);
        if (LBtn("Restore purchases", Dim, true, 0, 30)) G.store.Restore();
        GUILayout.EndScrollView();
    }

    void DrawTasks()
    {
        var tk = G.tasks;
        Tabs("Daily", "Weekly", "Login calendar");
        scroll = GUILayout.BeginScrollView(scroll);
        if (tab == 2) DrawCalendar();
        else
        {
            bool daily = tab == 0;
            if (daily) { var span = Tasks.UntilTomorrow; Line1($"New tasks in {span.Hours}h {span.Minutes}m", tiny); }
            else Line1("New tasks every Monday", tiny);
            foreach (var t in daily ? tk.Daily() : tk.Weekly())
            {
                int pr = tk.Progress(t, daily);
                bool claimed = tk.Claimed(t, daily);
                var r = Row(62);
                Txt(new Rect(r.x + 16, r.y + 8, 400, 22), t.text, h2, claimed ? Muted : Cream);
                Bar(new Rect(r.x + 16, r.y + 38, r.width - 200, 10), pr / (float)t.need, claimed ? Good : Accent);
                Txt(new Rect(r.xMax - 176, r.y + 33, 60, 20), $"{pr}/{t.need}", small, Muted);
                if (claimed) Txt(new Rect(r.xMax - 108, r.y + 20, 96, 22), "Claimed", new GUIStyle(body) { fontStyle = FontStyle.Bold }, Good);
                else if (Button(new Rect(r.xMax - 110, r.y + 13, 98, 36), $"+{t.gold} gold", GoldBtn, tk.CanClaim(t, daily))) tk.Claim(t, daily);
            }
        }
        GUILayout.EndScrollView();
    }

    void DrawCalendar()
    {
        var S = G.S;
        Line1($"Login streak: <b>{Mathf.Max(1, S.streak)}</b> day(s). Come back tomorrow to keep it going!", body);
        GUILayout.Space(6);
        var area = GUILayoutUtility.GetRect(10, 150, GUILayout.ExpandWidth(true));
        float w = (area.width - 6 * 8) / 7f;
        int day = G.tasks.LoginDay;
        for (int i = 0; i < 7; i++)
        {
            var r = new Rect(area.x + i * (w + 8), area.y, w, 140);
            bool past = i < day || (i == day && S.loginClaimed);
            bool today = i == day && !S.loginClaimed;
            RR(r, today ? new Color(0.45f, 0.32f, 0.12f) : past ? new Color(0.25f, 0.35f, 0.22f) : Panel2, 12);
            if (today) Outline(r, Gold, 2.5f, 12);
            Txt(new Rect(r.x, r.y + 10, w, 18), "DAY " + (i + 1), new GUIStyle(centerS) { fontSize = 12 }, today ? Gold : Muted);
            Dot(new Vector2(r.center.x, r.y + 56), 18, i == 6 ? Purple : Gold);
            Txt(new Rect(r.x, r.y + 44, w, 24), past ? "✓" : "", new GUIStyle(centerS) { fontSize = 18 }, Color.white);
            Txt(new Rect(r.x + 4, r.y + 84, w - 8, 50), Tasks.LoginText[i], new GUIStyle(small) { alignment = TextAnchor.UpperCenter, fontSize = 11 });
        }
        GUILayout.Space(8);
        if (LBtn(S.loginClaimed ? "Come back tomorrow!" : "Claim today's reward", GoldBtn, !S.loginClaimed)) G.tasks.ClaimLogin();
    }

    void DrawJournal()
    {
        Tabs("Story", "People", "Bestiary", "Resources", "Achievements");
        scroll = GUILayout.BeginScrollView(scroll);
        switch (tab)
        {
            case 0:
                {
                    var q = G.quests.Current;
                    Header("Current goal");
                    var r = Row(58);
                    Txt(new Rect(r.x + 16, r.y + 8, 500, 22), q != null ? q.title : "-", h2);
                    Txt(new Rect(r.x + 16, r.y + 30, r.width - 32, 24), q != null ? q.hint : "", small, Muted);
                    Header($"Story progress  ·  {Mathf.Min(G.S.quest, G.quests.steps.Count)}/{G.quests.steps.Count} steps");
                    for (int i = Mathf.Max(0, G.S.quest - 6); i < G.S.quest && i < G.quests.steps.Count; i++)
                        Line1("<color=#9be37a>✓</color>  " + G.quests.steps[i].title, small, Muted);
                    Header("Found notes");
                    bool any = false;
                    foreach (var n in FindObjectsByType<NotePickup>(FindObjectsSortMode.None))
                    {
                        if (!G.HasFlag(n.id)) continue;
                        any = true;
                        if (LBtn("Read: " + n.title, Dim, true, 0, 32)) OpenNote(n.title, n.body);
                        GUILayout.Space(4);
                    }
                    if (!any) Line1("No notes found yet.", small, Muted);
                    Header($"Ellie's diary  ·  {G.S.Stat("pages")}/{Diary.Pages.Length} pages");
                    bool anyPage = false;
                    for (int i = 0; i < Diary.Pages.Length; i++)
                    {
                        if (!G.HasFlag("page_" + i)) continue;
                        anyPage = true;
                        if (LBtn("Read: " + Diary.Titles[i], Dim, true, 0, 32)) OpenNote(Diary.Titles[i], Diary.Pages[i]);
                        GUILayout.Space(4);
                    }
                    if (!anyPage) Line1("Search the houses on Maple Street - someone left a diary behind.", small, Muted);
                    int total = 0, found = 0, houses = 0, cleared = 0;
                    foreach (var w in WalkIn.All)
                    {
                        if (w.spots.Count == 0) continue;
                        houses++;
                        total += w.spots.Count;
                        int l = w.Left;
                        found += w.spots.Count - l;
                        if (l == 0) cleared++;
                    }
                    Header("Scavenging");
                    Line1($"Places searched: <b>{found}</b>/{total}   ·   Buildings cleared: <b>{cleared}</b>/{houses}", small);
                    Header("Side quests");
                    foreach (var sq in G.sideQuests.all)
                    {
                        bool done = G.sideQuests.IsDone(sq), on = G.sideQuests.IsOn(sq);
                        if (!done && !on) continue;
                        Line1((done ? "<color=#9be37a>✓</color>  " : "•  ") + $"{sq.title}  <color=#c9b89e>({G.sideQuests.Giver(sq)})</color>" + (on ? "  -  " + G.sideQuests.Progress(sq) : ""), small);
                    }
                    Line1($"{G.sideQuests.DoneCount}/{G.sideQuests.all.Count} side quests done", tiny);
                    break;
                }
            case 1:
                foreach (var sv in G.survivors)
                {
                    if (sv.robot) continue;
                    bool met = sv.Save.state > 0 || G.HasFlag("seen_p_" + sv.id) || Vector3.Distance(sv.transform.position, G.player.transform.position) < 8f;
                    var r = Row(78);
                    Portrait(new Rect(r.x + 10, r.y + 10, 56, 56), sv);
                    Txt(new Rect(r.x + 78, r.y + 8, 300, 22), met ? sv.displayName : "???", h2);
                    Txt(new Rect(r.x + 78 + 160, r.y + 10, 200, 18), sv.Save.state > 0 ? (sv.special ? "runs a station" : sv.Away ? "on an expedition" : "lives at camp") : met ? "met" : "not met yet", small, sv.Save.state > 0 ? Good : Muted);
                    Txt(new Rect(r.x + 78, r.y + 32, r.width - 90, 44), met && Data.Bios.TryGetValue(sv.id, out var bio) ? bio : "Keep exploring to meet this survivor.", small, Muted);
                }
                if (G.S.robots > 0) Line1($"Robots built: {G.S.robots}", small);
                break;
            case 2:
                foreach (EnemyKind k in Enum.GetValues(typeof(EnemyKind)))
                {
                    bool seen = G.HasFlag("seen_" + k) || G.S.Stat("kill_" + k) > 0;
                    var info = Data.Enemy(k);
                    var r = Row(58);
                    RR(new Rect(r.x + 12, r.y + 12, 34, 34), seen ? (info.boss ? Bad : new Color(0.45f, 0.4f, 0.35f)) : new Color(0.25f, 0.23f, 0.21f), 10);
                    Txt(new Rect(r.x + 12, r.y + 12, 34, 34), seen ? (info.boss ? "B" : info.name.Substring(0, 1)) : "?", centerS, Color.white);
                    Txt(new Rect(r.x + 58, r.y + 6, 300, 22), seen ? info.name : "???", h2, info.boss && seen ? Gold : Cream);
                    Txt(new Rect(r.xMax - 140, r.y + 8, 128, 20), seen ? $"defeated: {G.S.Stat("kill_" + k)}" : "", new GUIStyle(small) { alignment = TextAnchor.UpperRight }, Muted);
                    Txt(new Rect(r.x + 58, r.y + 28, r.width - 70, 28), seen ? info.desc : "Not encountered yet.", small, Muted);
                }
                break;
            case 3:
                for (int i = 0; i < Data.ResCount; i++)
                {
                    bool d = G.S.discovered[i];
                    var r = Row(58);
                    if (d) ResIcon(new Vector2(r.x + 28, r.y + 29), 14, i); else Dot(new Vector2(r.x + 28, r.y + 29), 14, new Color(0.3f, 0.28f, 0.26f));
                    Txt(new Rect(r.x + 56, r.y + 6, 300, 22), d ? Data.ResNames[i] : "???", h2);
                    Txt(new Rect(r.xMax - 180, r.y + 8, 168, 20), d ? $"gathered {G.S.gathered[i]}  ·  Lv {G.Level((Res)i)}" : "", new GUIStyle(small) { alignment = TextAnchor.UpperRight }, Muted);
                    Txt(new Rect(r.x + 56, r.y + 30, r.width - 70, 24), d ? Data.ResTips[i] : "Not discovered yet.", small, Muted);
                }
                break;
            case 4:
                Line1($"{G.achievements.UnlockedCount}/{G.achievements.all.Count} unlocked", body);
                foreach (var a in G.achievements.all)
                {
                    bool u = G.achievements.IsUnlocked(a);
                    var r = Row(50);
                    Dot(new Vector2(r.x + 26, r.y + 25), 15, u ? Gold : new Color(0.3f, 0.28f, 0.26f));
                    Txt(new Rect(r.x + 11, r.y + 10, 30, 30), u ? "★" : "", centerS, new Color(0.45f, 0.28f, 0.02f));
                    Txt(new Rect(r.x + 52, r.y + 6, 320, 22), a.name, h2, u ? Cream : Muted);
                    Txt(new Rect(r.x + 52, r.y + 27, 400, 20), a.desc, small, Muted);
                    if (a.gold > 0) Txt(new Rect(r.xMax - 100, r.y + 15, 88, 20), $"+{a.gold} gold", new GUIStyle(small) { alignment = TextAnchor.UpperRight }, u ? Good : Gold);
                }
                break;
        }
        GUILayout.EndScrollView();
    }

    void DrawPause()
    {
        if (LBtn("Resume", Accent)) Close();
        GUILayout.Space(6);
        if (G.InArena)
        {
            Line1($"Crystal Storm  ·  wave {G.arena.Wave}  ·  kit: {Arena.KitNames[G.arena.Kit]}", body);
            Line1("Leaving ends the run. Your best wave still counts.", small, Muted);
            GUILayout.Space(6);
            if (LBtn("Leave the storm", Bad)) { win = Win.None; G.arena.Leave(); }
            GUILayout.Space(6);
            if (LBtn("Settings", Dim)) Open(Win.Settings);
            return;
        }
        GUILayout.BeginHorizontal();
        if (LBtn("Crystal Storm", Purple)) { G.arena.ShowResults = false; Open(Win.Storm); }
        GUILayout.Space(6);
        if (LBtn("Collection", Dim)) Open(Win.Collection);
        GUILayout.Space(6);
        if (LBtn("Feedback", Blue)) Open(Win.Feedback);
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        if (LBtn("Journal", Dim)) Open(Win.Journal);
        GUILayout.Space(6);
        if (LBtn("Settings", Dim)) Open(Win.Settings);
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        if (LBtn("Customize character", Dim)) Open(Win.Customize);
        GUILayout.Space(6);
        if (LBtn("Save game", Dim)) { G.Save(); Toast("Saved!"); }
        if (G.StoryDone)
        {
            GUILayout.Space(6);
            if (LBtn($"New Game+ (loop {G.S.ngLoop + 2})...", GoldBtn)) Open(Win.NewGamePlus);
        }
        GUILayout.Space(14);
        if (!confirmNew) { if (LBtn("New game (deletes save)", new Color(0.55f, 0.3f, 0.25f))) confirmNew = true; }
        else
        {
            Line1("Are you sure? All progress will be lost.", body, Bad);
            GUILayout.BeginHorizontal();
            if (LBtn("Yes, start over", Bad)) { win = Win.None; G.NewGame(); }
            GUILayout.Space(8);
            if (LBtn("Cancel", Dim)) confirmNew = false;
            GUILayout.EndHorizontal();
        }
        GUILayout.Space(6);
        if (LBtn("Quit", Dim)) { G.Save(); Application.Quit(); }
        GUILayout.Space(8);
        GUILayout.BeginHorizontal();
        Line1("Survival Craft  v" + GameManager.Version, tiny);
        if (LBtn("dev", new Color(0.3f, 0.27f, 0.25f), true, 54, 24)) Open(Win.Dev);
        GUILayout.EndHorizontal();
    }

    float Slider(string label, float v)
    {
        var r = GUILayoutUtility.GetRect(10, 40, GUILayout.ExpandWidth(true));
        Txt(new Rect(r.x, r.y + 10, 140, 22), label, body);
        var tr = new Rect(r.x + 150, r.y + 16, r.width - 220, 10);
        Bar(tr, v, Accent);
        Dot(new Vector2(tr.x + tr.width * v, tr.center.y), 11, Cream);
        Txt(new Rect(r.xMax - 56, r.y + 10, 56, 22), Mathf.RoundToInt(v * 100) + "%", new GUIStyle(small) { alignment = TextAnchor.UpperRight }, Muted);
        var e = Event.current;
        var hit = new Rect(tr.x - 10, r.y, tr.width + 20, r.height);
        if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && hit.Contains(e.mousePosition))
        {
            v = Mathf.Clamp01((e.mousePosition.x - tr.x) / tr.width);
            e.Use();
        }
        return v;
    }

    int Choice(string label, int cur, string[] options)
    {
        var r = GUILayoutUtility.GetRect(10, 42, GUILayout.ExpandWidth(true));
        Txt(new Rect(r.x, r.y + 10, 140, 22), label, body);
        float w = (r.width - 150) / options.Length;
        for (int i = 0; i < options.Length; i++)
            if (Button(new Rect(r.x + 150 + i * w + 2, r.y + 4, w - 4, 34), options[i], cur == i ? Accent : Dim, true, new GUIStyle(centerS) { fontSize = 13 })) cur = i;
        return cur;
    }

    void DrawSettings()
    {
        scroll = GUILayout.BeginScrollView(scroll);
        Header("Sound");
        float mv = Slider("Music", Settings.MusicVol), sv = Slider("Sound effects", Settings.SfxVol);
        if (mv != Settings.MusicVol || sv != Settings.SfxVol) { Settings.MusicVol = mv; Settings.SfxVol = sv; Settings.SaveAndApply(); }
        Header("Display");
        int q = Choice("Graphics", Settings.Quality, Settings.QualityNames);
        int ui = Choice("UI size", Settings.UiScaleIndex, new[] { "Small", "Normal", "Big" });
        int sh = Choice("Screen shake", Settings.Shake ? 1 : 0, new[] { "Off", "On" });
        int mm = Choice("Minimap", Settings.Minimap ? 1 : 0, new[] { "Off", "On" });
        int cd = Choice("Camera", Settings.CamIndex, new[] { "Near", "Normal", "Far" });
        int dn = Choice("Damage numbers", Settings.DamageNumbers ? 1 : 0, new[] { "Off", "On" });
        int mg = Choice("Merge scenery", Settings.MergeScenery ? 1 : 0, new[] { "Off", "On" });
        if (cd != Settings.CamIndex || (dn == 1) != Settings.DamageNumbers || (mg == 1) != Settings.MergeScenery)
        {
            if ((mg == 1) != Settings.MergeScenery) Toast("Merging scenery (faster on phones) takes effect next time the game starts");
            Settings.CamIndex = cd; Settings.DamageNumbers = dn == 1; Settings.MergeScenery = mg == 1; Settings.SaveAndApply();
        }
        int tc = Choice("Touch controls", GameInput.UsingTouch ? 1 : 0, new[] { "Off", "On" });
        Choice("Language", 0, new[] { "English" });
        Line1("More languages are planned.", tiny);
        if (q != Settings.Quality || ui != Settings.UiScaleIndex || sh != (Settings.Shake ? 1 : 0) || mm != (Settings.Minimap ? 1 : 0))
        {
            Settings.Quality = q; Settings.UiScaleIndex = ui; Settings.Shake = sh == 1; Settings.Minimap = mm == 1;
            Settings.SaveAndApply();
        }
        if (!Application.isMobilePlatform) GameInput.simulateTouch = tc == 1;

        if (LBtn("Send a note to the dev (idea, bug, anything)", Blue, true, 0, 38)) Open(Win.Feedback);
        int fps = Choice("Show FPS", Settings.ShowFps ? 1 : 0, new[] { "Off", "On" });
        if ((fps == 1) != Settings.ShowFps) { Settings.ShowFps = fps == 1; Settings.SaveAndApply(); }
        int nm = Choice("3D models (beta)", Settings.NewModels ? 1 : 0, new[] { "Blocks", "New models" });
        if ((nm == 1) != Settings.NewModels) { Settings.NewModels = nm == 1; Settings.SaveAndApply(); Toast("The models switch next time the game starts"); }
        Header("Game");
        int df = Choice("Difficulty", G.S.difficulty, GameManager.DifficultyNames);
        if (df != G.S.difficulty) { G.S.difficulty = df; Toast($"Difficulty: {GameManager.DifficultyNames[df]} (new enemies from now on)"); }
        Line1(G.S.difficulty == 0 ? "Cozy: enemies are weaker and hit softer, and getting knocked out costs you nothing." : G.S.difficulty == 2 ? "Hard: enemies have 35% more health and hit 30% harder." : "Normal: the game as it's meant to be played.", tiny);
        int tips = Choice("Tips", Tutorial.Enabled ? 1 : 0, new[] { "Off", "On" });
        if ((tips == 1) != Tutorial.Enabled) Tutorial.Enabled = tips == 1;
        if (LBtn("Show all the tips again", Dim, true, 0, 32)) { G.tutorial.Replay(); Toast("Tips will show again as they come up"); }
        ControlsHelp();
        SaveSlots();

        Header("Move your save between devices");
        Line1("Copy a save code here, then load it on your other device (phone <-> PC).", small, Muted);
        Line1("Loading replaces the progress on that device.", small, Muted);
        GUILayout.BeginHorizontal();
        if (LBtn("Copy save code", Blue)) G.cloud.CopyCode();
        GUILayout.Space(8);
        if (!confirmNew) { if (LBtn("Load code from clipboard", Dim)) confirmNew = true; }
        else if (LBtn("Tap again to load it", Bad)) { confirmNew = false; win = Win.None; G.cloud.LoadFromClipboard(); }
        GUILayout.EndHorizontal();
        GUILayout.EndScrollView();
    }

    void DrawCustomize()
    {
        var S = G.S;
        int shirts = G.HasFlag("goldoutfit") ? Models.Shirts.Length : Models.Shirts.Length - 1;
        // v0.27: boy or girl (the 3D models); the colours below are for the classic blocky look
        GUILayout.BeginHorizontal();
        Txt(GUILayoutUtility.GetRect(110, 46, GUILayout.Width(110)), "Survivor", h2);
        for (int b = 0; b < 2; b++)
        {
            if (LBtn(b == 0 ? "Boy" : "Girl", S.body == b ? Accent : Dim) && S.body != b) { S.body = b; G.player.BuildModel(); Sfx.Play(Sfx.Click); }
            if (b == 0) GUILayout.Space(8);
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        if (Settings.NewModels) Line1("Colours below are for the classic blocky look (Settings > 3D models).", tiny, Muted);
        Swatches("Skin", ref S.skin, Models.Skins, Models.Skins.Length);
        Swatches("Shirt", ref S.shirt, Models.Shirts, shirts);
        Swatches("Pants", ref S.pants, Models.Pants, Models.Pants.Length);
        Swatches("Hair", ref S.hair, Models.Hairs, Models.Hairs.Length);
        GUILayout.Space(12);
        if (LBtn("Done", Accent)) { G.SetFlag("customized"); Close(); }
        Line1("v" + GameManager.Version, tiny);
    }

    void Swatches(string name, ref int v, Color[] cols, int count)
    {
        var r = GUILayoutUtility.GetRect(10, 58, GUILayout.ExpandWidth(true));
        Txt(new Rect(r.x, r.y + 18, 90, 22), name, h2);
        for (int i = 0; i < count; i++)
        {
            var c = new Vector2(r.x + 120 + i * 46, r.y + 28);
            bool sel = v % count == i;
            if (sel) Dot(c, 21, Cream);
            Dot(c, 17, cols[i]);
            if (GUI.Button(new Rect(c.x - 20, c.y - 20, 40, 40), GUIContent.none, GUIStyle.none)) { v = i; G.player.BuildModel(); Sfx.Play(Sfx.Click); }
        }
    }

    void DrawOffline()
    {
        var t = TimeSpan.FromSeconds(offlineSecs);
        Line1($"You were away for {(int)t.TotalHours}h {t.Minutes}m. Your workers gathered:", body);
        GUILayout.Space(6);
        for (int i = 0; i < Data.ResCount; i++)
        {
            if (offline[i] <= 0) continue;
            var r = Row(40);
            ResIcon(new Vector2(r.x + 22, r.y + 20), 10, i);
            Txt(new Rect(r.x + 42, r.y + 9, 300, 22), $"<b>+{offline[i]}</b> {Data.ResNames[i]}", h2, Good);
        }
        GUILayout.Space(10);
        if (LBtn("Collect", Accent)) Collect(1);
        if (Ads.Platform)
        {
            GUILayout.Space(6);
            if (LBtn("Watch an ad to collect x2", Blue))
            {
                var got = offline;
                win = Win.None;
                G.ads.Rewarded(() => { for (int i = 0; i < Data.ResCount; i++) if (got[i] > 0) G.AddStored((Res)i, got[i] * 2); Toast("Collected x2!"); });
            }
        }
    }

    void Collect(int mult)
    {
        for (int i = 0; i < Data.ResCount; i++) if (offline[i] > 0) G.AddStored((Res)i, offline[i] * mult);
        win = Win.None;
        Sfx.Play(Sfx.Coin);
        Toast("Resources added to camp storage");
    }
}
