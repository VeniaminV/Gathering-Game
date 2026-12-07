using UnityEngine;

// v0.36 playtest: the Abandoned Mall in the old block style (like the camp houses) with a proper way down to the
// Mall Basement. The CellCog MallFront model is kept in the project but not used (it's in NewArt's Blocky set).
public static class MallArt
{
    const PrimitiveType Cube = PrimitiveType.Cube, Cyl = PrimitiveType.Cylinder, Sphere = PrimitiveType.Sphere;
    static readonly Color Facade = Art.Hex("#D8CDB8"), FacadeDk = Art.Hex("#B3A78F"), Trim = Art.Hex("#6E6A62"), Glass = Art.Hex("#2F3E4C"),
        GlassHi = Art.Hex("#5C7A8E"), Metal = Art.Hex("#8C99A6"), Dark = Art.Hex("#2A2C30"), Hazard = Art.Hex("#E8B53A");
    static readonly Color[] Awnings = { Art.Hex("#C0504D"), Art.Hex("#4F81BD"), Art.Hex("#5E8E4E"), Art.Hex("#D9883A") };
    static readonly Color[] Signs = { Art.Hex("#3D6E8E"), Art.Hex("#8E3D5C"), Art.Hex("#4E7A3E"), Art.Hex("#8E6A2E") };

