using UnityEngine;

// the Crystal Storm arena (v0.18): a round stone floor ringed with crystal pillars, out in the storm, far from everything.
// it's its own place (an instanced area) so nothing in the story can wander in.
public partial class World
{
    public const float ArenaX = 2800f, ArenaR = 20f;
    public static Vector3 ArenaCenter => new Vector3(ArenaX + 24f, 0, 34f);
    public static readonly Vector3[] ArenaPortals = new Vector3[4];

    void BuildArena()
    {
        var c = ArenaCenter;
        var a = new Area { id = "arena", name = "The Crystal Storm", zone = 0, cave = true, lit = true, x0 = c.x - 24f, x1 = c.x + 24f, z0 = c.z - 24f, z1 = c.z + 24f };
        a.inside = c + new Vector3(0, 0, -6f);
        a.outside = BaseCenter;
        Areas.Add(a);
        var root = Art.Node("Crystal Storm arena", Root, c);
        var dr = new System.Random(4242);
        float RR(float lo, float hi) => lo + (float)dr.NextDouble() * (hi - lo);

        // the void below, the floor, rings
        Art.P(PrimitiveType.Cube, root, new Vector3(0, -2f, 0), new Vector3(160, 1, 160), Art.Hex("#1E1630"));
        Art.P(PrimitiveType.Cube, root, new Vector3(0, -0.52f, 0), new Vector3(ArenaR * 2 + 6, 1, ArenaR * 2 + 6), Art.Hex("#241C34"), true).name = "Arena floor"; // (round cylinders get capsule colliders: walk on a box)
        Art.P(PrimitiveType.Cylinder, root, new Vector3(0, -0.25f, 0), new Vector3(ArenaR * 2 + 2, 0.25f, ArenaR * 2 + 2), Art.Hex("#4A4258"));
        Art.P(PrimitiveType.Cylinder, root, new Vector3(0, 0.005f, 0), new Vector3(ArenaR * 2 - 1, 0.01f, ArenaR * 2 - 1), Art.Hex("#5E5470"));
        Art.P(PrimitiveType.Cylinder, root, new Vector3(0, 0.01f, 0), new Vector3(ArenaR * 1.2f, 0.01f, ArenaR * 1.2f), Art.Hex("#4A4258"));
        Art.P(PrimitiveType.Cylinder, root, new Vector3(0, 0.015f, 0), new Vector3(ArenaR * 1.1f, 0.01f, ArenaR * 1.1f), Art.Hex("#5E5470"));
        // the dais in the middle: a dead crystal stump
        Art.P(PrimitiveType.Cylinder, root, new Vector3(0, 0.15f, 0), new Vector3(3.4f, 0.15f, 3.4f), Art.Hex("#3A3348"));
        for (int i = 0; i < 5; i++)
            Art.P(PrimitiveType.Cube, root, new Vector3(RR(-0.6f, 0.6f), 0.6f, RR(-0.6f, 0.6f)), new Vector3(0.35f, RR(0.6f, 1.3f), 0.35f), new Vector3(RR(-20, 20), RR(0, 90), RR(-20, 20)), Art.Hex("#8C8794"), false, 0);
        Obstacles.Add(Art.Node("dais", root, Vector3.zero), Vector3.zero, 1.5f, 1.5f);

        // the ring of crystal pillars at the edge, and an invisible fence so nobody steps off into the storm
        for (int i = 0; i < 16; i++)
        {
            float ang = i * 22.5f * Mathf.Deg2Rad;
            var p = c + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * (ArenaR + 0.6f);
            var pil = Art.Node("pillar", Root, p);
            Art.P(PrimitiveType.Cube, pil, new Vector3(0, 1.6f, 0), new Vector3(0.9f, 3.2f + (i % 3) * 0.8f, 0.9f), new Vector3(0, i * 20, (i % 2 == 0 ? 6 : -6)), Models.Crystal, true, 1.1f);
            Art.P(PrimitiveType.Cube, pil, new Vector3(0.5f, 0.8f, 0.2f), new Vector3(0.4f, 1.4f, 0.4f), new Vector3(0, 30, -20), Models.Crystal, false, 0.9f);
            if (i % 4 == 0) Art.PointLight(pil, new Vector3(0, 3.5f, 0), Models.Crystal, 14, 1.6f);
            Obstacles.Add(pil, Vector3.zero, 0.5f, 0.5f);
        }
        for (int i = 0; i < 24; i++)
        {
            float ang = (i + 0.5f) * 15f * Mathf.Deg2Rad;
            var w = new GameObject("InvisibleWall");
            w.transform.SetParent(root);
            w.transform.position = c + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * (ArenaR + 1.2f) + Vector3.up * 2f;
            w.transform.localEulerAngles = new Vector3(0, i * 15f + 7.5f, 0);
            w.AddComponent<BoxCollider>().size = new Vector3(6f, 4f, 1f);
        }

        // four spawn rifts, where the storm drops things in
        for (int i = 0; i < 4; i++)
        {
            float ang = (45f + i * 90f) * Mathf.Deg2Rad;
            var p = c + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * (ArenaR - 4f);
            ArenaPortals[i] = p;
            var rift = Art.Node("rift", Root, p);
            Art.P(PrimitiveType.Cylinder, rift, new Vector3(0, 0.02f, 0), new Vector3(2.6f, 0.02f, 2.6f), Art.Hex("#2A1640"));
            Art.P(PrimitiveType.Cylinder, rift, new Vector3(0, 0.03f, 0), new Vector3(1.8f, 0.02f, 1.8f), Art.Hex("#C77DFF"), false, 1.8f);
            Art.PointLight(rift, new Vector3(0, 1.2f, 0), Art.Hex("#C77DFF"), 6, 1.4f);
            NewArt.Apply(rift, "StormRift", NewArt.Fit.Longest);
        }

        // floating rocks and crystals out in the storm
        for (int i = 0; i < 26; i++)
        {
            float ang = RR(0, Mathf.PI * 2), r = RR(ArenaR + 6, ArenaR + 34);
            var p = c + new Vector3(Mathf.Sin(ang) * r, RR(-1.5f, 4f), Mathf.Cos(ang) * r);
            Art.P(PrimitiveType.Sphere, Root, p, new Vector3(RR(1.5f, 4), RR(1, 2.5f), RR(1.5f, 4)), Art.Hex("#3A3348"));
            if (i % 3 == 0) Art.P(PrimitiveType.Cube, Root, p + Vector3.up * 1.2f, new Vector3(0.5f, RR(1.2f, 2.4f), 0.5f), new Vector3(RR(-25, 25), RR(0, 90), RR(-25, 25)), Models.Crystal, false, 1.3f);
        }
        spots["arena"] = c;
    }
}
