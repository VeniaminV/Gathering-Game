using System.Collections.Generic;
using UnityEngine;

// ambient particles around the camera: snow in the north, crystal motes in the hollow, fireflies on summer nights
public class Weather : MonoBehaviour
{
    class Flake { public Transform t; public Vector3 vel; public float life; }
    readonly List<Flake> pool = new List<Flake>();
    Transform root;
    int mode = -1;

    GameManager G => GameManager.I;

    void Start()
    {
        root = new GameObject("Weather").transform;
        root.SetParent(G.world.Root);
    }

    int Wanted()
    {
        if (World.InCave(G.player.transform.position)) return 0;
        int z = G.zones.Current;
        if (z == 3) return 1;                         // snow
        if (z == 4) return 2;                         // crystal motes
        var c = G.climate;
        if (c != null && c.Raining) return 4;          // rain (and storms)
        if (c != null && c.Now == Climate.Sky.Snow) return 1;
        if (G.dayNight.IsNight && z <= 1 && (c == null || c.Season != 3)) return 3; // fireflies (not in winter)
        return 0;
    }

    void Update()
    {
        if (G.player == null || root == null) return;
        int want = Wanted();
        if (want != mode) Rebuild(want);
        if (mode == 0) return;
        float dt = Time.deltaTime;
        Vector3 c = G.player.transform.position;
        foreach (var f in pool)
        {
            f.life -= dt;
            var p = f.t.position + f.vel * dt;
            if (mode == 3) { f.vel += Random.insideUnitSphere * 2f * dt; f.vel = Vector3.ClampMagnitude(f.vel, 0.8f); }
            if (mode == 2) p.y += Mathf.Sin(Time.time * 2f + f.life) * 0.2f * dt;
            bool reset = f.life <= 0 || p.y < 0 || Mathf.Abs(p.x - c.x) > 18 || Mathf.Abs(p.z - c.z) > 18;
            if (reset) Respawn(f, c);
            else f.t.position = p;
            if (mode == 3) f.t.localScale = Vector3.one * 0.12f * (0.5f + 0.5f * Mathf.Sin(Time.time * 4f + f.life * 3f));
        }
    }

    void Rebuild(int m)
    {
        mode = m;
        foreach (var f in pool) if (f.t != null) Destroy(f.t.gameObject);
        pool.Clear();
        if (m == 0) return;
        int count = Mathf.RoundToInt((m == 1 ? 220 : m == 2 ? 70 : m == 4 ? 260 : 40) * Settings.ParticleMult);
        Color col = m == 1 ? new Color(0.96f, 0.98f, 1f) : m == 2 ? Models.Crystal : m == 4 ? new Color(0.72f, 0.8f, 0.92f) : new Color(1f, 0.92f, 0.45f);
        float glow = m == 1 ? 0.4f : m == 4 ? 0f : 2f;
        var c = G.player.transform.position;
        for (int i = 0; i < count; i++)
        {
            var go = Art.P(m == 1 || m == 4 ? PrimitiveType.Cube : PrimitiveType.Sphere, root, Vector3.zero, m == 4 ? new Vector3(0.025f, 0.5f, 0.025f) : Vector3.one * (m == 1 ? 0.08f : 0.12f), col, false, glow);
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var f = new Flake { t = go.transform };
            Respawn(f, c);
            f.t.position += Vector3.up * Random.Range(-6f, 0f);
            pool.Add(f);
        }
    }

    void Respawn(Flake f, Vector3 c)
    {
        switch (mode)
        {
            case 1:
                f.t.position = c + new Vector3(Random.Range(-17f, 17f), Random.Range(8f, 12f), Random.Range(-14f, 17f));
                f.vel = new Vector3(Random.Range(-0.6f, 0.2f), Random.Range(-2.2f, -1.4f), 0);
                f.life = 10f;
                break;
            case 4:
                f.t.position = c + new Vector3(Random.Range(-17f, 17f), Random.Range(7f, 11f), Random.Range(-14f, 17f));
                f.vel = new Vector3(-0.8f, Random.Range(-16f, -13f), 0);
                f.life = 2f;
                break;
            case 2:
                f.t.position = c + new Vector3(Random.Range(-16f, 16f), Random.Range(0.3f, 4f), Random.Range(-12f, 16f));
                f.vel = new Vector3(0, Random.Range(0.15f, 0.5f), 0);
                f.life = Random.Range(4f, 9f);
                break;
            default:
                f.t.position = c + new Vector3(Random.Range(-15f, 15f), Random.Range(0.4f, 2.5f), Random.Range(-12f, 15f));
                f.vel = Random.insideUnitSphere * 0.5f;
                f.life = Random.Range(5f, 10f);
                break;
        }
    }
}
