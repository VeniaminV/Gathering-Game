using System.Collections.Generic;
using UnityEngine;

// v0.26, Last Day on Earth style: the backpack screen (you on the left in your armour, everything you carry in a
// grid, details + actions on the right, the quick slots along the bottom), the chest screen, and the hotbar.
public partial class HUD
{
    string invSel;            // selected thing: "r:Wood", "i:Bandage", "slot:0" (an armour slot)
    int gridPage;
    Interactable chestSrc;
    string chestId, chestTitle;

    public void OpenChest(Interactable src, string id, string title)
    {
        chestSrc = src; chestId = id; chestTitle = title; gridPage = 0;
        Open(Win.Chest);
        Sfx.Play(Sfx.Creak, 0.4f);
    }

    // ---- what a thing looks like -------------------------------------------------------------
    static readonly Dictionary<Item, Color> FoodColors = new Dictionary<Item, Color>
    {
        { Item.Berries, Art.Hex("#8E44AD") }, { Item.Carrot, Art.Hex("#E67E22") }, { Item.Corn, Art.Hex("#F4D03F") }, { Item.Potato, Art.Hex("#C9A66B") },
        { Item.Pumpkin, Art.Hex("#D35400") }, { Item.CannedFood, Art.Hex("#B0B6BC") }, { Item.CookedMeat, Art.Hex("#8B4A2B") }, { Item.RawMeat, Art.Hex("#E07A7A") },
        { Item.Stew, Art.Hex("#A0522D") }, { Item.BerryJuice, Art.Hex("#B565D8") }, { Item.MeatSkewer, Art.Hex("#7B3F20") }, { Item.BerryPie, Art.Hex("#C08A4E") },
        { Item.HerbalTea, Art.Hex("#6BBF59") }, { Item.GrilledFish, Art.Hex("#D9A066") }, { Item.VeggieSoup, Art.Hex("#9ACD32") }, { Item.PumpkinPie, Art.Hex("#E59866") },
        { Item.FishStew, Art.Hex("#5D8AA8") }, { Item.Fish, Art.Hex("#7FB3D5") }, { Item.BigFish, Art.Hex("#5499C7") },
    };
    static bool IsMed(Item it) => it == Item.Bandage || it == Item.Medkit || it == Item.Tonic;
    static bool IsTool(Item it) => it == Item.StoneAxe || it == Item.StonePickaxe || it == Item.MetalAxe || it == Item.MetalPickaxe || it == Item.IronAxe || it == Item.IronPickaxe
        || it == Item.CrystalLantern || it == Item.MinersLamp || it == Item.FishingRod;
    static bool IsAmmo(Item it) => it == Item.Arrow || it == Item.Bullet || it == Item.FireArrow || it == Item.PoisonArrow || it == Item.CrystalBullet || it == Item.CrystalCell;
    static bool IsCard(Item it) => it == Item.KeycardRed || it == Item.KeycardGreen || it == Item.KeycardBlue;

    static int Order(Item it)
    {
        if (System.Array.IndexOf(Data.Weapons, it) > 0) return 0;
        if (IsTool(it)) return 1;
        if (Data.GearOf(it) != null) return 2;
        if (IsMed(it)) return 3;
        if (FoodColors.ContainsKey(it)) return 4;
        if (IsAmmo(it)) return 5;
        if (IsCard(it)) return 7;
        if (System.Array.IndexOf(Data.Parts, it) >= 0) return 8;
        return 6; // materials, mods, the rest
    }

    void ThingIcon(Vector2 c, float s, string key)
    {
        if (key == Chests.GoldKey) { if (!Pic(c, s * 1.15f, "coins")) Glyph("coin", c, s, Gold); return; }
        if (Chests.Parse(key, out var r, out var it)) { ResIcon(c, s * 0.42f, (int)r); return; }
        ItemIcon(c, s, it);
    }

