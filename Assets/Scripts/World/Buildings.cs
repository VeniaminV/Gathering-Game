using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// fades a group of renderers (roofs, upper walls, tree tops) see-through.
// "inside" = you walked into the building, "occluded" = it's between the camera and you.
public class Fader : MonoBehaviour
{
    public static readonly List<Fader> All = new List<Fader>();
    public readonly List<Renderer> rends = new List<Renderer>();
    public float insideAlpha = 0.1f, occludeAlpha = 0.3f;
    public bool inside;
    public float Alpha => alpha;

    float alpha = 1f, occludedUntil = -1f;
    bool faded, hasBounds, shadowsOff;
    public bool ShadowsOff => shadowsOff;
    Bounds bounds;
    Material[] originals;
    readonly Dictionary<Material, Material> fades = new Dictionary<Material, Material>();

    void OnEnable() { All.Add(this); }
    void OnDisable()
    {
        All.Remove(this);
        if (faded) Restore();
        alpha = 1f;
        inside = false;
    }

    public void Add(Transform root)
    {
        if (root == null) return;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (!rends.Contains(r)) rends.Add(r);
        hasBounds = false;
    }

    // world box around the fading parts (used by the camera to see if it blocks the player)
    public Bounds WorldBounds
    {
        get
        {
            if (hasBounds) return bounds;
            bool any = false;
            foreach (var r in rends)
            {
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            hasBounds = any;
            return any ? bounds : new Bounds(transform.position, Vector3.zero);
        }
    }

    public void Occlude() { occludedUntil = Time.time + 0.25f; }

    // jump straight to the see-through inside look (Exterior: the model just went away)
    public void SnapInside()
    {
        inside = true;
        alpha = insideAlpha;
        if (!faded) Begin();
        foreach (var m in fades.Values) Art.SetAlpha(m, alpha);
    }

    void LateUpdate()
    {
        float want = inside ? insideAlpha : Time.time < occludedUntil ? occludeAlpha : 1f;
        if (alpha == want) return;
        alpha = Mathf.MoveTowards(alpha, want, Time.deltaTime * (want < alpha ? 4f : 2.5f));
        if (alpha >= 1f) { Restore(); return; }
        if (!faded) Begin();
        if (shadowsOff != inside) Shadows(!inside);
        foreach (var m in fades.Values) Art.SetAlpha(m, alpha);
    }

    // v0.44 playtest ("black flashes on the screen"): a tree or building the camera looks through used to drop its shadow the
    // moment it started to fade and drop it back when it was solid again, so big dark patches blinked on and off as you
    // walked. Now only a walk-in you're inside lets the sun in; things you see through keep their shadow.
    void Shadows(bool on)
    {
        shadowsOff = !on;
        foreach (var r in rends) if (r != null) r.shadowCastingMode = on ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }

    void Begin()
    {
        faded = true;
        originals = new Material[rends.Count];
        for (int i = 0; i < rends.Count; i++)
        {
            var r = rends[i];
            if (r == null) continue;
            var m = r.sharedMaterial;
            originals[i] = m;
            if (m == null) continue;
            if (!fades.TryGetValue(m, out var f)) { f = Art.FadeMat(m); fades[m] = f; }
            var fc = m.color; fc.a = alpha; f.color = fc; // the source may have changed colour since (seasons)
            r.sharedMaterial = f;
        }
        Shadows(!inside); // inside a walk-in: let the sun into the room
    }

    void Restore()
    {
        faded = false;
        alpha = 1f;
        if (originals == null) return;
        for (int i = 0; i < rends.Count && i < originals.Length; i++)
        {
            if (rends[i] == null || originals[i] == null) continue;
            rends[i].sharedMaterial = originals[i];
        }
        Shadows(true);
    }
}

// sits on the camera: anything big between the camera and the player turns see-through
public class Occlusion : MonoBehaviour
{
    void LateUpdate()
    {
        var g = GameManager.I;
        if (g == null || g.player == null) return;
        Vector3 cam = transform.position, pp = g.player.transform.position;
        foreach (var f in Fader.All)
        {
            var b = f.WorldBounds;
            if (b.size.sqrMagnitude < 0.01f) continue;
            float dx = b.center.x - pp.x, dz = b.center.z - pp.z;
            if (dx * dx + dz * dz > 22f * 22f) continue;
            if (Blocks(b, cam, pp + Vector3.up * 0.9f) || Blocks(b, cam, pp + Vector3.up * 1.7f)) f.Occlude();
        }
    }

