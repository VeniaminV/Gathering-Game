using System.Collections.Generic;
using UnityEngine;

// all the chunky low-poly looking stuff, built out of cubes/spheres/cylinders
public static class Models
{
    const PrimitiveType Cube = PrimitiveType.Cube, Sphere = PrimitiveType.Sphere, Cyl = PrimitiveType.Cylinder;

    public static readonly Color[] Skins = { Art.Hex("#F5CFA8"), Art.Hex("#E0AC78"), Art.Hex("#B57A4A"), Art.Hex("#7A4E2E") };
    public static readonly Color[] Shirts = { Art.Hex("#E85D4A"), Art.Hex("#4A90E2"), Art.Hex("#5CB85C"), Art.Hex("#F5C542"), Art.Hex("#F08A3C"), Art.Hex("#9B6BD6"), Art.Hex("#FFD700") };
    public static readonly Color[] Pants = { Art.Hex("#3B4A6B"), Art.Hex("#5A4636"), Art.Hex("#2F2F2F"), Art.Hex("#6B7F4A") };
    public static readonly Color[] Hairs = { Art.Hex("#3A2A1E"), Art.Hex("#E3C16F"), Art.Hex("#B5532F"), Art.Hex("#1A1A1A"), Art.Hex("#E8E8E8") };
    public const int GoldShirt = 6;

    public static readonly Color Wood = Art.Hex("#8B5A2B"), DarkWood = Art.Hex("#5C3A1E"), Rust = Art.Hex("#A0522D"),
        Leaf = Art.Hex("#6CBF4A"), Leaf2 = Art.Hex("#8FD65E"), Pine = Art.Hex("#3E8E4F"), Stone = Art.Hex("#9A9DA3"),
        Concrete = Art.Hex("#B8B5AE"), Glass = Art.Hex("#3D4E5C"), Crystal = Art.Hex("#B565FF"), Vine = Art.Hex("#5DA845"),
        Snow = Art.Hex("#EEF4F8"), Ice = Art.Hex("#A9D8F0"), GoldC = Art.Hex("#FFD166");

    // drop-in art: put a prefab at Assets/Resources/SurvivalCraft/<key>.prefab and it replaces the primitive version.
    // keys: RoundTree, PineTree, SnowPine, DeadTree, Rock, SnowRock, ScrapPile, FiberBush, BerryBush, CrystalCluster,
    //       Car, Building, Spire, Dome, Container, Hospital
    static readonly Dictionary<string, GameObject> prefabCache = new Dictionary<string, GameObject>();
    public static Transform Override(string key, Transform parent)
    {
        if (!prefabCache.TryGetValue(key, out var prefab))
        {
            prefab = Resources.Load<GameObject>("SurvivalCraft/" + key);
            prefabCache[key] = prefab;
        }
        if (prefab == null) return null;
        var go = Object.Instantiate(prefab, parent, false);
        go.name = "vis";
        return go.transform;
    }

    public class Rig
    {
        public Transform root, body, head, armL, armR, legL, legR, hand;
    }

    public static Rig Character(Transform parent, Color skin, Color shirt, Color pants, Color hair, float scale = 1f, float eyeGlow = 0f)
    {
        var rig = new Rig();
        rig.root = Art.Node("Model", parent, Vector3.zero);
        rig.root.localScale = Vector3.one * scale;
        var r = rig.root;
        rig.legL = Art.Node("LegL", r, new Vector3(-0.15f, 0.36f, 0));
        Art.P(Cube, rig.legL, new Vector3(0, -0.18f, 0), new Vector3(0.22f, 0.36f, 0.24f), pants);
        rig.legR = Art.Node("LegR", r, new Vector3(0.15f, 0.36f, 0));
        Art.P(Cube, rig.legR, new Vector3(0, -0.18f, 0), new Vector3(0.22f, 0.36f, 0.24f), pants);
        rig.body = Art.P(Cube, r, new Vector3(0, 0.63f, 0), new Vector3(0.62f, 0.56f, 0.4f), shirt).transform;
        rig.head = Art.P(Sphere, r, new Vector3(0, 1.28f, 0), new Vector3(0.8f, 0.78f, 0.78f), skin).transform;
        Art.P(Sphere, r, new Vector3(0, 1.5f, -0.05f), new Vector3(0.84f, 0.5f, 0.82f), hair);
        Color eye = eyeGlow > 0 ? Art.Hex("#D47BFF") : Color.black;
        Art.P(Sphere, r, new Vector3(-0.15f, 1.3f, 0.35f), Vector3.one * 0.11f, eye, false, eyeGlow);
        Art.P(Sphere, r, new Vector3(0.15f, 1.3f, 0.35f), Vector3.one * 0.11f, eye, false, eyeGlow);
        rig.armL = Art.Node("ArmL", r, new Vector3(-0.41f, 0.86f, 0));
        Art.P(Cube, rig.armL, new Vector3(0, -0.2f, 0), new Vector3(0.18f, 0.44f, 0.2f), shirt);
        Art.P(Sphere, rig.armL, new Vector3(0, -0.45f, 0), Vector3.one * 0.17f, skin);
        rig.armR = Art.Node("ArmR", r, new Vector3(0.41f, 0.86f, 0));
        Art.P(Cube, rig.armR, new Vector3(0, -0.2f, 0), new Vector3(0.18f, 0.44f, 0.2f), shirt);
        Art.P(Sphere, rig.armR, new Vector3(0, -0.45f, 0), Vector3.one * 0.17f, skin);
        rig.hand = Art.Node("Hand", rig.armR, new Vector3(0, -0.45f, 0.05f));
        return rig;
    }

    public static Rig Robot(Transform parent, int role = 0)
    {
        var rig = new Rig();
        rig.root = Art.Node("Model", parent, Vector3.zero);
        var r = rig.root;
        Color metal = Art.Hex("#9FB3C8"), dark = Art.Hex("#4A5A6A");
        rig.legL = Art.Node("LegL", r, new Vector3(-0.18f, 0.3f, 0));
        Art.P(Cyl, rig.legL, new Vector3(0, -0.15f, 0), new Vector3(0.16f, 0.15f, 0.16f), dark);
        rig.legR = Art.Node("LegR", r, new Vector3(0.18f, 0.3f, 0));
        Art.P(Cyl, rig.legR, new Vector3(0, -0.15f, 0), new Vector3(0.16f, 0.15f, 0.16f), dark);
        rig.body = Art.P(Cube, r, new Vector3(0, 0.6f, 0), new Vector3(0.7f, 0.6f, 0.5f), metal).transform;
        rig.head = Art.P(Cube, r, new Vector3(0, 1.15f, 0), new Vector3(0.6f, 0.45f, 0.5f), metal).transform;
        Art.P(Cube, r, new Vector3(0, 1.17f, 0.26f), new Vector3(0.42f, 0.12f, 0.02f), Art.Hex("#5CF2FF"), false, 2f);
        Art.P(Cyl, r, new Vector3(0, 1.5f, 0), new Vector3(0.04f, 0.15f, 0.04f), dark);
        Art.P(Sphere, r, new Vector3(0, 1.68f, 0), Vector3.one * 0.1f, Crystal, false, 2f);
        rig.armL = Art.Node("ArmL", r, new Vector3(-0.45f, 0.8f, 0));
        Art.P(Cube, rig.armL, new Vector3(0, -0.2f, 0), new Vector3(0.14f, 0.4f, 0.14f), dark);
        rig.armR = Art.Node("ArmR", r, new Vector3(0.45f, 0.8f, 0));
        Art.P(Cube, rig.armR, new Vector3(0, -0.2f, 0), new Vector3(0.14f, 0.4f, 0.14f), dark);
        rig.hand = Art.Node("Hand", rig.armR, new Vector3(0, -0.42f, 0.05f));
        if (role == 1) // hauler: big backpack
        {
            Art.P(Cube, r, new Vector3(0, 0.75f, -0.42f), new Vector3(0.6f, 0.6f, 0.4f), Art.Hex("#C08A4E"));
            Art.P(Cube, r, new Vector3(0, 0.75f, -0.63f), new Vector3(0.62f, 0.1f, 0.02f), DarkWood);
        }
        else if (role == 2) // guard: orange stripes + shoulder blaster
        {
            Art.P(Cube, r, new Vector3(0, 0.6f, 0.26f), new Vector3(0.5f, 0.1f, 0.02f), Art.Hex("#F08A3C"));
            Art.P(Cube, r, new Vector3(0.38f, 1.05f, 0.1f), new Vector3(0.14f, 0.14f, 0.5f), Art.Hex("#3D3D3D"));
            Art.P(Sphere, r, new Vector3(0.38f, 1.05f, 0.36f), Vector3.one * 0.1f, Art.Hex("#FF5A3C"), false, 2f);
        }
        return rig;
    }

