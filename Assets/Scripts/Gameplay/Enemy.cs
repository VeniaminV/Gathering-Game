using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();
    public static Enemy ActiveBoss;
    // are you actually in a boss fight? (a boss you ran from, or that knocked you out, stays alive at its gate -
    // that shouldn't lock map travel or the Crystal Storm everywhere else, v0.24)
    public static bool BossFightNear(Vector3 p, float r = 30f) => ActiveBoss != null && !ActiveBoss.dying && (ActiveBoss.transform.position - p).magnitude < r;

    public EnemyKind kind;
    public float hp, maxHp, dmg, speed, aggro, meleeRes = 1f, radius = 0.6f;
    public float burnT, poisonT; float dotAcc, dotFx; // fire / poison arrows
    float stuckT, sideSign = 1f;
    public int zone;
    public bool nightOnly, raid, boss;
    public bool hunt; // Crystal Storm arena: always comes for you, from anywhere
    public static bool NoScale; // the arena sets its own numbers; New Game+ / difficulty don't touch them
    public string bossFlag;

    Models.Rig rig;
    Vector3 home, wanderTarget, knock, dashDir;
    // v0.31: den guards stay round their den (home) and only go for you when you come close to it
    public float guardR;
    public Den den;
    public Vector3 Home => home;
    public void Guard(Den d, Vector3 center, float r) { den = d; home = center; wanderTarget = center; guardR = r; }
    float attackCd, windup, wanderT, punch, animT, specialCd = 3f, dashT, pendingT, deathT;
    public float scale = 1f;
    int pending, specialCount; // 0 none, 1 slam, 2 dash
    bool angry, dying;
    public bool Dying => dying;
    public bool Hostile => angry || raid || hunt || boss; // already coming for you (Scout only joins fights, he doesn't start them)
    Telegraph tele;
    Puppet pup; // v0.31: the model acts out wind-ups, hits and flinches
    float drawT, volleyT; Vector3 moveVel, volleyTo; int volleyN; float volleySpread, volleySpd, volleyD; bool roared;
    Raids.Target raidTarget;
    // v0.44 playtest ("they disappeared when they hit the campfire"): a thief used to walk to the camp centre (the campfire), take
    // the loot and vanish on the spot. Now it goes to the stash, grabs a sack and runs for it - kill it to get the loot back.
    int lootRes = -1, lootAmt; Vector3 fleeTo; Transform sack;
    // v0.44 playtest ("the boss doesn't follow me out of the biome - an easy way to kill it"): once after you, enemies follow you
    // over zone and area lines; get far enough away for a few seconds (or drag them too far from home) and they give up,
    // walk home and heal on the way
    bool pursuing, returning; float farT;
    readonly List<Vector3> navPath = new List<Vector3>(); float navAt = -99f; Vector3 navGoal; // v0.45: raiders' way round camp (CampNav)
    public bool Pursuing => pursuing;
    public bool GivingUp => returning;
    public const float GiveUpAfter = 3f;
    public float LoseRange => Mathf.Max(aggro * 2f, boss ? 26f : 18f);
    public float Leash => boss ? 80f : 65f;
    public bool CarryingLoot => lootRes >= 0;
    float retargetT, fuse, rageT;

    GameManager G => GameManager.I;
    public bool IsMutant => kind == EnemyKind.Mutant || kind == EnemyKind.SeaMutant || kind == EnemyKind.MutantBoar || kind == EnemyKind.Crawler || kind == EnemyKind.CrystalBrute || kind == EnemyKind.Heart;
    float Reach => 1.3f + radius;
    bool FourLegs => kind == EnemyKind.Wolf || kind == EnemyKind.FrostWolf || kind == EnemyKind.AlphaWolf || kind == EnemyKind.Boar || kind == EnemyKind.MutantBoar
        || kind == EnemyKind.FrostStalker || kind == EnemyKind.Crawler || kind == EnemyKind.Bomber || kind == EnemyKind.Crab || kind == EnemyKind.TideWarden;
    Puppet.Move MeleeMove => FourLegs || kind == EnemyKind.CaveBat ? Puppet.Move.Bite : kind == EnemyKind.RaiderBrute || kind == EnemyKind.CrystalBrute ? Puppet.Move.Slam : Puppet.Move.Swing;
    float MovePower => boss ? 1.3f : kind == EnemyKind.RaiderBrute ? 1.15f : kind == EnemyKind.Crawler || kind == EnemyKind.CaveBat ? 0.8f : 1f;
    Color HitColor => IsMutant ? Models.Crystal : kind == EnemyKind.FrostWolf || kind == EnemyKind.FrostStalker ? Models.Ice : new Color(1f, 0.85f, 0.7f);

    // the blow lands: a slash where it swings, and the player knows where it came from
    void ShowBlow(Vector3 dir)
    {
        float h = pup != null ? pup.WorldSize : 1.2f * scale;
        dir.y = 0;
        if (dir.sqrMagnitude < 1e-4f) dir = rig.root.forward;
        dir = dir.normalized;
        var m = MeleeMove;
        Slash.Spawn(transform.position + Vector3.up * h * (m == Puppet.Move.Bite ? 0.45f : 0.6f) + dir * (radius + 0.35f), dir, 0.55f + radius * 0.5f, HitColor, m != Puppet.Move.Bite);
        if (m == Puppet.Move.Slam) Shockwave.Spawn(transform.position + dir * (radius + 0.3f), 1.6f + radius, new Color(0.62f, 0.55f, 0.45f));
    }

    public static Enemy NearestTo(Vector3 p, float maxDist)
    {
        Enemy best = null;
        float bd = maxDist;
        foreach (var e in All)
        {
            float d = Vector3.Distance(e.transform.position, p);
            if (d < bd) { bd = d; best = e; }
        }
        return best;
    }

    // which 3D model each enemy uses (v0.25); the Heart and the mutant boar keep their blocks for now
    public static string ModelKey(EnemyKind k) => k switch
    {
        EnemyKind.RaiderBoss => "Brick", EnemyKind.Bomber => "RaiderBomber", EnemyKind.Heart => null, EnemyKind.MutantBoar => null,
        _ => k.ToString(),
    };

    public static Enemy Spawn(EnemyKind k, Vector3 pos, int zone, bool nightOnly)
    {
        var go = new GameObject(k.ToString());
        go.transform.SetParent(GameManager.I.world.Root);
        go.transform.position = pos;
        var e = go.AddComponent<Enemy>();
        e.kind = k; e.zone = zone; e.nightOnly = nightOnly; e.home = pos; e.wanderTarget = pos;
        e.boss = Data.Enemy(k).boss;
        e.sideSign = Random.value < 0.5f ? -1f : 1f;
        var t = go.transform;
        switch (k)
        {
            case EnemyKind.Wolf:
                e.Stats(30, 7, 4.2f, 8, 1f); e.rig = Models.Animal(t, Art.Hex("#8A8F96"), Art.Hex("#5A5F66"), false, 0); break;
            case EnemyKind.Boar:
                e.Stats(45, 10, 3.6f, 6, 1f); e.rig = Models.Animal(t, Art.Hex("#7A5236"), Art.Hex("#4E3322"), true, 0); break;
            case EnemyKind.MutantBoar:
                e.Stats(70, 14, 4f, 9, 0.7f); e.rig = Models.Animal(t, Art.Hex("#6A4A6E"), Art.Hex("#3E2A44"), true, 1.2f); break;
            case EnemyKind.FrostWolf:
                e.Stats(45, 10, 4.6f, 9, 1f); e.rig = Models.Animal(t, Art.Hex("#E8EEF3"), Art.Hex("#9FB6C8"), false, 0); break;
            case EnemyKind.Raider:
                e.Stats(50, 10, 3.4f, 10, 1f);
                e.rig = Models.Character(t, Models.Skins[1], Art.Hex("#3A3A3A"), Art.Hex("#2A2A2A"), Art.Hex("#B03030")); break;
            case EnemyKind.Crawler:
                e.Stats(18, 6, 5.2f, 11, 0.5f); e.rig = Crawler(t); e.radius = 0.45f; break;
            case EnemyKind.CaveBat:
                e.Stats(16, 5, 4.4f, 9, 1f); e.rig = Bat(t); e.radius = 0.45f; break;
            case EnemyKind.Crab:
                e.Stats(26, 7, 3.4f, 7, 0.8f); e.rig = Crab(t, Art.Hex("#E0663A"), false); e.radius = 0.55f; break;
            case EnemyKind.SeaMutant:
                e.Stats(55, 12, 3.3f, 10, 0.55f);
                e.rig = Models.Character(t, Art.Hex("#7FB8A8"), Art.Hex("#2E4A50"), Art.Hex("#1E3036"), Art.Hex("#3E6A5A"), 1.05f, 1.6f); break;
            case EnemyKind.TideWarden:
                e.Stats(950, 26, 3.6f, 22, 0.7f); e.rig = Crab(t, Art.Hex("#D8604A"), true);
                e.scale = 2.5f; e.radius = 1.6f; break;
            case EnemyKind.DrownedSentinel:
                e.Stats(460, 20, 3.4f, 16, 0.8f);
                e.rig = Models.Character(t, Art.Hex("#8C99A6"), Art.Hex("#A0522D"), Art.Hex("#5A4636"), Art.Hex("#8C99A6"), 1f, 2f);
                Art.P(PrimitiveType.Sphere, e.rig.root, new Vector3(0, 1.3f, 0), Vector3.one * 0.98f, Art.Hex("#B07A45")); // diving helmet
                Art.P(PrimitiveType.Cylinder, e.rig.root, new Vector3(0, 1.32f, 0.42f), new Vector3(0.5f, 0.04f, 0.5f), new Vector3(90, 0, 0), Art.Hex("#6FE3D0"), false, 1.2f);
                e.scale = 1.7f; e.radius = 1f; break;
            case EnemyKind.AlphaWolf:
                e.Stats(350, 15, 4.6f, 18, 1f); e.rig = Models.Animal(t, Art.Hex("#4A4E55"), Art.Hex("#2A2D33"), false, 0);
                e.scale = 1.8f; e.radius = 1.1f; break;
            case EnemyKind.RaiderBoss:
                e.Stats(520, 19, 3.2f, 16, 1f);
                e.rig = Models.Character(t, Models.Skins[2], Art.Hex("#2E2E2E"), Art.Hex("#1E1E1E"), Art.Hex("#C03030"));
                Models.Held(e.rig.hand, Item.Bat, false, false, 0).transform.localScale = Vector3.one * 1.6f;
                e.scale = 1.6f; e.radius = 1f; break;
            case EnemyKind.CrystalBrute:
                e.Stats(700, 22, 2.8f, 20, 0.5f);
                e.rig = Models.Character(t, Art.Hex("#9C8FB5"), Art.Hex("#4A3F5C"), Art.Hex("#2E2638"), Art.Hex("#6B3FA0"), 1f, 1.5f);
                for (int i = 0; i < 6; i++)
                    Art.P(PrimitiveType.Cube, e.rig.root, new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.6f, 1.5f), Random.Range(-0.35f, 0.1f)),
                        new Vector3(0.15f, Random.Range(0.3f, 0.6f), 0.15f), new Vector3(Random.Range(-30, 30), Random.Range(0, 90), Random.Range(-30, 30)), Models.Crystal, false, 1f);
                e.scale = 2.1f; e.radius = 1.3f; break;
            case EnemyKind.FrostStalker:
                e.Stats(760, 24, 4.3f, 20, 0.7f); e.rig = Models.Animal(t, Art.Hex("#DDE8F0"), Art.Hex("#7FA6C2"), true, 1f);
                e.scale = 2.1f; e.radius = 1.4f; break;
            case EnemyKind.Heart:
                e.Stats(1200, 0, 0, 40, 0.6f); e.rig = HeartModel(t); e.radius = 2.3f; break;
            case EnemyKind.RaiderBrute:
                e.Stats(220, 22, 2.7f, 9, 1f);
                e.rig = Models.Character(t, Models.Skins[3], Art.Hex("#4A3B2A"), Art.Hex("#2A2A2A"), Art.Hex("#1A1A1A"));
                Sledgehammer(e.rig.hand);
                Art.P(PrimitiveType.Cube, e.rig.root, new Vector3(0, 1.32f, -0.05f), new Vector3(0.5f, 0.12f, 0.38f), Art.Hex("#8A939C")); // shoulder plate
                e.scale = 1.4f; e.radius = 0.85f; break;
            case EnemyKind.Bomber:
                e.Stats(32, 0, 4.4f, 14, 0.6f); e.rig = Crawler(t);
                Art.P(PrimitiveType.Sphere, e.rig.root, new Vector3(0, 0.78f, -0.1f), Vector3.one * 0.55f, Art.Hex("#FF7A3C"), false, 2.2f);
                Art.P(PrimitiveType.Sphere, e.rig.root, new Vector3(0, 0.78f, -0.1f), Vector3.one * 0.3f, Art.Hex("#FFE08A"), false, 3f);
                e.scale = 1.3f; e.radius = 0.55f; break;
            case EnemyKind.RaiderArcher:
                e.Stats(40, 9, 3.3f, 16, 1f);
                e.rig = Models.Character(t, Models.Skins[0], Art.Hex("#5A6B3A"), Art.Hex("#3A3226"), Art.Hex("#B03030"));
                Models.BowModel(Art.Node("Held", e.rig.hand, Vector3.zero), 0);
                break;
            default:
                e.Stats(70, 13, 3f, 11, 0.4f);
                e.rig = Models.Character(t, Art.Hex("#9C8FB5"), Art.Hex("#4A3F5C"), Art.Hex("#2E2638"), Art.Hex("#6B3FA0"), 1f, 1.5f);
                Art.P(PrimitiveType.Cube, e.rig.root, new Vector3(0.25f, 1.1f, -0.1f), new Vector3(0.15f, 0.4f, 0.15f), new Vector3(20, 30, 10), Models.Crystal, false, 1f);
                Art.P(PrimitiveType.Cube, e.rig.root, new Vector3(-0.3f, 0.8f, 0.05f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(-20, 10, -30), Models.Crystal, false, 1f);
                e.scale = 1.15f; e.radius = 0.7f; break;
        }
        if (e.boss)
        {
            ActiveBoss = e;
            e.angry = true;
            Fx.Burst(pos + Vector3.up, Models.Crystal, 24, 6f);
        }
        e.rig.root.localScale = Vector3.one * e.scale;
        NewArt.Apply(e.rig.root, ModelKey(k), follow: e.rig.body);
        e.pup = Puppet.Of(e.rig);
        if (e.pup != null) { e.pup.quad = e.FourLegs; e.pup.fly = k == EnemyKind.CaveBat; }
        if (!NoScale)
        {
            // New Game+ loops and the difficulty setting
            e.hp = e.maxHp = e.maxHp * GameManager.I.EnemyHpMult;
            e.dmg *= GameManager.I.EnemyDmgMult;
        }
        return e;
    }

    static void Sledgehammer(Transform hand)
    {
        var h = Art.Node("Held", hand, Vector3.zero);
        Art.P(PrimitiveType.Cylinder, h, new Vector3(0, 0, 0.4f), new Vector3(0.06f, 0.45f, 0.06f), new Vector3(90, 0, 0), Models.DarkWood);
        Art.P(PrimitiveType.Cube, h, new Vector3(0, 0, 0.85f), new Vector3(0.22f, 0.22f, 0.34f), new Vector3(0, 90, 0), Art.Hex("#5A5F66"));
    }

    // a small dark bat that flutters about a metre off the ground. the "legs" are its wings
    static Models.Rig Bat(Transform t)
    {
        var rig = new Models.Rig();
        rig.root = Art.Node("Model", t, Vector3.zero);
        rig.body = Art.P(PrimitiveType.Sphere, rig.root, new Vector3(0, 1.1f, 0), new Vector3(0.35f, 0.32f, 0.42f), Art.Hex("#3A3038")).transform;
        Art.P(PrimitiveType.Sphere, rig.root, new Vector3(0, 1.18f, 0.2f), Vector3.one * 0.22f, Art.Hex("#4A3E48"));
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(PrimitiveType.Cube, rig.root, new Vector3(s * 0.07f, 1.32f, 0.22f), new Vector3(0.05f, 0.1f, 0.05f), Art.Hex("#4A3E48")); // ears
            Art.P(PrimitiveType.Sphere, rig.root, new Vector3(s * 0.05f, 1.2f, 0.3f), Vector3.one * 0.04f, new Color(1f, 0.85f, 0.4f), false, 2f); // eyes
        }
        rig.legL = Art.Node("WingL", rig.root, new Vector3(-0.12f, 1.12f, 0));
        rig.legR = Art.Node("WingR", rig.root, new Vector3(0.12f, 1.12f, 0));
        Art.P(PrimitiveType.Cube, rig.legL, new Vector3(-0.3f, 0, 0), new Vector3(0.6f, 0.03f, 0.36f), Art.Hex("#2A2228"));
        Art.P(PrimitiveType.Cube, rig.legR, new Vector3(0.3f, 0, 0), new Vector3(0.6f, 0.03f, 0.36f), Art.Hex("#2A2228"));
        return rig;
    }

    // burning: 4 dmg/s, poisoned: 2 dmg/s (and slowed, see Update)
    void TickDot(float dt)
    {
        dotAcc += (burnT > 0 ? 4f : 0f) * dt + (poisonT > 0 ? 2f : 0f) * dt;
        dotFx -= dt;
        if (dotFx <= 0)
        {
            dotFx = 0.25f;
            Fx.Burst(transform.position + Vector3.up * 0.8f, burnT > 0 ? new Color(1f, 0.5f, 0.15f) : new Color(0.5f, 0.9f, 0.35f), 3, 1.2f);
        }
        burnT = Mathf.Max(0, burnT - dt); poisonT = Mathf.Max(0, poisonT - dt);
        if (dotAcc >= 2f || (burnT <= 0 && poisonT <= 0 && dotAcc > 0)) { float d = dotAcc; dotAcc = 0; Damage(d, false, false); }
    }

    // a crab: a wide shell, eyes on stalks, two big claws (the "legs" so the walk animation snaps them)
    static Models.Rig Crab(Transform t, Color c, bool crystal)
    {
        var rig = new Models.Rig();
        rig.root = Art.Node("Model", t, Vector3.zero);
        rig.body = Art.P(PrimitiveType.Sphere, rig.root, new Vector3(0, 0.38f, 0), new Vector3(0.95f, 0.42f, 0.75f), c).transform;
        for (int s = -1; s <= 1; s += 2)
        {
            Art.P(PrimitiveType.Cube, rig.root, new Vector3(s * 0.15f, 0.62f, 0.3f), new Vector3(0.04f, 0.2f, 0.04f), c);
            Art.P(PrimitiveType.Sphere, rig.root, new Vector3(s * 0.15f, 0.74f, 0.3f), Vector3.one * 0.09f, Color.black);
            for (int l = 0; l < 3; l++) Art.P(PrimitiveType.Cube, rig.root, new Vector3(s * 0.5f, 0.18f, -0.25f + l * 0.22f), new Vector3(0.36f, 0.05f, 0.05f), new Vector3(0, 0, s * -30), c * 0.85f);
        }
        rig.legL = Art.Node("ClawL", rig.root, new Vector3(-0.42f, 0.42f, 0.38f));
        rig.legR = Art.Node("ClawR", rig.root, new Vector3(0.42f, 0.42f, 0.38f));
        foreach (var cl in new[] { rig.legL, rig.legR })
        {
            Art.P(PrimitiveType.Sphere, cl, new Vector3(0, 0, 0.18f), new Vector3(0.3f, 0.22f, 0.36f), c);
            Art.P(PrimitiveType.Cube, cl, new Vector3(0.06f, 0.02f, 0.38f), new Vector3(0.07f, 0.08f, 0.2f), c * 0.8f);
        }
        if (crystal) for (int i = 0; i < 5; i++) Art.P(PrimitiveType.Cube, rig.root, new Vector3(-0.3f + i * 0.15f, 0.62f + (i % 2) * 0.08f, -0.1f), new Vector3(0.1f, 0.32f, 0.1f), new Vector3(10 - i * 5, i * 30, i * 7 - 14), Models.Crystal, false, 1.3f);
        return rig;
    }

    static Models.Rig Crawler(Transform t)
    {
        var rig = new Models.Rig();
        rig.root = Art.Node("Model", t, Vector3.zero);
        rig.body = Art.P(PrimitiveType.Sphere, rig.root, new Vector3(0, 0.35f, 0), new Vector3(0.6f, 0.35f, 0.75f), Art.Hex("#6B3FA0"), false, 0.6f).transform;
        Art.P(PrimitiveType.Cube, rig.root, new Vector3(0, 0.6f, -0.05f), new Vector3(0.18f, 0.4f, 0.18f), new Vector3(10, 45, 0), Models.Crystal, false, 1.2f);
        Art.P(PrimitiveType.Sphere, rig.root, new Vector3(-0.1f, 0.42f, 0.34f), Vector3.one * 0.08f, Art.Hex("#FF80FF"), false, 2f);
        Art.P(PrimitiveType.Sphere, rig.root, new Vector3(0.1f, 0.42f, 0.34f), Vector3.one * 0.08f, Art.Hex("#FF80FF"), false, 2f);
        rig.legL = Art.Node("LegsL", rig.root, new Vector3(-0.25f, 0.3f, 0));
        rig.legR = Art.Node("LegsR", rig.root, new Vector3(0.25f, 0.3f, 0));
        for (int i = -1; i <= 1; i++)
        {
            Art.P(PrimitiveType.Cube, rig.legL, new Vector3(-0.15f, -0.12f, i * 0.2f), new Vector3(0.35f, 0.05f, 0.05f), new Vector3(0, 0, 35), Art.Hex("#3E2A44"));
            Art.P(PrimitiveType.Cube, rig.legR, new Vector3(0.15f, -0.12f, i * 0.2f), new Vector3(0.35f, 0.05f, 0.05f), new Vector3(0, 0, -35), Art.Hex("#3E2A44"));
        }
        return rig;
    }

    static Models.Rig HeartModel(Transform t)
    {
        var rig = new Models.Rig();
        rig.root = Art.Node("Model", t, Vector3.zero);
        rig.body = Art.P(PrimitiveType.Sphere, rig.root, new Vector3(0, 2.6f, 0), Vector3.one * 2.6f, Art.Hex("#C77DFF"), false, 1.4f).transform;
        Art.P(PrimitiveType.Sphere, rig.root, new Vector3(0, 2.6f, 0), Vector3.one * 1.6f, Art.Hex("#FFD6FF"), false, 2.5f);
        rig.head = Art.Node("Orbit", rig.root, new Vector3(0, 2.6f, 0));
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f * Mathf.Deg2Rad;
            Art.P(PrimitiveType.Cube, rig.head, new Vector3(Mathf.Sin(a) * 2.2f, Mathf.Cos(a * 2) * 0.6f, Mathf.Cos(a) * 2.2f), new Vector3(0.35f, 1.4f, 0.35f),
                new Vector3(i * 20, i * 45, 30), Models.Crystal, false, 1.2f);
        }
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f * Mathf.Deg2Rad;
            Art.P(PrimitiveType.Cube, rig.root, new Vector3(Mathf.Sin(a) * 1.4f, 0.8f, Mathf.Cos(a) * 1.4f), new Vector3(0.5f, 2.2f, 0.5f),
                new Vector3(Mathf.Cos(a) * 25, 0, -Mathf.Sin(a) * 25), Art.Hex("#8E44D6"), false, 0.8f);
        }
        Art.PointLight(rig.root, new Vector3(0, 3, 0), Models.Crystal, 18, 3f);
        rig.legL = Art.Node("l", rig.root, Vector3.zero);
        rig.legR = Art.Node("r", rig.root, Vector3.zero);
        return rig;
    }

    void Stats(float h, float d, float s, float a, float mr)
    {
        hp = maxHp = h; dmg = d; speed = s; aggro = a; meleeRes = mr;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); if (ActiveBoss == this) ActiveBoss = null; }

    void Update()
    {
        if (G.Blocked) return;
        float dt = Time.deltaTime;
        animT += dt;
        if (dying) { DeathAnim(dt); return; }
        if (burnT > 0 || poisonT > 0) TickDot(dt);
        if (dying) return;
        attackCd -= dt;
        specialCd -= dt;
        var p = G.player;
        Vector3 to = p.transform.position - transform.position; to.y = 0;
        float dist = to.magnitude;
        if (dist < 14f && !G.HasFlag("seen_" + kind)) G.SetFlag("seen_" + kind);

        if (kind == EnemyKind.Heart) { HeartUpdate(dt, dist); return; }

        float range = (angry ? aggro * 2f : aggro) * (G.dayNight.IsNight ? 1.4f : 1f);
        if (raid) range = kind == EnemyKind.RaiderArcher ? 16f : kind == EnemyKind.Wolf || kind == EnemyKind.FrostWolf ? 14f : angry ? 12f : 7.5f; // close = you're the target
        bool inZone = World.ZoneAt(p.transform.position.z) == zone;
        if (hunt) range = 999f;
        bool chase = !p.dead && !(G.hud.BuildMode && World.InBase(p.transform.position, 6f)) && dist < range && (raid || boss || hunt || (inZone && !World.InBase(p.transform.position)));
        if (lootRes >= 0) chase = false; // a thief with a sack just runs
        bool homeward = false;
        if (!raid && !hunt && guardR <= 0)
        {
            bool playerReachable = !p.dead && !World.InBase(p.transform.position) && !(World.AreaAt(p.transform.position)?.cave ?? false);
            if (returning)
            {
                // walking home: leaves you alone unless you hit it again up close
                chase = false;
                Vector3 mh0 = transform.position - home; mh0.y = 0;
                if (angry && dist < 12f && playerReachable) { returning = false; pursuing = true; }
                else if (mh0.magnitude < 2.5f) { returning = false; if (boss) hp = maxHp; }
                else homeward = true;
            }
            if (!returning)
            {
                if (pursuing)
                {
                    Vector3 fh = transform.position - home; fh.y = 0;
                    bool far = !playerReachable || dist > LoseRange;
                    farT = far ? farT + dt : 0f;
                    if (farT > GiveUpAfter || fh.magnitude > Leash) { pursuing = false; returning = true; angry = false; farT = 0f; chase = false; homeward = true; }
                    else if (!far) chase = !G.hud.BuildMode;
                }
                if (chase && !returning) pursuing = true;
            }
        }
        if (guardR > 0 && !raid && !boss && !hunt)
        {
            Vector3 ph = p.transform.position - home; ph.y = 0;
            Vector3 mh = transform.position - home; mh.y = 0;
            float pd = ph.magnitude;
            chase = !p.dead && !G.hud.BuildMode && (pd < guardR + 3f || (angry && pd < guardR + 10f));
            if (!chase && mh.magnitude > guardR + 1f) { homeward = true; angry = false; }
        }
        if (G.hud.BuildMode && !raid) angry = false;
        rageT -= dt;

        // bomber fuse: blink, then boom
        if (fuse > 0)
        {
            fuse -= dt;
            rig.root.localScale = Vector3.one * scale * (1f + Mathf.Abs(Mathf.Sin(fuse * 25f)) * 0.25f);
            if (fuse <= 0) Explode();
            return;
        }

        Vector3 vel = Vector3.zero;
        float spd = speed * (poisonT > 0 ? 0.6f : 1f);
        var bait = Bait.All.Count > 0 ? Bait.For(this) : null;
        foreach (var sp in SpikeTrap.All)
            if (sp.Touching(transform.position)) { spd *= 0.45f; hp -= 10f * dt; if (hp <= 0) { Die(); return; } }

        if (pending != 0)
        {
            pendingT -= dt;
            if (pendingT <= 0) Resolve(dist);
        }
        else if (dashT > 0)
        {
            dashT -= dt;
            vel = dashDir * spd * 3.4f;
            if (dist < Reach + 0.4f && attackCd <= 0 && !Obstacles.Blocked(transform.position, p.transform.position)) { p.Damage(dmg * 1.4f, transform.position); attackCd = 1f; G.cam.Shake(0.3f); ShowBlow(dashDir); }
        }
        else if (windup > 0)
        {
            windup -= dt;
            if (windup <= 0)
            {
                punch = 1f;
                attackCd = boss ? 0.9f : 1.15f;
                ShowBlow(to);
                if (dist <= Reach + 0.6f && !Obstacles.Blocked(transform.position, p.transform.position)) p.Damage(dmg, transform.position);
                else Sfx.Play(Sfx.Swing, 0.3f);
            }
        }
        else if (bait != null)
        {
            // munching on the bait you threw
            angry = false;
            Vector3 tb = bait.transform.position - transform.position; tb.y = 0;
            if (tb.magnitude > radius + 0.5f) vel = tb.normalized * spd * 0.8f;
            else { Face(tb, dt); punch = Mathf.Max(punch, Mathf.Repeat(animT, 0.6f) < 0.1f ? 0.4f : 0f); }
            chase = false;
        }
        else if (chase && kind == EnemyKind.RaiderArcher)
        {
            // keep some distance and shoot
            bool clear = !Obstacles.Blocked(transform.position, p.transform.position);
            if (dist < 6f) vel = -to.normalized * spd * 0.8f;
            else if (dist > 12f || !clear) vel = to.normalized * spd;
            if (drawT > 0)
            {
                // drawing the bow: stands still, so you can see the shot coming and step aside
                drawT -= dt;
                vel = Vector3.zero;
                if (drawT <= 0)
                {
                    punch = 1f;
                    EnemyProjectile.Spawn(transform.position + Vector3.up * 1.1f + to.normalized * 0.6f, to, 17f, dmg, Art.Hex("#E8D8B0"));
                    Sfx.Play(Sfx.Shoot, 0.3f);
                }
            }
            else if (clear && dist < 15f && attackCd <= 0)
            {
                drawT = 0.4f; attackCd = 2.1f;
                pup?.Attack(Puppet.Move.Shoot, drawT);
            }
        }
        else if (chase && kind == EnemyKind.Bomber)
        {
            if (dist > 2f) vel = to.normalized * spd;
            else LightFuse();
        }
        else if (chase)
        {
            if (rageT > 0) spd *= 1.6f; // bosses charge you when you plink them from far away
            if (boss && specialCd <= 0) StartSpecial(to, dist);
            else if (dist > Reach || Obstacles.Blocked(transform.position, p.transform.position)) vel = to.normalized * spd; // a wall in the way: go around
            else if (attackCd <= 0)
            {
                windup = boss ? 0.45f : kind == EnemyKind.RaiderBrute ? 0.5f : 0.38f;
                pup?.Attack(MeleeMove, windup, MovePower);
            }
        }
        else if (raid)
        {
            // go for the stash (thieves), or the nearest building / wall / turret
            retargetT -= dt;
            if (lootRes >= 0) vel = Flee(spd);
            else
            {
                if (retargetT <= 0 || !raidTarget.Valid)
                {
                    retargetT = 3f;
                    raidTarget = kind == EnemyKind.Raider ? Raids.StashTarget()
                        : Raids.PickTarget(this, kind == EnemyKind.RaiderBrute || kind == EnemyKind.Bomber);
                }
                Vector3 tt = raidTarget.pos - transform.position; tt.y = 0;
                float reachT = raidTarget.radius + (kind == EnemyKind.RaiderArcher ? 7f : Reach + 0.5f);
                bool there = tt.magnitude < reachT || (stuckT > 0.8f && tt.magnitude < reachT + 2f);
                // a thief walled out of camp (your fence, a wall) smashes its way in through whatever is in the way
                if (raidTarget.stash && !there && stuckT > 2f)
                {
                    var through = Raids.PickTarget(this, false);
                    if (!through.stash) { raidTarget = through; retargetT = 6f; stuckT = 0f; tt = raidTarget.pos - transform.position; tt.y = 0; }
                }
                Vector3 go = tt;
                // round the buildings, not into them (going straight, a thief wedged itself between the houses for good)
                if (!there && CampNav.Next(transform.position, raidTarget.pos, navPath, ref navAt, ref navGoal, out var head)) { go = head - transform.position; go.y = 0; }
                if (!there) vel = go.normalized * spd * Raids.March; // v0.44 playtest ("the mobs run too fast"): they march in, they don't sprint
                else if (raidTarget.stash) { Steal(); return; }
                else if (kind == EnemyKind.Bomber) LightFuse();
                else
                {
                    Face(tt, dt);
                    if (attackCd <= 0)
                    {
                        attackCd = kind == EnemyKind.RaiderArcher ? 1.8f : 1.2f;
                        punch = 1f;
                        pup?.Attack(kind == EnemyKind.RaiderArcher ? Puppet.Move.Shoot : MeleeMove, 0.08f, MovePower, false);
                        float mult = kind == EnemyKind.RaiderBrute ? 1.8f : kind == EnemyKind.RaiderArcher ? 0.6f : 1f;
                        Raids.Hit(raidTarget, Mathf.Max(6f, dmg) * mult);
                        Fx.Burst(raidTarget.pos + Vector3.up * 1.2f + (transform.position - raidTarget.pos).normalized * raidTarget.radius, new Color(0.7f, 0.6f, 0.45f), 5, 2.5f);
                        Sfx.Play(Sfx.Hit, 0.3f);
                    }
                }
        
            }
        }
        else if (homeward)
        {
            // back to the den, healing up on the way
            Vector3 hd = home - transform.position; hd.y = 0;
            vel = hd.normalized * spd * 0.8f;
            hp = Mathf.Min(maxHp, hp + maxHp * 0.15f * dt);
        }
        else
        {
            angry = false;
            wanderT -= dt;
            Vector3 w = wanderTarget - transform.position; w.y = 0;
            if (wanderT <= 0 || w.magnitude < 0.5f)
            {
                wanderT = Random.Range(3f, 7f);
                float wr = guardR > 0 ? guardR * 0.6f : 8f;
                wanderTarget = World.ClampToZone(home + new Vector3(Random.Range(-wr, wr), 0, Random.Range(-wr, wr)), zone);
            }
            else vel = w.normalized * spd * 0.35f;
        }

        // speed up and slow down over a moment instead of jumping straight to full speed (v0.31)
        moveVel = Vector3.MoveTowards(moveVel, vel, Mathf.Max(spd, vel.magnitude) * 9f * dt);
        Vector3 np = transform.position + (moveVel + knock) * dt;
        knock = Vector3.Lerp(knock, Vector3.zero, 8f * dt);

        // walls block us; chew through them
        foreach (var b in Barrier.All)
        {
            if (b.Distance(np) > radius + 0.4f) continue;
            np = transform.position;
            if (attackCd <= 0 && windup <= 0) { attackCd = 1.1f; punch = 1f; b.Damage(dmg); pup?.Attack(MeleeMove, 0.08f, MovePower, false); }
            Face(b.transform.position - transform.position, dt);
            break;
        }

        // houses and big buildings: slide along walls, and side-step when walking straight into one
        if (kind != EnemyKind.Heart && Obstacles.Count > 0)
        {
            Vector3 want = np;
            np = Obstacles.Resolve(np, Mathf.Min(radius, 0.5f));
            Vector3 moved = np - transform.position, asked = want - transform.position;
            moved.y = asked.y = 0;
            if (asked.sqrMagnitude > 0.0001f && moved.sqrMagnitude < asked.sqrMagnitude * 0.2f)
            {
                stuckT += dt;
                if (stuckT > 1.5f) { sideSign = -sideSign; stuckT = 0; }
                np = Obstacles.Resolve(transform.position + Quaternion.Euler(0, 75f * sideSign, 0) * asked, Mathf.Min(radius, 0.5f));
            }
            else stuckT = Mathf.Max(0, stuckT - dt);
        }

        if (raid) np = World.ClampToZone(np, 0);
        else
        {
            np = pursuing || returning ? World.ClampToWorld(np, transform.position) : World.ClampToZone(np, zone);
            if (!boss && World.InBase(np, 1f)) np = transform.position + (np - World.BaseCenter).normalized * 0.1f;
        }
        np.y = 0;
        transform.position = np;

        if (drawT > 0 && !(chase && kind == EnemyKind.RaiderArcher)) { drawT = 0; pup?.Cancel(); } // lost you mid-draw: lower the bow
        Vector3 face = chase && pending == 0 && dashT <= 0 ? to : dashT > 0 ? dashDir : moveVel;
        Face(face, dt);
        Animate(moveVel.sqrMagnitude > 0.1f || dashT > 0, dt);

        if (nightOnly && !raid && !G.dayNight.IsNight && dist > 14f) Destroy(gameObject);
    }

    void Face(Vector3 dir, float dt)
    {
        dir.y = 0;
        // turns ease in; mid-swing they commit to where they aimed
        float rate = windup > 0 || drawT > 0 ? 4f : pending != 0 ? 3f : 10f;
        if (dir.sqrMagnitude > 0.001f) rig.root.rotation = Quaternion.Slerp(rig.root.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-rate * dt));
    }

    void Animate(bool moving, float dt)
    {
        if (pup != null)
        {
            // the model does its own walking and moves; the root just stays put (a bat still hovers)
            punch = Mathf.Max(0, punch - dt * 3f);
            if (fuse <= 0) rig.root.localScale = Vector3.one * scale;
            rig.root.localPosition = kind == EnemyKind.CaveBat ? new Vector3(0, Mathf.Sin(animT * 3f) * 0.15f, 0) : Vector3.zero;
            return;
        }
        if (kind == EnemyKind.CaveBat)
        {
            float flap = Mathf.Sin(animT * 22f) * 45f;
            rig.legL.localEulerAngles = new Vector3(0, 0, flap);
            rig.legR.localEulerAngles = new Vector3(0, 0, -flap);
            punch = Mathf.Max(0, punch - dt * 3f);
            rig.root.localScale = Vector3.one * scale;
            rig.root.localPosition = new Vector3(0, Mathf.Sin(animT * 3f) * 0.15f - punch * 0.4f, 0);
            return;
        }
        float sp = kind == EnemyKind.Crawler ? 26f : 14f;
        float sw = moving ? Mathf.Sin(animT * sp) * 30f : 0f;
        rig.legL.localEulerAngles = new Vector3(sw, 0, 0);
        rig.legR.localEulerAngles = new Vector3(-sw, 0, 0);
        float lean = windup > 0 ? -18f : punch > 0 ? 14f * punch : pending == 2 ? -12f : 0f;
        if (rig.armR != null) rig.armR.localEulerAngles = new Vector3(windup > 0 ? 60f : punch > 0 ? -130f * punch : -sw, 0, 0);
        if (rig.armL != null) rig.armL.localEulerAngles = new Vector3(windup > 0 ? 40f : sw, 0, 0);
        if (rig.body != null && rig.armR == null) rig.body.localEulerAngles = new Vector3(lean, 0, 0);
        punch = Mathf.Max(0, punch - dt * 3f);
        float squash = 1f + punch * 0.12f;
        rig.root.localScale = new Vector3(squash, 1f / squash, squash) * scale;
        rig.root.localPosition = new Vector3(0, moving ? Mathf.Abs(Mathf.Sin(animT * 14f)) * 0.06f * scale : 0, 0);
    }

    // boss moves ----------------------------------------------------------------
    void StartSpecial(Vector3 to, float dist)
    {
        specialCount++;
        var pos = transform.position;
        // being sniped from far away: the big ones close the gap
        if (rageT > 0 && dist > 6f && (kind == EnemyKind.CrystalBrute || kind == EnemyKind.RaiderBoss))
        {
            BeginDash(to, 0.6f, Mathf.Min(dist, 12f), 3f);
            return;
        }
        switch (kind)
        {
            case EnemyKind.AlphaWolf:
                if (specialCount % 2 == 1 && CountAdds() < 3)
                {
                    Sfx.Play(Sfx.Howl, 0.7f);
                    pup?.Attack(Puppet.Move.Roar, 0.25f, 1.4f, false);
                    G.Toast("The Alpha howls for its pack!");
                    for (int i = 0; i < 2; i++)
                    {
                        var w = Spawn(EnemyKind.Wolf, World.ClampToZone(pos + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)), zone), zone, false);
                        w.angry = true;
                    }
                    specialCd = 6f;
                }
                else BeginDash(to, 0.6f, 9f, 6f);
                break;
            case EnemyKind.RaiderBoss:
                BeginSlam(3.8f, 1.0f, 5f);
                break;
            case EnemyKind.CrystalBrute:
                if (specialCount % 3 == 0) BeginSlam(4.5f, 1.0f, 3.5f);
                else { Volley(to, hp < maxHp * 0.5f ? 9 : 7, 50f, 14f, 13f); specialCd = 3f; }
                break;
            case EnemyKind.FrostStalker:
                if (specialCount % 3 == 0) { Volley(to, 7, 70f, 10f, 14f); specialCd = 3.5f; }
                else BeginDash(to, 0.8f, 13f, 5f);
                break;
            case EnemyKind.TideWarden:
                if (specialCount % 3 == 0) BeginSlam(4.6f, 1.0f, 4f);
                else { Volley(to, hp < maxHp * 0.5f ? 11 : 8, 70f, 12f, 14f); specialCd = 3f; }
                break;
            case EnemyKind.DrownedSentinel:
                if (specialCount % 2 == 0) BeginSlam(3.8f, 1.0f, 4f);
                else BeginDash(to, 0.7f, 10f, 4f);
                break;
        }
    }

    int CountAdds()
    {
        int n = 0;
        foreach (var e in All) if (!e.boss && e.zone == zone && e.angry) n++;
        return n;
    }

    float Phase2 => hp < maxHp * 0.5f ? 0.7f : 1f; // below half health, specials come faster

    void BeginSlam(float r, float delay, float cd)
    {
        pending = 1; pendingT = delay; specialCd = cd * Phase2;
        tele = Telegraph.Circle(transform.position, r, delay);
        pup?.Attack(FourLegs ? Puppet.Move.Roar : Puppet.Move.Slam, delay, 1.4f);
        slamR = r;
    }
    float slamR;

    void BeginDash(Vector3 to, float delay, float len, float cd)
    {
        pending = 2; pendingT = delay; specialCd = cd * Phase2;
        dashDir = to.sqrMagnitude > 0.01f ? to.normalized : rig.root.forward;
        tele = Telegraph.Line(transform.position, dashDir, len, radius * 2f, delay);
        pup?.Attack(Puppet.Move.Charge, delay, 1.3f);
    }

    void Resolve(float dist)
    {
        if (pending == 1)
        {
            G.cam.Shake(0.5f);
            Sfx.Play(Sfx.Build, 0.8f);
            Fx.Burst(transform.position + Vector3.up * 0.2f, kind == EnemyKind.CrystalBrute ? Models.Crystal : new Color(0.6f, 0.5f, 0.4f), 26, 6f);
            Shockwave.Spawn(transform.position, slamR, kind == EnemyKind.CrystalBrute ? Models.Crystal : new Color(0.62f, 0.55f, 0.45f));
            if (dist < slamR + 0.35f && !Obstacles.Blocked(transform.position, G.player.transform.position)) G.player.Damage(dmg * 1.4f, transform.position);
            punch = 1f;
        }
        else if (pending == 2)
        {
            dashT = kind == EnemyKind.FrostStalker ? 0.75f : 0.5f;
            attackCd = 0;
            pup?.Hold(dashT);
        }
        else if (pending == 3)
        {
            Vector3 to = G.player.transform.position - transform.position; to.y = 0;
            Fire(to.sqrMagnitude > 0.01f ? to : volleyTo, volleyN, volleySpread, volleySpd, volleyD);
        }
        pending = 0;
    }

    // v0.31: a volley winds up first (rears back, glows) so you see it coming, then fires where you are by then
    void Volley(Vector3 to, int n, float spread, float spd, float d)
    {
        if (pup == null) { Fire(to, n, spread, spd, d); return; }
        pending = 3; pendingT = 0.5f;
        volleyTo = to; volleyN = n; volleySpread = spread; volleySpd = spd; volleyD = d;
        pup.Attack(FourLegs ? Puppet.Move.Roar : Puppet.Move.Shoot, pendingT, 1.3f, true, kind == EnemyKind.FrostStalker ? Models.Ice : Models.Crystal);
    }

    void Fire(Vector3 to, int n, float spread, float spd, float d)
    {
        Vector3 dir = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward;
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? 0 : Mathf.Lerp(-spread / 2, spread / 2, i / (float)(n - 1));
            EnemyProjectile.Spawn(transform.position + Vector3.up * 1.3f + dir * radius, Quaternion.Euler(0, a, 0) * dir, spd, d, kind == EnemyKind.FrostStalker ? Models.Ice : Models.Crystal);
        }
        punch = 1f;
        Sfx.Play(Sfx.Shoot, 0.5f);
    }

    void HeartUpdate(float dt, float dist)
    {
        bool enraged = hp < maxHp * 0.5f;
        rig.head.Rotate(0, (enraged ? 70f : 40f) * dt, 0);
        float pulse = 1f + Mathf.Sin(animT * (enraged ? 6f : 3.5f)) * 0.05f;
        rig.body.localScale = Vector3.one * 2.6f * pulse;
        if (dist > aggro || G.player.dead) return;
        if (specialCd > 0) return;
        specialCount++;
        if (specialCount % 3 == 0 && CountCrawlers() < 6)
        {
            for (int i = 0; i < 2; i++)
            {
                float a = Random.Range(0, 360f) * Mathf.Deg2Rad;
                var c = Spawn(EnemyKind.Crawler, transform.position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 4f, zone, false);
                c.angry = true;
            }
            G.Toast("The Heart spawns crawlers!");
        }
        else
        {
            int n = enraged ? 16 : 12;
            float off = specialCount * 11f;
            for (int i = 0; i < n; i++)
                EnemyProjectile.Spawn(transform.position + Vector3.up * 1.4f, Quaternion.Euler(0, off + i * 360f / n, 0) * Vector3.forward, 9f, 14f, Models.Crystal);
            Sfx.Play(Sfx.Shoot, 0.6f);
        }
        specialCd = enraged ? 3f : 4.5f;
    }

    int CountCrawlers()
    {
        int n = 0;
        foreach (var e in All) if (e.kind == EnemyKind.Crawler) n++;
        return n;
    }

    // raids ---------------------------------------------------------------------
    void LightFuse()
    {
        if (fuse > 0) return;
        fuse = 0.8f;
        tele = Telegraph.Circle(transform.position, 3.2f, 0.8f);
        pup?.Attack(Puppet.Move.Slam, fuse, 1.2f, true, new Color(1f, 0.55f, 0.2f));
        Sfx.Play(Sfx.Hurt, 0.4f);
    }

    void Explode()
    {
        const float R = 3.2f;
        Vector3 c = transform.position;
        Fx.Burst(c + Vector3.up * 0.5f, new Color(1f, 0.6f, 0.25f), 40, 9f);
        Fx.Burst(c + Vector3.up * 0.5f, Models.Crystal, 20, 6f);
        G.cam.Shake(0.5f);
        Sfx.Play(Sfx.Build, 1f);
        var p = G.player;
        if (Vector3.Distance(p.transform.position, c) < R && !Obstacles.Blocked(c, p.transform.position)) p.Damage(24f, c);
        foreach (var pl in Placed.All.ToArray())
            if (Vector3.Distance(pl.Pos, c) < R + pl.Radius) pl.Damage(80f);
        foreach (var id in GameManager.RaidableBuildings)
            if (G.Built(id) && Vector3.Distance(G.world.Spot(id), c) < R + GameManager.BuildingRadius(id)) G.DamageBuilding(id, 60f);
        dying = true;
        All.Remove(this);
        Destroy(gameObject);
    }

    void Steal()
    {
        var S = G.S;
        int best = -1, amt = 0, have = 0;
        for (int r = 0; r < Data.BasicRes; r++) if (S.stored[r] > 0) have++;
        if (have > 0)
        {
            int pick = Random.Range(0, have); // one of the basics you actually have
            for (int r = 0; r < Data.BasicRes; r++) if (S.stored[r] > 0 && pick-- == 0) { best = r; break; }
            amt = Mathf.Clamp(S.stored[best] / 10, Mathf.Min(3, S.stored[best]), 25);
        }
        if (best < 0) { Fx.Burst(transform.position + Vector3.up, new Color(0.6f, 0.55f, 0.45f), 8, 3f); Destroy(gameObject); return; } // nothing to take: off it goes
        S.stored[best] -= amt;
        lootRes = best; lootAmt = amt;
        G.raids.OnSteal();
        G.Toast($"A raider grabbed {amt} {Data.ResNames[best]} from your stash! Stop him before he gets away!");
        Sfx.Play(Sfx.Rummage, 0.6f);
        // run back out the way it came, a sack over its shoulder
        // out over the camp's edge, never south (the wall behind camp is right there): east or west, a little up the road
        Vector3 away = transform.position - World.BaseCenter; away.y = 0;
        float sx = Mathf.Abs(away.x) > 0.3f ? Mathf.Sign(away.x) : sideSign;
        if (away.z < 0f || away.sqrMagnitude < 0.01f) away = new Vector3(sx, 0, 0.35f);
        fleeTo = World.ClampToZone(World.BaseCenter + away.normalized * 30f, 0);
        sack = Art.P(PrimitiveType.Sphere, transform, new Vector3(0, 1.15f * scale, -0.32f * scale), new Vector3(0.55f, 0.62f, 0.5f) * scale, Art.Hex("#9A7A4E")).transform;
    }

    Vector3 Flee(float spd)
    {
        Vector3 d = fleeTo - transform.position; d.y = 0;
        Vector3 fromCamp = transform.position - World.BaseCenter; fromCamp.y = 0;
        if (stuckT > 1.2f) { fleeTo = World.ClampToZone(transform.position + Quaternion.Euler(0, sideSign * 70f, 0) * d.normalized * 30f, 0); stuckT = 0; } // wedged: another way out
        if (d.magnitude < 1.5f || fromCamp.magnitude > 29f)
        {
            G.Toast($"A raider got away with {lootAmt} {Data.ResNames[lootRes]}.");
            lootRes = -1;
            All.Remove(this);
            Destroy(gameObject);
            return Vector3.zero;
        }
        if (CampNav.Next(transform.position, fleeTo, navPath, ref navAt, ref navGoal, out var head)) { d = head - transform.position; d.y = 0; }
        return d.normalized * spd * 0.95f;
    }

    // killed with the sack: the loot goes back in the stash
    void DropLoot()
    {
        if (lootRes < 0) return;
        G.AddStored((Res)lootRes, lootAmt);
        G.raids.OnRecovered();
        G.Toast($"Got back {lootAmt} {Data.ResNames[lootRes]}!");
        Fx.Burst(transform.position + Vector3.up, new Color(0.85f, 0.72f, 0.4f), 14, 4f);
        lootRes = -1;
        if (sack != null) sack.gameObject.SetActive(false);
    }

    // damage --------------------------------------------------------------------
    public void Damage(float d, bool melee, bool crystal)
    {
        if (dying) return;
        if (melee && !crystal) d *= meleeRes;
        if (kind == EnemyKind.Heart && crystal) d *= 1.5f;
        if (boss && kind != EnemyKind.Heart && !melee)
        {
            // bosses shrug off arrows and bullets, and come for you if you snipe from far away
            d *= crystal ? 0.8f : 0.55f;
            if (Vector3.Distance(G.player.transform.position, transform.position) > 9f)
            {
                if (rageT <= 0) G.hud.ToastOnce($"{Data.Enemy(kind).name} charges! Bosses resist ranged hits - get in close or use crystal weapons.");
                rageT = 2.5f;
                specialCd = Mathf.Min(specialCd, 0.6f);
            }
        }
        hp -= d;
        punch = 0.6f;
        angry = true;
        pup?.Hit(G.player.transform.position, boss ? 0.35f : melee ? 1f : 0.6f);
        if (!boss)
        {
            Vector3 away = transform.position - G.player.transform.position; away.y = 0;
            if (away.sqrMagnitude > 0.01f) knock = away.normalized * (melee ? 7f : 3f);
            if (windup > 0 && melee) { windup = 0.25f; pup?.Retime(windup); } // a hit interrupts a little
        }
        else if (!roared && hp < maxHp * 0.5f && hp > 0)
        {
            // half health: the boss roars and gets faster (Phase2)
            roared = true;
            pup?.Attack(Puppet.Move.Roar, 0.3f, 1.3f, true);
            Sfx.Play(kind == EnemyKind.AlphaWolf ? Sfx.Howl : Sfx.Hurt, 0.7f);
            G.cam.Shake(0.25f);
        }
        Sfx.Play(Sfx.Hit, 0.55f);
        Fx.Burst(transform.position + Vector3.up * 0.8f * scale, IsMutant ? Models.Crystal : new Color(0.85f, 0.25f, 0.2f), boss ? 8 : 5, 3f);
        if (Settings.DamageNumbers) G.hud.Popup(transform.position + Vector3.up * (scale - 1f), Mathf.RoundToInt(d).ToString(), melee && meleeRes < 1f && !crystal ? new Color(0.7f, 0.7f, 0.7f) : Color.white);
        if (melee && meleeRes < 1f && !crystal) G.hud.ToastOnce("Melee barely hurts mutants - try a bow, gun or crystal weapon!");
        if (hp <= 0) Die();
    }

    // Scout's bites: no knockback, no hints about melee, bosses don't get cross about it
    public void PetBite(float d)
    {
        if (dying) return;
        if (IsMutant) d *= 0.6f;
        hp -= d;
        punch = 0.5f;
        pup?.Hit(transform.position + rig.root.forward, 0.5f);
        angry = true;
        Fx.Burst(transform.position + Vector3.up * 0.6f * scale, IsMutant ? Models.Crystal : new Color(0.85f, 0.25f, 0.2f), 3, 2f);
        if (Settings.DamageNumbers) G.hud.Popup(transform.position + Vector3.up * (scale - 1f), Mathf.RoundToInt(d).ToString(), new Color(1f, 0.85f, 0.55f));
        if (hp <= 0) Die();
    }

    void Die()
    {
        if (dying) return;
        dying = true;
        DropLoot();
        if (den != null) den.killed++;
        if (!hunt) AreaReset.Killed(this); // v0.35: stays dead until the place resets
        All.Remove(this);
        // v0.43: a kill reads as a kill - a bigger burst, a low thump and a little shake when it's near you
        // (v0.44: only near you; a turret or a guard dropping something across the map used to thump in your ears)
        float kd = G.player != null ? (G.player.transform.position - transform.position).sqrMagnitude : 0f;
        if (kd < 900f)
        {
            Fx.Burst(transform.position + Vector3.up * 0.7f * scale, IsMutant ? Models.Crystal : new Color(0.75f, 0.68f, 0.58f), boss ? 30 : 14, boss ? 6f : 4.5f);
            Sfx.Play(Sfx.Hit, (boss ? 0.8f : 0.6f) * Mathf.Clamp01(1.3f - Mathf.Sqrt(kd) / 30f), boss ? 0.55f : 0.72f);
        }
        if (kd < 196f && G.cam != null) G.cam.Shake(boss ? 0.45f : 0.18f);
        if (tele != null) Destroy(tele.gameObject);
        if (hunt && G.arena != null && G.arena.Running)
        {
            // the Crystal Storm: no loot, no story flags, no stats - it's its own little game
            if (ActiveBoss == this) ActiveBoss = null;
            G.arena.OnKill(this);
            Fx.Burst(transform.position + Vector3.up * 0.6f, Models.Crystal, 16, 4.5f);
            return;
        }
        float r = Random.value;
        var here = World.AreaAt(transform.position); // dungeon enemies sometimes carry the vault keycard
        if (here != null && here.keycard != Item.None && Random.value < 0.1f) { G.S.items[(int)here.keycard]++; G.Toast($"It dropped a {Data.Name(here.keycard)}!"); }
        switch (kind)
        {
            case EnemyKind.Wolf:
            case EnemyKind.FrostWolf:
                if (kind == EnemyKind.Wolf) G.GivePart(Item.Sinew, 0.12f, transform.position);
                G.S.items[(int)Item.RawMeat]++;
                G.AddCarried(Res.Fiber, 1, false);
                bool hide = r < 0.55f;
                if (hide) G.S.items[(int)Item.Hide]++;
                G.hud.Popup(transform.position, hide ? "+1 Raw Meat, +1 Hide" : "+1 Raw Meat", new Color(1f, 0.6f, 0.55f));
                break;
            case EnemyKind.Boar:
            case EnemyKind.MutantBoar:
                G.S.items[(int)Item.RawMeat] += 2;
                G.S.items[(int)Item.Hide] += 1;
                G.hud.Popup(transform.position, "+2 Raw Meat, +1 Hide", new Color(1f, 0.6f, 0.55f));
                break;
            case EnemyKind.Raider:
                G.factions?.OnRaiderKilled(raid);
                if (G.GivePart(Item.SteelPipe, 0.06f, transform.position) || G.GivePart(Item.AxeHead, 0.04f, transform.position) || G.GivePart(Item.SawBlade, 0.04f, transform.position)) { }
                else if (r < 0.5f) { G.S.items[(int)Item.CannedFood]++; G.Toast("Raider dropped Canned Food"); }
                else if (r < 0.75f) { G.S.items[(int)Item.Bullet] += 3; G.Toast("Raider dropped 3 Bullets"); }
                G.AddCarried(Res.Scrap, 2, false);
                break;
            case EnemyKind.RaiderBrute:
                G.AddCarried(Res.Scrap, 6, false);
                G.GivePart(Item.SteelPipe, 0.25f, transform.position);
                break;
            case EnemyKind.RaiderArcher:
                G.S.items[(int)Item.Arrow] += 3;
                G.hud.Popup(transform.position, "+3 Arrows", Color.white);
                break;
            case EnemyKind.Bomber:
                G.AddCarried(Res.Crystal, 1, false);
                break;
            case EnemyKind.Crawler:
                if (zone >= 4) G.GivePart(Item.SwordBlade, 0.03f, transform.position);
                if (r < 0.3f) { G.AddCarried(Res.Crystal, 1, false); G.hud.Popup(transform.position, "+1 Crystal", Data.ResColors[4]); }
                break;
            case EnemyKind.Crab:
                G.S.items[(int)Item.RawMeat]++;
                G.hud.Popup(transform.position, "+1 Crab Meat", new Color(1f, 0.6f, 0.55f));
                break;
            case EnemyKind.SeaMutant:
                G.AddCarried(Res.Copper, 1, false);
                if (r < 0.3f) G.S.items[(int)Item.Fish]++;
                break;
            case EnemyKind.Mutant:
                G.AddCarried(Res.Scrap, 2, false);
                if (zone >= 2) G.GivePart(Item.SteelRod, 0.03f, transform.position);
                if (r < 0.2f) { G.S.items[(int)Item.Bandage]++; G.Toast("Found a Bandage"); }
                break;
        }
        // v0.34: a guardian's flag is saved even when it isn't a "boss" kind (the Mall Basement's raider brute wasn't, so its way out never opened)
        if (!string.IsNullOrEmpty(bossFlag)) G.SetFlag(bossFlag);
        if (boss)
        {
            G.SetFlag("boss_" + kind);
            if (kind == EnemyKind.Heart && G.S.difficulty == 2) G.SetFlag("hard_heart");
            G.S.coins += 15 + 5 * G.S.ngLoop;
            G.AddStored(Res.Crystal, kind == EnemyKind.AlphaWolf ? 2 : 5);
            if (kind == EnemyKind.AlphaWolf) G.GivePart(Item.Sinew, 1f, transform.position);
            if (kind == EnemyKind.RaiderBoss) G.GivePart(Item.SteelPipe, 1f, transform.position);
            if (kind == EnemyKind.FrostStalker) G.GivePart(Item.SwordBlade, 1f, transform.position);
            if (kind == EnemyKind.CrystalBrute) G.GivePart(Item.CrystalCore, 1f, transform.position);
            G.Toast($"{Data.Enemy(kind).name} defeated! +{15 + 5 * G.S.ngLoop} gold, crystal sent to camp");
            Sfx.Play(Sfx.Quest, 0.9f);
            G.cam.Shake(0.6f);
            Fx.Burst(transform.position + Vector3.up * 1.5f, Models.GoldC, 40, 8f);
            // clear leftover adds
            foreach (var e in All.ToArray()) if (e.zone == zone && (e.kind == EnemyKind.Crawler || (kind == EnemyKind.AlphaWolf && e.angry))) e.Die();
        }
        if (ActiveBoss == this) ActiveBoss = null;
        G.OnEnemyKilled(kind);
        Fx.Burst(transform.position + Vector3.up * 0.6f, IsMutant ? Models.Crystal : new Color(0.75f, 0.72f, 0.68f), 16, 4.5f);
    }

    // v0.31: knocked back, topple over with a bump, lie still a moment, then sink into the ground
    void DeathAnim(float dt)
    {
        if (deathT == 0f)
        {
            pup?.Hit(G.player.transform.position, 1.4f);
            Vector3 away = transform.position - G.player.transform.position; away.y = 0;
            deathDir = away.sqrMagnitude > 0.01f ? away.normalized : -rig.root.forward;
            deathYaw = rig.root.eulerAngles.y;
        }
        deathT += dt;
        float len = boss ? 2.2f : 1.3f, fall = boss ? 0.6f : 0.38f;
        transform.position += deathDir * Mathf.Max(0f, 2.2f - deathT * 6f) * dt; // slide a little with the blow
        float k = Mathf.Clamp01(deathT / fall);
        float tip = k < 1f ? k * k : 1f - Mathf.Sin(Mathf.Clamp01((deathT - fall) / 0.18f) * Mathf.PI) * 0.08f; // falls faster and faster, then a bump
        // animals go over on their side, people fall over backwards (away from you, they were facing you)
        Quaternion over = FourLegs ? Quaternion.Euler(0, 0, -88f * tip) : Quaternion.Euler(-84f * tip, 0, 0);
        rig.root.rotation = Quaternion.Euler(0, deathYaw, 0) * over;
        float h = pup != null ? pup.WorldSize : 1.2f * scale;
        float sink = Mathf.Clamp01((deathT - len * 0.6f) / (len * 0.4f));
        rig.root.localPosition = new Vector3(0, (FourLegs ? 0.15f : 0.1f) * h * tip - sink * sink * h * 0.6f, 0);
        rig.root.localScale = Vector3.one * scale * (1f - sink * 0.35f);
        if (deathT > len) Destroy(gameObject);
    }
    Vector3 deathDir; float deathYaw;
}

