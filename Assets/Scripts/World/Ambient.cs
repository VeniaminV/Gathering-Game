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

// v0.44: the coast's waves. Foam lines wash up the beach and slide back, a pale sheet of water behind them
public class Surf : MonoBehaviour
{
    Transform[] foam, wash;
    float[] phase, period;
    float shore;

    public void Build(float xa, float xb, float shoreZ)
    {
        shore = shoreZ;
        int n = Mathf.CeilToInt((xb - xa) / 9f);
        foam = new Transform[n]; wash = new Transform[n]; phase = new float[n]; period = new float[n];
        var r = new System.Random(4242);
        for (int i = 0; i < n; i++)
        {
            float x = xa + (i + 0.5f) * (xb - xa) / n, w = (xb - xa) / n + 1.6f;
            wash[i] = Art.P(PrimitiveType.Cube, transform, new Vector3(x, 0.045f, shore), new Vector3(w, 0.01f, 1f), new Color(0.78f, 0.92f, 0.94f)).transform;
            foam[i] = Art.P(PrimitiveType.Cube, transform, new Vector3(x, 0.055f, shore), new Vector3(w * 0.96f, 0.012f, 0.4f), new Color(0.97f, 0.99f, 1f)).transform;
            foreach (var t in new[] { wash[i], foam[i] }) t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            phase[i] = (float)r.NextDouble() * 6.28f; period[i] = 5.5f + (float)r.NextDouble() * 2.5f;
        }
        Tick(0f);
    }

    void Update() { Tick(Time.time); }

    void Tick(float t)
    {
        if (foam == null) return;
        for (int i = 0; i < foam.Length; i++)
        {
            float s = Mathf.Sin(t * 6.28f / period[i] + phase[i]);
            float up = (s + 1f) * 0.5f;                    // 0 = out at the water's edge, 1 = as far up the sand as it gets
            float edge = shore + 0.8f, reach = edge - up * 2.4f;
            var fp = foam[i].localPosition; fp.z = reach; foam[i].localPosition = fp;
            var fs = foam[i].localScale; fs.z = 0.22f + 0.28f * up; foam[i].localScale = fs;
            var wp = wash[i].localPosition; wp.z = (edge + reach) / 2f; wash[i].localPosition = wp;
            var ws = wash[i].localScale; ws.z = Mathf.Max(0.05f, edge - reach); wash[i].localScale = ws;
        }
    }
}

// lighter rows of water rolling in toward the beach, swelling up and flattening out as they come
public class Swell : MonoBehaviour
{
    Transform[] rows;
    float[] t0, speed, width;
    float xa, xb, shore;
    System.Random r;
    const float From = 34f, To = 2.5f;

    public void Build(float xFrom, float xTo, float shoreZ)
    {
        xa = xFrom; xb = xTo; shore = shoreZ;
        r = new System.Random(5151);
        int n = 12;
        rows = new Transform[n]; t0 = new float[n]; speed = new float[n]; width = new float[n];
        for (int i = 0; i < n; i++)
        {
            rows[i] = Art.P(PrimitiveType.Cube, transform, new Vector3(0, -0.012f, shore + From), new Vector3(10f, 0.01f, 0.5f), new Color(0.5f, 0.74f, 0.88f)).transform;
            rows[i].GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Reset(i, -(float)r.NextDouble());
        }
        Tick(0f);
    }

    void Reset(int i, float progress)
    {
        speed[i] = 0.07f + (float)r.NextDouble() * 0.04f;   // a row takes 9-14 s to come in
        width[i] = 14f + (float)r.NextDouble() * 26f;
        t0[i] = progress;
        var p = rows[i].localPosition; p.x = Mathf.Lerp(xa + width[i] / 2, xb - width[i] / 2, (float)r.NextDouble()); rows[i].localPosition = p;
    }

    void Update() { Tick(Time.deltaTime); }