    static bool Blocks(Bounds b, Vector3 from, Vector3 to)
    {
        var d = to - from;
        float len = d.magnitude;
        if (len < 0.01f) return false;
        return b.IntersectRay(new Ray(from, d / len), out float dist) && dist < len - 0.5f;
    }
}

// a building you can walk into
public class WalkIn : MonoBehaviour
{
    public static readonly List<WalkIn> All = new List<WalkIn>();
    public static WalkIn Current;

    public string id, title;
    public Shell shell; // the blocky building it belongs to (v0.26: the model swap needs its size)
    public float halfX, halfZ; // inner floor area (local)
    public Fader fader;
    public Light lamp;
    public readonly List<Searchable> spots = new List<Searchable>();
    public bool PlayerInside { get; private set; }

    GameManager G => GameManager.I;

    void OnEnable() { All.Add(this); }
    void OnDisable()
    {
        All.Remove(this);
        if (Current == this) Current = null;
        PlayerInside = false;
        if (fader != null) fader.inside = false;
    }

    public bool Contains(Vector3 world, float margin = 0f)
    {
        var l = transform.InverseTransformPoint(world);
        return Mathf.Abs(l.x) < halfX + margin && Mathf.Abs(l.z) < halfZ + margin;
    }

    public int Left
    {
        get { int n = 0; foreach (var s in spots) if (!s.Searched) n++; return n; }
    }

    void Update()
    {
        var p = G != null ? G.player : null;
        if (p == null) return;
        bool now = !p.dead && Contains(p.transform.position, PlayerInside ? 0.15f : -0.05f);
        if (now != PlayerInside)
        {
            PlayerInside = now;
            if (now)
            {
                Current = this;
                if (!G.HasFlag("visit_" + id))
                {
                    G.SetFlag("visit_" + id);
                    G.S.AddStat("houses");
                    if (spots.Count > 0) G.Toast($"{title}: {spots.Count} places to search");
                }
            }
            else if (Current == this) Current = null;
        }
        if (fader != null) fader.inside = now;
        if (lamp != null && lamp.enabled != now) lamp.enabled = now;
    }
}

public enum LootKind { Fridge, Cabinet, Wardrobe, Nightstand, Bookshelf, Toolbox, Shelf, Register, Locker, Desk, Medicine, Samples }

// a cupboard, fridge, locker... you can search once. it stays searched forever (saved), unlike trees that grow back.
public class Searchable : Interactable
{
    public static Searchable Active;
    public const float SearchTime = 1.1f;

    public string id, label;
    public LootKind kind;
    public int page = -1; // diary page hidden in here
    public Item bonus = Item.None; // a weapon upgrade part that's always in here
    public WalkIn house;
    public float progress;

    class Mover { public Transform t; public Vector3 p0, p1; public Quaternion r0, r1; }
    readonly List<Mover> movers = new List<Mover>();
    bool searching, shownMovers;
    float open;

    public bool Searched => G != null && G.HasFlag("loot_" + id);
    public bool Searching => searching;
    public override bool Available => (!Searched || Chests.HasLoot("loot_" + id)) && (house == null || house.PlayerInside);
    public override string Prompt => searching ? "Searching..." : Searched ? "Open the " + label.ToLower() : "Search the " + label.ToLower();
    string Title => char.ToUpper(label[0]) + label.Substring(1);

    // doors swing / drawers slide when it's opened
    public void AddMover(Transform t, Vector3 rotDelta, Vector3 posDelta)
    {
        if (t == null) return;
        movers.Add(new Mover { t = t, p0 = t.localPosition, p1 = t.localPosition + posDelta, r0 = t.localRotation, r1 = t.localRotation * Quaternion.Euler(rotDelta) });
    }

    void Start()
    {
        if (Searched) { open = 1f; Apply(); }
    }

    public override void Interact(Player p)
    {
        if (Searched && Chests.HasLoot("loot_" + id)) { G.hud.OpenChest(this, "loot_" + id, Title); return; }
        if (searching || Searched) return;
        searching = true;
        progress = 0f;
        Active = this;
        Sfx.Play(Sfx.Rummage, 0.5f);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (Active == this) Active = null;
        searching = false;
    }

