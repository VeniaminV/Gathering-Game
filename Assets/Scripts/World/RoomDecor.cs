using UnityEngine;

// v0.34 playtest ("these look too blank"): dress a square room with things on and along its walls - pipes, cables,
// wall lamps, posters and warning signs, shelves with boxes, barrels and crates in the corners, stains and junk on
// the floor. Everything hugs the walls or sits in the corners, and the middle 3 m of each wall (where the doorways
// are) stays clear. Uses its own random numbers, so the rooms' layout and loot don't change.
public static class RoomDecor
{
    public static int Seed(string s) { int h = 17; foreach (char ch in s) h = h * 31 + ch; return h; }

    public static void Dress(Transform root, Vector3 c, float half, Color wall, int seed, bool vault = false, params Vector3[] keep) => Dress(root, c, half, wall, seed, vault, false, keep);

    public static void Dress(Transform root, Vector3 c, float half, Color wall, int seed, bool vault, bool furnished, params Vector3[] keep)
    {
        // nothing solid goes near stairs, exits or crates (a barrel on the "Climb back up" stairs trapped a player)
        bool Near(Vector3 q) { if (keep != null) foreach (var k in keep) if (new Vector2(q.x - k.x, q.z - k.z).magnitude < 2.4f) return true; return false; }
        var r = new System.Random(seed);
        float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        Color metal = Art.Hex("#6E7681"), rust = Models.Rust, wood = Art.Hex("#7A5A3A"), dark = Art.Hex("#2E3036");
        float w = half - 0.32f; // the wall's inside face
        // the four walls: an outward direction and the direction along the wall
        var outs = new[] { Vector3.forward, Vector3.back, Vector3.right, -Vector3.right };
        for (int k = 0; k < 4; k++)
        {
            Vector3 o = outs[k], along = new Vector3(o.z, 0, -o.x);
            float rot = k == 0 ? 0 : k == 1 ? 180 : k == 2 ? 90 : -90;
            Vector3 face = c + o * w;
            // a pipe running along the top of the wall, with brackets
            if (r.NextDouble() < 0.7)
            {
                float h = R(2.0f, 2.4f);
                Art.P(PrimitiveType.Cylinder, root, face - o * 0.12f + Vector3.up * h, new Vector3(0.12f, half * 0.9f, 0.12f), new Vector3(k < 2 ? 0 : 90, 0, k < 2 ? 90 : 0), r.NextDouble() < 0.5 ? rust : metal);
                for (int b = -1; b <= 1; b++) Art.P(PrimitiveType.Cube, root, face - o * 0.06f + along * (b * half * 0.6f) + Vector3.up * h, new Vector3(0.08f, 0.2f, 0.08f), dark);
            }
            // cables hanging in a dip
            if (r.NextDouble() < 0.4)
                for (int s = 0; s < 6; s++)
                {
                    float t = (s + 0.5f) / 6f, sag = Mathf.Sin(t * Mathf.PI) * 0.35f;
                    Art.P(PrimitiveType.Cube, root, face - o * 0.05f + along * ((t - 0.5f) * half * 1.2f) + Vector3.up * (1.8f - sag), new Vector3(0.04f, 0.04f, half * 0.22f), new Vector3(0, rot + 90, 0), dark);
                }
            // two spots per wall, left and right of the doorway
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 spot = face + along * (sd * R(2.2f, half - 1.4f));
                double pick = r.NextDouble();
                if (pick < 0.22)
                {
                    // a wall lamp
                    Art.P(PrimitiveType.Cube, root, spot - o * 0.1f + Vector3.up * 1.9f, new Vector3(0.3f, 0.18f, 0.18f), new Vector3(0, rot, 0), new Color(1f, 0.85f, 0.55f), false, 1.5f);
                    Art.P(PrimitiveType.Cube, root, spot - o * 0.04f + Vector3.up * 2.05f, new Vector3(0.36f, 0.06f, 0.22f), new Vector3(0, rot, 0), dark);
                }
                else if (pick < 0.42)
                {
                    // a poster or a warning sign
                    bool warn = r.NextDouble() < 0.5;
                    Art.P(PrimitiveType.Cube, root, spot - o * 0.02f + Vector3.up * R(1.3f, 1.7f), new Vector3(warn ? 0.6f : 0.7f, warn ? 0.6f : 0.95f, 0.02f), new Vector3(0, rot, warn ? 45 : R(-6, 6)),
                        warn ? Art.Hex("#E0B040") : Color.Lerp(Art.Hex("#C9B89E"), Art.Hex("#7FA0C0"), (float)r.NextDouble()));
                }
                else if (pick < 0.7 && !Near(spot) && !furnished)
                {
                    // a shelf against the wall with boxes and cans on it
                    var sh = Art.Node("shelf", root, spot - o * 0.25f);
                    sh.localEulerAngles = new Vector3(0, rot, 0);
                    Art.P(PrimitiveType.Cube, sh, new Vector3(0, 0.75f, 0), new Vector3(1.5f, 1.5f, 0.42f), metal * 0.8f, true);
                    for (int lv = 0; lv < 3; lv++)
                    {
                        Art.P(PrimitiveType.Cube, sh, new Vector3(0, 0.1f + lv * 0.55f, -0.02f), new Vector3(1.52f, 0.05f, 0.46f), metal);
                        for (int it = 0; it < 3; it++)
                            if (r.NextDouble() < 0.7) Art.P(PrimitiveType.Cube, sh, new Vector3(-0.5f + it * 0.5f + R(-0.08f, 0.08f), 0.28f + lv * 0.55f, -0.05f), new Vector3(R(0.22f, 0.36f), R(0.2f, 0.34f), 0.28f),
                                r.NextDouble() < 0.5 ? Art.Hex("#A0703F") : Color.Lerp(Art.Hex("#8C99A6"), Art.Hex("#B05A3A"), (float)r.NextDouble()));
                    }
                }
                else if (vault && pick < 0.9 && !Near(spot))
                {
                    // vaults: a locker against the wall
                    var lk = Art.Node("locker", root, spot - o * 0.3f);
                    lk.localEulerAngles = new Vector3(0, rot + 180, 0);
                    var olds = NewArt.Shown(lk);
                    Art.P(PrimitiveType.Cube, lk, new Vector3(0, 0.95f, 0), new Vector3(0.7f, 1.9f, 0.5f), Art.Hex("#5A6E86"), true);
                    var lm = NewArt.Apply(lk, "Locker", NewArt.Fit.Stretch);
                    if (lm == null) Art.P(PrimitiveType.Cube, lk, new Vector3(0, 1.3f, 0.26f), new Vector3(0.5f, 0.06f, 0.02f), dark);
                }
                else
                {
                    // cracks and grime streaks on the wall
                    for (int cr = 0; cr < 3; cr++)
                        Art.P(PrimitiveType.Cube, root, spot - o * 0.01f + along * R(-0.4f, 0.4f) + Vector3.up * R(0.6f, 2.2f), new Vector3(R(0.3f, 0.7f), 0.03f, 0.02f), new Vector3(0, rot, R(-60, 60)), wall * 0.55f);
                }
            }
        }
        // the corners: barrels or a stack of crates
        for (int cx = -1; cx <= 1; cx += 2)
            for (int cz = -1; cz <= 1; cz += 2)
            {
                if (r.NextDouble() < 0.4 || furnished) continue;
                Vector3 corner = c + new Vector3(cx * (w - 0.55f), 0, cz * (w - 0.55f));
                if (Near(corner)) continue;
                if (r.NextDouble() < 0.5)
                {
                    Art.P(PrimitiveType.Cylinder, root, corner + Vector3.up * 0.45f, new Vector3(0.6f, 0.45f, 0.6f), r.NextDouble() < 0.5 ? Art.Hex("#3E6A8A") : Art.Hex("#8A3E32"), true);
                    Art.P(PrimitiveType.Cylinder, root, corner + new Vector3(-cx * 0.62f, 0.4f, 0), new Vector3(0.55f, 0.4f, 0.55f), rust, true);
                }
                else
                {
                    Art.P(PrimitiveType.Cube, root, corner + Vector3.up * 0.35f, new Vector3(0.75f, 0.7f, 0.75f), new Vector3(0, R(-10, 10), 0), wood, true);
                    Art.P(PrimitiveType.Cube, root, corner + Vector3.up * 0.95f, new Vector3(0.55f, 0.5f, 0.55f), new Vector3(0, R(10, 30), 0), wood * 1.1f);
                }
            }
        // on the floor: stains, a few loose planks and papers (flat, nothing to trip on)
        for (int f = 0; f < 4; f++)
        {
            var at = c + new Vector3(R(-half + 1.5f, half - 1.5f), 0, R(-half + 1.5f, half - 1.5f));
            double pick = r.NextDouble();
            if (pick < 0.45) Art.P(PrimitiveType.Cylinder, root, at + Vector3.up * 0.02f, new Vector3(R(0.8f, 1.8f), 0.005f, R(0.6f, 1.4f)), new Color(0, 0, 0, 1) * 0.15f + wall * 0.25f);
            else if (pick < 0.75) Art.P(PrimitiveType.Cube, root, at + Vector3.up * 0.03f, new Vector3(R(0.8f, 1.4f), 0.04f, 0.16f), new Vector3(0, R(0, 180), 0), wood * 0.9f);
            else for (int pp = 0; pp < 3; pp++) Art.P(PrimitiveType.Cube, root, at + new Vector3(R(-0.4f, 0.4f), 0.025f, R(-0.4f, 0.4f)), new Vector3(0.22f, 0.005f, 0.3f), new Vector3(0, R(0, 180), 0), new Color(0.9f, 0.87f, 0.78f));
        }
    }

    // v0.45 playtest ("add more stuff to the bunkers"): each room of a bunker level is something - barracks, a store room,
    // a mess hall, an office, a generator room, an infirmary, an armory or a workshop - and gets that furniture along its
    // walls: two places on each wall either side of the doorway (the middle 3 m stays clear), nothing within 2.4 m of the
    // stairs, the exit or the hoard, and nothing in the middle of the room (where crates and enemies go).
    public static readonly string[] Themes = { "barracks", "store room", "mess hall", "office", "generator room", "infirmary", "armory", "workshop" };
    public static int Furnish(Transform root, Vector3 c, float half, int seed, params Vector3[] keep)
    {
        var r = new System.Random(seed ^ 0x2B1D);
        int theme = r.Next(Themes.Length);
        bool Near(Vector3 q) { if (keep != null) foreach (var k in keep) if (new Vector2(q.x - k.x, q.z - k.z).magnitude < 2.4f) return true; return false; }
        float R(float a, float b) => a + (float)r.NextDouble() * (b - a);
        float w = half - 0.32f;
        var outs = new[] { Vector3.forward, Vector3.back, Vector3.right, -Vector3.right };
        float[] rots = { 0, 180, 90, -90 };
        Color olive = Art.Hex("#55603E"), steel = Art.Hex("#6E7681"), white = Art.Hex("#E8E6E0"), dark = Art.Hex("#2E3036");
        int slot = 0;
        for (int k = 0; k < 4; k++)
            for (int sd = -1; sd <= 1; sd += 2, slot++)
            {
                Vector3 o = outs[k], along = new Vector3(o.z, 0, -o.x);
                Vector3 wallP = c + o * w + along * (sd * 3.3f);
                if (Near(wallP - o * 0.7f)) continue;
                float face = rots[k] + 180;                       // local +z (a model's front) toward the middle of the room
                Transform At(float inset, float yaw) { var t = Art.Node(Themes[theme], root, wallP - o * inset); t.localEulerAngles = new Vector3(0, yaw, 0); return t; }
                int v = (slot + r.Next(2)) % 4;
                switch (theme)
                {
                    case 0: // barracks: bunks along the wall, lockers, a footlocker
                        if (v < 2) Houses.BunkBed(At(0.7f, rots[k] + 90), Art.Hex("#5A6B4A"), Art.Hex("#4A5A6B"));
                        else if (v == 2) { var t = At(0.3f, face); Houses.Locker(Art.Node("l1", t, new Vector3(-0.35f, 0, 0)), olive); Houses.Locker(Art.Node("l2", t, new Vector3(0.35f, 0, 0)), olive); }
                        else Houses.Toolbox(At(0.3f, face), olive, 1f);
                        break;
                    case 1: // store room: shelving, stacked crates, drums
                        if (v < 2) Houses.StoreShelf(At(0.35f, face), 2f, slot * 7, false);
                        else if (v == 2) { var t = At(0.5f, face); for (int i = 0; i < 3; i++) Models.Crate(Art.Node("crate", t, new Vector3(-0.45f + (i % 2) * 0.9f, i == 2 ? 0.8f : 0f, 0)), Art.Hex("#7A5E40"), true); }
                        else { var t = At(0.45f, face); Models.Barrel(t, new Vector3(-0.45f, 0, 0), Art.Hex("#3E6A8A")); Models.Barrel(t, new Vector3(0.45f, 0, 0), Art.Hex("#8A3E32")); }
                        break;
                    case 2: // mess hall: tables with chairs, a stove and a fridge
                        if (v < 2) Houses.Table(At(0.9f, rots[k] + 90), r.NextDouble() < 0.3, 1.1f);
                        else if (v == 2) Houses.Stove(At(0.4f, face));
                        else Houses.Fridge(At(0.4f, face));
                        break;
                    case 3: // office: desks with computers and a chair, a bookshelf, a filing cabinet, a board of notes
                        if (v < 2) { var t = At(0.5f, face); Houses.Desk(t, true); Art.Solid(t, new Vector3(0, 0.4f, 0), new Vector3(1.3f, 0.8f, 0.65f)); Houses.Chair(Art.Node("chair", t, new Vector3(0, 0, 0.65f)), r.NextDouble() < 0.25, 180); }
                        else if (v == 2) Houses.Bookshelf(At(0.3f, face), slot);
                        else
                        {
                            Houses.Locker(At(0.3f, face), steel);
                            var b = At(0.04f, face); Art.P(PrimitiveType.Cube, b, new Vector3(0.9f, 1.5f, 0), new Vector3(1.1f, 0.8f, 0.03f), Art.Hex("#9A7A55"));
                            for (int i = 0; i < 4; i++) Art.P(PrimitiveType.Cube, b, new Vector3(0.6f + (i % 2) * 0.5f, 1.35f + (i / 2) * 0.3f, 0.02f), new Vector3(0.22f, 0.2f, 0.01f), white);
                        }
                        break;
                    case 4: // generator room: generators, fuel drums, a control panel
                        if (v < 2) Models.Generator(root, wallP - o * 0.65f, rots[k] + 90);
                        else if (v == 2) { var t = At(0.45f, face); Models.Barrel(t, new Vector3(-0.45f, 0, 0), Art.Hex("#B5342B")); Models.Barrel(t, new Vector3(0.45f, 0, 0), Art.Hex("#B5342B")); }
                        else
                        {
                            var t = At(0.3f, face);
                            Art.P(PrimitiveType.Cube, t, new Vector3(0, 0.7f, 0), new Vector3(1.4f, 1.4f, 0.5f), steel, true);
                            for (int i = 0; i < 6; i++) Art.P(PrimitiveType.Cube, t, new Vector3(-0.45f + (i % 3) * 0.45f, 0.95f + (i / 3) * 0.25f, 0.26f), new Vector3(0.14f, 0.1f, 0.02f), i % 2 == 0 ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.6f, 0.2f), false, 1.4f);
                        }
                        break;
                    case 5: // infirmary: beds, a medicine shelf, a medicine fridge, a screen
                        if (v < 2) Houses.Bed(At(0.6f, rots[k] + 90), white, 1f);
                        else if (v == 2) Houses.StoreShelf(At(0.35f, face), 2f, slot * 5, true);
                        else
                        {
                            Houses.Fridge(At(0.4f, face));
                            var s2 = At(1.2f, face);
                            Art.P(PrimitiveType.Cube, s2, new Vector3(0.9f, 0.9f, 0), new Vector3(0.05f, 1.8f, 0.05f), steel);
                            Art.P(PrimitiveType.Cube, s2, new Vector3(0.9f, 1.05f, 0.4f), new Vector3(0.02f, 1.3f, 0.8f), Art.Hex("#BFD6D0"));
                        }
                        break;
                    case 6: // armory: a gun rack, ammo crates, lockers
                        if (v < 2)
                        {
                            var t = At(0.15f, face);
                            Art.P(PrimitiveType.Cube, t, new Vector3(0, 1.1f, 0), new Vector3(1.8f, 1.3f, 0.08f), Art.Hex("#6A4A2E"), true);
                            for (int i = 0; i < 5; i++) { Art.P(PrimitiveType.Cube, t, new Vector3(-0.7f + i * 0.35f, 1.1f, 0.08f), new Vector3(0.07f, 1f, 0.05f), dark); Art.P(PrimitiveType.Cube, t, new Vector3(-0.7f + i * 0.35f, 0.72f, 0.1f), new Vector3(0.1f, 0.2f, 0.08f), Art.Hex("#5A3E26")); }
                        }
                        else if (v == 2) { var t = At(0.4f, face); for (int i = 0; i < 4; i++) Art.P(PrimitiveType.Cube, t, new Vector3(-0.45f + (i % 2) * 0.9f, 0.18f + (i / 2) * 0.36f, 0), new Vector3(0.8f, 0.34f, 0.45f), olive, i < 2); }
                        else { var t = At(0.3f, face); Houses.Locker(Art.Node("l1", t, new Vector3(-0.35f, 0, 0)), steel); Houses.Locker(Art.Node("l2", t, new Vector3(0.35f, 0, 0)), steel); }
                        break;
                    default: // workshop: a workbench with a vice, toolboxes, a parts shelf, a stack of tyres
                        if (v == 0) { var t = At(0.45f, face); Houses.Desk(t, false); Art.Solid(t, new Vector3(0, 0.4f, 0), new Vector3(1.3f, 0.8f, 0.65f)); Art.P(PrimitiveType.Cube, t, new Vector3(0.45f, 0.86f, 0), new Vector3(0.2f, 0.16f, 0.25f), Art.Hex("#4A5560")); }
                        else if (v == 1) Houses.Toolbox(At(0.3f, face), Art.Hex("#B5342B"), 0.8f);
                        else if (v == 2) Houses.StoreShelf(At(0.35f, face), 2f, slot * 3, false);
                        else { var t = At(0.6f, face); for (int i = 0; i < 3; i++) Art.P(PrimitiveType.Cylinder, t, new Vector3(0, 0.12f + i * 0.24f, 0), new Vector3(0.75f, 0.11f, 0.75f), Art.Hex("#2A2A2A"), i == 0); }
                        break;
                }
            }
        return theme;
    }
}
