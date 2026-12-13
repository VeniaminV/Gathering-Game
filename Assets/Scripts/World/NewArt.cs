using System.Collections.Generic;
using UnityEngine;

// v0.25: the 3D models (Assets/Resources/Models/<key>.fbx). v0.39: most world objects are now flat-coloured low-poly
// models built in Blender from code (docs/tools/lowpoly), painted with a palette texture (Textures/<key>.png);
// characters, creatures, pines, hills and the workshop are still the CellCog ones. A model replaces the blocky version of the same
// thing: it's sized and placed like the blocks were, and the blocks are hidden. Their colliders stay, so gameplay
// doesn't change. Anything without a model yet keeps its blocks. Settings > "3D models" switches back to blocks.
public static partial class NewArt
{
    public enum Fit { Height, Longest, Stretch }
    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
    public static List<(string key, Vector3 blocks, Vector3 model)> StretchLog; // tests: what got stretched to what
    public static readonly Dictionary<string, int> Placed = new Dictionary<string, int>(); // how many of each are in the world

    // if a model faces the wrong way in game, turn it here (degrees around up)
    static readonly Dictionary<string, float> Yaw = new Dictionary<string, float>
    {
        // v0.41: the low-poly models have their front (door, firebox, counter) on +z; these blocks had theirs on -z,
        // so the model showed its back to the path / camera
        ["Farmhouse"] = 180f, ["Hospital"] = 180f, ["Lighthouse"] = 180f, ["GasStation"] = 180f, ["Container"] = 180f, ["RadioStation"] = 180f,
    };
    public static float YawOf(string key) => Yaw.TryGetValue(key, out var y) ? y : 0f; // (tests)
    // v0.31 playtest: these keep their blocks (the model didn't work out: power poles came with loose cut wires and no
    // line between them, the oak/apple trees were blobby)
    static readonly HashSet<string> Blocky = new HashSet<string> { "PowerPole", "OakTree", "AppleTree", "DeadTree", "Shed", "Workbench", "WorkbenchLv2", "WorkbenchLv3",
        "HouseRuined", "HouseRebuilt", "HouseUpgraded", "MallFront" }; // v0.36: camp houses and the Mall back to the old style // v0.34: dead trees came with a sandy mound; the shed + workbench looked better old
    // models that come out too big or small next to everything else (none right now)
    static readonly Dictionary<string, float> Size = new Dictionary<string, float>();
    // v0.31: variety for the things there are hundreds of. Picked from where it stands (so it's the same every time):
    // a different model, a recoloured texture (Textures/<key>_1, _2...), a mirror image, its own turn and size
    static readonly Dictionary<string, string[]> Swap = new Dictionary<string, string[]>
    {
        ["StoneNode"] = new[] { "StoneNode", "StoneNode", "RockCluster", "MossBoulder" },
    };
    static readonly Dictionary<string, int> Skins = new Dictionary<string, int>
    {
        ["ScrapPile"] = 3, ["StoneNode"] = 3, ["RockCluster"] = 2, ["FiberBush"] = 2, ["BerryBush"] = 2, ["PineTree"] = 2, ["Rubble"] = 2,
    };
    static readonly HashSet<string> Roundish = new HashSet<string> { "ScrapPile", "StoneNode", "RockCluster", "MossBoulder", "FiberBush", "BerryBush", "Rubble", "PineTree" };
    static float Spot(Vector3 p, float salt) { float v = Mathf.Sin(p.x * 12.9898f + p.z * 78.233f + salt * 37.719f) * 43758.5453f; return v - Mathf.Floor(v); }

    // v0.31: long furniture gets two (or more) of the model side by side instead of one stretched wide
    static readonly HashSet<string> Tile = new HashSet<string> { "ShopShelf", "MedShelf", "KitchenCabinet", "PantryShelf", "Bookshelf" };

    public static GameObject Get(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (!cache.TryGetValue(key, out var p))
        {
            p = Resources.Load<GameObject>("Models/" + key);
            // the same tree hundreds of times: let the GPU draw copies in one go
            if (p != null) foreach (var r in p.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null) m.enableInstancing = true;
            cache[key] = p;
        }
        return p;
    }

