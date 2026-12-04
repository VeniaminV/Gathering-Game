using UnityEngine;

// the look of the UI: soft gradient panels, a small set of drawn icons, and the story-scene overlay
public partial class HUD
{
    static Texture2D grad;

    // vertical gradient, light at the top: tinting it gives panels a soft, lit look
    static Texture2D Grad
    {
        get
        {
            if (grad != null) return grad;
            grad = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
            {
                float k = y / 63f; // 0 = bottom row in texture space
                float v = Mathf.Lerp(0.8f, 1.08f, k);
                grad.SetPixel(0, y, new Color(Mathf.Min(1f, v), Mathf.Min(1f, v), Mathf.Min(1f, v), 1f));
            }
            grad.Apply();
            return grad;
        }
    }

    static void Fill(Rect r, Color c, float radius)
    {
        if (Event.current.type != EventType.Repaint || c.a <= 0) return;
        radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2f);
        GUI.DrawTexture(r, Grad, ScaleMode.StretchToFill, true, 0, c, 0, radius);
    }

    // panel: soft two-layer shadow, gradient body, a thin light line along the top edge, faint outline
    void Card(Rect r, float radius = 14, Color? fill = null)
    {
        Reg(r);
        var f = fill ?? PanelC;
        RR(new Rect(r.x - 2, r.y + 5, r.width + 4, r.height + 3), new Color(0, 0, 0, 0.14f * f.a), radius + 2);
        RR(new Rect(r.x, r.y + 2.5f, r.width, r.height), new Color(0, 0, 0, 0.28f * f.a), radius);
        Fill(r, f, radius);
        RR(new Rect(r.x + radius * 0.6f, r.y + 1, r.width - radius * 1.2f, 1.2f), new Color(1, 0.92f, 0.8f, 0.1f * f.a), 0.6f);
        Outline(r, new Color(1, 0.9f, 0.75f, 0.09f * f.a), 1.2f, radius);
    }

    // rotate whatever draw() paints around a point (only used outside layout areas)
    static void Rotated(float angle, Vector2 pivot, System.Action draw)
    {
        var m = GUI.matrix;
        GUI.matrix = m * Matrix4x4.TRS(new Vector3(pivot.x, pivot.y, 0), Quaternion.Euler(0, 0, angle), Vector3.one) * Matrix4x4.TRS(new Vector3(-pivot.x, -pivot.y, 0), Quaternion.identity, Vector3.one);
        draw();
        GUI.matrix = m;
    }

    // little drawn icons, sized to fit a box of about s pixels
    static void Glyph(string kind, Vector2 c, float s, Color col)
    {
        Color dark = new Color(col.r * 0.62f, col.g * 0.62f, col.b * 0.62f, col.a);
        switch (kind)
        {
            case "bag":
                RR(new Rect(c.x - 0.42f * s, c.y - 0.2f * s, 0.84f * s, 0.66f * s), col, 0.18f * s);
                Outline(new Rect(c.x - 0.22f * s, c.y - 0.46f * s, 0.44f * s, 0.36f * s), col, 0.09f * s, 0.16f * s);
                RR(new Rect(c.x - 0.24f * s, c.y + 0.06f * s, 0.48f * s, 0.22f * s), dark, 0.06f * s);
                break;
            case "hammer":
                Rotated(-30, c, () =>
                {
                    RR(new Rect(c.x - 0.07f * s, c.y - 0.2f * s, 0.14f * s, 0.68f * s), dark, 0.05f * s);
                    RR(new Rect(c.x - 0.38f * s, c.y - 0.44f * s, 0.76f * s, 0.26f * s), col, 0.07f * s);
                });
                break;
            case "map":
                for (int i = 0; i < 3; i++) RR(new Rect(c.x - 0.45f * s + i * 0.3f * s, c.y - 0.36f * s + (i % 2) * 0.06f * s, 0.3f * s, 0.72f * s), i % 2 == 0 ? col : dark, 0.04f * s);
                Dot(new Vector2(c.x + 0.05f * s, c.y - 0.06f * s), 0.1f * s, Bad);
                break;
            case "book":
                RR(new Rect(c.x - 0.46f * s, c.y - 0.36f * s, 0.44f * s, 0.72f * s), col, 0.06f * s);
                RR(new Rect(c.x + 0.02f * s, c.y - 0.36f * s, 0.44f * s, 0.72f * s), col, 0.06f * s);
                RR(new Rect(c.x - 0.03f * s, c.y - 0.38f * s, 0.06f * s, 0.78f * s), dark, 0.02f * s);
                for (int i = 0; i < 3; i++)
                {
                    RR(new Rect(c.x - 0.38f * s, c.y - 0.2f * s + i * 0.16f * s, 0.28f * s, 0.05f * s), dark, 0.02f * s);
                    RR(new Rect(c.x + 0.1f * s, c.y - 0.2f * s + i * 0.16f * s, 0.28f * s, 0.05f * s), dark, 0.02f * s);
                }
                break;
            case "tasks":
                RR(new Rect(c.x - 0.34f * s, c.y - 0.38f * s, 0.68f * s, 0.84f * s), col, 0.08f * s);
                RR(new Rect(c.x - 0.15f * s, c.y - 0.48f * s, 0.3f * s, 0.16f * s), dark, 0.05f * s);
                for (int i = 0; i < 3; i++)
                {
                    Dot(new Vector2(c.x - 0.18f * s, c.y - 0.13f * s + i * 0.2f * s), 0.05f * s, dark);
                    RR(new Rect(c.x - 0.08f * s, c.y - 0.16f * s + i * 0.2f * s, 0.32f * s, 0.06f * s), dark, 0.02f * s);
                }
                break;
            case "coin":
                Dot(c, 0.44f * s, dark);
                Dot(c + new Vector2(0, -0.03f * s), 0.36f * s, col);
                Dot(c + new Vector2(-0.12f * s, -0.15f * s), 0.09f * s, new Color(1, 1, 1, 0.5f * col.a));
                break;
            case "menu":
                for (int i = 0; i < 3; i++) RR(new Rect(c.x - 0.36f * s, c.y - 0.3f * s + i * 0.25f * s, 0.72f * s, 0.11f * s), col, 0.05f * s);
                break;
            case "heart":
                Dot(c + new Vector2(-0.2f * s, -0.12f * s), 0.24f * s, col);
                Dot(c + new Vector2(0.2f * s, -0.12f * s), 0.24f * s, col);
                for (int i = 0; i < 5; i++)
                {
                    float w = (0.86f - i * 0.18f) * s;
                    RR(new Rect(c.x - w / 2, c.y - 0.08f * s + i * 0.1f * s, w, 0.12f * s), col, 0.04f * s);
                }
                break;
            case "fist":
                RR(new Rect(c.x - 0.32f * s, c.y - 0.16f * s, 0.62f * s, 0.5f * s), col, 0.16f * s);
                for (int i = 0; i < 4; i++) Dot(new Vector2(c.x - 0.22f * s + i * 0.14f * s, c.y - 0.2f * s), 0.09f * s, col);
                RR(new Rect(c.x - 0.42f * s, c.y - 0.02f * s, 0.2f * s, 0.24f * s), dark, 0.08f * s);
                break;
            case "bat":
                Rotated(40, c, () =>
                {
                    RR(new Rect(c.x - 0.05f * s, c.y + 0.02f * s, 0.1f * s, 0.46f * s), dark, 0.04f * s);
                    RR(new Rect(c.x - 0.1f * s, c.y - 0.5f * s, 0.2f * s, 0.58f * s), col, 0.09f * s);
                });
                break;
            case "blade":
                Rotated(40, c, () =>
                {
                    RR(new Rect(c.x - 0.06f * s, c.y - 0.52f * s, 0.12f * s, 0.7f * s), col, 0.05f * s);
                    RR(new Rect(c.x - 0.22f * s, c.y + 0.16f * s, 0.44f * s, 0.07f * s), dark, 0.03f * s);
                    RR(new Rect(c.x - 0.04f * s, c.y + 0.22f * s, 0.08f * s, 0.24f * s), dark, 0.03f * s);
                });
                break;
            case "bow":
                for (int i = 0; i <= 8; i++)
                {
                    float a = Mathf.Lerp(-70f, 70f, i / 8f) * Mathf.Deg2Rad;
                    Dot(c + new Vector2(-0.1f * s + Mathf.Cos(a) * 0.32f * s - 0.18f * s, Mathf.Sin(a) * 0.44f * s), 0.07f * s, col);
                }
                RR(new Rect(c.x - 0.31f * s, c.y - 0.42f * s, 0.03f * s, 0.84f * s), new Color(1, 1, 1, 0.7f * col.a), 0);
                RR(new Rect(c.x - 0.3f * s, c.y - 0.03f * s, 0.74f * s, 0.06f * s), dark, 0.02f * s);
                break;
            case "gun":
                RR(new Rect(c.x - 0.42f * s, c.y - 0.24f * s, 0.84f * s, 0.2f * s), col, 0.05f * s);
                RR(new Rect(c.x - 0.36f * s, c.y - 0.08f * s, 0.2f * s, 0.42f * s), dark, 0.05f * s);
                RR(new Rect(c.x - 0.14f * s, c.y - 0.06f * s, 0.12f * s, 0.12f * s), dark, 0.03f * s);
                break;
            case "rifle":
                RR(new Rect(c.x - 0.48f * s, c.y - 0.12f * s, 0.96f * s, 0.14f * s), col, 0.05f * s);
                RR(new Rect(c.x - 0.5f * s, c.y - 0.12f * s, 0.26f * s, 0.3f * s), dark, 0.06f * s);
                RR(new Rect(c.x - 0.08f * s, c.y - 0.28f * s, 0.32f * s, 0.12f * s), dark, 0.05f * s);
                Dot(new Vector2(c.x + 0.4f * s, c.y - 0.05f * s), 0.06f * s, Purple);
                break;
            case "plus":
                RR(new Rect(c.x - 0.1f * s, c.y - 0.36f * s, 0.2f * s, 0.72f * s), col, 0.06f * s);
                RR(new Rect(c.x - 0.36f * s, c.y - 0.1f * s, 0.72f * s, 0.2f * s), col, 0.06f * s);
                break;
        }
    }

    static string WeaponGlyph(Item it)
    {
        switch (it)
        {
            case Item.None: return "fist";
            case Item.Bat: return Data.BatTier >= 3 ? "blade" : "bat";
            case Item.Bow: return "bow";
            case Item.Pistol: return "gun";
            case Item.CrystalBlade: return "blade";
            case Item.CrystalRifle: return "rifle";
        }
        return "fist";
    }

    static string WindowGlyph(Win w)
    {
        switch (w)
        {
            case Win.Inventory: return "bag";
            case Win.Build: case Win.Building: case Win.Craft: case Win.Plant: return "hammer";
            case Win.Map: return "map";
            case Win.Journal: case Win.Note: return "book";
            case Win.Tasks: return "tasks";
            case Win.Shop: case Win.Trade: return "coin";
            case Win.Pause: case Win.Settings: case Win.Dev: return "menu";
        }
        return null;
    }

    // which act of the story we're in, for the quest card
    static readonly string[] ActNames = { "Act I  ·  Maple Street", "Act II  ·  The Forest", "Act III  ·  The City", "Act IV  ·  The Frozen North", "Act V  ·  The Hollow", "Act VI  ·  The Coast", "Act VII  ·  Aftermath" };
    static readonly int[] ActStarts = { 0, 11, 19, 25, 33, QuestManager.HeartStep + 1, QuestManager.HeartStep + 1 + QuestManager.CoastSteps };

    static int ActOf(int quest)
    {
        int a = 0;
        for (int i = 0; i < ActStarts.Length; i++) if (quest >= ActStarts[i]) a = i;
        return a;
    }

    // story scenes ----------------------------------------------------------------------
    void DrawCutscene()
    {
        var cs = G.cutscene;
        float bar = 92 * cs.Bars;
        // soft vignette so the scene feels framed
        RR(new Rect(0, 0, VW, VH), new Color(0.02f, 0.01f, 0.03f, 0.18f * cs.Bars), 0);
        RR(new Rect(0, 0, VW, bar), new Color(0.02f, 0.015f, 0.01f), 0);
        RR(new Rect(0, VH - bar - 34 * cs.Bars, VW, bar + 34 * cs.Bars), new Color(0.02f, 0.015f, 0.01f), 0);
        RR(new Rect(0, bar, VW, 2), new Color(Accent.r, Accent.g, Accent.b, 0.25f * cs.Bars), 0);
        RR(new Rect(0, VH - bar - 34 * cs.Bars - 2, VW, 2), new Color(Accent.r, Accent.g, Accent.b, 0.25f * cs.Bars), 0);

        // chapter title card
        if (cs.Title != null && cs.TitleAlpha > 0)
        {
            float a = cs.TitleAlpha;
            float rise = (1f - a) * 10f;
            RR(new Rect(0, VH / 2 - 70, VW, 140), new Color(0, 0, 0, 0.35f * a), 0);
            var ts = new GUIStyle(bigS) { fontSize = 40 };
            Txt(new Rect(0, VH / 2 - 52 + rise, VW, 50), Spaced(cs.Title), ts, new Color(Gold.r, Gold.g, Gold.b, a), true);
            float lw = 160 * a;
            RR(new Rect(VW / 2 - lw - 40, VH / 2 + 8, lw, 1.5f), new Color(Gold.r, Gold.g, Gold.b, 0.7f * a), 0);
            RR(new Rect(VW / 2 + 40, VH / 2 + 8, lw, 1.5f), new Color(Gold.r, Gold.g, Gold.b, 0.7f * a), 0);
            Dot(new Vector2(VW / 2, VH / 2 + 8.5f), 3.5f, new Color(Gold.r, Gold.g, Gold.b, a));
            Txt(new Rect(0, VH / 2 + 18 - rise * 0.5f, VW, 34), cs.Subtitle, new GUIStyle(bigS) { fontSize = 22, fontStyle = FontStyle.Italic }, new Color(Cream.r, Cream.g, Cream.b, a * 0.9f), true);
        }

        // the line, typed out, in the bottom band
        if (cs.Line != null)
        {
            float a = Mathf.Clamp01(cs.LineAge * 4f);
            var ls = new GUIStyle(bigS) { fontSize = 23, fontStyle = FontStyle.Normal, wordWrap = true };
            string shown = cs.Line.Substring(0, cs.Shown);
            // keep the line from re-wrapping as it types: the rest is drawn invisibly
            string hidden = cs.Line.Substring(cs.Shown);
            var lr = new Rect(80, VH - bar - 34 * cs.Bars + 6, VW - 160, bar + 10);
            Txt(lr, shown + "<color=#00000000>" + hidden + "</color>", ls, new Color(Cream.r, Cream.g, Cream.b, a), true);
            // progress dots + continue hint
            float dx = VW / 2 - (cs.Count - 1) * 9f;
            for (int i = 0; i < cs.Count; i++) Dot(new Vector2(dx + i * 18f, VH - 18), i == cs.Index ? 4f : 3f, i <= cs.Index ? Gold : new Color(1, 1, 1, 0.25f));
            if (cs.LineDone)
            {
                float blink = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                Txt(new Rect(VW - 260, VH - 28, 230, 20), (GameInput.UsingTouch ? "tap" : "space / click") + " to continue  >", new GUIStyle(tiny) { alignment = TextAnchor.UpperRight }, new Color(1, 1, 1, 0.4f + 0.4f * blink));
            }
        }
    }

    static string Spaced(string t)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var ch in t) { sb.Append(ch); if (ch != ' ') sb.Append(' '); else sb.Append("  "); }
        return sb.ToString().TrimEnd();
    }
}
