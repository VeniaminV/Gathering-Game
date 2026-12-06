using System.Collections.Generic;
using UnityEngine;

// v0.25: the CellCog 3D models (Assets/Resources/Models/<key>.fbx). A model replaces the blocky version of the same
// thing: it's sized and placed like the blocks were, and the blocks are hidden. Their colliders stay, so gameplay
// doesn't change. Anything without a model yet keeps its blocks. Settings > "3D models" switches back to blocks.
public static class NewArt
{
    public enum Fit { Height, Longest }
    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
    public static readonly Dictionary<string, int> Placed = new Dictionary<string, int>(); // how many of each are in the world

    // if a model faces the wrong way in game, turn it here (degrees around up)
    static readonly Dictionary<string, float> Yaw = new Dictionary<string, float>();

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

    public static Transform Wrap(Transform t, string key, Fit fit = Fit.Height) { Apply(t, key, fit); return t; }

    public static bool Has(string key) => Settings.NewModels && Get(key) != null;

    // swap the blocks under root for the model. follow: what the model hangs off (say a character's body, so it bobs
    // and turns with it). Returns the model, or null if there isn't one (the blocks stay).
    public static Transform Apply(Transform root, string key, Fit fit = Fit.Height, Transform follow = null, float scale = 1f, bool align = false)
    {
        if (root == null || !Has(key)) return null;
        Placed[key] = Placed.TryGetValue(key, out var n0) ? n0 + 1 : 1;
        var olds = new List<Renderer>();
        foreach (var r in root.GetComponentsInChildren<Renderer>()) if (r.enabled && r.GetComponent<MeshFilter>() != null) olds.Add(r);
        if (olds.Count == 0) return null;
        var ob = LocalBounds(root, olds);
        if (ob.size.sqrMagnitude < 1e-6f) return null;
        foreach (var r in olds) r.enabled = false;

        var m = Object.Instantiate(Get(key), follow != null ? follow : root, false).transform;
        m.name = "model " + key;
        m.localPosition = Vector3.zero;
        // keep the import's own root turn (Blender FBX files can come in turned 90°), then any fix from the Yaw table
        m.localRotation = Quaternion.Euler(0, Yaw.TryGetValue(key, out var y) ? y : 0, 0) * Get(key).transform.localRotation;
        m.localScale = Vector3.one;
        var parts = new List<Renderer>(m.GetComponentsInChildren<Renderer>());
        foreach (var c in m.GetComponentsInChildren<Collider>()) c.enabled = false; // the blocks' colliders do the work
        var mb = LocalBounds(root, parts);
        if (mb.size.sqrMagnitude < 1e-6f) return m;

        // held things: lay the model's long side along the blocky one's (a sword along the arm, not up in the air)
        if (align)
        {
            int ao = Longest(ob.size), am = Longest(mb.size);
            if (ao != am)
            {
                var axis = Vector3.zero; axis[3 - ao - am] = 1f;
                m.localRotation = Quaternion.AngleAxis(90f, axis) * m.localRotation;
                mb = LocalBounds(root, parts);
            }
        }
        float s = fit == Fit.Height ? ob.size.y / mb.size.y : ob.size[Longest(ob.size)] / mb.size[Longest(mb.size)];
        if (fit == Fit.Height)
        {
            // don't let a wide model spill far past the blocks' footprint
            float wide = Mathf.Max(ob.size.x, ob.size.z) * 1.6f, mw = Mathf.Max(mb.size.x, mb.size.z) * s;
            if (mw > wide && mw > 0) s *= wide / mw;
        }
        m.localScale = Vector3.one * s * scale;
        mb = LocalBounds(root, parts);
        // stand it where the blocks stood: same middle, same bottom
        var shift = new Vector3(ob.center.x - mb.center.x, ob.min.y - mb.min.y, ob.center.z - mb.center.z);
        if (align) shift.y = ob.center.y - mb.center.y;
        m.position += root.TransformVector(shift);
        return m;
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
        ["HouseUpgraded"] = new Shape { h = 4.5f, w = 4.2f, d = 3.0f, cx = 0.1f, cz = -0.5f, eave = 2.0f, chimney = new Vector3(1.85f, 4.5f, -1.38f) },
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
        m.localRotation = Get(key).transform.localRotation;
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
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var mbnd = mf.sharedMesh.bounds;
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
