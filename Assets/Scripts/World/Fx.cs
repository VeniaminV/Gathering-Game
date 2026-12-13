using UnityEngine;

// v0.43: randomness for looks only (particles, sound pitch, popups), kept apart from UnityEngine.Random so adding or
// changing an effect never shifts the rolls that decide loot, drops and enemy choices
public static class Cosmetic
{
    static readonly System.Random r = new System.Random(4242);
    public static float Value => (float)r.NextDouble();
    public static float Range(float a, float b) => a + (b - a) * (float)r.NextDouble();
    public static Vector3 InsideUnitSphere
    {
        get
        {
            for (int i = 0; i < 12; i++)
            {
                var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f));
                if (v.sqrMagnitude <= 1f) return v;
            }
            return Vector3.zero;
        }
    }
    public static Quaternion Rotation => Quaternion.Euler(Range(0f, 360f), Range(0f, 360f), Range(0f, 360f));
}

// tiny cube particles: chips when you gather, sparks when you hit, dust when you build
public class Fx : MonoBehaviour
{
    Vector3 vel, baseScale, spin;
    float life, max;
    // v0.43: a chip that flies from what you gathered into your backpack
    Transform flyTo;
    Vector3 flyFrom;
    float flyT, flyDur;

    public static void Burst(Vector3 pos, Color c, int n, float speed)
    {
        var g = GameManager.I;
        if (g == null || g.world == null || g.world.Root == null) return;
        n = Mathf.Max(1, Mathf.RoundToInt(n * Settings.ParticleMult));
        for (int i = 0; i < n; i++)
        {
            float sz = Cosmetic.Range(0.08f, 0.2f);
            var go = Art.P(PrimitiveType.Cube, g.world.Root, pos, Vector3.one * sz, c);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.rotation = Cosmetic.Rotation;
            var f = go.AddComponent<Fx>();
            f.vel = Cosmetic.InsideUnitSphere * speed + Vector3.up * speed * 0.9f;
            f.spin = Cosmetic.InsideUnitSphere * 720f;
            f.life = f.max = Cosmetic.Range(0.4f, 0.8f);
            f.baseScale = go.transform.localScale;
        }
    }

    // a chip in the resource's colour hops from the node to you (chest height) in a little arc
    public static void Fly(Vector3 from, Transform to, Color c)
    {
        var g = GameManager.I;
        if (g == null || g.world == null || g.world.Root == null || to == null || Settings.ParticleMult <= 0.01f) return;
        var go = Art.P(PrimitiveType.Cube, g.world.Root, from, Vector3.one * 0.22f, c);
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        go.transform.rotation = Cosmetic.Rotation;
        var f = go.AddComponent<Fx>();
        f.flyTo = to; f.flyFrom = from; f.flyDur = 0.38f;
        f.spin = Cosmetic.InsideUnitSphere * 540f;
        f.baseScale = go.transform.localScale;
        f.life = f.max = 1f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (flyDur > 0f)
        {
            if (flyTo == null) { Destroy(gameObject); return; }
            flyT += dt / flyDur;
            float t = Mathf.Clamp01(flyT);
            var end = flyTo.position + Vector3.up * 1.0f;
            var p = Vector3.Lerp(flyFrom, end, t * t * (3f - 2f * t)) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.1f;
            transform.position = p;
            transform.Rotate(spin * dt);
            transform.localScale = baseScale * (t < 0.75f ? 1f : Mathf.Lerp(1f, 0.2f, (t - 0.75f) / 0.25f));
            if (flyT >= 1f) Destroy(gameObject);
            return;
        }
        vel += Vector3.down * 14f * dt;
        var q = transform.position + vel * dt;
        if (q.y < 0.05f) { q.y = 0.05f; vel *= 0.5f; vel.y = Mathf.Abs(vel.y) * 0.3f; }
        transform.position = q;
        transform.Rotate(spin * dt);
        life -= dt;
        transform.localScale = baseScale * Mathf.Clamp01(life / max * 1.6f);
        if (life <= 0) Destroy(gameObject);
    }
}
