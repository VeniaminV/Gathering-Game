using UnityEngine;

// replay windows (v0.18): the Crystal Storm lobby + results, the collection, New Game+, and Scout's row in the bag
public partial class HUD
{
    void DrawStorm()
    {
        var a = G.arena;
        if (a.ShowResults && a.lastCleared >= 0)
        {
            Txt(GUILayoutUtility.GetRect(10, 44, GUILayout.ExpandWidth(true)), $"Waves cleared: <b>{a.lastCleared}</b>", bigS, Cream, true);
            Line1(a.lastBest ? "<color=#ffd461><b>A new best!</b></color>" : $"Your best is {a.Best} waves.", body);
            Line1($"Enemies beaten: {a.lastKills}", body, Muted);
            if (a.lastGold > 0) Line1($"<color=#ffd461>+{a.lastGold} gold</color> for new milestones", body);
            Line1("Your own backpack and gear are back, exactly as you left them.", small, Muted);
            GUILayout.Space(10);
            GUILayout.BeginHorizontal();
            if (LBtn("Go again", Purple)) a.ShowResults = false;
            GUILayout.Space(8);
            if (LBtn("Done", Accent)) Close();
            GUILayout.EndHorizontal();
            return;
        }
        Line1("Endless waves in an arena out in the storm. Pick a kit, last as long as you can.", body);
        Line1("Your real backpack, gear and spot in the world wait safely outside. Nothing in there counts for the story.", small, Muted);
        Line1($"Best: <b>{a.Best}</b> waves   ·   runs: {G.S.Stat("storm_runs")}", body, Gold);
        string ms = "";
        foreach (var m in Arena.Milestones) ms += (G.HasFlag("storm_w" + m) ? "<color=#9be37a>✓</color> " : "") + $"wave {m}: {Arena.MilestoneGold(m)} gold   ";
        Line1(ms, tiny);
        Line1("Every 5th wave a boss comes through. From wave 4, shards fall from the sky - step out of the red circles.", tiny);
        GUILayout.Space(6);
        var why = a.WhyNot;
        if (why != null) { Line1($"<color=#ff9a8a>{why}</color>", body); return; }
        for (int i = 0; i < Arena.KitNames.Length; i++)
        {
            var r = Row(64);
            Txt(new Rect(r.x + 16, r.y + 8, 260, 22), Arena.KitNames[i], h2);
            Txt(new Rect(r.x + 16, r.y + 32, r.width - 170, 30), Arena.KitDesc[i], new GUIStyle(small) { wordWrap = true }, Muted);
            if (Button(new Rect(r.xMax - 140, r.y + 14, 128, 36), "Start", Purple)) a.Begin(i);
        }
    }

    void DrawCollection()
    {
        var c = G.collections;
        Line1($"Trophies <b>{c.TrophyCount}</b>/{Collections.Trophies}   ·   Relics <b>{c.RelicCount}</b>/{Collections.Relics}", body);
        Line1("Build a Trophy Shelf at camp to show them off (6 per shelf). Your collection stays with you through New Game+.", small, Muted);
        Tabs("Trophies", "Relics");
        scroll = GUILayout.BeginScrollView(scroll);
        foreach (var it in Collections.All)
        {
            if (it.trophy != (tab == 0)) continue;
            bool has = c.Has(it.id);
            var r = Row(58);
            Dot(new Vector2(r.x + 30, r.y + 29), 18, has ? (it.trophy ? Gold : Blue) : new Color(0.3f, 0.28f, 0.26f));
            Txt(new Rect(r.x + 12, r.y + 11, 36, 36), has ? (it.trophy ? "★" : "◆") : "?", centerS, has ? new Color(0.3f, 0.2f, 0.05f) : Muted);
            Txt(new Rect(r.x + 60, r.y + 6, 300, 22), has ? it.name : "???", h2, has ? Cream : Muted);
            Txt(new Rect(r.x + 60, r.y + 30, r.width - 70, 26), has ? it.desc : it.where, small, Muted);
        }
        GUILayout.EndScrollView();
    }

    void DrawNewGamePlus()
    {
        int next = G.S.ngLoop + 2;
        Line1($"Start the story over as loop {next}.", h2);
        GUILayout.Space(4);
        Line1("<color=#9be37a>You keep:</color> gold, every recipe you unlocked (rebuild the station and it's all there),", small);
        Line1("your collection, Scout, achievements, your best Storm and Sinkhole runs, your looks.", small);
        Line1("<color=#ff9a8a>Starts over:</color> resources, items, buildings, survivors, the story.", small);
        Line1($"Enemies get tougher every loop: loop {next} has {Mathf.RoundToInt((1f + 0.4f * (next - 1)) * 100)}% health and {Mathf.RoundToInt((1f + 0.25f * (next - 1)) * 100)}% damage.", small, Muted);
        Line1("Crates hold more, and bosses pay more gold, too.", small, Muted);
        GUILayout.Space(10);
        if (!confirmNew) { if (LBtn("Start New Game+", GoldBtn)) confirmNew = true; }
        else
        {
            Line1("Sure? This run's camp is gone for good.", body, Bad);
            GUILayout.BeginHorizontal();
            if (LBtn("Yes, go again", GoldBtn)) { win = Win.None; G.StartNewGamePlus(); }
            GUILayout.Space(8);
            if (LBtn("Not yet", Dim)) confirmNew = false;
            GUILayout.EndHorizontal();
        }
    }

    // the banner at the top while you're in the storm
    void DrawArenaHud()
    {
        var a = G.arena;
        var r = new Rect(VW / 2 - 170, 76, 340, 58);
        Card(r, 20);
        RR(new Rect(r.x, r.y, r.width, 4), Purple, 2);
        string top = a.Wave == 0 ? "Get ready..." : $"Wave {a.Wave}";
        Txt(new Rect(r.x, r.y + 6, r.width, 26), top, new GUIStyle(h2) { alignment = TextAnchor.UpperCenter }, Cream, true);
        string sub = !a.Running ? "The storm wins this time" : a.Left == 0 ? $"next wave in {Mathf.CeilToInt(a.BreakLeft)}" : $"{a.Left} left  ·  best {a.Best}";
        Txt(new Rect(r.x, r.y + 33, r.width, 18), sub, new GUIStyle(small) { alignment = TextAnchor.UpperCenter }, Muted);
    }

    // Scout's line at the top of the backpack window
    void DogRow()
    {
        var d = G.dog;
        if (d == null || !d.Rescued) return;
        var S = G.S;
        var r = Row(52);
        Dot(new Vector2(r.x + 28, r.y + 26), 16, new Color(0.69f, 0.48f, 0.27f));
        Txt(new Rect(r.x + 12, r.y + 12, 32, 28), "S", centerS, Color.white);
        Txt(new Rect(r.x + 54, r.y + 6, 200, 20), Dog.Name, h2);
        string st = S.dogRest > 0 ? $"resting at camp ({Mathf.CeilToInt(S.dogRest)}s)" : S.dogState == 2 ? "waiting at camp" : "following you";
        Txt(new Rect(r.x + 54, r.y + 28, 300, 18), st + $"  ·  bite {d.BiteDmg:0}", small, Muted);
        Bar(new Rect(r.x + 250, r.y + 12, 140, 10), S.dogHp / d.MaxHp, Good);
        if (S.dogState == 1 && S.dogRest <= 0) { if (Button(new Rect(r.xMax - 150, r.y + 9, 138, 34), "Send him home", Dim)) d.SendHome(); }
        else if (S.dogState == 2) Txt(new Rect(r.xMax - 230, r.y + 16, 218, 20), "walk up to him to take him along", tiny);
    }
}
