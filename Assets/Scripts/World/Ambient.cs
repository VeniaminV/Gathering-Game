using UnityEngine;

// soft smoke puffs from a chimney (a small pool of spheres that rise, swell and shrink)
public class Smoke : MonoBehaviour
{
    Transform[] puffs;
    float[] age;
    public float size = 1f;
    const float Life = 3.2f;
    static readonly Color C = new Color(0.86f, 0.85f, 0.83f);

    void Start()
    {
        puffs = new Transform[6];
        age = new float[6];
        for (int i = 0; i < puffs.Length; i++)
        {
            var g = Art.P(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.zero, C);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            puffs[i] = g.transform;
            age[i] = Life * i / puffs.Length; // already going when you arrive
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = 0; i < puffs.Length; i++)
        {
            age[i] += dt;
            if (age[i] > Life) age[i] -= Life;
            float k = age[i] / Life;
            float size = Mathf.Sin(k * Mathf.PI) * (0.35f + k * 0.5f);
            puffs[i].localPosition = new Vector3(Mathf.Sin(k * 3f + i) * 0.15f + k * 0.6f, k * 2.4f, k * 0.3f);
            puffs[i].localScale = Vector3.one * (size * this.size);
        }
    }
}

// little butterflies that flutter around flowers during the day
public class Butterfly : MonoBehaviour
{
    Transform body, wl, wr;
    Vector3 anchor, target;
    float flap, wait;
    bool hidden;

    public static void Spawn(Transform parent, Vector3 pos, Color c)
    {
        var t = Art.Node("Butterfly", parent, pos + Vector3.up * 0.8f);
        var b = t.gameObject.AddComponent<Butterfly>();
        b.anchor = pos;
        b.target = pos + Vector3.up * 0.8f;
        b.body = Art.Node("body", t, Vector3.zero);
        Art.P(PrimitiveType.Cube, b.body, Vector3.zero, new Vector3(0.03f, 0.03f, 0.16f), new Color(0.15f, 0.12f, 0.1f));
        b.wl = Art.Node("wl", b.body, new Vector3(-0.015f, 0, 0));
        Art.P(PrimitiveType.Cube, b.wl, new Vector3(-0.09f, 0, 0.01f), new Vector3(0.18f, 0.01f, 0.16f), c);
        b.wr = Art.Node("wr", b.body, new Vector3(0.015f, 0, 0));
        Art.P(PrimitiveType.Cube, b.wr, new Vector3(0.09f, 0, 0.01f), new Vector3(0.18f, 0.01f, 0.16f), c);
        foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        var g = GameManager.I;
        bool night = g != null && g.dayNight != null && g.dayNight.IsNight;
        if (night != hidden) { hidden = night; body.gameObject.SetActive(!night); }
        if (night) return;
        float dt = Time.deltaTime;
        flap += dt * 22f;
        float a = Mathf.Sin(flap) * 55f;
        wl.localEulerAngles = new Vector3(0, 0, a);
        wr.localEulerAngles = new Vector3(0, 0, -a);
        Vector3 to = target - transform.position;
        if (to.magnitude < 0.2f)
        {
            wait -= dt;
            if (wait <= 0)
            {
                target = anchor + new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(0.4f, 1.5f), Random.Range(-2.5f, 2.5f));
                wait = Random.Range(0.2f, 1.5f);
            }
            return;
        }
        Vector3 v = to.normalized * 1.3f + new Vector3(0, Mathf.Sin(flap * 0.3f) * 0.6f, 0);
        transform.position += v * dt;
        if (v.sqrMagnitude > 0.01f) body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(new Vector3(v.x, 0, v.z) + Vector3.forward * 0.001f), 6f * dt);
    }
}