    // v0.29: the colour. Each model file carries its texture, but under a name with no file type ("Image_0"), so Unity
    // couldn't load it and every model came out white. The textures now sit next to the models as
    // Models/Textures/<key>.jpg, and every copy of a model is painted with its own one here.
    // v0.39: the low-poly models have no texture of their own: they're coloured through one shared palette
    // (Textures/Palette.png), so they all share one material and Unity can batch them together.
    static readonly Dictionary<string, Material> paint = new Dictionary<string, Material>();
    static readonly Dictionary<Texture2D, Material> byTex = new Dictionary<Texture2D, Material>();
    public static Material Paint(string key, Material like)
    {
        if (paint.TryGetValue(key, out var mat)) return mat;
        var tex = Resources.Load<Texture2D>("Models/Textures/" + key);
        if (tex == null && Get(key) != null && !key.Contains("_")) tex = Resources.Load<Texture2D>("Models/Textures/Palette");
        if (tex != null && byTex.TryGetValue(tex, out var shared)) { paint[key] = shared; return shared; }
        if (tex != null)
        {
            var sh = Shader.Find("SurvivalCraft/Model"); // matte, two-sided (Resources/Shaders/Model.shader)
            mat = sh != null && sh.isSupported ? new Material(sh) : like != null ? new Material(like) : new Material(Shader.Find("Standard"));
            mat.name = key + " (painted)";
            mat.mainTexture = tex;
            mat.color = Color.white;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.12f); // matte, like the rest of the game
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            byTex[tex] = mat;
        }
        paint[key] = mat;
        return mat;
    }

    static void PaintAll(Transform m, string key, string fallback = null)
    {
        foreach (var r in m.GetComponentsInChildren<Renderer>(true))
        {
            var mat = Paint(key, r.sharedMaterial) ?? (fallback != null ? Paint(fallback, r.sharedMaterial) : null);
            if (mat == null) return;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats.Length > 0 ? mats : new[] { mat };
        }
    }

    // how the model sits before sizing: the import's own turn, straightened (v0.29), plus any hand fix from Yaw
    static Quaternion BaseTurn(string key) =>
        Quaternion.Euler(0, (Yaw.TryGetValue(key, out var y) ? y : 0) + (Straighten.TryGetValue(key, out var s) ? s : 0), 0) * Get(key).transform.localRotation;

    public static Transform Wrap(Transform t, string key, Fit fit = Fit.Height) { Apply(t, key, fit); return t; }

    public static bool Has(string key) => Settings.NewModels && !Blocky.Contains(key) && Get(key) != null;

    // swap the blocks under root for the model. follow: what the model hangs off (say a character's body, so it bobs
    // and turns with it). Returns the model, or null if there isn't one (the blocks stay).
    public static Transform Apply(Transform root, string key, Fit fit = Fit.Height, Transform follow = null, float scale = 1f, bool align = false, bool forward = false)
    {
        if (root == null || !Has(key)) return null;
        var at = root.position;
        // the mossy/plain rock mix only in the green zones (not the snow, the Hollow or caves)
        if (Swap.TryGetValue(key, out var pick) && at.z < 210f && Mathf.Abs(at.x) < 150f) { var k2 = pick[Mathf.Min(pick.Length - 1, (int)(Spot(at, 1) * pick.Length))]; if (Has(k2)) key = k2; }
        string skin = key;
        if (Skins.TryGetValue(key, out var nskin) && nskin > 1) { int v = Mathf.Min(nskin - 1, (int)(Spot(at, 2) * nskin)); if (v > 0) skin = key + "_" + v; }
        bool vary = Roundish.Contains(key) && follow == null;
        if (vary) scale *= 0.88f + 0.27f * Spot(at, 3);
        Placed[key] = Placed.TryGetValue(key, out var n0) ? n0 + 1 : 1;
        if (Size.TryGetValue(key, out var sz)) scale *= sz;
        var olds = new List<Renderer>();
        foreach (var r in root.GetComponentsInChildren<Renderer>()) if (r.enabled && r.GetComponent<MeshFilter>() != null) olds.Add(r);
        if (olds.Count == 0) return null;
        var ob = LocalBounds(root, olds);
        if (ob.size.sqrMagnitude < 1e-6f) return null;
        foreach (var r in olds) r.enabled = false;

        // characters hang off a "puppet" node at their feet (v0.31): it acts out walks, wind-ups, hits and flinches.
        // It sits under the root, not under the old body cube, whose odd scale used to squash the model out of shape.
        Puppet pup = null;
        if (follow != null)
        {
            var pv = Art.Node("puppet", root, Vector3.zero);
            pup = pv.gameObject.AddComponent<Puppet>();
            pup.follow = follow;
            pup.size = ob.size.y;
        }
        var m = Object.Instantiate(Get(key), pup != null ? pup.transform : root, false).transform;
        m.name = "model " + key;
        m.localPosition = Vector3.zero;
        m.localRotation = BaseTurn(key);
        if (vary) m.localRotation = Quaternion.Euler(0, Spot(at, 4) * 360f, 0) * m.localRotation;
        PaintAll(m, skin, key);
        m.localScale = Vector3.one;
        var parts = new List<Renderer>(m.GetComponentsInChildren<Renderer>());
        foreach (var c in m.GetComponentsInChildren<Collider>()) c.enabled = false; // the blocks' colliders do the work
        var mb = LocalBounds(root, parts);
        if (mb.size.sqrMagnitude < 1e-6f) return m;

        // held things (v0.27): the models are stood upright with the handle at the bottom, so tip them forward:
        // handle in the hand, blade / head / muzzle pointing where the blocky one did (+z)
        if (forward)
        {
            m.localRotation = Quaternion.Euler(90f, 0, 0) * m.localRotation;
            mb = LocalBounds(root, parts);
        }
        // held things: lay the model's long side along the blocky one's (a sword along the arm, not up in the air)
        else if (align)
        {
            int ao = Longest(ob.size), am = Longest(mb.size);
            if (ao != am)
            {
                var axis = Vector3.zero; axis[3 - ao - am] = 1f;
                m.localRotation = Quaternion.AngleAxis(90f, axis) * m.localRotation;
                mb = LocalBounds(root, parts);
            }
        }
        // v0.41: some low-poly models are built partly sunk into the ground (foundations, the bottoms of rocks and
        // scrap piles, dock pilings). Stand those on their own ground line (the model's origin), not on their lowest
        // point, or they hover with the buried part showing. (The CellCog models all have their base at the origin.)
        bool grounded = !forward && !align && pup == null;
        float Ground(Bounds b)
        {
            if (!grounded) return b.min.y;
            float g = root.InverseTransformPoint(m.position).y;
            return g > b.min.y + 0.01f && g < b.max.y - 0.01f ? g : b.min.y;
        }
        if (fit == Fit.Stretch)
        {
            StretchLog?.Add((key, ob.size, new Vector3(mb.size.x, mb.max.y - Ground(mb), mb.size.z)));
            // logs, containers, buildings that come in many sizes: match the blocks' box on every axis
            var hold = Art.Node("model " + key, m.parent, m.localPosition);
            m.SetParent(hold, true);
            m.name = "mesh";
            var ss = new Vector3(ob.size.x / Mathf.Max(mb.size.x, 1e-4f), ob.size.y / Mathf.Max(mb.max.y - Ground(mb), 1e-4f), ob.size.z / Mathf.Max(mb.size.z, 1e-4f));
            int n = Tile.Contains(key) ? Mathf.Clamp(Mathf.RoundToInt(ss.x / ((ss.y + ss.z) / 2f)), 1, 4) : 1;
            if (n > 1)
            {
                // copies side by side along x, each sized like one
                float step = mb.size.x;
                m.localPosition += new Vector3(-step * (n - 1) / 2f, 0, 0);
                for (int i = 1; i < n; i++)
                {
                    var c = Object.Instantiate(m.gameObject, hold, true).transform;
                    c.localPosition = m.localPosition + new Vector3(step * i, 0, 0);
                    parts.AddRange(c.GetComponentsInChildren<Renderer>());
                }
                ss.x /= n;
            }
            hold.localScale = Vector3.Scale(ss, Vector3.one * scale);
            mb = LocalBounds(root, parts);
            hold.position += root.TransformVector(new Vector3(ob.center.x - mb.center.x, ob.min.y - Ground(mb), ob.center.z - mb.center.z));
            return hold;
        }
        float s = fit == Fit.Height ? ob.size.y / Mathf.Max(mb.max.y - Ground(mb), 1e-4f) : ob.size[Longest(ob.size)] / mb.size[Longest(mb.size)];
        if (fit == Fit.Height)
        {
            // don't let a wide model spill far past the blocks' footprint
            float wide = Mathf.Max(ob.size.x, ob.size.z) * 1.6f, mw = Mathf.Max(mb.size.x, mb.size.z) * s;
            if (mw > wide && mw > 0) s *= wide / mw;
        }
        m.localScale = Vector3.one * s * scale;
        if (vary && Spot(at, 5) < 0.5f) m.localScale = Vector3.Scale(m.localScale, new Vector3(-1, 1, 1)); // mirror image (the shader draws both sides)
        mb = LocalBounds(root, parts);
        // stand it where the blocks stood: same middle, same bottom
        var shift = new Vector3(ob.center.x - mb.center.x, ob.min.y - Ground(mb), ob.center.z - mb.center.z);
        if (align) shift.y = ob.center.y - mb.center.y;
        m.position += root.TransformVector(shift);
        if (pup != null) pup.limbs = Limbs.Attach(m, pup.transform, root); // v0.44: models with a skeleton get arms and legs
        return m;
    }

    // v0.41: stand a model (Apply's result) with its lowest point at height y in root's space
    public static void Floor(Transform root, Transform m, float y = 0f)
    {
        if (root == null || m == null) return;
        var bb = LocalBounds(root, new List<Renderer>(m.GetComponentsInChildren<Renderer>()));
        m.position += root.TransformVector(new Vector3(0, y - bb.min.y, 0));
    }

    // a model in a box (center = middle of its base, local to parent), for things with no blocks of their own
    // to stand in for: tiled fence pieces, hills past the edge. null if there's no model
    public static Transform Box(Transform parent, string key, Vector3 baseCenter, Vector3 size, float yaw, Fit fit = Fit.Stretch, bool align = false)
    {
        if (parent == null || !Has(key)) return null;
        var t = Art.Node("box " + key, parent, baseCenter);
        t.localEulerAngles = new Vector3(0, yaw, 0);
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(t, false);
        g.transform.localPosition = new Vector3(0, size.y / 2, 0);
        g.transform.localScale = size;
        var m = Apply(t, key, fit, align: align);
        Object.DestroyImmediate(g);
        if (m == null) { Object.DestroyImmediate(t.gameObject); return null; }
        return t;
    }

    // hide the blocks under t that were there before a model went in (for builders that add models piece by piece)
    public static void Hide(List<Renderer> rs) { foreach (var r in rs) if (r != null) r.enabled = false; }
    public static List<Renderer> Shown(Transform t)
    {
        var l = new List<Renderer>();
        foreach (var r in t.GetComponentsInChildren<Renderer>()) if (r.enabled) l.Add(r);
        return l;
    }

    // level-up looks: the level-2/3 model goes in the lv2/lv3 node (shown with it) at the level-1 model's size,
    // and LevelSwap keeps only the highest one showing. The lv2/lv3 block bits stay hidden behind the model
    public static void Levels(Transform built, string baseKey, Transform l2, string key2, Transform l3, string key3)
    {
        var bm = built == null ? null : built.Find("model " + baseKey);
        if (bm == null) return;
        var brs = new List<Renderer>(bm.GetComponentsInChildren<Renderer>(true));
        var b = LocalBounds(built, brs);
        Transform m2 = null, m3 = null;
        foreach (var (l, key) in new[] { (l2, key2), (l3, key3) })
        {
            if (l == null || key == null || !Has(key)) continue;
            var olds = Shown(l);
            var m = Box(l, key, new Vector3(b.center.x, b.min.y, b.center.z), b.size, 0, Fit.Height);
            if (m == null) continue;
            Hide(olds);
            if (l == l2) m2 = m; else m3 = m;
        }
        if (m2 == null && m3 == null) return;
        var ls = built.gameObject.AddComponent<LevelSwap>();
        ls.Set(brs, m2, m3);
    }

    public static Transform Child(Transform m, string name)
    {
        if (m == null) return null;
        foreach (var t in m.GetComponentsInChildren<Transform>(true)) if (t != m && t.name.ToLower().StartsWith(name)) return t;
        return null;
    }

    static int Longest(Vector3 v) => v.x >= v.y && v.x >= v.z ? 0 : v.y >= v.z ? 1 : 2;

    // v0.26 walk-in buildings. The model is only the outside: its walls are lined up with the room's walls, so you
    // walk in through the real doorway and the model gets out of the way (see Exterior).
    // measured on each model, in its own units (door side = +z, middle of the bounds = 0):
    // h = full height, w/d = wall box, cx/cz = middle of the wall box, eave = top of the walls, chimney = top of it
    class Shape { public float h, w, d, cx, cz, eave; public Vector3 chimney; }
    static readonly Dictionary<string, Shape> Shapes = new Dictionary<string, Shape>
    {
        ["HouseRuined"] = new Shape { h = 4.0f, w = 4.16f, d = 3.2f, cx = 0.12f, cz = -0.2f, eave = 2.0f },
        ["HouseRebuilt"] = new Shape { h = 4.0f, w = 3.7f, d = 2.7f, cx = 0f, cz = -0.15f, eave = 1.95f, chimney = new Vector3(1.09f, 4.0f, -0.67f) },
        // v0.39: the low-poly cabins
        ["RangerCabin"] = new Shape { h = 3.65f, w = 4.2f, d = 3.95f, cx = 0f, cz = -0.161f, eave = 2.1f, chimney = new Vector3(-1.30f, 3.57f, -1.06f) },
        ["HunterCabin"] = new Shape { h = 4.05f, w = 4.45f, d = 4.6f, cx = 0f, cz = -0.075f, eave = 2.3f, chimney = new Vector3(1.40f, 3.95f, -1.28f) },
        // v0.31: the porch counts as part of the house (it spilled ~3 m onto the path): back wall to just short of the porch's front
        ["HouseUpgraded"] = new Shape { h = 4.5f, w = 4.2f, d = 4.07f, cx = 0.1f, cz = 0.035f, eave = 2.0f, chimney = new Vector3(1.85f, 4.5f, -1.38f) },
    };

    // stands the model on parent's floor with its walls on a w x d box (height h up to the eaves), door toward
    // parent's +z turned by yaw. Returns the holder (null if there's no model). chimney: where its smoke goes (world)
    public static Transform Footprint(Transform parent, string key, float w, float d, float h, float yaw, out Vector3 chimney)
    {
        chimney = Vector3.zero;
        if (parent == null || !Has(key)) return null;
        Placed[key] = Placed.TryGetValue(key, out var n0) ? n0 + 1 : 1;
        var hold = Art.Node("model " + key, parent, Vector3.zero);
        hold.localEulerAngles = new Vector3(0, yaw, 0);
        var m = Object.Instantiate(Get(key), hold, false).transform;
        m.localPosition = Vector3.zero;
        m.localRotation = Get(key).transform.localRotation; // walk-in shapes were measured on the model as it comes
        PaintAll(m, key);
        foreach (var c in m.GetComponentsInChildren<Collider>()) c.enabled = false;
        var parts = new List<Renderer>(m.GetComponentsInChildren<Renderer>());
        var b = LocalBounds(hold, parts);
        if (b.size.y < 1e-4f) return hold;
        Shapes.TryGetValue(key, out var s);
        if (s == null) s = new Shape { h = b.size.y, w = b.size.x * 0.85f, d = b.size.z * 0.85f, eave = b.size.y * 0.5f }; // roofs stick out ~15%
        float u = b.size.y / s.h;
        var mid = new Vector3(b.center.x + s.cx * u, b.min.y, b.center.z + s.cz * u);
        m.localPosition = -mid;
        hold.localScale = new Vector3(w / (s.w * u), h / (s.eave * u), d / (s.d * u));
        if (s.chimney != Vector3.zero)
            chimney = hold.TransformPoint(new Vector3((s.chimney.x - s.cx) * u, s.chimney.y * u, (s.chimney.z - s.cz) * u));
        return hold;
    }

    // a walk-in building (Shell) gets a model outside. looks: key + when it shows (first match wins, null = always).
    // hideToo: extra blocky bits that belong to the outside (a porch), but not anything named "cot" (it's in the room)
    public static Exterior Outside(WalkIn walk, Shell s, Transform hideToo, params (string key, System.Func<bool> when)[] looks)
    {
        if (walk == null || s == null) return null;
        Exterior ex = null;
        foreach (var (key, when) in looks)
        {
            // the shell's front (door) is -z
            var hold = Footprint(s.root, key, s.W, s.D, s.H, 180f, out var chim);
            if (hold == null) continue;
            if (ex == null) ex = s.root.gameObject.AddComponent<Exterior>();
            ex.Add(hold, when, chim);
            if (walk.fader != null) walk.fader.Add(hold); // fades when it's between the camera and you
        }
        if (ex == null) return null;
        ex.walk = walk;
        var smoke = s.root.Find("smoke");
        foreach (var r in s.root.GetComponentsInChildren<Renderer>(true))
        {
            if (Under(r.transform, "model ", s.root) || r.transform.IsChildOf(s.yard) || (smoke != null && r.transform.IsChildOf(smoke))) continue; // the yard stays
            if (r.enabled) ex.blocks.Add(r);
        }
        if (hideToo != null)
            foreach (var r in hideToo.GetComponentsInChildren<Renderer>(true))
                if (r.enabled && !Under(r.transform, "cot", hideToo)) ex.blocks.Add(r);
        ex.smoke = smoke;
        return ex;
    }

    static bool Under(Transform t, string prefix, Transform stop)
    {
        for (; t != null && t != stop; t = t.parent) if (t.name.StartsWith(prefix)) return true;
        return false;
    }

    // bounds of some renderers in root's own space (so a turned or tilted root doesn't throw the sizes off)
    public static Bounds LocalBounds(Transform root, List<Renderer> rs)
    {
        bool any = false; var b = new Bounds();
        foreach (var r in rs)
        {
            // v0.44: the characters are skinned now (no MeshFilter): their mesh, as it stands in the bind pose
            var mf = r.GetComponent<MeshFilter>();
            var mesh = mf != null ? mf.sharedMesh : r is SkinnedMeshRenderer sk ? sk.sharedMesh : null;
            if (mesh == null) continue;
            var mbnd = mesh.bounds;
            for (int k = 0; k < 8; k++)
            {
                var c = mbnd.center + Vector3.Scale(mbnd.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                var p = root.InverseTransformPoint(r.transform.TransformPoint(c));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }
}

// v0.26: a walk-in building seen from outside is its CellCog model. Step through the door and the model goes away,
// the blocky room (walls, roof, furniture) comes back with its roof and upper walls faded like before.
// Colliders are the room's own the whole time, so walking in and out doesn't change.
public class Exterior : MonoBehaviour
{
    class Look { public Transform t; public Renderer[] rs; public System.Func<bool> when; public Vector3 smoke; }

    public WalkIn walk;
    public Transform smoke;
    public readonly List<Renderer> blocks = new List<Renderer>();
    readonly List<Look> looks = new List<Look>();
    Look shown;
    bool started, wasInside;
    Vector3 smokeHome;

    public void Add(Transform hold, System.Func<bool> when, Vector3 chimney)
    {
        looks.Add(new Look { t = hold, rs = hold.GetComponentsInChildren<Renderer>(true), when = when, smoke = chimney });
    }

    public bool ShowingModel => shown != null;

    void LateUpdate()
    {
        bool inside = walk != null && walk.PlayerInside;
        Look want = null;
        if (!inside) foreach (var l in looks) if (l.when == null || l.when()) { want = l; break; }
        if (started && want == shown && inside == wasInside) return;
        if (!started && smoke != null) smokeHome = smoke.localPosition;
        bool entered = started && inside && !wasInside;
        started = true; wasInside = inside; shown = want;
        foreach (var l in looks) foreach (var r in l.rs) if (r != null) r.enabled = l == want;
        foreach (var r in blocks) if (r != null) r.enabled = want == null;
        if (smoke != null)
        {
            if (want != null && want.smoke != Vector3.zero) smoke.position = want.smoke;
            else smoke.localPosition = smokeHome;
        }
        // no pop of a solid blocky house on the way in: the roof starts see-through
        if (entered && walk.fader != null) walk.fader.SnapInside();
    }
}

// keeps one level's model showing: level 3 over level 2 over level 1 (v0.27)
public class LevelSwap : MonoBehaviour
{
    List<Renderer> b1, b2 = new List<Renderer>(), b3 = new List<Renderer>();
    Transform m2, m3;
    int shown = -1;

    public void Set(List<Renderer> lv1, Transform lv2, Transform lv3)
    {
        b1 = lv1; m2 = lv2; m3 = lv3;
        if (m2 != null) b2.AddRange(m2.GetComponentsInChildren<Renderer>(true));
        if (m3 != null) b3.AddRange(m3.GetComponentsInChildren<Renderer>(true));
    }

    void LateUpdate()
    {
        int want = m3 != null && m3.gameObject.activeInHierarchy ? 3 : m2 != null && m2.gameObject.activeInHierarchy ? 2 : 1;
        if (want == shown) return;
        shown = want;
        foreach (var r in b1) if (r != null) r.enabled = want == 1;
        foreach (var r in b2) if (r != null) r.enabled = want == 2;
        foreach (var r in b3) if (r != null) r.enabled = want == 3;
    }
}