    void Update()
    {
        if (searching)
        {
            var p = G.player;
            Vector3 d = p.transform.position - transform.position; d.y = 0;
            if (p.dead || d.magnitude > range + 0.7f)
            {
                searching = false;
                if (Active == this) Active = null;
            }
            else
            {
                progress += Time.deltaTime / SearchTime;
                if (progress >= 1f) Finish();
            }
        }
        float want = Searched ? 1f : searching ? 0.25f + progress * 0.2f : 0f;
        if (open != want) { open = Mathf.MoveTowards(open, want, Time.deltaTime * 2.5f); Apply(); }
    }

    void Apply()
    {
        float k = open * open * (3f - 2f * open);
        foreach (var m in movers)
        {
            if (m.t == null) continue;
            m.t.localPosition = Vector3.Lerp(m.p0, m.p1, k);
            m.t.localRotation = Quaternion.Slerp(m.r0, m.r1, k);
        }
            // v0.27: with the 3D model on, the blocky door / drawer pops back into view as it opens (the model can't open)
        if (open > 0.01f && !shownMovers)
        {
            shownMovers = true;
            foreach (var m in movers) if (m.t != null) foreach (var r in m.t.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
        }
}

    void Finish()
    {
        searching = false;
        if (Active == this) Active = null;
        G.SetFlag("loot_" + id);
        G.S.AddStat("searched");
        if (bonus != Item.None) G.GivePart(bonus, 1f, transform.position);
        switch (kind) // random upgrade parts while you need them
        {
            case LootKind.Toolbox: case LootKind.Desk:
                if (!G.GivePart(Item.Nails, 0.3f, transform.position) && World.ZoneAt(transform.position.z) >= 2) G.GivePart(Item.SawBlade, 0.25f, transform.position);
                break;
            case LootKind.Shelf: if (World.ZoneAt(transform.position.z) >= 2) G.GivePart(Item.SawBlade, 0.12f, transform.position); break;
            case LootKind.Locker:
                if (!G.GivePart(Item.AxeHead, 0.25f, transform.position)) G.GivePart(Item.HuntingKnife, 0.2f, transform.position);
                break;
        }
        Chests.Into = Chests.Fresh("loot_" + id); // v0.26: what you find goes in it, then you take what you want
        string got;
        try { got = Loot.Roll(kind); } finally { Chests.Into = null; }
        Sfx.Play(Sfx.Creak, 0.45f);
        if (got != null)
        {
            Sfx.Play(Sfx.Coin, 0.6f);
            G.hud.Popup(transform.position, got, new Color(1f, 0.86f, 0.4f));
            Fx.Burst(transform.position + Vector3.up * 0.4f, Models.GoldC, 8, 2.5f);
        }
        else
        {
            G.hud.Popup(transform.position, "empty", new Color(0.8f, 0.8f, 0.8f));
            G.Toast(Loot.EmptyLine(kind));
        }
        if (page >= 0 && !G.HasFlag("page_" + page))
        {
            G.SetFlag("page_" + page);
            G.S.AddStat("pages");
            G.hud.OpenNote(Diary.Titles[page], Diary.Pages[page]);
            G.Toast("Diary page added to your journal");
        }
        if (Chests.HasLoot("loot_" + id) && G.hud.win == HUD.Win.None) G.hud.OpenChest(this, "loot_" + id, Title);
        if (house != null && house.Left == 0)
        {
            G.S.AddStat("cleared");
            G.Toast(house.title + " - searched top to bottom!");
            Sfx.Play(Sfx.Quest, 0.5f);
        }
    }
}

// what you find. a bit of everything, weighted by what the furniture is.
public static class Loot
{
    static GameManager G => GameManager.I;
    static int R(int a, int b) => Random.Range(a, b + 1);
    static float V => Random.value;

