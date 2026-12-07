using System.Collections.Generic;
using UnityEngine;

// v0.31: a den - a spot in a zone where a pack (wolves, raiders, crawlers...) stays put guarding a hoard.
// They leave you alone until you come close, then the whole pack comes for you. Clear them and the hoard
// (better loot than a normal crate) is yours; they move back in two nights later.
public class Den : MonoBehaviour
{
    public const int BackAfterNights = 2;
    public static readonly List<Den> All = new List<Den>();
    public string id, title;
    public int zone;
    public float radius = 6f;
    public EnemyKind[] pack;
    readonly List<Enemy> guards = new List<Enemy>();
    float checkT;
    bool spawned;

    GameManager G => GameManager.I;
    string Key => "den_" + id;
    public int Alive { get { int n = 0; foreach (var e in guards) if (e != null && Enemy.All.Contains(e) && !e.Dying) n++; return n; } }
    public int killed; // by you (a pack that just vanished, say on a reload, doesn't count as cleared)
    public bool Cleared => G.S.caches.Exists(k => k.k == Key) && G.S.nights < G.S.Get(G.S.caches, Key) + BackAfterNights;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        if (G == null || G.player == null || G.Blocked) return;
        checkT -= Time.deltaTime;
        if (checkT > 0) return;
        checkT = 1f;
        float d = Vector3.Distance(G.player.transform.position, transform.position);
        if (spawned && Alive == 0 && killed < pack.Length) { spawned = false; guards.Clear(); }
        if (spawned && Alive == 0)
        {
            // the pack is gone: remember when, so it comes back later
            spawned = false;
            guards.Clear();
            G.S.Set(G.S.caches, Key, G.S.nights);
            G.S.AddStat("dens");
            G.Toast($"{title} cleared! Grab the hoard.");
            return;
        }
        if (!spawned && !Cleared && G.S.zonesUnlocked > zone && d < 50f && d > radius + 10f) Spawn();
    }

    public void Spawn()
    {
        guards.Clear();
        killed = 0;
        for (int i = 0; i < pack.Length; i++)
        {
            float a = i * Mathf.PI * 2f / pack.Length;
            var p = Obstacles.Resolve(transform.position + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius * 0.5f, 0.7f);
            var e = Enemy.Spawn(pack[i], p, zone, false);
            e.Guard(this, transform.position, radius);
            guards.Add(e);
        }
        spawned = true;
    }
}
