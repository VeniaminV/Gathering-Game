using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && HAS_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

// controller buttons, named after an Xbox pad (A = bottom face button on any pad)
public enum PadBtn { A, B, X, Y, LB, RB, LT, RT, Start, Back, Up, Down, Left, Right, LS }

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
            Vector2 v = touchMove + Dead(PadLeft);
            if (Held(KeyCode.W) || Held(KeyCode.UpArrow)) v.y += 1;
            if (Held(KeyCode.S) || Held(KeyCode.DownArrow)) v.y -= 1;
            if (Held(KeyCode.D) || Held(KeyCode.RightArrow)) v.x += 1;
            if (Held(KeyCode.A) || Held(KeyCode.LeftArrow)) v.x -= 1;
            return Vector2.ClampMagnitude(v, 1f);
        }
    }

    public static bool AttackHeld => touchAttack || (!UsingTouch && MouseHeld) || PadHeld(PadBtn.RT);
    public static bool GatherHeld => touchGather || Held(KeyCode.Space) || PadHeld(PadBtn.X);
    public static bool InteractDown => touchInteract || Down(KeyCode.E) || PadDown(PadBtn.A);
    public static bool WeaponNextDown => touchWeapon || Down(KeyCode.Q) || (!UsingTouch && Scroll != 0) || PadDown(PadBtn.Y);
    public static bool AmmoDown => Down(KeyCode.X) || PadDown(PadBtn.LB);
    public static bool HealDown => touchHeal || Down(KeyCode.F) || PadDown(PadBtn.B);
    public static bool touchSprint;
    public static bool SprintHeld => touchSprint || Held(KeyCode.LeftShift) || Held(KeyCode.RightShift) || PadHeld(PadBtn.RB) || PadHeld(PadBtn.LS);
    public static bool SkipDown => Down(KeyCode.Space) || Down(KeyCode.Return) || MouseDown || AnyTouchBegan || PadDown(PadBtn.A);

    // controller (v0.19) ----------------------------------------------------------------
    // PadActive = you've been using a controller lately (and not the mouse): aim follows the right stick, menus get a highlight
    static float padUsed = -99f;
    static int consumed = -1;
    public static void ConsumePad() => consumed = Time.frameCount; // a menu used this press: nothing else reacts to it this frame
    static Vector2 lastMouse;
    static int polled = -1;
    public static bool PadActive { get { Poll(); return Time.unscaledTime - padUsed < 30f; } }
    public static Vector2 PadAim => Dead(PadRight);
    static Vector2 Dead(Vector2 v) => v.magnitude < 0.2f ? Vector2.zero : v;
    static void Poll()
    {
        if (polled == Time.frameCount) return;
        polled = Time.frameCount;
        bool any = PadLeft.magnitude > 0.3f || PadRight.magnitude > 0.3f;
        for (int b = 0; b <= (int)PadBtn.LS && !any; b++) any = PadHeld((PadBtn)b);
        if (any) padUsed = Time.unscaledTime;
        var m = MousePos;
        if ((m - lastMouse).sqrMagnitude > 64f || MouseDown) { if (lastMouse != Vector2.zero) padUsed = -99f; lastMouse = m; }
    }
#if ENABLE_INPUT_SYSTEM && HAS_INPUT_SYSTEM
    static ButtonControl Ctl(PadBtn b)
    {
        var p = Gamepad.current;
        if (p == null) return null;
        switch (b)
        {
            case PadBtn.A: return p.buttonSouth;
            case PadBtn.B: return p.buttonEast;
            case PadBtn.X: return p.buttonWest;
            case PadBtn.Y: return p.buttonNorth;
            case PadBtn.LB: return p.leftShoulder;
            case PadBtn.RB: return p.rightShoulder;
            case PadBtn.LT: return p.leftTrigger;
            case PadBtn.RT: return p.rightTrigger;
            case PadBtn.Start: return p.startButton;
            case PadBtn.Back: return p.selectButton;
            case PadBtn.Up: return p.dpad?.up;
            case PadBtn.Down: return p.dpad?.down;
            case PadBtn.Left: return p.dpad?.left;
            case PadBtn.Right: return p.dpad?.right;
            case PadBtn.LS: return p.leftStickButton;
        }
        return null;
    }
    public static bool PadHeld(PadBtn b) { var c = Ctl(b); return c != null && c.isPressed; }
    public static bool PadDown(PadBtn b) { var c = Ctl(b); return c != null && c.wasPressedThisFrame && consumed != Time.frameCount; }
    public static Vector2 PadLeft => Gamepad.current?.leftStick != null ? Gamepad.current.leftStick.ReadValue() : Vector2.zero;
    public static Vector2 PadRight => Gamepad.current?.rightStick != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;
#else
    // old Input Manager: buttons only (the sticks need axes set up in the Input Manager, so they're left out)
    static KeyCode Joy(PadBtn b)
    {
        switch (b)
        {
            case PadBtn.A: return KeyCode.JoystickButton0;
            case PadBtn.B: return KeyCode.JoystickButton1;
            case PadBtn.X: return KeyCode.JoystickButton2;
            case PadBtn.Y: return KeyCode.JoystickButton3;
            case PadBtn.LB: return KeyCode.JoystickButton4;
            case PadBtn.RB: return KeyCode.JoystickButton5;
            case PadBtn.Back: return KeyCode.JoystickButton6;
            case PadBtn.Start: return KeyCode.JoystickButton7;
            case PadBtn.LS: return KeyCode.JoystickButton8;
        }
        return KeyCode.None;
    }
    public static bool PadHeld(PadBtn b) { var k = Joy(b); return k != KeyCode.None && Input.GetKey(k); }
    public static bool PadDown(PadBtn b) { var k = Joy(b); return k != KeyCode.None && Input.GetKeyDown(k) && consumed != Time.frameCount; }
    public static Vector2 PadLeft => Vector2.zero;
    public static Vector2 PadRight => Vector2.zero;
#endif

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
