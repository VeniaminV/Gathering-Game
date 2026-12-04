using System.Collections.Generic;
using UnityEngine;

// keeping an eye on things (v0.21): remembers the last few errors (so a bug report can include them), measures the
// frame rate, shows it if you ask (Settings), and on phones drops the graphics a notch if the game keeps struggling.
public class Diagnostics : MonoBehaviour
{
    public class Entry { public string when, msg, where; public int count = 1; }
    public static readonly List<Entry> Recent = new List<Entry>();
    public static int Errors;
    public static float Fps = 60f, Worst = 60f;
    static bool hooked;

    public static void Hook()
    {
        if (hooked) return;
        hooked = true;
        Application.logMessageReceived += OnLog;
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        Errors++;
        string where = "";
        if (!string.IsNullOrEmpty(stack))
        {
            var first = stack.Split('\n')[0].Trim();
            where = first.Length > 90 ? first.Substring(0, 90) : first;
        }
        if (Recent.Count > 0 && Recent[Recent.Count - 1].msg == msg) { Recent[Recent.Count - 1].count++; return; }
        Recent.Add(new Entry { when = System.DateTime.Now.ToString("HH:mm:ss"), msg = msg.Length > 160 ? msg.Substring(0, 160) : msg, where = where });
        if (Recent.Count > 10) Recent.RemoveAt(0);
    }

    float acc, maxDt, slowFor;
    int frames;
    float started;
    bool lowered;
    GameManager G => GameManager.I;

    void Start() { started = Time.unscaledTime; }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        acc += dt; frames++;
        maxDt = Mathf.Max(maxDt, dt);
        if (acc < 1f) return;
        Fps = frames / acc;
        Worst = maxDt > 0 ? 1f / maxDt : Fps;
        acc = 0; frames = 0; maxDt = 0;

        // phones: if it's been under ~24 fps for 15 seconds of normal play, go one quality level down (once)
        if (!Application.isMobilePlatform || lowered || Settings.Quality == 0 || G == null || G.Blocked || Time.unscaledTime - started < 25f) { slowFor = 0; return; }
        slowFor = Fps < 24f ? slowFor + 1f : Mathf.Max(0, slowFor - 2f);
        if (slowFor < 15f) return;
        lowered = true;
        Settings.Quality--;
        Settings.SaveAndApply();
        G.Toast($"Graphics lowered to {Settings.QualityNames[Settings.Quality]} to keep things smooth (you can change it in Settings).");
    }

    // a block of info for bug reports
    public static string Report()
    {
        var G = GameManager.I;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Version {GameManager.Version} · {Application.platform} · {SystemInfo.deviceModel} · {SystemInfo.operatingSystem}");
        sb.AppendLine($"Screen {Screen.width}x{Screen.height} · graphics {Settings.QualityNames[Mathf.Clamp(Settings.Quality, 0, 2)]} · ~{Fps:0} fps (worst {Worst:0})");
        if (G != null && G.S != null && G.player != null)
        {
            var p = G.player.transform.position;
            var a = World.AreaAt(p);
            sb.AppendLine($"Slot {SaveSystem.Slot + 1} · loop {G.S.ngLoop + 1} · story step {G.S.quest + 1} · day {G.S.nights + 1} · {GameManager.DifficultyNames[Mathf.Clamp(G.S.difficulty, 0, 2)]}");
            sb.AppendLine($"At ({p.x:0}, {p.z:0}) · {(a != null ? a.name : World.ZoneNames[World.ZoneAt(p.z)])}{(G.InArena ? $" · Crystal Storm wave {G.arena.Wave}" : "")}");
        }
        if (Recent.Count > 0)
        {
            sb.AppendLine($"Recent errors ({Errors} total):");
            foreach (var e in Recent) sb.AppendLine($"  {e.when} {e.msg}{(e.count > 1 ? $" (x{e.count})" : "")}{(e.where != "" ? " @ " + e.where : "")}");
        }
        return sb.ToString();
    }
}