    void ItemIcon(Vector2 c, float s, Item it)
    {
        if (Pic(c, s * 1.15f, Icons.Of(it))) return;
        var gear = Data.GearOf(it);
        if (System.Array.IndexOf(Data.Weapons, it) > 0) { Glyph(WeaponGlyph(it), c, s, Data.Weapon(it).crystal ? Purple : Cream); return; }
        if (IsMed(it))
        {
            Dot(c, s * 0.42f, it == Item.Tonic ? Art.Hex("#7FD18B") : Color.white);
            RR(new Rect(c.x - s * 0.08f, c.y - s * 0.26f, s * 0.16f, s * 0.52f), Bad, 1);
            RR(new Rect(c.x - s * 0.26f, c.y - s * 0.08f, s * 0.52f, s * 0.16f), Bad, 1);
            return;
        }
        if (FoodColors.TryGetValue(it, out var fc))
        {
            Dot(c + new Vector2(0, s * 0.04f), s * 0.4f, new Color(0, 0, 0, 0.25f));
            Dot(c, s * 0.38f, fc);
            Dot(c + new Vector2(-s * 0.12f, -s * 0.12f), s * 0.11f, new Color(1, 1, 1, 0.45f));
            return;
        }
        if (gear != null)
        {
            Color tc = gear.tier == 0 ? Art.Hex("#D8CBB0") : gear.tier == 1 ? Art.Hex("#9C6B3E") : gear.tier == 2 ? Art.Hex("#A9B1B9") : Purple;
            if (gear.slot == 0) { Dot(c + new Vector2(0, s * 0.08f), s * 0.34f, tc); RR(new Rect(c.x - s * 0.36f, c.y + s * 0.06f, s * 0.72f, s * 0.2f), Panel2, 2); }
            else if (gear.slot == 1) { RR(new Rect(c.x - s * 0.3f, c.y - s * 0.32f, s * 0.6f, s * 0.64f), tc, 5); RR(new Rect(c.x - s * 0.1f, c.y - s * 0.32f, s * 0.2f, s * 0.14f), Panel2, 2); }
            else { RR(new Rect(c.x - s * 0.3f, c.y - s * 0.3f, s * 0.22f, s * 0.5f), tc, 3); RR(new Rect(c.x - s * 0.3f, c.y + s * 0.08f, s * 0.42f, s * 0.2f), tc, 3); RR(new Rect(c.x + s * 0.06f, c.y - s * 0.3f, s * 0.22f, s * 0.5f), tc, 3); RR(new Rect(c.x + s * 0.06f, c.y + s * 0.08f, s * 0.38f, s * 0.2f), tc, 3); }
            return;
        }
        if (IsTool(it)) { Glyph("hammer", c, s * 0.9f, Cream); return; }
        if (IsAmmo(it))
        {
            Color ac = it == Item.FireArrow ? new Color(1f, 0.55f, 0.25f) : it == Item.PoisonArrow ? new Color(0.5f, 0.9f, 0.35f) : it == Item.CrystalBullet || it == Item.CrystalCell ? Purple : Gold;
            for (int k = -1; k <= 1; k++) RR(new Rect(c.x + k * s * 0.2f - s * 0.05f, c.y - s * 0.3f, s * 0.1f, s * 0.6f), ac, 2);
            return;
        }
        if (IsCard(it))
        {
            Color kc = it == Item.KeycardRed ? Bad : it == Item.KeycardGreen ? Good : Blue;
            RR(new Rect(c.x - s * 0.36f, c.y - s * 0.24f, s * 0.72f, s * 0.48f), kc, 4);
            RR(new Rect(c.x - s * 0.26f, c.y - s * 0.1f, s * 0.2f, s * 0.14f), Gold, 2);
            return;
        }
        Color mc = System.Array.IndexOf(Data.Parts, it) >= 0 ? Art.Hex("#8C99A6") : it == Item.GoldIngot ? Gold : it == Item.CopperWire ? Art.Hex("#C8743A") : it == Item.Leather || it == Item.Hide ? Art.Hex("#9C6B3E") : it == Item.Cloth || it == Item.Cotton ? Art.Hex("#E8E0D0") : Art.Hex("#A9B1B9");
        RR(new Rect(c.x - s * 0.34f, c.y - s * 0.2f, s * 0.68f, s * 0.4f), mc, 4);
        RR(new Rect(c.x - s * 0.34f, c.y - s * 0.2f, s * 0.68f, s * 0.1f), new Color(1, 1, 1, 0.3f), 3);
    }