// red warning shapes on the ground before a boss attack lands
public class Telegraph : MonoBehaviour
{
    Transform fill;
    float t, dur;
    bool line;

    public static Telegraph Circle(Vector3 pos, float r, float dur)
    {
        var root = Art.Node("Telegraph", GameManager.I.world.Root, new Vector3(pos.x, 0.03f, pos.z));
        Art.P(PrimitiveType.Cylinder, root, Vector3.zero, new Vector3(r * 2, 0.01f, r * 2), Art.Hex("#5A1A1A"));
        var tg = root.gameObject.AddComponent<Telegraph>();
        tg.fill = Art.P(PrimitiveType.Cylinder, root, new Vector3(0, 0.01f, 0), new Vector3(0.01f, 0.01f, 0.01f), Art.Hex("#FF3B30"), false, 1f).transform;
        tg.dur = dur;
        tg.fillTarget = new Vector3(r * 2, 0.01f, r * 2);
        return tg;
    }

    public static Telegraph Line(Vector3 pos, Vector3 dir, float len, float width, float dur)
    {
        var root = Art.Node("Telegraph", GameManager.I.world.Root, new Vector3(pos.x, 0.03f, pos.z));
        root.rotation = Quaternion.LookRotation(dir);
        Art.P(PrimitiveType.Cube, root, new Vector3(0, 0, len / 2), new Vector3(width, 0.01f, len), Art.Hex("#5A1A1A"));
        var tg = root.gameObject.AddComponent<Telegraph>();
        tg.fill = Art.P(PrimitiveType.Cube, root, new Vector3(0, 0.01f, 0), new Vector3(width, 0.01f, 0.01f), Art.Hex("#FF3B30"), false, 1f).transform;
        tg.dur = dur;
        tg.line = true;
        tg.len = len;
        tg.fillTarget = new Vector3(width, 0.01f, len);
        return tg;
    }