    public static Rig Animal(Transform parent, Color body, Color dark, bool boar, float glow)
    {
        var rig = new Rig();
        rig.root = Art.Node("Model", parent, Vector3.zero);
        var r = rig.root;
        float s = boar ? 1.1f : 1f;
        rig.body = Art.P(boar ? Sphere : Cube, r, new Vector3(0, 0.6f * s, 0), boar ? new Vector3(0.8f, 0.7f, 1.2f) : new Vector3(0.5f, 0.45f, 1.1f), body).transform;
        rig.head = Art.P(Cube, r, new Vector3(0, 0.78f * s, 0.65f), new Vector3(0.42f, 0.4f, 0.45f), body).transform;
        if (boar)
        {
            Art.P(Cube, r, new Vector3(0, 0.68f, 0.92f), new Vector3(0.26f, 0.2f, 0.12f), Art.Hex("#D99A8B"));
            Art.P(Cube, r, new Vector3(-0.16f, 0.62f, 0.9f), new Vector3(0.05f, 0.18f, 0.05f), Color.white, false, glow);
            Art.P(Cube, r, new Vector3(0.16f, 0.62f, 0.9f), new Vector3(0.05f, 0.18f, 0.05f), Color.white, false, glow);
        }
        else
        {
            Art.P(Cube, r, new Vector3(0, 0.7f, 0.92f), new Vector3(0.22f, 0.18f, 0.2f), dark);
            Art.P(Cube, r, new Vector3(-0.13f, 1.02f, 0.6f), new Vector3(0.1f, 0.16f, 0.06f), dark);
            Art.P(Cube, r, new Vector3(0.13f, 1.02f, 0.6f), new Vector3(0.1f, 0.16f, 0.06f), dark);
            Art.P(Cube, r, new Vector3(0, 0.7f, -0.65f), new Vector3(0.1f, 0.1f, 0.4f), dark, false).transform.localEulerAngles = new Vector3(-30, 0, 0);
        }
        Color eye = glow > 0 ? Art.Hex("#D47BFF") : Color.black;
        Art.P(Sphere, r, new Vector3(-0.12f, 0.85f * s, 0.88f), Vector3.one * 0.08f, eye, false, glow);
        Art.P(Sphere, r, new Vector3(0.12f, 0.85f * s, 0.88f), Vector3.one * 0.08f, eye, false, glow);
        if (glow > 0)
        {
            Art.P(Cube, r, new Vector3(0.1f, 0.95f * s, -0.1f), new Vector3(0.12f, 0.25f, 0.12f), Crystal, false, glow).transform.localEulerAngles = new Vector3(20, 30, 10);
            Art.P(Cube, r, new Vector3(-0.12f, 0.9f * s, 0.2f), new Vector3(0.1f, 0.18f, 0.1f), Crystal, false, glow).transform.localEulerAngles = new Vector3(-15, 10, -20);
        }
        rig.legL = Art.Node("LegsF", r, new Vector3(0, 0.4f, 0.35f));
        Art.P(Cube, rig.legL, new Vector3(-0.17f, -0.2f, 0), new Vector3(0.12f, 0.4f, 0.12f), dark);
        Art.P(Cube, rig.legL, new Vector3(0.17f, -0.2f, 0), new Vector3(0.12f, 0.4f, 0.12f), dark);
        rig.legR = Art.Node("LegsB", r, new Vector3(0, 0.4f, -0.35f));
        Art.P(Cube, rig.legR, new Vector3(-0.17f, -0.2f, 0), new Vector3(0.12f, 0.4f, 0.12f), dark);
        Art.P(Cube, rig.legR, new Vector3(0.17f, -0.2f, 0), new Vector3(0.12f, 0.4f, 0.12f), dark);
        return rig;
    }

    // held stuff -------------------------------------------------------
    public static GameObject Held(Transform hand, Item item, bool axe, bool pick, int tier)
    {
        var root = Art.Node("Held", hand, Vector3.zero);
        Color head = tier >= 2 ? Art.Hex("#C9D1D9") : Stone;
        if (axe || pick)
        {
            Art.P(Cyl, root, new Vector3(0, 0, 0.3f), new Vector3(0.06f, 0.35f, 0.06f), new Vector3(90, 0, 0), Wood);
            if (axe) Art.P(Cube, root, new Vector3(0.1f, 0, 0.58f), new Vector3(0.22f, 0.06f, 0.18f), head);
            else Art.P(Cube, root, new Vector3(0, 0, 0.6f), new Vector3(0.45f, 0.06f, 0.08f), head);
            return root.gameObject;
        }
        switch (item)
        {
            case Item.Bat:
                Art.P(Cyl, root, new Vector3(0, 0, 0.4f), new Vector3(0.09f, 0.45f, 0.09f), new Vector3(90, 0, 0), Wood);
                break;
            case Item.Bow:
                Art.P(Cube, root, new Vector3(0, 0.0f, 0.15f), new Vector3(0.05f, 0.9f, 0.05f), DarkWood);
                Art.P(Cube, root, new Vector3(0, 0.0f, 0.05f), new Vector3(0.01f, 0.85f, 0.01f), Color.white);
                break;
            case Item.Pistol:
                Art.P(Cube, root, new Vector3(0, 0.05f, 0.18f), new Vector3(0.1f, 0.12f, 0.35f), Art.Hex("#333333"));
                Art.P(Cube, root, new Vector3(0, -0.06f, 0.05f), new Vector3(0.08f, 0.16f, 0.1f), Art.Hex("#5C3A1E"));
                break;
            case Item.CrystalBlade:
                Art.P(Cube, root, new Vector3(0, 0, 0.1f), new Vector3(0.08f, 0.08f, 0.2f), DarkWood);
                Art.P(Cube, root, new Vector3(0, 0, 0.55f), new Vector3(0.06f, 0.16f, 0.75f), Crystal, false, 2.5f);
                break;
        }
        return root.gameObject;
    }

    // resource nodes ---------------------------------------------------
    public static Transform RoundTree(Transform p, bool collider = true)
    {
        var o = Override("RoundTree", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Cyl, v, new Vector3(0, 1.1f, 0), new Vector3(0.38f, 1.1f, 0.38f), Wood, collider);
        Art.P(Sphere, v, new Vector3(0, 2.8f, 0), new Vector3(2.4f, 2.1f, 2.4f), Leaf);
        Art.P(Sphere, v, new Vector3(0.6f, 2.3f, 0.5f), Vector3.one * 1.5f, Leaf2);
        Art.P(Sphere, v, new Vector3(-0.5f, 3.4f, -0.3f), Vector3.one * 1.3f, Leaf2);
        return v;
    }

    public static Transform PineTree(Transform p, bool collider = true)
    {
        var o = Override("PineTree", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Cyl, v, new Vector3(0, 0.9f, 0), new Vector3(0.32f, 0.9f, 0.32f), DarkWood, collider);
        Art.P(Cube, v, new Vector3(0, 1.9f, 0), new Vector3(2.2f, 1.1f, 2.2f), new Vector3(0, 45, 0), Pine);
        Art.P(Cube, v, new Vector3(0, 2.8f, 0), new Vector3(1.6f, 1f, 1.6f), new Vector3(0, 20, 0), Pine);
        Art.P(Cube, v, new Vector3(0, 3.6f, 0), new Vector3(1f, 0.9f, 1f), new Vector3(0, 60, 0), Art.Hex("#4FA35E"));
        return v;
    }

    public static Transform DeadTree(Transform p)
    {
        var o = Override("DeadTree", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Color c = Art.Hex("#7A6A5A");
        Art.P(Cyl, v, new Vector3(0, 1.3f, 0), new Vector3(0.3f, 1.3f, 0.3f), c, true);
        Art.P(Cube, v, new Vector3(0.4f, 2.1f, 0), new Vector3(0.9f, 0.12f, 0.12f), new Vector3(0, 0, 35), c);
        Art.P(Cube, v, new Vector3(-0.35f, 1.7f, 0.1f), new Vector3(0.7f, 0.1f, 0.1f), new Vector3(0, 20, -40), c);
        return v;
    }

    public static Transform Rock(Transform p)
    {
        var o = Override("Rock", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Sphere, v, new Vector3(0, 0.4f, 0), new Vector3(1.6f, 1.0f, 1.3f), Stone, true);
        Art.P(Sphere, v, new Vector3(0.6f, 0.25f, 0.4f), new Vector3(0.7f, 0.5f, 0.6f), Art.Hex("#868A90"));
        Art.P(Cube, v, new Vector3(-0.2f, 0.75f, 0.1f), new Vector3(0.5f, 0.3f, 0.4f), new Vector3(10, 30, 15), Art.Hex("#A8ABB0"));
        return v;
    }

    public static Transform ScrapPile(Transform p)
    {
        var o = Override("ScrapPile", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Cube, v, new Vector3(0, 0.3f, 0), new Vector3(1.4f, 0.6f, 1.1f), new Vector3(0, 10, 5), Rust, true);
        Art.P(Cube, v, new Vector3(0.3f, 0.75f, 0.1f), new Vector3(0.8f, 0.35f, 0.6f), new Vector3(15, 40, 0), Art.Hex("#7D8A96"));
        Art.P(Cyl, v, new Vector3(-0.5f, 0.7f, -0.2f), new Vector3(0.6f, 0.08f, 0.6f), new Vector3(70, 0, 0), Art.Hex("#2E2E2E"));
        Art.P(Cube, v, new Vector3(0.1f, 1.0f, -0.2f), new Vector3(0.1f, 0.6f, 0.1f), new Vector3(0, 0, 30), Art.Hex("#C77A3A"));
        return v;
    }

    public static Transform FiberBush(Transform p)
    {
        var o = Override("FiberBush", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * Mathf.Deg2Rad;
            Art.P(Cube, v, new Vector3(Mathf.Cos(a) * 0.25f, 0.45f, Mathf.Sin(a) * 0.25f), new Vector3(0.08f, 0.9f, 0.08f),
                new Vector3(Mathf.Sin(a) * 20, 0, Mathf.Cos(a) * 20), Art.Hex("#A6D96A"));
        }
        Art.P(Sphere, v, new Vector3(0, 0.25f, 0), new Vector3(0.8f, 0.4f, 0.8f), Art.Hex("#7FBF4D"));
        return v;
    }

    public static Transform BerryBush(Transform p)
    {
        var o = Override("BerryBush", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Sphere, v, new Vector3(0, 0.5f, 0), new Vector3(1.2f, 0.9f, 1.2f), Art.Hex("#4E9A3E"));
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Art.P(Sphere, v, new Vector3(Mathf.Cos(a) * 0.5f, 0.55f + (i % 2) * 0.2f, Mathf.Sin(a) * 0.5f), Vector3.one * 0.16f, Art.Hex("#E0314B"));
        }
        return v;
    }