    // the building: size.x wide, door side toward -z. Returns the node (solid walls are added by the caller)
    public static Transform Front(Transform parent, Vector3 pos, Vector3 size)
    {
        var t = Art.Node("Mall", parent, pos);
        float W = size.x, H = size.y, D = size.z, fz = -D / 2;
        Art.P(Cube, t, new Vector3(0, H / 2, 0), size, Facade, true);
        Art.P(Cube, t, new Vector3(0, 0.5f, 0), new Vector3(W + 0.1f, 1.0f, D + 0.1f), FacadeDk); // base band
        Art.P(Cube, t, new Vector3(0, H + 0.35f, 0), new Vector3(W + 0.3f, 0.7f, D + 0.3f), Trim); // parapet
        for (int k = 0; k < 9; k++) Art.P(Cube, t, new Vector3(-W / 2 + 1.9f + k * (W - 3.8f) / 8f, H - 0.9f, fz - 0.04f), new Vector3(0.5f, 1.3f, 0.08f), FacadeDk); // pilasters up top
        // three bays: a shop each side, the main entrance in the middle
        float bay = W / 3f;
        for (int b = -1; b <= 1; b++)
        {
            float x = b * bay;
            if (b == 0) { Entrance(t, new Vector3(x, 0, fz), bay); continue; }
            int i = b < 0 ? 0 : 1;
            Shop(t, new Vector3(x, 0, fz), bay, Awnings[i * 2], Signs[i * 2 + 1], i);
        }
        // the big sign over the doors: MALL in white block letters on red
        var sg = Art.Node("sign", t, new Vector3(0, 6.4f, fz - 0.15f));
        Art.P(Cube, sg, Vector3.zero, new Vector3(9.5f, 1.8f, 0.22f), Art.Hex("#B8372E"));
        Art.P(Cube, sg, new Vector3(0, 0, -0.06f), new Vector3(9.8f, 2.0f, 0.1f), Trim);
        Letters(sg, "MALL", new Vector3(-3.3f, 0, -0.14f), 1.15f, 2.2f, Color.white);
        Art.P(Cube, sg, new Vector3(2.9f, -0.55f, -0.16f), new Vector3(0.9f, 0.12f, 0.04f), new Vector3(0, 0, 25), Dark); // a letter fell crooked
        // the roof: AC units, a vent stack, a ladder up the side
        for (int k = 0; k < 4; k++)
        {
            var ac = new Vector3(-W / 2 + 4 + k * (W - 8) / 3f, H + 0.7f, 1.5f - (k % 2) * 2.5f);
            Art.P(Cube, t, ac + Vector3.up * 0.4f, new Vector3(1.8f, 1.1f, 1.4f), Metal);
            Art.P(Cyl, t, ac + new Vector3(0, 0.98f, 0), new Vector3(0.9f, 0.05f, 0.9f), Dark);
        }
        Art.P(Cyl, t, new Vector3(W / 2 - 3, H + 1.4f, 3), new Vector3(0.5f, 1.2f, 0.5f), Metal);
        for (int r = 0; r < 12; r++) Art.P(Cube, t, new Vector3(W / 2 + 0.08f, 0.5f + r * 0.75f, -1.5f), new Vector3(0.06f, 0.05f, 0.6f), Metal);
        Art.P(Cube, t, new Vector3(W / 2 + 0.08f, H / 2, -1.8f), new Vector3(0.06f, H, 0.05f), Metal);
        Art.P(Cube, t, new Vector3(W / 2 + 0.08f, H / 2, -1.2f), new Vector3(0.06f, H, 0.05f), Metal);
        // grime, posters, graffiti stripes along the walls
        Art.P(Cube, t, new Vector3(-W / 2 + 2.2f, 2.0f, fz - 0.05f), new Vector3(0.8f, 1.1f, 0.04f), Art.Hex("#E0D3A8"));
        Art.P(Cube, t, new Vector3(W / 2 - 1.6f, 1.7f, fz - 0.05f), new Vector3(1.4f, 0.25f, 0.04f), new Vector3(0, 0, -8), Art.Hex("#5E8E4E"));
        Art.P(Cube, t, new Vector3(W / 2 - 1.5f, 2.05f, fz - 0.05f), new Vector3(1.1f, 0.2f, 0.04f), new Vector3(0, 0, 6), Art.Hex("#C0504D"));
        // out front: planters with dead shrubs, benches, bins
        foreach (float px in new[] { -bay - 3f, bay + 3f }) // clear of the basement stairs (right of the doors)
        {
            var pl = Art.Node("planter", t, new Vector3(px, 0, fz - 2.2f));
            Art.P(Cube, pl, new Vector3(0, 0.35f, 0), new Vector3(2.2f, 0.7f, 1.0f), FacadeDk, true);
            Art.P(Cube, pl, new Vector3(0, 0.71f, 0), new Vector3(2.0f, 0.04f, 0.8f), Art.Hex("#4A3A2A"));
            for (int k = 0; k < 3; k++) Art.P(Sphere, pl, new Vector3(-0.6f + k * 0.6f, 0.95f, 0), new Vector3(0.5f, 0.45f, 0.5f), Art.Hex("#7A6A4A"));
        }
        Models.Bench(t, new Vector3(-bay / 2 + 1.6f, 0, fz - 2.4f), 0);
        Models.Bench(t, new Vector3(bay / 2 - 1.6f, 0, fz - 2.4f), 0);
        for (int k = -1; k <= 1; k += 2)
        {
            var bin = new Vector3(k * (bay / 2 + 0.6f), 0, fz - 1.0f);
            Art.P(Cyl, t, bin + Vector3.up * 0.45f, new Vector3(0.55f, 0.45f, 0.55f), Art.Hex("#3E5E4E"));
            Art.P(Cyl, t, bin + Vector3.up * 0.92f, new Vector3(0.6f, 0.03f, 0.6f), Dark);
        }
        return t;
    }

