using UnityEngine;

// password-locked developer menu: jump around the story, spawn loot, god mode, teleport
public partial class HUD
{
    string devCode = "";
    int devAmount = 1;
    static readonly int[] DevAmounts = { 10, 100, 1000, 10000 };
    static readonly KeyCode[] DigitKeys = { KeyCode.Alpha0, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4,
                                            KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9 };

    void DevKeys()
    {
        if (DevTools.Unlocked) return;
        for (int d = 0; d < 10; d++) if (GameInput.Down(DigitKeys[d])) DevDigit(d);
        if (GameInput.Down(KeyCode.Backspace) && devCode.Length > 0) devCode = devCode.Substring(0, devCode.Length - 1);
        if (GameInput.Down(KeyCode.Return)) DevEnter();
    }

    void DevDigit(int d) { if (devCode.Length < 6) { devCode += d; Sfx.Play(Sfx.Click, 0.5f); } }

    void DevEnter()
    {
        if (DevTools.TryPassword(devCode)) { Toast("Developer tools unlocked"); tab = 0; }
        else { Toast(Time.unscaledTime < DevTools.lockedUntil ? "Too many tries. Wait a bit." : "Wrong password"); Sfx.Play(Sfx.Hurt, 0.4f); }
        devCode = "";
    }

    void DrawDev()
    {
        if (!DevTools.Unlocked) { DrawDevLock(); return; }
        Tabs("Story", "Loot", "Player & world");
        scroll = GUILayout.BeginScrollView(scroll);
        if (tab == 0) DevStory();
        else if (tab == 1) DevLoot();
        else DevWorld();
        GUILayout.EndScrollView();
    }

