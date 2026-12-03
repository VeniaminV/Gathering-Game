using UnityEngine;

// the farm plot window: pick a crop to plant. Plus the farm goods list in the Bag.
public partial class HUD
{
    FarmPlot plantPlot;

    public void OpenPlant(FarmPlot p) { plantPlot = p; Open(Win.Plant); }

    void DrawPlant()
    {
        if (plantPlot == null) { win = Win.None; return; }
        var c = G.climate;
        Line1($"{c.SeasonName}: crops grow {(Data.SeasonGrow[c.Season] > 1 ? "faster" : Data.SeasonGrow[c.Season] < 1 ? "slower" : "at a normal pace")} (x{Data.SeasonGrow[c.Season]:0.##})."
            + (Farm.HasWell() ? " Water them for +50%." : " Build a Water Well to water them (+50%).") + (c.Raining ? " <color=#61aeeb>It's raining - free watering!</color>" : ""), small, Muted);
        Line1("Plant one of a crop and you get a few back. " + (G.HasPerk("jonah") ? "Jonah harvests and replants for you." : "Jonah the farmer could look after them..."), tiny);
        scroll = GUILayout.BeginScrollView(scroll);
        bool any = false;
        for (int i = 0; i < Data.Crops.Length; i++)
        {
            var cr = Data.Crops[i];
            int have = G.S.items[(int)cr.item];
            var r = Row(62);
            CropIcon(new Vector2(r.x + 30, r.y + 31), i);
            Txt(new Rect(r.x + 56, r.y + 8, 300, 22), Data.Name(cr.item), h2, have > 0 ? Cream : Muted);
            float mins = cr.minutes / Data.SeasonGrow[c.Season];
            Txt(new Rect(r.x + 56, r.y + 32, r.width - 250, 20), $"~{Mathf.CeilToInt(mins)} min  ·  gives {cr.yMin}-{cr.yMax}  ·  {cr.use}", small, Muted);
            Txt(new Rect(r.xMax - 236, r.y + 20, 110, 20), have > 0 ? $"you have {have}" : "none yet", new GUIStyle(small) { alignment = TextAnchor.UpperRight }, have > 0 ? Good : Muted);
            if (Button(new Rect(r.xMax - 112, r.y + 13, 100, 36), "Plant", Good, have > 0))
            {
                if (G.farm.Plant(plantPlot.P, i)) { win = Win.None; GUILayout.EndScrollView(); return; }
            }
            if (have > 0) any = true;
        }
        if (!any) Line1("No seed stock yet. Send a team to the Old Farmhouse (Expedition Table), or recruit Jonah.", small, Bad);
        GUILayout.EndScrollView();
    }

    static readonly Color[] CropColors = { new Color(0.94f, 0.54f, 0.24f), new Color(0.69f, 0.54f, 0.35f), new Color(0.95f, 0.79f, 0.3f), new Color(0.91f, 0.51f, 0.16f), new Color(0.95f, 0.95f, 0.95f), new Color(0.44f, 0.61f, 0.88f), new Color(0.65f, 0.42f, 0.84f) };

    void CropIcon(Vector2 c, int crop)
    {
        Dot(c, 14, new Color(0.25f, 0.2f, 0.15f));
        Dot(c + new Vector2(0, 2), 8, CropColors[Mathf.Clamp(crop, 0, CropColors.Length - 1)]);
        RR(new Rect(c.x - 1.5f, c.y - 11, 3, 6), new Color(0.37f, 0.66f, 0.24f), 1);
    }

    // in the Bag: what the farm has given you
    void DrawFarmGoods()
    {
        bool any = false;
        foreach (var it in new[] { Item.Carrot, Item.Potato, Item.Corn, Item.Pumpkin, Item.Cotton, Item.Flax, Item.Herb, Item.Cloth, Item.Fish, Item.BigFish, Item.Hide, Item.Leather })
            if (G.S.items[(int)it] > 0) any = true;
        if (!any) return;
        Header("Farm, fish & hides");
        Line1("Plant crops on a farm plot, cook food and fish at the campfire, weave cloth at the Workbench, tan hides at the Tanning Rack.", tiny);
        GUILayout.BeginHorizontal();
        int n = 0;
        foreach (var it in new[] { Item.Carrot, Item.Potato, Item.Corn, Item.Pumpkin, Item.Cotton, Item.Flax, Item.Herb, Item.Cloth, Item.Fish, Item.BigFish, Item.Hide, Item.Leather })
        {
            int have = G.S.items[(int)it];
            if (have <= 0) continue;
            var r = GUILayoutUtility.GetRect(130, 40, GUILayout.Width(136), GUILayout.Height(40));
            RR(r, Panel2, 10);
            int ci = Data.CropIndex(it);
            if (ci >= 0) CropIcon(new Vector2(r.x + 20, r.y + 20), ci); else Dot(new Vector2(r.x + 20, r.y + 20), 9, new Color(0.9f, 0.85f, 0.75f));
            Txt(new Rect(r.x + 38, r.y + 10, r.width - 40, 20), $"{Data.Name(it)} <b>{have}</b>", small);
            if (++n % 5 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
        }
        GUILayout.EndHorizontal();
    }
}