    public static string Roll(LootKind k)
    {
        float v = V;
        switch (k)
        {
            case LootKind.Fridge:
                if (v < 0.15f) return null;
                if (v < 0.6f) return Give(Item.CannedFood, R(1, 2));
                if (v < 0.85f) return Give(Item.Berries, R(3, 5));
                return Give(Item.CannedFood, 3);
            case LootKind.Cabinet:
                if (v < 0.4f) return Give(Item.CannedFood, R(1, 2));
                if (v < 0.65f) return Stuff(Res.Fiber, R(4, 7));
                if (v < 0.85f) return Gold(R(2, 5));
                return Give(Item.Bandage, 1);
            case LootKind.Wardrobe:
                if (v < 0.5f) return Stuff(Res.Fiber, R(5, 9));
                if (v < 0.75f) return Give(Item.Bandage, R(1, 2));
                return Gold(R(3, 7));
            case LootKind.Nightstand:
                if (v < 0.35f) return Gold(R(4, 9));
                if (v < 0.6f) return Give(Item.Bandage, 1);
                if (v < 0.85f) return Ammo();
                return Give(Item.Medkit, 1);
            case LootKind.Bookshelf:
                if (v < 0.2f) return null;
                if (v < 0.6f) return Gold(R(2, 5));
                return Stuff(Res.Fiber, R(3, 6));
            case LootKind.Toolbox:
                if (v < 0.6f) return Stuff(Res.Scrap, R(4, 8));
                if (v < 0.85f) return Ammo();
                return Gold(R(2, 5));
            case LootKind.Shelf:
                if (v < 0.5f) return Give(Item.CannedFood, R(2, 3));
                if (v < 0.75f) return Stuff(Res.Fiber, R(4, 6));
                return Gold(R(2, 6));
            case LootKind.Register:
                return Gold(R(3, 6));
            case LootKind.Medicine:
                if (v < 0.55f) return Give(Item.Bandage, R(2, 3));
                if (v < 0.85f) return Give(Item.Medkit, 1);
                return Gold(R(3, 6));
            case LootKind.Locker:
                if (v < 0.35f) return Ammo();
                if (v < 0.65f) return Give(Item.Medkit, 1);
                if (v < 0.85f) return Stuff(Res.Scrap, R(5, 9));
                return Gold(R(5, 10));
            case LootKind.Samples:
                return Stuff(Res.Crystal, R(2, 4));
            case LootKind.Desk:
                if (v < 0.5f) return Gold(R(4, 8));
                if (v < 0.8f) return Stuff(Res.Scrap, R(3, 6));
                return Give(Item.Bandage, 1);
        }
        return null;
    }

    public static string EmptyLine(LootKind k)
    {
        switch (k)
        {
            case LootKind.Fridge: return "Nothing in the fridge but very old mold.";
            case LootKind.Bookshelf: return "Just soggy books. Nothing useful.";
            default: return "Empty. Someone got here first.";
        }
    }

    static string Give(Item it, int n)
    {
        if (Chests.Into != null) Chests.Put(Chests.Into, Chests.K(it), n); else G.Gain(it, n);
        return n > 1 ? $"{n} {Data.Name(it)}" : Data.Name(it);
    }

    static string Gold(int n)
    {
        if (Chests.Into != null) { Chests.Put(Chests.Into, Chests.GoldKey, n); return $"{n} gold"; }
        G.S.coins += n;
        return $"{n} gold";
    }

    // resources go in your backpack; if it's full the rest is left for camp (so nothing is lost)
    static string Stuff(Res r, int n)
    {
        if (Chests.Into != null) { Chests.Put(Chests.Into, Chests.K(r), n); return $"{n} {Data.ResNames[(int)r]}"; }
        int room = Mathf.Max(0, G.S.backpackCap - G.CarriedCount);
        int bag = Mathf.Min(room, n);
        if (bag > 0) G.AddCarried(r, bag, false);
        if (n > bag) { G.AddStored(r, n - bag); return $"{n} {Data.ResNames[(int)r]} (bag full - rest sent to camp)"; }
        return $"{n} {Data.ResNames[(int)r]}";
    }

    static string Ammo()
    {
        if (G.Has(Item.CrystalRifle) && V < 0.35f) return Give(Item.CrystalCell, 5);
        if (G.Has(Item.Pistol) && V < 0.6f) return Give(Item.Bullet, R(5, 8));
        if (G.Has(Item.Bow)) return Give(Item.Arrow, R(6, 10));
        return Stuff(Res.Scrap, R(3, 5));
    }
}

// enemies and helpers don't use physics, so buildings register their walls here and they slide around them
public static class Obstacles
{
    struct Box { public Transform t; public Vector3 c, wc; public float hx, hz, reach; }
    static readonly List<Box> boxes = new List<Box>();

