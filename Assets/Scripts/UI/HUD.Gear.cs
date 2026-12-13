using UnityEngine;

// the armor section of the Bag: what you're wearing in each slot, and swapping pieces
public partial class HUD
{
    void DrawGear()
    {
        bool any = false;
        foreach (var g in Data.Gear) if (G.S.items[(int)g.item] > 0) any = true;
        Header("Armor");
        if (!any) { Line1("Craft armor: cloth at the Workbench, leather at the Tanning Rack, iron at the Forge, crystal at the Lab.", small, Muted); return; }
        Line1($"Takes <b>{Mathf.RoundToInt(G.ArmorReduction * 100)}%</b> off every hit" + (G.GearSpeed > 0 ? $"  ·  <b>+{Mathf.RoundToInt(G.GearSpeed * 100)}%</b> walking speed" : ""), small, Cream);
        for (int slot = 0; slot < 3; slot++)
        {
            var r = Row(48);
            var on = Data.GearOf((Item)G.S.gear[slot]);
            bool wearing = on != null && G.Has(on.item);
            Txt(new Rect(r.x + 16, r.y + 6, 80, 18), Data.GearSlots[slot].ToUpper(), tiny, Accent);
            Txt(new Rect(r.x + 16, r.y + 22, 220, 22), wearing ? Data.Name(on.item) : "nothing", body, wearing ? Cream : Muted);
            float bx = r.xMax - 12;
            foreach (var g in Data.Gear)
            {
                if (g.slot != slot || G.S.items[(int)g.item] <= 0 || (wearing && g.item == on.item)) continue; // v0.43: only pieces you actually have
                bx -= 118;
                if (Button(new Rect(bx, r.y + 8, 112, 32), "Wear " + Data.GearTiers[g.tier], Blue)) G.Equip(g.item);
            }
            if (wearing) { bx -= 76; if (Button(new Rect(bx, r.y + 8, 70, 32), "Take off", new Color(0.4f, 0.34f, 0.28f))) G.Unequip(slot); }
        }
        // weapon mods and special ammo
        var mods = new System.Collections.Generic.List<string>();
        if (G.Has(Item.Scope)) mods.Add("Scope (+35% range)");
        if (G.Has(Item.Grip)) mods.Add("Steady Grip (fires 20% faster)");
        if (G.Has(Item.CrystalEdge)) mods.Add("Crystal Edge (melee counts as crystal)");
        var ammo = new System.Collections.Generic.List<string>();
        foreach (var a in new[] { Item.FireArrow, Item.PoisonArrow, Item.CrystalBullet }) if (G.Has(a)) ammo.Add($"{G.S.items[(int)a]} {Data.Name(a)}");
        if (mods.Count > 0) Line1("<b>Mods:</b> " + string.Join(", ", mods), small, Cream);
        if (ammo.Count > 0) Line1("<b>Special ammo:</b> " + string.Join(", ", ammo) + "  <color=#c9b89e>(X, or tap the selected weapon, to switch)</color>", small, Cream);
    }
}