    public static Transform CrystalCluster(Transform p)
    {
        var o = Override("CrystalCluster", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Cube, v, new Vector3(0, 0.8f, 0), new Vector3(0.5f, 1.6f, 0.5f), new Vector3(5, 45, 8), Crystal, true, 0.9f);
        Art.P(Cube, v, new Vector3(0.45f, 0.5f, 0.2f), new Vector3(0.35f, 1f, 0.35f), new Vector3(-20, 10, -25), Crystal, false, 0.9f);
        Art.P(Cube, v, new Vector3(-0.4f, 0.45f, -0.1f), new Vector3(0.3f, 0.9f, 0.3f), new Vector3(15, 70, 25), Art.Hex("#D59BFF"), false, 0.9f);
        Art.P(Cube, v, new Vector3(0.1f, 0.3f, -0.45f), new Vector3(0.25f, 0.6f, 0.25f), new Vector3(30, 0, 10), Art.Hex("#8E44D6"), false, 0.7f);
        Art.PointLight(v, new Vector3(0, 1.2f, 0), Crystal, 6f, 1.4f);
        return v;
    }

    // props ------------------------------------------------------------


    public static void Car(Transform parent, Vector3 pos, float rot, Color c)
    {
        var t = Art.Node("Car", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        if (Override("Car", t) != null) return;
        int h = Mathf.Abs((int)(pos.x * 13 + pos.z * 7));
        Color dark = new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f), tire = Art.Hex("#262626"), chrome = Art.Hex("#B8BCC2");
        Art.P(Cube, t, new Vector3(0, 0.58f, 0), new Vector3(1.8f, 0.55f, 3.9f), c, true);
        Art.P(Cube, t, new Vector3(0, 0.86f, 1.25f), new Vector3(1.76f, 0.12f, 1.3f), new Vector3(-4, 0, 0), c); // hood
        Art.P(Cube, t, new Vector3(0, 1.17f, -0.25f), new Vector3(1.6f, 0.55f, 1.9f), c);
        Art.P(Cube, t, new Vector3(0, 1.43f, -0.25f), new Vector3(1.5f, 0.05f, 1.7f), dark);
        Art.P(Cube, t, new Vector3(0, 1.14f, 0.73f), new Vector3(1.48f, 0.45f, 0.05f), new Vector3(-28, 0, 0), Glass);
        Art.P(Cube, t, new Vector3(0, 1.14f, -1.22f), new Vector3(1.48f, 0.42f, 0.05f), new Vector3(25, 0, 0), Glass);
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, t, new Vector3(s * 0.81f, 1.17f, -0.25f), new Vector3(0.02f, 0.38f, 1.65f), Glass);
            Art.P(Cube, t, new Vector3(s * 0.81f, 1.17f, -0.25f), new Vector3(0.03f, 0.4f, 0.06f), dark); // pillar
            Art.P(Cube, t, new Vector3(s * 0.6f, 0.68f, 1.96f), new Vector3(0.32f, 0.16f, 0.03f), Art.Hex("#FFF2C0")); // headlights
            Art.P(Cube, t, new Vector3(s * 0.65f, 0.7f, -1.96f), new Vector3(0.28f, 0.14f, 0.03f), Art.Hex("#C0302A")); // tail lights
        }
        Art.P(Cube, t, new Vector3(0, 0.38f, 2.0f), new Vector3(1.86f, 0.16f, 0.12f), chrome);
        Art.P(Cube, t, new Vector3(0, 0.38f, -2.0f), new Vector3(1.86f, 0.16f, 0.12f), chrome);
        Art.P(Cube, t, new Vector3(0, 0.56f, 2.0f), new Vector3(0.7f, 0.14f, 0.03f), Art.Hex("#3D3D3D")); // grille
        for (int i = 0; i < 4; i++)
        {
            bool flat = i == h % 5; // one flat tyre on some cars
            float x = i < 2 ? -0.86f : 0.86f, z = i % 2 == 0 ? 1.25f : -1.25f;
            Art.P(Cyl, t, new Vector3(x, flat ? 0.24f : 0.32f, z), new Vector3(0.62f, 0.13f, 0.62f), new Vector3(0, 0, 90), tire);
            Art.P(Cyl, t, new Vector3(x * 1.08f, flat ? 0.24f : 0.32f, z), new Vector3(0.32f, 0.02f, 0.32f), new Vector3(0, 0, 90), chrome);
        }
        Art.P(Cube, t, new Vector3(0.4f, 0.9f, -1.2f), new Vector3(0.5f, 0.02f, 0.4f), Rust); // rust patch on the trunk
        Art.P(Cube, t, new Vector3(0.3f, 1.47f, -0.5f), new Vector3(0.5f, 0.1f, 0.8f), new Vector3(0, 20, 0), Vine);
        if (h % 3 == 0) Art.P(Sphere, t, new Vector3(-0.95f, 0.4f, -0.3f), new Vector3(0.6f, 0.5f, 1.2f), Leaf);
        Obstacles.Add(t, new Vector3(0, 0, 0), 0.95f, 2.0f);
    }

    public static void Building(Transform parent, Vector3 pos, Vector3 size, float rot, bool detail = false)
    {
        var t = Art.Node("Building", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        var ov = Override("Building", t); if (ov != null) { ov.localScale = new Vector3(size.x / 6f, size.y / 10f, size.z / 6f); return; }
        int h = Mathf.Abs((int)(pos.x * 17 + pos.z * 11));
        Color[] facades = { Concrete, Art.Hex("#C9B79C"), Art.Hex("#A7B4BE"), Art.Hex("#B98B73"), Art.Hex("#9FA88E") };
        Color f = facades[h % facades.Length], fd = new Color(f.r * 0.78f, f.g * 0.78f, f.b * 0.78f);
        Art.P(Cube, t, new Vector3(0, size.y / 2, 0), size, f, true);
        if (!detail)
        {
            for (float y = 1.5f; y < size.y - 0.5f; y += 2f)
            {
                Art.P(Cube, t, new Vector3(0, y, -size.z / 2 - 0.02f), new Vector3(size.x * 0.8f, 0.7f, 0.05f), Glass);
                Art.P(Cube, t, new Vector3(-size.x / 2 - 0.02f, y, 0), new Vector3(0.05f, 0.7f, size.z * 0.8f), Glass);
                Art.P(Cube, t, new Vector3(size.x / 2 + 0.02f, y, 0), new Vector3(0.05f, 0.7f, size.z * 0.8f), Glass);
            }
            Art.P(Cube, t, new Vector3(0, size.y + 0.15f, 0), new Vector3(size.x + 0.2f, 0.3f, size.z + 0.2f), fd);
            return;
        }
        Obstacles.Add(t, Vector3.zero, size.x / 2, size.z / 2);
        Art.P(Cube, t, new Vector3(0, 0.6f, 0), new Vector3(size.x + 0.08f, 1.2f, size.z + 0.08f), fd); // base
        // window grid on three sides, some broken
        int floors = Mathf.Max(1, Mathf.FloorToInt((size.y - 1.2f) / 2.4f));
        for (int fl = 0; fl < floors; fl++)
        {
            float y = 2.0f + fl * 2.4f;
            if (y > size.y - 0.8f) break;
            Art.P(Cube, t, new Vector3(0, y - 0.75f, -size.z / 2 - 0.03f), new Vector3(size.x + 0.02f, 0.1f, 0.06f), fd); // floor line
            int cx = Mathf.Max(1, Mathf.FloorToInt((size.x - 0.6f) / 1.5f)), cz = Mathf.Max(1, Mathf.FloorToInt((size.z - 0.6f) / 1.5f));
            for (int i = 0; i < cx; i++)
            {
                float x = -size.x / 2 + (i + 0.5f) * size.x / cx;
                bool broken = (h + fl * 3 + i * 7) % 6 == 0;
                Art.P(Cube, t, new Vector3(x, y, -size.z / 2 - 0.03f), new Vector3(0.8f, 1.1f, 0.05f), broken ? Art.Hex("#1E2A33") : Glass);
                Art.P(Cube, t, new Vector3(x, y - 0.6f, -size.z / 2 - 0.07f), new Vector3(1.0f, 0.08f, 0.12f), fd);
            }
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < cz; i++)
                {
                    float z = -size.z / 2 + (i + 0.5f) * size.z / cz;
                    bool broken = (h + fl * 5 + i * 3 + s) % 7 == 0;
                    Art.P(Cube, t, new Vector3(s * (size.x / 2 + 0.03f), y, z), new Vector3(0.05f, 1.1f, 0.8f), broken ? Art.Hex("#1E2A33") : Glass);
                    Art.P(Cube, t, new Vector3(s * (size.x / 2 + 0.07f), y - 0.6f, z), new Vector3(0.12f, 0.08f, 1.0f), fd);
                }
        }
        // entrance
        Art.P(Cube, t, new Vector3(0, 1.1f, -size.z / 2 - 0.04f), new Vector3(1.6f, 2.2f, 0.06f), Art.Hex("#2A2F35"));
        Art.P(Cube, t, new Vector3(0, 2.35f, -size.z / 2 - 0.4f), new Vector3(2.2f, 0.1f, 0.8f), fd);
        // roof: parapet, AC units, a water tank on some
        Art.P(Cube, t, new Vector3(0, size.y + 0.2f, 0), new Vector3(size.x + 0.2f, 0.4f, size.z + 0.2f), fd);
        Art.P(Cube, t, new Vector3(size.x * 0.2f, size.y + 0.7f, size.z * 0.15f), new Vector3(1.0f, 0.6f, 0.8f), Art.Hex("#B8BCC2"));
        if (h % 2 == 0)
        {
            Art.P(Cyl, t, new Vector3(-size.x * 0.22f, size.y + 1.8f, -size.z * 0.1f), new Vector3(1.4f, 0.8f, 1.4f), Art.Hex("#8B5A2B"));
            for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(-size.x * 0.22f + (i < 2 ? -0.5f : 0.5f), size.y + 0.7f, -size.z * 0.1f + (i % 2 == 0 ? -0.5f : 0.5f)), new Vector3(0.08f, 0.8f, 0.08f), DarkWood);
        }
        Art.P(Cube, t, new Vector3(-size.x / 2 - 0.05f, size.y * 0.35f, -size.z / 4), new Vector3(0.1f, size.y * 0.7f, 0.6f), Vine);
        Art.P(Sphere, t, new Vector3(-size.x / 2 - 0.1f, size.y * 0.7f, -size.z / 4), new Vector3(0.6f, 0.8f, 1.0f), Leaf);
        Art.P(Sphere, t, new Vector3(size.x / 2, 0.5f, -size.z / 2), new Vector3(1.6f, 1f, 1.6f), Leaf);
        var fa = t.gameObject.AddComponent<Fader>();
        fa.occludeAlpha = 0.35f;
        fa.Add(t);
    }

    public static void Rubble(Transform parent, Vector3 pos, System.Random rng)
    {
        var t = Art.Node("Rubble", parent, pos);
        for (int i = 0; i < 5; i++)
        {
            float s = 0.3f + (float)rng.NextDouble() * 0.6f;
            Art.P(Cube, t, new Vector3((float)rng.NextDouble() * 2 - 1, s / 2, (float)rng.NextDouble() * 2 - 1), Vector3.one * s,
                new Vector3(rng.Next(0, 40), rng.Next(0, 90), rng.Next(0, 40)), i % 2 == 0 ? Concrete : Stone);
        }
    }

    public static void Log(Transform parent, Vector3 pos, float rot, float len)
    {
        var g = Art.P(Cyl, parent, pos + Vector3.up * 0.35f, new Vector3(0.7f, len / 2, 0.7f), new Vector3(0, rot, 90), Wood, true);
        g.name = "Log";
    }

    public static void Mushroom(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Mushroom", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.15f, 0.12f), Color.white);
        Art.P(Sphere, t, new Vector3(0, 0.32f, 0), new Vector3(0.4f, 0.2f, 0.4f), Art.Hex("#E04848"));
    }

    public static void Grass(Transform parent, Vector3 pos, Color c)
    {
        var t = Art.Node("Grass", parent, pos);
        for (int i = 0; i < 3; i++)
            Art.P(Cube, t, new Vector3((i - 1) * 0.12f, 0.18f, 0), new Vector3(0.05f, 0.36f, 0.05f), new Vector3(0, 0, (i - 1) * 20), c);
    }

    public static Transform LampPost(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Lamp", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 1.3f, 0), new Vector3(0.12f, 1.3f, 0.12f), Art.Hex("#3D3D3D"), true);
        Art.P(Cube, t, new Vector3(0, 2.7f, 0), new Vector3(0.4f, 0.3f, 0.4f), Art.Hex("#FFE7A0"), false, 1.5f);
        return t;
    }

    public static Transform Fence(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Fence", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cube, t, new Vector3(-0.9f, 0.5f, 0), new Vector3(0.15f, 1f, 0.15f), Wood, true);
        Art.P(Cube, t, new Vector3(0.9f, 0.5f, 0), new Vector3(0.15f, 1f, 0.15f), Wood, true);
        Art.P(Cube, t, new Vector3(0, 0.7f, 0), new Vector3(2f, 0.12f, 0.08f), Art.Hex("#A9713D"));
        Art.P(Cube, t, new Vector3(0, 0.35f, 0), new Vector3(2f, 0.12f, 0.08f), Art.Hex("#A9713D"));
        return t;
    }

    public static Light Campfire(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Campfire", parent, pos);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;
            Art.P(Sphere, t, new Vector3(Mathf.Cos(a) * 0.7f, 0.1f, Mathf.Sin(a) * 0.7f), new Vector3(0.35f, 0.25f, 0.35f), Stone);
        }
        Art.P(Cyl, t, new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.45f, 0.12f), new Vector3(0, 0, 80), DarkWood);
        Art.P(Cyl, t, new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.45f, 0.12f), new Vector3(80, 0, 0), DarkWood);
        Art.P(Sphere, t, new Vector3(0, 0.4f, 0), new Vector3(0.45f, 0.6f, 0.45f), Art.Hex("#FF9A2E"), false, 3f);
        Art.P(Sphere, t, new Vector3(0, 0.6f, 0), new Vector3(0.25f, 0.4f, 0.25f), Art.Hex("#FFE14D"), false, 3f);
        return Art.PointLight(t, new Vector3(0, 1f, 0), Art.Hex("#FFB25C"), 8f, 2.5f);
    }

    public static void Planter(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Planter", parent, pos);
        Art.P(Cube, t, new Vector3(0, 0.25f, 0), new Vector3(1.4f, 0.5f, 0.7f), Art.Hex("#A9713D"), true);
        Color[] f = { Art.Hex("#FF6F91"), Art.Hex("#FFD166"), Art.Hex("#7AD3FF"), Art.Hex("#FFFFFF") };
        for (int i = 0; i < 4; i++)
            Art.P(Sphere, t, new Vector3(-0.45f + i * 0.3f, 0.62f, 0), Vector3.one * 0.22f, f[i]);
        Art.P(Cube, t, new Vector3(0, 0.52f, 0), new Vector3(1.3f, 0.05f, 0.6f), Leaf);
    }

    public static void Bench(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Bench", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cube, t, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.1f, 0.5f), Art.Hex("#A9713D"), true);
        Art.P(Cube, t, new Vector3(0, 0.8f, -0.22f), new Vector3(1.8f, 0.4f, 0.08f), Art.Hex("#A9713D"));
        Art.P(Cube, t, new Vector3(-0.8f, 0.22f, 0), new Vector3(0.1f, 0.45f, 0.45f), DarkWood);
        Art.P(Cube, t, new Vector3(0.8f, 0.22f, 0), new Vector3(0.1f, 0.45f, 0.45f), DarkWood);
    }

    public static void Crate(Transform t, Color c)
    {
        Art.P(Cube, t, new Vector3(0, 0.4f, 0), new Vector3(1f, 0.8f, 0.8f), c, true);
        Art.P(Cube, t, new Vector3(0, 0.4f, 0.41f), new Vector3(1.02f, 0.12f, 0.02f), Models.DarkWood);
        Art.P(Cube, t, new Vector3(0, 0.82f, 0), new Vector3(1.05f, 0.06f, 0.85f), Models.DarkWood);
    }

    // base buildings: ruin + rebuilt versions ---------------------------
    public static Transform BrokenThing(Transform parent, float w, float d)
    {
        // a cleared plot: old foundation, a heap of planks and stones, a few stakes with string (ready to rebuild)
        var t = Art.Node("ruin", parent, Vector3.zero);
        Art.P(Cube, t, new Vector3(0, 0.05f, 0), new Vector3(w, 0.1f, d), Concrete);
        Art.P(Cube, t, new Vector3(-w * 0.32f, 0.35f, -d * 0.35f), new Vector3(w * 0.3f, 0.6f, 0.22f), Art.Hex("#A8A49A"));
        Art.P(Cube, t, new Vector3(-w * 0.45f, 0.25f, 0), new Vector3(0.22f, 0.4f, d * 0.5f), Art.Hex("#A8A49A"));
        for (int i = 0; i < 5; i++)
            Art.P(Cube, t, new Vector3(-w * 0.1f + i * 0.08f, 0.15f + i * 0.09f, 0.1f), new Vector3(w * 0.45f, 0.08f, 0.2f), new Vector3(0, 8 + i * 17, i * 3), i % 2 == 0 ? Wood : Art.Hex("#A9713D"));
        Art.P(Cube, t, new Vector3(w * 0.35f, 0.5f, -d * 0.35f), new Vector3(0.2f, 1f, 0.2f), new Vector3(15, 0, 20), DarkWood, true);
        Art.P(Cube, t, new Vector3(-w * 0.35f, 0.3f, d * 0.3f), new Vector3(0.5f, 0.45f, 0.5f), new Vector3(0, 25, 0), Stone);
        Art.P(Cube, t, new Vector3(-w * 0.25f, 0.22f, d * 0.38f), new Vector3(0.35f, 0.3f, 0.35f), new Vector3(0, 50, 10), Art.Hex("#868A90"));
        for (int i = 0; i < 4; i++) // corner stakes
        {
            var c = new Vector3((i < 2 ? -1 : 1) * w * 0.5f, 0, (i % 2 == 0 ? -1 : 1) * d * 0.5f);
            Art.P(Cube, t, c + Vector3.up * 0.35f, new Vector3(0.06f, 0.7f, 0.06f), Art.Hex("#D9B27C"));
            Art.P(Cube, t, c + Vector3.up * 0.68f, new Vector3(0.1f, 0.06f, 0.1f), Art.Hex("#E85D4A"));
        }
        Art.P(Cube, t, new Vector3(0, 0.66f, -d * 0.5f), new Vector3(w, 0.01f, 0.01f), Color.white);
        Art.P(Cube, t, new Vector3(0, 0.66f, d * 0.5f), new Vector3(w, 0.01f, 0.01f), Color.white);
        Art.P(Cube, t, new Vector3(0.1f, 0.15f, -0.2f), new Vector3(0.6f, 0.06f, 0.4f), Vine);
        Art.P(Cube, t, new Vector3(w * 0.25f, 0.4f, d * 0.2f), new Vector3(0.05f, 0.8f, 0.05f), new Vector3(0, 0, -25), Wood); // shovel
        Art.P(Cube, t, new Vector3(w * 0.25f - 0.17f, 0.06f, d * 0.2f), new Vector3(0.2f, 0.04f, 0.25f), new Vector3(0, 0, -25), Art.Hex("#8C99A6"));
        return t;
    }

    public static Transform Workbench(Transform parent)
    {
        var t = Art.Node("built", parent, Vector3.zero);
        Art.P(Cube, t, new Vector3(0, 0.85f, 0), new Vector3(2.2f, 0.15f, 1.1f), Art.Hex("#B07A45"), true);
        for (int i = 0; i < 4; i++)
            Art.P(Cube, t, new Vector3(i < 2 ? -0.95f : 0.95f, 0.4f, i % 2 == 0 ? -0.45f : 0.45f), new Vector3(0.12f, 0.8f, 0.12f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 0.25f, 0), new Vector3(2.0f, 0.06f, 0.9f), Art.Hex("#9C6B3C")); // lower shelf
        for (int i = 0; i < 3; i++) Art.P(Cube, t, new Vector3(-0.6f + i * 0.3f, 0.38f, 0.1f), new Vector3(0.25f, 0.2f, 0.5f), new Vector3(0, i * 10, 0), Wood);
        Art.P(Cube, t, new Vector3(-0.5f, 0.98f, 0), new Vector3(0.5f, 0.1f, 0.3f), Stone);
        Art.P(Cube, t, new Vector3(0.75f, 1.02f, -0.35f), new Vector3(0.2f, 0.18f, 0.25f), Art.Hex("#3D3D3D")); // vise
        Art.P(Cyl, t, new Vector3(0.75f, 1.02f, -0.5f), new Vector3(0.03f, 0.12f, 0.03f), new Vector3(90, 0, 0), Art.Hex("#8C99A6"));
        Art.P(Cyl, t, new Vector3(0.2f, 0.97f, 0.1f), new Vector3(0.05f, 0.3f, 0.05f), new Vector3(0, 0, 90), Wood);
        Art.P(Cube, t, new Vector3(0.05f, 0.94f, 0.25f), new Vector3(0.55f, 0.03f, 0.35f), new Vector3(0, 12, 0), Art.Hex("#F3EBD2")); // plans
        // pegboard with tools
        Art.P(Cube, t, new Vector3(0, 1.6f, 0.5f), new Vector3(2.2f, 1.2f, 0.08f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 1.6f, 0.45f), new Vector3(2.0f, 1.05f, 0.02f), Art.Hex("#C9955B"));
        Art.P(Cube, t, new Vector3(-0.7f, 1.7f, 0.42f), new Vector3(0.06f, 0.6f, 0.03f), Wood);
        Art.P(Cube, t, new Vector3(-0.7f, 1.95f, 0.41f), new Vector3(0.22f, 0.1f, 0.03f), Art.Hex("#8C99A6"));
        Art.P(Cube, t, new Vector3(-0.3f, 1.6f, 0.42f), new Vector3(0.05f, 0.55f, 0.03f), new Vector3(0, 0, 20), Art.Hex("#C0504D"));
        Art.P(Cube, t, new Vector3(0.15f, 1.65f, 0.42f), new Vector3(0.4f, 0.12f, 0.03f), Art.Hex("#8C99A6")); // saw
        Art.P(Cube, t, new Vector3(0.6f, 1.75f, 0.42f), new Vector3(0.05f, 0.45f, 0.03f), Wood);
        Art.P(Cube, t, new Vector3(0.6f, 1.95f, 0.41f), new Vector3(0.15f, 0.08f, 0.04f), Art.Hex("#3D3D3D"));
        Art.P(Cube, t, new Vector3(0, 2.25f, 0.55f), new Vector3(2.4f, 0.1f, 0.3f), Art.Hex("#8E4B3A"));
        // sawhorse with a plank
        Art.P(Cube, t, new Vector3(-1.6f, 0.45f, -0.2f), new Vector3(0.1f, 0.9f, 0.1f), new Vector3(0, 0, 12), DarkWood);
        Art.P(Cube, t, new Vector3(-1.6f, 0.55f, -0.2f), new Vector3(0.12f, 0.08f, 1.4f), Art.Hex("#D9B27C"));
        return t;
    }



    public static Transform Stall(Transform parent, Color awning)
    {
        var t = Art.Node("built", parent, Vector3.zero);
        Color wood = Art.Hex("#B07A45");
        Art.P(Cube, t, new Vector3(0, 0.55f, 0.5f), new Vector3(2.6f, 1.1f, 0.6f), wood, true);
        Art.P(Cube, t, new Vector3(0, 1.12f, 0.5f), new Vector3(2.7f, 0.06f, 0.7f), DarkWood);
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(-0.98f + i * 0.65f, 0.55f, 0.81f), new Vector3(0.04f, 0.9f, 0.02f), DarkWood);
        Art.P(Cube, t, new Vector3(-1.25f, 1.3f, 0.75f), new Vector3(0.12f, 2.6f, 0.12f), DarkWood);
        Art.P(Cube, t, new Vector3(1.25f, 1.3f, 0.75f), new Vector3(0.12f, 2.6f, 0.12f), DarkWood);
        Art.P(Cube, t, new Vector3(-1.25f, 1.4f, -0.6f), new Vector3(0.12f, 2.8f, 0.12f), DarkWood);
        Art.P(Cube, t, new Vector3(1.25f, 1.4f, -0.6f), new Vector3(0.12f, 2.8f, 0.12f), DarkWood);
        // striped awning
        var aw = Art.Node("awning", t, new Vector3(0, 2.72f, 0.15f));
        aw.localEulerAngles = new Vector3(-12, 0, 0);
        for (int i = 0; i < 6; i++)
            Art.P(Cube, aw, new Vector3(-1.21f + i * 0.485f, 0, 0), new Vector3(0.49f, 0.1f, 1.75f), i % 2 == 0 ? awning : Art.Hex("#F2E8D5"));
        for (int i = 0; i < 6; i++)
            Art.P(Cube, aw, new Vector3(-1.21f + i * 0.485f, -0.12f, 0.88f), new Vector3(0.49f, 0.2f, 0.04f), i % 2 == 0 ? Art.Hex("#F2E8D5") : awning);
        Art.P(Cube, t, new Vector3(0, 1.4f, -0.6f), new Vector3(2.5f, 2.6f, 0.1f), DarkWood);
        // shelves on the back wall with stock
        for (int sh = 0; sh < 2; sh++)
        {
            float y = 1.3f + sh * 0.55f;
            Art.P(Cube, t, new Vector3(0, y, -0.45f), new Vector3(2.2f, 0.05f, 0.25f), wood);
            for (int i = 0; i < 5; i++)
                Art.P(i % 2 == 0 ? Cyl : Cube, t, new Vector3(-0.85f + i * 0.42f, y + 0.12f, -0.45f), new Vector3(0.18f, 0.12f, 0.18f),
                    new[] { Rust, Art.Hex("#8C99A6"), Art.Hex("#6B7F4A"), Art.Hex("#C9A13A"), awning }[(i + sh) % 5]);
        }
        Art.P(Cube, t, new Vector3(-0.6f, 1.2f, 0.5f), new Vector3(0.5f, 0.15f, 0.3f), Art.Hex("#444444"));
        Art.P(Cube, t, new Vector3(0.6f, 1.25f, 0.5f), new Vector3(0.3f, 0.25f, 0.3f), Rust);
        Art.P(Cube, t, new Vector3(0.1f, 1.17f, 0.55f), new Vector3(0.35f, 0.04f, 0.25f), new Vector3(0, 15, 0), Art.Hex("#F3EBD2"));
        // hanging lantern
        Art.P(Cube, t, new Vector3(1.0f, 2.35f, 0.65f), new Vector3(0.02f, 0.3f, 0.02f), Art.Hex("#3D3D3D"));
        Art.P(Cube, t, new Vector3(1.0f, 2.12f, 0.65f), new Vector3(0.16f, 0.2f, 0.16f), Art.Hex("#FFE7A0"), false, 1.2f);
        // crates and a barrel next to it
        Crate(Art.Node("crate", t, new Vector3(1.75f, 0, 0.3f)), Art.Hex("#B08050"));
        Barrel(t, new Vector3(-1.75f, 0, 0.4f), Art.Hex("#6B8E4E"));
        return t;
    }

    public static Transform RadioMast(Transform parent, bool built)
    {
        var t = Art.Node(built ? "built" : "ruin", parent, Vector3.zero);
        Color m = Art.Hex("#8C99A6"), red = Art.Hex("#D9483B");
        if (!built)
        {
            Art.P(Cube, t, new Vector3(0, 0.3f, 0), new Vector3(1.6f, 0.6f, 1.6f), Concrete, true);
            Art.P(Cube, t, new Vector3(1.8f, 0.2f, 0.4f), new Vector3(4f, 0.2f, 0.2f), new Vector3(0, 20, 0), m);
            Art.P(Cube, t, new Vector3(1.5f, 0.25f, -0.4f), new Vector3(3f, 0.2f, 0.2f), new Vector3(0, -10, 0), red);
            Art.P(Cube, t, new Vector3(-1.2f, 0.15f, 0.8f), new Vector3(1.6f, 0.15f, 0.15f), new Vector3(0, 60, 8), m);
            Art.P(Cube, t, new Vector3(-0.9f, 0.3f, -1f), new Vector3(0.8f, 0.6f, 0.6f), new Vector3(0, 30, 70), Art.Hex("#5A6B7A"));
            return t;
        }
        Art.P(Cube, t, new Vector3(0, 0.3f, 0), new Vector3(1.6f, 0.6f, 1.6f), Concrete, true);
        // lattice tower: 4 legs leaning in, cross braces, red/white bands
        for (int i = 0; i < 4; i++)
        {
            float sx = i < 2 ? -1 : 1, sz = i % 2 == 0 ? -1 : 1;
            Art.P(Cube, t, new Vector3(sx * 0.3f, 3.4f, sz * 0.3f), new Vector3(0.08f, 5.8f, 0.08f), new Vector3(sz * -3f, 0, sx * 3f), m);
        }
        for (int lvl = 0; lvl < 6; lvl++)
        {
            float y = 1.0f + lvl * 0.9f, w = 0.62f - lvl * 0.045f;
            Color bc = lvl % 2 == 0 ? red : Color.white;
            Art.P(Cube, t, new Vector3(0, y, -w / 2), new Vector3(w, 0.06f, 0.06f), bc);
            Art.P(Cube, t, new Vector3(0, y, w / 2), new Vector3(w, 0.06f, 0.06f), bc);
            Art.P(Cube, t, new Vector3(-w / 2, y, 0), new Vector3(0.06f, 0.06f, w), bc);
            Art.P(Cube, t, new Vector3(w / 2, y, 0), new Vector3(0.06f, 0.06f, w), bc);
            if (lvl < 5) Art.P(Cube, t, new Vector3(0, y + 0.45f, -w / 2), new Vector3(0.04f, 1.05f, 0.04f), new Vector3(0, 0, 35), m);
        }
        Art.P(Cube, t, new Vector3(0, 5.5f, 0), new Vector3(1.6f, 0.1f, 0.1f), m);
        Art.P(Cube, t, new Vector3(0, 4.5f, 0), new Vector3(0.1f, 0.1f, 1.2f), m);
        Art.P(Cyl, t, new Vector3(0.35f, 4.2f, -0.35f), new Vector3(0.7f, 0.05f, 0.7f), new Vector3(70, -45, 0), Color.white); // dish
        Art.P(Sphere, t, new Vector3(0, 6.6f, 0), Vector3.one * 0.3f, Art.Hex("#FF4040"), false, 3f);
        // radio shack box + generator + cable
        Art.P(Cube, t, new Vector3(0.9f, 0.8f, 0), new Vector3(0.8f, 0.6f, 0.6f), Art.Hex("#5A6B7A"));
        Art.P(Cube, t, new Vector3(0.9f, 0.8f, -0.31f), new Vector3(0.5f, 0.3f, 0.02f), Art.Hex("#7FD67F"), false, 0.5f);
        Art.P(Cube, t, new Vector3(-1.3f, 0.35f, 0.4f), new Vector3(0.9f, 0.7f, 0.6f), Art.Hex("#C9A13A"));
        Art.P(Cyl, t, new Vector3(-1.3f, 0.8f, 0.55f), new Vector3(0.1f, 0.15f, 0.1f), Art.Hex("#3D3D3D"));
        Art.P(Cube, t, new Vector3(-0.6f, 0.02f, 0.4f), new Vector3(0.9f, 0.03f, 0.05f), Art.Hex("#262626"));
        return t;
    }

    // camp clutter so the clearing feels lived in
    public static void Barrel(Transform parent, Vector3 pos, Color c)
    {
        var t = Art.Node("Barrel", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 0.5f, 0), new Vector3(0.7f, 0.5f, 0.7f), c, true);
        Art.P(Cyl, t, new Vector3(0, 0.25f, 0), new Vector3(0.72f, 0.03f, 0.72f), Art.Hex("#3D3D3D"));
        Art.P(Cyl, t, new Vector3(0, 0.75f, 0), new Vector3(0.72f, 0.03f, 0.72f), Art.Hex("#3D3D3D"));
    }

    public static void WoodPile(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("WoodPile", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 3 - row; i++)
                Art.P(Cyl, t, new Vector3(-0.3f + i * 0.3f + row * 0.15f, 0.15f + row * 0.26f, 0), new Vector3(0.28f, 0.6f, 0.28f), new Vector3(90, 0, 0), (i + row) % 2 == 0 ? Wood : DarkWood, row == 0);
    }

    public static void Flowers(Transform parent, Vector3 pos, int seed)
    {
        var t = Art.Node("Flowers", parent, pos);
        Color[] f = { Art.Hex("#FF6F91"), Art.Hex("#FFD166"), Art.Hex("#FFFFFF"), Art.Hex("#B39DFF") };
        for (int i = 0; i < 7; i++)
        {
            float a = (i * 137 + seed * 40) * Mathf.Deg2Rad, r = 0.2f + (i % 3) * 0.3f;
            var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            Art.P(Cube, t, p + new Vector3(0, 0.15f, 0), new Vector3(0.04f, 0.3f, 0.04f), Leaf);
            Art.P(Sphere, t, p + new Vector3(0, 0.32f, 0), Vector3.one * 0.16f, f[(i + seed) % f.Length]);
        }
    }

    public static void Stump(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Stump", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.25f, 0.7f), Wood, true);
        Art.P(Cyl, t, new Vector3(0, 0.51f, 0), new Vector3(0.6f, 0.01f, 0.6f), Art.Hex("#D9B27C"));
        Art.P(Cube, t, new Vector3(0.1f, 0.62f, 0), new Vector3(0.08f, 0.25f, 0.5f), new Vector3(0, 30, 20), DarkWood);
    }

    public static void Signpost(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Sign", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cube, t, new Vector3(0, 0.8f, 0), new Vector3(0.12f, 1.6f, 0.12f), DarkWood, true);
        Art.P(Cube, t, new Vector3(0, 1.4f, 0), new Vector3(1.2f, 0.4f, 0.08f), new Vector3(0, 0, -4), Art.Hex("#C9955B"));
        Art.P(Cube, t, new Vector3(0, 1.4f, 0.05f), new Vector3(0.9f, 0.08f, 0.01f), Art.Hex("#6B4A2B"));
    }

    // north zones ---------------------------------------------------------
    public static Transform SnowPine(Transform p, bool collider = true)
    {
        var o = Override("SnowPine", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Cyl, v, new Vector3(0, 0.9f, 0), new Vector3(0.32f, 0.9f, 0.32f), DarkWood, collider);
        Art.P(Cube, v, new Vector3(0, 1.9f, 0), new Vector3(2.2f, 1.1f, 2.2f), new Vector3(0, 45, 0), Art.Hex("#2F6E4A"));
        Art.P(Cube, v, new Vector3(0, 2.48f, 0), new Vector3(1.9f, 0.12f, 1.9f), new Vector3(0, 45, 0), Snow);
        Art.P(Cube, v, new Vector3(0, 2.8f, 0), new Vector3(1.6f, 1f, 1.6f), new Vector3(0, 20, 0), Art.Hex("#2F6E4A"));
        Art.P(Cube, v, new Vector3(0, 3.33f, 0), new Vector3(1.35f, 0.1f, 1.35f), new Vector3(0, 20, 0), Snow);
        Art.P(Cube, v, new Vector3(0, 3.6f, 0), new Vector3(1f, 0.9f, 1f), new Vector3(0, 60, 0), Art.Hex("#3E8058"));
        Art.P(Cube, v, new Vector3(0, 4.07f, 0), new Vector3(0.75f, 0.12f, 0.75f), new Vector3(0, 60, 0), Snow);
        return v;
    }

    public static Transform SnowRock(Transform p)
    {
        var o = Override("SnowRock", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Sphere, v, new Vector3(0, 0.4f, 0), new Vector3(1.6f, 1f, 1.3f), Art.Hex("#8E9CA8"), true);
        Art.P(Sphere, v, new Vector3(0, 0.72f, 0), new Vector3(1.3f, 0.45f, 1.05f), Snow);
        Art.P(Cube, v, new Vector3(0.55f, 0.3f, 0.35f), new Vector3(0.4f, 0.5f, 0.3f), new Vector3(10, 30, 15), Ice, false, 0.3f);
        return v;
    }

    public static void SnowPile(Transform parent, Vector3 pos, float size)
    {
        var t = Art.Node("SnowPile", parent, pos);
        Art.P(Sphere, t, new Vector3(0, 0.05f, 0), new Vector3(size * 1.6f, size * 0.5f, size * 1.2f), Snow);
        Art.P(Sphere, t, new Vector3(size * 0.4f, 0.05f, size * 0.3f), new Vector3(size, size * 0.35f, size * 0.8f), Art.Hex("#E2EBF2"));
    }

    public static void Dome(Transform parent, Vector3 pos, float size)
    {
        var t = Art.Node("Dome", parent, pos);
        Obstacles.Add(t, Vector3.zero, size * 0.36f, size * 0.36f);
        if (Override("Dome", t) != null) return;
        Art.P(Sphere, t, Vector3.zero, Vector3.one * size, Art.Hex("#E4E8EC"), true);
        Art.P(Cylinder(), t, new Vector3(0, 0.05f, 0), new Vector3(size * 1.04f, 0.05f, size * 1.04f), Art.Hex("#8C99A6"));
        for (int i = 0; i < 6; i++) // panel seams
            Art.P(Cube, t, new Vector3(0, size * 0.25f, 0), new Vector3(0.05f, size * 0.5f, size * 1.005f), new Vector3(0, i * 30, 0), Art.Hex("#C8D0D8"));
        Art.P(Cube, t, new Vector3(0, 0.9f, -size * 0.48f), new Vector3(1.2f, 1.8f, 0.3f), Art.Hex("#5A6B7A"));
        Art.P(Cube, t, new Vector3(0, 1.9f, -size * 0.5f), new Vector3(1.5f, 0.15f, 0.5f), Snow);
        Art.P(Cube, t, new Vector3(size * 0.25f, size * 0.32f, -size * 0.4f), new Vector3(0.8f, 0.4f, 0.05f), new Vector3(0, -30, 0), Art.Hex("#BFE3FF"), false, 0.8f);
        Art.P(Sphere, t, new Vector3(0, size * 0.47f, 0), new Vector3(size * 0.8f, size * 0.12f, size * 0.8f), Snow);
        var fa = t.gameObject.AddComponent<Fader>();
        fa.Add(t);
    }

    static PrimitiveType Cylinder() => Cyl;

    public static void Dish(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Dish", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 1.5f, 0), new Vector3(0.3f, 1.5f, 0.3f), Art.Hex("#8C99A6"), true);
        Art.P(Cyl, t, new Vector3(0, 3.2f, 0.3f), new Vector3(2.6f, 0.08f, 2.6f), new Vector3(-50, 0, 0), Art.Hex("#E4E8EC"));
        Art.P(Cube, t, new Vector3(0, 3.6f, 0.9f), new Vector3(0.06f, 0.06f, 1f), new Vector3(-50, 0, 0), Art.Hex("#5A6B7A"));
    }

    public static void Container(Transform parent, Vector3 pos, float rot, Color c)
    {
        var t = Art.Node("Container", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Obstacles.Add(t, Vector3.zero, 1.2f, 3f);
        if (Override("Container", t) != null) return;
        Art.P(Cube, t, new Vector3(0, 1.2f, 0), new Vector3(2.4f, 2.4f, 6f), c, true);
        for (int i = -2; i <= 2; i++)
        {
            Art.P(Cube, t, new Vector3(1.22f, 1.2f, i * 1.1f), new Vector3(0.05f, 2.2f, 0.15f), c * 0.8f);
            Art.P(Cube, t, new Vector3(-1.22f, 1.2f, i * 1.1f), new Vector3(0.05f, 2.2f, 0.15f), c * 0.8f);
        }
        Art.P(Cube, t, new Vector3(0, 1.2f, -3.01f), new Vector3(2.3f, 2.3f, 0.04f), c * 0.85f);
        for (int s = -1; s <= 1; s += 2) Art.P(Cube, t, new Vector3(s * 0.35f, 1.2f, -3.04f), new Vector3(0.05f, 2.2f, 0.05f), Art.Hex("#8C99A6"));
        Art.P(Cube, t, new Vector3(0, 2.45f, 0), new Vector3(2.3f, 0.15f, 5.8f), Snow);
    }

    public static Transform Spire(Transform p, bool collider, bool withLight)
    {
        var o = Override("Spire", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Cube, v, new Vector3(0, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), new Vector3(4, 45, 6), Crystal, collider, 0.7f);
        Art.P(Cube, v, new Vector3(0.6f, 0.9f, 0.2f), new Vector3(0.45f, 1.8f, 0.45f), new Vector3(-18, 10, -22), Art.Hex("#D59BFF"), false, 0.7f);
        Art.P(Cube, v, new Vector3(-0.5f, 0.7f, -0.3f), new Vector3(0.4f, 1.4f, 0.4f), new Vector3(15, 60, 25), Art.Hex("#8E44D6"), false, 0.6f);
        if (withLight) Art.PointLight(v, new Vector3(0, 2f, 0), Crystal, 9f, 1.4f);
        return v;
    }

    public static void Hospital(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Hospital", parent, pos);
        Obstacles.Add(t, Vector3.zero, 5f, 3.5f);
        if (Override("Hospital", t) != null) return;
        Art.P(Cube, t, new Vector3(0, 4, 0), new Vector3(10, 8, 7), Art.Hex("#D8D4CC"), true);
        Art.P(Cube, t, new Vector3(0, 0.6f, 0), new Vector3(10.1f, 1.2f, 7.1f), Art.Hex("#B8B3AA"));
        for (float y = 2f; y < 7.5f; y += 2f)
            for (int i = 0; i < 5; i++)
                Art.P(Cube, t, new Vector3(-4f + i * 2f, y, -3.52f), new Vector3(1.2f, 0.9f, 0.05f), (i + (int)y) % 4 == 0 ? Art.Hex("#1E2A33") : Glass);
        Art.P(Cube, t, new Vector3(0, 1.1f, -3.54f), new Vector3(2.4f, 2.2f, 0.05f), Art.Hex("#2A2F35"));
        Art.P(Cube, t, new Vector3(0, 2.4f, -4.1f), new Vector3(3.4f, 0.12f, 1.3f), Art.Hex("#B8B3AA"));
        Art.P(Cube, t, new Vector3(0, 6.8f, -3.56f), new Vector3(1.6f, 0.45f, 0.05f), Art.Hex("#D93B3B"), false, 0.6f);
        Art.P(Cube, t, new Vector3(0, 6.8f, -3.57f), new Vector3(0.45f, 1.6f, 0.05f), Art.Hex("#D93B3B"), false, 0.6f);
        Art.P(Cube, t, new Vector3(2.5f, 8.3f, 0), new Vector3(4f, 0.6f, 5f), new Vector3(0, 0, -12), Art.Hex("#B8B3AA"));
        for (int i = 0; i < 4; i++)
            Art.P(Cube, t, new Vector3(-4.5f + i * 3f, 2f + i * 1.3f, -3.4f), new Vector3(0.5f, 3f + i, 0.5f), new Vector3(10 * i, 30, 15), Crystal, false, 0.7f);
        Art.PointLight(t, new Vector3(0, 3, -5), Crystal, 10, 1.5f);
        var fa = t.gameObject.AddComponent<Fader>();
        fa.Add(t);
    }

    // base upgrade bits ------------------------------------------------------
    public static void CookingPot(Transform t)
    {
        Art.P(Cyl, t, new Vector3(-0.7f, 0.75f, 0), new Vector3(0.06f, 0.75f, 0.06f), new Vector3(0, 0, 15), DarkWood);
        Art.P(Cyl, t, new Vector3(0.7f, 0.75f, 0), new Vector3(0.06f, 0.75f, 0.06f), new Vector3(0, 0, -15), DarkWood);
        Art.P(Cyl, t, new Vector3(0, 1.45f, 0), new Vector3(0.05f, 0.8f, 0.05f), new Vector3(0, 0, 90), DarkWood);
        Art.P(Sphere, t, new Vector3(0, 0.95f, 0), new Vector3(0.75f, 0.6f, 0.75f), Art.Hex("#3D3D3D"));
        Art.P(Cyl, t, new Vector3(0, 1.2f, 0), new Vector3(0.6f, 0.02f, 0.6f), Art.Hex("#C27A3A"), false, 0.4f);
    }

    public static void Anvil(Transform t, Vector3 pos)
    {
        Art.P(Cyl, t, pos + new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.3f, 0.6f), Wood, true);
        Art.P(Cube, t, pos + new Vector3(0, 0.75f, 0), new Vector3(0.7f, 0.25f, 0.3f), Art.Hex("#3D3D3D"));
        Art.P(Cube, t, pos + new Vector3(0.42f, 0.8f, 0), new Vector3(0.25f, 0.12f, 0.18f), Art.Hex("#3D3D3D"));
    }

    public static void CrystalLamp(Transform t, Vector3 pos)
    {
        Art.P(Cube, t, pos + new Vector3(0, 0.25f, 0), new Vector3(0.18f, 0.45f, 0.18f), new Vector3(0, 45, 0), Crystal, false, 1.2f);
        Art.PointLight(t, pos + new Vector3(0, 0.6f, 0), Crystal, 5, 1.2f);
    }

    public static void Porch(Transform t)
    {
        Art.P(Cube, t, new Vector3(0, 0.08f, 2.85f), new Vector3(4.2f, 0.16f, 1.3f), Art.Hex("#A9713D"));
        for (int i = 0; i < 6; i++) Art.P(Cube, t, new Vector3(-1.75f + i * 0.7f, 0.165f, 2.85f), new Vector3(0.03f, 0.01f, 1.28f), DarkWood);
        var pr = Art.Node("porchRoof", t, Vector3.zero);
        Art.P(Cube, pr, new Vector3(0, 2.25f, 2.95f), new Vector3(4.4f, 0.12f, 1.5f), new Vector3(-12, 0, 0), Art.Hex("#8E4B3A"));
        Art.P(Cube, t, new Vector3(-2f, 1.05f, 3.45f), new Vector3(0.12f, 2.1f, 0.12f), DarkWood);
        Art.P(Cube, t, new Vector3(2f, 1.05f, 3.45f), new Vector3(0.12f, 2.1f, 0.12f), DarkWood);
        Art.P(Cube, t, new Vector3(-1.3f, 0.45f, 3.1f), new Vector3(1.0f, 0.08f, 0.4f), Wood); // porch bench
        Art.P(Cube, t, new Vector3(-1.3f, 0.22f, 3.1f), new Vector3(0.9f, 0.44f, 0.3f), DarkWood);
        Flowers(t, new Vector3(1.4f, 0.16f, 3.0f), 2);
    }

    public static void TargetBoard(Transform t, Vector3 pos)
    {
        Art.P(Cube, t, pos + new Vector3(0, 0.6f, 0), new Vector3(0.1f, 1.2f, 0.1f), DarkWood);
        Art.P(Cyl, t, pos + new Vector3(0, 1.3f, 0), new Vector3(0.9f, 0.03f, 0.9f), new Vector3(90, 0, 0), Color.white);
        Art.P(Cyl, t, pos + new Vector3(0, 1.3f, -0.03f), new Vector3(0.6f, 0.03f, 0.6f), new Vector3(90, 0, 0), Art.Hex("#D93B3B"));
        Art.P(Cyl, t, pos + new Vector3(0, 1.3f, -0.06f), new Vector3(0.25f, 0.03f, 0.25f), new Vector3(90, 0, 0), Color.white);
        Art.P(Cube, t, pos + new Vector3(0.8f, 0.3f, 0.3f), new Vector3(0.6f, 0.6f, 0.5f), Art.Hex("#6B7F4A"));
    }

    public static void Antenna(Transform t, Vector3 pos)
    {
        Art.P(Cube, t, pos + new Vector3(0, 1.5f, 0), new Vector3(0.1f, 3f, 0.1f), Art.Hex("#8C99A6"));
        Art.P(Sphere, t, pos + new Vector3(0, 3.1f, 0), Vector3.one * 0.25f, Art.Hex("#5CF2FF"), false, 2f);
        Art.P(Cyl, t, pos + new Vector3(0.5f, 0.4f, 0), new Vector3(0.6f, 0.08f, 0.6f), new Vector3(90, 0, 0), Art.Hex("#C9A13A"));
    }

    public static Transform Lab(Transform parent)
    {
        var t = Art.Node("built", parent, Vector3.zero);
        Art.P(Sphere, t, Vector3.zero, new Vector3(4.4f, 4.4f, 4.4f), Art.Hex("#E4E8EC"), true);
        Art.P(Cube, t, new Vector3(0, 0.9f, 2.05f), new Vector3(1.1f, 1.8f, 0.4f), Art.Hex("#5A6B7A"));
        Art.P(Cube, t, new Vector3(1.1f, 1.3f, 1.8f), new Vector3(0.7f, 0.5f, 0.05f), new Vector3(0, 30, 0), Crystal, false, 1f);
        Art.P(Cube, t, new Vector3(0, 2.5f, 0), new Vector3(0.12f, 1.2f, 0.12f), Art.Hex("#8C99A6"));
        Art.P(Sphere, t, new Vector3(0, 3.15f, 0), Vector3.one * 0.3f, Crystal, false, 1.5f);
        Art.PointLight(t, new Vector3(0, 1.5f, 2.8f), Crystal, 6, 1.2f);
        return t;
    }

    // defenses ----------------------------------------------------------------
    public static Transform WallSegment(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Wall", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        for (int i = -2; i <= 2; i++)
            Art.P(Cyl, t, new Vector3(i * 0.45f, 0.85f + (i % 2) * 0.1f, 0), new Vector3(0.42f, 0.85f + (i % 2) * 0.1f, 0.42f), i % 2 == 0 ? Wood : DarkWood, true);
        Art.P(Cube, t, new Vector3(0, 1.1f, 0.22f), new Vector3(2.3f, 0.15f, 0.08f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 0.5f, 0.22f), new Vector3(2.3f, 0.15f, 0.08f), DarkWood);
        return t;
    }

    public static Transform Spikes(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Spikes", parent, pos);
        Art.P(Cube, t, new Vector3(0, 0.05f, 0), new Vector3(1.8f, 0.1f, 1.8f), DarkWood);
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
                Art.P(Cube, t, new Vector3(x * 0.55f, 0.3f, z * 0.55f), new Vector3(0.1f, 0.5f, 0.1f), new Vector3(x * 12, 45, z * 12), Art.Hex("#B8BCC2"));
        return t;
    }

    public static Transform Turret(Transform parent, Vector3 pos, out Transform root)
    {
        root = Art.Node("Turret", parent, pos);
        Art.P(Cyl, root, new Vector3(0, 0.4f, 0), new Vector3(1f, 0.4f, 1f), Art.Hex("#5A6B7A"), true);
        var head = Art.Node("head", root, new Vector3(0, 1f, 0));
        Art.P(Cube, head, Vector3.zero, new Vector3(0.7f, 0.45f, 0.7f), Art.Hex("#8C99A6"));
        Art.P(Cyl, head, new Vector3(0, 0.05f, 0.55f), new Vector3(0.14f, 0.35f, 0.14f), new Vector3(90, 0, 0), Art.Hex("#3D3D3D"));
        Art.P(Sphere, head, new Vector3(0, 0.25f, 0), Vector3.one * 0.18f, Art.Hex("#FF5A3C"), false, 2f);
        return head;
    }

    public static Transform Tent(Transform parent)
    {
        var t = Art.Node("Tent", parent, Vector3.zero);
        Color c = Art.Hex("#E8A33D");
        Art.P(Cube, t, new Vector3(-0.6f, 0.75f, 0), new Vector3(0.1f, 1.8f, 2.6f), new Vector3(0, 0, -35), c, true);
        Art.P(Cube, t, new Vector3(0.6f, 0.75f, 0), new Vector3(0.1f, 1.8f, 2.6f), new Vector3(0, 0, 35), c, true);
        Art.P(Cube, t, new Vector3(0, 0.02f, 1.6f), new Vector3(1.4f, 0.04f, 1f), Art.Hex("#7A5A3A"));
        return t;
    }

    // street props -----------------------------------------------------------
    public static void StreetLamp(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("StreetLamp", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cyl, t, new Vector3(0, 1.8f, 0), new Vector3(0.12f, 1.8f, 0.12f), Art.Hex("#3D4A55"), true);
        Art.P(Cube, t, new Vector3(0, 3.55f, -0.5f), new Vector3(0.08f, 0.08f, 1.0f), Art.Hex("#3D4A55"));
        Art.P(Cube, t, new Vector3(0, 3.45f, -0.95f), new Vector3(0.3f, 0.12f, 0.45f), Art.Hex("#3D4A55"));
        Art.P(Cube, t, new Vector3(0, 3.38f, -0.95f), new Vector3(0.24f, 0.03f, 0.38f), Art.Hex("#FFF2C0"), false, 0.6f);
    }

    public static void PowerPole(Transform parent, Vector3 pos)
    {
        var t = Art.Node("PowerPole", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 2.6f, 0), new Vector3(0.22f, 2.6f, 0.22f), Art.Hex("#6B4A2B"), true);
        Art.P(Cube, t, new Vector3(0, 4.8f, 0), new Vector3(1.6f, 0.1f, 0.1f), Art.Hex("#5C3A1E"));
        for (int i = -1; i <= 1; i += 2) Art.P(Cyl, t, new Vector3(i * 0.65f, 4.92f, 0), new Vector3(0.07f, 0.06f, 0.07f), Art.Hex("#7AB8D9"));
        Art.P(Cyl, t, new Vector3(0.18f, 4.2f, 0), new Vector3(0.3f, 0.3f, 0.3f), Art.Hex("#8C99A6"));
    }

    // a sagging wire between two points (two thin pieces)
    public static void Wire(Transform parent, Vector3 a, Vector3 b)
    {
        Vector3 mid = (a + b) / 2 + Vector3.down * 0.35f;
        foreach (var (p, q) in new[] { (a, mid), (mid, b) })
        {
            var d = q - p;
            var w = Art.P(Cube, parent, (p + q) / 2, new Vector3(0.025f, 0.025f, d.magnitude), Art.Hex("#262626"));
            w.transform.rotation = Quaternion.LookRotation(d);
            w.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    public static void Hydrant(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Hydrant", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 0.35f, 0), new Vector3(0.28f, 0.35f, 0.28f), Art.Hex("#D93B3B"), true);
        Art.P(Sphere, t, new Vector3(0, 0.72f, 0), new Vector3(0.3f, 0.2f, 0.3f), Art.Hex("#D93B3B"));
        Art.P(Cyl, t, new Vector3(0, 0.45f, 0), new Vector3(0.1f, 0.2f, 0.1f), new Vector3(0, 0, 90), Art.Hex("#B8BCC2"));
    }

    public static void BusStop(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("BusStop", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cube, t, new Vector3(0, 0.05f, 0), new Vector3(3.2f, 0.1f, 1.4f), Art.Hex("#A8A49A"));
        for (int s = -1; s <= 1; s += 2) Art.P(Cube, t, new Vector3(s * 1.45f, 1.2f, 0.5f), new Vector3(0.08f, 2.3f, 0.08f), Art.Hex("#3D4A55"), true);
        Art.P(Cube, t, new Vector3(0, 1.3f, 0.55f), new Vector3(2.9f, 1.8f, 0.04f), new Color(0.55f, 0.7f, 0.78f));
        Art.P(Cube, t, new Vector3(0, 2.4f, 0.2f), new Vector3(3.2f, 0.1f, 1.1f), Art.Hex("#3D4A55"));
        Art.P(Cube, t, new Vector3(0, 0.5f, 0.35f), new Vector3(2.2f, 0.08f, 0.4f), Art.Hex("#B07A45"));
        Art.P(Cube, t, new Vector3(1.0f, 1.4f, 0.52f), new Vector3(0.8f, 1.1f, 0.02f), Art.Hex("#F5C542")); // old poster
        Art.P(Cube, t, new Vector3(-1.9f, 1.4f, -0.4f), new Vector3(0.06f, 2.8f, 0.06f), Art.Hex("#3D4A55"));
        Art.P(Cube, t, new Vector3(-1.9f, 2.7f, -0.4f), new Vector3(0.5f, 0.4f, 0.04f), Art.Hex("#4F81BD"));
    }

    public static void TrafficLight(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("TrafficLight", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cyl, t, new Vector3(0, 1.7f, 0), new Vector3(0.12f, 1.7f, 0.12f), Art.Hex("#3D4A55"), true);
        Art.P(Cube, t, new Vector3(0, 3.0f, -0.2f), new Vector3(0.32f, 0.9f, 0.25f), Art.Hex("#2E2E2E"));
        Color[] c = { Art.Hex("#5A1E1E"), Art.Hex("#E0B040"), Art.Hex("#1E3A1E") };
        for (int i = 0; i < 3; i++) Art.P(Cyl, t, new Vector3(0, 3.28f - i * 0.28f, -0.34f), new Vector3(0.18f, 0.02f, 0.18f), new Vector3(90, 0, 0), c[i], false, i == 1 ? 0.8f : 0f);
    }

    public static void Barricade(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Barricade", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        for (int s = -1; s <= 1; s += 2) Art.P(Cube, t, new Vector3(s * 0.8f, 0.45f, 0), new Vector3(0.08f, 0.9f, 0.4f), Art.Hex("#B8BCC2"));
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(-0.6f + i * 0.4f, 0.75f, 0), new Vector3(0.4f, 0.22f, 0.06f), i % 2 == 0 ? Art.Hex("#F08A3C") : Color.white);
    }

    public static void Snowman(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Snowman", parent, pos);
        Art.P(Sphere, t, new Vector3(0, 0.45f, 0), Vector3.one * 0.9f, Snow);
        Art.P(Sphere, t, new Vector3(0, 1.1f, 0), Vector3.one * 0.62f, Snow);
        Art.P(Sphere, t, new Vector3(0, 1.58f, 0), Vector3.one * 0.42f, Snow);
        Art.P(Cube, t, new Vector3(0, 1.58f, -0.26f), new Vector3(0.06f, 0.06f, 0.22f), Art.Hex("#F08A3C"));
        Art.P(Cyl, t, new Vector3(0, 1.85f, 0), new Vector3(0.32f, 0.12f, 0.32f), Art.Hex("#2E2E2E"));
        Art.P(Cube, t, new Vector3(0, 1.32f, 0), new Vector3(0.5f, 0.08f, 0.5f), Art.Hex("#D93B3B"));
        Art.P(Cube, t, new Vector3(0.5f, 1.15f, 0), new Vector3(0.5f, 0.04f, 0.04f), new Vector3(0, 0, 30), DarkWood);
    }

    public static void Flag(Transform parent, Vector3 pos, Color c)
    {
        var t = Art.Node("Flag", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 1.5f, 0), new Vector3(0.06f, 1.5f, 0.06f), Art.Hex("#8C99A6"));
        Art.P(Cube, t, new Vector3(0.4f, 2.7f, 0), new Vector3(0.8f, 0.5f, 0.02f), new Vector3(0, 0, -6), c);
    }
}
