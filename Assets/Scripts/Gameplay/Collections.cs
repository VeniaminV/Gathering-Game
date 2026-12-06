using System.Collections.Generic;
using UnityEngine;

// collections (v0.18): a trophy from every big fight, and rare old-world relics from crates, vaults and Scout's digs.
// they're kept through New Game+, and they show up on Trophy Shelves you build at camp.
public class Collectible
{
    public string id, name, desc, where;
    public bool trophy;
    public System.Func<GameManager, bool> earned; // trophies: when you've earned it
}

public class Collections : MonoBehaviour
{
    public static readonly List<Collectible> All = new List<Collectible>
    {
        T("t_alpha", "Alpha's Fang", "As long as your hand. The pack never came back to Maple Street.", "Beat the Alpha Wolf", g => g.HasFlag("boss_AlphaWolf")),
        T("t_brick", "Brick's Helmet", "Dented, spray-painted, and still smells like him.", "Beat Brick, the raider boss", g => g.HasFlag("boss_RaiderBoss")),
        T("t_brute", "Brute Crystal", "A chunk off the Crystal Brute's shoulder. It still hums.", "Beat the Crystal Brute", g => g.HasFlag("boss_CrystalBrute")),
        T("t_stalker", "Frozen Claw", "Never quite thaws, even next to the campfire.", "Beat the Frost Stalker", g => g.HasFlag("boss_FrostStalker")),
        T("t_heart", "Heart Shard", "Grey and quiet now. Hard to believe it was ever alive.", "Destroy the Crystal Heart", g => g.HasFlag("boss_Heart")),
        T("t_tide", "Warden's Claw", "Big enough to sit in. Marisol wants it back for the lighthouse.", "Beat the Tide Warden", g => g.HasFlag("boss_TideWarden")),
        T("t_lighthouse", "Diver's Lamp", "From the Sentinel's helmet. It flickers on by itself sometimes.", "Clear the Lighthouse Cellar", g => g.HasFlag("dboss_lighthouse")),
        T("t_lab", "Sealed Sample", "One of the Albatross's jars. Ilse says don't open it.", "Clear the Flooded Lab", g => g.HasFlag("dboss_lab")),
        T("t_mall", "Brute's Sledgehammer", "The giant in the Mall Basement won't be needing it.", "Clear the Mall Basement", g => g.HasFlag("dboss_mall")),
        T("t_dive", "Sinkhole Lantern", "Found on a ledge seven levels down. Someone went deeper.", "Reach depth 7 in the Sinkhole", g => g.S.Stat("dive_best") >= 7),
        T("t_storm10", "Storm Medal", "For lasting 10 waves of the Crystal Storm.", "Reach wave 10 in the Crystal Storm", g => g.S.Stat("storm_best") >= 10),
        T("t_storm20", "Storm Crown", "For lasting 20 waves. The storm blinked first.", "Reach wave 20 in the Crystal Storm", g => g.S.Stat("storm_best") >= 20),
        T("t_loop", "Loop Ring", "Proof you've saved the world more than once.", "Start a New Game+", g => g.S.ngLoop >= 1),
        R("r_walkman", "Walkman", "Still has a mixtape in it. Side B is all love songs."),
        R("r_robot", "Wind-up Robot", "Walks in circles and sparks a little. Ruvim loves it."),
        R("r_photo", "Family Photo", "A family at the beach, squinting at the sun. Nobody knows who they were."),
        R("r_globe", "Snow Globe", "A tiny city with tiny snow. Shake it and it's three summers ago."),
        R("r_duck", "Rubber Duck", "Squeaks. Survived the end of the world better than most."),
        R("r_vinyl", "Vinyl Record", "Scratched, but it plays. Nell knows every word."),
        R("r_cart", "Game Cartridge", "Blow on it first. Nothing left to play it on."),
        R("r_watch", "Pocket Watch", "Stopped at 4:12, the moment the light came down."),
        R("r_teddy", "Teddy Bear", "Missing one eye. Kept somebody brave for a long time."),
        R("r_lava", "Lava Lamp", "No power, no lava. Still the coolest thing at camp."),
        R("r_camera", "Instant Camera", "One shot left. You're saving it."),
        R("r_gnome", "Garden Gnome", "Followed you home. Probably."),
        R("r_earth", "Desk Globe", "All the old borders. Somebody drew a crystal on the city in marker."),
        R("r_phone", "Rotary Phone", "Pick it up and there's a dial tone. That can't be right."),
    };

