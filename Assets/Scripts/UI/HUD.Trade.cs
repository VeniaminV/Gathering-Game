using UnityEngine;

// the Wayfarer caravan (buy / sell / jobs) and the raider envoy's demand
public partial class HUD
{
    void FactionBars()
    {
        var r = Row(58);
        void Bar2(float x, string name, int rep, Color c)
        {
            Txt(new Rect(x, r.y + 6, 220, 20), $"{name}: <b>{Factions.Standing(rep)}</b> ({rep})", small, Cream);
            RR(new Rect(x, r.y + 32, 200, 10), new Color(1, 1, 1, 0.1f), 5);
            float f = (rep + 100) / 200f;
            RR(new Rect(x, r.y + 32, 200 * f, 10), c, 5);
            RR(new Rect(x + 99, r.y + 29, 2, 16), new Color(1, 1, 1, 0.4f), 1);
        }
        Bar2(r.x + 16, "Wayfarers", G.S.repScav, Good);
        Bar2(r.x + 260, "Raiders", G.S.repRaid, Bad);
        var f2 = G.factions;
        string notes = (G.S.repScav >= Factions.HelpAt ? "Wayfarers help in raids. " : "") + (f2.Discount < 1 ? $"{Mathf.RoundToInt((1 - f2.Discount) * 100)}% off. " : "")
            + (f2.Truce ? "Truce: raids every 4th night, no gangs." : f2.RaidEvery == 2 ? "Feud: raids every other night!" : "");
        Txt(new Rect(r.x + 500, r.y + 8, r.width - 510, 44), notes, new GUIStyle(tiny) { wordWrap = true }, Muted);
    }

    void DrawTrade()
    {
        var f = G.factions;
        if (!f.CaravanHere) { win = Win.None; return; }
        FactionBars();
        GUILayout.BeginHorizontal();
        string[] tabs = { "Buy", "Sell", "Jobs" };
        for (int i = 0; i < tabs.Length; i++) { if (LBtn(tabs[i], tab == i ? Accent : new Color(0.32f, 0.27f, 0.22f), true, 0, 34)) { tab = i; scroll = Vector2.zero; } if (i < 2) GUILayout.Space(6); }
        GUILayout.EndHorizontal();
        Line1($"You have <color=#ffd461><b>{G.S.coins}</b></color> gold. The caravan leaves at nightfall and comes back every 4 days.", small, Muted);
        scroll = GUILayout.BeginScrollView(scroll);
        if (tab == 0)
        {
            var st = f.Stock();
            for (int i = 0; i < st.Count; i++)
            {
                var o = st[i];
                var r = Row(48);
                bool done = f.Bought(i);
                Txt(new Rect(r.x + 16, r.y + 13, 360, 22), $"{o.count} x {o.name}", h2, done ? Muted : Cream);
                if (Button(new Rect(r.xMax - 132, r.y + 7, 120, 34), done ? "Sold out" : $"{o.price} gold", Gold, !done && G.S.coins >= o.price)) f.Buy(i);
            }
        }
        else if (tab == 1)
        {
            for (int i = 0; i < Data.ResCount; i++)
            {
                if (!G.S.discovered[i]) continue;
                int n = Factions.ResBundle[i];
                var r = Row(40);
                ResIcon(new Vector2(r.x + 22, r.y + 20), 8, i);
                Txt(new Rect(r.x + 40, r.y + 10, 320, 20), $"{n} {Data.ResNames[i]}  <color=#c9b89e>(you have {G.Total((Res)i)})</color>", body);
                if (Button(new Rect(r.xMax - 132, r.y + 4, 120, 32), "Sell: 1 gold", Good, G.Total((Res)i) >= n)) f.SellRes((Res)i);
            }
            foreach (var (it, gold) in Factions.ItemPrices)
            {
                if (G.S.items[(int)it] <= 0) continue;
                var r = Row(40);
                Txt(new Rect(r.x + 40, r.y + 10, 320, 20), $"1 {Data.Name(it)}  <color=#c9b89e>(you have {G.S.items[(int)it]})</color>", body);
                if (Button(new Rect(r.xMax - 132, r.y + 4, 120, 32), $"Sell: {gold} gold", Good)) f.SellItem(it, gold);
            }
        }
        else
        {
            int step = G.S.wayStep;
            if (step >= Factions.JobTitles.Length) Line1("\"You've done more for us than anyone. Safe roads, friend.\" (all jobs done)", body, Good);
            else
            {
                Line1("\"" + Factions.JobText[step] + "\"", new GUIStyle(body) { wordWrap = true }, Cream);
                var r = Row(56);
                Txt(new Rect(r.x + 16, r.y + 6, 360, 22), Factions.JobTitles[step], h2);
                Txt(new Rect(r.x + 16, r.y + 30, 420, 18), "Reward: " + Factions.JobReward[step] + "   ·   " + f.JobProgress(step), small, Gold);
                if (Button(new Rect(r.xMax - 132, r.y + 10, 120, 36), "Hand in", Good, f.JobReady(step))) f.TurnInJob();
            }
        }
        GUILayout.EndScrollView();
    }

    void DrawEnvoy()
    {
        var f = G.factions;
        if (!f.EnvoyHere) { win = Win.None; return; }
        FactionBars();
        Line1("\"" + Factions.DemandText[Mathf.Min(G.S.raidStep, 2)] + "\"", new GUIStyle(body) { wordWrap = true }, Cream);
        Line1("Paying makes the raiders like you more (and the Wayfarers a little less). Refusing does the opposite.", small, Muted);
        GUILayout.Space(8);
        GUILayout.BeginHorizontal();
        if (LBtn($"Pay {f.DemandCost}", Gold, f.CanPay())) f.AnswerEnvoy(true);
        GUILayout.Space(8);
        if (LBtn("Refuse", Bad)) f.AnswerEnvoy(false);
        GUILayout.EndHorizontal();
    }
}