    Vector3 fillTarget;
    float len;

    void Update()
    {
        if (GameManager.I.Blocked) return;
        t += Time.deltaTime;
        float f = Mathf.Clamp01(t / dur);
        if (line)
        {
            fill.localScale = new Vector3(fillTarget.x, 0.01f, len * f);
            fill.localPosition = new Vector3(0, 0.01f, len * f / 2);
        }
        else fill.localScale = new Vector3(fillTarget.x * f, 0.01f, fillTarget.z * f);
        if (t > dur + 0.15f) Destroy(gameObject);
    }
}

public class Projectile : MonoBehaviour
{
    Vector3 dir;
    float speed, dmg, life;
    bool crystal;
    int effect; // 1 fire, 2 poison

    public static void Spawn(Vector3 pos, Vector3 dir, float speed, float dmg, float range, Color c, bool crystal = false, int effect = 0)
    {
        var g = Art.P(PrimitiveType.Sphere, GameManager.I.world.Root, pos, Vector3.one * 0.2f, c, false, 1.5f);
        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var p = g.AddComponent<Projectile>();
        p.dir = dir.normalized; p.speed = speed; p.dmg = dmg; p.life = range / speed; p.crystal = crystal; p.effect = effect;
    }

    void Update()
    {
        if (GameManager.I.Blocked) return;
        float step = speed * Time.deltaTime;
        Vector3 a = transform.position, b = a + dir * step;
        if (Obstacles.Blocked(a, b)) { Destroy(gameObject); return; } // walls stop arrows and bullets
        foreach (var e in Enemy.All)
        {
            Vector3 ep = e.transform.position + Vector3.up * 0.7f;
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(ep - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            Vector3 closest = a + ab * t;
            closest.y = ep.y;
            if ((closest - ep).magnitude < e.radius + 0.2f)
            {
                e.Damage(dmg, false, crystal);
                if (effect == 1) e.burnT = 4f;
                else if (effect == 2) e.poisonT = 5f;
                Destroy(gameObject);
                return;
            }
        }
        if (Physics.Raycast(a, dir, out var hit, step, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponent<CharacterController>() == null)
        {
            Destroy(gameObject);
            return;
        }
        transform.position = b;
        life -= Time.deltaTime;
        if (life <= 0) Destroy(gameObject);
    }
}

// shards bosses throw at you. dodge them!
public class EnemyProjectile : MonoBehaviour
{
    Vector3 dir;
    float speed, dmg, life = 3f;

    public static void Spawn(Vector3 pos, Vector3 dir, float speed, float dmg, Color c)
    {
        var g = Art.P(PrimitiveType.Cube, GameManager.I.world.Root, pos, new Vector3(0.25f, 0.25f, 0.6f), c, false, 1.5f);
        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.transform.rotation = Quaternion.LookRotation(dir);
        var p = g.AddComponent<EnemyProjectile>();
        p.dir = dir.normalized; p.speed = speed; p.dmg = dmg;
    }

    void Update()
    {
        var g = GameManager.I;
        if (g.Blocked) return;
        float step = speed * Time.deltaTime;
        if (Obstacles.Blocked(transform.position, transform.position + dir * step)) { Destroy(gameObject); return; }
        transform.position += dir * step;
        transform.Rotate(0, 0, 400 * Time.deltaTime);
        var pp = g.player.transform.position + Vector3.up * 0.8f;
        Vector3 flat = pp - transform.position; flat.y = 0; // big bosses shoot from up high: only the ground distance counts
        if (!g.player.dead && flat.magnitude < 0.8f)
        {
            g.player.Damage(dmg, transform.position - dir);
            Destroy(gameObject);
            return;
        }
        if (Physics.Raycast(transform.position, dir, step, ~0, QueryTriggerInteraction.Ignore) && (pp - transform.position).magnitude > 2f)
        {
            Destroy(gameObject);
            return;
        }
        life -= Time.deltaTime;
        if (life <= 0) Destroy(gameObject);
    }
}

public class Spawner : MonoBehaviour
{
    float t = 5f;

    void Update()
    {
        var g = GameManager.I;
        if (g.Blocked || g.player == null) return;
        t -= Time.deltaTime;
        if (t > 0) return;
        t = 3f;
        TopUpAreas(g);
        int z = g.zones.Current;
        if (z < 0) return;
        if (Enemy.ActiveBoss != null && Enemy.ActiveBoss.zone == z) return; // no extra spawns during a boss fight
        bool night = g.dayNight.IsNight;
        int count = 0;
        foreach (var e in Enemy.All) if (e.zone == z && !e.raid && !e.boss && e.guardR <= 0 && World.AreaAt(e.transform.position) == null) count++;
        int max = (z == 0 ? 2 : z == 1 ? 3 : 4) + (night ? 2 : 0); // v0.31: fewer animals roaming (the dens hold the rest)
        if (count >= max) return;

        EnemyKind k;
        bool nightOnly = false;
        if (night && Random.value < 0.6f)
        {
            k = z == 1 && Random.value < 0.5f ? EnemyKind.MutantBoar : z == 4 && Random.value < 0.5f ? EnemyKind.Crawler : EnemyKind.Mutant;
            nightOnly = true;
        }
        else if (z == 0) k = EnemyKind.Wolf;
        else if (z == 1) k = Random.value < 0.6f ? EnemyKind.Wolf : EnemyKind.Boar;
        else if (z == 2) k = Random.value < 0.65f ? EnemyKind.Raider : EnemyKind.Mutant;
        else if (z == 3) k = Random.value < 0.65f ? EnemyKind.FrostWolf : EnemyKind.Mutant;
        else k = Random.value < 0.5f ? EnemyKind.Crawler : Random.value < 0.5f ? EnemyKind.Mutant : EnemyKind.MutantBoar;

        for (int tries = 0; tries < 10; tries++)
        {
            Vector3 p = World.RandomInZone(z);
            if (World.AreaAt(p) != null) continue;
            if (World.InsideBuilding(p, 1.5f)) continue; // never pop up inside a house
            if (Vector3.Distance(p, g.player.transform.position) < 15f) continue;
            if (World.InBase(p, 6f)) continue;
            if (z == 4 && Vector3.Distance(p, World.HeartCenter) < 14f) continue;
            Enemy.Spawn(k, p, z, nightOnly);
            return;
        }
    }

    // side areas and caves keep their own animals: one comes back every minute or so while you're somewhere else
    static Area lastHere;
    static void TopUpAreas(GameManager g)
    {
        var here = World.AreaAt(g.player.transform.position);
        if (here != null && !here.cave && !g.HasFlag("area_" + here.id)) { g.SetFlag("area_" + here.id); g.Toast("Found the " + here.name + "!"); g.S.AddStat("areas"); }
        // v0.35: walking into a place you cleared says when it comes back
        if (here != lastHere && here != null && AreaReset.Cleared(here)) g.Toast($"{here.name}: cleared. Things come back in {AreaReset.LeftText(here)}.");
        lastHere = here;
        var me = g.player.transform.position;
        foreach (var a in World.Areas)
        {
            // 4 hours after you last fought or looted somewhere, it all comes back at once (while you're elsewhere)
            bool fresh = AreaReset.Due(a, me);
            if (fresh) { AreaReset.Restock(a); a.refillAt = 0; }
            if (a.pop.Count == 0 || a == here || g.S.zonesUnlocked <= a.zone || Time.time < a.refillAt || AreaReset.Cleared(a)) continue;
            int n = 0;
            foreach (var e in Enemy.All) if (!e.raid && a.Contains(e.transform.position)) n++;
            if (n >= a.pop.Count) continue;
            a.refillAt = Time.time + 60f;
            for (int k = 0; k < (fresh ? a.pop.Count - n : 1); k++)
            {
                var p = a.layout != null ? a.layout.RandomOpen(() => Random.value, 1.2f) // v0.45: somewhere in the rooms, not in the rock
                    : a.Clamp(new Vector3(Random.Range(a.x0, a.x1), 0, Random.Range(a.z0, a.z1)), 3f);
                p = Obstacles.Resolve(p, 0.8f);
                Enemy.Spawn(a.pop[(n + k) % a.pop.Count], p, a.zone, false);
            }
        }
    }
}