    // v0.21: a grid of 8m cells, so a question about one spot only looks at the walls near it (same answers, far fewer checks)
    const float GridCell = 8f;
    static readonly Dictionary<long, List<int>> grid = new Dictionary<long, List<int>>();
    static readonly List<int> cand = new List<int>();
    static int[] stamp = new int[0];
    static int stampId;
    static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
    static int CellOf(float v) => Mathf.FloorToInt(v / GridCell);

    public static void Clear() { boxes.Clear(); grid.Clear(); }

    // v0.37: forget the boxes under t (the truck's model registers one where it was built, but the truck drives off)
    public static void Remove(Transform t)
    {
        for (int i = 0; i < boxes.Count; i++)
        {
            var b = boxes[i];
            if (b.t != null && b.t.IsChildOf(t)) { b.t = null; boxes[i] = b; }
        }
    }

    public static void Add(Transform t, Vector3 localCenter, float hx, float hz)
    {
        var b = new Box { t = t, c = localCenter, hx = hx, hz = hz, wc = t.TransformPoint(localCenter), reach = Mathf.Sqrt(hx * hx + hz * hz) };
        boxes.Add(b);
        int i = boxes.Count - 1;
        for (int x = CellOf(b.wc.x - b.reach); x <= CellOf(b.wc.x + b.reach); x++)
            for (int z = CellOf(b.wc.z - b.reach); z <= CellOf(b.wc.z + b.reach); z++)
            {
                if (!grid.TryGetValue(Key(x, z), out var l)) grid[Key(x, z)] = l = new List<int>(4);
                l.Add(i);
            }
    }

    // the boxes that might touch this rectangle, in the order they were added (so pushes come out exactly as before)
    static List<int> Near(float minX, float minZ, float maxX, float maxZ)
    {
        cand.Clear();
        if (stamp.Length < boxes.Count) stamp = new int[boxes.Count * 2];
        stampId++;
        int x0 = CellOf(minX), x1 = CellOf(maxX), z0 = CellOf(minZ), z1 = CellOf(maxZ);
        if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 4000) { for (int i = 0; i < boxes.Count; i++) cand.Add(i); return cand; } // huge area: just check everything
        for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                if (!grid.TryGetValue(Key(x, z), out var l)) continue;
                foreach (var i in l) if (stamp[i] != stampId) { stamp[i] = stampId; cand.Add(i); }
            }
        if (cand.Count > 1) cand.Sort();
        return cand;
    }

    public static Vector3 Resolve(Vector3 p, float r)
    {
        float m = r + 3f; // pushes move the point a little, so look slightly wider
        var near = Near(p.x - m, p.z - m, p.x + m, p.z + m);
        for (int k = 0; k < near.Count; k++)
        {
            var b = boxes[near[k]];
            float dx = p.x - b.wc.x, dz = p.z - b.wc.z, lim = b.reach + r;
            if (dx * dx + dz * dz > lim * lim) continue;
            if (b.t == null || !b.t.gameObject.activeInHierarchy) continue;
            var l = b.t.InverseTransformPoint(p) - b.c;
            float cx = Mathf.Clamp(l.x, -b.hx, b.hx), cz = Mathf.Clamp(l.z, -b.hz, b.hz);
            float ex = l.x - cx, ez = l.z - cz, d2 = ex * ex + ez * ez;
            if (d2 >= r * r) continue;
            Vector3 push;
            if (d2 > 1e-6f)
            {
                float d = Mathf.Sqrt(d2);
                push = new Vector3(ex / d * (r - d), 0, ez / d * (r - d));
            }
            else
            {
                // centre is inside the wall: pop out along the short way
                float px = b.hx - Mathf.Abs(l.x) + r, pz = b.hz - Mathf.Abs(l.z) + r;
                push = px < pz ? new Vector3((l.x >= 0 ? 1 : -1) * px, 0, 0) : new Vector3(0, 0, (l.z >= 0 ? 1 : -1) * pz);
            }
            p += b.t.TransformDirection(push);
        }
        return p;
    }

    public static int Count => boxes.Count;

