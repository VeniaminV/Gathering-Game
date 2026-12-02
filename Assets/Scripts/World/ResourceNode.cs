using System.Collections.Generic;
using UnityEngine;

public class ResourceNode : MonoBehaviour
{
    public static readonly List<ResourceNode> All = new List<ResourceNode>();

    public Res res;
    public bool berries;
    public int zone;
    public float radius = 0.8f;
    public int maxAmount = 8, amount;
    public float respawnTime = 45f;

    Transform vis;
    Collider[] cols;
    Vector3 baseScale;
    float respawnAt, wobble, grow = 1f;

    public bool Active => amount > 0;

    public void Init(Res r, int amt, int z, Transform visual, float rad, bool berry)
    {
        res = r; maxAmount = amount = amt; zone = z; vis = visual; radius = rad; berries = berry;
        baseScale = vis.localScale;
        cols = GetComponentsInChildren<Collider>();
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void Hit()
    {
        if (amount <= 0) return;
        amount--;
        wobble = 1f;
        if (amount > 0) return;
        vis.gameObject.SetActive(false);
        foreach (var c in cols) c.enabled = false;
        respawnAt = Time.time + respawnTime;
    }

    void Update()
    {
        if (!Active && Time.time >= respawnAt)
        {
            amount = maxAmount;
            vis.gameObject.SetActive(true);
            foreach (var c in cols) c.enabled = true;
            grow = 0f;
        }
        if (grow < 1f)
        {
            grow = Mathf.Min(1f, grow + Time.deltaTime * 2f);
            float g = 1f + 2.7f * Mathf.Pow(grow - 1f, 3) + 1.7f * Mathf.Pow(grow - 1f, 2); // ease out back
            vis.localScale = baseScale * g;
        }
        if (wobble > 0)
        {
            wobble = Mathf.Max(0, wobble - Time.deltaTime * 4f);
            float k = 1f + Mathf.Sin(wobble * 20f) * 0.08f * wobble;
            vis.localScale = new Vector3(baseScale.x * k, baseScale.y / k, baseScale.z * k);
        }
    }

    public static ResourceNode Nearest(Vector3 p, Res r, int maxZone)
    {
        ResourceNode best = null;
        float bd = float.MaxValue;
        foreach (var n in All)
        {
            if (n.res != r || n.berries || !n.Active || n.zone > maxZone) continue;
            float d = (n.transform.position - p).sqrMagnitude;
            if (d < bd) { bd = d; best = n; }
        }
        return best;
    }
}
