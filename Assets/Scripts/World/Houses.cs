using UnityEngine;

// builds a walk-in building. walls are split in two: the low part always shows, the upper part and the roof
// fade when you step inside, so you can see the room from the top-down camera.
// local layout: front wall (with the door) faces -z, the room is centred on the origin.
public class Shell
{
    const PrimitiveType Cube = PrimitiveType.Cube, Cyl = PrimitiveType.Cylinder, Sphere = PrimitiveType.Sphere;
    public const float DoorH = 2.15f;

    public Transform root, low, up, roof, room, yard;
    public float W, D, H, T = 0.22f, split = 0.9f, mx = 1f;
    public Color wall, trim, baseC, accent;
    public WalkIn walk;
    public Fader fader;
    public Vector3 chimneyTop = Vector3.zero;

    public Shell(Transform parent, string name, Vector3 pos, float rot, float w, float d, float h, Color wall, Color trim, Color baseC)
    {
        W = w; D = d; H = h;
        this.wall = wall; this.trim = trim; this.baseC = baseC; accent = trim;
        root = Art.Node(name, parent, pos);
        root.localEulerAngles = new Vector3(0, rot, 0);
        low = Art.Node("low", root, Vector3.zero);
        up = Art.Node("up", root, Vector3.zero);
        roof = Art.Node("roof", root, Vector3.zero);
        room = Art.Node("room", root, Vector3.zero);
        yard = Art.Node("yard", root, Vector3.zero);
        walk = root.gameObject.AddComponent<WalkIn>();
        walk.shell = this;
        walk.halfX = IX;
        walk.halfZ = IZ;
    }

    public float IX => W / 2 - T;
    public float IZ => D / 2 - T;
    public float FrontZ => -D / 2 + T / 2;
    public float BackZ => D / 2 - T / 2;
    public float LeftX => -W / 2 + T / 2;
    public float RightX => W / 2 - T / 2;

