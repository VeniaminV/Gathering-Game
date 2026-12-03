using System.Collections.Generic;
using UnityEngine;

// raw meat or berries thrown on the ground: nearby animals go eat it instead of chasing you
public class Bait : MonoBehaviour
{
    public static readonly List<Bait> All = new List<Bait>();
    public const float Pull = 16f, Life = 12f;
    public Item item;
    float t;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public static void Throw(Item it, Vector3 pos)
    {
        var g = Art.Node("Bait", GameManager.I.world.Root, new Vector3(pos.x, 0, pos.z));
        if (it == Item.RawMeat)
        {
            Art.P(PrimitiveType.Sphere, g, new Vector3(0, 0.12f, 0), new Vector3(0.4f, 0.2f, 0.3f), Art.Hex("#C0504D"));
            Art.P(PrimitiveType.Cylinder, g, new Vector3(0.18f, 0.12f, 0), new Vector3(0.06f, 0.12f, 0.06f), new Vector3(0, 0, 90), Art.Hex("#F2E8D8"));
        }
        else
            for (int i = 0; i < 5; i++)
                Art.P(PrimitiveType.Sphere, g, new Vector3(Mathf.Sin(i * 1.3f) * 0.12f, 0.07f, Mathf.Cos(i * 1.3f) * 0.12f), Vector3.one * 0.12f, Art.Hex("#D6304A"));
        g.gameObject.AddComponent<Bait>().item = it;
        Fx.Burst(g.position + Vector3.up * 0.2f, new Color(0.8f, 0.3f, 0.3f), 6, 2f);
    }

    // wolves only care about meat, boars eat anything. bosses, raiders and crystal things ignore bait.
    public static Bait For(Enemy e)
    {
        bool meatEater = e.kind == EnemyKind.Wolf || e.kind == EnemyKind.FrostWolf;
        bool anything = e.kind == EnemyKind.Boar || e.kind == EnemyKind.MutantBoar;
        if (e.boss || e.raid || (!meatEater && !anything)) return null;
        Bait best = null;
        float bd = Pull;
        foreach (var b in All)
        {
            if (meatEater && b.item != Item.RawMeat) continue;
            float d = Vector3.Distance(b.transform.position, e.transform.position);
            if (d < bd) { bd = d; best = b; }
        }
        return best;
    }

    void Update()
    {
        if (GameManager.I.Blocked) return;
        t += Time.deltaTime;
        transform.localScale = Vector3.one * Mathf.Clamp01((Life - t) / 2f + 0.3f);
        if (t > Life) Destroy(gameObject);
    }
}