    // one square in a grid: icon, count, name; returns true when tapped
    bool Tile(Rect r, string key, int count, bool selected, string badge = null)
    {
        Fill(r, selected ? new Color(0.5f, 0.35f, 0.17f) : new Color(1, 1, 1, 0.07f), 10);
        if (selected) Outline(r, Accent, 2.5f, 10);
        ThingIcon(new Vector2(r.center.x, r.y + r.height * 0.42f), r.width * 0.62f, key);
        TipThing(r, key);
        if (count > 1 || key.StartsWith("r:") || key == Chests.GoldKey) Txt(new Rect(r.x, r.yMax - 18, r.width - 6, 16), count.ToString(), new GUIStyle(tiny) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold }, Cream, true);
        if (badge != null) { RR(new Rect(r.x + 3, r.y + 3, 16, 16), Gold, 8); Txt(new Rect(r.x + 3, r.y + 3, 16, 16), badge, new GUIStyle(centerS) { fontSize = 10 }, new Color(0.2f, 0.12f, 0.05f)); }
        return Hit(r);
    }

    List<(string key, int n)> BackpackThings()
    {
        var S = G.S;
        var list = new List<(string, int)>();
        for (int i = 0; i < Data.ResCount; i++) if (S.carried[i] > 0) list.Add((Chests.K((Res)i), S.carried[i]));
        var items = new List<Item>();
        for (int i = 1; i < Data.ItemCount; i++)
        {
            var it = (Item)i;
            if (S.items[i] <= 0) continue;
            var g = Data.GearOf(it);
            if (g != null && S.gear[g.slot] == i && S.items[i] == 1) continue; // being worn: it's on you, not in the bag
            items.Add(it);
        }
        items.Sort((a, b) => Order(a) != Order(b) ? Order(a).CompareTo(Order(b)) : ((int)a).CompareTo((int)b));
        foreach (var it in items) list.Add((Chests.K(it), S.items[(int)it]));
        return list;
    }

    // a paged grid of tiles inside r
    void Grid(Rect r, List<(string key, int n)> things, System.Func<string, string> badge, System.Action<int> tapped, string selected)
    {
        const float tile = 66, gap = 6;
        int cols = Mathf.Max(1, (int)((r.width + gap) / (tile + gap)));
        int rows = Mathf.Max(1, (int)((r.height - 30 + gap) / (tile + gap)));
        int per = cols * rows, pages = Mathf.Max(1, (things.Count + per - 1) / per);
        gridPage = Mathf.Clamp(gridPage, 0, pages - 1);
        if (Event.current.type == EventType.ScrollWheel && r.Contains(Event.current.mousePosition)) { gridPage = Mathf.Clamp(gridPage + (Event.current.delta.y > 0 ? 1 : -1), 0, pages - 1); Event.current.Use(); }
        for (int k = gridPage * per; k < Mathf.Min(things.Count, (gridPage + 1) * per); k++)
        {
            int j = k - gridPage * per;
            var tr = new Rect(r.x + (j % cols) * (tile + gap), r.y + (j / cols) * (tile + gap), tile, tile);
            if (Tile(tr, things[k].key, things[k].n, things[k].key == selected, badge?.Invoke(things[k].key))) { tapped(k); return; }
        }
        if (things.Count == 0) Txt(new Rect(r.x, r.y + 10, r.width, 20), "Empty", small, Muted);
        if (pages > 1)
        {
            var pr = new Rect(r.x, r.yMax - 26, r.width, 24);
            Txt(new Rect(pr.x + 40, pr.y + 3, pr.width - 80, 18), $"page {gridPage + 1} / {pages}", new GUIStyle(small) { alignment = TextAnchor.UpperCenter }, Muted);
            if (Button(new Rect(pr.x, pr.y, 34, 24), "<", Dim, gridPage > 0)) gridPage--;
            if (Button(new Rect(pr.xMax - 34, pr.y, 34, 24), ">", Dim, gridPage < pages - 1)) gridPage++;
        }
    }

    // ---- the backpack screen ---------------------------------------------------------------
    void DrawBackpack()
    {
        var S = G.S;
        var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (Event.current.type == EventType.Layout) return;
        float leftW = Mathf.Min(230, area.width * 0.28f), rightW = Mathf.Min(250, area.width * 0.3f), barH = 92;
        var left = new Rect(area.x, area.y, leftW, area.height - barH - 8);
        var right = new Rect(area.xMax - rightW, area.y, rightW, area.height - barH - 8);
        var mid = new Rect(left.xMax + 12, area.y, right.x - left.xMax - 24, area.height - barH - 8);
        var bar = new Rect(area.x, area.yMax - barH, area.width, barH);

        DrawDoll(left);
        int carried = G.CarriedCount;
        Txt(new Rect(mid.x, mid.y, mid.width, 20), $"Backpack  <b>{carried}/{S.backpackCap}</b>", small, carried >= S.backpackCap ? Bad : Cream);
        Bar(new Rect(mid.x + 150, mid.y + 7, Mathf.Max(20, mid.width - 150), 8), carried / (float)Mathf.Max(1, S.backpackCap), carried >= S.backpackCap ? Bad : Gold);
        var things = BackpackThings();
        Grid(new Rect(mid.x, mid.y + 28, mid.width, mid.height - 28), things,
            k => { if (!k.StartsWith("i:")) return null; Chests.Parse(k, out _, out var it); int sl = Hotbar.SlotOf(it); return sl >= 0 ? (sl + 1).ToString() : S.quickFood == (int)it ? "F" : null; },
            i => invSel = invSel == things[i].key ? null : things[i].key, invSel);
        DrawDetails(right);
        DrawBarEditor(bar);
    }

    // you, in what you're wearing (tap a slot to see it / change it)
    void DrawDoll(Rect r)
    {
        var S = G.S;
        Fill(r, new Color(0, 0, 0, 0.18f), 14);
        float cx = r.center.x, top = r.y + 16;
        // a simple figure
        Color body = new Color(1, 1, 1, 0.1f);
        Dot(new Vector2(cx, top + 34), 22, body);
        RR(new Rect(cx - 26, top + 60, 52, 74), body, 10);
        RR(new Rect(cx - 44, top + 64, 14, 62), body, 7); RR(new Rect(cx + 30, top + 64, 14, 62), body, 7);
        RR(new Rect(cx - 22, top + 138, 18, 70), body, 7); RR(new Rect(cx + 4, top + 138, 18, 70), body, 7);
        Rect[] slots = { new Rect(cx - 27, top + 8, 54, 54), new Rect(cx - 27, top + 70, 54, 54), new Rect(cx - 27, top + 166, 54, 54) };
        for (int sl = 0; sl < 3; sl++)
        {
            var on = (Item)S.gear[sl];
            bool wearing = S.gear[sl] != 0 && G.Has(on);
            string key = "slot:" + sl;
            Fill(slots[sl], wearing ? new Color(0.3f, 0.22f, 0.14f, 0.95f) : new Color(0.15f, 0.11f, 0.08f, 0.85f), 10);
            Outline(slots[sl], invSel == key ? Accent : new Color(1, 1, 1, 0.18f), invSel == key ? 2.5f : 1.5f, 10);
            if (wearing) ItemIcon(slots[sl].center, 34, on);
            else Txt(slots[sl], Data.GearSlots[sl], new GUIStyle(centerS) { fontSize = 10 }, Muted);
            if (Hit(slots[sl])) invSel = invSel == key ? null : key;
        }
        // weapon in hand
        var wr = new Rect(cx + 50, top + 92, 50, 50);
        Fill(wr, new Color(0.3f, 0.22f, 0.14f, 0.95f), 10);
        Outline(wr, new Color(1, 1, 1, 0.18f), 1.5f, 10);
        if (G.player.Weapon != Item.None) ItemIcon(wr.center, 32, G.player.Weapon); else Glyph("fist", wr.center, 26, Cream);
        if (Hit(wr) && G.player.Weapon != Item.None) invSel = Chests.K(G.player.Weapon);
        // tools you have (they work by themselves)
        float ty = top + 236;
        Txt(new Rect(r.x + 10, ty, r.width - 20, 16), "TOOLS", tiny, Accent);
        float tx = r.x + 10;
        foreach (var t in new[] { G.AxeTier >= 3 ? Item.IronAxe : G.AxeTier == 2 ? Item.MetalAxe : Item.StoneAxe, G.PickTier >= 3 ? Item.IronPickaxe : G.PickTier == 2 ? Item.MetalPickaxe : Item.StonePickaxe,
                                  Item.MinersLamp, Item.CrystalLantern, Item.FishingRod })
        {
            if (!G.Has(t) || tx + 38 > r.xMax) continue;
            var tr = new Rect(tx, ty + 18, 36, 36);
            Fill(tr, new Color(1, 1, 1, 0.07f), 8);
            ItemIcon(tr.center, 24, t);
            if (Hit(tr)) invSel = Chests.K(t);
            tx += 40;
        }
        float ay = Mathf.Min(r.yMax - 40, ty + 62);
        Txt(new Rect(r.x + 10, ay, r.width - 20, 36), $"Armor <b>{Mathf.RoundToInt(G.ArmorReduction * 100)}%</b> off every hit" + (G.GearSpeed > 0 ? $"\n<b>+{Mathf.RoundToInt(G.GearSpeed * 100)}%</b> walking speed" : ""), new GUIStyle(tiny) { wordWrap = true }, Cream);
    }

    // what's selected, and what you can do with it
    void DrawDetails(Rect r)
    {
        var S = G.S;
        Fill(r, new Color(0, 0, 0, 0.18f), 14);
        float x = r.x + 12, y = r.y + 10, w = r.width - 24;
        if (invSel == null) { Txt(new Rect(x, y, w, 60), "Tap something to see it.\nTap a quick slot at the bottom to put it there.", new GUIStyle(small) { wordWrap = true }, Muted); return; }
        if (invSel.StartsWith("slot:"))
        {
            int sl = invSel[5] - '0';
            var on = (Item)S.gear[sl];
            bool wearing = S.gear[sl] != 0 && G.Has(on);
            Txt(new Rect(x, y, w, 24), Data.GearSlots[sl], h2, Cream); y += 28;
            Txt(new Rect(x, y, w, 20), wearing ? "Wearing: " + Data.Name(on) : "Nothing on", small, wearing ? Good : Muted); y += 26;
            if (wearing && Button(new Rect(x, y, w, 30), "Take off", Dim)) G.Unequip(sl);
            if (wearing) y += 38;
            foreach (var g in Data.Gear)
            {
                if (g.slot != sl || G.S.items[(int)g.item] <= 0 || (wearing && g.item == on) || y + 34 > r.yMax) continue; // v0.43: the pieces you actually have (not the lower tiers a better one stands in for)
                if (Button(new Rect(x, y, w, 30), "Wear " + Data.Name(g.item), Blue)) G.Equip(g.item);
                y += 36;
            }
            if (!System.Array.Exists(Data.Gear, g => g.slot == sl && G.S.items[(int)g.item] > 0)) Txt(new Rect(x, y, w, 60), "Craft some: cloth at the Workbench, leather at the Tanning Rack, iron at the Forge, crystal at the Lab.", new GUIStyle(tiny) { wordWrap = true }, Muted);
            return;
        }
        bool isRes = Chests.Parse(invSel, out var res, out var it);
        int count = isRes ? S.carried[(int)res] : S.items[(int)it];
        if (!isRes && count <= 0 && !(System.Array.IndexOf(Data.Weapons, it) > 0 && G.Has(it))) { invSel = null; return; }
        ThingIcon(new Vector2(x + 22, y + 22), 40, invSel);
        Txt(new Rect(x + 50, y + 2, w - 50, 22), Chests.Name(invSel), new GUIStyle(h2) { wordWrap = true, fontSize = 16 }, Cream);
        Txt(new Rect(x + 50, y + 24, w - 50, 18), "x" + count, small, Muted);
        y += 52;
        Txt(new Rect(x, y, w, 64), Describe(invSel), new GUIStyle(tiny) { wordWrap = true }, Cream);
        y += 66;
        if (isRes) return;
        var gear = Data.GearOf(it);
        if (gear != null)
        {
            bool worn = S.gear[gear.slot] == (int)it;
            if (Button(new Rect(x, y, w, 32), worn ? "Take off" : "Wear", worn ? Dim : Blue)) { if (worn) G.Unequip(gear.slot); else G.Equip(it); }
            return;
        }
        if (System.Array.IndexOf(Data.Weapons, it) > 0)
        {
            bool eq = G.player.Weapon == it;
            if (Button(new Rect(x, y, w, 32), eq ? "Equipped" : "Equip", eq ? Dim : Accent, !eq)) G.player.SelectWeapon(it);
            y += 40;
        }
        if (Hotbar.IsFood(it))
        {
            if (Button(new Rect(x, y, w, 32), IsMed(it) ? "Use" : "Eat", Good, G.player.health < G.player.maxHealth || Data.FoodBuff(it) != null)) G.player.Eat(it);
            y += 40;
            bool isF = S.quickFood == (int)it;
            if (Button(new Rect(x, y, w, 32), isF ? "F: this one (tap to clear)" : "Eat this with F", isF ? GoldBtn : Dim)) S.quickFood = isF ? -1 : (int)it;
            y += 40;
        }
        if (Hotbar.CanHold(it))
        {
            Txt(new Rect(x, y, w, 16), "QUICK SLOT", tiny, Accent); y += 18;
            float bw = (w - 4 * 4) / 5f;
            int cur = Hotbar.SlotOf(it);
            for (int k = 0; k < Hotbar.Slots; k++)
                if (Button(new Rect(x + k * (bw + 4), y, bw, 30), (k + 1).ToString(), cur == k ? GoldBtn : Dim)) Hotbar.Set(cur == k ? -1 : k, it);
        }
        else if (it == Item.RawMeat) Txt(new Rect(x, y, w, 40), "Cook it at the campfire first (or throw it as bait from the List tab).", new GUIStyle(tiny) { wordWrap = true }, Muted);
    }

    string Describe(string key)
    {
        if (key == Chests.GoldKey) return "Spend it in the Shop and with the Wayfarers.";
        if (Chests.Parse(key, out var r, out var it))
            return $"Level {G.Level(r)}. {G.S.stored[(int)r]} more at camp. Drop it off at the Stash to use it for building.";
        var gear = Data.GearOf(it);
        if (gear != null) return $"{Data.GearTiers[gear.tier]} {Data.GearSlots[gear.slot].ToLower()} armor.";
        if (System.Array.IndexOf(Data.Weapons, it) > 0)
        {
            var w = Data.Weapon(it);
            return $"Damage {w.dmg:0}" + (w.ranged ? $", uses {Data.Name(w.ammo)} ({G.S.items[(int)w.ammo]})" : "") + (w.crystal ? ". Full damage vs mutants." : ".");
        }
        if (Hotbar.IsFood(it)) { var b = Data.FoodBuff(it); return $"+{Data.Heal(it)} health" + (b != null ? ". " + b : "."); }
        if (it == Item.RawMeat) return "Cook it first. Animals love it as bait.";
        if (IsTool(it)) return "A tool: it works by itself when you need it.";
        if (IsAmmo(it)) return "Ammo. Tap your gun on the hotbar again to switch ammo.";
        if (IsCard(it)) return "Opens a vault door of the same color (used up).";
        if (System.Array.IndexOf(Data.Parts, it) >= 0) return System.Array.IndexOf(Data.BatParts, it) >= 0 ? "An upgrade part for your bat. Use it at the Workbench." : "An upgrade part for your bow. Use it at the Gunsmith.";
        return "Used for crafting.";
    }

    // the quick slots along the bottom of the backpack: tap one to put the selected thing there
    void DrawBarEditor(Rect r)
    {
        var S = G.S;
        Fill(r, new Color(0, 0, 0, 0.18f), 14);
        Txt(new Rect(r.x + 12, r.y + 6, 400, 16), "QUICK SLOTS  <color=#c9b89e>keys 1-5 · F eats your F food</color>", tiny, Accent);
        float slot = 58, gap = 8, x = r.x + 12, y = r.y + 26;
        Chests.Parse(invSel ?? "", out _, out var selIt);
        bool canPut = invSel != null && invSel.StartsWith("i:") && Hotbar.CanHold(selIt);
        var bar = Hotbar.Bar;
        for (int k = 0; k < Hotbar.Slots; k++)
        {
            var sr = new Rect(x, y, slot, slot);
            int v = bar[k];
            Fill(sr, canPut ? new Color(0.35f, 0.27f, 0.15f, 0.9f) : new Color(1, 1, 1, 0.07f), 10);
            Outline(sr, canPut ? Gold : new Color(1, 1, 1, 0.15f), canPut ? 2f : 1.5f, 10);
            Txt(new Rect(sr.x + 5, sr.y + 2, 16, 14), (k + 1).ToString(), tiny, Muted);
            if (v >= 0) { ItemIcon(new Vector2(sr.center.x, sr.center.y - 2), 30, (Item)v); if (!Hotbar.IsFood((Item)v) || true) Txt(new Rect(sr.x, sr.yMax - 15, sr.width - 5, 14), Hotbar.IsFood((Item)v) ? S.items[v].ToString() : "", new GUIStyle(tiny) { alignment = TextAnchor.UpperRight }, Cream); }
            if (Hit(sr))
            {
                if (canPut) Hotbar.Set(k, selIt);
                else if (v >= 0) invSel = Chests.K((Item)v);
            }
            x += slot + gap;
        }
        // the F food
        x += 14;
        var fr = new Rect(x, y, slot + 20, slot);
        var qf = Hotbar.QuickFood();
        bool canF = invSel != null && invSel.StartsWith("i:") && Hotbar.IsFood(selIt);
        Fill(fr, new Color(0.25f, 0.45f, 0.28f, 0.92f), 10);
        if (canF) Outline(fr, Gold, 2f, 10);
        Txt(new Rect(fr.x + 5, fr.y + 2, 16, 14), "F", tiny, Good);
        if (qf != Item.None) { ItemIcon(new Vector2(fr.center.x, fr.center.y - 2), 30, qf); Txt(new Rect(fr.x, fr.yMax - 15, fr.width - 5, 14), S.items[(int)qf].ToString(), new GUIStyle(tiny) { alignment = TextAnchor.UpperRight }, Cream); }
        Txt(new Rect(fr.xMax + 8, fr.y + 8, Mathf.Max(0, r.xMax - fr.xMax - 20), 40), S.quickFood >= 0 ? "F eats " + Data.Name((Item)S.quickFood) : qf != Item.None ? "F eats whatever you have (now: " + Data.Name(qf) + "). Pick a food and tap here." : "No food yet", new GUIStyle(tiny) { wordWrap = true }, Muted);
        if (Hit(fr)) { if (canF) S.quickFood = (int)selIt; else if (qf != Item.None) invSel = Chests.K(qf); }
    }

    // ---- a container -----------------------------------------------------------------------
    void DrawChest()
    {
        var c = chestId != null ? Chests.Find(chestId) : null;
        bool gone = chestSrc == null || !chestSrc.gameObject.activeInHierarchy;
        if (c == null || gone || (G.player.transform.position - chestSrc.transform.position).magnitude > chestSrc.range + 2f) { win = Win.None; return; }
        var area = GUILayoutUtility.GetRect(10, 10, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
        if (Event.current.type == EventType.Layout) return;
        float half = (area.width - 16) / 2f;
        var left = new Rect(area.x, area.y, half, area.height - 50);
        var right = new Rect(area.x + half + 16, area.y, half, area.height - 50);
        Fill(left, new Color(0, 0, 0, 0.18f), 14); Fill(right, new Color(0, 0, 0, 0.18f), 14);
        Txt(new Rect(left.x + 12, left.y + 8, half - 24, 20), chestTitle.ToUpper() + "  <color=#c9b89e>tap to take</color>", tiny, Accent);
        int carried = G.CarriedCount, cap = G.S.backpackCap;
        Txt(new Rect(right.x + 12, right.y + 8, half - 24, 20), $"YOUR BACKPACK  <b>{carried}/{cap}</b>  <color=#c9b89e>tap to leave it here</color>", tiny, carried >= cap ? Bad : Accent);
        var items = new List<(string, int)>();
        foreach (var kv in c.items) items.Add((kv.k, kv.v));
        Grid(new Rect(left.x + 10, left.y + 34, half - 20, left.height - 44), items, null, i =>
        {
            var key = c.items[i].k; int want = c.items[i].v;
            int got = Chests.Take(c, i);
            if (got == 0) ToastOnce("Backpack full! Drop things off at the Stash, or leave something here.");
            else { Sfx.Play(Sfx.Coin, 0.4f); if (got < want) ToastOnce($"Backpack full - took {got} {Chests.Name(key)}"); }
        }, null);
        // only resources take backpack room, so only they can be left behind
        var mine = new List<(string, int)>();
        for (int i = 0; i < Data.ResCount; i++) if (G.S.carried[i] > 0) mine.Add((Chests.K((Res)i), G.S.carried[i]));
        int keep = gridPage; gridPage = 0;
        Grid(new Rect(right.x + 10, right.y + 34, half - 20, right.height - 44), mine, null, i => { Chests.Parse(mine[i].Item1, out var r, out _); Chests.PutBack(c, r); }, null);
        gridPage = keep;
        bool full = carried >= cap && c.items.Exists(kv => kv.k.StartsWith("r:"));
        if (Button(new Rect(area.x, area.yMax - 42, half, 40), full ? "Backpack full" : "Take all", full ? Bad : GoldBtn, c.items.Count > 0))
        {
            int before = c.items.Count;
            Chests.TakeAll(c);
            Sfx.Play(Sfx.Coin, 0.5f);
            if (c.items.Count > 0) ToastOnce("Backpack full - the rest stays in here");
        }
        if (Button(new Rect(area.x + half + 16, area.yMax - 42, half, 40), "Close", Dim)) win = Win.None;
        if (c.items.Count == 0 && Repaint && Time.unscaledTime - openedAt > 0.2f) { win = Win.None; Toast($"{chestTitle}: emptied"); }
    }

    // ---- the hotbar on the play screen -------------------------------------------------------
    void DrawQuickBar(bool touch)
    {
        var S = G.S;
        float slot = touch ? 50 : 56, gap = 6;
        float total = Hotbar.Slots * (slot + gap) + slot + 20;
        float x = VW / 2 - total / 2, y = VH - (touch ? 70 : 80);
        Card(new Rect(x - 8, y - 8, total + 10, slot + 16), 18);
        var bar = Hotbar.Bar;
        for (int k = 0; k < Hotbar.Slots; k++)
        {
            var r = new Rect(x, y, slot, slot);
            int v = bar[k];
            bool sel = v >= 0 && System.Array.IndexOf(Data.Weapons, (Item)v) >= 0 && G.player.Weapon == (Item)v;
            if (sel) RR(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(Accent.r, Accent.g, Accent.b, 0.18f + 0.08f * Mathf.Sin(Time.unscaledTime * 3f)), 15);
            Fill(r, sel ? new Color(0.5f, 0.35f, 0.17f) : new Color(1, 1, 1, v >= 0 ? 0.08f : 0.03f), 12);
            if (sel) Outline(r, Accent, 2.5f, 12);
            if (!touch) Txt(new Rect(r.x + 6, r.y + 3, 20, 14), (k + 1).ToString(), tiny, sel ? Gold : Muted);
            if (v >= 0)
            {
                var it = (Item)v;
                bool have = G.Has(it);
                ItemIcon(new Vector2(r.center.x, r.y + slot * 0.38f), slot * 0.42f, it);
                if (System.Array.IndexOf(Data.Weapons, it) > 0)
                {
                    var info = Data.Weapon(it);
                    string lab = Abbrev(it);
                    if (info.ranged) { var am = G.player.AmmoFor(info); lab = S.items[(int)am].ToString(); }
                    Txt(new Rect(r.x, r.yMax - 17, slot, 14), lab, new GUIStyle(centerS) { fontSize = 10 }, have ? (sel ? Cream : Muted) : Bad);
                }
                else Txt(new Rect(r.x, r.yMax - 17, slot, 14), "x" + S.items[v], new GUIStyle(centerS) { fontSize = 10 }, have ? Cream : Bad);
            }
            if (Hit(r)) { if (v >= 0) Hotbar.Use(k); else Open(Win.Inventory); }
            x += slot + gap;
        }
        if (touch) return; // phones have their own big Heal button (it shows your F food)
        var hr = new Rect(x + 4, y, slot + 10, slot);
        var qf = Hotbar.QuickFood();
        Fill(hr, new Color(0.25f, 0.45f, 0.28f, 0.92f), 12);
        Txt(new Rect(hr.x + 6, hr.y + 3, 20, 14), "F", tiny, Good);
        if (qf != Item.None) ItemIcon(new Vector2(hr.center.x, hr.y + slot * 0.38f), slot * 0.42f, qf);
        else Glyph("plus", new Vector2(hr.center.x, hr.y + 20), 18, new Color(0.85f, 1f, 0.85f));
        Txt(new Rect(hr.x, hr.yMax - 17, hr.width, 14), qf != Item.None ? "x" + S.items[(int)qf] : "none", new GUIStyle(centerS) { fontSize = 10 }, Cream);
        if (Hit(hr)) G.player.UseHeal();
    }
}