    void Tick(float dt)
    {
        if (rows == null) return;
        for (int i = 0; i < rows.Length; i++)
        {
            t0[i] += dt * speed[i];
            if (t0[i] >= 1f) Reset(i, 0f);
            float k = Mathf.Clamp01(t0[i]);
            var p = rows[i].localPosition; p.z = shore + Mathf.Lerp(From, To, k); rows[i].localPosition = p;
            float swell = Mathf.Sin(k * Mathf.PI);
            rows[i].localScale = new Vector3(width[i] * (0.6f + 0.4f * swell), 0.01f, 0.05f + 0.7f * swell);
        }
    }
}

// floats on the water: up and down, rocking a little
public class Bob : MonoBehaviour
{
    public float phase, amp = 0.12f, speed = 1.6f;
    Vector3 basePos; bool started;
    void Update()
    {
        if (!started) { basePos = transform.localPosition; started = true; }
        float t = Time.time * speed + phase;
        transform.localPosition = basePos + Vector3.up * (Mathf.Sin(t) * amp);
        transform.localEulerAngles = new Vector3(Mathf.Sin(t * 0.8f) * 8f, 0, Mathf.Cos(t * 0.7f) * 8f);
    }
}

// a gull wheeling over the beach: glides in a circle, flaps now and then; roosts (hidden) at night
public class Gull : MonoBehaviour
{
    Transform body, wl, wr;
    Vector3 center; float radius, ang, flapT, flapLeft;
    bool hidden;

    public static void Spawn(Transform parent, Vector3 center, float radius, float start)
    {
        var t = Art.Node("Gull", parent, center);
        var g = t.gameObject.AddComponent<Gull>();
        g.center = center; g.radius = radius; g.ang = start;
        g.body = Art.Node("body", t, Vector3.zero);
        Art.P(PrimitiveType.Cube, g.body, Vector3.zero, new Vector3(0.14f, 0.12f, 0.5f), Color.white);
        Art.P(PrimitiveType.Cube, g.body, new Vector3(0, 0.02f, 0.28f), new Vector3(0.05f, 0.04f, 0.1f), new Color(0.95f, 0.75f, 0.2f));
        g.wl = Art.Node("wl", g.body, new Vector3(-0.07f, 0.03f, 0));
        Art.P(PrimitiveType.Cube, g.wl, new Vector3(-0.32f, 0, 0), new Vector3(0.64f, 0.02f, 0.2f), new Color(0.82f, 0.84f, 0.86f));
        g.wr = Art.Node("wr", g.body, new Vector3(0.07f, 0.03f, 0));
        Art.P(PrimitiveType.Cube, g.wr, new Vector3(0.32f, 0, 0), new Vector3(0.64f, 0.02f, 0.2f), new Color(0.82f, 0.84f, 0.86f));
    }

    void Update()
    {
        var gm = GameManager.I;
        bool night = gm != null && gm.dayNight != null && gm.dayNight.IsNight;
        if (night != hidden) { hidden = night; body.gameObject.SetActive(!night); }
        if (night) return;
        float dt = Time.deltaTime;
        ang += dt * 4.5f / Mathf.Max(3f, radius);
        var p = center + new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang * 0.7f) * 0.8f, Mathf.Sin(ang) * radius);
        var v = p - transform.position;
        transform.position = p;
        if (v.sqrMagnitude > 1e-6f) body.rotation = Quaternion.LookRotation(v.normalized) * Quaternion.Euler(0, 0, -18f);
        flapT -= dt;
        if (flapT <= 0) { flapLeft = 1.2f; flapT = 3f + Mathf.Abs(Mathf.Sin(ang * 13f)) * 4f; }
        flapLeft -= dt;
        float a = flapLeft > 0 ? Mathf.Sin(Time.time * 14f) * 35f : 6f;
        wl.localEulerAngles = new Vector3(0, 0, a);
        wr.localEulerAngles = new Vector3(0, 0, -a);
    }
}