    static Collectible T(string id, string name, string desc, string where, System.Func<GameManager, bool> earned) => new Collectible { id = id, name = name, desc = desc, where = where, trophy = true, earned = earned };
    static Collectible R(string id, string name, string desc) => new Collectible { id = id, name = name, desc = desc, where = "Old-world junk: vaults, crates, hidden stashes and Scout's digs" };
    public static Collectible Get(string id) => All.Find(c => c.id == id);
    public static int Version; // goes up whenever something is added, so shelves know to redraw

    GameManager G => GameManager.I;
    float t;

    public bool Has(string id) => G.S.collection.Contains(id);
    public int Count => G.S.collection.Count;
    public int TrophyCount { get { int n = 0; foreach (var c in All) if (c.trophy && Has(c.id)) n++; return n; } }
    public int RelicCount { get { int n = 0; foreach (var c in All) if (!c.trophy && Has(c.id)) n++; return n; } }
    public static int Trophies { get { int n = 0; foreach (var c in All) if (c.trophy) n++; return n; } }
    public static int Relics => All.Count - Trophies;

    public void Add(string id, Vector3? at = null)
    {
        if (Has(id)) return;
        var c = Get(id);
        if (c == null) return;
        G.S.collection.Add(id);
        Version++;
        G.Toast((c.trophy ? "New trophy: " : "Found a relic: ") + c.name + "! Put it on a Trophy Shelf at camp.");
        if (at != null) G.hud.Popup(at.Value, c.name, HUD.Gold);
        Sfx.Play(Sfx.Quest, 0.7f);
    }

    // a rare old-world relic you don't have yet (nothing once you've found them all)
    public bool TryRelic(float chance, Vector3 at)
    {
        if (G.InArena || Random.value > chance) return false;
        var missing = All.FindAll(c => !c.trophy && !Has(c.id));
        if (missing.Count == 0) return false;
        Add(missing[Random.Range(0, missing.Count)].id, at);
        return true;
    }

    void Update()
    {
        if (G.InArena && G.arena.Running) return;
        t -= Time.unscaledDeltaTime;
        if (t > 0) return;
        t = 1f;
        foreach (var c in All)
        {
            if (!c.trophy || Has(c.id)) continue;
            bool ok;
            try { ok = c.earned(G); } catch { ok = false; }
            if (ok) { Add(c.id); break; }
        }
    }

