using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();
    public static Enemy ActiveBoss;

    public EnemyKind kind;
    public float hp, maxHp, dmg, speed, aggro, meleeRes = 1f, radius = 0.6f;
    float stuckT, sideSign = 1f;
    public int zone;
    public bool nightOnly, raid, boss;
    public string bossFlag;

    Models.Rig rig;
    Vector3 home, wanderTarget, knock, dashDir;
    float attackCd, windup, wanderT, punch, animT, specialCd = 3f, dashT, pendingT, deathT, scale = 1f;
    int pending, specialCount; // 0 none, 1 slam, 2 dash
    bool angry, dying;
    Telegraph tele;

    GameManager G => GameManager.I;
    public bool IsMutant => kind == EnemyKind.Mutant || kind == EnemyKind.MutantBoar || kind == EnemyKind.Crawler || kind == EnemyKind.CrystalBrute || kind == EnemyKind.Heart;
    float Reach => 1.3f + radius;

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
            case EnemyKind.AlphaWolf:
                e.Stats(260, 14, 4.6f, 18, 1f); e.rig = Models.Animal(t, Art.Hex("#4A4E55"), Art.Hex("#2A2D33"), false, 0);
                e.scale = 1.8f; e.radius = 1.1f; break;
            case EnemyKind.RaiderBoss:
                e.Stats(380, 18, 3.1f, 16, 1f);
                e.rig = Models.Character(t, Models.Skins[2], Art.Hex("#2E2E2E"), Art.Hex("#1E1E1E"), Art.Hex("#C03030"));
                Models.Held(e.rig.hand, Item.Bat, false, false, 0).transform.localScale = Vector3.one * 1.6f;
                e.scale = 1.6f; e.radius = 1f; break;
            case EnemyKind.CrystalBrute:
                e.Stats(520, 20, 2.6f, 18, 0.5f);
                e.rig = Models.Character(t, Art.Hex("#9C8FB5"), Art.Hex("#4A3F5C"), Art.Hex("#2E2638"), Art.Hex("#6B3FA0"), 1f, 1.5f);
                for (int i = 0; i < 6; i++)
                    Art.P(PrimitiveType.Cube, e.rig.root, new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.6f, 1.5f), Random.Range(-0.35f, 0.1f)),
                        new Vector3(0.15f, Random.Range(0.3f, 0.6f), 0.15f), new Vector3(Random.Range(-30, 30), Random.Range(0, 90), Random.Range(-30, 30)), Models.Crystal, false, 1f);
                e.scale = 2.1f; e.radius = 1.3f; break;
            case EnemyKind.FrostStalker:
                e.Stats(560, 22, 4.2f, 20, 0.7f); e.rig = Models.Animal(t, Art.Hex("#DDE8F0"), Art.Hex("#7FA6C2"), true, 1f);
                e.scale = 2.1f; e.radius = 1.4f; break;
            case EnemyKind.Heart:
                e.Stats(1200, 0, 0, 40, 0.6f); e.rig = HeartModel(t); e.radius = 2.3f; break;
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
        return e;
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
        attackCd -= dt;
        specialCd -= dt;
        var p = G.player;
        Vector3 to = p.transform.position - transform.position; to.y = 0;
        float dist = to.magnitude;
        if (dist < 14f && !G.HasFlag("seen_" + kind)) G.SetFlag("seen_" + kind);

        if (kind == EnemyKind.Heart) { HeartUpdate(dt, dist); return; }

        float range = (angry ? aggro * 2f : aggro) * (G.dayNight.IsNight ? 1.4f : 1f);
        bool inZone = World.ZoneAt(p.transform.position.z) == zone;
        bool chase = !p.dead && dist < range && (raid || boss || (inZone && !World.InBase(p.transform.position)));

        Vector3 vel = Vector3.zero;
        float spd = speed;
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
            if (dist < Reach + 0.4f && attackCd <= 0 && !Obstacles.Blocked(transform.position, p.transform.position)) { p.Damage(dmg * 1.4f); attackCd = 1f; G.cam.Shake(0.3f); }
        }
        else if (windup > 0)
        {
            windup -= dt;
            if (windup <= 0)
            {
                punch = 1f;
                attackCd = boss ? 0.9f : 1.15f;
                if (dist <= Reach + 0.6f && !Obstacles.Blocked(transform.position, p.transform.position)) p.Damage(dmg);
                else Sfx.Play(Sfx.Swing, 0.3f);
            }
        }
        else if (chase)
        {
            if (boss && specialCd <= 0) StartSpecial(to, dist);
            else if (dist > Reach || Obstacles.Blocked(transform.position, p.transform.position)) vel = to.normalized * spd; // a wall in the way: go around
            else if (attackCd <= 0) windup = boss ? 0.45f : 0.38f;
        }
        else if (raid)
        {
            Vector3 tb = World.BaseCenter - transform.position; tb.y = 0;
            if (tb.magnitude < 3.2f) { Steal(); return; }
            vel = tb.normalized * spd;
        }
        else
        {
            angry = false;
            wanderT -= dt;
            Vector3 w = wanderTarget - transform.position; w.y = 0;
            if (wanderT <= 0 || w.magnitude < 0.5f)
            {
                wanderT = Random.Range(3f, 7f);
                wanderTarget = World.ClampToZone(home + new Vector3(Random.Range(-8f, 8f), 0, Random.Range(-8f, 8f)), zone);
            }
            else vel = w.normalized * spd * 0.35f;
        }

        Vector3 np = transform.position + (vel + knock) * dt;
        knock = Vector3.Lerp(knock, Vector3.zero, 8f * dt);

        // walls block us; chew through them
        foreach (var b in Barrier.All)
        {
            if (b.Distance(np) > radius + 0.4f) continue;
            np = transform.position;
            if (attackCd <= 0 && windup <= 0) { attackCd = 1.1f; punch = 1f; b.Damage(dmg); }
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
            np = World.ClampToZone(np, zone);
            if (!boss && World.InBase(np, 1f)) np = transform.position + (np - World.BaseCenter).normalized * 0.1f;
        }
        np.y = 0;
        transform.position = np;

        Vector3 face = chase && pending == 0 && dashT <= 0 ? to : dashT > 0 ? dashDir : vel;
        Face(face, dt);
        Animate(vel.sqrMagnitude > 0.1f || dashT > 0, dt);

        if (nightOnly && !raid && !G.dayNight.IsNight && dist > 14f) Destroy(gameObject);
    }

    void Face(Vector3 dir, float dt)
    {
        dir.y = 0;
        if (dir.sqrMagnitude > 0.001f) rig.root.rotation = Quaternion.Slerp(rig.root.rotation, Quaternion.LookRotation(dir), 10f * dt);
    }

    void Animate(bool moving, float dt)
    {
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
        switch (kind)
        {
            case EnemyKind.AlphaWolf:
                if (specialCount % 2 == 1 && CountAdds() < 3)
                {
                    Sfx.Play(Sfx.Hurt, 0.6f);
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
                if (specialCount % 3 == 0) BeginSlam(4.5f, 1.1f, 4f);
                else { Volley(to, 5, 40f, 12f, 12f); specialCd = 3.5f; }
                break;
            case EnemyKind.FrostStalker:
                if (specialCount % 3 == 0) { Volley(to, 7, 70f, 10f, 14f); specialCd = 3.5f; }
                else BeginDash(to, 0.8f, 13f, 5f);
                break;
        }
    }

    int CountAdds()
    {
        int n = 0;
        foreach (var e in All) if (!e.boss && e.zone == zone && e.angry) n++;
        return n;
    }

    void BeginSlam(float r, float delay, float cd)
    {
        pending = 1; pendingT = delay; specialCd = cd;
        tele = Telegraph.Circle(transform.position, r, delay);
        slamR = r;
    }
    float slamR;

    void BeginDash(Vector3 to, float delay, float len, float cd)
    {
        pending = 2; pendingT = delay; specialCd = cd;
        dashDir = to.sqrMagnitude > 0.01f ? to.normalized : rig.root.forward;
        tele = Telegraph.Line(transform.position, dashDir, len, radius * 2f, delay);
    }

    void Resolve(float dist)
    {
        if (pending == 1)
        {
            G.cam.Shake(0.5f);
            Sfx.Play(Sfx.Build, 0.8f);
            Fx.Burst(transform.position + Vector3.up * 0.2f, kind == EnemyKind.CrystalBrute ? Models.Crystal : new Color(0.6f, 0.5f, 0.4f), 26, 6f);
            if (dist < slamR && !Obstacles.Blocked(transform.position, G.player.transform.position)) G.player.Damage(dmg * 1.4f);
            punch = 1f;
        }
        else if (pending == 2)
        {
            dashT = kind == EnemyKind.FrostStalker ? 0.75f : 0.5f;
            attackCd = 0;
        }
        pending = 0;
    }

    void Volley(Vector3 to, int n, float spread, float spd, float d)
    {
        Vector3 dir = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.forward;
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? 0 : Mathf.Lerp(-spread / 2, spread / 2, i / (float)(n - 1));
            EnemyProjectile.Spawn(transform.position + Vector3.up * 1.2f * scale, Quaternion.Euler(0, a, 0) * dir, spd, d, kind == EnemyKind.FrostStalker ? Models.Ice : Models.Crystal);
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
    void Steal()
    {
        var S = G.S;
        int best = -1, amt = 0;
        for (int tries = 0; tries < 8; tries++)
        {
            int r = Random.Range(0, Data.ResCount);
            if (S.stored[r] <= 0) continue;
            best = r;
            amt = Mathf.Clamp(S.stored[r] / 10, Mathf.Min(3, S.stored[r]), 25);
            break;
        }
        if (best >= 0)
        {
            S.stored[best] -= amt;
            G.Toast($"A raider stole {amt} {Data.ResNames[best]} from your camp!");
            G.raids.OnSteal();
        }
        Fx.Burst(transform.position + Vector3.up, Models.Crystal, 12, 4f);
        Destroy(gameObject);
    }

    // damage --------------------------------------------------------------------
    public void Damage(float d, bool melee, bool crystal)
    {
        if (dying) return;
        if (melee && !crystal) d *= meleeRes;
        if (kind == EnemyKind.Heart && crystal) d *= 1.5f;
        hp -= d;
        punch = 0.6f;
        angry = true;
        if (!boss)
        {
            Vector3 away = transform.position - G.player.transform.position; away.y = 0;
            if (away.sqrMagnitude > 0.01f) knock = away.normalized * (melee ? 7f : 3f);
            if (windup > 0 && melee) windup = 0.25f; // a hit interrupts a little
        }
        Sfx.Play(Sfx.Hit, 0.55f);
        Fx.Burst(transform.position + Vector3.up * 0.8f * scale, IsMutant ? Models.Crystal : new Color(0.85f, 0.25f, 0.2f), boss ? 8 : 5, 3f);
        G.hud.Popup(transform.position + Vector3.up * (scale - 1f), Mathf.RoundToInt(d).ToString(), melee && meleeRes < 1f && !crystal ? new Color(0.7f, 0.7f, 0.7f) : Color.white);
        if (melee && meleeRes < 1f && !crystal) G.hud.ToastOnce("Melee barely hurts mutants - try a bow, gun or crystal weapon!");
        if (hp <= 0) Die();
    }

    void Die()
    {
        if (dying) return;
        dying = true;
        All.Remove(this);
        if (tele != null) Destroy(tele.gameObject);
        float r = Random.value;
        switch (kind)
        {
            case EnemyKind.Wolf:
            case EnemyKind.FrostWolf:
                if (kind == EnemyKind.Wolf) G.GivePart(Item.Sinew, 0.12f, transform.position);
                G.S.items[(int)Item.RawMeat]++;
                G.AddCarried(Res.Fiber, 1, false);
                G.hud.Popup(transform.position, "+1 Raw Meat", new Color(1f, 0.6f, 0.55f));
                break;
            case EnemyKind.Boar:
            case EnemyKind.MutantBoar:
                G.S.items[(int)Item.RawMeat] += 2;
                G.hud.Popup(transform.position, "+2 Raw Meat", new Color(1f, 0.6f, 0.55f));
                break;
            case EnemyKind.Raider:
                if (G.GivePart(Item.SteelPipe, 0.06f, transform.position) || G.GivePart(Item.AxeHead, 0.04f, transform.position)) { }
                else if (r < 0.5f) { G.S.items[(int)Item.CannedFood]++; G.Toast("Raider dropped Canned Food"); }
                else if (r < 0.75f) { G.S.items[(int)Item.Bullet] += 3; G.Toast("Raider dropped 3 Bullets"); }
                G.AddCarried(Res.Scrap, 2, false);
                break;
            case EnemyKind.Crawler:
                if (zone >= 4) G.GivePart(Item.SwordBlade, 0.03f, transform.position);
                if (r < 0.3f) { G.AddCarried(Res.Crystal, 1, false); G.hud.Popup(transform.position, "+1 Crystal", Data.ResColors[4]); }
                break;
            case EnemyKind.Mutant:
                G.AddCarried(Res.Scrap, 2, false);
                if (r < 0.2f) { G.S.items[(int)Item.Bandage]++; G.Toast("Found a Bandage"); }
                break;
        }
        if (boss)
        {
            if (!string.IsNullOrEmpty(bossFlag)) G.SetFlag(bossFlag);
            G.SetFlag("boss_" + kind);
            G.S.coins += 15;
            G.AddStored(Res.Crystal, kind == EnemyKind.AlphaWolf ? 2 : 5);
            if (kind == EnemyKind.AlphaWolf) G.GivePart(Item.Sinew, 1f, transform.position);
            if (kind == EnemyKind.RaiderBoss) G.GivePart(Item.SteelPipe, 1f, transform.position);
            if (kind == EnemyKind.FrostStalker) G.GivePart(Item.SwordBlade, 1f, transform.position);
            G.Toast($"{Data.Enemy(kind).name} defeated! +15 gold, crystal sent to camp");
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

    void DeathAnim(float dt)
    {
        deathT += dt;
        float f = Mathf.Clamp01(deathT * 4f);
        var e = rig.root.localEulerAngles;
        rig.root.localEulerAngles = new Vector3(0, e.y, -85f * f);
        rig.root.localPosition = new Vector3(0, 0.2f * f, 0);
        if (deathT > 0.5f) rig.root.localScale = Vector3.one * scale * Mathf.Clamp01(1f - (deathT - 0.5f) * 3f);
        if (deathT > 0.85f) Destroy(gameObject);
    }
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

    public static void Spawn(Vector3 pos, Vector3 dir, float speed, float dmg, float range, Color c, bool crystal = false)
    {
        var g = Art.P(PrimitiveType.Sphere, GameManager.I.world.Root, pos, Vector3.one * 0.2f, c, false, 1.5f);
        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var p = g.AddComponent<Projectile>();
        p.dir = dir.normalized; p.speed = speed; p.dmg = dmg; p.life = range / speed; p.crystal = crystal;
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
        if (!g.player.dead && (pp - transform.position).magnitude < 0.75f)
        {
            g.player.Damage(dmg);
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
        int z = g.zones.Current;
        if (z < 0) return;
        if (Enemy.ActiveBoss != null && Enemy.ActiveBoss.zone == z) return; // no extra spawns during a boss fight
        bool night = g.dayNight.IsNight;
        int count = 0;
        foreach (var e in Enemy.All) if (e.zone == z && !e.raid && !e.boss) count++;
        int max = (z == 0 ? 3 : z == 1 ? 5 : 6) + (night ? 3 : 0);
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
            if (World.InsideBuilding(p, 1.5f)) continue; // never pop up inside a house
            if (Vector3.Distance(p, g.player.transform.position) < 15f) continue;
            if (World.InBase(p, 6f)) continue;
            if (z == 4 && Vector3.Distance(p, World.HeartCenter) < 14f) continue;
            Enemy.Spawn(k, p, z, nightOnly);
            return;
        }
    }
}
