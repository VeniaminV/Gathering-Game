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
