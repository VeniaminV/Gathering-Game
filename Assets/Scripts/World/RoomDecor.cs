using UnityEngine;

// v0.34 playtest ("these look too blank"): dress a square room with things on and along its walls - pipes, cables,
// wall lamps, posters and warning signs, shelves with boxes, barrels and crates in the corners, stains and junk on
// the floor. Everything hugs the walls or sits in the corners, and the middle 3 m of each wall (where the doorways
// are) stays clear. Uses its own random numbers, so the rooms' layout and loot don't change.
public static class RoomDecor
{
    public static int Seed(string s) { int h = 17; foreach (char ch in s) h = h * 31 + ch; return h; }

    public static void Dress(Transform root, Vector3 c, float half, Color wall, int seed, bool vault = false, params Vector3[] keep)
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
                else if (pick < 0.7 && !Near(spot))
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
                if (r.NextDouble() < 0.4) continue;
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
}