    static void Shop(Transform t, Vector3 at, float bay, Color awning, Color sign, int seed)
    {
        float w = bay - 1.6f;
        // shop window: dark glass in a frame, some panes smashed
        Art.P(Cube, t, at + new Vector3(0, 2.0f, -0.04f), new Vector3(w, 2.6f, 0.06f), Glass);
        Art.P(Cube, t, at + new Vector3(0, 0.75f, -0.08f), new Vector3(w + 0.2f, 0.12f, 0.1f), Trim);
        Art.P(Cube, t, at + new Vector3(0, 3.3f, -0.08f), new Vector3(w + 0.2f, 0.12f, 0.1f), Trim);
        for (int k = 0; k <= 4; k++) Art.P(Cube, t, at + new Vector3(-w / 2 + k * w / 4, 2.0f, -0.08f), new Vector3(0.1f, 2.6f, 0.1f), Trim);
        for (int k = 0; k < 4; k++)
        {
            float px = -w / 2 + (k + 0.5f) * w / 4;
            if ((k + seed) % 3 == 1)
            {
                Art.P(Cube, t, at + new Vector3(px, 2.0f, -0.05f), new Vector3(w / 4 - 0.15f, 2.4f, 0.03f), Dark); // smashed: you see the dark shop
                for (int s = 0; s < 3; s++) Art.P(Cube, t, at + new Vector3(px - 0.4f + s * 0.4f, 0.03f, -0.6f - s * 0.2f), new Vector3(0.3f, 0.02f, 0.2f), new Vector3(0, s * 40, 0), GlassHi); // glass on the ground
            }
            else Art.P(Cube, t, at + new Vector3(px - 0.3f, 2.5f, -0.07f), new Vector3(0.12f, 1.2f, 0.01f), new Vector3(0, 0, 30), GlassHi); // a shine
        }
        // a striped awning
        for (int k = 0; k < 8; k++)
            Art.P(Cube, t, at + new Vector3(-w / 2 + (k + 0.5f) * w / 8, 3.75f, -0.75f), new Vector3(w / 8 + 0.01f, 0.08f, 1.5f), new Vector3(-20, 0, 0), k % 2 == 0 ? awning : Color.white);
        Art.P(Cube, t, at + new Vector3(0, 3.48f, -1.45f), new Vector3(w, 0.2f, 0.06f), awning);
        // the shop sign with block "writing"
        Art.P(Cube, t, at + new Vector3(0, 4.7f, -0.1f), new Vector3(w * 0.7f, 0.9f, 0.16f), sign);
        for (int k = 0; k < 6; k++) Art.P(Cube, t, at + new Vector3(-w * 0.27f + k * w * 0.108f, 4.7f, -0.2f), new Vector3(w * 0.07f, 0.45f, 0.03f), Art.Hex("#F2E8D5"));
        // a sale poster in the window and a pile of boxes inside the smashed pane
        Art.P(Cube, t, at + new Vector3(w / 4, 1.7f, -0.09f), new Vector3(0.7f, 0.9f, 0.02f), Art.Hex("#F2C14E"));
        Art.P(Cube, t, at + new Vector3(-w / 2 + 0.6f, 0.35f, 0.4f), new Vector3(0.6f, 0.5f, 0.5f), Art.Hex("#A0703F"));
    }

    static void Entrance(Transform t, Vector3 at, float bay)
    {
        // the canopy on four pillars, glass doors (one smashed in), a rolled-down shutter half-open
        Art.P(Cube, t, at + new Vector3(0, 4.3f, -1.5f), new Vector3(bay - 1f, 0.35f, 3.2f), Trim);
        Art.P(Cube, t, at + new Vector3(0, 4.52f, -1.5f), new Vector3(bay - 0.8f, 0.1f, 3.4f), FacadeDk);
        for (int k = 0; k < 4; k++) Art.P(Cyl, t, at + new Vector3(-bay / 2 + 1.2f + k * (bay - 2.4f) / 3f, 2.15f, -2.8f), new Vector3(0.4f, 2.15f, 0.4f), Facade, true);
        Art.P(Cube, t, at + new Vector3(0, 1.6f, -0.05f), new Vector3(5.2f, 3.2f, 0.06f), Dark);
        for (int k = -2; k <= 2; k++) Art.P(Cube, t, at + new Vector3(k * 1.3f, 1.6f, -0.1f), new Vector3(0.12f, 3.2f, 0.1f), Metal);
        Art.P(Cube, t, at + new Vector3(-1.95f, 1.4f, -0.12f), new Vector3(1.1f, 2.6f, 0.04f), GlassHi * 0.8f);
        Art.P(Cube, t, at + new Vector3(1.95f, 1.4f, -0.12f), new Vector3(1.1f, 2.6f, 0.04f), GlassHi * 0.8f);
        Art.P(Cube, t, at + new Vector3(0.65f, 1.25f, -0.6f), new Vector3(1.1f, 2.4f, 0.05f), new Vector3(0, 55, 0), GlassHi * 0.8f); // the door hangs open
        // the shutter, stuck halfway
        Art.P(Cube, t, at + new Vector3(0, 3.0f, -0.16f), new Vector3(5.2f, 0.9f, 0.05f), Metal);
        for (int k = 0; k < 4; k++) Art.P(Cube, t, at + new Vector3(0, 2.62f + k * 0.24f, -0.2f), new Vector3(5.2f, 0.03f, 0.02f), Dark);
        // a welcome mat and a toppled cart corral
        Art.P(Cube, t, at + new Vector3(0, 0.02f, -0.9f), new Vector3(2.6f, 0.03f, 1.0f), Art.Hex("#5A3A2A"));
        Art.P(Cube, t, at + new Vector3(bay / 2 - 1.2f, 0.4f, -3.6f), new Vector3(2.4f, 0.06f, 0.06f), Metal);
        Art.P(Cube, t, at + new Vector3(bay / 2 - 1.2f, 0.8f, -3.6f), new Vector3(2.4f, 0.06f, 0.06f), Metal);
    }