    void DrawDevLock()
    {
        float wait = DevTools.lockedUntil - Time.unscaledTime;
        Line1(wait > 0 ? $"Locked. Try again in {Mathf.CeilToInt(wait)}s." : "Enter the password.", body, wait > 0 ? Bad : Cream);
        var box = GUILayoutUtility.GetRect(10, 56, GUILayout.ExpandWidth(true));
        var shown = new Rect(box.center.x - 110, box.y + 4, 220, 48);
        RR(shown, new Color(0.12f, 0.09f, 0.07f), 12);
        Txt(shown, devCode.Length == 0 ? "- - -" : new string('*', devCode.Length), new GUIStyle(centerS) { fontSize = 26 }, Cream);
        GUILayout.Space(6);

        // keypad (works with mouse/touch, or type digits + Enter)
        var pad = GUILayoutUtility.GetRect(10, 4 * 56, GUILayout.ExpandWidth(true));
        float bw = 86, bh = 50, x0 = pad.center.x - (bw * 3 + 16) / 2;
        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "Clear", "0", "Enter" };
        for (int i = 0; i < keys.Length; i++)
        {
            var kr = new Rect(x0 + (i % 3) * (bw + 8), pad.y + (i / 3) * (bh + 6), bw, bh);
            var col = keys[i] == "Enter" ? Good : keys[i] == "Clear" ? Dim : Accent;
            if (!Button(kr, keys[i], col, wait <= 0, new GUIStyle(centerS) { fontSize = 18 })) continue;
            if (keys[i] == "Enter") DevEnter();
            else if (keys[i] == "Clear") devCode = "";
            else DevDigit(keys[i][0] - '0');
        }
        GUILayout.Space(6);
        Line1("For testing only. It locks again every time the game restarts.", tiny);
    }

    // story --------------------------------------------------------------------
    void DevStory()
    {
        var q = G.quests;
        Line1($"Now on step {G.S.quest + 1}/{q.steps.Count}: <b>{q.Current?.title}</b>", body, Cream);
        Line1("Jumping ahead builds, recruits and unlocks everything the earlier steps would have.", small, Muted);
        Line1("Jumping back only moves the quest marker (it won't take things away).", small, Muted);
        GUILayout.BeginHorizontal();
        if (LBtn("Teleport to quest marker", Blue)) { DevTools.TeleportToQuest(); Close(); }
        GUILayout.Space(6);
        if (LBtn("Finish this step", Good, G.S.quest < q.steps.Count - 1)) q.JumpTo(G.S.quest + 1);
        GUILayout.EndHorizontal();

        string[] acts = { "Act 1 - Overgrown Suburb", "Act 2 - Whispering Forest", "Act 3 - City Ruins", "Act 4 - Frozen Station", "Act 5 - Crystal Hollow", "Act 6 - The Coast", "Act 7 - Aftermath" };
        int[] actStart = { 0, 11, 19, 25, 33, QuestManager.HeartStep + 1, QuestManager.HeartStep + 1 + QuestManager.CoastSteps };
        for (int i = 0; i < q.steps.Count; i++)
        {
            int a = System.Array.IndexOf(actStart, i);
            if (a >= 0) Header(acts[a]);
            var r = Row(34);
            bool cur = i == G.S.quest;
            Txt(new Rect(r.x + 12, r.y + 7, r.width - 120, 22), $"{i + 1}. {q.steps[i].title}" + (q.steps[i].major ? "  <color=#ffd166>*</color>" : ""),
                cur ? new GUIStyle(body) { fontStyle = FontStyle.Bold } : body, cur ? Gold : i < G.S.quest ? Muted : Cream);
            if (Button(new Rect(r.xMax - 92, r.y + 3, 84, 28), cur ? "here" : "Go", cur ? Dim : Accent, !cur, new GUIStyle(centerS) { fontSize = 13 }))
            {
                q.JumpTo(i);
                Toast($"Jumped to: {q.steps[i].title}");
            }
        }
    }

    // loot ---------------------------------------------------------------------
    void DevLoot()
    {
        devAmount = Choice("Amount", devAmount, new[] { "10", "100", "1000", "10000" });
        int n = DevAmounts[devAmount];
        GUILayout.BeginHorizontal();
        if (LBtn($"+{n} every resource", Accent)) { DevTools.AddRes(n); Toast($"+{n} of everything (in the stash)"); }
        GUILayout.Space(6);
        if (LBtn($"+{n} gold", Gold)) { G.S.coins += n; Toast($"+{n} gold"); }
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        if (LBtn($"+{n} ammo (all kinds)", Accent)) { DevTools.Ammo(n); Toast($"+{n} arrows, bullets and cells"); }
        GUILayout.Space(6);
        if (LBtn($"+{Mathf.Min(n, 999)} food & meds", Good)) { DevTools.Heals(Mathf.Min(n, 999)); Toast("Food and meds added"); }
        GUILayout.EndHorizontal();

        Header("One resource");
        for (int i = 0; i < Data.ResCount; i++)
        {
            var r = Row(36);
            ResIcon(new Vector2(r.x + 20, r.y + 18), 9, i);
            Txt(new Rect(r.x + 38, r.y + 8, 200, 22), $"{Data.ResNames[i]}  <color=#c9b89e>camp {G.S.stored[i]}</color>", body);
            if (Button(new Rect(r.xMax - 92, r.y + 3, 84, 30), "+" + n, Accent, true, new GUIStyle(centerS) { fontSize = 13 })) G.AddStored((Res)i, n);
        }

        Header("Gear");
        GUILayout.BeginHorizontal();
        if (LBtn("All tools & weapons", Accent)) { DevTools.AllGear(); Toast("Got every tool and weapon"); }
        GUILayout.Space(6);
        if (LBtn("Max bat & bow", Accent)) { DevTools.MaxWeapons(); Toast($"{Data.BatTiers[Data.BatTier]} + {Data.BowTiers[Data.BowTier]}"); }
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        if (LBtn("All upgrade parts", Dim)) { DevTools.Parts(); Toast("Got one of each upgrade part"); }
        GUILayout.Space(6);
        if (LBtn("Reset bat & bow", Dim)) { G.S.batTier = 0; G.S.bowTier = 0; Toast("Back to a plain Bat and Bow"); }
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        GUILayout.BeginHorizontal();
        if (LBtn("Max all buildings", Dim)) { DevTools.MaxBuildings(); Toast("Every building rebuilt and maxed"); }
        GUILayout.Space(6);
        if (LBtn("Backpack +100", Dim)) { G.S.backpackCap += 100; Toast("Backpack holds " + G.S.backpackCap); }
        GUILayout.EndHorizontal();
        Header($"Errors caught ({Diagnostics.Errors})");
        if (Diagnostics.Recent.Count == 0) Line1("None so far.", small, Muted);
        foreach (var e in Diagnostics.Recent) Line1($"{e.when} {e.msg}{(e.count > 1 ? $" x{e.count}" : "")}", tiny, Bad);
        Line1($"Feedback notes are saved in {FeedbackFile}", tiny, Muted);
        Header("World map (v0.22)");
        GUILayout.BeginHorizontal();
        if (LBtn(pinEdit ? "Pin editing: ON" : "Pin editing: off", pinEdit ? Purple : Dim)) { pinEdit = !pinEdit; Toast(pinEdit ? "Open the map, pick a pin and drag it. 'Copy pins' copies the numbers." : "Pin editing off"); }
        GUILayout.EndHorizontal();
        Header("Replay (v0.18)");
        GUILayout.BeginHorizontal();
        if (LBtn("Rescue Scout", Dim, G.S.dogState == 0)) { G.S.dogState = 1; G.S.dogHp = G.dog.MaxHp; G.dog.Place(); Toast("Scout is following you"); }
        GUILayout.Space(6);
        if (LBtn("Fill collection", Dim)) { foreach (var c in Collections.All) G.collections.Add(c.id); Toast("Everything collected"); }
        GUILayout.Space(6);
        if (LBtn("Unlock Storm + NG+", Dim)) { G.SetFlag("storm_unlocked"); G.SetFlag("talk_ilse_twin"); Toast("Crystal Storm and New Game+ unlocked (pause menu)"); }
        GUILayout.EndHorizontal();
    }

    // player & world -----------------------------------------------------------
    void DevWorld()
    {
        GUILayout.BeginHorizontal();
        if (LBtn(DevTools.God ? "God mode: ON" : "God mode: off", DevTools.God ? Good : Dim)) DevTools.God = !DevTools.God;
        GUILayout.Space(6);
        if (LBtn("Full health", Good)) DevTools.Heal();
        GUILayout.EndHorizontal();
        Line1("God mode: no damage and endless sprint.", tiny);

        Header("Time of day");
        GUILayout.BeginHorizontal();
        string[] tn = { "Morning", "Noon", "Evening", "Midnight" };
        float[] tv = { 0.27f, 0.5f, 0.72f, 0.0f };
        for (int i = 0; i < tn.Length; i++)
        {
            if (LBtn(tn[i], Dim)) G.S.time = tv[i];
            if (i < tn.Length - 1) GUILayout.Space(6);
        }
        GUILayout.EndHorizontal();
        Header($"Weather & season (now: {G.climate.Label})");
        GUILayout.BeginHorizontal();
        for (int i = 0; i < Climate.SkyNames.Length; i++)
        {
            if (LBtn(Climate.SkyNames[i], Dim, true, 0, 32)) G.climate.Force((Climate.Sky)i);
            GUILayout.Space(4);
        }
        if (LBtn("Auto", Dim, true, 0, 32)) G.climate.Unforce();
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        for (int i = 0; i < 4; i++)
        {
            int season = i;
            if (LBtn(Data.SeasonNames[i], Dim, true, 0, 32)) G.S.nights += ((season - G.climate.Season + 4) % 4) * Climate.SeasonDays;
            GUILayout.Space(4);
        }
        if (LBtn("Ripen all crops", Good, true, 0, 32)) foreach (var pl in G.S.plots) if (pl.crop >= 0) pl.grow = 1f;
        GUILayout.EndHorizontal();
        GUILayout.Space(6);
        if (LBtn(G.raids.Active ? "Raid in progress" : "Start a random raid now", Bad, !G.raids.Active)) { G.raids.StartRaid(); Close(); }
        GUILayout.Space(4);
        GUILayout.BeginHorizontal();
        for (int k = 0; k < Raids.KindNames.Length; k++)
        {
            if (LBtn(Raids.KindNames[k], new Color(0.55f, 0.3f, 0.28f), !G.raids.Active, 0, 32)) { G.S.nextRaid = k * 10; G.raids.StartRaid(); Close(); }
            if (k < Raids.KindNames.Length - 1) GUILayout.Space(4);
        }
        GUILayout.EndHorizontal();
        if (LBtn("Repair every building", Dim)) { G.S.bdmg.Clear(); foreach (var pl in Placed.All) { pl.hp = pl.maxHp; pl.save.hp = -1; } Toast("Everything repaired"); }

        Header("Teleport");
        for (int z = 0; z < World.ZoneNames.Length; z++)
            if (LBtn(z == 0 ? "Camp (Overgrown Suburb)" : World.ZoneNames[z], Blue)) { DevTools.TeleportZone(z); Close(); }

        GUILayout.Space(10);
        if (LBtn("Lock developer tools", Dim)) { DevTools.Unlocked = false; DevTools.God = false; Close(); }
    }
}
