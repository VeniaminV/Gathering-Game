using System;
using System.Collections.Generic;
using UnityEngine;

// all the UI, drawn with IMGUI (zero scene setup). rounded cards, cozy palette.
public class HUD : MonoBehaviour
{
    public enum Win { None, Inventory, Craft, Survivor, Note, Map, Build, Shop, Pause, Customize, Offline }
    public Win win;

    public bool Modal => win != Win.None || (G.ads != null && G.ads.Showing);

    GameManager G => GameManager.I;

    // palette
    public static readonly Color PanelC = new Color(0.15f, 0.12f, 0.1f, 0.9f), Panel2 = new Color(0.24f, 0.2f, 0.16f, 0.96f), Line = new Color(1, 1, 1, 0.08f),
        Cream = new Color(1f, 0.96f, 0.88f), Muted = new Color(0.8f, 0.72f, 0.62f), Accent = new Color(0.96f, 0.64f, 0.26f),
        Good = new Color(0.5f, 0.82f, 0.45f), Bad = new Color(0.93f, 0.4f, 0.33f), Gold = new Color(1f, 0.83f, 0.38f),
        Blue = new Color(0.38f, 0.68f, 0.92f), ShadowC = new Color(0, 0, 0, 0.35f);

    class Toaster { public string text; public float t; }
    class PopupText { public Vector3 pos; public string text; public Color c; public float t; }
    readonly List<Toaster> toasts = new List<Toaster>();
    readonly List<PopupText> popups = new List<PopupText>();
    readonly List<Rect> uiRects = new List<Rect>();
    readonly Dictionary<string, float> onceTimes = new Dictionary<string, float>();

    StationType craftStation;
    string craftTitle;
    Survivor survivor;
    string noteTitle, noteBody;
    int[] offline;
    float offlineSecs, hurt, openedAt, playTime;
    bool confirmNew, showHelp = true;
    Vector2 scroll;

