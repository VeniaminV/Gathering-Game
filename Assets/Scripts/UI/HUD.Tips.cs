using UnityEngine;

// v0.36 playtest: hover over (PC) or press and hold (phone) anything you can pick up, craft or build to see its
// picture, name and what it's for.
public partial class HUD
{
    string tipIcon, tipTitle, tipBody;
    Vector2 tipAt;          // screen point under the thing (GUI space is converted back when drawing)
    bool tipSet;
    float pressT = -1;      // when the current press started (unscaled time), -1 = not pressed
    Vector2 pressPos;

    void TipThing(Rect r, string key) => Tip(r, Icons.OfThing(key), Chests.Name(key), Describe(key));

    void Tip(Rect r, string icon, string title, string body)
    {
        var e = Event.current;
        if (e == null || !r.Contains(e.mousePosition)) return;
        if (GameInput.UsingTouch && (pressT < 0 || Time.unscaledTime - pressT < 0.45f)) return; // phones: only after a press and hold
        if (!GameInput.UsingTouch && under) return; // the thing is behind an open window
        tipIcon = icon; tipTitle = title; tipBody = body; tipSet = true;
        tipAt = GUIUtility.GUIToScreenPoint(new Vector2(r.center.x, r.yMax));
    }

    // called first thing in every GUI event
    void TrackPress()
    {
        var e = Event.current;
        if (e == null) return;
        if (e.type == EventType.MouseDown) { pressT = Time.unscaledTime; pressPos = e.mousePosition; }
        else if (e.type == EventType.MouseUp) pressT = -1;
        else if (e.type == EventType.MouseDrag && (e.mousePosition - pressPos).magnitude > 14f) pressT = -1; // scrolling, not holding
        if (e.type == EventType.Repaint) tipSet = false;
    }

    void DrawItemTip()
    {
        if (!tipSet || Event.current == null || Event.current.type != EventType.Repaint || string.IsNullOrEmpty(tipTitle)) return;
        var p = GUIUtility.ScreenToGUIPoint(tipAt);
        float w = 300, h = string.IsNullOrEmpty(tipBody) ? 62 : 92;
        var r = new Rect(Mathf.Clamp(p.x - w / 2, 8, VW - w - 8), p.y + 8, w, h);
        if (r.yMax > VH - 8) r.y = p.y - h - 70; // no room below: show it above
        RR(new Rect(r.x + 2, r.y + 3, r.width, r.height), new Color(0, 0, 0, 0.35f), 12);
        RR(r, new Color(0.17f, 0.12f, 0.08f, 0.97f), 12);
        Outline(r, Accent, 1.5f, 12);
        bool pic = Pic(new Vector2(r.x + 34, r.y + 34), 52, tipIcon);
        float tx = r.x + (pic ? 68 : 14);
        Txt(new Rect(tx, r.y + 10, r.xMax - tx - 10, 22), tipTitle, h2, Cream);
        if (!string.IsNullOrEmpty(tipBody)) Txt(new Rect(tx, r.y + 34, r.xMax - tx - 10, h - 40), tipBody, new GUIStyle(small) { wordWrap = true }, Muted);
    }
}