    // block letters for signs (just the few shapes we need)
    static void Letters(Transform t, string word, Vector3 start, float step, float h, Color c)
    {
        float th = 0.18f, x = start.x;
        foreach (char ch in word)
        {
            var o = new Vector3(x, start.y, start.z);
            switch (ch)
            {
                case 'M':
                    Art.P(Cube, t, o + new Vector3(-0.35f, 0, 0), new Vector3(th, h * 0.6f, 0.06f), c);
                    Art.P(Cube, t, o + new Vector3(0.35f, 0, 0), new Vector3(th, h * 0.6f, 0.06f), c);
                    Art.P(Cube, t, o + new Vector3(-0.17f, 0.18f, 0), new Vector3(th, h * 0.35f, 0.06f), new Vector3(0, 0, 30), c);
                    Art.P(Cube, t, o + new Vector3(0.17f, 0.18f, 0), new Vector3(th, h * 0.35f, 0.06f), new Vector3(0, 0, -30), c);
                    break;
                case 'A':
                    Art.P(Cube, t, o + new Vector3(-0.2f, 0, 0), new Vector3(th, h * 0.62f, 0.06f), new Vector3(0, 0, -15), c);
                    Art.P(Cube, t, o + new Vector3(0.2f, 0, 0), new Vector3(th, h * 0.62f, 0.06f), new Vector3(0, 0, 15), c);
                    Art.P(Cube, t, o + new Vector3(0, -0.1f, 0), new Vector3(0.45f, th * 0.8f, 0.06f), c);
                    break;
                case 'L':
                    Art.P(Cube, t, o + new Vector3(-0.22f, 0, 0), new Vector3(th, h * 0.6f, 0.06f), c);
                    Art.P(Cube, t, o + new Vector3(0.02f, -h * 0.3f + th / 2, 0), new Vector3(0.6f, th, 0.06f), c);
                    break;
            }
            x += step + 0.55f;
        }
    }

