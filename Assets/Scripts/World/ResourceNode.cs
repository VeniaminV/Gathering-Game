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
    Vector3 baseScale, basePos;
    Quaternion baseRot;
    float respawnAt, wobble, grow = 1f;
    // v0.43: the swing pushes it away from you (a springy lean), and when it runs out it goes with a show:
    // trees topple away from you, rocks and deposits crumble, bushes pop. The logic is done at once (it stops
    // blocking, it's counted as gone); only the picture plays out.
    float lean, leanVel, fall = -1f;
    Vector3 leanAxis = Vector3.right, fallAxis = Vector3.right, fallDir = Vector3.forward;
    public bool Showing => vis != null && vis.gameObject.activeSelf;
    public bool Falling => fall >= 0f;
    public Transform Vis => vis;
    public bool Tree => res == Res.Wood && !berries;
    public bool Bush => berries || res == Res.Fiber;

    public bool Active => amount > 0;

    // stone, scrap and crystal are deposits: once mined out they take in-game days to come back (saved),
    // so you have to go further out. trees, fiber and berries just grow back after a while.
    public int Days => berries ? 0 : res == Res.Gold ? 5 : res == Res.Crystal ? 4 : res == Res.Iron || res == Res.Copper ? 3 : res == Res.Stone || res == Res.Scrap || res == Res.Coal ? 2 : 0;
    public string Key => $"{res}_{Mathf.RoundToInt(transform.position.x * 2)}_{Mathf.RoundToInt(transform.position.z * 2)}";
    GameManager G => GameManager.I;

    public void Init(Res r, int amt, int z, Transform visual, float rad, bool berry)
    {
        res = r; maxAmount = amount = amt; zone = z; vis = visual; radius = rad; berries = berry;
        baseScale = vis.localScale; basePos = vis.localPosition; baseRot = vis.localRotation;
        cols = GetComponentsInChildren<Collider>();
        respawnTime = berries ? 120f : r == Res.Fiber ? 90f : 120f;
        if (Days > 0 && G != null && G.S.depleted.Exists(k => k.k == Key)) Deplete(false);
    }

    void Deplete(bool fresh)
    {
        amount = 0;
        if (fresh) { fall = 0f; wobble = 0f; } // the picture plays out in Update
        else HideVis();
        foreach (var c in cols) c.enabled = false;
        respawnAt = Time.time + respawnTime;
        if (fresh && Days > 0) G.S.Set(G.S.depleted, Key, G.S.nights);
    }

    // how many nights until a mined-out deposit is back (0 = ready)
    public int NightsLeft => Days <= 0 ? 0 : Mathf.Max(0, G.S.Get(G.S.depleted, Key) + Days - G.S.nights);

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void HideVis()
    {
        vis.gameObject.SetActive(false);
        vis.localPosition = basePos; vis.localRotation = baseRot; vis.localScale = baseScale;
        lean = leanVel = 0f; fall = -1f;
    }

    public void Hit() => Hit(transform.position - transform.forward);
    // from: where the blow came from (you)
    public void Hit(Vector3 from)
    {
        if (amount <= 0) return;
        amount--;
        wobble = 1f;
        var away = transform.position - from; away.y = 0;
        if (away.sqrMagnitude < 1e-4f) away = Vector3.forward;
        away = away.normalized;
        fallDir = away;
        // tilt about the horizontal axis across the blow, in the visual's own space
        var axisW = Vector3.Cross(Vector3.up, away);
        leanAxis = vis.parent != null ? vis.parent.InverseTransformDirection(axisW) : axisW;
        fallAxis = leanAxis;
        leanVel += (Tree ? 190f : Bush ? 230f : 80f); // peaks around 7 degrees for a tree, 3 for a rock
        if (amount > 0) return;
        Deplete(true);
    }

    // how the show goes: 0..1 over this many seconds
    float FallTime => Tree ? 1.0f : Bush ? 0.3f : 0.45f;
    void PlayFall(float dt)
    {
        fall += dt / FallTime;
        float t = Mathf.Clamp01(fall);
        if (Tree)
        {
            // tips over slowly, then faster (gravity), a little bounce where it lands, then sinks away
            float tip = Mathf.Clamp01(t / 0.62f);
            float ang = 86f * tip * tip;
            if (t > 0.62f) ang = 86f - Mathf.Sin(Mathf.Clamp01((t - 0.62f) / 0.18f) * Mathf.PI) * 6f;
            vis.localRotation = Quaternion.AngleAxis(ang, fallAxis) * baseRot;
            float sink = Mathf.Clamp01((t - 0.8f) / 0.2f);
            vis.localPosition = basePos + Vector3.down * sink * 0.8f;
            vis.localScale = baseScale * (1f - sink * 0.7f);
            if (fall - dt / FallTime < 0.62f && fall >= 0.62f)
            {
                // the thump where the crown lands
                var land = transform.position + fallDir * Mathf.Max(1.5f, radius * 2.2f) + Vector3.up * 0.3f;
                Fx.Burst(land, new Color(0.45f, 0.62f, 0.3f), 10, 3.5f);
                Fx.Burst(land, new Color(0.78f, 0.7f, 0.56f), 6, 2f);
                Sfx.Play(Sfx.Crunch, 0.45f, 0.7f);
                if (G != null && G.player != null && (G.player.transform.position - transform.position).sqrMagnitude < 100f) G.cam.Shake(0.12f);
            }
        }
        else if (Bush)
        {
            // a quick puff up and gone
            float s = t < 0.35f ? 1f + t / 0.35f * 0.18f : (1.18f * (1f - (t - 0.35f) / 0.65f));
            vis.localScale = baseScale * Mathf.Max(0f, s);
        }
        else
        {
            // shudders, then crumbles into the ground
            float shake = (1f - t) * 0.06f * Mathf.Sin(t * 90f);
            vis.localPosition = basePos + new Vector3(shake, -t * t * 0.5f, -shake);
            vis.localScale = new Vector3(baseScale.x * (1f + t * 0.15f), baseScale.y * (1f - t * 0.85f), baseScale.z * (1f + t * 0.15f));
        }
        if (fall >= 1f)
        {
            if (!Tree) Fx.Burst(transform.position + Vector3.up * 0.3f, Bush ? new Color(0.45f, 0.65f, 0.3f) : Data.ResColors[(int)res] * 0.85f, Bush ? 6 : 10, 3f);
            HideVis();
        }
    }

    // something you built sits where this would grow back
    bool UnderBuild()
    {
        var p = transform.position;
        foreach (var pl in Placed.All)
            if (pl != null && (pl.Pos - p).sqrMagnitude < (radius + 0.9f) * (radius + 0.9f)) return true;
        return false;
    }

    void Update()
    {
        if (!Active && Time.time >= respawnAt && NightsLeft == 0 && UnderBuild()) respawnAt = Time.time + 20f; // v0.36: wait until it's clear
        else if (!Active && Time.time >= respawnAt && NightsLeft == 0)
        {
            if (Days > 0) G.S.depleted.RemoveAll(k => k.k == Key);
            amount = maxAmount;
            if (fall >= 0f) HideVis(); // (respawned before the show finished: start clean)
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
        if (fall >= 0f) { PlayFall(Time.deltaTime); return; }
        if (wobble > 0)
        {
            wobble = Mathf.Max(0, wobble - Time.deltaTime * 4f);
            float k = 1f + Mathf.Sin(wobble * 20f) * 0.08f * wobble;
            vis.localScale = new Vector3(baseScale.x * k, baseScale.y / k, baseScale.z * k);
        }
        // the lean: a damped spring back to upright
        if (Active && (lean != 0f || leanVel != 0f))
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            leanVel += (-lean * 260f - leanVel * 16f) * dt;
            lean += leanVel * dt;
            if (Mathf.Abs(lean) < 0.05f && Mathf.Abs(leanVel) < 0.5f) { lean = leanVel = 0f; vis.localRotation = baseRot; }
            else vis.localRotation = Quaternion.AngleAxis(Mathf.Clamp(lean, -14f, 14f), leanAxis) * baseRot;
        }
    }

    public static ResourceNode Nearest(Vector3 p, Res r, int maxZone)
    {
        ResourceNode best = null;
        float bd = float.MaxValue;
        foreach (var n in All)
        {
            if (n.res != r || n.berries || !n.Active || n.zone > maxZone) continue;
            if (World.Instanced(n.transform.position)) continue; // workers don't go caving or on trips by themselves
            float d = (n.transform.position - p).sqrMagnitude;
            if (d < bd) { bd = d; best = n; }
        }
        return best;
    }
}