    // little models, roughly 0.4m, sitting on y = 0 -----------------------------------------
    public static void Model(string id, Transform p)
    {
        GameObject C(Vector3 pos, Vector3 sc, Color c, float glow = 0) => Art.P(PrimitiveType.Cube, p, pos, sc, c, false, glow);
        GameObject S(Vector3 pos, Vector3 sc, Color c, float glow = 0) => Art.P(PrimitiveType.Sphere, p, pos, sc, c, false, glow);
        GameObject Y(Vector3 pos, Vector3 sc, Color c, float glow = 0) => Art.P(PrimitiveType.Cylinder, p, pos, sc, c, false, glow);
        void Rot(GameObject g, float x, float y, float z) => g.transform.localEulerAngles = new Vector3(x, y, z);
        Color grey = Art.Hex("#8C8F94"), dark = Art.Hex("#3D3D3D");
        switch (id)
        {
            case "t_alpha": Y(new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.03f, 0.3f), Models.DarkWood); Rot(C(new Vector3(0, 0.2f, 0), new Vector3(0.08f, 0.32f, 0.08f), Art.Hex("#F2EBDD")), 0, 0, 15); break;
            case "t_brick":
                S(new Vector3(0, 0.12f, 0), new Vector3(0.36f, 0.3f, 0.36f), Art.Hex("#C03030"));
                C(new Vector3(0, 0.03f, 0.1f), new Vector3(0.4f, 0.04f, 0.2f), dark); C(new Vector3(0.05f, 0.2f, 0.15f), new Vector3(0.12f, 0.04f, 0.02f), Color.white); break;
            case "t_brute": for (int i = 0; i < 4; i++) Rot(C(new Vector3(-0.1f + i * 0.07f, 0.14f, 0), new Vector3(0.08f, 0.24f + (i % 2) * 0.1f, 0.08f), Models.Crystal, 1.2f), 0, i * 30, -15 + i * 10); break;
            case "t_stalker": for (int i = -1; i <= 1; i++) Rot(C(new Vector3(i * 0.08f, 0.13f, 0), new Vector3(0.05f, 0.28f, 0.05f), Models.Ice, 0.8f), 0, 0, i * 15); C(new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.06f, 0.14f), Art.Hex("#DDE8F0")); break;
            case "t_heart": S(new Vector3(0, 0.17f, 0), Vector3.one * 0.3f, Art.Hex("#8C8794")); S(new Vector3(0.05f, 0.2f, 0.1f), Vector3.one * 0.1f, Art.Hex("#C77DFF"), 1.5f); break;
            case "t_tide": Rot(S(new Vector3(0, 0.15f, 0), new Vector3(0.42f, 0.22f, 0.26f), Art.Hex("#D8604A")), 0, 0, 20); Rot(C(new Vector3(0.15f, 0.28f, 0), new Vector3(0.08f, 0.2f, 0.08f), Models.Crystal, 1.2f), 0, 0, -20); break;
            case "t_lighthouse": S(new Vector3(0, 0.16f, 0), Vector3.one * 0.3f, Art.Hex("#B07A45")); Rot(Y(new Vector3(0, 0.17f, 0.15f), new Vector3(0.16f, 0.02f, 0.16f), Art.Hex("#6FE3D0"), 1.2f), 90, 0, 0); break;
            case "t_lab": Y(new Vector3(0, 0.15f, 0), new Vector3(0.18f, 0.15f, 0.18f), new Color(0.8f, 0.95f, 1f)); S(new Vector3(0, 0.13f, 0), Vector3.one * 0.1f, Models.Crystal, 1.5f); Y(new Vector3(0, 0.31f, 0), new Vector3(0.2f, 0.02f, 0.2f), grey); break;
            case "t_mall": Rot(Y(new Vector3(0, 0.05f, 0), new Vector3(0.05f, 0.22f, 0.05f), Models.DarkWood), 0, 0, 90); C(new Vector3(0.2f, 0.1f, 0), new Vector3(0.14f, 0.2f, 0.14f), Art.Hex("#5A5F66")); break;
            case "t_dive": C(new Vector3(0, 0.03f, 0), new Vector3(0.2f, 0.06f, 0.2f), dark); C(new Vector3(0, 0.16f, 0), new Vector3(0.14f, 0.2f, 0.14f), Art.Hex("#FFE0A0"), 1.5f); C(new Vector3(0, 0.29f, 0), new Vector3(0.18f, 0.04f, 0.18f), dark); break;
            case "t_storm10":
            case "t_storm20":
                bool gold = id == "t_storm20";
                C(new Vector3(0, 0.25f, 0), new Vector3(0.06f, 0.12f, 0.02f), gold ? Art.Hex("#6B3FA0") : Art.Hex("#4FA8FF"));
                Rot(Y(new Vector3(0, 0.13f, 0), new Vector3(0.22f, 0.02f, 0.22f), gold ? Models.GoldC : Art.Hex("#C08A4A"), 0.6f), 90, 0, 0);
                Rot(C(new Vector3(0, 0.13f, 0.02f), new Vector3(0.07f, 0.07f, 0.02f), Models.Crystal, 1.2f), 0, 0, 45); break;
            case "t_loop": Rot(Y(new Vector3(0, 0.13f, 0), new Vector3(0.22f, 0.03f, 0.22f), Models.GoldC, 0.6f), 90, 0, 0); S(new Vector3(0, 0.24f, 0), Vector3.one * 0.07f, Models.Crystal, 1.5f); break;
            case "r_walkman": C(new Vector3(0, 0.12f, 0), new Vector3(0.24f, 0.24f, 0.07f), Art.Hex("#4F81BD")); C(new Vector3(0, 0.14f, -0.04f), new Vector3(0.16f, 0.09f, 0.01f), dark); C(new Vector3(0, 0.3f, 0), new Vector3(0.3f, 0.02f, 0.02f), dark); break;
            case "r_robot": C(new Vector3(0, 0.12f, 0), new Vector3(0.16f, 0.18f, 0.12f), grey); C(new Vector3(0, 0.27f, 0), new Vector3(0.12f, 0.1f, 0.1f), grey); S(new Vector3(0.03f, 0.28f, -0.05f), Vector3.one * 0.03f, Art.Hex("#FF5A3C"), 2f); S(new Vector3(-0.03f, 0.28f, -0.05f), Vector3.one * 0.03f, Art.Hex("#FF5A3C"), 2f); break;
            case "r_photo": Rot(C(new Vector3(0, 0.14f, 0), new Vector3(0.24f, 0.28f, 0.02f), Art.Hex("#C9A46A")), -10, 0, 0); Rot(C(new Vector3(0, 0.14f, -0.012f), new Vector3(0.18f, 0.2f, 0.01f), Art.Hex("#7FB8D6")), -10, 0, 0); break;
            case "r_globe": C(new Vector3(0, 0.04f, 0), new Vector3(0.2f, 0.08f, 0.2f), Models.DarkWood); S(new Vector3(0, 0.18f, 0), Vector3.one * 0.22f, new Color(0.85f, 0.93f, 1f)); C(new Vector3(0, 0.14f, 0), new Vector3(0.06f, 0.1f, 0.06f), grey); break;
            case "r_duck": S(new Vector3(0, 0.08f, 0), new Vector3(0.22f, 0.16f, 0.26f), Art.Hex("#FFD24A")); S(new Vector3(0, 0.2f, 0.07f), Vector3.one * 0.12f, Art.Hex("#FFD24A")); C(new Vector3(0, 0.19f, 0.15f), new Vector3(0.06f, 0.03f, 0.05f), Art.Hex("#F08A3C")); break;
            case "r_vinyl": Rot(Y(new Vector3(0, 0.15f, 0), new Vector3(0.3f, 0.01f, 0.3f), Art.Hex("#1A1A1A")), 80, 0, 0); Rot(Y(new Vector3(0, 0.15f, -0.01f), new Vector3(0.1f, 0.012f, 0.1f), Art.Hex("#C0504D")), 80, 0, 0); break;
            case "r_cart": C(new Vector3(0, 0.1f, 0), new Vector3(0.18f, 0.2f, 0.04f), grey); C(new Vector3(0, 0.12f, -0.025f), new Vector3(0.14f, 0.1f, 0.01f), Art.Hex("#E8432F")); break;
            case "r_watch": Rot(Y(new Vector3(0, 0.12f, 0), new Vector3(0.18f, 0.02f, 0.18f), Models.GoldC), 80, 0, 0); Rot(Y(new Vector3(0, 0.12f, -0.012f), new Vector3(0.14f, 0.01f, 0.14f), new Color(0.97f, 0.95f, 0.9f)), 80, 0, 0); Y(new Vector3(0, 0.23f, 0), new Vector3(0.04f, 0.02f, 0.04f), Models.GoldC); break;
            case "r_teddy": S(new Vector3(0, 0.1f, 0), new Vector3(0.2f, 0.2f, 0.16f), Art.Hex("#A0703A")); S(new Vector3(0, 0.25f, 0), Vector3.one * 0.14f, Art.Hex("#A0703A")); S(new Vector3(-0.06f, 0.31f, 0), Vector3.one * 0.05f, Art.Hex("#A0703A")); S(new Vector3(0.06f, 0.31f, 0), Vector3.one * 0.05f, Art.Hex("#A0703A")); S(new Vector3(0.03f, 0.26f, -0.06f), Vector3.one * 0.025f, Color.black); break;
            case "r_lava": Y(new Vector3(0, 0.04f, 0), new Vector3(0.12f, 0.04f, 0.12f), grey); Y(new Vector3(0, 0.17f, 0), new Vector3(0.1f, 0.1f, 0.1f), Art.Hex("#FF7AC8"), 0.8f); S(new Vector3(0, 0.2f, 0), Vector3.one * 0.05f, Art.Hex("#FFB040"), 1.5f); Y(new Vector3(0, 0.29f, 0), new Vector3(0.06f, 0.03f, 0.06f), grey); break;
            case "r_camera": C(new Vector3(0, 0.1f, 0), new Vector3(0.24f, 0.18f, 0.16f), Color.white); Rot(Y(new Vector3(0, 0.1f, -0.09f), new Vector3(0.1f, 0.02f, 0.1f), dark), 90, 0, 0); C(new Vector3(-0.07f, 0.17f, -0.081f), new Vector3(0.04f, 0.02f, 0.01f), Art.Hex("#E8432F")); break;
            case "r_gnome": Y(new Vector3(0, 0.08f, 0), new Vector3(0.14f, 0.08f, 0.14f), Art.Hex("#4F81BD")); S(new Vector3(0, 0.19f, 0), Vector3.one * 0.1f, Art.Hex("#F2C9A0")); S(new Vector3(0, 0.16f, -0.03f), new Vector3(0.1f, 0.08f, 0.06f), Color.white); Rot(C(new Vector3(0, 0.29f, 0), new Vector3(0.08f, 0.14f, 0.08f), Art.Hex("#C0392B")), 0, 45, 0); break;
            case "r_earth": C(new Vector3(0, 0.02f, 0), new Vector3(0.14f, 0.04f, 0.14f), Models.DarkWood); C(new Vector3(0, 0.07f, 0), new Vector3(0.02f, 0.1f, 0.02f), Models.GoldC); S(new Vector3(0, 0.2f, 0), Vector3.one * 0.2f, Art.Hex("#4F81BD")); S(new Vector3(0.04f, 0.24f, -0.05f), new Vector3(0.08f, 0.06f, 0.06f), Art.Hex("#7ED957")); break;
            case "r_phone": C(new Vector3(0, 0.06f, 0), new Vector3(0.22f, 0.12f, 0.2f), Art.Hex("#C0392B")); Rot(Y(new Vector3(0, 0.13f, -0.04f), new Vector3(0.12f, 0.01f, 0.12f), Color.white), 20, 0, 0); C(new Vector3(0, 0.16f, 0.05f), new Vector3(0.26f, 0.05f, 0.06f), Art.Hex("#C0392B")); break;
            default: C(new Vector3(0, 0.1f, 0), Vector3.one * 0.2f, grey); break;
        }
    }

    // the shelf itself: two planks on a frame, three spots on each
    public const int PerShelf = 6;
    public static Transform ShelfModel(Transform box, Vector3 p, float rot)
    {
        var t = Art.Node("Trophy shelf", box, p);
        t.localEulerAngles = new Vector3(0, rot, 0);
        for (int s = -1; s <= 1; s += 2) Art.P(PrimitiveType.Cube, t, new Vector3(s * 1.0f, 0.8f, 0), new Vector3(0.1f, 1.6f, 0.5f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.8f, 0.24f), new Vector3(2.1f, 1.6f, 0.05f), Models.Wood);
        for (int k = 0; k < 3; k++) Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.08f + k * 0.7f, 0), new Vector3(2.0f, 0.06f, 0.5f), Models.DarkWood);
        Art.P(PrimitiveType.Cube, t, new Vector3(0, 1.62f, 0), new Vector3(2.2f, 0.08f, 0.56f), Models.DarkWood);
        NewArt.Apply(t, "TrophyShelf", NewArt.Fit.Stretch);
        return t;
    }
    public static Vector3 ShelfSlot(int i) => new Vector3(-0.62f + (i % 3) * 0.62f, 0.11f + (i / 3) * 0.7f, -0.02f);
}

