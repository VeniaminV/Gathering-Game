using UnityEngine;

// Brawl Stars style: left stick moves, right stick aims + attacks, plus a few big buttons
[DefaultExecutionOrder(-100)]
public class MobileControls : MonoBehaviour
{
    const int None = int.MinValue;
    int moveId = None, aimId = None;
    Vector2 moveOrigin, movePos, aimPos;

    float U => Screen.height / 720f;
    Vector2 AimCenter => new Vector2(Screen.width - 190 * U, 190 * U);
    float AimR => 105 * U;
    Vector2 GatherC => new Vector2(Screen.width - 400 * U, 110 * U);
    Vector2 InteractC => new Vector2(Screen.width - 390 * U, 270 * U);
    Vector2 WeaponC => new Vector2(Screen.width - 90 * U, 370 * U);
    Vector2 HealC => new Vector2(Screen.width - 230 * U, 390 * U);
    float BtnR => 55 * U;

    static bool In(Vector2 p, Vector2 c, float r) => (p - c).sqrMagnitude < r * r;

    void Update()
    {
        GameInput.ClearTouchButtons();
        var g = GameManager.I;
        if (!GameInput.UsingTouch || g.Blocked)
        {
            moveId = aimId = None;
            GameInput.touchMove = GameInput.touchAim = Vector2.zero;
            GameInput.touchAttack = GameInput.touchGather = GameInput.touchSprint = false;
            return;
        }

        bool moveSeen = false, aimSeen = false, gather = false;
        foreach (var t in GameInput.Touches())
        {
            if (t.began && !g.hud.PointerOverUI(t.pos))
            {
                if (In(t.pos, GatherC, BtnR)) { }
                else if (In(t.pos, InteractC, BtnR)) GameInput.touchInteract = true;
                else if (In(t.pos, WeaponC, BtnR * 0.8f)) GameInput.touchWeapon = true;
                else if (In(t.pos, HealC, BtnR * 0.8f)) GameInput.touchHeal = true;
                else if (aimId == None && In(t.pos, AimCenter, AimR * 1.5f)) aimId = t.id;
                else if (moveId == None && t.pos.x < Screen.width * 0.5f) { moveId = t.id; moveOrigin = t.pos; }
            }
            if (t.id == moveId) { if (t.ended) moveId = None; else { movePos = t.pos; moveSeen = true; } }
            if (t.id == aimId) { if (t.ended) aimId = None; else { aimPos = t.pos; aimSeen = true; } }
            if (!t.ended && t.id != moveId && t.id != aimId && In(t.pos, GatherC, BtnR)) gather = true;
        }
        if (!moveSeen) moveId = None;
        if (!aimSeen) aimId = None;

        // dragging the stick well past its ring = sprint
        Vector2 raw = moveId != None ? (movePos - moveOrigin) / (70 * U) : Vector2.zero;
        GameInput.touchMove = Vector2.ClampMagnitude(raw, 1f);
        GameInput.touchSprint = raw.magnitude > 1.35f;
        GameInput.touchAim = aimId != None ? Vector2.ClampMagnitude((aimPos - AimCenter) / AimR, 1f) : Vector2.zero;
        GameInput.touchAttack = aimId != None && GameInput.touchAim.magnitude > 0.3f;
        GameInput.touchGather = gather;
    }

    void OnGUI()
    {
        var g = GameManager.I;
        if (!GameInput.UsingTouch || g.Blocked || g.player.dead) return;
        GUI.depth = 1;
        if (moveId != None)
        {
            bool sprint = GameInput.touchSprint && g.player.Sprinting;
            Circle(moveOrigin, 70 * U * 1.35f, new Color(1f, 0.75f, 0.3f, sprint ? 0.22f : 0.07f)); // sprint zone
            Circle(moveOrigin, 70 * U, new Color(1, 1, 1, 0.15f));
            Circle(moveOrigin + GameInput.touchMove * 70 * U, 32 * U, sprint ? new Color(1f, 0.7f, 0.25f, 0.85f) : new Color(1, 1, 1, 0.5f), sprint ? "RUN" : null);
        }
        else Circle(new Vector2(180 * U, 170 * U), 70 * U, new Color(1, 1, 1, 0.08f), "move");

        Circle(AimCenter, AimR, new Color(0.95f, 0.45f, 0.3f, 0.2f));
        Circle(AimCenter + GameInput.touchAim * AimR, 38 * U, new Color(0.95f, 0.5f, 0.3f, aimId != None ? 0.9f : 0.6f), Data.Name(g.player.Weapon));
        Circle(GatherC, BtnR, new Color(0.45f, 0.78f, 0.4f, GameInput.touchGather ? 0.95f : 0.6f), g.player.focusNode != null ? "Gather" : "gather");
        bool canInteract = g.player.focusInteract != null || g.player.driving != null;
        Circle(InteractC, BtnR, new Color(0.38f, 0.66f, 0.92f, canInteract ? 0.9f : 0.3f), g.player.driving != null ? "Get out" : "Use");
        Circle(WeaponC, BtnR * 0.8f, new Color(0.25f, 0.2f, 0.17f, 0.75f), "Swap");
        var qf = GameManager.I != null && GameManager.I.S != null ? Hotbar.QuickFood() : Item.None; // shows what Heal will eat (pick it in the backpack)
        Circle(HealC, BtnR * 0.8f, new Color(0.3f, 0.6f, 0.38f, 0.8f), qf == Item.None ? "Heal" : Data.Name(qf).Split(' ')[0]);
    }

    void Circle(Vector2 screenPos, float r, Color c, string label = null)
    {
        var rect = new Rect(screenPos.x - r, Screen.height - screenPos.y - r, r * 2, r * 2);
        if (Event.current.type == EventType.Repaint)
        {
            var shadow = new Rect(rect.x, rect.y + 4 * U, rect.width, rect.height);
            GUI.DrawTexture(shadow, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0, 0, 0, c.a * 0.35f), 0, r);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, r);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(1, 1, 1, Mathf.Min(0.6f, c.a + 0.15f)), 2.5f * U, r);
        }
        if (label == null) return;
        var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(17 * U), fontStyle = FontStyle.Bold };
        st.normal.textColor = st.hover.textColor = st.active.textColor = new Color(0, 0, 0, 0.4f);
        GUI.Label(new Rect(rect.x + 1, rect.y + 2, rect.width, rect.height), label, st);
        st.normal.textColor = st.hover.textColor = st.active.textColor = Color.white;
        GUI.Label(rect, label, st);
    }
}