    float s, VW;
    const float VH = 720f;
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
        popups.Add(new PopupText { pos = pos + Vector3.up * 2f + UnityEngine.Random.insideUnitSphere * 0.3f, text = text, c = c, t = Time.time });
    }

    public void Hurt() { hurt = 1f; }

    public void Open(Win w) { win = w; scroll = Vector2.zero; confirmNew = false; openedAt = Time.unscaledTime; Sfx.Play(Sfx.Click); }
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

    void Update()
    {
        playTime += Time.unscaledDeltaTime;
        hurt = Mathf.Max(0, hurt - Time.deltaTime * 2.5f);
        if (GameInput.Down(KeyCode.F1))
        {
            GameInput.simulateTouch = !GameInput.simulateTouch;
            Toast(GameInput.simulateTouch ? "Touch controls ON (mouse = finger)" : "Touch controls OFF");
        }
        if (G.cutscene.Playing || G.ads.Showing) return;
        if (GameInput.Down(KeyCode.Escape)) { if (win != Win.None && win != Win.Offline) Close(); else if (win == Win.None) Open(Win.Pause); }
        if (win == Win.Customize || win == Win.Offline) return;
        if (GameInput.Down(KeyCode.I) || GameInput.Down(KeyCode.Tab)) Toggle(Win.Inventory);
        if (GameInput.Down(KeyCode.B)) Toggle(Win.Build);
        if (GameInput.Down(KeyCode.M)) Toggle(Win.Map);
        if (GameInput.Down(KeyCode.G)) Toggle(Win.Shop);
        if (GameInput.Down(KeyCode.H)) showHelp = !showHelp;
    }

    void Toggle(Win w) { if (win == w) Close(); else Open(w); }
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
            st.normal.textColor = Cream;
            st.padding = new RectOffset(0, 0, 0, 0);
            return st;
        }
        h1 = Mk(24, true); h2 = Mk(17, true); body = Mk(15, false); small = Mk(13, false); tiny = Mk(11, false);
        tiny.normal.textColor = Muted;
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

    void Card(Rect r, float radius = 14, Color? fill = null)
    {
        Reg(r);
        RR(new Rect(r.x + 1, r.y + 4, r.width, r.height), ShadowC, radius);
        RR(r, fill ?? PanelC, radius);
        Outline(r, Line, 1.5f, radius);
    }

    static void Dot(Vector2 c, float rad, Color col) { RR(new Rect(c.x - rad, c.y - rad, rad * 2, rad * 2), col, rad); }

    static void ResIcon(Vector2 c, float rad, int res)
    {
        Dot(c, rad, Data.ResColors[res] * 0.7f + new Color(0, 0, 0, 0.3f));
        Dot(c + new Vector2(0, -rad * 0.12f), rad * 0.8f, Data.ResColors[res]);
        Dot(c + new Vector2(-rad * 0.3f, -rad * 0.35f), rad * 0.25f, new Color(1, 1, 1, 0.45f));
    }

    void Txt(Rect r, string t, GUIStyle st, Color? c = null, bool shadow = false)
    {
        var old = st.normal.textColor;
        var col = c ?? old;
        if (shadow)
        {
            st.normal.textColor = new Color(0, 0, 0, 0.55f * col.a);
            GUI.Label(new Rect(r.x + 1, r.y + 1.5f, r.width, r.height), t, st);
        }
        st.normal.textColor = col;
        GUI.Label(r, t, st);
        st.normal.textColor = old;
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

    bool Button(Rect r, string label, Color c, bool enabled = true, GUIStyle st = null)
    {
        Reg(r);
        bool hover = enabled && r.Contains(Event.current.mousePosition);
        Color fill = !enabled ? new Color(0.35f, 0.32f, 0.3f, 0.9f) : hover ? Color.Lerp(c, Color.white, 0.15f) : c;
        RR(new Rect(r.x, r.y + 3, r.width, r.height), new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f, enabled ? 1f : 0.5f), 10);
        RR(r, fill, 10);
        RR(new Rect(r.x + 4, r.y + 3, r.width - 8, r.height * 0.35f), new Color(1, 1, 1, enabled ? 0.15f : 0.05f), 8);
        Txt(r, label, st ?? centerS, enabled ? Color.white : new Color(1, 1, 1, 0.45f), enabled);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none) && enabled) { Sfx.Play(Sfx.Click); return true; }
        return false;
    }

    bool Hit(Rect r)
    {
        Reg(r);
        if (r.Contains(Event.current.mousePosition)) RR(r, new Color(1, 1, 1, 0.06f), 12);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.Play(Sfx.Click); return true; }
        return false;
    }

    // a full-width button inside GUILayout areas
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

    bool ToGui(Vector3 world, out Vector2 p)
    {
        var sp = G.cam.Cam.WorldToScreenPoint(world);
        p = new Vector2(sp.x / s, (Screen.height - sp.y) / s);
        return sp.z > 0;
    }

    Rect Center(float w, float h) => new Rect((VW - w) / 2, (VH - h) / 2, w, h);

    // cost chips: colored dot + amount, red when you don't have enough of that one
    void CostChips(float x, float y, int[] cost)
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
            x += w + 6;
        }
        if (!any) Txt(new Rect(x, y + 3, 100, 20), "free", small, Muted);
    }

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

        DrawVignette();
        DrawWorldMarkers();
        DrawHUD();
        DrawQuestMarker();
        DrawToasts();
        if (G.player.dead)
        {
            RR(new Rect(0, 0, VW, VH), new Color(0.1f, 0, 0, 0.35f), 0);
            Txt(new Rect(0, VH / 2 - 50, VW, 60), "Knocked out...", bigS, Cream, true);
            Txt(new Rect(0, VH / 2, VW, 30), "waking up at camp", centerS, Muted, true);
        }
        if (win != Win.None) DrawWindow();
        if (G.ads.Showing) DrawAd();
    }

    void DrawVignette()
    {
        float low = 1f - Mathf.Clamp01(G.player.health / (G.player.maxHealth * 0.35f));
        float a = Mathf.Max(hurt * 0.7f, low * (0.35f + Mathf.Sin(Time.time * 4f) * 0.12f));
        if (a <= 0.01f || !Repaint) return;
        GUI.DrawTexture(new Rect(0, 0, VW, VH), Art.Vignette, ScaleMode.StretchToFill, true, 0, new Color(0.85f, 0.1f, 0.1f, a), 0, 0);
    }

    void DrawCutscene()
    {
        float bar = 95;
        RR(new Rect(0, 0, VW, bar), Color.black, 0);
        RR(new Rect(0, VH - bar - 30, VW, bar + 30), Color.black, 0);
        if (G.cutscene.Line != null) Txt(new Rect(60, VH - bar - 20, VW - 120, bar), G.cutscene.Line, bigS, Cream);
        Txt(new Rect(VW - 230, VH - 28, 210, 20), "tap / space to continue", tiny);
    }

    void DrawWorldMarkers()
    {
        if (!Repaint) return;
        // floating numbers
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            var pt = popups[i];
            float age = Time.time - pt.t;
            if (age > 1.1f) { popups.RemoveAt(i); continue; }
            if (!ToGui(pt.pos + Vector3.up * age * 1.2f, out var p)) continue;
            float pop = 1f + Mathf.Max(0, 0.25f - age) * 2f;
            var st = new GUIStyle(centerS) { fontSize = Mathf.RoundToInt(17 * pop) };
            Txt(new Rect(p.x - 70, p.y - 14, 140, 28), pt.text, st, new Color(pt.c.r, pt.c.g, pt.c.b, 1f - age / 1.1f), true);
        }

        // enemy health bars (above the head, mutants are taller)
        foreach (var e in Enemy.All)
        {
            if (e.hp >= e.maxHp) continue;
            float hgt = e.kind == EnemyKind.Mutant ? 2.6f : e.kind == EnemyKind.Raider ? 2.2f : 1.6f;
            if (!ToGui(e.transform.position + Vector3.up * hgt, out var p)) continue;
            var r = new Rect(p.x - 28, p.y, 56, 8);
            RR(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0, 0, 0, 0.5f), 6);
            Bar(r, e.hp / e.maxHp, e.IsMutant ? new Color(0.75f, 0.45f, 1f) : Bad);
        }

        // survivors waiting for help get a speech bubble
        foreach (var sv in G.survivors)
        {
            if (sv.Save.state != 0) continue;
            if (Vector3.Distance(sv.transform.position, G.player.transform.position) > 30f) continue;
            if (!ToGui(sv.transform.position + Vector3.up * 2.4f, out var p)) continue;
            p.y += Mathf.Sin(Time.time * 4f) * 4f;
            Dot(p + new Vector2(0, 2), 15, ShadowC);
            Dot(p, 15, Gold);
            Txt(new Rect(p.x - 15, p.y - 15, 30, 30), "!", new GUIStyle(centerS) { fontSize = 20 }, new Color(0.35f, 0.22f, 0.05f));
        }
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
        // keep it inside the play area, clear of the side panels
        float minX = 300, maxX = VW - 340, minY = 90, maxY = VH - 150;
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

    void DrawHUD()
    {
        var S = G.S;
        var p = G.player;
        bool touch = GameInput.UsingTouch;

        // status card (top-left)
        int rows = 0;
        for (int i = 0; i < Data.ResCount; i++) if (S.discovered[i]) rows++;
        float ch = 96 + Mathf.Max(1, rows) * 26 + 8;
        var card = new Rect(12, 12, 268, ch);
        Card(card);
        var av = new Vector2(card.x + 30, card.y + 30);
        Dot(av, 20, Models.Shirts[S.shirt % Models.Shirts.Length]);
        Dot(av + new Vector2(0, -3), 11, Models.Skins[S.skin % Models.Skins.Length]);
        Dot(av + new Vector2(-4, -5), 1.8f, new Color(0.1f, 0.1f, 0.1f));
        Dot(av + new Vector2(4, -5), 1.8f, new Color(0.1f, 0.1f, 0.1f));
        float hf = p.health / p.maxHealth;
        Txt(new Rect(card.x + 60, card.y + 10, 120, 18), "Health", small, Muted);
        Txt(new Rect(card.x + 150, card.y + 10, 100, 18), $"<b>{Mathf.CeilToInt(p.health)}</b> / {p.maxHealth:0}", new GUIStyle(small) { alignment = TextAnchor.UpperRight });
        Bar(new Rect(card.x + 60, card.y + 29, 192, 12), hf, Color.Lerp(Bad, Good, hf));
        float bf = (float)G.CarriedCount / S.backpackCap;
        Txt(new Rect(card.x + 60, card.y + 46, 120, 18), "Backpack", small, Muted);
        Txt(new Rect(card.x + 150, card.y + 46, 100, 18), G.BagFull ? "<color=#ff8a7a><b>FULL</b></color>" : $"<b>{G.CarriedCount}</b> / {S.backpackCap}", new GUIStyle(small) { alignment = TextAnchor.UpperRight });
        Bar(new Rect(card.x + 60, card.y + 65, 192, 8), bf, G.BagFull ? Bad : Accent);
        RR(new Rect(card.x + 14, card.y + 86, card.width - 28, 1), Line, 0);
        float y = card.y + 94;
        if (rows == 0) Txt(new Rect(card.x + 18, y + 4, 240, 20), "Nothing found yet - go explore!", small, Muted);
        for (int i = 0; i < Data.ResCount; i++)
        {
            if (!S.discovered[i]) continue;
            ResIcon(new Vector2(card.x + 26, y + 11), 8, i);
            Txt(new Rect(card.x + 42, y + 2, 120, 20), Data.ResNames[i], body);
            Txt(new Rect(card.x + 120, y + 2, 60, 20), $"<b>{S.carried[i]}</b>", new GUIStyle(body) { alignment = TextAnchor.UpperRight });
            Txt(new Rect(card.x + 186, y + 4, 70, 20), $"camp {S.stored[i]}", small, Muted);
            y += 26;
        }

        // zone + clock pill (top-center)
        var zr = new Rect(VW / 2 - 120, 12, 240, 54);
        Card(zr, 27);
        bool night = G.dayNight.IsNight;
        var ic = new Vector2(zr.x + 30, zr.y + 27);
        if (night) { Dot(ic, 11, new Color(0.9f, 0.92f, 1f)); Dot(ic + new Vector2(5, -4), 10, PanelC); }
        else { Dot(ic, 12, new Color(1f, 0.85f, 0.35f, 0.35f)); Dot(ic, 9, new Color(1f, 0.8f, 0.3f)); }
        Txt(new Rect(zr.x + 50, zr.y + 8, 180, 22), World.ZoneNames[Mathf.Max(0, G.zones.Current)], h2);
        Txt(new Rect(zr.x + 50, zr.y + 30, 180, 18), G.dayNight.Clock, small, Muted);

        // gold + menu buttons (top-right)
        float bx = VW - 12;
        string[] names = { "Menu", "Shop", "Map", "Build", "Bag" };
        string[] keys = { "Esc", "G", "M", "B", "I" };
        Win[] wins = { Win.Pause, Win.Shop, Win.Map, Win.Build, Win.Inventory };
        for (int i = 0; i < names.Length; i++)
        {
            bx -= 66;
            var br = new Rect(bx, 12, 60, 46);
            if (Button(br, "", i == 1 ? new Color(0.85f, 0.6f, 0.15f) : new Color(0.32f, 0.27f, 0.22f, 0.95f))) Toggle(wins[i]);
            Txt(new Rect(br.x, br.y + 7, br.width, 20), names[i], new GUIStyle(centerS) { fontSize = 14 }, Color.white);
            if (!touch) Txt(new Rect(br.x, br.y + 26, br.width, 16), keys[i], new GUIStyle(centerS) { fontSize = 10, fontStyle = FontStyle.Normal }, new Color(1, 1, 1, 0.55f));
        }
        var gr = new Rect(bx - 112, 12, 104, 46);
        Card(gr, 23);
        Dot(new Vector2(gr.x + 24, gr.y + 23), 11, new Color(0.85f, 0.6f, 0.1f));
        Dot(new Vector2(gr.x + 24, gr.y + 22), 9, Gold);
        Txt(new Rect(gr.x + 20, gr.y + 14, 10, 18), "$", new GUIStyle(centerS) { fontSize = 11 }, new Color(0.55f, 0.35f, 0.05f));
        Txt(new Rect(gr.x + 42, gr.y + 12, 60, 22), $"<b>{S.coins}</b>", h2, Gold);

        // quest card
        var q = G.quests.Current;
        if (q != null)
        {
            var qr = new Rect(VW - 332, 70, 320, 98);
            Card(qr);
            RR(new Rect(qr.x, qr.y, 6, qr.height), Accent, 3);
            Txt(new Rect(qr.x + 20, qr.y + 10, 200, 16), $"QUEST  {Mathf.Min(S.quest + 1, G.quests.steps.Count)}/{G.quests.steps.Count}", tiny, Accent);
            string extra = S.quest == 9 ? $"  ({S.stepKills}/3)" : "";
            Txt(new Rect(qr.x + 20, qr.y + 26, 290, 24), q.title + extra, h2);
            Txt(new Rect(qr.x + 20, qr.y + 52, 290, 44), q.hint, small, Muted);
        }

        // interaction prompt
        string key = null, prompt = null;
        if (p.focusInteract != null) { key = touch ? "Use" : "E"; prompt = p.focusInteract.Prompt; }
        else if (p.focusNode != null) { key = touch ? "Gather" : "Space"; prompt = p.focusNode.berries ? "Pick berries" : "Gather " + Data.ResNames[(int)p.focusNode.res]; }
        if (prompt != null)
        {
            float w = Mathf.Min(560, 90 + prompt.Length * 8.2f);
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
            DrawHotbar();
            DrawMinimap();
            if (showHelp && playTime < 120f)
            {
                float hw = Mathf.Min(400, VW / 2 - 220);
                var hr = new Rect(12, VH - 64, hw, 52);
                RR(hr, new Color(0, 0, 0, 0.35f), 12);
                Txt(new Rect(hr.x + 12, hr.y + 7, hr.width - 24, 44), "WASD move · mouse aim · click attack/gather · Space gather · E use · Q swap · F heal · H hide help · F1 touch mode", tiny, new Color(1, 1, 1, 0.8f));
            }
        }
        else
        {
            // weapon + heal info for phones (no hotbar)
            var w = Data.Weapon(p.Weapon);
            string ammo = w.ranged ? $"  ·  {S.items[(int)w.ammo]} {Data.Name(w.ammo)}" : "";
            var wr = new Rect(12, card.yMax + 10, 268, 32);
            Card(wr, 16);
            Txt(new Rect(wr.x + 14, wr.y + 7, 250, 20), $"<b>{Data.Name(p.Weapon)}</b>{ammo}  ·  {HealCount()} heals", small);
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
            case Item.Bat: return "Bat";
            case Item.Bow: return "Bow";
            case Item.Pistol: return "Gun";
            case Item.CrystalBlade: return "Blade";
        }
        return "?";
    }

    void DrawHotbar()
    {
        var S = G.S;
        float slot = 58, gap = 6;
        float total = Data.Weapons.Length * (slot + gap) + 74;
        float x = VW / 2 - total / 2, y = VH - 82;
        var bg = new Rect(x - 8, y - 8, total + 10, slot + 16);
        Card(bg, 18);
        for (int i = 0; i < Data.Weapons.Length; i++)
        {
            var it = Data.Weapons[i];
            bool owned = it == Item.None || G.Has(it);
            bool sel = G.player.Weapon == it;
            var r = new Rect(x, y, slot, slot);
            RR(r, sel ? new Color(0.45f, 0.32f, 0.16f) : new Color(1, 1, 1, owned ? 0.07f : 0.03f), 12);
            if (sel) Outline(r, Accent, 2.5f, 12);
            Txt(new Rect(r.x + 6, r.y + 3, 20, 14), (i + 1).ToString(), tiny, sel ? Gold : Muted);
            Txt(new Rect(r.x, r.y + 16, slot, 22), owned ? Abbrev(it) : "-", new GUIStyle(centerS) { fontSize = 14 }, owned ? Cream : new Color(1, 1, 1, 0.25f));
            var info = Data.Weapon(it);
            if (owned && info.ranged)
                Txt(new Rect(r.x, r.y + 37, slot, 16), S.items[(int)info.ammo].ToString(), new GUIStyle(centerS) { fontSize = 11, fontStyle = FontStyle.Normal }, S.items[(int)info.ammo] > 0 ? Muted : Bad);
            if (owned && Hit(r)) G.player.SelectWeapon(it);
            x += slot + gap;
        }
        var hr = new Rect(x + 4, y, 64, slot);
        RR(hr, new Color(0.25f, 0.45f, 0.28f, 0.9f), 12);
        Txt(new Rect(hr.x + 6, hr.y + 3, 20, 14), "F", tiny, Good);
        Txt(new Rect(hr.x, hr.y + 16, hr.width, 22), "Heal", new GUIStyle(centerS) { fontSize = 14 }, Cream);
        Txt(new Rect(hr.x, hr.y + 37, hr.width, 16), "x" + HealCount(), new GUIStyle(centerS) { fontSize = 11, fontStyle = FontStyle.Normal }, Muted);
        if (Hit(hr)) G.player.UseHeal();
    }

    void DrawMinimap()
    {
        float size = 170, range = 40f;
        var r = new Rect(VW - size - 14, VH - size - 14, size, size);
        Card(r, 18);
        if (!Repaint) return;
        var inner = new Rect(r.x + 6, r.y + 6, size - 12, size - 12);
        Color[] ground = { new Color(0.48f, 0.68f, 0.33f), new Color(0.3f, 0.52f, 0.28f), new Color(0.5f, 0.5f, 0.48f) };
        var pp = G.player.transform.position;
        RR(inner, ground[World.ZoneAt(pp.z)], 13);
        float k = inner.width / (range * 2);
        Func<Vector3, Vector2> map = w => new Vector2(inner.center.x + (w.x - pp.x) * k, inner.center.y - (w.z - pp.z) * k);
        bool In(Vector2 v) => v.x > inner.x + 3 && v.x < inner.xMax - 3 && v.y > inner.y + 3 && v.y < inner.yMax - 3;

        var bc = map(World.BaseCenter);
        float br = World.BaseRadius * k;
        if (In(bc)) Dot(bc, Mathf.Min(br, 30), new Color(0.85f, 0.7f, 0.45f, 0.8f));
        foreach (var n in ResourceNode.All)
        {
            if (!n.Active) continue;
            var v = map(n.transform.position);
            if (In(v)) Dot(v, 2.2f, n.berries ? new Color(0.9f, 0.25f, 0.3f) : Data.ResColors[(int)n.res]);
        }
        foreach (var sv in G.survivors)
        {
            var v = map(sv.transform.position);
            if (In(v)) Dot(v, 3.5f, sv.Save.state == 0 ? Gold : Blue);
        }
        foreach (var e in Enemy.All)
        {
            var v = map(e.transform.position);
            if (In(v)) Dot(v, 3.5f, e.IsMutant ? new Color(0.8f, 0.45f, 1f) : Bad);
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
        float y = 76;
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            float age = Time.unscaledTime - toasts[i].t;
            if (age > 4f) { toasts.RemoveAt(i); continue; }
        }
        foreach (var t in toasts)
        {
            float age = Time.unscaledTime - t.t;
            float a = Mathf.Clamp01((4f - age) * 2f) * Mathf.Clamp01(age * 6f);
            float slide = (1f - Mathf.Clamp01(age * 6f)) * -12f;
            float w = Mathf.Min(560, 40 + t.text.Length * 8.3f);
            var r = new Rect(VW / 2 - w / 2, y + slide, w, 32);
            RR(new Rect(r.x, r.y + 3, r.width, r.height), new Color(0, 0, 0, 0.3f * a), 16);
            RR(r, new Color(0.15f, 0.12f, 0.1f, 0.88f * a), 16);
            Dot(new Vector2(r.x + 18, r.y + 16), 4, new Color(Accent.r, Accent.g, Accent.b, a));
            Txt(new Rect(r.x + 30, r.y + 6, w - 40, 22), t.text, new GUIStyle(body) { fontStyle = FontStyle.Bold }, new Color(1, 1, 1, a));
            y += 38;
        }
    }

    void DrawAd()
    {
        RR(new Rect(0, 0, VW, VH), new Color(0.03f, 0.03f, 0.06f, 0.96f), 0);
        var r = Center(460, 220);
        Card(r, 20, Panel2);
        Txt(new Rect(r.x, r.y + 30, r.width, 34), G.ads.ShowingRewarded ? "Rewarded ad" : "Advertisement", bigS, Cream);
        Txt(new Rect(r.x + 30, r.y + 80, r.width - 60, 40), "Placeholder - plug in Unity LevelPlay / Unity Ads here", new GUIStyle(small) { alignment = TextAnchor.UpperCenter }, Muted);
        float f = 1f - G.ads.TimeLeft / Ads.AdLength;
        Bar(new Rect(r.x + 40, r.y + 130, r.width - 80, 10), f, Accent);
        Txt(new Rect(r.x, r.y + 150, r.width, 20), $"closes in {Mathf.CeilToInt(G.ads.TimeLeft)}", new GUIStyle(small) { alignment = TextAnchor.UpperCenter }, Muted);
        if (!G.S.adFree && !G.ads.ShowingRewarded) Txt(new Rect(r.x, r.y + 180, r.width, 20), "Tired of ads? Grab the Ad-Free Pass in the Shop.", new GUIStyle(tiny) { alignment = TextAnchor.UpperCenter });
    }

    // windows ---------------------------------------------------------------
    void DrawWindow()
    {
        float w = 680, h = 560;
        if (win == Win.Note || win == Win.Offline || win == Win.Pause || win == Win.Customize) { w = 520; h = 440; }
        float pop = Mathf.Clamp01((Time.unscaledTime - openedAt) * 7f);
        var r = Center(w, h);
        r.y += (1f - pop) * 18f;
        Reg(new Rect(0, 0, VW, VH));
        RR(new Rect(0, 0, VW, VH), new Color(0.05f, 0.03f, 0.02f, 0.5f * pop), 0);
        Card(r, 20);
        RR(new Rect(r.x, r.y, r.width, 64), Panel2, 20);
        RR(new Rect(r.x, r.y + 44, r.width, 20), Panel2, 0);
        RR(new Rect(r.x, r.y + 64, r.width, 2), new Color(Accent.r, Accent.g, Accent.b, 0.6f), 0);
        Txt(new Rect(r.x + 26, r.y + 16, r.width - 100, 34), WindowTitle(), h1, Cream);
        if (win != Win.Offline && win != Win.Customize && Button(new Rect(r.xMax - 54, r.y + 14, 38, 36), "X", Bad)) { win = Win.None; return; }

        GUILayout.BeginArea(new Rect(r.x + 22, r.y + 80, r.width - 44, r.height - 96));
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
            case Win.Build: return "Build";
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
        Txt(GUILayoutUtility.GetRect(10, 20), $"Backpack holds {S.backpackCap}. Upgrade it at the Workbench.", tiny);

        Header("Tools (used automatically)");
        bool anyTool = false;
        foreach (var t in new[] { Item.StoneAxe, Item.StonePickaxe, Item.MetalAxe, Item.MetalPickaxe })
        {
            if (!G.Has(t)) continue;
            anyTool = true;
            var r = Row(36);
            Txt(new Rect(r.x + 16, r.y + 8, 300, 22), Data.Name(t), body);
        }
        if (!anyTool) Txt(GUILayoutUtility.GetRect(10, 22), "None yet - craft some at the Workbench.", small, Muted);

        Header("Weapons");
        foreach (var wpn in Data.Weapons)
        {
            if (wpn != Item.None && !G.Has(wpn)) continue;
            var r = Row(46);
            var info = Data.Weapon(wpn);
            Txt(new Rect(r.x + 16, r.y + 6, 200, 22), Data.Name(wpn), h2);
            string extra = info.ranged ? $"ammo {S.items[(int)info.ammo]}" : wpn == Item.CrystalBlade ? "full damage vs mutants" : "weak vs mutants";
            Txt(new Rect(r.x + 16, r.y + 26, 300, 18), $"damage {info.dmg:0}  ·  {extra}", small, Muted);
            if (G.player.Weapon == wpn) Txt(new Rect(r.xMax - 110, r.y + 13, 100, 20), "Equipped", new GUIStyle(small) { fontStyle = FontStyle.Bold }, Good);
            else if (Button(new Rect(r.xMax - 106, r.y + 7, 94, 32), "Equip", Accent)) G.player.SelectWeapon(wpn);
        }

        Header("Food & meds");
        bool anyHeal = false;
        foreach (var it in Data.Heals)
        {
            if (!G.Has(it)) continue;
            anyHeal = true;
            var r = Row(46);
            Txt(new Rect(r.x + 16, r.y + 6, 250, 22), $"{Data.Name(it)}  <color=#c9b89e>x{S.items[(int)it]}</color>", h2);
            Txt(new Rect(r.x + 16, r.y + 26, 300, 18), $"+{Data.Heal(it)} health", small, Good);
            if (Button(new Rect(r.xMax - 106, r.y + 7, 94, 32), "Use", Good, G.player.health < G.player.maxHealth))
            { S.items[(int)it]--; G.player.Heal(Data.Heal(it)); }
        }
        if (!anyHeal) Txt(GUILayoutUtility.GetRect(10, 22), "Pick berries or craft bandages.", small, Muted);

        Header("Journal");
        bool anyNote = false;
        foreach (var n in FindObjectsByType<NotePickup>(FindObjectsSortMode.None))
        {
            if (!G.HasFlag(n.id)) continue;
            anyNote = true;
            if (LBtn("Read: " + n.title, new Color(0.35f, 0.3f, 0.25f))) OpenNote(n.title, n.body);
            GUILayout.Space(4);
        }
        if (!anyNote) Txt(GUILayoutUtility.GetRect(10, 22), "No notes found yet.", small, Muted);
        GUILayout.EndScrollView();
    }

    void DrawCraftList(StationType st)
    {
        var job = G.JobAt(st);
        if (job != null)
        {
            var jr = Data.Recipes[job.recipe];
            var r = GUILayoutUtility.GetRect(10, 62, GUILayout.ExpandWidth(true));
            RR(r, new Color(0.3f, 0.24f, 0.14f), 12);
            Txt(new Rect(r.x + 16, r.y + 8, 300, 22), $"Crafting <b>{jr.name}</b>", body);
            float total = Mathf.Max(1, jr.time);
            Bar(new Rect(r.x + 16, r.y + 36, r.width - 260, 12), 1f - GameManager.Remaining(job) / total, Accent);
            Txt(new Rect(r.xMax - 236, r.y + 32, 60, 20), Mathf.CeilToInt(GameManager.Remaining(job)) + "s", small, Muted);
            if (Button(new Rect(r.xMax - 170, r.y + 14, 156, 34), $"Finish · {GameManager.SkipCost(job)} gold", new Color(0.85f, 0.6f, 0.15f))) G.Skip(job);
            GUILayout.Space(8);
        }
        Txt(GUILayoutUtility.GetRect(10, 20), "Uses camp storage first, then your backpack. Simple items are instant; special items take time.", tiny);
        GUILayout.Space(4);
        scroll = GUILayout.BeginScrollView(scroll);
        for (int i = 0; i < Data.Recipes.Count; i++)
        {
            var rc = Data.Recipes[i];
            if (rc.station != st) continue;
            if (rc.show != null && !rc.show()) continue;
            bool owned = rc.single && rc.item != Item.None && G.Has(rc.item);
            bool afford = G.CanAfford(rc.cost);
            var r = Row(70);
            var icon = new Rect(r.x + 12, r.y + 12, 46, 46);
            RR(icon, rc.time > 0 ? new Color(0.45f, 0.35f, 0.6f) : new Color(0.55f, 0.4f, 0.25f), 12);
            string ab = rc.name.Length > 2 ? rc.name.Substring(0, 2) : rc.name;
            Txt(icon, ab, new GUIStyle(centerS) { fontSize = 16 }, Color.white, true);
            Txt(new Rect(r.x + 70, r.y + 8, 300, 22), rc.name, h2);
            Txt(new Rect(r.x + 70 + rc.name.Length * 9.5f + 10, r.y + 11, 120, 18), rc.time > 0 ? $"{rc.time:0}s" : "instant", small, rc.time > 0 ? new Color(0.8f, 0.7f, 1f) : Muted);
            CostChips(r.x + 70, r.y + 36, rc.cost);
            if (owned) Txt(new Rect(r.xMax - 110, r.y + 24, 100, 22), "Owned", new GUIStyle(body) { fontStyle = FontStyle.Bold }, Good);
            else if (Button(new Rect(r.xMax - 112, r.y + 17, 100, 36), "Craft", Accent, afford)) G.Craft(i);
        }
        GUILayout.EndScrollView();
    }

    void Portrait(Rect r, string name)
    {
        Dot(r.center, r.width / 2, Panel2);
        Dot(r.center, r.width / 2 - 4, new Color(0.45f, 0.62f, 0.4f));
        Txt(r, name.Substring(0, 1), new GUIStyle(centerS) { fontSize = 26 }, Color.white, true);
    }

    void Say(string who, string line)
    {
        var r = GUILayoutUtility.GetRect(10, 70, GUILayout.ExpandWidth(true));
        Portrait(new Rect(r.x, r.y + 6, 56, 56), who);
        var b = new Rect(r.x + 70, r.y, r.width - 70, 66);
        RR(b, Panel2, 14);
        Txt(new Rect(b.x + 14, b.y + 10, b.width - 28, b.height - 16), line, body);
        GUILayout.Space(6);
    }

    void DrawSurvivor()
    {
        var sv = survivor;
        if (sv == null) { win = Win.None; return; }
        var save = sv.Save;

        if (save.state == 0)
        {
            foreach (var l in sv.intro) Say(sv.displayName, l);
            GUILayout.Space(6);
            var r = Row(64);
            Txt(new Rect(r.x + 16, r.y + 8, 300, 20), "TASK", tiny, Accent);
            Txt(new Rect(r.x + 16, r.y + 26, 360, 24), sv.taskText, h2);
            bool met = sv.taskMet();
            Txt(new Rect(r.xMax - 190, r.y + 24, 180, 20), met ? "You have it!" : "Not yet", new GUIStyle(body) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight }, met ? Good : Bad);
            if (!sv.special) Txt(GUILayoutUtility.GetRect(10, 22), $"Camp beds used: {G.UsedHousing}/{G.HousingSlots}", small, Muted);
            GUILayout.Space(8);
            if (LBtn("Give it to " + sv.displayName, Good, met)) sv.TryRecruit();
            return;
        }

        if (sv.special)
        {
            if (save.state == 1)
            {
                string stationName = sv.station == StationType.Gunsmith ? "Gunsmith Stand" : "Workshop";
                Say(sv.displayName, $"Thanks, friend. Build me a {stationName} at your camp and I'll move in and set up shop.");
                return;
            }
            Say(sv.displayName, sv.station == StationType.Gunsmith ? "What can I make for you?" : "Let's build something incredible.");
            DrawCraftList(sv.station);
            return;
        }

        Say(sv.displayName, sv.robot ? "Beep boop. Ready to work." : save.assigned >= 0 ? $"Gathering {Data.ResNames[save.assigned]}, boss. Want me on something else?" : "What should I work on, boss?");
        Header("Assign to (per minute)");
        GUILayout.BeginHorizontal();
        for (int i = 0; i < Data.ResCount; i++)
        {
            if (!G.S.discovered[i]) continue;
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
        var wr = Row(52);
        Txt(new Rect(wr.x + 16, wr.y + 8, 400, 20), $"Level {G.S.workerLevel}" + (G.Boosted ? "  <color=#9be37a>BOOSTED x2</color>" : ""), h2);
        Txt(new Rect(wr.x + 16, wr.y + 28, 400, 18), $"Offline gathering up to {G.OfflineCapSeconds / 3600f:0}h", small, Muted);
        var cost = Data.C(wood: 15 * G.S.workerLevel, scrap: 10 * G.S.workerLevel);
        GUILayout.BeginHorizontal();
        if (LBtn($"Upgrade ({Data.CostText(cost)})", Accent, G.CanAfford(cost), 300)) { G.Pay(cost); G.S.workerLevel++; Toast("Workers upgraded! They gather faster now."); }
        GUILayout.Space(8);
        if (LBtn("Boost x2 · 10 min · 30 gold", new Color(0.85f, 0.6f, 0.15f)))
        {
            if (G.S.coins >= 30) { G.S.coins -= 30; G.Boost(10); } else { Toast("Not enough gold"); Open(Win.Shop); }
        }
        GUILayout.EndHorizontal();
        if (Ads.Platform) { GUILayout.Space(6); if (LBtn("Watch ad: boost 5 min", Blue)) { win = Win.None; G.ads.Rewarded(() => G.Boost(5)); } }
    }

    void DrawNote()
    {
        var r = GUILayoutUtility.GetRect(10, 270, GUILayout.ExpandWidth(true));
        RR(r, new Color(0.96f, 0.92f, 0.8f), 10);
        for (float y = r.y + 34; y < r.yMax - 8; y += 24) RR(new Rect(r.x + 14, y, r.width - 28, 1), new Color(0.6f, 0.7f, 0.85f, 0.4f), 0);
        Txt(new Rect(r.x + 20, r.y + 16, r.width - 40, r.height - 24), noteBody, new GUIStyle(body) { fontSize = 15 }, new Color(0.25f, 0.2f, 0.15f));
        GUILayout.Space(10);
        if (LBtn("Close", Accent)) Close();
    }

    void DrawMap()
    {
        bool canTravel = G.Built("radio");
        Txt(GUILayoutUtility.GetRect(10, 22), canTravel ? "Pick a zone to travel there instantly." : "Rebuild the Radio Mast at camp to unlock fast travel.", small, canTravel ? Cream : Muted);
        var area = GUILayoutUtility.GetRect(10, 420, GUILayout.ExpandWidth(true));
        Color[] cols = { new Color(0.52f, 0.75f, 0.35f), new Color(0.3f, 0.55f, 0.32f), new Color(0.55f, 0.56f, 0.6f) };
        float mw = 380;
        for (int z = 2; z >= 0; z--)
        {
            var zr = new Rect(area.x, area.y + (2 - z) * 138, mw, 132);
            bool unlocked = G.S.zonesUnlocked > z;
            RR(zr, unlocked ? cols[z] : new Color(0.28f, 0.26f, 0.25f), 14);
            Txt(new Rect(zr.x + 14, zr.y + 10, 300, 24), World.ZoneNames[z], h2, unlocked ? Color.white : Muted, true);
            if (!unlocked) Txt(new Rect(zr.x + 14, zr.y + 34, 300, 20), "locked", small, Muted);
            if (z == 0) Dot(new Vector2(zr.center.x, zr.yMax - 42), 16, new Color(0.85f, 0.68f, 0.42f));
            if (z == 2 && unlocked) Dot(new Vector2(zr.center.x, zr.y + 30), 9, Models.Crystal);
            if (Button(new Rect(zr.xMax - 112, zr.yMax - 46, 100, 36), "Travel", Accent, canTravel && unlocked))
            {
                G.player.Teleport(World.ZoneEntry(z));
                win = Win.None;
            }
        }
        var pp = G.player.transform.position;
        float fx = Mathf.InverseLerp(-World.HalfW, World.HalfW, pp.x), fz = Mathf.InverseLerp(0, World.ZoneLen * 3, pp.z);
        var pd = new Vector2(area.x + fx * mw, area.y + (1 - fz) * 410);
        Dot(pd, 8, Color.white);
        Dot(pd, 5, Blue);
        var lg = new Rect(area.x + mw + 20, area.y, area.width - mw - 20, 200);
        RR(lg, Panel2, 12);
        Txt(new Rect(lg.x + 14, lg.y + 12, lg.width - 20, 180), "<b>Legend</b>\n\n<color=#61aeeb>●</color> you\n<color=#d9ad6b>●</color> your camp\n<color=#b565ff>●</color> the crater\n\nZones open as you follow the story.", small);
    }

    void DrawBuild()
    {
        bool inCamp = G.world.CanPlaceDecor(G.player.transform.position + G.player.aimDir * 2f);
        Txt(GUILayoutUtility.GetRect(10, 22), inCamp ? "Places the item in front of you." : "<color=#ff9a8a>Stand inside your camp (the dirt circle) to build.</color>", body);
        Txt(GUILayoutUtility.GetRect(10, 20), "Big buildings (houses, stations) are rebuilt from the ruins around camp - walk up and press E.", tiny);
        GUILayout.Space(6);
        scroll = GUILayout.BeginScrollView(scroll);
        string[] notes = { "heals you nearby", "", "lights up at night", "", "" };
        for (int i = 0; i < Data.DecorNames.Length; i++)
        {
            var c = Data.DecorCosts[i];
            var r = Row(70);
            var icon = new Rect(r.x + 12, r.y + 12, 46, 46);
            RR(icon, new Color(0.4f, 0.55f, 0.35f), 12);
            Txt(icon, Data.DecorNames[i].Substring(0, 2), new GUIStyle(centerS) { fontSize = 16 }, Color.white, true);
            Txt(new Rect(r.x + 70, r.y + 8, 300, 22), Data.DecorNames[i] + (notes[i] != "" ? $"  <color=#c9b89e><size=12>{notes[i]}</size></color>" : ""), h2);
            CostChips(r.x + 70, r.y + 36, c);
            if (Button(new Rect(r.xMax - 112, r.y + 17, 100, 36), "Place", Accent, inCamp && G.CanAfford(c)))
            {
                G.Pay(c);
                Vector3 pos = G.player.transform.position + G.player.aimDir * 2f;
                pos = new Vector3(Mathf.Round(pos.x), 0, Mathf.Round(pos.z));
                float rot = Mathf.Round(Quaternion.LookRotation(G.player.aimDir).eulerAngles.y / 90f) * 90f;
                G.world.SpawnDecor(i, pos, rot, true);
                Fx.Burst(pos + Vector3.up * 0.3f, new Color(0.8f, 0.7f, 0.5f), 14, 3f);
                Sfx.Play(Sfx.Build);
                Toast(Data.DecorNames[i] + " placed!");
            }
        }
        GUILayout.EndScrollView();
    }

    // placeholder store: every "purchase" just grants the item. hook Unity IAP into Buy() later.
    void Buy(string what, Action grant)
    {
        grant();
        Sfx.Play(Sfx.Coin);
        Toast("Purchased (test): " + what);
    }

    void ShopCard(Rect r, string title, string sub, string price, Color c, bool enabled, Action onBuy)
    {
        RR(r, Panel2, 14);
        RR(new Rect(r.x, r.y, r.width, 6), c, 3);
        Txt(new Rect(r.x + 14, r.y + 14, r.width - 28, 22), title, h2);
        Txt(new Rect(r.x + 14, r.y + 38, r.width - 28, 40), sub, small, Muted);
        if (Button(new Rect(r.x + 12, r.yMax - 46, r.width - 24, 34), price, c, enabled)) onBuy();
    }

    void DrawShop()
    {
        var S = G.S;
        Txt(GUILayoutUtility.GetRect(10, 24), $"You have <color=#ffd461><b>{S.coins}</b></color> gold   <color=#c9b89e><size=12>(test store - nothing is charged)</size></color>", body);
        scroll = GUILayout.BeginScrollView(scroll);
        Header("Gold coins");
        var row = GUILayoutUtility.GetRect(10, 130, GUILayout.ExpandWidth(true));
        float cw = (row.width - 20) / 3f;
        Color gold = new Color(0.85f, 0.6f, 0.15f);
        ShopCard(new Rect(row.x, row.y, cw, 126), "100 gold", "A little handful", "$0.99", gold, true, () => Buy("100 gold", () => S.coins += 100));
        ShopCard(new Rect(row.x + cw + 10, row.y, cw, 126), "550 gold", "Most popular", "$4.99", gold, true, () => Buy("550 gold", () => S.coins += 550));
        ShopCard(new Rect(row.x + (cw + 10) * 2, row.y, cw, 126), "1200 gold", "Best value", "$9.99", gold, true, () => Buy("1200 gold", () => S.coins += 1200));
        if (Ads.Platform) { GUILayout.Space(4); if (LBtn("Watch an ad: +10 gold", Blue)) { win = Win.None; G.ads.Rewarded(() => { S.coins += 10; Toast("+10 gold"); }); } }

        Header("Packs & passes");
        row = GUILayoutUtility.GetRect(10, 130, GUILayout.ExpandWidth(true));
        float hw = (row.width - 10) / 2f;
        bool starter = G.HasFlag("starter");
        ShopCard(new Rect(row.x, row.y, hw, 126), "Starter Pack", "200 gold + 30 Wood & Stone, 15 Scrap & Fiber", starter ? "Owned" : "$1.99", Good, !starter, () => Buy("Starter Pack", () =>
        {
            G.SetFlag("starter"); S.coins += 200;
            G.AddStored(Res.Wood, 30); G.AddStored(Res.Stone, 30); G.AddStored(Res.Scrap, 15); G.AddStored(Res.Fiber, 15);
        }));
        ShopCard(new Rect(row.x + hw + 10, row.y, hw, 126), "Ad-Free Pass", "Removes forced ads on mobile", S.adFree ? "Owned" : "$2.99", Blue, !S.adFree, () => Buy("Ad-Free Pass", () => S.adFree = true));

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
        GUILayout.EndScrollView();
    }

    void DrawPause()
    {
        Color dim = new Color(0.36f, 0.31f, 0.26f);
        if (LBtn("Resume", Accent)) Close();
        GUILayout.Space(6);
        if (LBtn("Customize character", dim)) Open(Win.Customize);
        GUILayout.Space(6);
        if (LBtn(GameInput.simulateTouch ? "Touch controls: ON" : "Touch controls: OFF", dim)) GameInput.simulateTouch = !GameInput.simulateTouch;
        GUILayout.Space(6);
        if (LBtn(Sfx.Muted ? "Sound: OFF" : "Sound: ON", dim)) Sfx.Muted = !Sfx.Muted;
        GUILayout.Space(6);
        if (LBtn("Save game", dim)) { G.Save(); Toast("Saved!"); }
        GUILayout.Space(14);
        if (!confirmNew) { if (LBtn("New game (deletes save)", new Color(0.55f, 0.3f, 0.25f))) confirmNew = true; }
        else
        {
            Txt(GUILayoutUtility.GetRect(10, 22), "Are you sure? All progress will be lost.", body, Bad);
            GUILayout.BeginHorizontal();
            if (LBtn("Yes, start over", Bad)) { win = Win.None; G.NewGame(); }
            GUILayout.Space(8);
            if (LBtn("Cancel", dim)) confirmNew = false;
            GUILayout.EndHorizontal();
        }
    }

    void DrawCustomize()
    {
        var S = G.S;
        int shirts = G.HasFlag("goldoutfit") ? Models.Shirts.Length : Models.Shirts.Length - 1;
        Swatches("Skin", ref S.skin, Models.Skins, Models.Skins.Length);
        Swatches("Shirt", ref S.shirt, Models.Shirts, shirts);
        Swatches("Pants", ref S.pants, Models.Pants, Models.Pants.Length);
        Swatches("Hair", ref S.hair, Models.Hairs, Models.Hairs.Length);
        GUILayout.Space(12);
        if (LBtn("Done", Accent)) { G.SetFlag("customized"); Close(); }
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
        Txt(GUILayoutUtility.GetRect(10, 26), $"You were away for {(int)t.TotalHours}h {t.Minutes}m. Your workers gathered:", body);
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
