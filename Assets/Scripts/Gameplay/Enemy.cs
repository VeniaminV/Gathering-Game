using System.Collections.Generic;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    public static readonly List<Enemy> All = new List<Enemy>();

    public EnemyKind kind;
    public float hp, maxHp, dmg, speed, aggro, meleeRes = 1f, radius = 0.6f;
    public int zone;
    public bool nightOnly;

    Models.Rig rig;
    Vector3 home, wanderTarget;
    float attackCd, wanderT, punch, animT;
    bool angry;

    GameManager G => GameManager.I;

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
        switch (k)
        {
            case EnemyKind.Wolf:
                e.Stats(30, 7, 4.2f, 8, 1f);
                e.rig = Models.Animal(go.transform, Art.Hex("#8A8F96"), Art.Hex("#5A5F66"), false, 0);
                break;
            case EnemyKind.Boar:
                e.Stats(45, 10, 3.6f, 6, 1f);
                e.rig = Models.Animal(go.transform, Art.Hex("#7A5236"), Art.Hex("#4E3322"), true, 0);
                break;
            case EnemyKind.MutantBoar:
                e.Stats(70, 14, 4f, 9, 0.7f);
                e.rig = Models.Animal(go.transform, Art.Hex("#6A4A6E"), Art.Hex("#3E2A44"), true, 2f);
                break;
            case EnemyKind.Raider:
                e.Stats(50, 10, 3.4f, 10, 1f);
                e.rig = Models.Character(go.transform, Models.Skins[1], Art.Hex("#3A3A3A"), Art.Hex("#2A2A2A"), Art.Hex("#B03030"));
                break;
            default:
                e.Stats(70, 13, 3f, 11, 0.4f);
                e.rig = Models.Character(go.transform, Art.Hex("#9C8FB5"), Art.Hex("#4A3F5C"), Art.Hex("#2E2638"), Art.Hex("#6B3FA0"), 1.15f, 2.5f);
                Art.P(PrimitiveType.Cube, e.rig.root, new Vector3(0.25f, 1.1f, -0.1f), new Vector3(0.15f, 0.4f, 0.15f), new Vector3(20, 30, 10), Models.Crystal, false, 2.5f);
                Art.P(PrimitiveType.Cube, e.rig.root, new Vector3(-0.3f, 0.8f, 0.05f), new Vector3(0.12f, 0.3f, 0.12f), new Vector3(-20, 10, -30), Models.Crystal, false, 2.5f);
                break;
        }
        e.radius = k == EnemyKind.Wolf ? 0.6f : 0.7f;
        return e;
    }

    void Stats(float h, float d, float s, float a, float mr)
    {
        hp = maxHp = h; dmg = d; speed = s; aggro = a; meleeRes = mr;
    }

    public bool IsMutant => kind == EnemyKind.Mutant || kind == EnemyKind.MutantBoar;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        if (G.Blocked) return;
        float dt = Time.deltaTime;
        animT += dt;
        attackCd -= dt;
        var p = G.player;
        Vector3 to = p.transform.position - transform.position; to.y = 0;
        float dist = to.magnitude;
        float range = (angry ? aggro * 2f : aggro) * (G.dayNight.IsNight ? 1.4f : 1f);
        bool chase = !p.dead && dist < range && !World.InBase(p.transform.position) && World.ZoneAt(p.transform.position.z) == zone;

        Vector3 vel = Vector3.zero;
        if (chase)
        {
            if (dist > 1.3f + radius) vel = to.normalized * speed;
            else if (attackCd <= 0)
            {
                attackCd = 1.2f;
                punch = 1f;
                p.Damage(dmg);
            }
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
            else vel = w.normalized * speed * 0.35f;
        }

        Vector3 np = World.ClampToZone(transform.position + vel * dt, zone);
        if (World.InBase(np, 1f)) np = transform.position + (np - World.BaseCenter).normalized * 0.1f;
        np.y = 0;
        transform.position = np;
        Vector3 face = chase ? to : vel;
        if (face.sqrMagnitude > 0.001f) rig.root.rotation = Quaternion.Slerp(rig.root.rotation, Quaternion.LookRotation(face), 10f * dt);

        float sw = vel.sqrMagnitude > 0.1f ? Mathf.Sin(animT * 14f) * 30f : 0f;
        rig.legL.localEulerAngles = new Vector3(sw, 0, 0);
        rig.legR.localEulerAngles = new Vector3(-sw, 0, 0);
        if (rig.armR != null) rig.armR.localEulerAngles = new Vector3(punch > 0 ? -120f * punch : -sw, 0, 0);
        if (rig.armL != null) rig.armL.localEulerAngles = new Vector3(sw, 0, 0);
        punch = Mathf.Max(0, punch - dt * 3f);
        rig.root.localScale = Vector3.one * (1f + punch * 0.1f) * (kind == EnemyKind.Mutant ? 1.15f : 1f);

        if (nightOnly && !G.dayNight.IsNight && dist > 14f) Destroy(gameObject);
    }

    public void Damage(float d, bool melee, bool crystal)
    {
        if (melee && !crystal) d *= meleeRes;
        hp -= d;
        punch = 0.6f;
        Sfx.Play(Sfx.Hit, 0.55f);
        Fx.Burst(transform.position + Vector3.up * 0.8f, IsMutant ? Models.Crystal : new Color(0.85f, 0.25f, 0.2f), 5, 3f);
        angry = true;
        G.hud.Popup(transform.position, Mathf.RoundToInt(d).ToString(), melee && meleeRes < 1f && !crystal ? new Color(0.7f, 0.7f, 0.7f) : Color.white);
        if (melee && meleeRes < 1f && !crystal) G.hud.ToastOnce("Melee barely hurts mutants - try a bow or gun!");
        if (hp <= 0) Die();
    }

    void Die()
    {
        float r = Random.value;
        switch (kind)
        {
            case EnemyKind.Wolf:
            case EnemyKind.Boar:
            case EnemyKind.MutantBoar:
                G.AddCarried(Res.Fiber, 2, false);
                G.hud.Popup(transform.position, "+2 Fiber", Data.ResColors[(int)Res.Fiber]);
                break;
            case EnemyKind.Raider:
                if (r < 0.5f) { G.S.items[(int)Item.CannedFood]++; G.Toast("Raider dropped Canned Food"); }
                else if (r < 0.75f) { G.S.items[(int)Item.Bullet] += 3; G.Toast("Raider dropped 3 Bullets"); }
                G.AddCarried(Res.Scrap, 2, false);
                break;
            default:
                G.AddCarried(Res.Scrap, 2, false);
                if (r < 0.2f) { G.S.items[(int)Item.Bandage]++; G.Toast("Found a Bandage"); }
                break;
        }
        G.OnEnemyKilled(kind);
        Fx.Burst(transform.position + Vector3.up * 0.6f, IsMutant ? Models.Crystal : new Color(0.75f, 0.72f, 0.68f), 16, 4.5f);
        Destroy(gameObject);
    }
}

