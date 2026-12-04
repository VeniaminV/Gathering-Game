using System.Collections.Generic;
using UnityEngine;

// controller in menus (v0.19): the D-pad or left stick moves a gold outline between the buttons of the open window,
// A presses the outlined one, B closes the window. Outside menus: Start = pause, Back/View = map,
// D-pad up/down/left/right = bag / build / journal / tasks.
public partial class HUD
{
    readonly List<Vector2> padCenters = new List<Vector2>(), padLast = new List<Vector2>();
    int padIndex, padFocus = -1, padStart, padLastStart;
    bool padFire, padFired;
    Win padWin = Win.None;
    float padRepeat;
    Rect winRect;

    // the button pressed with A acts in the Layout pass; the Repaint that follows would draw a stale layout, so it's skipped (one frame)
    void PadBeginGui()
    {
        if (Event.current.type == EventType.Repaint && padFired) { padFired = false; GUIUtility.ExitGUI(); }
        padIndex = 0;
        if (Repaint) padCenters.Clear();
    }

    void PadEndGui()
    {
        if (!Repaint) return;
        padLast.Clear();
        padLast.AddRange(padCenters);
        padLastStart = padStart;
    }

    void PadWindowStart(Rect r) { padStart = padIndex; winRect = r; }

    // every button calls this (in draw order, so the index is the same in every pass of a frame)
    bool PadButton(Rect r)
    {
        int i = padIndex++;
        if (Repaint) padCenters.Add(GUIUtility.GUIToScreenPoint(r.center));
        if (win == Win.None || !GameInput.PadActive || i != padFocus) return false;
        if (Repaint) Outline(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), Gold, 3, 12);
        if (padFire && Event.current.type == EventType.Layout) { padFire = false; padFired = true; return true; }
        return false;
    }

    void PadUpdate()
    {
        if (!GameInput.PadActive) return;
        if (win == Win.None)
        {
            padWin = Win.None;
            if (GameInput.PadDown(PadBtn.Start)) { Open(Win.Pause); GameInput.ConsumePad(); }
            else if (GameInput.PadDown(PadBtn.Back)) { Toggle(Win.Map); GameInput.ConsumePad(); }
            else if (GameInput.PadDown(PadBtn.Up)) Toggle(Win.Inventory);
            else if (GameInput.PadDown(PadBtn.Down)) Toggle(Win.Build);
            else if (GameInput.PadDown(PadBtn.Left)) Toggle(Win.Journal);
            else if (GameInput.PadDown(PadBtn.Right)) Toggle(Win.Tasks);
            return;
        }
        if (win != padWin) { padWin = win; padFocus = -1; padRepeat = 0.25f; return; } // let the window draw once first
        int n = padLast.Count;
        if (padFocus < padLastStart || padFocus >= n) padFocus = padLastStart < n ? FirstInWindow() : -1;

        if (GameInput.PadDown(PadBtn.B) || GameInput.PadDown(PadBtn.Start))
        {
            if (win == Win.Offline) Collect(1);
            else if (win == Win.Customize) { G.SetFlag("customized"); Close(); }
            else Close();
            GameInput.ConsumePad();
            return;
        }
        if (GameInput.PadDown(PadBtn.A) && padFocus >= 0) { padFire = true; GameInput.ConsumePad(); return; }

        Vector2 d = Vector2.zero;
        if (GameInput.PadDown(PadBtn.Up)) d = Vector2.down;      // screen space: y grows downwards
        else if (GameInput.PadDown(PadBtn.Down)) d = Vector2.up;
        else if (GameInput.PadDown(PadBtn.Left)) d = Vector2.left;
        else if (GameInput.PadDown(PadBtn.Right)) d = Vector2.right;
        else
        {
            var st = GameInput.PadLeft;
            padRepeat -= Time.unscaledDeltaTime;
            if (st.magnitude > 0.6f && padRepeat <= 0)
            {
                padRepeat = 0.22f;
                d = Mathf.Abs(st.x) > Mathf.Abs(st.y) ? new Vector2(Mathf.Sign(st.x), 0) : new Vector2(0, -Mathf.Sign(st.y));
            }
            else if (st.magnitude < 0.3f) padRepeat = 0;
        }
        if (d != Vector2.zero && padFocus >= 0) Step(d);
        // scroll lists so the outlined button stays in view
        if (padFocus >= 0 && padFocus < n)
        {
            float y = padLast[padFocus].y / s;
            if (y > winRect.yMax - 40) scroll.y += y - (winRect.yMax - 70);
            else if (y < winRect.y + 96) scroll.y = Mathf.Max(0, scroll.y - (winRect.y + 120 - y));
        }
    }

    int FirstInWindow()
    {
        // skip the window's own close button (always the first one drawn) when there's anything else
        return padLastStart + 1 < padLast.Count ? padLastStart + 1 : padLastStart;
    }

    void Step(Vector2 dir)
    {
        Vector2 from = padLast[padFocus];
        int best = -1; float bd = float.MaxValue;
        for (int i = padLastStart; i < padLast.Count; i++)
        {
            if (i == padFocus) continue;
            Vector2 v = padLast[i] - from;
            float along = Vector2.Dot(v, dir);
            if (along < 4f) continue;
            float side = Mathf.Abs(v.x * dir.y - v.y * dir.x);
            float score = along + side * 2.5f;
            if (score < bd) { bd = score; best = i; }
        }
        if (best >= 0) { padFocus = best; Sfx.Play(Sfx.Click, 0.25f); }
    }
}