    // the way down to the Mall Basement: a concrete stairwell with railings, hazard edges, a rolled-up grate and a lamp
    public static void BasementStairs(Transform s)
    {
        // the opening: a dark pit with steps going down toward the building (+z)
        Art.P(Cube, s, new Vector3(0, 0.02f, 0), new Vector3(2.4f, 0.04f, 2.4f), new Color(0.03f, 0.03f, 0.035f));
        for (int st = 0; st < 5; st++)
        {
            float k = st / 4f;
            Art.P(Cube, s, new Vector3(0, 0.05f, -0.95f + st * 0.42f), new Vector3(2.0f, 0.04f, 0.36f), Color.Lerp(Art.Hex("#8A8A86"), Art.Hex("#262626"), k));
            Art.P(Cube, s, new Vector3(0, 0.072f, -1.12f + st * 0.42f), new Vector3(2.0f, 0.01f, 0.05f), Color.Lerp(Hazard, Art.Hex("#3A3020"), k)); // nosing
        }
        // low concrete walls round three sides
        Art.P(Cube, s, new Vector3(-1.32f, 0.45f, 0.1f), new Vector3(0.25f, 0.9f, 2.6f), Art.Hex("#9A968E"), true);
        Art.P(Cube, s, new Vector3(1.32f, 0.45f, 0.1f), new Vector3(0.25f, 0.9f, 2.6f), Art.Hex("#9A968E"), true);
        Art.P(Cube, s, new Vector3(0, 1.4f, 1.3f), new Vector3(2.9f, 2.8f, 0.25f), Art.Hex("#9A968E"));
        // hazard stripes along the top of the side walls
        for (int k = 0; k < 6; k++)
            foreach (float sx in new[] { -1.32f, 1.32f })
                Art.P(Cube, s, new Vector3(sx, 0.91f, -1.05f + k * 0.44f), new Vector3(0.27f, 0.03f, 0.22f), k % 2 == 0 ? Hazard : Dark);
        // railings
        foreach (float sx in new[] { -1.32f, 1.32f })
        {
            for (int k = 0; k < 3; k++) Art.P(Cube, s, new Vector3(sx, 1.35f, -1.0f + k * 1.0f), new Vector3(0.05f, 0.9f, 0.05f), Metal);
            Art.P(Cube, s, new Vector3(sx, 1.8f, 0), new Vector3(0.06f, 0.06f, 2.1f), Metal);
            Art.P(Cube, s, new Vector3(sx, 1.4f, 0), new Vector3(0.04f, 0.04f, 2.1f), Metal);
        }
        // the doorway at the back with a grate rolled up into its box
        Art.P(Cube, s, new Vector3(0, 1.1f, 1.16f), new Vector3(1.8f, 2.2f, 0.04f), new Color(0.02f, 0.02f, 0.025f));
        Art.P(Cube, s, new Vector3(0, 2.4f, 1.05f), new Vector3(2.1f, 0.4f, 0.35f), Metal); // the rolled-up grate
        for (int k = 0; k < 3; k++) Art.P(Cube, s, new Vector3(0, 2.28f + k * 0.12f, 0.87f), new Vector3(2.0f, 0.02f, 0.02f), Dark);
        Art.P(Cube, s, new Vector3(0, 2.1f, 0.95f), new Vector3(2.0f, 0.12f, 0.12f), Dark); // the grate's bottom bar
        Art.P(Cube, s, new Vector3(-0.95f, 1.1f, 1.08f), new Vector3(0.1f, 2.2f, 0.12f), Hazard);
        Art.P(Cube, s, new Vector3(0.95f, 1.1f, 1.08f), new Vector3(0.1f, 2.2f, 0.12f), Hazard);
        // signs: green EXIT glow over the door, a "B1" plate, a no-entry sign that someone ignored
        Art.P(Cube, s, new Vector3(0, 2.75f, 1.12f), new Vector3(0.9f, 0.3f, 0.05f), Art.Hex("#2E8B57"), false, 1.2f);
        Art.P(Cube, s, new Vector3(-1.1f, 2.1f, 1.12f), new Vector3(0.45f, 0.45f, 0.04f), Art.Hex("#F2E8D5"));
        Art.P(Cube, s, new Vector3(-1.1f, 2.1f, 1.1f), new Vector3(0.3f, 0.08f, 0.03f), Dark);
        Art.P(Cyl, s, new Vector3(1.75f, 0.6f, -1.1f), new Vector3(0.05f, 0.6f, 0.05f), Metal);
        Art.P(Cyl, s, new Vector3(1.75f, 1.3f, -1.1f), new Vector3(0.45f, 0.03f, 0.45f), new Vector3(80, 0, 15), Art.Hex("#C0392B"));
        // a caged lamp
        Art.P(Cube, s, new Vector3(0.95f, 2.65f, 1.05f), new Vector3(0.22f, 0.22f, 0.2f), Art.Hex("#FFE0A0"), false, 1.6f);
        Art.PointLight(s, new Vector3(0, 2.2f, 0.4f), Art.Hex("#FFE0A0"), 6, 1.3f);
    }
}
