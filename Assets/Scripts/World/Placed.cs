using System.Collections.Generic;
using UnityEngine;

// something the player built from the Build menu (fence, wall, turret, bench...).
// it has health (raiders attack it), and it can be demolished for 80% of its cost back.
public class Placed : MonoBehaviour
{
    public static readonly List<Placed> All = new List<Placed>();
    public const float Refund = 0.8f;
    public DecorSave save;
    public float hp, maxHp, shake;

    public int Type => save.type;
    public Vector3 Pos => new Vector3(save.x, 0, save.z);
    public float Radius => Data.DecorRadius[save.type];
    public string Title => Data.DecorNames[save.type];

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void Init(DecorSave d)
    {
        save = d;
        maxHp = Data.DecorHp[d.type];
        hp = d.hp > 0 ? Mathf.Min(d.hp, maxHp) : maxHp;
    }

    public static int[] RefundFor(int type)
    {
        var c = Data.DecorCosts[type];
        var r = new int[c.Length];
        for (int i = 0; i < c.Length; i++) r[i] = Mathf.FloorToInt(c[i] * Refund);
        return r;
    }

    public void Damage(float d)
    {
        if (hp <= 0) return;
        hp -= d;
        save.hp = hp;
        shake = 0.25f;
        if (hp > 0) return;
        var g = GameManager.I;
        Fx.Burst(Pos + Vector3.up * 0.6f, Models.Wood, 18, 4f);
        Sfx.Play(Sfx.Hit, 0.6f);
        g.Toast($"Your {Title} was destroyed!");
        g.raids.OnStructureLost();
        Remove();
    }

    public void Demolish()
    {
        var g = GameManager.I;
        var r = RefundFor(save.type);
        for (int i = 0; i < r.Length; i++) if (r[i] > 0) g.AddStored((Res)i, r[i]);
        Fx.Burst(Pos + Vector3.up * 0.5f, new Color(0.8f, 0.7f, 0.5f), 16, 3.5f);
        Sfx.Play(Sfx.Build, 0.5f);
        g.Toast($"{Title} taken down. Got back {Data.CostText(r)}");
        g.S.AddStat("demolished");
        Remove();
    }

    void Remove()
    {
        GameManager.I.S.decor.Remove(save);
        Destroy(gameObject);
    }

    void Update()
    {
        if (shake <= 0) return;
        shake -= Time.deltaTime;
        // the container sits at the world origin, so jiggling it jiggles the whole model
        var o = Random.insideUnitSphere * 0.05f * Mathf.Max(0, shake / 0.25f);
        transform.localPosition = shake > 0 ? new Vector3(o.x, 0, o.z) : Vector3.zero;
    }
}