// a shelf at camp: shows the next 6 things in your collection (the first shelf you built shows the first 6...)
public class TrophyShelf : Interactable
{
    public static readonly List<TrophyShelf> Shelves = new List<TrophyShelf>();
    public Placed placed;
    Transform items;
    int shown = -1, shownIndex = -1;

    protected override void OnEnable() { base.OnEnable(); Shelves.Add(this); }
    protected override void OnDisable() { base.OnDisable(); Shelves.Remove(this); }

    // which shelf this is, in the order they were built
    public int Index
    {
        get
        {
            int n = 0;
            foreach (var s in Shelves) if (s != this && s.placed != null && placed != null && G.S.decor.IndexOf(s.placed.save) < G.S.decor.IndexOf(placed.save)) n++;
            return n;
        }
    }
    public int Showing { get { int from = Index * Collections.PerShelf; return Mathf.Clamp(G.S.collection.Count - from, 0, Collections.PerShelf); } }

    public override string Prompt => G.S.collection.Count == 0 ? "Trophy Shelf (empty - beat bosses and find relics)" : "Look at your collection";
    public override void Interact(Player p) => G.hud.Open(HUD.Win.Collection);

    void Update()
    {
        int idx = Index;
        if (shown == Collections.Version && shownIndex == idx && items != null) return;
        shown = Collections.Version; shownIndex = idx;
        if (items != null) Destroy(items.gameObject);
        items = Art.Node("Items", transform, Vector3.zero);
        var col = G.S.collection;
        for (int i = 0; i < Collections.PerShelf; i++)
        {
            int k = idx * Collections.PerShelf + i;
            if (k >= col.Count) break;
            var slot = Art.Node(col[k], items, Collections.ShelfSlot(i));
            Collections.Model(col[k], slot);
        }
    }
}
