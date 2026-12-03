using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public struct TouchPt
{
    public int id;
    public Vector2 pos; // screen pixels, bottom-left origin
    public bool began, ended;
}

// works with the old Input Manager or the new Input System package
public static class GameInput
{
    // filled in by MobileControls every frame
    public static Vector2 touchMove, touchAim;
    public static bool touchAttack, touchGather, touchInteract, touchWeapon, touchHeal;
    public static bool simulateTouch;

    public static bool UsingTouch => simulateTouch || Application.isMobilePlatform;

    public static Vector2 Move
    {
        get
        {
            Vector2 v = touchMove;
            if (Held(KeyCode.W) || Held(KeyCode.UpArrow)) v.y += 1;
            if (Held(KeyCode.S) || Held(KeyCode.DownArrow)) v.y -= 1;
            if (Held(KeyCode.D) || Held(KeyCode.RightArrow)) v.x += 1;
            if (Held(KeyCode.A) || Held(KeyCode.LeftArrow)) v.x -= 1;
            return Vector2.ClampMagnitude(v, 1f);
        }
    }

    public static bool AttackHeld => touchAttack || (!UsingTouch && MouseHeld);
    public static bool GatherHeld => touchGather || Held(KeyCode.Space);
    public static bool InteractDown => touchInteract || Down(KeyCode.E);
    public static bool WeaponNextDown => touchWeapon || Down(KeyCode.Q) || (!UsingTouch && Scroll != 0);
    public static bool HealDown => touchHeal || Down(KeyCode.F);
    public static bool touchSprint;
    public static bool SprintHeld => touchSprint || Held(KeyCode.LeftShift) || Held(KeyCode.RightShift);
    public static bool SkipDown => Down(KeyCode.Space) || Down(KeyCode.Return) || MouseDown || AnyTouchBegan;

#if ENABLE_INPUT_SYSTEM && HAS_INPUT_SYSTEM
    static Key Map(KeyCode k)
    {
        switch (k)
        {
            case KeyCode.W: return Key.W;
            case KeyCode.A: return Key.A;
            case KeyCode.S: return Key.S;
            case KeyCode.D: return Key.D;
            case KeyCode.E: return Key.E;
            case KeyCode.Q: return Key.Q;
            case KeyCode.F: return Key.F;
            case KeyCode.I: return Key.I;
            case KeyCode.B: return Key.B;
            case KeyCode.M: return Key.M;
            case KeyCode.G: return Key.G;
            case KeyCode.H: return Key.H;
            case KeyCode.J: return Key.J;
            case KeyCode.T: return Key.T;
            case KeyCode.R: return Key.R;
            case KeyCode.X: return Key.X;
            case KeyCode.Alpha6: return Key.Digit6;
            case KeyCode.Tab: return Key.Tab;
            case KeyCode.Space: return Key.Space;
            case KeyCode.Return: return Key.Enter;
            case KeyCode.Escape: return Key.Escape;
            case KeyCode.F1: return Key.F1;
            case KeyCode.UpArrow: return Key.UpArrow;
            case KeyCode.DownArrow: return Key.DownArrow;
            case KeyCode.LeftArrow: return Key.LeftArrow;
            case KeyCode.RightArrow: return Key.RightArrow;
            case KeyCode.Alpha1: return Key.Digit1;
            case KeyCode.Alpha2: return Key.Digit2;
            case KeyCode.Alpha3: return Key.Digit3;
            case KeyCode.Alpha4: return Key.Digit4;
            case KeyCode.Alpha5: return Key.Digit5;
            case KeyCode.Alpha7: return Key.Digit7;
            case KeyCode.Alpha8: return Key.Digit8;
            case KeyCode.Alpha9: return Key.Digit9;
            case KeyCode.Alpha0: return Key.Digit0;
            case KeyCode.LeftShift: return Key.LeftShift;
            case KeyCode.RightShift: return Key.RightShift;
            case KeyCode.Backspace: return Key.Backspace;
            case KeyCode.F9: return Key.F9;
        }
        return Key.None;
    }

    public static bool Held(KeyCode k)
    {
        var kb = Keyboard.current; var key = Map(k);
        return kb != null && key != Key.None && kb[key].isPressed;
    }

    public static bool Down(KeyCode k)
    {
        var kb = Keyboard.current; var key = Map(k);
        return kb != null && key != Key.None && kb[key].wasPressedThisFrame;
    }

    public static Vector2 MousePos => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
    public static bool MouseHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
    public static bool MouseDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    static bool MouseUp => Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
    public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;

    static void ReadTouches(List<TouchPt> list)
    {
        var ts = Touchscreen.current;
        if (ts == null) return;
        foreach (var tc in ts.touches)
        {
            var ph = tc.phase.ReadValue();
            if (ph == UnityEngine.InputSystem.TouchPhase.None) continue;
            list.Add(new TouchPt
            {
                id = tc.touchId.ReadValue(),
                pos = tc.position.ReadValue(),
                began = ph == UnityEngine.InputSystem.TouchPhase.Began,
                ended = ph == UnityEngine.InputSystem.TouchPhase.Ended || ph == UnityEngine.InputSystem.TouchPhase.Canceled
            });
        }
    }
#else
    public static bool Held(KeyCode k) => Input.GetKey(k);
    public static bool Down(KeyCode k) => Input.GetKeyDown(k);
    public static Vector2 MousePos => Input.mousePosition;
    public static bool MouseHeld => Input.GetMouseButton(0);
    public static bool MouseDown => Input.GetMouseButtonDown(0);
    static bool MouseUp => Input.GetMouseButtonUp(0);
    public static float Scroll => Input.mouseScrollDelta.y;

    static void ReadTouches(List<TouchPt> list)
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            list.Add(new TouchPt
            {
                id = t.fingerId,
                pos = t.position,
                began = t.phase == UnityEngine.TouchPhase.Began,
                ended = t.phase == UnityEngine.TouchPhase.Ended || t.phase == UnityEngine.TouchPhase.Canceled
            });
        }
    }
#endif

    static readonly List<TouchPt> touches = new List<TouchPt>();
    static int touchFrame = -1;

    public static List<TouchPt> Touches()
    {
        if (touchFrame == Time.frameCount) return touches;
        touchFrame = Time.frameCount;
        touches.Clear();
        ReadTouches(touches);
        // in the editor the mouse pretends to be a finger when touch mode is on
        if (touches.Count == 0 && simulateTouch && !Application.isMobilePlatform && (MouseHeld || MouseUp))
            touches.Add(new TouchPt { id = 999, pos = MousePos, began = MouseDown, ended = MouseUp });
        return touches;
    }

    static bool AnyTouchBegan
    {
        get
        {
            foreach (var t in Touches()) if (t.began) return true;
            return false;
        }
    }

    public static void ClearTouchButtons()
    {
        touchInteract = touchWeapon = touchHeal = false;
    }
}
