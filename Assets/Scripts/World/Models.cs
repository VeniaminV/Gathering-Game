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
    static readonly string[] BatKeys = { "BaseballBat", "NailBat", "MetalBat", "Machete", "FighterAxe", "Dagger", "WarSpear", "Sword", "CrystalSword" };
    static readonly string[] BowKeys = { "WoodenBow", "HuntingBow", "Longbow", "CompoundBow" };
    public static GameObject Held(Transform hand, Item item, bool axe, bool pick, int tier)
    {
        var g = HeldBlocks(hand, item, axe, pick, tier);
        string key = axe ? (tier >= 3 ? "IronAxe" : tier == 2 ? "ScrapAxe" : "StoneAxe")
            : pick ? (tier >= 3 ? "IronPickaxe" : tier == 2 ? "ScrapPickaxe" : "StonePickaxe")
            : item == Item.Bat ? BatKeys[Mathf.Clamp(Data.BatTier, 0, BatKeys.Length - 1)]
            : item == Item.Bow ? BowKeys[Mathf.Clamp(Data.BowTier, 0, BowKeys.Length - 1)]
            : item == Item.None ? null : item.ToString();
        // bows stay upright in the hand; everything else points forward from the grip
        if (item == Item.Bow) NewArt.Apply(g.transform, key, NewArt.Fit.Longest, align: true);
        else NewArt.Apply(g.transform, key, NewArt.Fit.Longest, forward: true);
        return g;
    }

    static GameObject HeldBlocks(Transform hand, Item item, bool axe, bool pick, int tier)
    {
        var root = Art.Node("Held", hand, Vector3.zero);
        Color head = tier >= 3 ? Art.Hex("#5D6670") : tier >= 2 ? Art.Hex("#C9D1D9") : Stone;
        if (axe || pick)
        {
            Art.P(Cyl, root, new Vector3(0, 0, 0.3f), new Vector3(0.06f, 0.35f, 0.06f), new Vector3(90, 0, 0), Wood);
            if (axe) Art.P(Cube, root, new Vector3(0.1f, 0, 0.58f), new Vector3(0.22f, 0.06f, 0.18f), head);
            else Art.P(Cube, root, new Vector3(0, 0, 0.6f), new Vector3(0.45f, 0.06f, 0.08f), head);
            return root.gameObject;
        }
        switch (item)
        {
            case Item.Bat: BatModel(root, Data.BatTier); break;
            case Item.Bow: BowModel(root, Data.BowTier); break;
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

    static readonly Color Steel = Art.Hex("#C9D1D9"), Tape = Art.Hex("#2B2B2B"), Grip = Art.Hex("#7A3B2E");

    static void BatModel(Transform root, int t)
    {
        var x = Vector3.right;
        switch (t)
        {
            case 0:
            case 1: // wooden bat, then with nails sticking out of the top
                Art.P(Cyl, root, new Vector3(0, 0, 0.18f), new Vector3(0.06f, 0.2f, 0.06f), new Vector3(90, 0, 0), DarkWood);
                Art.P(Cyl, root, new Vector3(0, 0, 0.55f), new Vector3(0.1f, 0.2f, 0.1f), new Vector3(90, 0, 0), Wood);
                if (t == 1)
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f, z = 0.5f + (i % 2) * 0.12f;
                        var d = Quaternion.Euler(0, 0, a) * x;
                        Art.P(Cyl, root, new Vector3(0, 0, z) + d * 0.08f, new Vector3(0.022f, 0.055f, 0.022f), Quaternion.LookRotation(Vector3.forward, d).eulerAngles, Steel);
                    }
                break;
            case 2: // metal bat with a taped grip
                Art.P(Cyl, root, new Vector3(0, 0, 0.16f), new Vector3(0.055f, 0.18f, 0.055f), new Vector3(90, 0, 0), Tape);
                Art.P(Cyl, root, new Vector3(0, 0, 0.52f), new Vector3(0.085f, 0.24f, 0.085f), new Vector3(90, 0, 0), Steel);
                Art.P(Cyl, root, new Vector3(0, 0, 0.765f), new Vector3(0.09f, 0.01f, 0.09f), new Vector3(90, 0, 0), Art.Hex("#8A939C"));
                break;
            case 3: // machete: wrapped grip, long flat blade with a dark spine and a clipped tip
                Art.P(Cube, root, new Vector3(0, 0, 0.08f), new Vector3(0.045f, 0.06f, 0.2f), Grip);
                Art.P(Cube, root, new Vector3(0, 0, 0.19f), new Vector3(0.05f, 0.11f, 0.03f), Tape);
                Art.P(Cube, root, new Vector3(0, 0.015f, 0.47f), new Vector3(0.018f, 0.12f, 0.54f), Steel);
                Art.P(Cube, root, new Vector3(0, 0.07f, 0.47f), new Vector3(0.024f, 0.02f, 0.54f), Art.Hex("#6B737C"));
                Art.P(Cube, root, new Vector3(0, -0.005f, 0.76f), new Vector3(0.018f, 0.09f, 0.1f), new Vector3(-35, 0, 0), Steel);
                break;
            case 4: // fighter axe: long handle, wide head on one side, spike on the back
                Art.P(Cyl, root, new Vector3(0, 0, 0.36f), new Vector3(0.05f, 0.4f, 0.05f), new Vector3(90, 0, 0), DarkWood);
                Art.P(Cyl, root, new Vector3(0, 0, 0.1f), new Vector3(0.06f, 0.1f, 0.06f), new Vector3(90, 0, 0), Grip);
                Art.P(Cube, root, new Vector3(0, 0.15f, 0.66f), new Vector3(0.05f, 0.26f, 0.2f), Steel);
                Art.P(Cube, root, new Vector3(0, 0.29f, 0.66f), new Vector3(0.03f, 0.03f, 0.3f), Art.Hex("#EEF2F5"));
                Art.P(Cube, root, new Vector3(0, -0.08f, 0.66f), new Vector3(0.04f, 0.12f, 0.06f), Steel);
                break;
            case 5: // twin daggers (the second one goes in the other hand, see Player)
                Dagger(root);
                break;
            case 6: // war spear: long shaft, binding, leaf blade, red tassel
                Art.P(Cyl, root, new Vector3(0, 0, 0.42f), new Vector3(0.045f, 0.82f, 0.045f), new Vector3(90, 0, 0), DarkWood);
                Art.P(Cyl, root, new Vector3(0, 0, 1.22f), new Vector3(0.06f, 0.06f, 0.06f), new Vector3(90, 0, 0), Grip);
                Art.P(Cube, root, new Vector3(0, 0, 1.42f), new Vector3(0.02f, 0.11f, 0.28f), Steel);
                Art.P(Cube, root, new Vector3(0, 0, 1.58f), new Vector3(0.02f, 0.07f, 0.07f), new Vector3(45, 0, 0), Steel);
                Art.P(Cube, root, new Vector3(0, -0.08f, 1.2f), new Vector3(0.03f, 0.14f, 0.03f), new Vector3(15, 0, 0), Art.Hex("#C0392B"));
                break;
            case 7: // sword: wrapped hilt, crossguard, long blade
                Art.P(Cube, root, new Vector3(0, 0, 0.0f), new Vector3(0.07f, 0.07f, 0.06f), GoldC);
                Art.P(Cube, root, new Vector3(0, 0, 0.1f), new Vector3(0.05f, 0.05f, 0.18f), Grip);
                Art.P(Cube, root, new Vector3(0, 0, 0.21f), new Vector3(0.05f, 0.3f, 0.05f), GoldC);
                Art.P(Cube, root, new Vector3(0, 0, 0.62f), new Vector3(0.025f, 0.11f, 0.78f), Steel);
                Art.P(Cube, root, new Vector3(0, 0, 1.03f), new Vector3(0.024f, 0.07f, 0.05f), Steel);
                Art.P(Cube, root, new Vector3(0.014f, 0, 0.6f), new Vector3(0.003f, 0.02f, 0.66f), Art.Hex("#8A939C"));
                break;
            default: // crystal sword: dark hilt, crystal guard, glowing blade with a bright core
                Art.P(Cube, root, new Vector3(0, 0, 0.0f), new Vector3(0.07f, 0.07f, 0.06f), Crystal, false, 1.5f);
                Art.P(Cube, root, new Vector3(0, 0, 0.1f), new Vector3(0.05f, 0.05f, 0.18f), Art.Hex("#2E2638"));
                Art.P(Cube, root, new Vector3(0, 0, 0.21f), new Vector3(0.06f, 0.34f, 0.06f), new Vector3(0, 0, 0), Art.Hex("#4A3F5C"));
                Art.P(Cube, root, new Vector3(0, 0.17f, 0.24f), new Vector3(0.05f, 0.06f, 0.08f), new Vector3(45, 0, 0), Crystal, false, 1.5f);
                Art.P(Cube, root, new Vector3(0, -0.17f, 0.24f), new Vector3(0.05f, 0.06f, 0.08f), new Vector3(45, 0, 0), Crystal, false, 1.5f);
                Art.P(Cube, root, new Vector3(0, 0, 0.67f), new Vector3(0.03f, 0.13f, 0.86f), Crystal, false, 1.2f);
                Art.P(Cube, root, new Vector3(0, 0, 0.64f), new Vector3(0.034f, 0.035f, 0.74f), Art.Hex("#F3D9FF"), false, 2.5f);
                Art.P(Cube, root, new Vector3(0, 0, 1.13f), new Vector3(0.028f, 0.09f, 0.09f), new Vector3(45, 0, 0), Crystal, false, 1.2f);
                break;
        }
    }

    public static void Dagger(Transform root)
    {
        Art.P(Cube, root, new Vector3(0, 0, 0.05f), new Vector3(0.04f, 0.045f, 0.13f), Grip);
        Art.P(Cube, root, new Vector3(0, 0, 0.125f), new Vector3(0.035f, 0.15f, 0.03f), Art.Hex("#6B737C"));
        Art.P(Cube, root, new Vector3(0, 0, 0.29f), new Vector3(0.016f, 0.07f, 0.3f), Steel);
        Art.P(Cube, root, new Vector3(0, 0, 0.45f), new Vector3(0.016f, 0.05f, 0.05f), new Vector3(45, 0, 0), Steel);
        NewArt.Apply(root, "Dagger", NewArt.Fit.Longest, forward: true);
    }

    public static void BowModel(Transform root, int t)
    {
        Color limb = t == 0 ? DarkWood : t == 1 ? Wood : t == 2 ? Art.Hex("#B07A3C") : Art.Hex("#3A4048");
        float h = t >= 2 ? 1.15f : 0.9f;
        if (t < 3)
        {
            // grip in the middle, two limbs bending back toward the archer, string across the tips
            float g = h * 0.1f, seg = h * 0.42f, bend = (t == 1 ? 24f : 18f), gz = 0.15f;
            float cb = Mathf.Cos(bend * Mathf.Deg2Rad), sb = Mathf.Sin(bend * Mathf.Deg2Rad);
            Art.P(Cube, root, new Vector3(0, 0, gz), new Vector3(0.06f, g * 2f, 0.065f), t == 0 ? limb : Grip);
            Vector3 tip = Vector3.zero;
            for (int s = -1; s <= 1; s += 2)
            {
                var start = new Vector3(0, s * g, gz);
                var d = new Vector3(0, s * cb, -sb);
                tip = start + d * seg;
                Art.P(Cube, root, start + d * (seg * 0.5f), new Vector3(0.045f, seg, 0.04f), new Vector3(-s * bend, 0, 0), limb);
                if (t >= 1) Art.P(Cube, root, tip, new Vector3(0.05f, 0.05f, 0.05f), t == 2 ? Art.Hex("#E8DCC0") : DarkWood);
            }
            Art.P(Cube, root, new Vector3(0, 0, tip.z), new Vector3(0.01f, tip.y * 2f, 0.01f), Color.white);
        }
        else
        {
            // compound bow: riser, short limbs, cam wheels top and bottom, double cables
            Art.P(Cube, root, new Vector3(0, 0, 0.17f), new Vector3(0.05f, 0.5f, 0.08f), limb);
            Art.P(Cube, root, new Vector3(0, 0, 0.19f), new Vector3(0.06f, 0.12f, 0.06f), Grip);
            for (int s = -1; s <= 1; s += 2)
            {
                Art.P(Cube, root, new Vector3(0, s * 0.386f, 0.087f), new Vector3(0.05f, 0.3f, 0.04f), new Vector3(-s * 25f, 0, 0), Art.Hex("#E85D4A"));
                Art.P(Cyl, root, new Vector3(0, s * 0.522f, 0.023f), new Vector3(0.09f, 0.015f, 0.09f), new Vector3(0, 0, 90), Steel);
            }
            Art.P(Cube, root, new Vector3(0, 0, 0.023f), new Vector3(0.01f, 1.04f, 0.01f), Color.white);
            Art.P(Cube, root, new Vector3(0.015f, 0, 0.06f), new Vector3(0.006f, 1.0f, 0.006f), Art.Hex("#555555"));
        }
    }

    // resource nodes ---------------------------------------------------
    // trees pick a look from their position, so the same spot always grows the same kind of tree
    static int Pick(Transform p, int n)
    {
        var w = p.position;
        int h = Mathf.FloorToInt(w.x * 1.7f) * 73856093 ^ Mathf.FloorToInt(w.z * 1.7f) * 19349663;
        return (h & 0x7fffffff) % n;
    }

    static Color Sh(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

    public static Transform RoundTree(Transform p, bool collider = true)
    {
        var o = Override("RoundTree", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        int kind = Pick(p, 5);
        switch (kind)
        {
            case 0: // classic oak, two-tone canopy and a little branch
                Art.P(Cyl, v, new Vector3(0, 1.1f, 0), new Vector3(0.4f, 1.1f, 0.4f), Wood, collider);
                Art.P(Cyl, v, new Vector3(0.35f, 1.7f, 0), new Vector3(0.12f, 0.35f, 0.12f), new Vector3(0, 0, -40), Wood);
                Art.P(Sphere, v, new Vector3(0, 2.8f, 0), new Vector3(2.4f, 2.1f, 2.4f), Leaf);
                Art.P(Sphere, v, new Vector3(0.6f, 2.3f, 0.5f), Vector3.one * 1.5f, Leaf2);
                Art.P(Sphere, v, new Vector3(-0.5f, 3.4f, -0.3f), Vector3.one * 1.3f, Leaf2);
                Art.P(Sphere, v, new Vector3(-0.7f, 2.5f, 0.6f), Vector3.one * 1.1f, Sh(Leaf, 0.9f));
                break;
            case 1: // birch: white trunk with dark marks, tall light canopy
            {
                Color bark = Art.Hex("#ECE8DF"), mark = Art.Hex("#3D3A36"), lf = Art.Hex("#A8D86A");
                Art.P(Cyl, v, new Vector3(0, 1.4f, 0), new Vector3(0.28f, 1.4f, 0.28f), bark, collider);
                for (int i = 0; i < 5; i++)
                    Art.P(Cube, v, new Vector3((i % 2 == 0 ? 1 : -1) * 0.1f, 0.4f + i * 0.45f, 0.12f - (i % 3) * 0.1f), new Vector3(0.12f, 0.04f, 0.1f), new Vector3(0, i * 70, 0), mark);
                Art.P(Sphere, v, new Vector3(0, 3.0f, 0), new Vector3(1.6f, 2.4f, 1.6f), lf);
                Art.P(Sphere, v, new Vector3(0.35f, 2.4f, 0.2f), new Vector3(1.1f, 1.4f, 1.1f), Sh(lf, 0.9f));
                Art.P(Sphere, v, new Vector3(-0.2f, 3.9f, -0.1f), new Vector3(0.9f, 1.1f, 0.9f), Art.Hex("#BCE57E"));
                break;
            }
            case 2: // apple tree: round canopy with red fruit
                Art.P(Cyl, v, new Vector3(0, 0.9f, 0), new Vector3(0.38f, 0.9f, 0.38f), Wood, collider);
                Art.P(Sphere, v, new Vector3(0, 2.4f, 0), new Vector3(2.6f, 1.9f, 2.6f), Art.Hex("#5FB24A"));
                Art.P(Sphere, v, new Vector3(0.5f, 2.9f, 0.3f), Vector3.one * 1.3f, Art.Hex("#74C45A"));
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 40f * Mathf.Deg2Rad, r = 1.15f + (i % 2) * 0.1f;
                    Art.P(Sphere, v, new Vector3(Mathf.Cos(a) * r, 2.0f + (i % 3) * 0.4f, Mathf.Sin(a) * r), Vector3.one * 0.2f, Art.Hex("#E0314B"));
                }
                Art.P(Sphere, v, new Vector3(0.9f, 0.08f, 0.6f), Vector3.one * 0.18f, Art.Hex("#E0314B")); // fallen apple
                break;
            case 3: // autumn maple: orange canopy, leaves on the ground
            {
                Color a1 = Art.Hex("#E8903C"), a2 = Art.Hex("#D9603A"), a3 = Art.Hex("#F2C14E");
                Art.P(Cyl, v, new Vector3(0, 1.1f, 0), new Vector3(0.36f, 1.1f, 0.36f), DarkWood, collider);
                Art.P(Sphere, v, new Vector3(0, 2.7f, 0), new Vector3(2.3f, 1.9f, 2.3f), a1);
                Art.P(Sphere, v, new Vector3(-0.55f, 2.3f, 0.4f), Vector3.one * 1.3f, a2);
                Art.P(Sphere, v, new Vector3(0.45f, 3.3f, -0.2f), Vector3.one * 1.2f, a3);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 61f * Mathf.Deg2Rad, r = 0.8f + (i % 3) * 0.35f;
                    Art.P(Cube, v, new Vector3(Mathf.Cos(a) * r, 0.02f, Mathf.Sin(a) * r), new Vector3(0.22f, 0.02f, 0.16f), new Vector3(0, i * 37, 0), i % 2 == 0 ? a1 : a2);
                }
                break;
            }
            default: // bushy forked tree, wide and low
                Art.P(Cyl, v, new Vector3(0, 0.55f, 0), new Vector3(0.42f, 0.55f, 0.42f), Wood, collider);
                Art.P(Cyl, v, new Vector3(-0.3f, 1.35f, 0), new Vector3(0.25f, 0.5f, 0.25f), new Vector3(0, 0, 25), Wood);
                Art.P(Cyl, v, new Vector3(0.3f, 1.35f, 0.05f), new Vector3(0.25f, 0.5f, 0.25f), new Vector3(0, 0, -25), Wood);
                Art.P(Sphere, v, new Vector3(-0.7f, 2.2f, 0), new Vector3(1.9f, 1.4f, 1.9f), Art.Hex("#4E9A3E"));
                Art.P(Sphere, v, new Vector3(0.7f, 2.3f, 0.1f), new Vector3(1.8f, 1.4f, 1.8f), Art.Hex("#5FA04A"));
                Art.P(Sphere, v, new Vector3(0, 2.75f, -0.2f), new Vector3(1.6f, 1.2f, 1.6f), Leaf);
                break;
        }
        return NewArt.Wrap(v, kind == 2 ? "AppleTree" : "OakTree");
    }

    public static Transform PineTree(Transform p, bool collider = true)
    {
        var o = Override("PineTree", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        switch (Pick(p, 4))
        {
            case 0: // classic three-tier pine
                Art.P(Cyl, v, new Vector3(0, 0.9f, 0), new Vector3(0.32f, 0.9f, 0.32f), DarkWood, collider);
                Art.P(Cube, v, new Vector3(0, 1.9f, 0), new Vector3(2.2f, 1.1f, 2.2f), new Vector3(0, 45, 0), Pine);
                Art.P(Cube, v, new Vector3(0, 2.8f, 0), new Vector3(1.6f, 1f, 1.6f), new Vector3(0, 20, 0), Pine);
                Art.P(Cube, v, new Vector3(0, 3.6f, 0), new Vector3(1f, 0.9f, 1f), new Vector3(0, 60, 0), Art.Hex("#4FA35E"));
                break;
            case 1: // tall dark spruce
            {
                Color c = Art.Hex("#2F7A48");
                Art.P(Cyl, v, new Vector3(0, 1.0f, 0), new Vector3(0.28f, 1.0f, 0.28f), DarkWood, collider);
                for (int i = 0; i < 5; i++)
                {
                    float w = 1.9f - i * 0.36f;
                    Art.P(Cube, v, new Vector3(0, 1.5f + i * 0.75f, 0), new Vector3(w, 0.75f, w), new Vector3(0, i * 25 + 10, 0), i % 2 == 0 ? c : Sh(c, 1.12f));
                }
                Art.P(Cube, v, new Vector3(0, 5.2f, 0), new Vector3(0.12f, 0.5f, 0.12f), Sh(c, 1.2f));
                break;
            }
            case 2: // fir made of stacked discs
            {
                Color c = Art.Hex("#3E8E4F");
                Art.P(Cyl, v, new Vector3(0, 0.7f, 0), new Vector3(0.3f, 0.7f, 0.3f), DarkWood, collider);
                for (int i = 0; i < 4; i++)
                {
                    float w = 2.4f - i * 0.5f;
                    Art.P(Cyl, v, new Vector3(0, 1.4f + i * 0.72f, 0), new Vector3(w, 0.22f, w), i % 2 == 0 ? c : Sh(c, 1.15f));
                    Art.P(Cyl, v, new Vector3(0, 1.2f + i * 0.72f, 0), new Vector3(w * 0.75f, 0.12f, w * 0.75f), Sh(c, 0.8f));
                }
                Art.P(Sphere, v, new Vector3(0, 4.2f, 0), new Vector3(0.5f, 0.7f, 0.5f), Sh(c, 1.15f));
                break;
            }
            default: // young pine with cones on the ground
            {
                Color c = Art.Hex("#5DAE5E");
                Art.P(Cyl, v, new Vector3(0, 0.6f, 0), new Vector3(0.24f, 0.6f, 0.24f), DarkWood, collider);
                Art.P(Cube, v, new Vector3(0, 1.4f, 0), new Vector3(1.7f, 0.9f, 1.7f), new Vector3(0, 30, 0), c);
                Art.P(Cube, v, new Vector3(0, 2.15f, 0), new Vector3(1.1f, 0.8f, 1.1f), new Vector3(0, 70, 0), Sh(c, 1.1f));
                Art.P(Cube, v, new Vector3(0, 2.75f, 0), new Vector3(0.55f, 0.55f, 0.55f), new Vector3(0, 15, 0), Sh(c, 1.18f));
                for (int i = 0; i < 3; i++)
                    Art.P(Sphere, v, new Vector3(0.6f - i * 0.5f, 0.07f, 0.5f - i * 0.45f), new Vector3(0.12f, 0.14f, 0.12f), Art.Hex("#7A5234"));
                break;
            }
        }
        return NewArt.Wrap(v, "PineTree");
    }

    public static Transform DeadTree(Transform p)
    {
        var o = Override("DeadTree", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Color c = Art.Hex("#7A6A5A"), d = Art.Hex("#5E5146");
        switch (Pick(p, 3))
        {
            case 0:
                Art.P(Cyl, v, new Vector3(0, 1.3f, 0), new Vector3(0.3f, 1.3f, 0.3f), c, true);
                Art.P(Cube, v, new Vector3(0.4f, 2.1f, 0), new Vector3(0.9f, 0.12f, 0.12f), new Vector3(0, 0, 35), c);
                Art.P(Cube, v, new Vector3(-0.35f, 1.7f, 0.1f), new Vector3(0.7f, 0.1f, 0.1f), new Vector3(0, 20, -40), c);
                Art.P(Cube, v, new Vector3(0.1f, 2.7f, -0.1f), new Vector3(0.08f, 0.5f, 0.08f), new Vector3(15, 0, 10), d);
                break;
            case 1: // snapped trunk with jagged top and a fallen piece
                Art.P(Cyl, v, new Vector3(0, 0.75f, 0), new Vector3(0.42f, 0.75f, 0.42f), c, true);
                Art.P(Cube, v, new Vector3(0.08f, 1.6f, 0), new Vector3(0.2f, 0.35f, 0.25f), new Vector3(0, 0, -15), d);
                Art.P(Cube, v, new Vector3(-0.1f, 1.55f, 0.05f), new Vector3(0.15f, 0.25f, 0.2f), new Vector3(0, 30, 20), c);
                Art.P(Cyl, v, new Vector3(1.2f, 0.18f, 0.3f), new Vector3(0.32f, 0.9f, 0.32f), new Vector3(0, 30, 90), c);
                Art.P(Sphere, v, new Vector3(-0.35f, 0.15f, 0.3f), new Vector3(0.5f, 0.25f, 0.4f), Vine);
                break;
            default: // twisted, leaning, lots of thin branches
                Art.P(Cyl, v, new Vector3(0, 1.0f, 0), new Vector3(0.28f, 1.0f, 0.28f), new Vector3(0, 0, 6), d, true);
                Art.P(Cyl, v, new Vector3(-0.15f, 2.4f, 0), new Vector3(0.2f, 0.6f, 0.2f), new Vector3(0, 0, 18), d);
                for (int i = 0; i < 4; i++)
                    Art.P(Cube, v, new Vector3((i % 2 == 0 ? 0.35f : -0.4f), 1.6f + i * 0.35f, (i - 1.5f) * 0.12f), new Vector3(0.75f - i * 0.1f, 0.07f, 0.07f), new Vector3(0, i * 50, (i % 2 == 0 ? 30 : -30)), c);
                break;
        }
        return NewArt.Wrap(v, "DeadTree");
    }

    public static Transform Rock(Transform p)
    {
        var o = Override("Rock", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Sphere, v, new Vector3(0, 0.4f, 0), new Vector3(1.6f, 1.0f, 1.3f), Stone, true);
        Art.P(Sphere, v, new Vector3(0.6f, 0.25f, 0.4f), new Vector3(0.7f, 0.5f, 0.6f), Art.Hex("#868A90"));
        Art.P(Cube, v, new Vector3(-0.2f, 0.75f, 0.1f), new Vector3(0.5f, 0.3f, 0.4f), new Vector3(10, 30, 15), Art.Hex("#A8ABB0"));
        return NewArt.Wrap(v, "StoneNode");
    }

    // a rock with chunks of ore sticking out (iron: rusty red, copper: orange + green, coal: black, gold: shiny)
    public static Transform OreRock(Transform p, Res r)
    {
        var v = Art.Node("vis", p, Vector3.zero);
        Color rock = r == Res.Coal ? Art.Hex("#4A4A4E") : Art.Hex("#7E7A76");
        Art.P(Sphere, v, new Vector3(0, 0.4f, 0), new Vector3(1.5f, 0.95f, 1.25f), rock, true);
        Art.P(Sphere, v, new Vector3(-0.55f, 0.25f, 0.3f), new Vector3(0.7f, 0.5f, 0.6f), r == Res.Coal ? Art.Hex("#3A3A3E") : Art.Hex("#6E6A66"));
        Color ore = Data.ResColors[(int)r], ore2 = r == Res.Copper ? Art.Hex("#4FA88A") : r == Res.Coal ? Art.Hex("#141416") : r == Res.Gold ? Art.Hex("#FFE58A") : Art.Hex("#8A4A35");
        float glow = r == Res.Gold ? 0.8f : 0f;
        Vector3[] at = { new Vector3(0.35f, 0.7f, 0.2f), new Vector3(-0.2f, 0.82f, -0.15f), new Vector3(0.55f, 0.45f, -0.35f), new Vector3(-0.45f, 0.55f, 0.45f), new Vector3(0.1f, 0.5f, 0.6f) };
        for (int i = 0; i < at.Length; i++)
            Art.P(Cube, v, at[i], Vector3.one * (0.22f + (i % 2) * 0.08f), new Vector3(i * 37, i * 53, i * 21), i % 3 == 2 ? ore2 : ore, false, glow);
        return NewArt.Wrap(v, r == Res.Iron ? "IronOre" : r == Res.Copper ? "CopperOre" : r == Res.Gold ? "GoldOre" : r == Res.Coal ? "Coal" : null);
    }

    // the Forge: stone furnace with a chimney and a glowing mouth, an anvil, a coal pile
    public static Transform Forge(Transform t)
    {
        var v = Art.Node("Forge", t, Vector3.zero);
        Color stone = Art.Hex("#8E8A84"), dark = Art.Hex("#5E5A55");
        Art.P(Cube, v, new Vector3(-0.6f, 0.75f, 0.2f), new Vector3(1.6f, 1.5f, 1.4f), stone, true);
        Art.P(Cube, v, new Vector3(-0.6f, 1.55f, 0.2f), new Vector3(1.7f, 0.12f, 1.5f), dark);
        Art.P(Cube, v, new Vector3(-0.9f, 2.4f, 0.5f), new Vector3(0.5f, 1.7f, 0.5f), dark, true);
        Art.P(Cube, v, new Vector3(-0.6f, 0.55f, -0.51f), new Vector3(0.8f, 0.6f, 0.04f), Art.Hex("#FF8A3D"), false, 2.5f);
        Art.P(Cube, v, new Vector3(-0.6f, 0.9f, -0.52f), new Vector3(0.95f, 0.12f, 0.06f), dark);
        // anvil on a stump
        Art.P(Cyl, v, new Vector3(1f, 0.3f, -0.1f), new Vector3(0.5f, 0.3f, 0.5f), DarkWood, true);
        Art.P(Cube, v, new Vector3(1f, 0.68f, -0.1f), new Vector3(0.7f, 0.16f, 0.3f), Art.Hex("#3E4248"));
        Art.P(Cube, v, new Vector3(1.38f, 0.7f, -0.1f), new Vector3(0.14f, 0.1f, 0.18f), Art.Hex("#3E4248"));
        Art.P(Cube, v, new Vector3(1f, 0.56f, -0.1f), new Vector3(0.36f, 0.14f, 0.22f), Art.Hex("#3E4248"));
        // coal pile + bucket
        for (int i = 0; i < 6; i++) Art.P(Cube, v, new Vector3(0.4f + (i % 3) * 0.22f, 0.1f + (i / 3) * 0.12f, 0.9f + (i % 2) * 0.1f), Vector3.one * 0.2f, new Vector3(i * 30, i * 50, 0), Art.Hex("#222226"));
        Art.P(Cyl, v, new Vector3(1.4f, 0.22f, 0.8f), new Vector3(0.3f, 0.22f, 0.3f), Art.Hex("#6B6F75"));
        var forge = NewArt.Wrap(v, "Forge");
        // the glow from the fire: the blocks' firebox opens on -z, the model's on +z (v0.41)
        Art.PointLight(v, new Vector3(-0.6f, 0.7f, NewArt.Has("Forge") ? 0.9f : -0.9f), new Color(1f, 0.55f, 0.25f), 5f, 1.4f);
        return forge;
    }

    public static Transform ScrapPile(Transform p)
    {
        var o = Override("ScrapPile", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Cube, v, new Vector3(0, 0.3f, 0), new Vector3(1.4f, 0.6f, 1.1f), new Vector3(0, 10, 5), Rust, true);
        Art.P(Cube, v, new Vector3(0.3f, 0.75f, 0.1f), new Vector3(0.8f, 0.35f, 0.6f), new Vector3(15, 40, 0), Art.Hex("#7D8A96"));
        Art.P(Cyl, v, new Vector3(-0.5f, 0.7f, -0.2f), new Vector3(0.6f, 0.08f, 0.6f), new Vector3(70, 0, 0), Art.Hex("#2E2E2E"));
        Art.P(Cube, v, new Vector3(0.1f, 1.0f, -0.2f), new Vector3(0.1f, 0.6f, 0.1f), new Vector3(0, 0, 30), Art.Hex("#C77A3A"));
        return NewArt.Wrap(v, "ScrapPile");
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
        return NewArt.Wrap(v, "FiberBush");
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
        return NewArt.Wrap(v, "BerryBush");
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
        return NewArt.Wrap(v, "CrystalNode");
    }

    // props ------------------------------------------------------------


    public static void Car(Transform parent, Vector3 pos, float rot, Color c, string key = "RustyCar")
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
        NewArt.Apply(t, key);
    }

    public static Transform Building(Transform parent, Vector3 pos, Vector3 size, float rot, bool detail = false, string key = "CityBuilding")
    {
        var t = Art.Node("Building", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        var ov = Override("Building", t); if (ov != null) { ov.localScale = new Vector3(size.x / 6f, size.y / 10f, size.z / 6f); return t; }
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
            NewArt.Apply(t, key, NewArt.Fit.Stretch);
            return t;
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
        NewArt.Apply(t, key, NewArt.Fit.Stretch);
        var fa = t.gameObject.AddComponent<Fader>();
        fa.occludeAlpha = 0.35f;
        fa.Add(t);
        return t;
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
        NewArt.Apply(t, "Rubble");
        Art.Solid(t, new Vector3(0, 0.45f, 0), new Vector3(1.7f, 0.9f, 1.7f));
    }

    public static void Log(Transform parent, Vector3 pos, float rot, float len)
    {
        var t = Art.Node("Log", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cyl, t, Vector3.up * 0.35f, new Vector3(0.7f, len / 2, 0.7f), new Vector3(0, 0, 90), Wood, true);
        NewArt.Apply(t, "FallenLog", NewArt.Fit.Stretch, align: true);
    }

    public static void Mushroom(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Mushroom", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.15f, 0.12f), Color.white);
        Art.P(Sphere, t, new Vector3(0, 0.32f, 0), new Vector3(0.4f, 0.2f, 0.4f), Art.Hex("#E04848"));
        NewArt.Apply(t, "Mushrooms");
    }

    public static void Grass(Transform parent, Vector3 pos, Color c)
    {
        var t = Art.Node("Grass", parent, pos);
        for (int i = 0; i < 3; i++)
            Art.P(Cube, t, new Vector3((i - 1) * 0.12f, 0.18f, 0), new Vector3(0.05f, 0.36f, 0.05f), new Vector3(0, 0, (i - 1) * 20), c);
        NewArt.Apply(t, "GrassTuft");
    }

    public static Transform LampPost(Transform parent, Vector3 pos)
    {
        // a lantern hanging from a little crook (the light sits at 2.6 m)
        var t = Art.Node("Lamp", parent, pos);
        Color iron = Art.Hex("#3D3D3D");
        Art.P(Cube, t, new Vector3(-0.35f, 0.1f, 0), new Vector3(0.36f, 0.2f, 0.36f), Stone);
        Art.P(Cyl, t, new Vector3(-0.35f, 1.5f, 0), new Vector3(0.12f, 1.4f, 0.12f), iron, true);
        Art.P(Cube, t, new Vector3(-0.15f, 2.95f, 0), new Vector3(0.5f, 0.06f, 0.06f), iron);
        Art.P(Cube, t, new Vector3(-0.27f, 2.8f, 0), new Vector3(0.04f, 0.3f, 0.04f), new Vector3(0, 0, -40), iron);
        Art.P(Cube, t, new Vector3(0, 2.85f, 0), new Vector3(0.02f, 0.18f, 0.02f), iron);
        Art.P(Cube, t, new Vector3(0, 2.72f, 0), new Vector3(0.3f, 0.06f, 0.3f), iron);
        Art.P(Cube, t, new Vector3(0, 2.52f, 0), new Vector3(0.22f, 0.34f, 0.22f), Art.Hex("#FFE7A0"), false, 1.5f);
        Art.P(Cube, t, new Vector3(0, 2.33f, 0), new Vector3(0.26f, 0.05f, 0.26f), iron);
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(i < 2 ? -0.12f : 0.12f, 2.52f, i % 2 == 0 ? -0.12f : 0.12f), new Vector3(0.03f, 0.36f, 0.03f), iron);
        return NewArt.Wrap(t, "LampPost");
    }

    public static Transform Fence(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Fence", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Color post = Art.Hex("#8B5A2B"), picket = Art.Hex("#C8955D");
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, t, new Vector3(s * 0.95f, 0.55f, 0), new Vector3(0.16f, 1.1f, 0.16f), post, true);
            Art.P(Cube, t, new Vector3(s * 0.95f, 1.13f, 0), new Vector3(0.2f, 0.06f, 0.2f), DarkWood);
        }
        Art.P(Cube, t, new Vector3(0, 0.75f, 0.06f), new Vector3(1.9f, 0.1f, 0.06f), post);
        Art.P(Cube, t, new Vector3(0, 0.3f, 0.06f), new Vector3(1.9f, 0.1f, 0.06f), post);
        for (int i = 0; i < 6; i++)
        {
            float x = -0.7f + i * 0.28f, h = 0.85f + (i % 2) * 0.06f;
            Art.P(Cube, t, new Vector3(x, h / 2, 0.11f), new Vector3(0.16f, h, 0.04f), picket);
            Art.P(Cube, t, new Vector3(x, h, 0.11f), new Vector3(0.113f, 0.113f, 0.04f), new Vector3(0, 0, 45), picket); // pointed top
        }
        return NewArt.Wrap(t, "Fence");
    }

    // a straight picket fence from a to b: posts every ~2m, two rails, evenly spaced pickets
    public static Transform FenceRun(Transform parent, Vector3 a, Vector3 b, bool startPost, bool endPost)
    {
        Vector3 d = b - a; d.y = 0;
        float len = d.magnitude;
        var t = Art.Node("Fence", parent, (a + b) / 2f);
        t.localEulerAngles = new Vector3(0, Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg, 0); // local x runs from a to b
        Color post = Art.Hex("#7A4E27"), rail = Art.Hex("#8B5A2B"), picket = Art.Hex("#BF8C55");
        int posts = Mathf.Max(1, Mathf.RoundToInt(len / 2.1f));
        for (int i = 0; i <= posts; i++)
        {
            if ((i == 0 && !startPost) || (i == posts && !endPost)) continue;
            float x = -len / 2f + len * i / posts;
            Art.P(Cube, t, new Vector3(x, 0.55f, 0), new Vector3(0.16f, 1.1f, 0.16f), post, true);
            Art.P(Cube, t, new Vector3(x, 1.13f, 0), new Vector3(0.2f, 0.06f, 0.2f), DarkWood);
        }
        Art.P(Cube, t, new Vector3(0, 0.75f, 0.06f), new Vector3(len, 0.1f, 0.06f), rail);
        Art.P(Cube, t, new Vector3(0, 0.3f, 0.06f), new Vector3(len, 0.1f, 0.06f), rail);
        int pickets = Mathf.FloorToInt((len - 0.3f) / 0.3f);
        float start = -(pickets - 1) * 0.3f / 2f;
        for (int i = 0; i < pickets; i++)
        {
            float x = start + i * 0.3f;
            if (Mathf.Abs(Mathf.Repeat(x + len / 2f + len / posts / 2f, len / posts) - len / posts / 2f) < 0.17f) continue; // leave room at the posts
            Art.P(Cube, t, new Vector3(x, 0.45f, 0.11f), new Vector3(0.16f, 0.9f, 0.04f), picket);
            Art.P(Cube, t, new Vector3(x, 0.9f, 0.11f), new Vector3(0.113f, 0.113f, 0.04f), new Vector3(0, 0, 45), picket);
        }
        if (NewArt.Has("Fence"))
        {
            // one fence model per post-to-post stretch
            var blocks = NewArt.Shown(t);
            float seg = len / posts;
            for (int i = 0; i < posts; i++)
                NewArt.Box(t, "Fence", new Vector3(-len / 2f + seg * (i + 0.5f), 0, 0.05f), new Vector3(seg + 0.1f, 1.15f, 0.25f), 0, NewArt.Fit.Stretch, true);
            NewArt.Hide(blocks);
        }
        return t;
    }

    // taller post with a little lantern, either side of a camp entrance
    public static Transform GatePost(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Gate post", parent, pos);
        Art.P(Cube, t, new Vector3(0, 0.9f, 0), new Vector3(0.26f, 1.8f, 0.26f), Art.Hex("#6B4423"), true);
        Art.P(Cube, t, new Vector3(0, 1.84f, 0), new Vector3(0.34f, 0.08f, 0.34f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 2.0f, 0), new Vector3(0.18f, 0.22f, 0.18f), Art.Hex("#FFD58A"), false, 1.5f);
        Art.P(Cube, t, new Vector3(0, 2.14f, 0), new Vector3(0.24f, 0.05f, 0.24f), DarkWood);
        return t;
    }

    public static Light Campfire(Transform parent, Vector3 pos, bool solid = true)
    {
        var t = Art.Node("Campfire", parent, pos);
        for (int i = 0; i < 9; i++)
        {
            float a = i * 40f * Mathf.Deg2Rad, sz = 0.3f + (i % 3) * 0.06f;
            Art.P(Sphere, t, new Vector3(Mathf.Cos(a) * 0.72f, 0.1f, Mathf.Sin(a) * 0.72f), new Vector3(sz * 1.2f, sz * 0.75f, sz), new Vector3(0, i * 40, 0), i % 2 == 0 ? Stone : Art.Hex("#868A90"));
        }
        Art.P(Cyl, t, new Vector3(0, 0.03f, 0), new Vector3(1.1f, 0.02f, 1.1f), Art.Hex("#3A3029")); // ash
        for (int i = 0; i < 4; i++) // log teepee
        {
            var lg = Art.Node("log", t, Vector3.zero);
            lg.localEulerAngles = new Vector3(0, i * 90 + 20, 0);
            Art.P(Cyl, lg, new Vector3(0, 0.3f, 0.22f), new Vector3(0.12f, 0.36f, 0.12f), new Vector3(-35, 0, 0), i % 2 == 0 ? DarkWood : Wood);
        }
        Art.P(Sphere, t, new Vector3(0, 0.12f, 0), new Vector3(0.5f, 0.15f, 0.5f), Art.Hex("#FF5A1F"), false, 2f); // embers
        Art.P(Sphere, t, new Vector3(0, 0.42f, 0), new Vector3(0.42f, 0.62f, 0.42f), Art.Hex("#FF9A2E"), false, 3f);
        Art.P(Sphere, t, new Vector3(0.05f, 0.62f, 0.03f), new Vector3(0.24f, 0.42f, 0.24f), Art.Hex("#FFE14D"), false, 3f);
        Art.P(Sphere, t, new Vector3(-0.12f, 0.35f, -0.08f), new Vector3(0.2f, 0.32f, 0.2f), Art.Hex("#FFB43A"), false, 3f);
        NewArt.Apply(t, "Campfire");
        if (solid) Art.Solid(t, new Vector3(0, 0.4f, 0), new Vector3(1.2f, 0.8f, 1.2f));
        return Art.PointLight(t, new Vector3(0, 1f, 0), Art.Hex("#FFB25C"), 8f, 2.5f);
    }

    public static void Planter(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Planter", parent, pos);
        Color slat = Art.Hex("#A9713D");
        Art.P(Cube, t, new Vector3(0, 0.27f, 0), new Vector3(1.36f, 0.5f, 0.66f), Sh(slat, 0.8f), true);
        for (int i = 0; i < 3; i++) // slats on the front and back
            for (int s = -1; s <= 1; s += 2)
                Art.P(Cube, t, new Vector3(0, 0.1f + i * 0.17f, s * 0.34f), new Vector3(1.42f, 0.14f, 0.04f), i % 2 == 0 ? slat : Sh(slat, 1.1f));
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(i < 2 ? -0.68f : 0.68f, 0.27f, i % 2 == 0 ? -0.34f : 0.34f), new Vector3(0.08f, 0.56f, 0.08f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 0.53f, 0), new Vector3(1.3f, 0.03f, 0.6f), Art.Hex("#5A4030")); // soil
        Color[] f = { Art.Hex("#FF6F91"), Art.Hex("#FFD166"), Art.Hex("#7AD3FF"), Art.Hex("#FFFFFF"), Art.Hex("#B39DFF") };
        for (int i = 0; i < 5; i++)
        {
            float x = -0.5f + i * 0.25f, z = (i % 2 == 0 ? -0.1f : 0.12f), h = 0.25f + (i % 3) * 0.08f;
            Art.P(Cube, t, new Vector3(x, 0.55f + h / 2, z), new Vector3(0.03f, h, 0.03f), Leaf);
            Art.P(Cube, t, new Vector3(x + 0.06f, 0.6f, z), new Vector3(0.12f, 0.03f, 0.06f), new Vector3(0, 0, 25), Leaf2);
            Art.P(Sphere, t, new Vector3(x, 0.57f + h, z), new Vector3(0.2f, 0.12f, 0.2f), f[i]);
            Art.P(Sphere, t, new Vector3(x, 0.6f + h, z), Vector3.one * 0.07f, Art.Hex("#F2C14E"));
        }
        NewArt.Apply(t, "Planter");
    }

    public static void Bench(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Bench", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Color w = Art.Hex("#B5834F"), iron = Art.Hex("#3D3D3D");
        for (int i = 0; i < 3; i++) Art.P(Cube, t, new Vector3(0, 0.46f, -0.16f + i * 0.15f), new Vector3(1.8f, 0.06f, 0.12f), w, i == 1);
        for (int i = 0; i < 2; i++) Art.P(Cube, t, new Vector3(0, 0.72f + i * 0.2f, 0.24f), new Vector3(1.8f, 0.12f, 0.05f), new Vector3(-8, 0, 0), w);
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, t, new Vector3(s * 0.8f, 0.22f, -0.12f), new Vector3(0.06f, 0.45f, 0.06f), iron);
            Art.P(Cube, t, new Vector3(s * 0.8f, 0.45f, 0.22f), new Vector3(0.06f, 0.9f, 0.06f), new Vector3(-8, 0, 0), iron);
            Art.P(Cube, t, new Vector3(s * 0.8f, 0.62f, 0.0f), new Vector3(0.07f, 0.05f, 0.45f), iron); // armrest
        }
        NewArt.Apply(t, "Bench");
    }

    // child 2 is the lid (caches and supply crates tip it open). deco: a plain stacked crate, no lid to open
    public static void Crate(Transform t, Color c, bool deco = false)
    {
        Art.P(Cube, t, new Vector3(0, 0.4f, 0), new Vector3(1f, 0.8f, 0.8f), c, true);
        Art.P(Cube, t, new Vector3(0, 0.4f, 0.41f), new Vector3(1.02f, 0.12f, 0.02f), Models.DarkWood);
        Art.P(Cube, t, new Vector3(0, 0.82f, 0), new Vector3(1.05f, 0.06f, 0.85f), Models.DarkWood);
        if (deco) { NewArt.Apply(t, "Crate"); return; }
        var m = NewArt.Apply(t, "LootCrate");
        var ml = NewArt.Child(m, "lid");
        if (ml != null) ml.SetParent(t.GetChild(2), true); // the model's lid swings with the block one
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
        Color top = Art.Hex("#C08A55"), top2 = Art.Hex("#B07A45"), steel = Art.Hex("#8C99A6"), dark = Art.Hex("#3D3D3D");
        // two-tone plank top on chunky legs
        for (int i = 0; i < 3; i++)
            Art.P(Cube, t, new Vector3(0, 0.88f, -0.37f + i * 0.37f), new Vector3(2.3f, 0.12f, 0.36f), i % 2 == 0 ? top : top2, i == 1);
        for (int i = 0; i < 4; i++)
            Art.P(Cube, t, new Vector3(i < 2 ? -1.02f : 1.02f, 0.41f, i % 2 == 0 ? -0.45f : 0.45f), new Vector3(0.14f, 0.82f, 0.14f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 0.2f, 0), new Vector3(2.0f, 0.06f, 0.9f), Art.Hex("#9C6B3C")); // lower shelf
        Art.P(Cube, t, new Vector3(-0.1f, 0.45f, -0.5f), new Vector3(1.9f, 0.06f, 0.05f), new Vector3(0, 0, 12), DarkWood); // brace
        // drawer block on the right
        Art.P(Cube, t, new Vector3(0.7f, 0.55f, 0), new Vector3(0.6f, 0.5f, 0.85f), Art.Hex("#9C6B3C"));
        for (int i = 0; i < 2; i++)
        {
            Art.P(Cube, t, new Vector3(0.7f, 0.43f + i * 0.24f, -0.43f), new Vector3(0.52f, 0.2f, 0.03f), top);
            Art.P(Cube, t, new Vector3(0.7f, 0.43f + i * 0.24f, -0.455f), new Vector3(0.12f, 0.03f, 0.02f), Houses.Brass);
        }
        // timber stacked on the shelf
        for (int i = 0; i < 3; i++) Art.P(Cube, t, new Vector3(-0.6f + i * 0.04f, 0.27f + i * 0.08f, 0.05f), new Vector3(1.0f, 0.07f, 0.16f), new Vector3(0, i * 6, 0), i % 2 == 0 ? Art.Hex("#D9B27C") : top);
        // vise on the front-left corner
        Art.P(Cube, t, new Vector3(-0.9f, 1.02f, -0.48f), new Vector3(0.22f, 0.16f, 0.2f), Art.Hex("#4F6D7A"));
        Art.P(Cube, t, new Vector3(-0.9f, 1.02f, -0.62f), new Vector3(0.2f, 0.14f, 0.06f), Art.Hex("#4F6D7A"));
        Art.P(Cyl, t, new Vector3(-0.9f, 1.0f, -0.72f), new Vector3(0.03f, 0.1f, 0.03f), new Vector3(90, 0, 0), steel);
        // on the bench: plans, hammer, saw, box of nails, mug
        Art.P(Cube, t, new Vector3(-0.15f, 0.945f, 0.05f), new Vector3(0.6f, 0.01f, 0.42f), new Vector3(0, 10, 0), Art.Hex("#5B8FC7"));
        for (int i = 0; i < 3; i++) Art.P(Cube, t, new Vector3(-0.15f, 0.952f, -0.05f + i * 0.1f), new Vector3(0.45f, 0.005f, 0.015f), new Vector3(0, 10, 0), Color.white);
        Art.P(Cube, t, new Vector3(0.35f, 0.96f, -0.25f), new Vector3(0.05f, 0.04f, 0.32f), new Vector3(0, 30, 0), Wood);
        Art.P(Cube, t, new Vector3(0.42f, 0.98f, -0.38f), new Vector3(0.16f, 0.06f, 0.06f), new Vector3(0, 30, 0), dark);
        Art.P(Cube, t, new Vector3(-0.55f, 0.955f, -0.3f), new Vector3(0.45f, 0.01f, 0.13f), new Vector3(0, -15, 0), steel);
        Art.P(Cube, t, new Vector3(-0.32f, 0.97f, -0.35f), new Vector3(0.1f, 0.04f, 0.08f), new Vector3(0, -15, 0), Art.Hex("#B5332E"));
        Art.P(Cube, t, new Vector3(0.75f, 0.99f, 0.25f), new Vector3(0.22f, 0.1f, 0.16f), Art.Hex("#7A5234"));
        Art.P(Cyl, t, new Vector3(1.0f, 1.0f, -0.25f), new Vector3(0.1f, 0.07f, 0.1f), Art.Hex("#E8E0D0"));
        // pegboard with tool outlines
        Art.P(Cube, t, new Vector3(0, 1.62f, 0.53f), new Vector3(2.3f, 1.25f, 0.08f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 1.62f, 0.48f), new Vector3(2.1f, 1.1f, 0.02f), Art.Hex("#D9B27C"));
        for (int x = 0; x < 9; x++)
            for (int y = 0; y < 4; y++)
                Art.P(Cube, t, new Vector3(-0.95f + x * 0.24f, 1.2f + y * 0.27f, 0.468f), new Vector3(0.025f, 0.025f, 0.005f), Art.Hex("#A8834F"));
        Art.P(Cube, t, new Vector3(-0.75f, 1.7f, 0.45f), new Vector3(0.06f, 0.55f, 0.03f), Wood); // hammer
        Art.P(Cube, t, new Vector3(-0.75f, 1.98f, 0.45f), new Vector3(0.24f, 0.1f, 0.04f), dark);
        Art.P(Cube, t, new Vector3(-0.4f, 1.65f, 0.45f), new Vector3(0.06f, 0.5f, 0.03f), new Vector3(0, 0, 15), steel); // wrench
        Art.P(Cube, t, new Vector3(-0.35f, 1.9f, 0.45f), new Vector3(0.14f, 0.08f, 0.03f), new Vector3(0, 0, 15), steel);
        Art.P(Cube, t, new Vector3(0.1f, 1.72f, 0.45f), new Vector3(0.5f, 0.14f, 0.02f), steel); // saw
        Art.P(Cube, t, new Vector3(-0.2f, 1.72f, 0.45f), new Vector3(0.14f, 0.16f, 0.04f), Art.Hex("#B5332E"));
        for (int i = 0; i < 4; i++) // screwdrivers
        {
            Art.P(Cube, t, new Vector3(0.55f + i * 0.1f, 1.42f, 0.45f), new Vector3(0.025f, 0.22f, 0.025f), steel);
            Art.P(Cube, t, new Vector3(0.55f + i * 0.1f, 1.58f, 0.45f), new Vector3(0.05f, 0.12f, 0.05f), new[] { Art.Hex("#E0B040"), Art.Hex("#B5332E"), Art.Hex("#4A90E2"), Art.Hex("#5CB85C") }[i]);
        }
        Art.P(Cube, t, new Vector3(0.75f, 1.95f, 0.43f), new Vector3(0.55f, 0.04f, 0.14f), DarkWood); // little shelf + jars
        for (int i = 0; i < 3; i++) Art.P(Cyl, t, new Vector3(0.58f + i * 0.17f, 2.04f, 0.43f), new Vector3(0.1f, 0.06f, 0.1f), new Color(0.75f, 0.85f, 0.9f));
        Art.P(Cube, t, new Vector3(0, 2.3f, 0.58f), new Vector3(2.5f, 0.1f, 0.34f), Art.Hex("#8E4B3A"));
        // clamp lamp
        Art.P(Cube, t, new Vector3(1.05f, 1.15f, 0.35f), new Vector3(0.03f, 0.5f, 0.03f), dark);
        Art.P(Cube, t, new Vector3(0.9f, 1.4f, 0.2f), new Vector3(0.03f, 0.03f, 0.4f), new Vector3(0, 40, 0), dark);
        Art.P(Cyl, t, new Vector3(0.75f, 1.36f, 0.05f), new Vector3(0.18f, 0.06f, 0.18f), Art.Hex("#2E8B57"));
        Art.P(Sphere, t, new Vector3(0.75f, 1.31f, 0.05f), Vector3.one * 0.08f, Art.Hex("#FFE7A0"), false, 1.2f);
        // sawhorse with a plank, shavings on the ground
        Art.P(Cube, t, new Vector3(-1.65f, 0.45f, -0.55f), new Vector3(0.08f, 0.9f, 0.08f), new Vector3(0, 0, 12), DarkWood);
        Art.P(Cube, t, new Vector3(-1.65f, 0.45f, 0.15f), new Vector3(0.08f, 0.9f, 0.08f), new Vector3(0, 0, -12), DarkWood);
        Art.P(Cube, t, new Vector3(-1.65f, 0.88f, -0.2f), new Vector3(0.1f, 0.06f, 0.9f), DarkWood);
        Art.P(Cube, t, new Vector3(-1.62f, 0.94f, -0.2f), new Vector3(0.22f, 0.05f, 1.5f), Art.Hex("#D9B27C"));
        for (int i = 0; i < 7; i++)
            Art.P(Cube, t, new Vector3(-1.4f + (i % 4) * 0.25f, 0.01f, -0.6f + (i / 4) * 0.3f + (i % 2) * 0.08f), new Vector3(0.1f, 0.01f, 0.05f), new Vector3(0, i * 47, 0), Art.Hex("#E8C995"));
        return NewArt.Wrap(t, "Workbench");
    }

    // level 2: a little smithy next to the bench
    public static void WorkbenchLv2(Transform t)
    {
        var s = Art.Node("smithy", t, new Vector3(1.95f, 0, 0.1f));
        Art.P(Cyl, s, new Vector3(0, 0.3f, -0.35f), new Vector3(0.6f, 0.3f, 0.6f), Wood, true);
        Art.P(Cube, s, new Vector3(0, 0.72f, -0.35f), new Vector3(0.7f, 0.22f, 0.3f), Art.Hex("#3D3D3D"));
        Art.P(Cube, s, new Vector3(0.42f, 0.77f, -0.35f), new Vector3(0.24f, 0.11f, 0.17f), Art.Hex("#3D3D3D"));
        Art.P(Cube, s, new Vector3(0, 0.6f, -0.35f), new Vector3(0.3f, 0.12f, 0.24f), Art.Hex("#2E2E2E"));
        Art.P(Cube, s, new Vector3(-0.05f, 0.86f, -0.3f), new Vector3(0.05f, 0.04f, 0.3f), new Vector3(0, 20, 0), Wood); // hammer on the anvil
        Art.P(Cube, s, new Vector3(0.05f, 0.87f, -0.42f), new Vector3(0.14f, 0.07f, 0.07f), new Vector3(0, 20, 0), Art.Hex("#555555"));
        // brick forge with glowing coals
        Art.P(Cube, s, new Vector3(0.1f, 0.4f, 0.55f), new Vector3(0.8f, 0.8f, 0.7f), Houses.Brick, true);
        for (int i = 0; i < 3; i++) Art.P(Cube, s, new Vector3(0.1f, 0.15f + i * 0.25f, 0.195f), new Vector3(0.82f, 0.02f, 0.01f), Art.Hex("#7A3A2D"));
        Art.P(Cube, s, new Vector3(0.1f, 0.81f, 0.55f), new Vector3(0.6f, 0.04f, 0.5f), Art.Hex("#FF7A2E"), false, 2f);
        Art.P(Cube, s, new Vector3(0.1f, 1.25f, 0.75f), new Vector3(0.3f, 0.9f, 0.3f), Houses.Brick);
        Art.PointLight(s, new Vector3(0.1f, 1.1f, 0.4f), Art.Hex("#FF9A4D"), 3.5f, 1.1f);
        // grindstone
        Art.P(Cube, s, new Vector3(0.75f, 0.3f, -0.4f), new Vector3(0.06f, 0.6f, 0.06f), DarkWood);
        Art.P(Cube, s, new Vector3(0.75f, 0.3f, -0.05f), new Vector3(0.06f, 0.6f, 0.06f), DarkWood);
        Art.P(Cyl, s, new Vector3(0.75f, 0.6f, -0.22f), new Vector3(0.5f, 0.06f, 0.5f), new Vector3(0, 0, 90), Stone);
    }

    // level 3: crystal-tuned tools and a guild banner
    public static void WorkbenchLv3(Transform t)
    {
        Art.P(Cube, t, new Vector3(-0.15f, 1.1f, 0.25f), new Vector3(0.16f, 0.3f, 0.16f), new Vector3(0, 45, 0), Crystal, false, 1.2f);
        Art.P(Cube, t, new Vector3(-0.15f, 0.96f, 0.25f), new Vector3(0.26f, 0.04f, 0.26f), Art.Hex("#8C99A6"));
        Art.PointLight(t, new Vector3(-0.15f, 1.4f, 0.1f), Crystal, 5, 1.2f);
        for (int i = 0; i < 3; i++) // glowing tool heads on the pegboard
            Art.P(Cube, t, new Vector3(-0.95f + i * 0.12f, 2.1f, 0.44f), new Vector3(0.06f, 0.16f, 0.03f), Art.Hex("#D59BFF"), false, 1.4f);
        // banner with a gear emblem
        Art.P(Cube, t, new Vector3(-1.25f, 1.3f, 0.6f), new Vector3(0.06f, 2.6f, 0.06f), DarkWood);
        Art.P(Cube, t, new Vector3(-1.25f, 2.55f, 0.45f), new Vector3(0.04f, 0.04f, 0.4f), DarkWood);
        Art.P(Cube, t, new Vector3(-1.25f, 2.15f, 0.27f), new Vector3(0.03f, 0.75f, 0.5f), Art.Hex("#2E86C1"));
        Art.P(Cyl, t, new Vector3(-1.27f, 2.2f, 0.27f), new Vector3(0.28f, 0.02f, 0.28f), new Vector3(0, 0, 90), Art.Hex("#F2C14E"));
        Art.P(Cyl, t, new Vector3(-1.28f, 2.2f, 0.27f), new Vector3(0.12f, 0.02f, 0.12f), new Vector3(0, 0, 90), Art.Hex("#2E86C1"));
        // red tool chest
        Art.P(Cube, t, new Vector3(1.0f, 0.45f, 0.95f), new Vector3(0.7f, 0.9f, 0.45f), Art.Hex("#C0392B"), true);
        for (int i = 0; i < 3; i++) Art.P(Cube, t, new Vector3(1.0f, 0.2f + i * 0.27f, 0.72f), new Vector3(0.6f, 0.02f, 0.01f), Art.Hex("#8E2A20"));
    }



    // kind 0 = gunsmith, 1 = engineer's workshop
    public static Transform Stall(Transform parent, Color awning, int kind = 0)
    {
        var t = Art.Node("built", parent, Vector3.zero);
        Color wood = Art.Hex("#B07A45"), steel = Art.Hex("#8C99A6"), dark = Art.Hex("#3D3D3D");
        Art.P(Cube, t, new Vector3(0, 0.55f, 0.5f), new Vector3(2.6f, 1.1f, 0.6f), wood, true);
        Art.P(Cube, t, new Vector3(0, 1.12f, 0.5f), new Vector3(2.7f, 0.06f, 0.7f), DarkWood);
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(-0.98f + i * 0.65f, 0.55f, 0.81f), new Vector3(0.04f, 0.9f, 0.02f), DarkWood);
        Art.P(Cube, t, new Vector3(-1.25f, 1.3f, 0.75f), new Vector3(0.12f, 2.6f, 0.12f), DarkWood);
        Art.P(Cube, t, new Vector3(1.25f, 1.3f, 0.75f), new Vector3(0.12f, 2.6f, 0.12f), DarkWood);
        Art.P(Cube, t, new Vector3(-1.25f, 1.4f, -0.6f), new Vector3(0.12f, 2.8f, 0.12f), DarkWood);
        Art.P(Cube, t, new Vector3(1.25f, 1.4f, -0.6f), new Vector3(0.12f, 2.8f, 0.12f), DarkWood);
        var aw = Art.Node("awning", t, new Vector3(0, 2.72f, 0.15f));
        aw.localEulerAngles = new Vector3(-12, 0, 0);
        for (int i = 0; i < 6; i++)
            Art.P(Cube, aw, new Vector3(-1.21f + i * 0.485f, 0, 0), new Vector3(0.49f, 0.1f, 1.75f), i % 2 == 0 ? awning : Art.Hex("#F2E8D5"));
        for (int i = 0; i < 6; i++)
            Art.P(Cube, aw, new Vector3(-1.21f + i * 0.485f, -0.12f, 0.88f), new Vector3(0.49f, 0.2f, 0.04f), i % 2 == 0 ? Art.Hex("#F2E8D5") : awning);
        Art.P(Cube, t, new Vector3(0, 1.4f, -0.6f), new Vector3(2.5f, 2.6f, 0.1f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 2.45f, 0.82f), new Vector3(1.1f, 0.3f, 0.05f), Art.Hex("#F2E8D5")); // shop sign
        Art.P(Cube, t, new Vector3(0, 2.45f, 0.85f), new Vector3(0.9f, 0.08f, 0.01f), awning);

        if (kind == 0)
        {
            // weapon rack: a bow and two rifles on pegs
            Art.P(Cube, t, new Vector3(0, 1.55f, -0.52f), new Vector3(2.1f, 0.06f, 0.1f), wood);
            Art.P(Cube, t, new Vector3(0, 2.05f, -0.52f), new Vector3(2.1f, 0.06f, 0.1f), wood);
            Art.P(Cube, t, new Vector3(-0.75f, 1.8f, -0.5f), new Vector3(0.05f, 0.9f, 0.05f), new Vector3(0, 0, 8), DarkWood);
            Art.P(Cube, t, new Vector3(-0.65f, 1.8f, -0.5f), new Vector3(0.01f, 0.85f, 0.01f), Color.white);
            for (int i = 0; i < 2; i++)
            {
                float x = -0.1f + i * 0.6f;
                Art.P(Cube, t, new Vector3(x, 1.8f, -0.5f), new Vector3(0.07f, 0.95f, 0.06f), dark);
                Art.P(Cube, t, new Vector3(x + 0.03f, 1.38f, -0.5f), new Vector3(0.12f, 0.28f, 0.07f), Art.Hex("#6B4A2B"));
            }
            // ammo boxes on the counter, a target leaning on the side
            for (int i = 0; i < 3; i++)
            {
                Art.P(Cube, t, new Vector3(-0.85f + i * 0.4f, 1.24f, 0.45f), new Vector3(0.32f, 0.18f, 0.22f), Art.Hex("#4F6B3A"));
                Art.P(Cube, t, new Vector3(-0.85f + i * 0.4f, 1.24f, 0.335f), new Vector3(0.32f, 0.04f, 0.01f), Art.Hex("#E0B040"));
            }
            for (int i = 0; i < 5; i++) Art.P(Cyl, t, new Vector3(0.45f + i * 0.08f, 1.19f, 0.4f), new Vector3(0.04f, 0.04f, 0.04f), Houses.Brass);
            Art.P(Cube, t, new Vector3(0.8f, 1.18f, 0.55f), new Vector3(0.3f, 0.06f, 0.2f), steel);
            // barrel of arrows
            Barrel(t, new Vector3(-1.75f, 0, 0.4f), Art.Hex("#8B5A2B"));
            for (int i = 0; i < 6; i++)
            {
                var a = new Vector3(-1.75f + (i % 3 - 1) * 0.14f, 1.25f, 0.4f + (i / 3 - 0.5f) * 0.14f);
                Art.P(Cube, t, a, new Vector3(0.025f, 0.6f, 0.025f), new Vector3((i % 3 - 1) * 6, 0, (i / 3 - 0.5f) * 8), Wood);
                Art.P(Cube, t, a + Vector3.up * 0.3f, new Vector3(0.06f, 0.1f, 0.015f), Color.white);
            }
            Crate(Art.Node("crate", t, new Vector3(1.75f, 0, 0.3f)), Art.Hex("#4F6B3A"));
        }
        else
        {
            // blueprint board
            Art.P(Cube, t, new Vector3(-0.4f, 1.8f, -0.53f), new Vector3(1.2f, 0.8f, 0.03f), Art.Hex("#2E5E9E"));
            for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(-0.4f, 1.55f + i * 0.17f, -0.51f), new Vector3(0.9f - (i % 2) * 0.3f, 0.015f, 0.01f), Color.white);
            Art.P(Cyl, t, new Vector3(-0.1f, 1.95f, -0.51f), new Vector3(0.28f, 0.005f, 0.28f), new Vector3(90, 0, 0), Color.white);
            // gears on the wall and the counter
            Color[] gc = { Art.Hex("#C9A13A"), steel, Art.Hex("#B87333") };
            for (int i = 0; i < 3; i++)
            {
                var gp = new Vector3(0.55f + (i % 2) * 0.35f, 1.6f + i * 0.25f, -0.52f);
                Art.P(Cyl, t, gp, new Vector3(0.3f - i * 0.05f, 0.02f, 0.3f - i * 0.05f), new Vector3(90, 0, 0), gc[i]);
                for (int k = 0; k < 6; k++)
                    Art.P(Cube, t, gp + Quaternion.Euler(0, 0, k * 60) * new Vector3(0.16f - i * 0.025f, 0, 0), new Vector3(0.06f, 0.05f, 0.03f), new Vector3(0, 0, k * 60), gc[i]);
            }
            // robot head + wire spool on the counter
            Art.P(Cube, t, new Vector3(-0.7f, 1.35f, 0.45f), new Vector3(0.36f, 0.3f, 0.3f), Art.Hex("#9FB3C8"));
            Art.P(Cube, t, new Vector3(-0.7f, 1.37f, 0.295f), new Vector3(0.25f, 0.07f, 0.01f), Art.Hex("#5CF2FF"), false, 1.5f);
            Art.P(Cyl, t, new Vector3(0.2f, 1.25f, 0.45f), new Vector3(0.26f, 0.09f, 0.26f), new Vector3(90, 0, 0), Art.Hex("#B87333"));
            Art.P(Cyl, t, new Vector3(0.6f, 1.17f, 0.5f), new Vector3(0.24f, 0.02f, 0.24f), gc[1]);
            // little tesla coil by the stall
            Art.P(Cyl, t, new Vector3(-1.75f, 0.35f, 0.4f), new Vector3(0.4f, 0.35f, 0.4f), Art.Hex("#4A5A6A"));
            Art.P(Cyl, t, new Vector3(-1.75f, 1.0f, 0.4f), new Vector3(0.14f, 0.35f, 0.14f), Art.Hex("#B87333"));
            Art.P(Sphere, t, new Vector3(-1.75f, 1.45f, 0.4f), Vector3.one * 0.3f, Art.Hex("#5CF2FF"), false, 1.8f);
            Crate(Art.Node("crate", t, new Vector3(1.75f, 0, 0.3f)), Art.Hex("#7A8794"));
        }
        // hanging lantern
        Art.P(Cube, t, new Vector3(1.0f, 2.35f, 0.65f), new Vector3(0.02f, 0.3f, 0.02f), dark);
        Art.P(Cube, t, new Vector3(1.0f, 2.12f, 0.65f), new Vector3(0.16f, 0.2f, 0.16f), Art.Hex("#FFE7A0"), false, 1.2f);
        Art.P(Cube, t, new Vector3(1.0f, 2.25f, 0.65f), new Vector3(0.2f, 0.04f, 0.2f), dark);
        return NewArt.Wrap(t, kind == 0 ? "GunsmithStall" : kind == 1 ? "Workshop" : null);
    }

    public static Transform RadioMast(Transform parent, bool built)
    {
        var t = Art.Node(built ? "built" : "ruin", parent, Vector3.zero);
        Color m = Art.Hex("#8C99A6"), red = Art.Hex("#D9483B");
        if (!built)
        {
            // v0.36 playtest ("a bit more detailed"): the mast snapped and fell - a stump of lattice on the base, the
            // top half lying in the grass with its red and white bands, the dish face down, the shack and its cables
            Art.P(Cube, t, new Vector3(0, 0.3f, 0), new Vector3(1.6f, 0.6f, 1.6f), Concrete, true);
            Art.P(Cube, t, new Vector3(0, 0.62f, 0), new Vector3(1.7f, 0.05f, 1.7f), Concrete * 0.85f);
            for (int b = 0; b < 4; b++) Art.P(Cyl, t, new Vector3(b < 2 ? -0.62f : 0.62f, 0.66f, b % 2 == 0 ? -0.62f : 0.62f), new Vector3(0.12f, 0.04f, 0.12f), Art.Hex("#4A4F55")); // anchor bolts
            // the stump: four legs snapped at different heights
            float[] stub = { 1.3f, 0.9f, 1.6f, 0.7f };
            for (int i = 0; i < 4; i++)
            {
                float sx = i < 2 ? -1 : 1, sz = i % 2 == 0 ? -1 : 1;
                Art.P(Cube, t, new Vector3(sx * 0.3f, 0.6f + stub[i] / 2, sz * 0.3f), new Vector3(0.08f, stub[i], 0.08f), new Vector3(sz * -3f, 0, sx * 3f), m);
                Art.P(Cube, t, new Vector3(sx * 0.3f, 0.6f + stub[i], sz * 0.3f), new Vector3(0.1f, 0.06f, 0.1f), new Vector3(30, i * 40, 20), Models.Rust); // jagged break
            }
            Art.P(Cube, t, new Vector3(0, 1.1f, -0.3f), new Vector3(0.62f, 0.06f, 0.06f), red);
            Art.P(Cube, t, new Vector3(-0.3f, 1.1f, 0), new Vector3(0.06f, 0.06f, 0.62f), red);
            Art.P(Cube, t, new Vector3(0.3f, 0.95f, 0), new Vector3(0.06f, 0.06f, 0.62f), new Vector3(0, 0, -25), Color.white); // a bent band
            // the fallen top: a lattice lying along the ground, slightly twisted
            var top = Art.Node("fallen top", t, new Vector3(1.3f, 0.32f, 0.5f));
            top.localEulerAngles = new Vector3(0, 45, 4); // falls away from the street
            const float L = 3.6f;
            for (int i = 0; i < 4; i++)
                Art.P(Cube, top, new Vector3(L / 2, (i < 2 ? -0.22f : 0.22f), (i % 2 == 0 ? -0.22f : 0.22f)), new Vector3(L, 0.06f, 0.06f), m);
            for (int k = 0; k < 6; k++)
            {
                float x = 0.3f + k * (L - 0.5f) / 5f, w = 0.46f - k * 0.03f;
                Color bc = k % 2 == 0 ? red : Color.white;
                Art.P(Cube, top, new Vector3(x, -0.22f, 0), new Vector3(0.06f, 0.06f, w), bc);
                Art.P(Cube, top, new Vector3(x, 0.22f, 0), new Vector3(0.06f, 0.06f, w), bc);
                Art.P(Cube, top, new Vector3(x, 0, -0.22f), new Vector3(0.06f, w, 0.06f), bc);
                Art.P(Cube, top, new Vector3(x, 0, 0.22f), new Vector3(0.06f, w, 0.06f), bc);
                if (k < 5) Art.P(Cube, top, new Vector3(x + 0.38f, 0, -0.23f), new Vector3(0.9f, 0.04f, 0.04f), new Vector3(0, 0, 32), m);
            }
            Art.P(Cube, top, new Vector3(L - 0.2f, 0, 0), new Vector3(0.1f, 1.4f, 0.1f), new Vector3(70, 0, 0), m); // cross arm, dug into the grass
            Art.P(Sphere, top, new Vector3(L + 0.15f, 0, 0), Vector3.one * 0.26f, Art.Hex("#7A2A26")); // the dead warning light
            // the dish, face down on the other side, and a loose panel
            Art.P(Cyl, t, new Vector3(-1.5f, 0.28f, -0.9f), new Vector3(0.95f, 0.06f, 0.95f), new Vector3(62, 25, 0), Color.white * 0.9f);
            Art.P(Cube, t, new Vector3(-1.32f, 0.45f, -0.7f), new Vector3(0.06f, 0.6f, 0.06f), new Vector3(40, 25, 0), m);
            Art.P(Cube, t, new Vector3(-0.2f, 0.03f, 1.5f), new Vector3(0.9f, 0.04f, 0.6f), new Vector3(0, 35, 0), Models.Rust);
            // the radio shack: door hanging open, a dead screen; the generator on its side next to it
            Art.P(Cube, t, new Vector3(-1.4f, 0.45f, 0.9f), new Vector3(0.9f, 0.9f, 0.7f), Art.Hex("#5A6B7A"), true);
            Art.P(Cube, t, new Vector3(-1.4f, 0.93f, 0.9f), new Vector3(1.0f, 0.06f, 0.8f), Art.Hex("#4A5662"));
            Art.P(Cube, t, new Vector3(-0.98f, 0.42f, 0.55f), new Vector3(0.04f, 0.7f, 0.42f), new Vector3(0, -55, 0), Art.Hex("#4A5662"));
            Art.P(Cube, t, new Vector3(-1.4f, 0.6f, 0.54f), new Vector3(0.4f, 0.22f, 0.02f), Art.Hex("#1E2A22"));
            Art.P(Cube, t, new Vector3(-0.75f, 0.28f, 1.55f), new Vector3(0.75f, 0.5f, 0.5f), new Vector3(0, 20, 85), Art.Hex("#C9A13A"));
            Art.P(Cyl, t, new Vector3(-0.55f, 0.3f, 1.7f), new Vector3(0.12f, 0.12f, 0.12f), new Vector3(0, 0, 85), Art.Hex("#3D3D3D"));
            // cables snaking from the shack to the stump and off into the grass
            for (int c = 0; c < 5; c++) Art.P(Cube, t, new Vector3(-1.0f + c * 0.22f, 0.025f, 0.7f - c * 0.14f + Mathf.Sin(c * 1.7f) * 0.08f), new Vector3(0.28f, 0.03f, 0.04f), new Vector3(0, 30 + c * 9, 0), Art.Hex("#262626"));
            for (int c = 0; c < 4; c++) Art.P(Cube, t, new Vector3(-1.9f - c * 0.25f, 0.025f, 1.1f + Mathf.Sin(c * 2.1f) * 0.12f), new Vector3(0.3f, 0.03f, 0.04f), new Vector3(0, -10 + c * 25, 0), Art.Hex("#262626"));
            // bolts and bits
            for (int k = 0; k < 6; k++) Art.P(Cube, t, new Vector3(Mathf.Sin(k * 2.3f) * 1.6f + 0.6f, 0.03f, Mathf.Cos(k * 1.9f) * 1.4f), new Vector3(0.12f, 0.04f, 0.05f), new Vector3(0, k * 47, 0), k % 2 == 0 ? m : Models.Rust);
            return NewArt.Wrap(t, built ? "RadioMast" : null);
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
        return NewArt.Wrap(t, built ? "RadioMast" : null);
    }

    // camp clutter so the clearing feels lived in
    public static void Barrel(Transform parent, Vector3 pos, Color c)
    {
        var t = Art.Node("Barrel", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 0.5f, 0), new Vector3(0.7f, 0.5f, 0.7f), c, true);
        Art.P(Cyl, t, new Vector3(0, 0.25f, 0), new Vector3(0.72f, 0.03f, 0.72f), Art.Hex("#3D3D3D"));
        Art.P(Cyl, t, new Vector3(0, 0.75f, 0), new Vector3(0.72f, 0.03f, 0.72f), Art.Hex("#3D3D3D"));
        NewArt.Apply(t, "Barrel");
    }

    public static void WoodPile(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("WoodPile", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        for (int row = 0; row < 3; row++)
            for (int i = 0; i < 3 - row; i++)
                Art.P(Cyl, t, new Vector3(-0.3f + i * 0.3f + row * 0.15f, 0.15f + row * 0.26f, 0), new Vector3(0.28f, 0.6f, 0.28f), new Vector3(90, 0, 0), (i + row) % 2 == 0 ? Wood : DarkWood, row == 0);
        NewArt.Apply(t, "WoodPile");
        Art.Solid(t, new Vector3(0, 0.4f, 0), new Vector3(1.0f, 0.8f, 1.2f));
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
        NewArt.Apply(t, "Flowers");
    }

    public static void Stump(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Stump", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 0.25f, 0), new Vector3(0.7f, 0.25f, 0.7f), Wood, true);
        Art.P(Cyl, t, new Vector3(0, 0.51f, 0), new Vector3(0.6f, 0.01f, 0.6f), Art.Hex("#D9B27C"));
        Art.P(Cube, t, new Vector3(0.1f, 0.62f, 0), new Vector3(0.08f, 0.25f, 0.5f), new Vector3(0, 30, 20), DarkWood);
        NewArt.Apply(t, "Stump");
    }

    public static void Signpost(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Sign", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cube, t, new Vector3(0, 0.8f, 0), new Vector3(0.12f, 1.6f, 0.12f), DarkWood, true);
        Art.P(Cube, t, new Vector3(0, 1.4f, 0), new Vector3(1.2f, 0.4f, 0.08f), new Vector3(0, 0, -4), Art.Hex("#C9955B"));
        Art.P(Cube, t, new Vector3(0, 1.4f, 0.05f), new Vector3(0.9f, 0.08f, 0.01f), Art.Hex("#6B4A2B"));
        NewArt.Apply(t, "Signpost");
    }

    // north zones ---------------------------------------------------------
    public static Transform SnowPine(Transform p, bool collider = true)
    {
        var o = Override("SnowPine", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Color g = Art.Hex("#2F6E4A");
        switch (Pick(p, 3))
        {
            case 0:
                Art.P(Cyl, v, new Vector3(0, 0.9f, 0), new Vector3(0.32f, 0.9f, 0.32f), DarkWood, collider);
                Art.P(Cube, v, new Vector3(0, 1.9f, 0), new Vector3(2.2f, 1.1f, 2.2f), new Vector3(0, 45, 0), g);
                Art.P(Cube, v, new Vector3(0, 2.48f, 0), new Vector3(1.9f, 0.12f, 1.9f), new Vector3(0, 45, 0), Snow);
                Art.P(Cube, v, new Vector3(0, 2.8f, 0), new Vector3(1.6f, 1f, 1.6f), new Vector3(0, 20, 0), g);
                Art.P(Cube, v, new Vector3(0, 3.33f, 0), new Vector3(1.35f, 0.1f, 1.35f), new Vector3(0, 20, 0), Snow);
                Art.P(Cube, v, new Vector3(0, 3.6f, 0), new Vector3(1f, 0.9f, 1f), new Vector3(0, 60, 0), Art.Hex("#3E8058"));
                Art.P(Cube, v, new Vector3(0, 4.07f, 0), new Vector3(0.75f, 0.12f, 0.75f), new Vector3(0, 60, 0), Snow);
                break;
            case 1: // disc fir with snow on every layer
                Art.P(Cyl, v, new Vector3(0, 0.7f, 0), new Vector3(0.3f, 0.7f, 0.3f), DarkWood, collider);
                for (int i = 0; i < 4; i++)
                {
                    float w = 2.3f - i * 0.48f;
                    Art.P(Cyl, v, new Vector3(0, 1.4f + i * 0.72f, 0), new Vector3(w, 0.2f, w), g);
                    Art.P(Cyl, v, new Vector3(0, 1.62f + i * 0.72f, 0), new Vector3(w * 0.8f, 0.04f, w * 0.8f), Snow);
                }
                Art.P(Sphere, v, new Vector3(0, 4.2f, 0), new Vector3(0.45f, 0.5f, 0.45f), Snow);
                break;
            default: // tall thin spruce with a snowy cap
                Art.P(Cyl, v, new Vector3(0, 1.0f, 0), new Vector3(0.26f, 1.0f, 0.26f), DarkWood, collider);
                for (int i = 0; i < 5; i++)
                {
                    float w = 1.7f - i * 0.3f;
                    Art.P(Cube, v, new Vector3(0, 1.5f + i * 0.72f, 0), new Vector3(w, 0.72f, w), new Vector3(0, i * 30, 0), i % 2 == 0 ? g : Sh(g, 1.15f));
                    Art.P(Cube, v, new Vector3(0, 1.88f + i * 0.72f, 0), new Vector3(w * 0.85f, 0.06f, w * 0.85f), new Vector3(0, i * 30, 0), Snow);
                }
                Art.P(Sphere, v, new Vector3(0, 5.2f, 0), new Vector3(0.35f, 0.45f, 0.35f), Snow);
                break;
        }
        Art.P(Sphere, v, new Vector3(0, 0.02f, 0), new Vector3(1.6f, 0.15f, 1.6f), Snow); // snow ring at the base
        return NewArt.Wrap(v, "SnowyPine");
    }

    public static Transform SnowRock(Transform p)
    {
        var o = Override("SnowRock", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Sphere, v, new Vector3(0, 0.4f, 0), new Vector3(1.6f, 1f, 1.3f), Art.Hex("#8E9CA8"), true);
        Art.P(Sphere, v, new Vector3(0, 0.72f, 0), new Vector3(1.3f, 0.45f, 1.05f), Snow);
        Art.P(Cube, v, new Vector3(0.55f, 0.3f, 0.35f), new Vector3(0.4f, 0.5f, 0.3f), new Vector3(10, 30, 15), Ice, false, 0.3f);
        return NewArt.Wrap(v, "IcyRock");
    }

    public static void SnowPile(Transform parent, Vector3 pos, float size)
    {
        var t = Art.Node("SnowPile", parent, pos);
        Art.P(Sphere, t, new Vector3(0, 0.05f, 0), new Vector3(size * 1.6f, size * 0.5f, size * 1.2f), Snow);
        Art.P(Sphere, t, new Vector3(size * 0.4f, 0.05f, size * 0.3f), new Vector3(size, size * 0.35f, size * 0.8f), Art.Hex("#E2EBF2"));
        NewArt.Apply(t, "SnowPile");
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
        // v0.41: the model is a whole building standing on the ground; fit it to the half of the sphere above ground
        // (fitted to the whole sphere it stood on the sphere's bottom, 2.5-3.5 m underground)
        var box = NewArt.Box(t, "RadarDome", Vector3.zero, new Vector3(size * 0.92f, size * 0.74f, size * 0.92f), 0, NewArt.Fit.Height);
        if (box != null) foreach (var r in t.GetComponentsInChildren<Renderer>()) if (!r.transform.IsChildOf(box)) r.enabled = false;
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
        NewArt.Apply(t, "SatDish");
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
        NewArt.Apply(t, "Container", NewArt.Fit.Stretch, align: true);
    }

    public static Transform Spire(Transform p, bool collider, bool withLight, string key = "CrystalSpire")
    {
        var o = Override("Spire", p); if (o != null) return o;
        var v = Art.Node("vis", p, Vector3.zero);
        Art.P(Cube, v, new Vector3(0, 1.6f, 0), new Vector3(0.7f, 3.2f, 0.7f), new Vector3(4, 45, 6), Crystal, collider, 0.7f);
        Art.P(Cube, v, new Vector3(0.6f, 0.9f, 0.2f), new Vector3(0.45f, 1.8f, 0.45f), new Vector3(-18, 10, -22), Art.Hex("#D59BFF"), false, 0.7f);
        Art.P(Cube, v, new Vector3(-0.5f, 0.7f, -0.3f), new Vector3(0.4f, 1.4f, 0.4f), new Vector3(15, 60, 25), Art.Hex("#8E44D6"), false, 0.6f);
        if (withLight) Art.PointLight(v, new Vector3(0, 2f, 0), Crystal, 9f, 1.4f);
        return NewArt.Wrap(v, key);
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
        NewArt.Apply(t, "Hospital", NewArt.Fit.Longest); // v0.41: evenly (stretched it was half again too tall for its width)
        var fa = t.gameObject.AddComponent<Fader>();
        fa.Add(t);
    }

    // base upgrade bits ------------------------------------------------------
    public static void CookingPot(Transform parent)
    {
        var t = Art.Node("CookingPot", parent, Vector3.zero);
        Art.P(Cyl, t, new Vector3(-0.7f, 0.75f, 0), new Vector3(0.06f, 0.75f, 0.06f), new Vector3(0, 0, 15), DarkWood);
        Art.P(Cyl, t, new Vector3(0.7f, 0.75f, 0), new Vector3(0.06f, 0.75f, 0.06f), new Vector3(0, 0, -15), DarkWood);
        Art.P(Cyl, t, new Vector3(0, 1.45f, 0), new Vector3(0.05f, 0.8f, 0.05f), new Vector3(0, 0, 90), DarkWood);
        Art.P(Sphere, t, new Vector3(0, 0.95f, 0), new Vector3(0.75f, 0.6f, 0.75f), Art.Hex("#3D3D3D"));
        Art.P(Cyl, t, new Vector3(0, 1.2f, 0), new Vector3(0.6f, 0.02f, 0.6f), Art.Hex("#C27A3A"), false, 0.4f);
        NewArt.Apply(t, "CookingPot");
    }

    public static void Anvil(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Anvil", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.3f, 0.6f), Wood, true);
        Art.P(Cube, t, new Vector3(0, 0.75f, 0), new Vector3(0.7f, 0.25f, 0.3f), Art.Hex("#3D3D3D"));
        Art.P(Cube, t, new Vector3(0.42f, 0.8f, 0), new Vector3(0.25f, 0.12f, 0.18f), Art.Hex("#3D3D3D"));
        NewArt.Apply(t, "Anvil");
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

    public static void TargetBoard(Transform parent, Vector3 pos)
    {
        var t = Art.Node("TargetBoard", parent, pos);
        Art.P(Cube, t, new Vector3(0, 0.6f, 0), new Vector3(0.1f, 1.2f, 0.1f), DarkWood);
        Art.P(Cyl, t, new Vector3(0, 1.3f, 0), new Vector3(0.9f, 0.03f, 0.9f), new Vector3(90, 0, 0), Color.white);
        Art.P(Cyl, t, new Vector3(0, 1.3f, -0.03f), new Vector3(0.6f, 0.03f, 0.6f), new Vector3(90, 0, 0), Art.Hex("#D93B3B"));
        Art.P(Cyl, t, new Vector3(0, 1.3f, -0.06f), new Vector3(0.25f, 0.03f, 0.25f), new Vector3(90, 0, 0), Color.white);
        NewArt.Apply(t, "TargetBoard");
        Art.P(Cube, parent, pos + new Vector3(0.8f, 0.3f, 0.3f), new Vector3(0.6f, 0.6f, 0.5f), Art.Hex("#6B7F4A"));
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
        // v0.41: fit the model to a box on the ground (fitted to the half-buried sphere it stood 2.2 m underground)
        var box = NewArt.Box(t, "Lab", Vector3.zero, new Vector3(4.4f, 4f, 4.4f), 0, NewArt.Fit.Height);
        if (box != null) foreach (var r in t.GetComponentsInChildren<Renderer>()) if (!r.transform.IsChildOf(box)) r.enabled = false;
        return t;
    }

    // defenses ----------------------------------------------------------------
    public static Transform WallSegment(Transform parent, Vector3 pos, float rot)
    {
        // palisade: sharpened logs, two cross beams, rope ties
        var t = Art.Node("Wall", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        for (int i = -2; i <= 2; i++)
        {
            float h = 1.7f + ((i + 5) % 3) * 0.12f;
            Color c = i % 2 == 0 ? Wood : DarkWood;
            Art.P(Cyl, t, new Vector3(i * 0.45f, h / 2, 0), new Vector3(0.42f, h / 2, 0.42f), c, true);
            Art.P(Cube, t, new Vector3(i * 0.45f, h + 0.08f, 0), new Vector3(0.21f, 0.21f, 0.21f), new Vector3(45, 45, 0), Art.Hex("#D9B27C")); // sharpened tip
        }
        Art.P(Cube, t, new Vector3(0, 1.2f, 0.22f), new Vector3(2.3f, 0.14f, 0.08f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 0.5f, 0.22f), new Vector3(2.3f, 0.14f, 0.08f), DarkWood);
        for (int i = -2; i <= 2; i++) Art.P(Cube, t, new Vector3(i * 0.45f, 1.2f, 0.24f), new Vector3(0.08f, 0.2f, 0.06f), Art.Hex("#C9B27A"));
        return NewArt.Wrap(t, "Wall");
    }

    public static Transform Spikes(Transform parent, Vector3 pos)
    {
        var t = Art.Node("Spikes", parent, pos);
        Art.P(Cube, t, new Vector3(0, 0.05f, 0), new Vector3(1.8f, 0.1f, 1.8f), DarkWood);
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, t, new Vector3(0, 0.12f, s * 0.86f), new Vector3(1.9f, 0.12f, 0.12f), Wood);
            Art.P(Cube, t, new Vector3(s * 0.86f, 0.12f, 0), new Vector3(0.12f, 0.12f, 1.9f), Wood);
        }
        for (int x = -1; x <= 1; x++)
            for (int z = -1; z <= 1; z++)
            {
                Art.P(Cube, t, new Vector3(x * 0.55f, 0.28f, z * 0.55f), new Vector3(0.1f, 0.42f, 0.1f), new Vector3(x * 12, 45, z * 12), Wood);
                Art.P(Cube, t, new Vector3(x * 0.6f, 0.55f, z * 0.6f), new Vector3(0.07f, 0.16f, 0.07f), new Vector3(x * 12, 45, z * 12), Art.Hex("#B8BCC2"));
            }
        return NewArt.Wrap(t, "SpikeTrap");
    }

    public static Transform Turret(Transform parent, Vector3 pos, out Transform root)
    {
        root = Art.Node("Turret", parent, pos);
        Color body = Art.Hex("#5A6B7A"), metal = Art.Hex("#8C99A6"), dark = Art.Hex("#3D3D3D");
        Art.P(Cyl, root, new Vector3(0, 0.12f, 0), new Vector3(1.1f, 0.12f, 1.1f), dark);
        for (int i = 0; i < 3; i++) // tripod
        {
            var leg = Art.Node("leg", root, Vector3.zero);
            leg.localEulerAngles = new Vector3(0, i * 120, 0);
            Art.P(Cube, leg, new Vector3(0, 0.4f, 0.3f), new Vector3(0.1f, 0.75f, 0.1f), new Vector3(25, 0, 0), body);
        }
        Art.P(Cyl, root, new Vector3(0, 0.55f, 0), new Vector3(0.6f, 0.25f, 0.6f), body, true);
        Art.P(Cube, root, new Vector3(0.45f, 0.25f, -0.25f), new Vector3(0.35f, 0.25f, 0.25f), Art.Hex("#4F6B3A")); // ammo box
        var head = Art.Node("head", root, new Vector3(0, 1f, 0));
        Art.P(Cube, head, Vector3.zero, new Vector3(0.7f, 0.42f, 0.7f), metal);
        Art.P(Cube, head, new Vector3(0, 0.24f, -0.05f), new Vector3(0.5f, 0.08f, 0.5f), body);
        for (int s = -1; s <= 1; s += 2)
            Art.P(Cyl, head, new Vector3(s * 0.12f, 0.02f, 0.55f), new Vector3(0.11f, 0.32f, 0.11f), new Vector3(90, 0, 0), dark);
        Art.P(Cube, head, new Vector3(0, 0.02f, 0.38f), new Vector3(0.42f, 0.2f, 0.1f), body);
        Art.P(Sphere, head, new Vector3(0, 0.3f, 0.2f), Vector3.one * 0.16f, Art.Hex("#FF5A3C"), false, 2f);
        Art.P(Cube, head, new Vector3(-0.28f, 0.4f, -0.25f), new Vector3(0.02f, 0.4f, 0.02f), dark);
        NewArt.Apply(root, "Turret");
        return head;
    }

    // new camp decor ---------------------------------------------------------
    public static void PicnicTable(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("PicnicTable", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Color w = Art.Hex("#B5834F"), d = Sh(w, 0.8f);
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(0, 0.75f, -0.3f + i * 0.2f), new Vector3(1.8f, 0.06f, 0.18f), i % 2 == 0 ? w : Sh(w, 1.06f), i == 1);
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, t, new Vector3(0, 0.42f, s * 0.62f), new Vector3(1.8f, 0.06f, 0.26f), w, true); // benches
            Art.P(Cube, t, new Vector3(s * 0.7f, 0.38f, 0), new Vector3(0.08f, 0.06f, 1.5f), d);
            Art.P(Cube, t, new Vector3(s * 0.7f, 0.37f, -0.25f), new Vector3(0.08f, 0.8f, 0.08f), new Vector3(-25, 0, 0), d);
            Art.P(Cube, t, new Vector3(s * 0.7f, 0.37f, 0.25f), new Vector3(0.08f, 0.8f, 0.08f), new Vector3(25, 0, 0), d);
        }
        Art.P(Cube, t, new Vector3(0, 0.79f, 0), new Vector3(0.9f, 0.01f, 0.5f), Art.Hex("#D93B3B")); // checked cloth
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(-0.34f + i * 0.23f, 0.795f, 0), new Vector3(0.1f, 0.005f, 0.5f), Color.white);
        Art.P(Cyl, t, new Vector3(0.2f, 0.84f, 0.05f), new Vector3(0.24f, 0.03f, 0.24f), Color.white);
        Art.P(Sphere, t, new Vector3(-0.2f, 0.88f, -0.05f), Vector3.one * 0.14f, Art.Hex("#E0314B"));
        NewArt.Apply(t, "PicnicTable");
        Art.Solid(t, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.9f, 1.5f));
    }

    // crops on a farm plot: 8 plants that grow through 4 stages, with the fruit showing once ripe (stage 4)
    public static Transform CropPlants(Transform plot, int crop, int stage)
    {
        var t = Art.Node("plants", plot, Vector3.zero);
        float k = new[] { 0.35f, 0.6f, 0.82f, 1f, 1f }[Mathf.Clamp(stage, 0, 4)];
        bool ripe = stage >= 4;
        Color leaf = Art.Hex("#5FA83E"), dark = Art.Hex("#3E7A2E");
        for (int r = 0; r < 2; r++)
            for (int c = 0; c < 4; c++)
            {
                if (crop == 3 && (r + c) % 2 == 1) continue; // pumpkins need room
                var p = Art.Node("plant", t, new Vector3(-0.95f + c * 0.63f, 0.11f, r == 0 ? -0.45f : 0.45f));
                p.localScale = Vector3.one * k;
                p.localEulerAngles = new Vector3(0, (r * 4 + c) * 47f, 0);
                switch (crop)
                {
                    case 0: // carrot: feathery tops, orange shoulders when ripe
                        for (int i = -1; i <= 1; i++) Art.P(Cube, p, new Vector3(i * 0.05f, 0.18f, 0), new Vector3(0.03f, 0.36f, 0.03f), new Vector3(0, 0, i * 20), leaf);
                        if (ripe) Art.P(Cube, p, new Vector3(0, 0.02f, 0), new Vector3(0.12f, 0.08f, 0.12f), Art.Hex("#F08A3C"));
                        break;
                    case 1: // potato: a low bush, white flowers when ripe
                        Art.P(Sphere, p, new Vector3(0, 0.16f, 0), new Vector3(0.4f, 0.3f, 0.4f), dark);
                        if (ripe) { Art.P(Sphere, p, new Vector3(0.08f, 0.32f, 0), Vector3.one * 0.07f, Color.white); Art.P(Sphere, p, new Vector3(0.16f, 0.02f, 0.12f), Vector3.one * 0.12f, Art.Hex("#B08A5A")); }
                        break;
                    case 2: // corn: tall stalk, a cob on the side
                        Art.P(Cube, p, new Vector3(0, 0.7f, 0), new Vector3(0.06f, 1.4f, 0.06f), leaf);
                        Art.P(Cube, p, new Vector3(0.12f, 0.6f, 0), new Vector3(0.3f, 0.03f, 0.08f), new Vector3(0, 0, 25), leaf);
                        Art.P(Cube, p, new Vector3(-0.12f, 0.95f, 0), new Vector3(0.3f, 0.03f, 0.08f), new Vector3(0, 0, -25), leaf);
                        if (ripe) Art.P(Cylinder(), p, new Vector3(0.09f, 0.85f, 0), new Vector3(0.08f, 0.12f, 0.08f), new Vector3(0, 0, -20), Art.Hex("#F2C94C"));
                        break;
                    case 3: // pumpkin: flat vine leaves, a big orange pumpkin
                        Art.P(Cube, p, new Vector3(0, 0.04f, 0), new Vector3(0.6f, 0.04f, 0.5f), leaf);
                        if (ripe) { Art.P(Sphere, p, new Vector3(0, 0.2f, 0), new Vector3(0.48f, 0.36f, 0.48f), Art.Hex("#E8822A")); Art.P(Cube, p, new Vector3(0, 0.4f, 0), new Vector3(0.04f, 0.1f, 0.04f), Art.Hex("#5C7A2E")); }
                        else if (stage >= 2) Art.P(Sphere, p, new Vector3(0, 0.1f, 0), Vector3.one * 0.2f, Art.Hex("#9AB84A"));
                        break;
                    case 4: // cotton: woody stalk, white puffs
                        Art.P(Cube, p, new Vector3(0, 0.35f, 0), new Vector3(0.05f, 0.7f, 0.05f), Art.Hex("#7A6040"));
                        Art.P(Sphere, p, new Vector3(0, 0.55f, 0), new Vector3(0.3f, 0.2f, 0.3f), dark);
                        if (ripe) for (int i = 0; i < 3; i++) Art.P(Sphere, p, new Vector3(-0.1f + i * 0.1f, 0.7f + (i % 2) * 0.06f, 0.05f), Vector3.one * 0.12f, Color.white);
                        break;
                    case 5: // flax: thin stalks, little blue flowers
                        for (int i = -1; i <= 1; i++) Art.P(Cube, p, new Vector3(i * 0.06f, 0.3f, 0), new Vector3(0.02f, 0.6f, 0.02f), new Vector3(0, 0, i * 8), leaf);
                        if (ripe) for (int i = -1; i <= 1; i++) Art.P(Sphere, p, new Vector3(i * 0.1f, 0.62f, 0), Vector3.one * 0.07f, Art.Hex("#6F9CE0"));
                        break;
                    default: // herbs: a low silvery bush with purple flowers
                        Art.P(Sphere, p, new Vector3(0, 0.12f, 0), new Vector3(0.36f, 0.24f, 0.36f), Art.Hex("#7FA88A"));
                        if (ripe) for (int i = 0; i < 3; i++) Art.P(Cube, p, new Vector3(-0.08f + i * 0.08f, 0.3f, 0), new Vector3(0.03f, 0.12f, 0.03f), Art.Hex("#A56BD6"));
                        break;
                }
            }
        return t;
    }

    // a tilled patch with a low wooden border (camp farm plots, and the ones you build)
    public static Renderer FarmPatch(Transform t)
    {
        var soil = Art.P(Cube, t, new Vector3(0, 0.06f, 0), new Vector3(2.8f, 0.1f, 2.2f), Art.Hex("#5E4630")).GetComponent<Renderer>();
        for (int i = 0; i < 2; i++) Art.P(Cube, t, new Vector3(0, 0.115f, -0.45f + i * 0.9f), new Vector3(2.5f, 0.02f, 0.5f), Art.Hex("#6E5238"));
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, t, new Vector3(s * 1.45f, 0.12f, 0), new Vector3(0.1f, 0.22f, 2.3f), Wood);
            Art.P(Cube, t, new Vector3(0, 0.12f, s * 1.15f), new Vector3(3f, 0.22f, 0.1f), Wood);
        }
        return soil;
    }

    // a bunk bed for one more survivor: two frames, mattresses, blankets and a ladder
    public static void BunkBed(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("BunkBed", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Color w = Art.Hex("#A87444"), d = Sh(w, 0.75f);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Art.P(Cube, t, new Vector3(sx * 0.95f, 0.85f, sz * 0.45f), new Vector3(0.1f, 1.7f, 0.1f), d, sx < 0 && sz < 0);
        for (int lv = 0; lv < 2; lv++)
        {
            float y = 0.35f + lv * 0.9f;
            Art.P(Cube, t, new Vector3(0, y, 0), new Vector3(1.95f, 0.08f, 0.95f), w);
            Art.P(Cube, t, new Vector3(0, y + 0.1f, 0), new Vector3(1.8f, 0.12f, 0.82f), Art.Hex("#E8E0D0"));
            Art.P(Cube, t, new Vector3(0.25f, y + 0.18f, 0), new Vector3(1.2f, 0.06f, 0.86f), lv == 0 ? Art.Hex("#4F7CAC") : Art.Hex("#C0504D"));
            Art.P(Cube, t, new Vector3(-0.7f, y + 0.2f, 0), new Vector3(0.32f, 0.1f, 0.6f), Color.white);
        }
        for (int r = 0; r < 4; r++) Art.P(Cube, t, new Vector3(0.75f, 0.3f + r * 0.32f, 0.52f), new Vector3(0.32f, 0.05f, 0.05f), d);
        NewArt.Apply(t, "BunkBeds");
        Art.Solid(t, new Vector3(0, 0.9f, 0), new Vector3(1.95f, 1.8f, 0.95f));
    }

    // a round cushion with a raised rim and a food bowl, for Scout (v0.18)
    public static void DogBedModel(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("DogBed", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cyl, t, new Vector3(0, 0.08f, 0), new Vector3(1.1f, 0.08f, 1.1f), Art.Hex("#7A4E8C"));
        Art.P(Cyl, t, new Vector3(0, 0.13f, 0), new Vector3(0.85f, 0.05f, 0.85f), Art.Hex("#E8DCC8"));
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;
            Art.P(Sphere, t, new Vector3(Mathf.Sin(a) * 0.5f, 0.18f, Mathf.Cos(a) * 0.5f), new Vector3(0.32f, 0.22f, 0.32f), Art.Hex("#7A4E8C"));
        }
        Art.P(Cyl, t, new Vector3(0.75f, 0.05f, -0.45f), new Vector3(0.3f, 0.05f, 0.3f), Art.Hex("#C0392B"));
        Art.P(Cyl, t, new Vector3(0.75f, 0.08f, -0.45f), new Vector3(0.22f, 0.02f, 0.22f), Art.Hex("#8A5A30"));
        NewArt.Apply(t, "DogBed");
    }

    // armor on a character: head (0) body (1) feet (2), tier 1 cloth .. 4 crystal
    public static void GearPiece(Transform root, Rig rig, int slot, int tier)
    {
        Color c = tier == 1 ? Art.Hex("#C9B48A") : tier == 2 ? Art.Hex("#7A4E2E") : tier == 3 ? Art.Hex("#8C99A6") : Art.Hex("#B08AE0");
        float glow = tier == 4 ? 0.35f : 0f;
        switch (slot)
        {
            case 0:
                if (tier == 1) { Art.P(Sphere, root, new Vector3(0, 1.56f, -0.03f), new Vector3(0.88f, 0.46f, 0.86f), Art.Hex("#C0504D")); Art.P(Sphere, root, new Vector3(0, 1.82f, -0.05f), Vector3.one * 0.16f, Color.white); }
                else if (tier == 2) { Art.P(Sphere, root, new Vector3(0, 1.55f, -0.04f), new Vector3(0.88f, 0.44f, 0.86f), c); Art.P(Cyl, root, new Vector3(0, 1.48f, 0.12f), new Vector3(0.95f, 0.02f, 0.9f), c); }
                else if (tier == 3) { Art.P(Sphere, root, new Vector3(0, 1.52f, -0.02f), new Vector3(0.92f, 0.6f, 0.9f), c); Art.P(Cube, root, new Vector3(0, 1.32f, 0.42f), new Vector3(0.06f, 0.24f, 0.05f), c); }
                else { Art.P(Cyl, root, new Vector3(0, 1.58f, 0), new Vector3(0.86f, 0.03f, 0.84f), c, false, glow); Art.P(Cube, root, new Vector3(0, 1.62f, 0.42f), new Vector3(0.1f, 0.16f, 0.06f), Crystal, false, 1.5f); }
                break;
            case 1:
                Art.P(Cube, root, new Vector3(0, 0.66f, 0), new Vector3(0.67f, 0.46f, 0.45f), c, false, glow);
                if (tier >= 3) for (int s = -1; s <= 1; s += 2) Art.P(Sphere, root, new Vector3(s * 0.36f, 0.9f, 0), new Vector3(0.3f, 0.18f, 0.32f), c, false, glow); // shoulder pads
                if (tier == 2) Art.P(Cube, root, new Vector3(0, 0.5f, 0.23f), new Vector3(0.5f, 0.06f, 0.02f), Art.Hex("#4A2E1A")); // belt
                break;
            default:
                foreach (var leg in new[] { rig.legL, rig.legR })
                    Art.P(Cube, Art.Node("GearBoot", leg, Vector3.zero), new Vector3(0, -0.3f, 0.02f), new Vector3(0.26f, 0.15f, 0.31f), c, false, glow);
                break;
        }
    }

    // camp power: a coal generator, a solar panel, and an electric fence segment
    public static Transform Generator(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Generator", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cube, t, new Vector3(0, 0.45f, 0), new Vector3(1.3f, 0.8f, 0.8f), Art.Hex("#C8A03A"), true);
        Art.P(Cube, t, new Vector3(0, 0.88f, 0), new Vector3(1.36f, 0.08f, 0.86f), Art.Hex("#3D3D3D"));
        Art.P(Cyl, t, new Vector3(0.45f, 1.2f, -0.2f), new Vector3(0.14f, 0.35f, 0.14f), Art.Hex("#5A5A5A")); // exhaust
        Art.P(Cube, t, new Vector3(-0.3f, 0.55f, 0.41f), new Vector3(0.4f, 0.3f, 0.02f), Art.Hex("#3D3D3D"));
        Art.P(Sphere, t, new Vector3(0.35f, 0.6f, 0.42f), Vector3.one * 0.08f, new Color(0.4f, 1f, 0.5f), false, 2f);
        for (int s = -1; s <= 1; s += 2) Art.P(Cube, t, new Vector3(s * 0.55f, 0.05f, 0), new Vector3(0.1f, 0.1f, 0.9f), Art.Hex("#3D3D3D"));
        NewArt.Apply(t, "Generator");
        return t;
    }

    public static void SolarPanel(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("SolarPanel", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cube, t, new Vector3(0, 0.5f, 0), new Vector3(0.12f, 1f, 0.12f), Art.Hex("#8C99A6"), true);
        var panel = Art.Node("panel", t, new Vector3(0, 1.05f, 0));
        panel.localEulerAngles = new Vector3(-30, 0, 0);
        Art.P(Cube, panel, Vector3.zero, new Vector3(1.4f, 0.05f, 0.9f), Art.Hex("#C0C8D0"));
        Art.P(Cube, panel, new Vector3(0, 0.03f, 0), new Vector3(1.3f, 0.02f, 0.8f), Art.Hex("#2A3E6A"));
        for (int i = 0; i < 3; i++) Art.P(Cube, panel, new Vector3(-0.43f + i * 0.43f, 0.045f, 0), new Vector3(0.02f, 0.01f, 0.8f), Art.Hex("#8CA0C8"));
        NewArt.Apply(t, "SolarPanel");
    }

    public static Transform ElectricFence(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("ElectricFence", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        for (int s = -1; s <= 1; s += 2) { Art.P(Cube, t, new Vector3(s * 1f, 0.6f, 0), new Vector3(0.12f, 1.2f, 0.12f), Art.Hex("#5A5A5A"), true); Art.P(Cube, t, new Vector3(s * 1f, 1.22f, 0), new Vector3(0.16f, 0.06f, 0.16f), Art.Hex("#C8A03A")); }
        for (int w = 0; w < 3; w++) Art.P(Cube, t, new Vector3(0, 0.35f + w * 0.35f, 0), new Vector3(2f, 0.025f, 0.025f), Art.Hex("#B8C0C8"));
        NewArt.Apply(t, "ElectricFence");
        return t;
    }

    // the Wayfarer caravan: a covered wagon with crates and lanterns
    public static void Wagon(Transform t)
    {
        Color w = Art.Hex("#A87444"), d = DarkWood;
        Art.P(Cube, t, new Vector3(0, 0.75f, 0), new Vector3(2.8f, 0.5f, 1.5f), w, true);
        for (int i = 0; i < 4; i++)
        {
            float a = Mathf.Lerp(-70, 70, i / 3f);
            var arc = Art.Node("arc", t, new Vector3(0, 1f, 0));
            arc.localEulerAngles = new Vector3(a, 0, 0);
            Art.P(Cube, arc, new Vector3(0, 0.75f, 0), new Vector3(2.7f, 0.06f, 0.82f), i % 2 == 0 ? Art.Hex("#F2E8D5") : Art.Hex("#E0D2B5"));
        }
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                Art.P(Cyl, t, new Vector3(sx * 0.95f, 0.45f, sz * 0.82f), new Vector3(0.9f, 0.05f, 0.9f), new Vector3(90, 0, 0), d);
        Art.P(Cube, t, new Vector3(-1.8f, 0.55f, 0), new Vector3(1f, 0.08f, 0.12f), d); // shaft
        Crate(Art.Node("crate", t, new Vector3(1.9f, 0, 0.6f)), Art.Hex("#B08050"), true);
        Barrel(t, new Vector3(1.8f, 0, -0.5f), Art.Hex("#4F7CAC"));
        var lamp = Art.Node("lamp", t, new Vector3(-1.4f, 1.3f, 0.75f));
        Art.P(Cube, lamp, Vector3.zero, new Vector3(0.16f, 0.2f, 0.16f), Art.Hex("#FFD58A"), false, 1.8f);
        DayNight.NightLights.Add(Art.PointLight(lamp, Vector3.zero, Art.Hex("#FFD08A"), 7, 1.5f));
        // a striped sign so you can tell it's a shop
        Art.P(Cube, t, new Vector3(0, 2.15f, 0.8f), new Vector3(1.2f, 0.35f, 0.04f), Art.Hex("#2E86C1"));
        Art.P(Cube, t, new Vector3(0, 2.15f, 0.83f), new Vector3(0.9f, 0.1f, 0.02f), Color.white);
        NewArt.Apply(t, "CaravanWagon");
    }

    // the tanning rack: a frame with stretched hides, a soaking tub and a scraping log
    public static Transform TanningRack(Transform parent)
    {
        var t = Art.Node("built", parent, Vector3.zero);
        Color d = DarkWood, hide = Art.Hex("#B98A5E"), hide2 = Art.Hex("#9A6B43");
        for (int s = -1; s <= 1; s += 2) Art.P(Cube, t, new Vector3(s * 1.1f, 0.9f, -0.2f), new Vector3(0.12f, 1.8f, 0.12f), d, true);
        Art.P(Cube, t, new Vector3(0, 1.75f, -0.2f), new Vector3(2.4f, 0.1f, 0.1f), d);
        Art.P(Cube, t, new Vector3(0, 0.25f, -0.2f), new Vector3(2.4f, 0.1f, 0.1f), d);
        Art.P(Cube, t, new Vector3(-0.5f, 1f, -0.2f), new Vector3(0.9f, 1.2f, 0.03f), hide);
        Art.P(Cube, t, new Vector3(0.52f, 1.02f, -0.2f), new Vector3(0.85f, 1.1f, 0.03f), hide2);
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(-0.9f + i * 0.6f, 1.62f, -0.2f), new Vector3(0.02f, 0.2f, 0.02f), Art.Hex("#D8C8A8")); // lacing
        Art.P(Cyl, t, new Vector3(1.6f, 0.3f, 0.4f), new Vector3(0.8f, 0.3f, 0.8f), Art.Hex("#7A5A3A"), true);           // tub
        Art.P(Cyl, t, new Vector3(1.6f, 0.58f, 0.4f), new Vector3(0.7f, 0.02f, 0.7f), Art.Hex("#6B5A3A"));
        Art.P(Cyl, t, new Vector3(-1.5f, 0.35f, 0.5f), new Vector3(0.35f, 0.6f, 0.35f), new Vector3(0, 0, 70), Wood); // scraping log
        Art.P(Cube, t, new Vector3(-1.2f, 0.62f, 0.5f), new Vector3(0.5f, 0.03f, 0.4f), hide2);
        return NewArt.Wrap(t, "TanningRack");
    }

    // the expedition table: a big map with pins, a lantern, a pack and a little flag
    public static Transform MapTable(Transform parent)
    {
        var t = Art.Node("built", parent, Vector3.zero);
        Color w = Art.Hex("#B07A45"), d = DarkWood;
        Art.P(Cube, t, new Vector3(0, 0.85f, 0), new Vector3(2.3f, 0.1f, 1.3f), w, true);
        for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Art.P(Cube, t, new Vector3(sx * 1f, 0.4f, sz * 0.52f), new Vector3(0.12f, 0.8f, 0.12f), d);
        Art.P(Cube, t, new Vector3(0, 0.91f, 0), new Vector3(1.9f, 0.01f, 1.05f), Art.Hex("#E8DCB8"));          // the map
        Art.P(Cube, t, new Vector3(-0.3f, 0.917f, 0.1f), new Vector3(0.12f, 0.005f, 0.9f), Art.Hex("#7A7A7A"));   // the road on it
        Art.P(Cube, t, new Vector3(0.45f, 0.917f, -0.2f), new Vector3(0.5f, 0.005f, 0.35f), Art.Hex("#7FB0D8"));  // a lake
        Color[] pins = { Art.Hex("#D8432F"), Art.Hex("#E0B040"), Art.Hex("#4F7CAC"), Art.Hex("#6FAF45"), Art.Hex("#B565FF") };
        for (int i = 0; i < pins.Length; i++)
        {
            var pp = new Vector3(-0.75f + i * 0.36f, 0.96f, (i % 2 == 0 ? 0.25f : -0.3f));
            Art.P(Cube, t, pp, new Vector3(0.015f, 0.09f, 0.015f), Art.Hex("#C8C8C8"));
            Art.P(Sphere, t, pp + Vector3.up * 0.05f, Vector3.one * 0.06f, pins[i]);
        }
        var lantern = Art.Node("Lantern", t, new Vector3(0.95f, 0.9f, 0.45f));
        Art.P(Cube, lantern, new Vector3(0, 0.12f, 0), new Vector3(0.18f, 0.22f, 0.18f), Art.Hex("#FFD58A"), false, 1.6f);
        Art.P(Cube, lantern, new Vector3(0, 0.25f, 0), new Vector3(0.2f, 0.04f, 0.2f), Art.Hex("#3D3D3D"));
        DayNight.NightLights.Add(Art.PointLight(lantern, new Vector3(0, 0.3f, 0), Art.Hex("#FFD08A"), 6, 1.4f));
        // a backpack and a coil of rope by the table, a pennant on a pole behind it
        Art.P(Cube, t, new Vector3(-1.45f, 0.3f, 0.2f), new Vector3(0.45f, 0.6f, 0.3f), Art.Hex("#6A7A4A"));
        Art.P(Cyl, t, new Vector3(-1.45f, 0.05f, -0.45f), new Vector3(0.45f, 0.05f, 0.45f), Art.Hex("#C9A86A"));
        Art.P(Cube, t, new Vector3(1.3f, 1.3f, 0.7f), new Vector3(0.07f, 2.6f, 0.07f), d);
        Art.P(Cube, t, new Vector3(1.55f, 2.35f, 0.7f), new Vector3(0.5f, 0.32f, 0.02f), Art.Hex("#E0B040"));
        // v0.34: sized to the table itself (it used to be fitted to the pennant pole's height and came out twice as big as you)
        var olds = NewArt.Shown(t);
        if (NewArt.Box(t, "ExpeditionTable", Vector3.zero, new Vector3(2.2f, 1.0f, 1.25f), 0, NewArt.Fit.Stretch) != null) NewArt.Hide(olds);
        return t;
    }

    public static void VeggieGarden(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Garden", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cube, t, new Vector3(0, 0.08f, 0), new Vector3(1.9f, 0.16f, 1.3f), Art.Hex("#5A4030"));
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, t, new Vector3(0, 0.12f, s * 0.68f), new Vector3(2.0f, 0.24f, 0.08f), Wood);
            Art.P(Cube, t, new Vector3(s * 0.98f, 0.12f, 0), new Vector3(0.08f, 0.24f, 1.44f), Wood);
        }
        for (int r = 0; r < 3; r++)
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-0.66f + i * 0.44f, 0.18f, -0.4f + r * 0.4f);
                if (r == 1) { Art.P(Sphere, t, p + Vector3.up * 0.1f, new Vector3(0.3f, 0.22f, 0.3f), Art.Hex("#8FC46A")); Art.P(Sphere, t, p + Vector3.up * 0.14f, new Vector3(0.18f, 0.14f, 0.18f), Art.Hex("#B7E08A")); } // cabbage
                else
                {
                    Art.P(Cube, t, p + Vector3.up * 0.02f, new Vector3(0.08f, 0.06f, 0.08f), Art.Hex("#F08A3C")); // carrot top
                    for (int k = -1; k <= 1; k++) Art.P(Cube, t, p + new Vector3(k * 0.04f, 0.14f, 0), new Vector3(0.025f, 0.22f, 0.025f), new Vector3(0, 0, k * 18), Leaf);
                }
            }
        Art.P(Cube, t, new Vector3(1.15f, 0.35f, 0.55f), new Vector3(0.05f, 0.7f, 0.05f), new Vector3(0, 0, -10), Wood); // little sign
        Art.P(Cube, t, new Vector3(1.2f, 0.65f, 0.55f), new Vector3(0.3f, 0.18f, 0.03f), Art.Hex("#F2E8D5"));
        Art.P(Cyl, t, new Vector3(-1.2f, 0.15f, -0.45f), new Vector3(0.28f, 0.15f, 0.28f), Art.Hex("#4F81BD")); // watering can
        Art.P(Cube, t, new Vector3(-1.2f, 0.25f, -0.3f), new Vector3(0.04f, 0.04f, 0.25f), new Vector3(-30, 0, 0), Art.Hex("#4F81BD"));
        NewArt.Apply(t, "VeggieGarden");
    }

    public static void Well(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Well", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f * Mathf.Deg2Rad;
            Art.P(Cube, t, new Vector3(Mathf.Cos(a) * 0.62f, 0.35f, Mathf.Sin(a) * 0.62f), new Vector3(0.42f, 0.7f, 0.24f), new Vector3(0, -i * 36 + 90, 0), i % 2 == 0 ? Stone : Art.Hex("#868A90"), i == 0);
        }
        Art.P(Cyl, t, new Vector3(0, 0.35f, 0), new Vector3(1.4f, 0.35f, 1.4f), Stone, true);
        Art.P(Cyl, t, new Vector3(0, 0.66f, 0), new Vector3(1.0f, 0.02f, 1.0f), Art.Hex("#2C4A5C")); // water
        for (int s = -1; s <= 1; s += 2) Art.P(Cube, t, new Vector3(s * 0.62f, 1.25f, 0), new Vector3(0.12f, 1.3f, 0.12f), DarkWood);
        Art.P(Cyl, t, new Vector3(0, 1.6f, 0), new Vector3(0.12f, 0.65f, 0.12f), new Vector3(0, 0, 90), Wood); // crank
        Art.P(Cube, t, new Vector3(0.72f, 1.5f, 0), new Vector3(0.05f, 0.25f, 0.05f), DarkWood);
        for (int s = -1; s <= 1; s += 2)
            Art.P(Cube, t, new Vector3(0, 2.05f, s * 0.42f), new Vector3(1.6f, 0.08f, 0.95f), new Vector3(s * 32, 0, 0), Art.Hex("#8E4B3A"));
        Art.P(Cube, t, new Vector3(0, 1.3f, 0), new Vector3(0.02f, 0.55f, 0.02f), Art.Hex("#C9B27A")); // rope + bucket
        Art.P(Cyl, t, new Vector3(0, 1.0f, 0), new Vector3(0.24f, 0.1f, 0.24f), Wood);
        NewArt.Apply(t, "Well");
    }

    public static void Scarecrow(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Scarecrow", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Color straw = Art.Hex("#E3C16F");
        Art.P(Cube, t, new Vector3(0, 0.9f, 0), new Vector3(0.1f, 1.8f, 0.1f), DarkWood, true);
        Art.P(Cube, t, new Vector3(0, 1.4f, 0), new Vector3(1.4f, 0.08f, 0.08f), DarkWood);
        Art.P(Cube, t, new Vector3(0, 1.25f, 0), new Vector3(0.5f, 0.55f, 0.28f), Art.Hex("#4F81BD")); // shirt
        Art.P(Cube, t, new Vector3(0.1f, 1.2f, -0.15f), new Vector3(0.14f, 0.14f, 0.01f), Art.Hex("#E85D4A")); // patch
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(Cube, t, new Vector3(s * 0.45f, 1.4f, 0), new Vector3(0.4f, 0.16f, 0.18f), Art.Hex("#4F81BD"));
            Art.P(Cube, t, new Vector3(s * 0.7f, 1.38f, 0), new Vector3(0.12f, 0.12f, 0.12f), new Vector3(0, 0, s * 30), straw);
        }
        Art.P(Sphere, t, new Vector3(0, 1.75f, 0), new Vector3(0.42f, 0.44f, 0.4f), Art.Hex("#E8D9B0"));
        Art.P(Cube, t, new Vector3(-0.08f, 1.78f, -0.2f), new Vector3(0.06f, 0.06f, 0.01f), Art.Hex("#2E2E2E"));
        Art.P(Cube, t, new Vector3(0.08f, 1.78f, -0.2f), new Vector3(0.06f, 0.06f, 0.01f), Art.Hex("#2E2E2E"));
        Art.P(Cube, t, new Vector3(0, 1.66f, -0.2f), new Vector3(0.16f, 0.02f, 0.01f), Art.Hex("#2E2E2E"));
        Art.P(Cyl, t, new Vector3(0, 1.97f, 0), new Vector3(0.7f, 0.02f, 0.7f), Art.Hex("#B5834F")); // straw hat
        Art.P(Cyl, t, new Vector3(0, 2.06f, 0), new Vector3(0.36f, 0.1f, 0.36f), Art.Hex("#B5834F"));
        Art.P(Cube, t, new Vector3(0, 0.95f, 0), new Vector3(0.3f, 0.12f, 0.2f), straw);
        Art.P(Sphere, t, new Vector3(0.6f, 1.5f, 0), new Vector3(0.18f, 0.12f, 0.12f), Art.Hex("#2E2E2E")); // the crow it's failing to scare
        Art.P(Cube, t, new Vector3(0.7f, 1.5f, 0), new Vector3(0.08f, 0.03f, 0.04f), Art.Hex("#E0B040"));
        NewArt.Apply(t, "Scarecrow");
    }

    public static Transform Tent(Transform parent)
    {
        // A-frame tent: ridge along z, door facing +z
        var t = Art.Node("Tent", parent, Vector3.zero);
        Color c = Art.Hex("#E8A33D"), c2 = Sh(Art.Hex("#E8A33D"), 0.82f), rope = Art.Hex("#E8DCC0"), pole = Art.Hex("#6B4A2B");
        const float hw = 1.25f, h = 1.6f, len = 2.8f;
        float slope = Mathf.Sqrt(hw * hw + h * h), ang = Mathf.Atan2(h, hw) * Mathf.Rad2Deg;
        for (int s = -1; s <= 1; s += 2)
        {
            var side = Art.Node("side", t, new Vector3(s * hw / 2, h / 2, 0));
            side.localEulerAngles = new Vector3(0, 0, -s * ang);
            Art.P(Cube, side, Vector3.zero, new Vector3(slope + 0.1f, 0.06f, len), s < 0 ? c : c2, true);
            Art.P(Cube, side, new Vector3(0, 0.035f, len / 2 - 0.08f), new Vector3(slope + 0.1f, 0.01f, 0.12f), Art.Hex("#C77B2A")); // seam trim
            Art.P(Cube, side, new Vector3(0, 0.035f, -len / 2 + 0.08f), new Vector3(slope + 0.1f, 0.01f, 0.12f), Art.Hex("#C77B2A"));
            if (s < 0) Art.P(Cube, side, new Vector3(0.2f, 0.035f, -0.4f), new Vector3(0.45f, 0.01f, 0.4f), new Vector3(0, 12, 0), Art.Hex("#4F81BD")); // patch
            for (int k = -1; k <= 1; k++) // pegs along the bottom edge
                Art.P(Cube, t, new Vector3(s * (hw + 0.12f), 0.08f, k * 1.1f), new Vector3(0.05f, 0.16f, 0.05f), pole);
        }
        // triangle ends: a diamond squashed by its parent, the bottom half is under the ground
        float d = hw * 1.41421356f;
        foreach (var (z, col, scale) in new[] { (-len / 2 + 0.02f, c2, 1f), (len / 2 - 0.03f, Art.Hex("#3A2A1E"), 0.86f) })
        {
            var g = Art.Node("end", t, new Vector3(0, 0, z));
            g.localScale = new Vector3(1, h / hw, 1);
            Art.P(Cube, g, Vector3.zero, new Vector3(d * scale, d * scale, 0.05f), new Vector3(0, 0, 45), col);
        }
        // rolled-up door flaps along the front edges
        for (int s = -1; s <= 1; s += 2)
        {
            var flap = Art.Node("flap", t, new Vector3(s * hw * 0.55f, h * 0.45f, len / 2 + 0.02f));
            flap.localEulerAngles = new Vector3(0, 0, -s * ang);
            Art.P(Cyl, flap, Vector3.zero, new Vector3(0.14f, slope * 0.42f, 0.14f), new Vector3(0, 0, 90), c2);
            Art.P(Cube, flap, new Vector3(0, 0, 0.02f), new Vector3(0.03f, 0.16f, 0.16f), rope);
        }
        // poles, ridge and guy ropes
        Art.P(Cyl, t, new Vector3(0, h + 0.03f, 0), new Vector3(0.07f, len / 2 + 0.15f, 0.07f), new Vector3(90, 0, 0), pole);
        foreach (int s in new[] { -1, 1 })
        {
            float z = s * (len / 2 + 0.1f);
            Art.P(Cyl, t, new Vector3(0, h / 2 + 0.05f, z), new Vector3(0.06f, h / 2 + 0.05f, 0.06f), pole);
            Art.P(Sphere, t, new Vector3(0, h + 0.12f, z), Vector3.one * 0.1f, Art.Hex("#C9A13A"));
            var top = new Vector3(0, h + 0.05f, z); var peg = new Vector3(0, 0.05f, s * (len / 2 + 1.1f));
            var r = Art.P(Cube, t, (top + peg) / 2, new Vector3(0.025f, 0.025f, (peg - top).magnitude), rope);
            r.transform.localRotation = Quaternion.LookRotation(peg - top);
            Art.P(Cube, t, peg + Vector3.up * 0.05f, new Vector3(0.06f, 0.16f, 0.06f), pole);
        }
        // inside: sleeping bag + pillow peeking out, ground mat, a lantern by the door
        Art.P(Cube, t, new Vector3(0, 0.02f, 0), new Vector3(hw * 1.9f, 0.03f, len - 0.1f), Art.Hex("#6B8E4E"));
        Art.P(Cube, t, new Vector3(-0.3f, 0.12f, 0.35f), new Vector3(0.7f, 0.18f, 1.7f), Art.Hex("#3E6E8E"));
        Art.P(Cube, t, new Vector3(-0.3f, 0.2f, -0.45f), new Vector3(0.45f, 0.12f, 0.3f), Art.Hex("#F2E8D5"));
        Art.P(Cube, t, new Vector3(0, 0.02f, len / 2 + 0.7f), new Vector3(1.6f, 0.04f, 1.1f), Art.Hex("#7A5A3A"));
        Art.P(Cube, t, new Vector3(0.95f, 0.18f, len / 2 + 0.55f), new Vector3(0.18f, 0.26f, 0.18f), Art.Hex("#FFE7A0"), false, 1.2f);
        Art.P(Cube, t, new Vector3(0.95f, 0.33f, len / 2 + 0.55f), new Vector3(0.22f, 0.04f, 0.22f), Art.Hex("#3D3D3D"));
        Art.P(Cyl, t, new Vector3(-0.85f, 0.1f, len / 2 + 0.6f), new Vector3(0.18f, 0.1f, 0.18f), Art.Hex("#B5332E")); // mug
        // v0.41: fit the model to a box on the ground (the end diamonds reach 1.6 m underground, and the model stood
        // on their bottom: only the top half metre of the tent showed)
        var box = NewArt.Box(t, "Tent", Vector3.zero, new Vector3(2.9f, 1.9f, 3.1f), 0, NewArt.Fit.Height);
        if (box != null) foreach (var r in t.GetComponentsInChildren<Renderer>()) if (!r.transform.IsChildOf(box)) r.enabled = false;
        Art.Solid(t, new Vector3(0, 0.9f, 0), new Vector3(2.4f, 1.8f, 2.6f));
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
        NewArt.Apply(t, "StreetLamp");
    }

    public static void PowerPole(Transform parent, Vector3 pos)
    {
        var t = Art.Node("PowerPole", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 2.6f, 0), new Vector3(0.22f, 2.6f, 0.22f), Art.Hex("#6B4A2B"), true);
        Art.P(Cube, t, new Vector3(0, 4.8f, 0), new Vector3(1.6f, 0.1f, 0.1f), Art.Hex("#5C3A1E"));
        for (int i = -1; i <= 1; i += 2) Art.P(Cyl, t, new Vector3(i * 0.65f, 4.92f, 0), new Vector3(0.07f, 0.06f, 0.07f), Art.Hex("#7AB8D9"));
        Art.P(Cyl, t, new Vector3(0.18f, 4.2f, 0), new Vector3(0.3f, 0.3f, 0.3f), Art.Hex("#8C99A6"));
        NewArt.Apply(t, "PowerPole");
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
        NewArt.Apply(t, "Hydrant");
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
        NewArt.Apply(t, "BusStop");
    }

    public static void TrafficLight(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("TrafficLight", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        Art.P(Cyl, t, new Vector3(0, 1.7f, 0), new Vector3(0.12f, 1.7f, 0.12f), Art.Hex("#3D4A55"), true);
        Art.P(Cube, t, new Vector3(0, 3.0f, -0.2f), new Vector3(0.32f, 0.9f, 0.25f), Art.Hex("#2E2E2E"));
        Color[] c = { Art.Hex("#5A1E1E"), Art.Hex("#E0B040"), Art.Hex("#1E3A1E") };
        for (int i = 0; i < 3; i++) Art.P(Cyl, t, new Vector3(0, 3.28f - i * 0.28f, -0.34f), new Vector3(0.18f, 0.02f, 0.18f), new Vector3(90, 0, 0), c[i], false, i == 1 ? 0.8f : 0f);
        NewArt.Apply(t, "TrafficLight");
    }

    public static void Barricade(Transform parent, Vector3 pos, float rot)
    {
        var t = Art.Node("Barricade", parent, pos);
        t.localEulerAngles = new Vector3(0, rot, 0);
        for (int s = -1; s <= 1; s += 2) Art.P(Cube, t, new Vector3(s * 0.8f, 0.45f, 0), new Vector3(0.08f, 0.9f, 0.4f), Art.Hex("#B8BCC2"));
        for (int i = 0; i < 4; i++) Art.P(Cube, t, new Vector3(-0.6f + i * 0.4f, 0.75f, 0), new Vector3(0.4f, 0.22f, 0.06f), i % 2 == 0 ? Art.Hex("#F08A3C") : Color.white);
        NewArt.Apply(t, "Barricade");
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
        NewArt.Apply(t, "Snowman");
        Art.Solid(t, new Vector3(0, 0.8f, 0), new Vector3(0.85f, 1.6f, 0.85f));
    }

    public static void Flag(Transform parent, Vector3 pos, Color c)
    {
        var t = Art.Node("Flag", parent, pos);
        Art.P(Cyl, t, new Vector3(0, 1.5f, 0), new Vector3(0.06f, 1.5f, 0.06f), Art.Hex("#8C99A6"));
        Art.P(Cube, t, new Vector3(0.4f, 2.7f, 0), new Vector3(0.8f, 0.5f, 0.02f), new Vector3(0, 0, -6), c);
        NewArt.Apply(t, "FlagPole");
    }
}
