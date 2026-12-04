using UnityEngine;

// polish (v0.19): the tutorial tip card, save slots and controls pages in Settings
public partial class HUD
{
    void DrawTip()
    {
        var t = G.tutorial != null ? G.tutorial.Current : null;
        if (t == null || win != Win.None || BuildMode) return;
        float a = Mathf.Clamp01(G.tutorial.Shown * 4f);
        float w = Mathf.Min(470, VW - 40);
        var r = new Rect(VW / 2 - w / 2, 76 + (1f - a) * -10f, w, 62);
        Card(r, 18, new Color(0.2f, 0.16f, 0.12f, 0.94f * a));
        RR(new Rect(r.x + 12, r.y + 12, 40, 20), new Color(Accent.r, Accent.g, Accent.b, a), 10);
        Txt(new Rect(r.x + 12, r.y + 12, 40, 20), "TIP", new GUIStyle(centerS) { fontSize = 11 }, new Color(1, 1, 1, a));
        Txt(new Rect(r.x + 62, r.y + 9, w - 160, 46), t.Text, new GUIStyle(small) { wordWrap = true }, new Color(Cream.r, Cream.g, Cream.b, a));
        if (Button(new Rect(r.xMax - 88, r.y + 14, 76, 32), "Got it", Dim)) G.tutorial.Dismiss();
    }

    // Settings → save slots: three separate games side by side
    void SaveSlots()
    {
        Header("Save slots");
        Line1("Three separate games. Switching saves this one first.", small, Muted);
        for (int i = 0; i < SaveSystem.Slots; i++)
        {
            var info = SaveSystem.Peek(i);
            bool cur = i == SaveSystem.Slot;
            var r = Row(52);
            Txt(new Rect(r.x + 16, r.y + 6, 200, 22), $"Slot {i + 1}" + (cur ? "  <color=#9be37a>(playing)</color>" : ""), h2);
            string sub = info == null ? "empty" :
                $"{(info.ngLoop > 0 ? $"Loop {info.ngLoop + 1} · " : "")}story step {info.quest + 1} · day {info.nights + 1} · {GameManager.DifficultyNames[Mathf.Clamp(info.difficulty, 0, 2)]}" +
                (info.lastSaveTicks > 0 ? $" · saved {new System.DateTime(info.lastSaveTicks, System.DateTimeKind.Utc).ToLocalTime():MMM d, HH:mm}" : "");
            Txt(new Rect(r.x + 16, r.y + 28, r.width - 180, 20), sub, small, Muted);
            if (!cur && Button(new Rect(r.xMax - 150, r.y + 9, 138, 34), info == null ? "Start here" : "Load", info == null ? Good : Blue)) { win = Win.None; G.SwitchSlot(i); }
        }
    }

    void ControlsHelp()
    {
        Header("Controls");
        if (GameInput.PadActive)
        {
            Line1("Left stick move (RB or click it to sprint) · right stick aim · RT attack · X gather (hold) · A use", small);
            Line1("Y switch weapon · LB switch ammo · B heal · Start menu · View/Back map", small);
            Line1("D-pad: up bag · down build · left journal · right tasks. In menus: D-pad / stick to pick, A to press, B to close.", small);
            Line1("Build mode: Y rotate · A place · B leave", small);
        }
        else if (GameInput.UsingTouch)
        {
            Line1("Left joystick move (push past the ring to sprint) · drag the right side to aim and attack", small);
            Line1("Gather, Use, Swap and Heal buttons on the right · menus in the top right", small);
        }
        else
        {
            Line1("WASD move · Shift sprint · mouse aim · click attack (or gather) · Space gather · E use / close", small);
            Line1("Q / wheel / 1-6 switch weapon · X switch ammo · F heal · I bag · B build · M map · J journal · T tasks · G shop · Esc menu", small);
            Line1("A controller works too: just pick one up and press a button.", small, Muted);
        }
    }
}
