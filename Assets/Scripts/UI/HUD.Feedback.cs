using System;
using System.IO;
using UnityEngine;

// "Send a note to the dev" (v0.21): a suggestion, an issue or just a note. It's always saved on the device
// (feedback.txt next to the save), and "Send" opens your email app with everything filled in.
// Change DevEmail to wherever you want notes to go.
public partial class HUD
{
    public const string DevEmail = "veniamin@pdx.edu";
    static readonly string[] FeedbackKinds = { "Suggestion", "Issue", "Note" };
    int fbKind;
    string fbText = "";
    bool fbInfo = true;
    float fbSentAt = -99f;

    public static string FeedbackFile => Path.Combine(Application.persistentDataPath, "feedback.txt");

    void DrawFeedback()
    {
        if (Time.unscaledTime - fbSentAt < 4f)
        {
            Txt(GUILayoutUtility.GetRect(10, 50, GUILayout.ExpandWidth(true)), "Thank you!", bigS, Cream, true);
            Line1("Your note is saved on this device, and your email app should have opened with it filled in. Just press send there.", body);
            Line1("No email app? It's in feedback.txt next to your save, and \"Copy\" puts it on the clipboard.", small, Muted);
            GUILayout.Space(10);
            if (LBtn("Done", Accent)) Close();
            return;
        }
        Line1("Found a bug, got an idea, or just want to say something? It goes straight to the developer.", body);
        int k = Choice("What is it?", fbKind, FeedbackKinds);
        if (k != fbKind) fbKind = k;
        string hint = fbKind == 1 ? "What happened, and what were you doing just before?" : fbKind == 0 ? "What would make the game better?" : "Anything at all.";
        Line1(hint, small, Muted);
        var r = GUILayoutUtility.GetRect(10, 150, GUILayout.ExpandWidth(true));
        RR(r, new Color(0.12f, 0.09f, 0.07f, 0.95f), 10);
        var ta = new GUIStyle(body) { wordWrap = true, padding = new RectOffset(10, 10, 8, 8) };
        ta.normal.textColor = Cream;
        Reg(r);
        fbText = GUI.TextArea(r, fbText ?? "", ta);
        if (fbText.Length > 1500) fbText = fbText.Substring(0, 1500);
        if (string.IsNullOrEmpty(fbText)) Txt(new Rect(r.x + 12, r.y + 9, r.width - 20, 22), "Type here...", small, Muted);
        int inf = Choice("Add game info", fbInfo ? 1 : 0, new[] { "No", "Yes" });
        fbInfo = inf == 1;
        Line1(fbInfo ? $"Adds the version, your device, where you are in the game{(Diagnostics.Recent.Count > 0 ? $", and {Diagnostics.Recent.Count} recent error(s)" : "")}. Nothing personal." : "Just your message.", tiny);
        GUILayout.Space(6);
        bool has = fbText.Trim().Length > 0;
        GUILayout.BeginHorizontal();
        if (LBtn("Send", Good, has)) SendFeedback(true);
        GUILayout.Space(8);
        if (LBtn("Copy", Dim, has)) SendFeedback(false);
        GUILayout.EndHorizontal();
        if (G.S.Stat("feedback") > 0) Line1($"You've sent {G.S.Stat("feedback")} note{(G.S.Stat("feedback") == 1 ? "" : "s")} so far. Thanks!", tiny);
    }

    string FeedbackBody() => fbText.Trim() + (fbInfo ? "\n\n---\n" + Diagnostics.Report() : "");

    void SendFeedback(bool email)
    {
        string kind = FeedbackKinds[fbKind];
        string body = FeedbackBody();
        try { File.AppendAllText(FeedbackFile, $"==== {DateTime.Now:yyyy-MM-dd HH:mm} {kind}\n{body}\n\n"); } catch { }
        GUIUtility.systemCopyBuffer = $"[{kind}] {body}";
        G.S.AddStat("feedback");
        if (email)
        {
            string first = fbText.Trim().Split('\n')[0];
            if (first.Length > 50) first = first.Substring(0, 50) + "...";
            string subject = $"[Survival Craft {GameManager.Version}] {kind}: {first}";
            string b = body.Length > 1600 ? body.Substring(0, 1600) + "\n(cut short - the full note is in feedback.txt)" : body;
            Application.OpenURL($"mailto:{DevEmail}?subject={Uri.EscapeDataString(subject)}&body={Uri.EscapeDataString(b)}");
            fbSentAt = Time.unscaledTime;
        }
        else Toast("Copied. Paste it anywhere (and it's saved in feedback.txt too).");
        fbText = "";
    }
}