public class Projectile : MonoBehaviour
{
    Vector3 dir;
    float speed, dmg, life;

    public static void Spawn(Vector3 pos, Vector3 dir, float speed, float dmg, float range, Color c)
    {
        var g = Art.P(PrimitiveType.Sphere, GameManager.I.world.Root, pos, Vector3.one * 0.2f, c, false, 1.5f);
        var p = g.AddComponent<Projectile>();
        p.dir = dir.normalized; p.speed = speed; p.dmg = dmg; p.life = range / speed;
    }

    void Update()
    {
        if (GameManager.I.Blocked) return;
        float step = speed * Time.deltaTime;
        Vector3 a = transform.position, b = a + dir * step;
        foreach (var e in Enemy.All)
        {
            Vector3 ep = e.transform.position + Vector3.up * 0.7f;
            Vector3 ab = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(ep - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            Vector3 closest = a + ab * t;
            closest.y = ep.y;
            if ((closest - ep).magnitude < e.radius + 0.2f)
            {
                e.Damage(dmg, false, false);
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
        bool night = g.dayNight.IsNight;
        int count = 0;
        foreach (var e in Enemy.All) if (e.zone == z) count++;
        int max = (z == 0 ? 3 : z == 1 ? 5 : 6) + (night ? 3 : 0);
        if (count >= max) return;

        EnemyKind k;
        bool nightOnly = false;
        if (night && Random.value < 0.6f)
        {
            k = z == 1 && Random.value < 0.5f ? EnemyKind.MutantBoar : EnemyKind.Mutant;
            nightOnly = true;
        }
        else if (z == 0) k = EnemyKind.Wolf;
        else if (z == 1) k = Random.value < 0.6f ? EnemyKind.Wolf : EnemyKind.Boar;
        else k = Random.value < 0.65f ? EnemyKind.Raider : EnemyKind.Mutant;

        for (int tries = 0; tries < 10; tries++)
        {
            Vector3 p = World.RandomInZone(z);
            if (Vector3.Distance(p, g.player.transform.position) < 15f) continue;
            if (World.InBase(p, 6f)) continue;
            Enemy.Spawn(k, p, z, nightOnly);
            return;
        }
    }
}