    public static Color Dk(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

    // furniture node in the room. x is mirrored for the flipped floor plan
    public Transform F(string name, float x, float z, float rot)
    {
        var t = Art.Node(name, room, new Vector3(x * mx, 0, z));
        t.localEulerAngles = new Vector3(0, mx > 0 ? rot : -rot, 0);
        return t;
    }

    public void Floor(Color c, Color lines, float spacing = 0.5f, bool grid = false)
    {
        Art.P(Cube, low, new Vector3(0, 0.02f, 0), new Vector3(W - 0.05f, 0.04f, D - 0.05f), c);
        if (spacing <= 0) return;
        for (float z = -IZ + spacing; z < IZ - 0.05f; z += spacing)
            Art.P(Cube, low, new Vector3(0, 0.042f, z), new Vector3(W - 2 * T, 0.004f, 0.03f), lines);
        if (grid)
            for (float x = -IX + spacing; x < IX - 0.05f; x += spacing)
                Art.P(Cube, low, new Vector3(x, 0.042f, 0), new Vector3(0.03f, 0.004f, D - 2 * T), lines);
    }

    public void Solid(Vector3 c, Vector3 size)
    {
        var n = Art.Node("col", root, c);
        n.gameObject.AddComponent<BoxCollider>().size = size;
        Obstacles.Add(root, c, size.x / 2, size.z / 2);
    }

    static Vector3 Sz(bool alongX, float len, float h, float th) => alongX ? new Vector3(len, h, th) : new Vector3(th, h, len);

    // one straight wall piece between two floor points (axis aligned)
    public void Seg(float x0, float z0, float x1, float z1, float t = -1f)
    {
        if (t < 0) t = T;
        bool ax = Mathf.Abs(x1 - x0) >= Mathf.Abs(z1 - z0);
        float len = ax ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
        if (len < 0.04f) return;
        var c = new Vector3((x0 + x1) / 2, 0, (z0 + z1) / 2);
        Art.P(Cube, low, c + Vector3.up * (split / 2), Sz(ax, len, split, t), wall);
        Art.P(Cube, low, c + Vector3.up * 0.11f, Sz(ax, len + 0.01f, 0.22f, t + 0.05f), baseC);
        Art.P(Cube, up, c + Vector3.up * ((split + H) / 2), Sz(ax, len, H - split, t), wall);
        Art.P(Cube, up, c + Vector3.up * (H - 0.07f), Sz(ax, len + 0.02f, 0.14f, t + 0.06f), trim);
        Solid(c + Vector3.up * (H / 2), Sz(ax, len, H, t));
    }

    // doorway: lintel above + a frame
    void Opening(float x0, float z0, float x1, float z1, float t)
    {
        bool ax = Mathf.Abs(x1 - x0) >= Mathf.Abs(z1 - z0);
        float len = ax ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
        var c = new Vector3((x0 + x1) / 2, 0, (z0 + z1) / 2);
        float lh = H - DoorH;
        if (lh > 0.02f)
        {
            Art.P(Cube, up, c + Vector3.up * (DoorH + lh / 2), Sz(ax, len, lh, t), wall);
            Art.P(Cube, up, c + Vector3.up * (H - 0.07f), Sz(ax, len + 0.02f, 0.14f, t + 0.06f), trim);
        }
        Art.P(Cube, up, new Vector3(x0, DoorH / 2, z0), Sz(ax, 0.08f, DoorH, t + 0.06f), trim);
        Art.P(Cube, up, new Vector3(x1, DoorH / 2, z1), Sz(ax, 0.08f, DoorH, t + 0.06f), trim);
        Art.P(Cube, up, c + Vector3.up * DoorH, Sz(ax, len + 0.16f, 0.08f, t + 0.06f), trim);
    }

    // a wall along x at depth z, with doorways given as (from, to) pairs in increasing order
    public void WallX(float z, float x0, float x1, float t, params float[] gaps)
    {
        float a = x0;
        for (int i = 0; i + 1 < gaps.Length; i += 2) { Seg(a, z, gaps[i], z, t); Opening(gaps[i], z, gaps[i + 1], z, t); a = gaps[i + 1]; }
        Seg(a, z, x1, z, t);
    }

    public void WallZ(float x, float z0, float z1, float t, params float[] gaps)
    {
        float a = z0;
        for (int i = 0; i + 1 < gaps.Length; i += 2) { Seg(x, a, x, gaps[i], t); Opening(x, gaps[i], x, gaps[i + 1], t); a = gaps[i + 1]; }
        Seg(x, a, x, z1, t);
    }

    // the four outside walls, door on the front
    public void Outer(float doorX, float doorW)
    {
        float hx = W / 2, hz = D / 2;
        WallX(FrontZ, -hx, hx, T, doorX - doorW / 2, doorX + doorW / 2);
        WallX(BackZ, -hx, hx, T);
        WallZ(LeftX, -hz + T, hz - T, T);
        WallZ(RightX, -hz + T, hz - T, T);
    }

    // front door, left swung open
    public void Door(float doorX, float doorW, Color c, float swing = 75f)
    {
        var hinge = Art.Node("door", up, new Vector3(doorX - doorW / 2 + 0.06f, 0, -D / 2 - 0.02f));
        hinge.localEulerAngles = new Vector3(0, swing, 0);
        Art.P(Cube, hinge, new Vector3(doorW / 2 - 0.06f, DoorH / 2 - 0.02f, -0.03f), new Vector3(doorW - 0.12f, DoorH - 0.06f, 0.06f), c);
        Art.P(Cube, hinge, new Vector3(doorW / 2 - 0.06f, 1.55f, -0.065f), new Vector3(doorW * 0.5f, 0.5f, 0.01f), Dk(c, 0.8f));
        Art.P(Sphere, hinge, new Vector3(doorW - 0.22f, 1.0f, -0.09f), Vector3.one * 0.08f, Houses.Brass);
    }

    // style: 0 clean, 1 shutters, 2 broken (dark glass), 3 boarded up
    public void Window(float x, float z, bool alongX, float outward, int style, float w = 1.0f)
    {
        var c = new Vector3(x, 1.55f, z);
        const float h = 0.8f;
        Vector3 Al(float d) => alongX ? new Vector3(d, 0, 0) : new Vector3(0, 0, d);
        Vector3 N(float d) => alongX ? new Vector3(0, 0, d * outward) : new Vector3(d * outward, 0, 0);
        Art.P(Cube, up, c, Sz(alongX, w, h, T + 0.03f), style == 2 ? Art.Hex("#1E2A33") : Models.Glass);
        Art.P(Cube, up, c + N(T / 2 + 0.02f) + Al(-w * 0.18f) + Vector3.up * 0.12f, Sz(alongX, w * 0.22f, h * 0.5f, 0.01f), new Color(0.75f, 0.85f, 0.95f)); // glint
        Art.P(Cube, up, c + Vector3.up * (h / 2 + 0.04f), Sz(alongX, w + 0.16f, 0.08f, T + 0.08f), trim);
        Art.P(Cube, up, c - Vector3.up * (h / 2 + 0.04f), Sz(alongX, w + 0.26f, 0.08f, T + 0.18f), trim);
        Art.P(Cube, up, c + Al(-(w / 2 + 0.04f)), Sz(alongX, 0.08f, h, T + 0.08f), trim);
        Art.P(Cube, up, c + Al(w / 2 + 0.04f), Sz(alongX, 0.08f, h, T + 0.08f), trim);
        if (style != 3)
        {
            Art.P(Cube, up, c, Sz(alongX, 0.05f, h, T + 0.05f), trim);
            Art.P(Cube, up, c, Sz(alongX, w, 0.05f, T + 0.05f), trim);
        }
        if (style == 1)
            for (int s = -1; s <= 1; s += 2)
                Art.P(Cube, up, c + Al(s * (w / 2 + 0.3f)) + N(T / 2 + 0.03f), Sz(alongX, 0.42f, h + 0.06f, 0.04f), accent);
        if (style == 3)
            for (int s = -1; s <= 1; s += 2)
                Art.P(Cube, up, c + N(T / 2 + 0.05f + s * 0.01f), Sz(alongX, w + 0.3f, 0.14f, 0.04f),
                    alongX ? new Vector3(0, 0, s * 17f) : new Vector3(s * 17f, 0, 0), Houses.Plank);
    }

    // flower box under a window
    public void FlowerBox(float x, float z, bool alongX, float outward, float w = 1.0f)
    {
        Vector3 Al(float d) => alongX ? new Vector3(d, 0, 0) : new Vector3(0, 0, d);
        Vector3 N(float d) => alongX ? new Vector3(0, 0, d * outward) : new Vector3(d * outward, 0, 0);
        var c = new Vector3(x, 1.0f, z) + N(T / 2 + 0.14f);
        Art.P(Cube, up, c, Sz(alongX, w + 0.1f, 0.2f, 0.24f), accent);
        Art.P(Cube, up, c + Vector3.up * 0.1f, Sz(alongX, w, 0.03f, 0.2f), Art.Hex("#5A4030"));
        Color[] f = { Art.Hex("#FF6F91"), Art.Hex("#FFD166"), Color.white, Art.Hex("#B39DFF") };
        int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.22f));
        for (int i = 0; i < n; i++)
        {
            var p = c + Al(-w / 2 + 0.1f + i * (w - 0.2f) / (n - 1)) + Vector3.up * 0.18f;
            Art.P(Sphere, up, p, new Vector3(0.16f, 0.12f, 0.16f), Models.Leaf);
            Art.P(Sphere, up, p + Vector3.up * 0.07f, Vector3.one * 0.1f, f[(i + (int)(x * 3)) & 3]);
        }
    }

    // pitched roof, ridge along x. gable ends are filled with wall colour.
    public void Gable(Color rc, float pitch = 34f, float ov = 0.45f, bool chimney = true, bool moss = false)
    {
        float tn = Mathf.Tan(pitch * Mathf.Deg2Rad), cs = Mathf.Cos(pitch * Mathf.Deg2Rad);
        float hd = D / 2 + ov, len = W + ov * 2, slope = hd / cs, ridge = H + D / 2 * tn;
        for (int s = -1; s <= 1; s += 2)
        {
            var side = Art.Node("slope", roof, new Vector3(0, H + (D / 2 - hd / 2) * tn + 0.08f / cs, s * hd / 2));
            side.localEulerAngles = new Vector3(s * pitch, 0, 0);
            Art.P(Cube, side, Vector3.zero, new Vector3(len, 0.16f, slope + 0.06f), rc);
            for (float k = -slope / 2 + 0.42f; k < slope / 2 - 0.15f; k += 0.42f)
                Art.P(Cube, side, new Vector3(0, 0.083f, k), new Vector3(len, 0.012f, 0.06f), Dk(rc, 0.82f));
            Art.P(Cube, side, new Vector3(0, -0.03f, s * (slope / 2 + 0.03f)), new Vector3(len + 0.02f, 0.22f, 0.08f), trim);
            if (moss)
                for (int i = 0; i < 3; i++)
                    Art.P(Cube, side, new Vector3((i - 1) * len * 0.3f + s * 0.4f, 0.09f, (i % 2 == 0 ? 0.2f : -0.35f) * slope), new Vector3(0.9f - i * 0.15f, 0.03f, 0.6f), Art.Hex("#6F8F3A"));
        }
        // gable triangles: a diamond squashed by the parent's scale, hidden inside the end walls below the roof line
        float s2 = D / 2 * 1.41421356f;
        for (int e = -1; e <= 1; e += 2)
        {
            var gf = Art.Node("gable", roof, new Vector3(e * (W / 2 - T / 2), H - 0.001f, 0));
            gf.localScale = new Vector3(1, tn, 1);
            Art.P(Cube, gf, Vector3.zero, new Vector3(T - 0.02f, s2, s2), new Vector3(45, 0, 0), wall);
            Art.P(Cube, roof, new Vector3(e * (W / 2 + 0.02f), H + D / 2 * tn * 0.45f, 0), new Vector3(0.05f, 0.35f, 0.35f), trim); // little vent
        }
        Art.P(Cube, roof, new Vector3(0, ridge + 0.12f, 0), new Vector3(len + 0.04f, 0.12f, 0.34f), Dk(rc, 0.7f));
        if (chimney)
        {
            float cz = D * 0.2f, cx = W * 0.28f * mx, y0 = H + (D / 2 - cz) * tn - 0.4f, top = ridge + 0.55f;
            Art.P(Cube, roof, new Vector3(cx, (y0 + top) / 2, cz), new Vector3(0.6f, top - y0, 0.6f), Houses.Brick);
            Art.P(Cube, roof, new Vector3(cx, top + 0.06f, cz), new Vector3(0.75f, 0.12f, 0.75f), Dk(Houses.Brick, 0.7f));
            chimneyTop = new Vector3(cx, top + 0.15f, cz);
        }
    }

    public void Flat(Color rc, Color edge, float ov = 0.15f)
    {
        Art.P(Cube, roof, new Vector3(0, H + 0.08f, 0), new Vector3(W + ov * 2, 0.16f, D + ov * 2), rc);
        float hx = W / 2 + ov, hz = D / 2 + ov;
        Art.P(Cube, roof, new Vector3(0, H + 0.3f, -hz), new Vector3(W + ov * 2, 0.36f, 0.16f), edge);
        Art.P(Cube, roof, new Vector3(0, H + 0.3f, hz), new Vector3(W + ov * 2, 0.36f, 0.16f), edge);
        Art.P(Cube, roof, new Vector3(-hx, H + 0.3f, 0), new Vector3(0.16f, 0.36f, D + ov * 2), edge);
        Art.P(Cube, roof, new Vector3(hx, H + 0.3f, 0), new Vector3(0.16f, 0.36f, D + ov * 2), edge);
    }

    // step, doormat, little roof over the door
    public void Porch(float doorX, Color roofC)
    {
        float z = -D / 2;
        Art.P(Cube, yard, new Vector3(doorX, 0.07f, z - 0.55f), new Vector3(1.9f, 0.14f, 1.1f), Art.Hex("#B8B5AE"));
        Art.P(Cube, yard, new Vector3(doorX, 0.15f, z - 0.3f), new Vector3(0.9f, 0.02f, 0.45f), Art.Hex("#8A4B3A"));
        var r = Art.Node("porchRoof", roof, new Vector3(doorX, DoorH + 0.5f, z - 0.55f));
        r.localEulerAngles = new Vector3(-18, 0, 0);
        Art.P(Cube, r, Vector3.zero, new Vector3(2.1f, 0.1f, 1.3f), rc(roofC));
        for (int s = -1; s <= 1; s += 2)
            Art.P(Cube, yard, new Vector3(doorX + s * 0.85f, (DoorH + 0.3f) / 2, z - 1.05f), new Vector3(0.1f, DoorH + 0.3f, 0.1f), trim);
        Art.P(Cube, up, new Vector3(doorX + 0.75f, 1.9f, z - 0.06f), new Vector3(0.14f, 0.22f, 0.1f), Art.Hex("#FFE7A0"), false, 0.6f);
    }

    static Color rc(Color c) => Dk(c, 0.95f);

    // vines creeping up an outside wall
    public void Vines(float x, float z, bool alongX, float outward, int n)
    {
        for (int i = 0; i < n; i++)
        {
            float off = (i - n / 2f) * 0.35f, h = 1.2f + (i * 37 % 10) * 0.12f;
            var p = alongX ? new Vector3(x + off, h / 2, z + outward * (T / 2 + 0.03f)) : new Vector3(x + outward * (T / 2 + 0.03f), h / 2, z + off);
            Art.P(Cube, up, p, alongX ? new Vector3(0.08f, h, 0.04f) : new Vector3(0.04f, h, 0.08f), alongX ? new Vector3(0, 0, (i % 3 - 1) * 8) : new Vector3((i % 3 - 1) * 8, 0, 0), Models.Vine);
            Art.P(Sphere, up, p + Vector3.up * h / 2, Vector3.one * 0.28f, Models.Leaf);
        }
    }

    public Light Lamp(Color c, float intensity = 1.4f)
    {
        var l = Art.PointLight(root, new Vector3(0, H - 0.4f, 0), c, Mathf.Max(W, D) * 0.95f, intensity);
        l.enabled = false;
        walk.lamp = l;
        return l;
    }

    public Searchable Spot(Transform furniture, Vector3 localFront, string id, string label, LootKind kind)
    {
        var n = Art.Node("search", furniture, localFront);
        var s = n.gameObject.AddComponent<Searchable>();
        s.id = id; s.label = label; s.kind = kind; s.house = walk; s.range = 1.45f;
        walk.spots.Add(s);
        return s;
    }

    public WalkIn Finish(string id, string title)
    {
        walk.id = id;
        walk.title = title;
        fader = root.gameObject.AddComponent<Fader>();
        fader.Add(up);
        fader.Add(roof);
        walk.fader = fader;
        // tiny things (books, cans, papers) don't need shadows: halves their cost on phones
        foreach (var r in room.GetComponentsInChildren<Renderer>(true))
        {
            var sc = r.transform.lossyScale;
            if (Mathf.Max(sc.x, Mathf.Max(sc.y, sc.z)) < 0.35f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return walk;
    }
}

// the buildings themselves + all the furniture
public static class Houses
{
    const PrimitiveType Cube = PrimitiveType.Cube, Cyl = PrimitiveType.Cylinder, Sphere = PrimitiveType.Sphere;
    public static readonly Color Brass = Art.Hex("#C9A13A"), Brick = Art.Hex("#9B4B3A"), Plank = Art.Hex("#9C7A52"),
        Cream = Art.Hex("#F2E8D5"), Metal = Art.Hex("#9AA3AD"), DarkMetal = Art.Hex("#4A4F55"), White = Art.Hex("#EDEDE8"),
        LightWood = Art.Hex("#C8955D"), Paper = Art.Hex("#F3EBD2");

    static Color Dk(Color c, float k) => Shell.Dk(c, k);

    // ---------------------------------------------------------------- Maple Street houses
    static readonly Color[] Shutters = { Art.Hex("#4F6D7A"), Art.Hex("#7A4F4F"), Art.Hex("#4F7A55"), Art.Hex("#3D3D5C") };
    static readonly Color[] Blankets = { Art.Hex("#E87A5D"), Art.Hex("#5D9CE8"), Art.Hex("#8FC46A"), Art.Hex("#C77DDB"), Art.Hex("#F2C14E") };
    static readonly Color[] Sofas = { Art.Hex("#7C8B9E"), Art.Hex("#A0645A"), Art.Hex("#6E8F6A"), Art.Hex("#B59560") };

    public static WalkIn SuburbHouse(Transform parent, Vector3 pos, float rot, int variant, int index, Color wallC, Color roofC)
    {
        var s = new Shell(parent, "House", pos, rot, 8f, 6.4f, 2.8f, wallC, Art.Hex("#F4EFE6"), Art.Hex("#7A7268"));
        s.mx = variant % 2 == 0 ? 1f : -1f;
        s.accent = Shutters[index % Shutters.Length];
        float mx = s.mx, doorX = 1.5f * mx, doorW = 1.1f;
        string id = "maple" + index;

        s.Floor(Art.Hex("#A87B50"), Art.Hex("#8E6640"));
        s.Outer(doorX, doorW);
        s.WallZ(-0.8f * mx, -s.IZ, s.IZ, 0.14f, 0f, 1.1f); // bedroom | living room, doorway at the middle
        s.Door(doorX, doorW, new[] { Art.Hex("#B5533C"), Art.Hex("#3E6E8E"), Art.Hex("#5E8E4E"), Art.Hex("#E0B040") }[index % 4]);
        int w = variant + index;
        s.Window(-2.4f * mx, s.FrontZ, true, -1, Style(w));
        s.Window(3.1f * mx, s.FrontZ, true, -1, Style(w + 1), 0.75f);
        s.Window(1.4f * mx, s.BackZ, true, 1, Style(w + 2));
        s.Window(-2.5f * mx, s.BackZ, true, 1, Style(w + 3));
        s.Window(s.LeftX, 0.4f, false, -1, Style(w + 1));
        s.Window(s.RightX, 0.4f, false, 1, Style(w + 2));
        if (Style(w) <= 1) s.FlowerBox(-2.4f * mx, s.FrontZ, true, -1);
        if (Style(w + 1) <= 1) s.FlowerBox(3.1f * mx, s.FrontZ, true, -1, 0.75f);
        s.Gable(roofC, 34f, 0.45f, true, variant >= 2);
        s.Porch(doorX, roofC);
        s.Vines(s.LeftX, -1.8f, false, -1, 3 + index % 3);

        // bedroom
        var bed = s.F("bed", -2.55f, 1.86f, 0);
        Bed(bed, Blankets[index % Blankets.Length]);
        var ns = s.F("nightstand", -1.38f, 2.72f, 0);
        var drawer = Nightstand(ns);
        var nsSpot = s.Spot(ns, new Vector3(0, 0.6f, -0.75f), id + "_night", "Nightstand", LootKind.Nightstand);
        nsSpot.AddMover(drawer, Vector3.zero, new Vector3(0, 0, -0.28f));
        if (index < Diary.Pages.Length) nsSpot.page = index;
        var wd = s.F("wardrobe", -3.46f, -1.5f, -90);
        Wardrobe(wd, Dk(Art.Hex("#A9713D"), 0.85f + index % 3 * 0.08f), out var dl, out var dr);
        var wdSpot = s.Spot(wd, new Vector3(0, 0.9f, -0.9f), id + "_wardrobe", "Wardrobe", LootKind.Wardrobe);
        wdSpot.AddMover(dl, new Vector3(0, 105, 0), Vector3.zero);
        wdSpot.AddMover(dr, new Vector3(0, -105, 0), Vector3.zero);
        Rug(s.F("rug", -2.35f, -0.25f, 0), 1.7f, 1.2f, Blankets[(index + 2) % Blankets.Length], Cream);
        Plant(s.F("plant", -1.2f, -2.62f, 0));
        if (index % 3 == 1) Toy(s.F("toy", -2.0f, 0.2f, 30), index);

        // kitchen corner
        var counter = s.F("counter", 1.25f, 2.66f, 0);
        var cabDoor = Counter(counter, 2.2f);
        var cSpot = s.Spot(counter, new Vector3(-0.55f, 0.6f, -0.85f), id + "_cabinet", "Kitchen cabinet", LootKind.Cabinet);
        cSpot.AddMover(cabDoor, new Vector3(0, 100, 0), Vector3.zero);
        var fr = s.F("fridge", 3.28f, 2.6f, 0);
        var frDoor = Fridge(fr);
        s.Spot(fr, new Vector3(0, 0.9f, -0.85f), id + "_fridge", "Fridge", LootKind.Fridge).AddMover(frDoor, new Vector3(0, -110, 0), Vector3.zero);
        Table(s.F("table", 1.5f, 0.9f, 0), index % 2 == 1);

        // living room
        Couch(s.F("couch", 3.36f, -1.25f, 90), Sofas[index % Sofas.Length]);
        CoffeeTable(s.F("coffee", 2.35f, -1.25f, 90));
        TV(s.F("tv", -0.5f, -1.15f, -90));
        Rug(s.F("rug2", 2.0f, -1.2f, 90), 2.2f, 1.6f, Sofas[(index + 1) % Sofas.Length], Dk(Cream, 0.9f));
        FloorLamp(s.F("lamp", 3.5f, -2.72f, 0));
        if (variant >= 2)
        {
            var desk = s.F("desk", -0.1f, -2.62f, 180);
            var dd = Desk(desk);
            s.Spot(desk, new Vector3(0, 0.6f, -0.8f), id + "_desk", "Desk", LootKind.Desk).AddMover(dd, Vector3.zero, new Vector3(0, 0, -0.3f));
        }
        else
        {
            var bs = s.F("books", -0.1f, -2.8f, 180);
            var book = Bookshelf(bs, index);
            s.Spot(bs, new Vector3(0, 0.6f, -0.7f), id + "_books", "Bookshelf", LootKind.Bookshelf).AddMover(book, new Vector3(0, 0, 75), new Vector3(0.1f, -0.05f, 0));
        }
        Debris(s.room, index, s.IX, s.IZ);
        s.Lamp(Art.Hex("#FFD9A0"));

        // front yard
        var yard = s.yard;
        Mailbox(yard, new Vector3(doorX + 2.4f * mx, 0, -s.D / 2 - 2.6f), index);
        for (int i = 0; i < 3; i++)
            Art.P(Cube, yard, new Vector3(doorX + (i % 2) * 0.15f, 0.02f, -s.D / 2 - 1.5f - i * 0.75f), new Vector3(0.6f, 0.04f, 0.45f), new Vector3(0, i * 12, 0), Art.Hex("#A8A49A"));
        Bush(yard, new Vector3(-3.6f * mx, 0, -s.D / 2 - 0.5f), 1.1f);
        Bush(yard, new Vector3(3.9f, 0, 2.8f), 0.9f);
        Bush(yard, new Vector3(-3.9f, 0, 2.6f), 0.8f);
        switch (index % 4)
        {
            case 0: Doghouse(yard, new Vector3(4.6f * mx, 0, 1.2f), mx > 0 ? -90 : 90); break;
            case 1: TrashCans(yard, new Vector3(4.5f * mx, 0, -1.6f)); break;
            case 2: Swing(yard, new Vector3(-4.9f * mx, 0, 0.5f)); break;
            case 3: Bike(yard, new Vector3(-0.2f * mx, 0, -s.D / 2 - 1.2f), 70); break;
        }
        return s.Finish(id, $"{12 + index * 2} Maple Street");
    }

    static int Style(int i) => new[] { 1, 0, 3, 1, 2, 0, 1 }[((i % 7) + 7) % 7];

    // ---------------------------------------------------------------- log cabins in the forest
    public static WalkIn LogCabin(Transform parent, Vector3 pos, float rot, string id, string title, bool ranger)
    {
        var logC = Art.Hex("#8B6B4A");
        var s = new Shell(parent, title, pos, rot, 5.6f, 4.6f, 2.5f, logC, Art.Hex("#5C3A1E"), Art.Hex("#6E6A62"));
        s.accent = Art.Hex("#3E5A3A");
        float doorX = 0f, doorW = 1.0f; // v0.27: centered, so it lines up with the cabin model's door
        s.Floor(Art.Hex("#7A5634"), Art.Hex("#5C3F24"), 0.45f);
        s.Outer(doorX, doorW);
        Logs(s, doorX, doorW);
        s.Door(doorX, doorW, Art.Hex("#5C3A1E"), 60);
        s.Window(s.LeftX, 0.3f, false, -1, 1, 0.8f);
        s.Window(s.RightX, -0.2f, false, 1, ranger ? 1 : 3, 0.8f);
        s.Window(-1.2f, s.BackZ, true, 1, 1, 0.8f);
        s.Gable(Art.Hex("#4A3A2A"), 38f, 0.4f, false, true);
        // stove + pipe through the roof
        var st = s.F("stove", 2.05f, 1.45f, 0);
        Stove(st);
        Art.P(Cyl, s.roof, new Vector3(2.05f, s.H + 0.7f, 1.55f), new Vector3(0.18f, 1.0f, 0.18f), DarkMetal);
        Art.P(Cyl, s.up, new Vector3(2.05f, (0.9f + s.H) / 2 + 0.25f, 1.55f), new Vector3(0.16f, (s.H - 0.9f) / 2 + 0.05f, 0.16f), DarkMetal);

        var bed = s.F("bed", -1.75f, 0.96f, 0);
        Bed(bed, Art.Hex("#A33B3B"), 1.1f);
        var fl = s.F("footlocker", -1.75f, -0.4f, 0);
        var lid = Toolbox(fl, Art.Hex("#5A4A3A"), 1.0f);
        var locker = s.Spot(fl, new Vector3(0, 0.5f, -0.65f), id + "_locker", "Footlocker", LootKind.Wardrobe);
        locker.AddMover(lid, new Vector3(-100, 0, 0), Vector3.zero);
        if (!ranger) locker.bonus = Item.AxeHead;
        var tb = s.F("toolbox", 2.25f, -0.6f, 90);
        var tl = Toolbox(tb, Art.Hex("#B5332E"), 0.7f);
        var tools = s.Spot(tb, new Vector3(0, 0.5f, -0.65f), id + "_tools", "Toolbox", LootKind.Toolbox);
        tools.AddMover(tl, new Vector3(-100, 0, 0), Vector3.zero);
        tools.bonus = ranger ? Item.Nails : Item.YewStave;
        var sh = s.F("shelf", -2.45f, -1.2f, -90);
        var jar = JarShelf(sh);
        s.Spot(sh, new Vector3(0, 0.7f, -0.7f), id + "_shelf", "Pantry shelf", LootKind.Cabinet).AddMover(jar, new Vector3(0, 0, 80), new Vector3(0, -0.1f, -0.1f));
        Table(s.F("table", 0.4f, 0.2f, 0), false, 0.9f);
        Rug(s.F("rug", 0.3f, 0.3f, 0), 1.8f, 1.3f, Art.Hex("#8E4B3A"), Art.Hex("#D9B27C"));
        // trophies above the door, a rifle rack (empty)
        Art.P(Cube, s.up, new Vector3(-1.2f, 1.9f, s.FrontZ + 0.14f), new Vector3(0.9f, 0.08f, 0.06f), Models.DarkWood);
        for (int i = 0; i < 3; i++) Art.P(Cube, s.up, new Vector3(-1.5f + i * 0.3f, 1.75f, s.FrontZ + 0.16f), new Vector3(0.05f, 0.35f, 0.04f), Art.Hex("#3D3D3D"));
        Art.P(Cube, s.up, new Vector3(doorX, s.H - 0.25f, -s.D / 2 - 0.05f), new Vector3(0.3f, 0.2f, 0.1f), Art.Hex("#E8DCC0"));
        Art.P(Cube, s.up, new Vector3(doorX - 0.25f, s.H - 0.1f, -s.D / 2 - 0.05f), new Vector3(0.05f, 0.3f, 0.05f), new Vector3(0, 0, 30), Art.Hex("#E8DCC0"));
        Art.P(Cube, s.up, new Vector3(doorX + 0.25f, s.H - 0.1f, -s.D / 2 - 0.05f), new Vector3(0.05f, 0.3f, 0.05f), new Vector3(0, 0, -30), Art.Hex("#E8DCC0"));
        s.Lamp(Art.Hex("#FFC27A"), 1.2f);
        // yard: wood pile + chopping block
        Models.WoodPile(s.yard, new Vector3(-s.W / 2 - 0.6f, 0, -0.4f), 90);
        Models.Stump(s.yard, new Vector3(-1.8f, 0, -s.D / 2 - 1.3f));
        Art.P(Cube, s.yard, new Vector3(-1.75f, 0.12f, -s.D / 2 - 0.2f), new Vector3(1.1f, 0.24f, 0.6f), Art.Hex("#7A6A5A"));
        var walk = s.Finish(id, title);
        NewArt.Outside(walk, s, null, (ranger ? "RangerCabin" : "HunterCabin", null));
        return walk;
    }

    static void Logs(Shell s, float doorX, float doorW)
    {
        float hx = s.W / 2 + 0.01f, hz = s.D / 2 + 0.01f;
        var c = Dk(s.wall, 0.72f);
        for (float y = 0.38f; y < s.H - 0.15f; y += 0.33f)
        {
            bool aboveDoor = y > Shell.DoorH;
            if (aboveDoor) Art.P(Cube, s.up, new Vector3(0, y, -hz), new Vector3(s.W, 0.05f, 0.04f), c);
            else
            {
                float a = -s.W / 2, b = doorX - doorW / 2, e = doorX + doorW / 2;
                Art.P(Cube, s.up, new Vector3((a + b) / 2, y, -hz), new Vector3(b - a, 0.05f, 0.04f), c);
                Art.P(Cube, s.up, new Vector3((e + s.W / 2) / 2, y, -hz), new Vector3(s.W / 2 - e, 0.05f, 0.04f), c);
            }
            Art.P(Cube, s.up, new Vector3(0, y, hz), new Vector3(s.W, 0.05f, 0.04f), c);
            Art.P(Cube, s.up, new Vector3(-hx, y, 0), new Vector3(0.04f, 0.05f, s.D), c);
            Art.P(Cube, s.up, new Vector3(hx, y, 0), new Vector3(0.04f, 0.05f, s.D), c);
        }
        // log ends sticking out at the corners
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                for (float y = 0.2f; y < s.H; y += 0.33f)
                    Art.P(Cyl, s.up, new Vector3(x * (s.W / 2 + 0.08f), y, z * (s.D / 2 + 0.08f)), new Vector3(0.24f, 0.18f, 0.24f), new Vector3(90, 0, 0), Dk(s.wall, 1.12f));
    }

    // ---------------------------------------------------------------- city corner store / pharmacy
    public static WalkIn Shop(Transform parent, Vector3 pos, float rot, string id, bool pharmacy)
    {
        var wallC = pharmacy ? Art.Hex("#DCE6E0") : Art.Hex("#B0574A");
        var s = new Shell(parent, pharmacy ? "Pharmacy" : "Store", pos, rot, 8.4f, 6.4f, 3.2f, wallC, pharmacy ? Art.Hex("#3E8E5E") : Art.Hex("#E8E0D0"), Art.Hex("#5E5A55"));
        float doorW = 1.6f;
        s.Floor(Art.Hex("#D8D6CE"), Art.Hex("#B5B2A8"), 0.6f, true);
        s.Outer(0, doorW);
        // big shop windows on the front
        s.Window(-2.6f, s.FrontZ, true, -1, pharmacy ? 0 : 2, 2.4f);
        s.Window(2.6f, s.FrontZ, true, -1, 0, 2.4f);
        s.Window(s.LeftX, 1.2f, false, -1, 3, 1.0f);
        s.Flat(Art.Hex("#6B6B6B"), Shell.Dk(wallC, 0.8f));
        // glass doors standing open
        for (int i = -1; i <= 1; i += 2)
        {
            var hinge = Art.Node("door", s.up, new Vector3(i * doorW / 2, 0, -s.D / 2 - 0.02f));
            hinge.localEulerAngles = new Vector3(0, i * -70, 0);
            Art.P(Cube, hinge, new Vector3(-i * doorW / 4, Shell.DoorH / 2, 0), new Vector3(doorW / 2 - 0.06f, Shell.DoorH - 0.1f, 0.05f), new Color(0.55f, 0.7f, 0.78f));
            Art.P(Cube, hinge, new Vector3(-i * doorW / 4, Shell.DoorH / 2, -0.02f), new Vector3(doorW / 2 - 0.02f, 0.08f, 0.06f), DarkMetal);
        }
        // sign + awning
        var signC = pharmacy ? Art.Hex("#2E8B57") : Art.Hex("#E8A33D");
        Art.P(Cube, s.up, new Vector3(0, s.H - 0.35f, -s.D / 2 - 0.12f), new Vector3(4.2f, 0.6f, 0.1f), signC);
        if (pharmacy)
        {
            Art.P(Cube, s.up, new Vector3(-1.6f, s.H - 0.35f, -s.D / 2 - 0.18f), new Vector3(0.45f, 0.14f, 0.04f), Color.white, false, 0.6f);
            Art.P(Cube, s.up, new Vector3(-1.6f, s.H - 0.35f, -s.D / 2 - 0.18f), new Vector3(0.14f, 0.45f, 0.04f), Color.white, false, 0.6f);
        }
        for (int i = 0; i < 6; i++)
            Art.P(Cube, s.up, new Vector3(-0.9f + i * 0.45f, s.H - 0.35f, -s.D / 2 - 0.18f), new Vector3(0.28f, 0.22f, 0.03f), Dk(Cream, 0.95f));
        var aw = Art.Node("awning", s.roof, new Vector3(0, 2.45f, -s.D / 2 - 0.6f)); // fades with the roof so it never hides the shop floor
        aw.localEulerAngles = new Vector3(-20, 0, 0);
        for (int i = 0; i < 10; i++)
            Art.P(Cube, aw, new Vector3(-3.6f + i * 0.8f, 0, 0), new Vector3(0.8f, 0.06f, 1.2f), i % 2 == 0 ? signC : Color.white);

        // inside: two aisles, wall shelf, cooler, counter with the till
        LootKind k = pharmacy ? LootKind.Medicine : LootKind.Shelf;
        var a1 = s.F("aisle1", -1.4f, 0.5f, 0);
        var p1 = StoreShelf(a1, 3.4f, 1, pharmacy);
        s.Spot(a1, new Vector3(0, 0.6f, -0.75f), id + "_aisle1", pharmacy ? "Medicine shelf" : "Shelf", k).AddMover(p1, new Vector3(0, 0, 40), new Vector3(0, -0.6f, -0.5f));
        var a2 = s.F("aisle2", -1.4f, -1.25f, 0);
        var p2 = StoreShelf(a2, 3.4f, 2, pharmacy);
        s.Spot(a2, new Vector3(0, 0.6f, -0.75f), id + "_aisle2", pharmacy ? "Medicine shelf" : "Shelf", k).AddMover(p2, new Vector3(0, 0, -35), new Vector3(0, -0.6f, -0.5f));
        var ws = s.F("wallshelf", -1.6f, 2.7f, 0);
        var p3 = StoreShelf(ws, 4.2f, 3, pharmacy);
        var back = s.Spot(ws, new Vector3(0, 0.6f, -0.75f), id + "_wall", "Back shelf", k);
        back.AddMover(p3, new Vector3(0, 0, 30), new Vector3(0, -0.6f, -0.5f));
        if (!pharmacy) back.bonus = Item.SawBlade;
        var co = s.F("cooler", 2.75f, 2.6f, 0);
        var cd = Cooler(co);
        s.Spot(co, new Vector3(0, 0.8f, -0.9f), id + "_cooler", pharmacy ? "Medicine fridge" : "Drinks cooler", pharmacy ? LootKind.Medicine : LootKind.Fridge).AddMover(cd, new Vector3(0, -100, 0), Vector3.zero);
        var ct = s.F("counter", 2.75f, -0.9f, 90);
        var till = Register(ct);
        s.Spot(ct, new Vector3(0, 0.6f, -0.85f), id + "_till", "Cash register", LootKind.Register).AddMover(till, Vector3.zero, new Vector3(0, 0, -0.25f));
        Debris(s.room, pharmacy ? 7 : 3, s.IX, s.IZ);
        for (int i = 0; i < 6; i++) // fallen stock
            Art.P(Cube, s.room, new Vector3(-2.8f + i * 0.55f, 0.1f, -0.35f + (i % 2) * 0.25f), new Vector3(0.18f, 0.14f, 0.12f), new Vector3(0, i * 40, 90), StockColor(i, pharmacy));
        s.Lamp(Art.Hex("#E8F4FF"), 1.3f);
        // street side: newspaper box, bins
        Art.P(Cube, s.yard, new Vector3(3.6f, 0.5f, -s.D / 2 - 1.4f), new Vector3(0.5f, 1f, 0.45f), Art.Hex("#3E6E8E"));
        TrashCans(s.yard, new Vector3(-3.6f, 0, -s.D / 2 - 1.3f));
        return s.Finish(id, pharmacy ? "Pharmacy" : "Corner store");
    }

    // ---------------------------------------------------------------- research hut (frozen station)
    public static WalkIn ResearchHut(Transform parent, Vector3 pos, float rot, string id)
    {
        var s = new Shell(parent, "ResearchHut", pos, rot, 7f, 5f, 2.7f, Art.Hex("#D9DEE3"), Art.Hex("#4F81BD"), Art.Hex("#5A6B7A"));
        s.accent = Art.Hex("#4F81BD");
        float doorX = 1.8f;
        s.Floor(Art.Hex("#8C99A6"), Art.Hex("#7A8794"), 0.5f, true);
        s.Outer(doorX, 1.1f);
        s.Door(doorX, 1.1f, Art.Hex("#5A6B7A"), 50);
        s.Window(-1.6f, s.FrontZ, true, -1, 0, 1.2f);
        s.Window(s.RightX, 0.2f, false, 1, 2, 1.0f);
        s.Window(s.LeftX, 1.0f, false, -1, 0, 0.8f);
        s.Flat(Art.Hex("#B8C2CC"), Art.Hex("#8C99A6"));
        Art.P(Cube, s.roof, new Vector3(0, s.H + 0.3f, 0), new Vector3(s.W + 0.1f, 0.2f, s.D + 0.1f), Models.Snow);
        Art.P(Cyl, s.roof, new Vector3(-2.4f, s.H + 1.2f, 1.4f), new Vector3(0.06f, 1.0f, 0.06f), DarkMetal);
        Art.P(Sphere, s.roof, new Vector3(-2.4f, s.H + 2.2f, 1.4f), Vector3.one * 0.15f, Art.Hex("#FF4040"), false, 2f);
        for (int i = -1; i <= 1; i += 2) // blue stripe
            Art.P(Cube, s.up, new Vector3(0, 2.2f, i * (s.D / 2 + 0.01f)), new Vector3(s.W - 0.02f, 0.15f, 0.02f), s.accent);

        BunkBed(s.F("bunk", -2.35f, 1.3f, 0), Art.Hex("#4F81BD"), Art.Hex("#C0504D"));
        var l1 = s.F("locker1", -3.03f, -0.75f, -90);
        var lk1 = s.Spot(l1, new Vector3(0, 0.8f, -0.75f), id + "_locker1", "Locker", LootKind.Locker);
        lk1.AddMover(Locker(l1, Art.Hex("#5A7A9A")), new Vector3(0, 110, 0), Vector3.zero);
        lk1.bonus = Item.SteelRod;
        var l2 = s.F("locker2", -3.03f, -1.45f, -90);
        s.Spot(l2, new Vector3(0, 0.8f, -0.75f), id + "_locker2", "Locker", LootKind.Locker).AddMover(Locker(l2, Art.Hex("#7A5A9A")), new Vector3(0, 110, 0), Vector3.zero);
        var dk = s.F("desk", 1.9f, 1.95f, 0);
        var dd = Desk(dk, true);
        s.Spot(dk, new Vector3(0, 0.6f, -0.85f), id + "_desk", "Desk", LootKind.Desk).AddMover(dd, Vector3.zero, new Vector3(0, 0, -0.3f));
        Chair(s.F("chair", 1.9f, 1.2f, 180), false);
        var sc = s.F("samples", 2.95f, -0.9f, 90);
        var tray = SampleShelf(sc);
        s.Spot(sc, new Vector3(0, 0.7f, -0.7f), id + "_samples", "Sample cabinet", LootKind.Samples).AddMover(tray, Vector3.zero, new Vector3(0, 0, -0.35f));
        var heater = s.F("heater", 0.2f, 2.1f, 0);
        Art.P(Cube, heater, new Vector3(0, 0.4f, 0), new Vector3(0.8f, 0.8f, 0.3f), Art.Hex("#C0504D"), true);
        for (int i = 0; i < 4; i++) Art.P(Cube, heater, new Vector3(-0.27f + i * 0.18f, 0.45f, -0.16f), new Vector3(0.08f, 0.55f, 0.02f), Dk(Art.Hex("#C0504D"), 0.7f));
        Rug(s.F("rug", 0.1f, 0f, 0), 2.2f, 1.4f, Art.Hex("#5A6B7A"), Art.Hex("#8C99A6"));
        Debris(s.room, 11, s.IX, s.IZ);
        s.Lamp(Art.Hex("#DDEEFF"), 1.3f);
        Models.SnowPile(s.yard, new Vector3(-3.8f, 0, -2.2f), 0.9f);
        Models.SnowPile(s.yard, new Vector3(3.9f, 0, 1.8f), 1.1f);
        return s.Finish(id, "Research hut");
    }

    // ---------------------------------------------------------------- camp houses (the ones you rebuild)
    public static Transform CampHouse(Transform parent, Color roofC, string id)
    {
        var b = Art.Node("built", parent, Vector3.zero);
        // the camp layout expects the door on +z, so the shell is turned around
        var s = new Shell(b, "CampHouse", Vector3.zero, 180, 5.4f, 4.4f, 2.5f, Art.Hex("#C9955B"), Art.Hex("#7A4E2E"), Art.Hex("#6E6A62"));
        s.accent = Art.Hex("#4F6D7A");
        s.Floor(Art.Hex("#A87B50"), Art.Hex("#8E6640"), 0.45f);
        s.Outer(0, 1.0f);
        Logs(s, 0, 1.0f);
        s.Door(0, 1.0f, Models.DarkWood, 85);
        s.Window(-1.6f, s.FrontZ, true, -1, 1, 0.8f);
        s.Window(1.6f, s.FrontZ, true, -1, 1, 0.8f);
        s.Window(s.LeftX, 0.3f, false, -1, 0, 0.7f);
        s.Window(s.RightX, 0.3f, false, 1, 0, 0.7f);
        s.FlowerBox(-1.6f, s.FrontZ, true, -1, 0.8f);
        s.FlowerBox(1.6f, s.FrontZ, true, -1, 0.8f);
        Art.P(Cube, s.up, new Vector3(0.75f, 1.85f, -s.D / 2 - 0.08f), new Vector3(0.18f, 0.26f, 0.14f), Art.Hex("#FFE7A0"), false, 1f); // door lantern
        Art.P(Cube, s.up, new Vector3(0.75f, 2.0f, -s.D / 2 - 0.08f), new Vector3(0.22f, 0.04f, 0.18f), Art.Hex("#3D3D3D"));
        s.Gable(roofC, 36f, 0.4f, true, false);
        Bed(s.F("bed1", -1.3f, 0.85f, 0), Art.Hex("#E87A5D"), 1.2f);
        Bed(s.F("bed2", 1.3f, 0.85f, 0), Art.Hex("#5D9CE8"), 1.2f);
        Nightstand(s.F("ns", 0f, 1.75f, 0));
        Rug(s.F("rug", 0, -0.7f, 0), 2.4f, 1.3f, roofC, Cream);
        var crate = s.F("crate", -1.9f, -1.4f, 0);
        Models.Crate(Art.Node("c", crate, Vector3.zero), Art.Hex("#B07A45"));
        Plant(s.F("plant", 2.15f, -1.55f, 0));
        s.Lamp(Art.Hex("#FFC27A"), 1.1f);
        Yard(s, roofC);
        s.Finish(id, "Camp house");
        // smoke from the chimney: it's lived in
        var sm = Art.Node("smoke", s.root, s.chimneyTop);
        sm.gameObject.AddComponent<Smoke>();
        return b;
    }

    // v0.36 playtest ("old style with a bit more outside detail"): what makes a house look lived in from outside -
    // stepping stones to the door, a doormat, a rain barrel under a downspout, a log pile, a flower bed, a washing line
    static void Yard(Shell s, Color accent)
    {
        float fz = -s.D / 2, hw = s.W / 2;
        var y = s.yard;
        Art.P(Cube, y, new Vector3(0, 0.02f, fz - 0.35f), new Vector3(1.0f, 0.03f, 0.55f), Dk(accent, 0.7f)); // doormat
        for (int k = 0; k < 3; k++) Art.P(Cyl, y, new Vector3((k % 2 == 0 ? 0.08f : -0.1f), 0.025f, fz - 0.95f - k * 0.6f), new Vector3(0.55f, 0.025f, 0.45f), Art.Hex("#9A968E"));
        // the downspout and its rain barrel at the front corner
        Art.P(Cube, s.up, new Vector3(hw + 0.06f, s.H / 2, fz + 0.12f), new Vector3(0.08f, s.H, 0.08f), Art.Hex("#6E7681"));
        Art.P(Cyl, y, new Vector3(hw + 0.38f, 0.38f, fz + 0.3f), new Vector3(0.5f, 0.38f, 0.5f), Art.Hex("#7A5A3A"));
        Art.P(Cyl, y, new Vector3(hw + 0.38f, 0.77f, fz + 0.3f), new Vector3(0.44f, 0.01f, 0.44f), Art.Hex("#3E6A8A"));
        for (int k = 0; k < 2; k++) Art.P(Cyl, y, new Vector3(hw + 0.38f, 0.2f + k * 0.38f, fz + 0.3f), new Vector3(0.52f, 0.025f, 0.52f), Art.Hex("#4A4F55"));
        // a log pile against the other side wall
        for (int r = 0; r < 3; r++)
            for (int k = 0; k < 3 - r; k++)
                Art.P(Cyl, y, new Vector3(-hw - 0.3f, 0.14f + r * 0.24f, 0.2f + k * 0.28f + r * 0.14f), new Vector3(0.24f, 0.45f, 0.24f), new Vector3(0, 0, 90), k % 2 == 0 ? Models.Wood : Models.DarkWood);
        // a flower bed along the side
        Art.P(Cube, y, new Vector3(hw + 0.32f, 0.08f, 0.6f), new Vector3(0.5f, 0.16f, 1.6f), Art.Hex("#5A4030"));
        Color[] fl = { Art.Hex("#E87A5D"), Art.Hex("#F2C14E"), Art.Hex("#C77DDB"), Color.white };
        for (int k = 0; k < 5; k++) Art.P(Sphere, y, new Vector3(hw + 0.32f + (k % 2 == 0 ? -0.1f : 0.1f), 0.25f, 0.0f + k * 0.3f), Vector3.one * 0.17f, fl[k % fl.Length]);
        // a washing line off the back, with a shirt and a towel
        Art.P(Cube, y, new Vector3(-hw + 0.4f, 0.8f, -fz + 0.9f), new Vector3(0.06f, 1.6f, 0.06f), Models.DarkWood);
        Art.P(Cube, y, new Vector3(hw - 0.4f, 0.8f, -fz + 0.9f), new Vector3(0.06f, 1.6f, 0.06f), Models.DarkWood);
        Art.P(Cube, y, new Vector3(0, 1.55f, -fz + 0.9f), new Vector3(s.W - 0.8f, 0.015f, 0.015f), Cream);
        Art.P(Cube, y, new Vector3(-0.6f, 1.3f, -fz + 0.9f), new Vector3(0.45f, 0.5f, 0.02f), accent);
        Art.P(Cube, y, new Vector3(0.5f, 1.25f, -fz + 0.9f), new Vector3(0.5f, 0.6f, 0.02f), Cream);
    }

    // v0.36 playtest: your own little house, where the tent was - walk in, and sleep in your bed at night
    public static Transform PlayerHome(Transform parent, out Transform bed)
    {
        var b = Art.Node("built", parent, Vector3.zero);
        var s = new Shell(b, "PlayerHome", Vector3.zero, 180, 4.4f, 3.8f, 2.4f, Art.Hex("#D9B98A"), Art.Hex("#6B4A2E"), Art.Hex("#6E6A62"));
        s.accent = Art.Hex("#7A4F4F");
        s.Floor(Art.Hex("#B08655"), Art.Hex("#94703F"), 0.4f);
        s.Outer(0, 1.0f);
        Logs(s, 0, 1.0f);
        s.Door(0, 1.0f, Art.Hex("#7A4F4F"), 85);
        s.Window(-1.3f, s.FrontZ, true, -1, 1, 0.7f);
        s.Window(1.3f, s.FrontZ, true, -1, 1, 0.7f);
        s.Window(s.LeftX, 0.4f, false, -1, 0, 0.7f);
        s.FlowerBox(-1.3f, s.FrontZ, true, -1, 0.7f);
        s.FlowerBox(1.3f, s.FrontZ, true, -1, 0.7f);
        Art.P(Cube, s.up, new Vector3(0.7f, 1.85f, -s.D / 2 - 0.08f), new Vector3(0.18f, 0.26f, 0.14f), Art.Hex("#FFE7A0"), false, 1f); // door lantern
        Art.P(Cube, s.up, new Vector3(0.7f, 2.0f, -s.D / 2 - 0.08f), new Vector3(0.22f, 0.04f, 0.18f), Art.Hex("#3D3D3D"));
        s.Gable(Art.Hex("#5C7A4A"), 34f, 0.4f, true, false);
        bed = s.F("bed", 1.2f, 0.55f, 0);
        Bed(bed, Art.Hex("#F2C14E"), 1.3f);
        Nightstand(s.F("ns", 0.2f, 1.3f, 0));
        Rug(s.F("rug", -0.5f, -0.4f, 0), 1.8f, 1.2f, Art.Hex("#7A4F4F"), Cream);
        // a little table with a chair, a chest at the foot of the bed, a plant and a picture on the wall
        var tb = s.F("table", -1.3f, 0.9f, 0);
        Art.P(Cube, tb, new Vector3(0, 0.72f, 0), new Vector3(0.9f, 0.06f, 0.7f), LightWood, true);
        for (int k = 0; k < 4; k++) Art.P(Cube, tb, new Vector3(k < 2 ? -0.38f : 0.38f, 0.36f, k % 2 == 0 ? -0.28f : 0.28f), new Vector3(0.06f, 0.72f, 0.06f), Models.DarkWood);
        Art.P(Cyl, tb, new Vector3(0.15f, 0.82f, 0.05f), new Vector3(0.14f, 0.08f, 0.14f), Art.Hex("#8E6A2E")); // a mug
        Art.P(Cube, tb, new Vector3(-0.15f, 0.76f, -0.05f), new Vector3(0.3f, 0.02f, 0.22f), Paper);
        var ch = s.F("chair", -1.3f, 0.25f, 0);
        Art.P(Cube, ch, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.06f, 0.45f), LightWood);
        Art.P(Cube, ch, new Vector3(0, 0.72f, -0.2f), new Vector3(0.45f, 0.5f, 0.05f), LightWood);
        for (int k = 0; k < 4; k++) Art.P(Cube, ch, new Vector3(k < 2 ? -0.18f : 0.18f, 0.22f, k % 2 == 0 ? -0.18f : 0.18f), new Vector3(0.04f, 0.45f, 0.04f), Models.DarkWood);
        Models.Crate(Art.Node("chest", s.F("chestspot", 1.2f, -0.75f, 0), Vector3.zero), Art.Hex("#8E5A3A"), true);
        Plant(s.F("plant", -1.75f, -1.35f, 0));
        Art.P(Cube, s.room, new Vector3(-0.6f, 1.5f, s.IZ - 0.02f), new Vector3(0.6f, 0.45f, 0.03f), Art.Hex("#6B4A2E"));
        Art.P(Cube, s.room, new Vector3(-0.6f, 1.5f, s.IZ - 0.04f), new Vector3(0.5f, 0.35f, 0.02f), Art.Hex("#7FA0C0"));
        s.Lamp(Art.Hex("#FFC27A"), 1.0f);
        Yard(s, Art.Hex("#7A4F4F"));
        s.Finish("home", "Your house");
        var sm = Art.Node("smoke", s.root, s.chimneyTop);
        sm.gameObject.AddComponent<Smoke>();
        return b;
    }

    // extra bed that appears when the camp house is upgraded (in the camp house's own space: door on +z)
    public static void Cot(Transform t)
    {
        var c = Art.Node("cot", t, new Vector3(-1.5f, 0, 1.35f));
        c.localEulerAngles = new Vector3(0, 90, 0);
        Art.P(Cube, c, new Vector3(0, 0.3f, 0), new Vector3(0.75f, 0.08f, 1.8f), Art.Hex("#6B7F4A"), true);
        for (int i = 0; i < 4; i++) Art.P(Cube, c, new Vector3(i < 2 ? -0.32f : 0.32f, 0.15f, i % 2 == 0 ? -0.8f : 0.8f), new Vector3(0.05f, 0.3f, 0.05f), Models.DarkWood);
        Art.P(Cube, c, new Vector3(0, 0.38f, 0.6f), new Vector3(0.5f, 0.1f, 0.3f), Cream);
        Art.P(Cube, c, new Vector3(0, 0.37f, -0.25f), new Vector3(0.72f, 0.06f, 1.1f), Art.Hex("#C77DDB"));
    }

    // ================================================================ furniture
    public static void Bed(Transform t, Color blanket, float width = 1.4f)
    {
        Art.P(Cube, t, new Vector3(0, 0.22f, 0), new Vector3(width, 0.3f, 2.1f), Models.DarkWood, true);
        Art.P(Cube, t, new Vector3(0, 0.44f, 0.02f), new Vector3(width - 0.1f, 0.16f, 2.0f), White);
        Art.P(Cube, t, new Vector3(0, 0.54f, -0.28f), new Vector3(width - 0.04f, 0.07f, 1.45f), blanket);
        Art.P(Cube, t, new Vector3(0, 0.55f, 0.45f), new Vector3(width - 0.04f, 0.09f, 0.25f), new Vector3(-10, 0, 0), Dk(blanket, 0.85f));
        Art.P(Cube, t, new Vector3(0, 0.6f, 0.72f), new Vector3(width * 0.6f, 0.13f, 0.38f), Cream);
        Art.P(Cube, t, new Vector3(0, 0.75f, 1.03f), new Vector3(width + 0.06f, 1.0f, 0.1f), Models.Wood);
        Art.P(Cube, t, new Vector3(0, 1.27f, 1.03f), new Vector3(width + 0.12f, 0.08f, 0.14f), Models.DarkWood);
        NewArt.Apply(t, "Bed", NewArt.Fit.Stretch);
        Art.Solid(t, new Vector3(0, 0.5f, 0.05f), new Vector3(width, 1.0f, 2.1f));
    }

    public static Transform Nightstand(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 0.3f, 0), new Vector3(0.5f, 0.6f, 0.45f), LightWood, true);
        var d = Art.Node("drawer", t, new Vector3(0, 0.42f, -0.2f));
        Art.P(Cube, d, Vector3.zero, new Vector3(0.42f, 0.15f, 0.08f), Dk(LightWood, 0.9f));
        Art.P(Cube, d, new Vector3(0, 0, -0.05f), new Vector3(0.1f, 0.03f, 0.03f), Brass);
        Art.P(Cyl, t, new Vector3(0.08f, 0.64f, 0.05f), new Vector3(0.12f, 0.04f, 0.12f), Brass);
        Art.P(Cyl, t, new Vector3(0.08f, 0.76f, 0.05f), new Vector3(0.03f, 0.1f, 0.03f), Brass);
        Art.P(Cyl, t, new Vector3(0.08f, 0.9f, 0.05f), new Vector3(0.24f, 0.09f, 0.24f), Art.Hex("#F5E6C8"));
        Art.P(Cube, t, new Vector3(-0.12f, 0.62f, -0.05f), new Vector3(0.14f, 0.04f, 0.2f), new Vector3(0, 15, 0), Art.Hex("#B5533C")); // a book
        NewArt.Apply(t, "Nightstand");
        return d;
    }

    public static void Wardrobe(Transform t, Color c, out Transform left, out Transform right)
    {
        Art.P(Cube, t, new Vector3(0, 1.0f, 0), new Vector3(1.2f, 2.0f, 0.6f), c, true);
        Art.P(Cube, t, new Vector3(0, 2.04f, 0), new Vector3(1.28f, 0.08f, 0.66f), Dk(c, 0.8f));
        Art.P(Cube, t, new Vector3(0, 1.0f, -0.24f), new Vector3(1.1f, 1.85f, 0.1f), Dk(c, 0.45f)); // dark inside
        left = Art.Node("doorL", t, new Vector3(-0.58f, 1.0f, -0.31f));
        Art.P(Cube, left, new Vector3(0.29f, 0, 0), new Vector3(0.56f, 1.88f, 0.05f), c);
        Art.P(Cube, left, new Vector3(0.29f, 0, -0.03f), new Vector3(0.42f, 1.6f, 0.01f), Dk(c, 0.9f));
        Art.P(Sphere, left, new Vector3(0.5f, 0, -0.05f), Vector3.one * 0.06f, Brass);
        right = Art.Node("doorR", t, new Vector3(0.58f, 1.0f, -0.31f));
        Art.P(Cube, right, new Vector3(-0.29f, 0, 0), new Vector3(0.56f, 1.88f, 0.05f), c);
        Art.P(Cube, right, new Vector3(-0.29f, 0, -0.03f), new Vector3(0.42f, 1.6f, 0.01f), Dk(c, 0.9f));
        Art.P(Sphere, right, new Vector3(-0.5f, 0, -0.05f), Vector3.one * 0.06f, Brass);
        // clothes inside (seen when it's open)
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(-0.38f + i * 0.25f, 1.3f, -0.05f), new Vector3(0.2f, 0.7f, 0.35f), new[] { Art.Hex("#4A90E2"), Art.Hex("#E85D4A"), Art.Hex("#F5C542"), Art.Hex("#5CB85C") }[i]);
        NewArt.Apply(t, "Wardrobe");
    }

    public static Transform Fridge(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 0.92f, 0), new Vector3(0.8f, 1.84f, 0.7f), White, true);
        Art.P(Cube, t, new Vector3(0, 0.92f, -0.28f), new Vector3(0.7f, 1.7f, 0.1f), Art.Hex("#C9D6DC")); // inside
        Art.P(Cube, t, new Vector3(0, 1.2f, -0.3f), new Vector3(0.7f, 0.03f, 0.2f), White);
        Art.P(Cube, t, new Vector3(0, 0.75f, -0.3f), new Vector3(0.7f, 0.03f, 0.2f), White);
        var d = Art.Node("door", t, new Vector3(0.4f, 0.92f, -0.36f));
        Art.P(Cube, d, new Vector3(-0.4f, 0, -0.03f), new Vector3(0.8f, 1.82f, 0.06f), Art.Hex("#F5F5F0"));
        Art.P(Cube, d, new Vector3(-0.4f, 0.42f, -0.065f), new Vector3(0.78f, 0.02f, 0.01f), Art.Hex("#BBBBBB"));
        Art.P(Cube, d, new Vector3(-0.72f, 0.1f, -0.09f), new Vector3(0.04f, 0.5f, 0.04f), Metal);
        Art.P(Cube, d, new Vector3(-0.3f, 0.6f, -0.07f), new Vector3(0.12f, 0.12f, 0.01f), Art.Hex("#E85D4A")); // magnets + a drawing
        Art.P(Cube, d, new Vector3(-0.5f, 0.2f, -0.07f), new Vector3(0.22f, 0.28f, 0.01f), Paper);
        NewArt.Apply(t, "Fridge");
        return d;
    }

    public static Transform Counter(Transform t, float len)
    {
        Art.P(Cube, t, new Vector3(0, 0.43f, 0), new Vector3(len, 0.86f, 0.6f), Art.Hex("#E6DCC8"), true);
        Art.P(Cube, t, new Vector3(0, 0.89f, -0.02f), new Vector3(len + 0.04f, 0.06f, 0.66f), Art.Hex("#8A8F96"));
        Art.P(Cube, t, new Vector3(0.25f, 0.9f, -0.02f), new Vector3(0.6f, 0.05f, 0.42f), Art.Hex("#5A6068")); // sink
        Art.P(Cyl, t, new Vector3(0.25f, 1.05f, 0.22f), new Vector3(0.04f, 0.14f, 0.04f), Metal);
        Art.P(Cube, t, new Vector3(len / 2 - 0.35f, 0.925f, -0.02f), new Vector3(0.6f, 0.02f, 0.55f), Art.Hex("#2E2E2E")); // stove top
        for (int i = 0; i < 4; i++) Art.P(Cyl, t, new Vector3(len / 2 - 0.5f + (i % 2) * 0.3f, 0.94f, -0.15f + (i / 2) * 0.26f), new Vector3(0.18f, 0.01f, 0.18f), Art.Hex("#555555"));
        for (int i = 1; i < 4; i++) Art.P(Cube, t, new Vector3(-len / 2 + i * len / 4, 0.43f, -0.305f), new Vector3(0.02f, 0.75f, 0.01f), Art.Hex("#C9BFA9"));
        Art.P(Cube, t, new Vector3(-len / 2 + 0.3f, 0.43f, -0.25f), new Vector3(0.48f, 0.72f, 0.06f), Dk(Art.Hex("#E6DCC8"), 0.4f)); // dark cupboard inside
        var d = Art.Node("cab", t, new Vector3(-len / 2 + 0.07f, 0.43f, -0.32f));
        Art.P(Cube, d, new Vector3(0.24f, 0, -0.02f), new Vector3(0.48f, 0.74f, 0.04f), Art.Hex("#E6DCC8"));
        Art.P(Cube, d, new Vector3(0.42f, 0.25f, -0.05f), new Vector3(0.03f, 0.14f, 0.03f), Metal);
        Art.P(Cube, t, new Vector3(-0.6f, 0.97f, 0.1f), new Vector3(0.25f, 0.1f, 0.18f), Art.Hex("#C0504D")); // toaster
        Art.P(Cyl, t, new Vector3(-0.2f, 0.99f, 0.15f), new Vector3(0.12f, 0.08f, 0.12f), White); // mug
        NewArt.Apply(t, "KitchenCabinet", NewArt.Fit.Stretch);
        return d;
    }

    public static Transform Bookshelf(Transform t, int seed)
    {
        Color w = Models.Wood;
        Art.P(Cube, t, new Vector3(0, 0.9f, 0.15f), new Vector3(1.1f, 1.8f, 0.05f), Models.DarkWood, true);
        Art.P(Cube, t, new Vector3(-0.53f, 0.9f, 0), new Vector3(0.05f, 1.8f, 0.35f), w);
        Art.P(Cube, t, new Vector3(0.53f, 0.9f, 0), new Vector3(0.05f, 1.8f, 0.35f), w);
        Color[] bc = { Art.Hex("#B5533C"), Art.Hex("#3E6E8E"), Art.Hex("#E0B040"), Art.Hex("#5E8E4E"), Art.Hex("#7A4F8E"), Cream };
        Transform tip = null;
        for (int sh = 0; sh < 4; sh++)
        {
            float y = 0.05f + sh * 0.45f;
            Art.P(Cube, t, new Vector3(0, y, 0), new Vector3(1.06f, 0.04f, 0.35f), w);
            float x = -0.46f;
            for (int i = 0; x < 0.4f; i++)
            {
                float bw = 0.06f + ((seed * 7 + sh * 13 + i * 5) % 4) * 0.02f, bh = 0.26f + ((seed + sh * 3 + i * 7) % 3) * 0.04f;
                var b = Art.P(Cube, t, new Vector3(x + bw / 2, y + 0.02f + bh / 2, 0), new Vector3(bw, bh, 0.24f), bc[(seed + sh * 2 + i) % bc.Length]);
                if (sh == 2 && i == 2) tip = b.transform;
                x += bw + 0.01f;
                if ((sh + i + seed) % 9 == 4) x += 0.12f; // gap
            }
        }
        Art.P(Cube, t, new Vector3(0, 1.82f, 0), new Vector3(1.12f, 0.05f, 0.37f), w);
        NewArt.Apply(t, "Bookshelf");
        return tip;
    }

    public static void Couch(Transform t, Color c)
    {
        Art.P(Cube, t, new Vector3(0, 0.24f, 0), new Vector3(2.0f, 0.36f, 0.85f), Dk(c, 0.8f), true);
        Art.P(Cube, t, new Vector3(-0.5f, 0.47f, -0.05f), new Vector3(0.95f, 0.14f, 0.7f), c);
        Art.P(Cube, t, new Vector3(0.5f, 0.47f, -0.05f), new Vector3(0.95f, 0.14f, 0.7f), c);
        Art.P(Cube, t, new Vector3(0, 0.72f, 0.33f), new Vector3(2.0f, 0.55f, 0.2f), Dk(c, 0.9f));
        Art.P(Cube, t, new Vector3(-0.95f, 0.55f, 0), new Vector3(0.16f, 0.35f, 0.85f), Dk(c, 0.85f));
        Art.P(Cube, t, new Vector3(0.95f, 0.55f, 0), new Vector3(0.16f, 0.35f, 0.85f), Dk(c, 0.85f));
        Art.P(Cube, t, new Vector3(0.55f, 0.65f, 0.12f), new Vector3(0.4f, 0.32f, 0.12f), new Vector3(-15, 10, 8), Cream); // cushion
    }

    public static void CoffeeTable(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 0.38f, 0), new Vector3(1.0f, 0.06f, 0.55f), LightWood, true);
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(i < 2 ? -0.42f : 0.42f, 0.18f, i % 2 == 0 ? -0.2f : 0.2f), new Vector3(0.06f, 0.36f, 0.06f), Models.DarkWood);
        Art.P(Cube, t, new Vector3(0.15f, 0.42f, 0), new Vector3(0.3f, 0.02f, 0.22f), new Vector3(0, 20, 0), Paper);
        Art.P(Cyl, t, new Vector3(-0.25f, 0.45f, 0.08f), new Vector3(0.1f, 0.05f, 0.1f), Art.Hex("#3E6E8E"));
    }

    public static void TV(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 0.25f, 0), new Vector3(1.3f, 0.5f, 0.4f), Models.DarkWood, true);
        Art.P(Cube, t, new Vector3(0, 0.82f, 0.05f), new Vector3(1.05f, 0.62f, 0.08f), Art.Hex("#1E1E1E"));
        Art.P(Cube, t, new Vector3(0, 0.82f, 0.005f), new Vector3(0.95f, 0.52f, 0.01f), Art.Hex("#2A3340"));
        Art.P(Cube, t, new Vector3(-0.15f, 0.9f, 0.0f), new Vector3(0.35f, 0.02f, 0.005f), new Vector3(0, 0, -30), Art.Hex("#505A66")); // crack
        Art.P(Cube, t, new Vector3(0.4f, 0.55f, 0.05f), new Vector3(0.2f, 0.06f, 0.15f), Art.Hex("#3D3D3D"));
    }

    public static void Table(Transform t, bool tipped, float size = 1.2f)
    {
        Art.P(Cube, t, new Vector3(0, 0.75f, 0), new Vector3(size, 0.06f, 0.8f), Models.Wood, true);
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(i < 2 ? -size / 2 + 0.08f : size / 2 - 0.08f, 0.37f, i % 2 == 0 ? -0.3f : 0.3f), new Vector3(0.07f, 0.74f, 0.07f), Models.DarkWood);
        Art.P(Cyl, t, new Vector3(0.2f, 0.8f, 0.1f), new Vector3(0.22f, 0.02f, 0.22f), White); // plate
        Art.P(Cyl, t, new Vector3(-0.25f, 0.84f, -0.1f), new Vector3(0.09f, 0.08f, 0.09f), Art.Hex("#7AB8D9")); // glass
        Chair(Art.Node("c1", t, new Vector3(-size / 2 - 0.1f, 0, 0)), false, -90);
        Chair(Art.Node("c2", t, new Vector3(size / 2 + 0.15f, 0, 0.1f)), tipped, 90);
    }

    public static void Chair(Transform t, bool tipped, float rot = 0)
    {
        var c = Art.Node("chair", t, Vector3.zero);
        c.localEulerAngles = tipped ? new Vector3(0, rot + 20, 88) : new Vector3(0, rot, 0);
        if (tipped) c.localPosition = new Vector3(0.2f, 0.22f, 0);
        Art.P(Cube, c, new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.05f, 0.42f), Models.Wood);
        Art.P(Cube, c, new Vector3(0, 0.75f, 0.19f), new Vector3(0.42f, 0.55f, 0.05f), Models.Wood);
        for (int i = 0; i < 4; i++) Art.P(Cube, c, new Vector3(i < 2 ? -0.17f : 0.17f, 0.22f, i % 2 == 0 ? -0.17f : 0.17f), new Vector3(0.05f, 0.44f, 0.05f), Models.DarkWood);
    }

    public static void Rug(Transform t, float w, float d, Color c, Color border)
    {
        Art.P(Cube, t, new Vector3(0, 0.045f, 0), new Vector3(w, 0.01f, d), border);
        Art.P(Cube, t, new Vector3(0, 0.05f, 0), new Vector3(w - 0.16f, 0.01f, d - 0.16f), c);
        Art.P(Cube, t, new Vector3(0, 0.055f, 0), new Vector3(w * 0.5f, 0.005f, d * 0.4f), Dk(c, 0.82f));
    }

    public static void Plant(Transform t)
    {
        Art.P(Cyl, t, new Vector3(0, 0.2f, 0), new Vector3(0.36f, 0.2f, 0.36f), Art.Hex("#B5653C"), true);
        Art.P(Sphere, t, new Vector3(0, 0.6f, 0), new Vector3(0.6f, 0.6f, 0.6f), Models.Leaf);
        Art.P(Sphere, t, new Vector3(0.12f, 0.85f, 0.05f), new Vector3(0.35f, 0.4f, 0.35f), Models.Leaf2);
    }

    public static void FloorLamp(Transform t)
    {
        Art.P(Cyl, t, new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.03f, 0.3f), DarkMetal);
        Art.P(Cyl, t, new Vector3(0, 0.75f, 0), new Vector3(0.04f, 0.75f, 0.04f), DarkMetal);
        Art.P(Cyl, t, new Vector3(0, 1.55f, 0), new Vector3(0.42f, 0.15f, 0.42f), Art.Hex("#F5E6C8"));
    }

    public static Transform Desk(Transform t, bool computer = false)
    {
        Art.P(Cube, t, new Vector3(0, 0.74f, 0), new Vector3(1.3f, 0.06f, 0.65f), Models.Wood, true);
        Art.P(Cube, t, new Vector3(0.42f, 0.36f, 0), new Vector3(0.44f, 0.72f, 0.6f), Models.DarkWood);
        Art.P(Cube, t, new Vector3(-0.6f, 0.36f, 0), new Vector3(0.06f, 0.72f, 0.6f), Models.DarkWood);
        var d = Art.Node("drawer", t, new Vector3(0.42f, 0.55f, -0.28f));
        Art.P(Cube, d, Vector3.zero, new Vector3(0.38f, 0.2f, 0.08f), Models.Wood);
        Art.P(Cube, d, new Vector3(0, 0, -0.05f), new Vector3(0.12f, 0.03f, 0.03f), Brass);
        if (computer)
        {
            Art.P(Cube, t, new Vector3(-0.15f, 1.0f, 0.15f), new Vector3(0.6f, 0.42f, 0.4f), Art.Hex("#CFCBBF"));
            Art.P(Cube, t, new Vector3(-0.15f, 1.0f, -0.06f), new Vector3(0.46f, 0.3f, 0.01f), Art.Hex("#1E3A2E"), false, 0.5f);
            Art.P(Cube, t, new Vector3(-0.15f, 0.79f, -0.18f), new Vector3(0.5f, 0.03f, 0.18f), Art.Hex("#CFCBBF"));
        }
        else
        {
            Art.P(Cube, t, new Vector3(-0.2f, 0.78f, -0.05f), new Vector3(0.3f, 0.02f, 0.38f), new Vector3(0, -12, 0), Paper);
            Art.P(Cube, t, new Vector3(-0.15f, 0.8f, 0.0f), new Vector3(0.28f, 0.02f, 0.36f), new Vector3(0, 8, 0), Paper);
            Art.P(Cyl, t, new Vector3(0.3f, 0.82f, 0.15f), new Vector3(0.1f, 0.08f, 0.1f), Art.Hex("#E0B040"));
        }
        NewArt.Apply(t, "Desk");
        return d;
    }

    // toolbox / footlocker: returns the lid (hinged at the back)
    public static Transform Toolbox(Transform t, Color c, float w)
    {
        Art.P(Cube, t, new Vector3(0, 0.2f, 0), new Vector3(w, 0.4f, 0.45f), c, true);
        Art.P(Cube, t, new Vector3(0, 0.38f, 0), new Vector3(w - 0.08f, 0.04f, 0.37f), Dk(c, 0.4f));
        var lid = Art.Node("lid", t, new Vector3(0, 0.42f, 0.22f));
        Art.P(Cube, lid, new Vector3(0, 0, -0.22f), new Vector3(w + 0.02f, 0.06f, 0.46f), Dk(c, 0.85f));
        Art.P(Cube, lid, new Vector3(0, 0.06f, -0.22f), new Vector3(w * 0.3f, 0.04f, 0.06f), DarkMetal);
        Art.P(Cube, t, new Vector3(0, 0.25f, -0.23f), new Vector3(0.1f, 0.08f, 0.02f), Brass);
        NewArt.Apply(t, w >= 0.9f ? "Footlocker" : "Toolbox", NewArt.Fit.Stretch);
        return lid;
    }

    public static Transform Locker(Transform t, Color c)
    {
        Art.P(Cube, t, new Vector3(0, 0.95f, 0), new Vector3(0.6f, 1.9f, 0.5f), c, true);
        Art.P(Cube, t, new Vector3(0, 0.95f, -0.2f), new Vector3(0.52f, 1.8f, 0.06f), Dk(c, 0.4f));
        var d = Art.Node("door", t, new Vector3(-0.29f, 0.95f, -0.26f));
        Art.P(Cube, d, new Vector3(0.29f, 0, 0), new Vector3(0.56f, 1.84f, 0.04f), Dk(c, 1.1f));
        for (int i = 0; i < 3; i++) Art.P(Cube, d, new Vector3(0.29f, 0.7f - i * 0.06f, -0.025f), new Vector3(0.32f, 0.02f, 0.01f), Dk(c, 0.7f));
        Art.P(Cube, d, new Vector3(0.48f, 0, -0.03f), new Vector3(0.04f, 0.12f, 0.03f), Metal);
        NewArt.Apply(t, "Locker");
        return d;
    }

    public static Transform StoreShelf(Transform t, float len, int seed, bool meds)
    {
        Art.P(Cube, t, new Vector3(0, 0.8f, 0), new Vector3(len, 1.6f, 0.08f), Art.Hex("#D8D4CC"), true);
        Art.P(Cube, t, new Vector3(0, 0.08f, 0), new Vector3(len, 0.16f, 0.6f), Art.Hex("#8C99A6"));
        for (int s = -1; s <= 1; s += 2) Art.P(Cube, t, new Vector3(s * len / 2, 0.8f, 0), new Vector3(0.05f, 1.6f, 0.62f), Art.Hex("#8C99A6"));
        var drop = Art.Node("stock", t, Vector3.zero);
        for (int sh = 0; sh < 3; sh++)
        {
            float y = 0.45f + sh * 0.45f;
            Art.P(Cube, t, new Vector3(0, y, 0), new Vector3(len, 0.03f, 0.6f), Art.Hex("#B8C2CC"));
            for (float x = -len / 2 + 0.2f; x < len / 2 - 0.15f; x += 0.28f)
            {
                int i = Mathf.RoundToInt(x * 10) + sh * 3 + seed;
                if (i % 5 == 0) continue; // already looted spots
                var parent = sh == 1 && x < -len / 4 ? drop : t;
                for (int side = -1; side <= 1; side += 2)
                    Art.P(i % 3 == 0 ? Cyl : Cube, parent, new Vector3(x, y + 0.11f, side * 0.17f), i % 3 == 0 ? new Vector3(0.12f, 0.1f, 0.12f) : new Vector3(0.16f, 0.2f, 0.1f), StockColor(i, meds));
            }
        }
        NewArt.Apply(t, meds ? "MedShelf" : "ShopShelf", NewArt.Fit.Stretch);
        return drop;
    }

    static Color StockColor(int i, bool meds)
    {
        Color[] food = { Art.Hex("#E85D4A"), Art.Hex("#F5C542"), Art.Hex("#4A90E2"), Art.Hex("#5CB85C"), Art.Hex("#F08A3C"), Cream };
        Color[] med = { Color.white, Art.Hex("#7AD3FF"), Art.Hex("#E85D4A"), Art.Hex("#8FC46A"), Cream };
        var a = meds ? med : food;
        return a[((i % a.Length) + a.Length) % a.Length];
    }

    public static Transform Cooler(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 1.0f, 0.05f), new Vector3(1.1f, 2.0f, 0.6f), Art.Hex("#E6E6E6"), true);
        Art.P(Cube, t, new Vector3(0, 1.0f, -0.18f), new Vector3(0.95f, 1.8f, 0.1f), Art.Hex("#BFE3FF"), false, 0.4f); // lit inside
        for (int sh = 0; sh < 4; sh++)
            for (int i = 0; i < 5; i++)
                Art.P(Cyl, t, new Vector3(-0.36f + i * 0.18f, 0.35f + sh * 0.42f, -0.1f), new Vector3(0.1f, 0.12f, 0.1f), StockColor(i + sh, false));
        var d = Art.Node("door", t, new Vector3(0.55f, 1.0f, -0.27f));
        Art.P(Cube, d, new Vector3(-0.55f, 0, 0), new Vector3(1.08f, 1.95f, 0.04f), new Color(0.6f, 0.75f, 0.85f));
        Art.P(Cube, d, new Vector3(-0.95f, 0, -0.04f), new Vector3(0.04f, 0.6f, 0.04f), Metal);
        Art.P(Cube, t, new Vector3(0, 2.1f, -0.2f), new Vector3(1.1f, 0.2f, 0.05f), Art.Hex("#E85D4A"));
        NewArt.Apply(t, "DrinksCooler");
        return d;
    }

    public static Transform Register(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 0.5f, 0), new Vector3(1.8f, 1.0f, 0.7f), Art.Hex("#8E6640"), true);
        Art.P(Cube, t, new Vector3(0, 1.02f, 0), new Vector3(1.86f, 0.05f, 0.76f), Art.Hex("#5A4636"));
        Art.P(Cube, t, new Vector3(0.3f, 1.18f, 0.05f), new Vector3(0.45f, 0.26f, 0.4f), Art.Hex("#3D3D3D"));
        Art.P(Cube, t, new Vector3(0.3f, 1.35f, 0.15f), new Vector3(0.3f, 0.14f, 0.03f), new Vector3(-20, 0, 0), Art.Hex("#7FD67F"), false, 0.4f);
        var d = Art.Node("till", t, new Vector3(0.3f, 1.09f, -0.12f));
        Art.P(Cube, d, Vector3.zero, new Vector3(0.42f, 0.08f, 0.3f), Art.Hex("#2E2E2E"));
        Art.P(Cube, d, new Vector3(0, 0.045f, 0), new Vector3(0.36f, 0.01f, 0.24f), Art.Hex("#7FBF6A")); // bills
        Art.P(Cube, t, new Vector3(-0.5f, 1.12f, 0), new Vector3(0.4f, 0.15f, 0.3f), Art.Hex("#E0B040")); // candy rack
        NewArt.Apply(t, "CashCounter", NewArt.Fit.Stretch);
        return d;
    }

    public static Transform JarShelf(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 0.75f, 0.12f), new Vector3(1.0f, 1.5f, 0.05f), Models.DarkWood, true);
        Transform tip = null;
        for (int sh = 0; sh < 3; sh++)
        {
            float y = 0.3f + sh * 0.5f;
            Art.P(Cube, t, new Vector3(0, y, 0), new Vector3(1.0f, 0.04f, 0.3f), Models.Wood);
            for (int i = 0; i < 4; i++)
            {
                var j = Art.P(Cyl, t, new Vector3(-0.33f + i * 0.22f, y + 0.12f, 0), new Vector3(0.14f, 0.1f, 0.14f), new[] { Art.Hex("#E0314B"), Art.Hex("#F5C542"), Art.Hex("#8FC46A"), Art.Hex("#B5653C") }[(i + sh) % 4]);
                if (sh == 1 && i == 1) tip = j.transform;
            }
        }
        NewArt.Apply(t, "PantryShelf");
        return tip;
    }

    public static void Stove(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 0.4f, 0), new Vector3(0.8f, 0.8f, 0.7f), Art.Hex("#3D3D3D"), true);
        Art.P(Cube, t, new Vector3(0, 0.35f, -0.36f), new Vector3(0.4f, 0.3f, 0.02f), Art.Hex("#FF8A3D"), false, 1.2f);
        Art.P(Cube, t, new Vector3(0, 0.82f, 0), new Vector3(0.86f, 0.05f, 0.76f), Art.Hex("#2E2E2E"));
        Art.P(Cyl, t, new Vector3(-0.2f, 0.92f, 0), new Vector3(0.28f, 0.12f, 0.28f), Art.Hex("#6B6B6B")); // kettle
        Art.PointLight(t, new Vector3(0, 0.4f, -0.6f), Art.Hex("#FF9A4D"), 3f, 0.8f);
    }

    public static void BunkBed(Transform t, Color a, Color b)
    {
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(i < 2 ? -0.62f : 0.62f, 0.9f, i % 2 == 0 ? -0.95f : 0.95f), new Vector3(0.08f, 1.8f, 0.08f), DarkMetal, i == 0);
        for (int lvl = 0; lvl < 2; lvl++)
        {
            float y = 0.35f + lvl * 1.0f;
            Art.P(Cube, t, new Vector3(0, y, 0), new Vector3(1.3f, 0.08f, 2.0f), DarkMetal, lvl == 0);
            Art.P(Cube, t, new Vector3(0, y + 0.1f, 0), new Vector3(1.2f, 0.12f, 1.9f), White);
            Art.P(Cube, t, new Vector3(0, y + 0.17f, -0.2f), new Vector3(1.22f, 0.05f, 1.3f), lvl == 0 ? a : b);
            Art.P(Cube, t, new Vector3(0, y + 0.22f, 0.7f), new Vector3(0.7f, 0.1f, 0.35f), Cream);
        }
        NewArt.Apply(t, "BunkBeds");
        Art.Solid(t, new Vector3(0, 0.9f, 0), new Vector3(1.3f, 1.8f, 2.0f));
    }

    public static Transform SampleShelf(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 0.6f, 0.1f), new Vector3(1.2f, 1.2f, 0.4f), Art.Hex("#CFD6DC"), true);
        Art.P(Cube, t, new Vector3(0, 1.25f, -0.05f), new Vector3(1.24f, 0.1f, 0.55f), Art.Hex("#8C99A6"));
        var tray = Art.Node("tray", t, new Vector3(0, 0.75f, -0.15f));
        Art.P(Cube, tray, Vector3.zero, new Vector3(1.0f, 0.06f, 0.4f), Metal);
        for (int i = 0; i < 4; i++)
            Art.P(Cube, tray, new Vector3(-0.36f + i * 0.24f, 0.1f, 0), new Vector3(0.08f, 0.16f, 0.08f), new Vector3(10 * i, 45, 0), Models.Crystal, false, 1.4f);
        Art.PointLight(t, new Vector3(0, 0.9f, -0.5f), Models.Crystal, 2.5f, 0.9f);
        NewArt.Apply(t, "MedFridge");
        return tray;
    }

    public static void Debris(Transform room, int seed, float ix, float iz)
    {
        var rng = new System.Random(seed * 31 + 7);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        for (int i = 0; i < 5; i++) // papers
            Art.P(Cube, room, new Vector3(R(-ix + 0.4f, ix - 0.4f), 0.05f, R(-iz + 0.4f, iz - 0.4f)), new Vector3(0.22f, 0.005f, 0.3f), new Vector3(0, R(0, 180), 0), Paper);
        for (int i = 0; i < 2; i++) // broken planks / ceiling bits
            Art.P(Cube, room, new Vector3(R(-ix + 0.6f, ix - 0.6f), 0.06f, R(-iz + 0.6f, iz - 0.6f)), new Vector3(0.9f, 0.05f, 0.14f), new Vector3(0, R(0, 180), R(-6, 6)), Plank);
        Art.P(Cube, room, new Vector3(R(-ix + 0.5f, ix - 0.5f), 0.05f, R(-iz + 0.5f, iz - 0.5f)), new Vector3(0.5f, 0.02f, 0.5f), new Vector3(0, R(0, 90), 0), Art.Hex("#6F8F3A")); // moss patch
    }

    static void Toy(Transform t, int seed)
    {
        Art.P(Sphere, t, new Vector3(0, 0.12f, 0), Vector3.one * 0.24f, Art.Hex("#E85D4A"));
        Art.P(Cube, t, new Vector3(0.4f, 0.08f, 0.2f), new Vector3(0.16f, 0.16f, 0.16f), new Vector3(0, 30, 0), Art.Hex("#4A90E2"));
        Art.P(Cube, t, new Vector3(0.52f, 0.08f, 0.0f), new Vector3(0.16f, 0.16f, 0.16f), new Vector3(0, 10, 0), Art.Hex("#F5C542"));
    }

    // ---------------------------------------------------------------- yard stuff
    public static void Mailbox(Transform p, Vector3 pos, int index)
    {
        var t = Art.Node("Mailbox", p, pos);
        Art.P(Cube, t, new Vector3(0, 0.5f, 0), new Vector3(0.1f, 1.0f, 0.1f), Models.Wood);
        Art.P(Cube, t, new Vector3(0, 1.1f, 0), new Vector3(0.32f, 0.3f, 0.5f), new[] { Art.Hex("#3E6E8E"), Art.Hex("#B5533C"), Art.Hex("#5E8E4E"), DarkMetal }[index % 4]);
        Art.P(Cube, t, new Vector3(0.18f, 1.25f, 0.1f), new Vector3(0.03f, 0.25f, 0.06f), Art.Hex("#E85D4A"));
        NewArt.Apply(t, "Mailbox");
    }

    public static void Bush(Transform p, Vector3 pos, float size)
    {
        var t = Art.Node("Bush", p, pos);
        Art.P(Sphere, t, new Vector3(0, 0.35f * size, 0), new Vector3(1.2f, 0.85f, 1.1f) * size, Art.Hex("#5FA04A"));
        Art.P(Sphere, t, new Vector3(0.35f * size, 0.5f * size, 0.1f), Vector3.one * 0.6f * size, Models.Leaf2);
    }

    public static void Doghouse(Transform p, Vector3 pos, float rot)
    {
        var t = Art.Node("Doghouse", p, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cube, t, new Vector3(0, 0.4f, 0), new Vector3(0.9f, 0.8f, 1.1f), Art.Hex("#C9955B"), true);
        Art.P(Cube, t, new Vector3(-0.28f, 0.95f, 0), new Vector3(0.7f, 0.08f, 1.25f), new Vector3(0, 0, 35), Art.Hex("#8E4B3A"));
        Art.P(Cube, t, new Vector3(0.28f, 0.95f, 0), new Vector3(0.7f, 0.08f, 1.25f), new Vector3(0, 0, -35), Art.Hex("#8E4B3A"));
        Art.P(Cube, t, new Vector3(0, 0.3f, -0.56f), new Vector3(0.4f, 0.5f, 0.02f), Art.Hex("#2E2018"));
        Art.P(Cube, t, new Vector3(0, 0.72f, -0.57f), new Vector3(0.5f, 0.12f, 0.02f), Cream); // "BISCUIT" sign
        Art.P(Cyl, t, new Vector3(0.6f, 0.04f, -0.6f), new Vector3(0.3f, 0.04f, 0.3f), Art.Hex("#E85D4A")); // bowl
        NewArt.Apply(t, "Doghouse");
    }

    public static void TrashCans(Transform p, Vector3 pos)
    {
        var t = Art.Node("Bins", p, pos);
        Art.P(Cyl, t, new Vector3(0, 0.45f, 0), new Vector3(0.55f, 0.45f, 0.55f), Art.Hex("#5E6B5E"), true);
        Art.P(Cyl, t, new Vector3(0, 0.92f, 0), new Vector3(0.6f, 0.03f, 0.6f), Art.Hex("#4A554A"));
        Art.P(Cyl, t, new Vector3(0.7f, 0.25f, 0.1f), new Vector3(0.5f, 0.42f, 0.5f), new Vector3(0, 0, 90), Art.Hex("#3E6E8E"));
        Art.P(Cube, t, new Vector3(1.2f, 0.06f, 0.2f), new Vector3(0.4f, 0.12f, 0.3f), new Vector3(0, 20, 0), Paper);
    }

    public static void Swing(Transform p, Vector3 pos)
    {
        var t = Art.Node("Swing", p, pos);
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, t, new Vector3(s * 0.9f, 1.0f, -0.35f), new Vector3(0.08f, 2.1f, 0.08f), new Vector3(-12, 0, 0), Art.Hex("#E85D4A"));
            Art.P(Cube, t, new Vector3(s * 0.9f, 1.0f, 0.35f), new Vector3(0.08f, 2.1f, 0.08f), new Vector3(12, 0, 0), Art.Hex("#E85D4A"));
        }
        Art.P(Cube, t, new Vector3(0, 2.05f, 0), new Vector3(1.9f, 0.08f, 0.08f), Art.Hex("#C0504D"));
        for (int s = -1; s <= 1; s += 2) Art.P(Cube, t, new Vector3(s * 0.22f, 1.3f, 0), new Vector3(0.02f, 1.5f, 0.02f), DarkMetal);
        Art.P(Cube, t, new Vector3(0, 0.55f, 0), new Vector3(0.55f, 0.05f, 0.22f), Art.Hex("#F5C542"));
        NewArt.Apply(t, "Backyard");
    }

    public static void Bike(Transform p, Vector3 pos, float rot)
    {
        var t = Art.Node("Bike", p, pos);
        t.localEulerAngles = new Vector3(0, rot, 80);
        t.localPosition = pos + Vector3.up * 0.06f;
        Art.P(Cyl, t, new Vector3(0, 0, -0.5f), new Vector3(0.6f, 0.02f, 0.6f), new Vector3(0, 0, 90), Art.Hex("#262626"));
        Art.P(Cyl, t, new Vector3(0, 0, 0.5f), new Vector3(0.6f, 0.02f, 0.6f), new Vector3(0, 0, 90), Art.Hex("#262626"));
        Art.P(Cube, t, new Vector3(0, 0.25f, 0), new Vector3(0.05f, 0.05f, 0.9f), Art.Hex("#4A90E2"));
        Art.P(Cube, t, new Vector3(0, 0.15f, 0.1f), new Vector3(0.05f, 0.35f, 0.05f), new Vector3(30, 0, 0), Art.Hex("#4A90E2"));
    }
}
