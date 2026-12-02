using UnityEngine;

// tiny cube particles: chips when you gather, sparks when you hit, dust when you build
public class Fx : MonoBehaviour
{
    Vector3 vel, baseScale, spin;
    float life, max;

    public static void Burst(Vector3 pos, Color c, int n, float speed)
    {
        var g = GameManager.I;
        if (g == null || g.world == null || g.world.Root == null) return;
        n = Mathf.Max(1, Mathf.RoundToInt(n * Settings.ParticleMult));
        for (int i = 0; i < n; i++)
        {
            float sz = Random.Range(0.08f, 0.2f);
            var go = Art.P(PrimitiveType.Cube, g.world.Root, pos, Vector3.one * sz, c);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.rotation = Random.rotation;
            var f = go.AddComponent<Fx>();
            f.vel = Random.insideUnitSphere * speed + Vector3.up * speed * 0.9f;
            f.spin = Random.insideUnitSphere * 720f;
            f.life = f.max = Random.Range(0.4f, 0.8f);
            f.baseScale = go.transform.localScale;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        vel += Vector3.down * 14f * dt;
        var p = transform.position + vel * dt;
        if (p.y < 0.05f) { p.y = 0.05f; vel *= 0.5f; vel.y = Mathf.Abs(vel.y) * 0.3f; }
        transform.position = p;
        transform.Rotate(spin * dt);
        life -= dt;
        transform.localScale = baseScale * Mathf.Clamp01(life / max * 1.6f);
        if (life <= 0) Destroy(gameObject);
    }
}