    // v0.46: is anything solid within r of p? (Resolve can push one way and back again between two boxes and look "free")
    public static bool Touches(Vector3 p, float r)
    {
        var near = Near(p.x - r - 3f, p.z - r - 3f, p.x + r + 3f, p.z + r + 3f);
        for (int k = 0; k < near.Count; k++)
        {
            var b = boxes[near[k]];
            float dx = p.x - b.wc.x, dz = p.z - b.wc.z, lim = b.reach + r;
            if (dx * dx + dz * dz > lim * lim) continue;
            if (b.t == null || !b.t.gameObject.activeInHierarchy) continue;
            var l = b.t.InverseTransformPoint(p) - b.c;
            float ex = l.x - Mathf.Clamp(l.x, -b.hx, b.hx), ez = l.z - Mathf.Clamp(l.z, -b.hz, b.hz);
            if (ex * ex + ez * ez < r * r) return true;
        }
        return false;
    }

    // does the straight line from a to b (seen from above) pass through a wall?
    public static bool Blocked(Vector3 a, Vector3 b, float shrink = 0.05f)
    {
        float minX = Mathf.Min(a.x, b.x), maxX = Mathf.Max(a.x, b.x), minZ = Mathf.Min(a.z, b.z), maxZ = Mathf.Max(a.z, b.z);
        var near = Near(minX, minZ, maxX, maxZ);
        for (int k = 0; k < near.Count; k++)
        {
            var bx = boxes[near[k]];
            if (bx.wc.x + bx.reach < minX || bx.wc.x - bx.reach > maxX || bx.wc.z + bx.reach < minZ || bx.wc.z - bx.reach > maxZ) continue;
            if (bx.t == null || !bx.t.gameObject.activeInHierarchy) continue;
            Vector3 la = bx.t.InverseTransformPoint(a) - bx.c, lb = bx.t.InverseTransformPoint(b) - bx.c;
            if (SegHitsBox(la.x, la.z, lb.x, lb.z, bx.hx - shrink, bx.hz - shrink)) return true;
        }
        return false;
    }

    static bool SegHitsBox(float ax, float az, float bx, float bz, float hx, float hz)
    {
        if (hx <= 0 || hz <= 0) return false;
        // something standing partly inside a box (a big boss against a wall) isn't hidden by that box
        if ((Mathf.Abs(ax) < hx && Mathf.Abs(az) < hz) || (Mathf.Abs(bx) < hx && Mathf.Abs(bz) < hz)) return false;
        float t0 = 0f, t1 = 1f, dx = bx - ax, dz = bz - az;
        if (!Clip(-dx, ax + hx, ref t0, ref t1) || !Clip(dx, hx - ax, ref t0, ref t1)) return false;
        if (!Clip(-dz, az + hz, ref t0, ref t1) || !Clip(dz, hz - az, ref t0, ref t1)) return false;
        return true;
    }

    static bool Clip(float p, float q, ref float t0, ref float t1)
    {
        if (Mathf.Abs(p) < 1e-7f) return q >= 0;
        float r = q / p;
        if (p < 0) { if (r > t1) return false; if (r > t0) t0 = r; }
        else { if (r < t0) return false; if (r < t1) t1 = r; }
        return true;
    }
}

// a kid's diary, one page in each house on Maple Street
public static class Diary
{
    public static readonly string[] Titles =
    {
        "Ellie's diary - page 1", "Ellie's diary - page 2", "Ellie's diary - page 3",
        "Ellie's diary - page 4", "Ellie's diary - page 5", "Ellie's diary - last page",
    };

    public static readonly string[] Pages =
    {
        "Day 1.\nA shooting star fell behind the hills last night! Dad says it landed near the city.\nThe whole street came out on the lawn to watch it glow purple. Mr. Patel brought lemonade.",
        "Day 4.\nMr. Patel found a purple rock in his garden. It hums if you put your ear close to it.\nHe put it on his windowsill. Mom told me not to touch it. I didn't.\n(Okay, once.)",
        "Day 9.\nThe rock in the Patels' window is way bigger now.\nLittle ones are growing in the cracks of the sidewalk too.\nBiscuit won't walk past them. He just growls at nothing.",
        "Day 13.\nThe power went out. The radio says stay inside and keep the windows shut.\nAt night the hills glow, and the wolves sound different.\nDad boarded up the windows today. I helped.",
        "Day 15.\nMr. Patel's eyes looked purple this morning. He didn't answer when Mom called him.\nWe're leaving tomorrow with the Hendersons. Dad says north, where it's cold.\nHe says the crystal doesn't like the cold.",
        "If you're reading this, you're in our house. It's okay. Take what you need.\nIf you see a scruffy brown dog called Biscuit, please look after him. He ran off when the wolves came.\nHe's a really good dog.\n- Ellie",
    };
}
