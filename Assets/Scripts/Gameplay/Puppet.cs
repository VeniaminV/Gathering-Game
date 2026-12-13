using UnityEngine;

// v0.31: the CellCog characters are one solid mesh (no arms or legs to swing), so the whole body acts instead:
// it winds up before a hit (leans back, turns, crouches, glows), lunges into it, flinches when struck, and walks
// with a step bob, lean, waddle and bank. Everything runs through springs so moves blend instead of snapping.
// Sits on a "puppet" node under the rig's root (not under the scaled body cube, so the model keeps its shape)
// and copies the body's own bob and lean from the old blocky rig.
public class Puppet : MonoBehaviour
{
    public enum Move { Swing, Bite, Slam, Shoot, Charge, Roar }

    public Transform follow;   // the blocky body (hidden): its bob and lean carry over
    public float size = 1.2f;  // standing height, in the root's own units
    public bool quad, fly;     // four legs rock front to back; bats hover instead of stepping
    public float loco = 1f;    // how much walk motion to add (the player already leans its root)
    public Limbs limbs;        // v0.44: arms and legs, when the model has bones

    static readonly Color Red = new Color(1f, 0.32f, 0.22f);
    Vector3 fPos; Quaternion fRot = Quaternion.identity; bool init;
    Vector3 last; float stride, blend, t, seed, speed, accel, bank, prevYaw;
    Vector3 rx, rv, ox, ov, sx = Vector3.one, sv; // springs: rotation (pitch, twist, roll), offset, scale
    Move move; float moveT = -1f, windup, strike, power = 1f, holdT, flash, tellK;
    bool glow = true, tinted;
    Color tell = Red;
    Renderer[] rends; MaterialPropertyBlock mpb;

    public static Puppet Of(Models.Rig rig) => rig == null || rig.root == null ? null : rig.root.GetComponentInChildren<Puppet>(true);
    public float WorldSize => size * Mathf.Abs(transform.parent != null ? transform.parent.lossyScale.y : 1f);
    public bool Winding => moveT >= 0 && moveT < windup;

    // a move: wind up for `wind` seconds, then the strike lands as the wind-up ends (time the damage to match)
    public void Attack(Move m, float wind, float pow = 1f, bool tellGlow = true, Color? c = null)
    {
        move = m; moveT = 0f; windup = Mathf.Max(0.04f, wind); strike = m == Move.Slam ? 0.13f : 0.1f;
        power = pow; glow = tellGlow; tell = c ?? Red; holdT = 0f;
    }

    // the wind-up got cut short (a hit staggered it): the strike now comes in `left` seconds
    public void Retime(float left) { if (Winding) windup = moveT + Mathf.Max(0.04f, left); }

    // keep the strike pose a while (a charge still running)
    public void Hold(float sec) { holdT = sec; moveT = windup; }

    public void Cancel() { if (moveT >= 0 && moveT < windup) moveT = windup + strike; holdT = 0f; }

    // knocked by a hit from `from`: lean away, squash, flash white
    public void Hit(Vector3 from, float strength = 1f)
    {
        var par = transform.parent;
        Vector3 away = transform.position - from; away.y = 0;
        if (par != null) away = par.InverseTransformDirection(away);
        away.y = 0;
        away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.back;
        strength = Mathf.Clamp(strength, 0.15f, 1.6f);
        rv += new Vector3(away.z * 260f, 0f, -away.x * 200f) * strength;
        ov += away * 1.1f * strength;
        sv += new Vector3(1.4f, -2.6f, 1.4f) * strength;
        flash = 1f;
    }

    // a moment of white (dying, a big block)
    public void Flash() { flash = 1f; }

    // poses in the root's frame: rotation (pitch forward, twist, roll), offset (side, up, forward in body heights), scale (side, up, forward)
    static void Pose(Move m, bool hit, out Vector3 r, out Vector3 o, out Vector3 s)
    {
        switch (m)
        {
            case Move.Bite:
                if (!hit) { r = new Vector3(-14f, 0, 0); o = new Vector3(0, -0.07f, -0.15f); s = new Vector3(1.08f, 0.86f, 0.94f); }
                else { r = new Vector3(16f, 0, 0); o = new Vector3(0, 0.03f, 0.34f); s = new Vector3(0.92f, 1.0f, 1.2f); }
                break;
            case Move.Slam:
                if (!hit) { r = new Vector3(-20f, 0, 0); o = new Vector3(0, 0.12f, -0.05f); s = new Vector3(0.94f, 1.1f, 0.95f); }
                else { r = new Vector3(16f, 0, 0); o = new Vector3(0, -0.04f, 0.12f); s = new Vector3(1.14f, 0.86f, 1.1f); }
                break;
            case Move.Shoot:
                if (!hit) { r = new Vector3(-5f, 26f, 0); o = new Vector3(0, 0, -0.05f); s = new Vector3(1f, 1.03f, 1f); }
                else { r = new Vector3(-14f, 10f, 0); o = new Vector3(0, 0.01f, -0.13f); s = new Vector3(1.04f, 0.96f, 0.95f); }
                break;
            case Move.Charge:
                if (!hit) { r = new Vector3(16f, 0, 0); o = new Vector3(0, -0.08f, -0.13f); s = new Vector3(1.08f, 0.86f, 1.02f); }
                else { r = new Vector3(22f, 0, 0); o = new Vector3(0, -0.03f, 0.1f); s = new Vector3(0.94f, 0.98f, 1.16f); }
                break;
            case Move.Roar:
                if (!hit) { r = new Vector3(10f, 0, 0); o = new Vector3(0, -0.05f, -0.04f); s = new Vector3(1.06f, 0.9f, 1f); }
                else { r = new Vector3(-30f, 0, 0); o = new Vector3(0, 0.07f, -0.02f); s = new Vector3(1.07f, 1.12f, 1f); }
                break;
            default: // Swing: turn the shoulders away and lean back, then whip round into it
                if (!hit) { r = new Vector3(-14f, 34f, -4f); o = new Vector3(0, 0.02f, -0.07f); s = new Vector3(1f, 1.04f, 0.97f); }
                else { r = new Vector3(20f, -40f, 5f); o = new Vector3(0, -0.03f, 0.22f); s = new Vector3(1.05f, 0.93f, 1.08f); }
                break;
        }
    }

    void Init()
    {
        init = true;
        last = transform.position;
        if (follow != null) { fPos = follow.localPosition; fRot = follow.localRotation; }
        seed = Mathf.Repeat(transform.position.x * 3.1f + transform.position.z * 1.7f, 6.28f);
        prevYaw = transform.parent != null ? transform.parent.eulerAngles.y : 0f;
        rends = GetComponentsInChildren<Renderer>(true);
        mpb = new MaterialPropertyBlock();
    }

    static void Spring(ref Vector3 x, ref Vector3 v, Vector3 target, float w, float z, float dt)
    {
        v += (w * w * (target - x) - 2f * z * w * v) * dt;
        x += v * dt;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (!init) Init();
        t += dt;
        var par = transform.parent;

        // ---- walking: driven by the distance actually moved, so feet never run on the spot
        Vector3 p = transform.position, d = p - last; d.y = 0; last = p;
        float dist = d.magnitude;
        float h = Mathf.Max(0.3f, WorldSize);
        if (dist > h * 3f) dist = 0f; // teleported
        float prevSpeed = speed;
        speed = Mathf.Lerp(speed, dist / dt, 1f - Mathf.Exp(-10f * dt));
        accel = Mathf.Lerp(accel, (speed - prevSpeed) / dt, 1f - Mathf.Exp(-6f * dt));
        blend = Mathf.MoveTowards(blend, Mathf.Clamp01(speed / (2.2f * h)), dt * 5f);
        stride += dist * (quad ? 2.4f : 3.4f) / h;
        float yaw = par != null ? par.eulerAngles.y : 0f;
        float yawRate = Mathf.DeltaAngle(prevYaw, yaw) / dt;
        prevYaw = yaw;
        bank = Mathf.Lerp(bank, Mathf.Clamp(-yawRate * 0.03f, -10f, 10f) * blend, 1f - Mathf.Exp(-6f * dt));
        float brake = Mathf.Clamp(accel / h, -6f, 6f); // lean back when stopping, forward when setting off
        Vector3 wr, wo; float wsq;
        if (fly)
        {
            wr = new Vector3(9f * blend + Mathf.Sin(t * 9f + seed) * 3f, 0f, Mathf.Sin(t * 4.5f + seed) * 6f + bank);
            wo = new Vector3(0f, Mathf.Sin(t * 9f + seed) * 0.04f, 0f);
            wsq = Mathf.Sin(t * 18f + seed) * 0.03f;
        }
        else if (quad)
        {
            wr = new Vector3(Mathf.Sin(stride * 2f) * 4f * blend + 3f * blend + brake * 1.2f, 0f, bank * 0.6f + Mathf.Sin(t * 1.4f + seed) * 0.8f * (1f - blend));
            wo = new Vector3(0f, Mathf.Abs(Mathf.Sin(stride)) * 0.05f * blend, 0f);
            wsq = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(stride)), 6f) * 0.05f * blend + Mathf.Sin(t * 2.1f + seed) * 0.018f * (1f - blend);
        }
        else
        {
            wr = new Vector3(7f * blend + brake * 1.5f, Mathf.Sin(stride) * 4f * blend, Mathf.Sin(stride) * 6f * blend + bank + Mathf.Sin(t * 1.6f + seed) * 1.2f * (1f - blend));
            wo = new Vector3(0f, Mathf.Abs(Mathf.Sin(stride)) * 0.045f * blend, 0f);
            wsq = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin(stride)), 6f) * 0.05f * blend + Mathf.Sin(t * 2.1f + seed) * 0.018f * (1f - blend);
        }

        // ---- the move being played
        Vector3 tr = Vector3.zero, to = Vector3.zero, ts = Vector3.one, shake = Vector3.zero;
        float freq = 4f, damp = 0.55f, tellNow = 0f;
        if (holdT > 0f)
        {
            holdT -= dt;
            Pose(move, true, out tr, out to, out ts);
            freq = 7f; damp = 0.6f;
        }
        else if (moveT >= 0f)
        {
            moveT += dt;
            if (moveT < windup)
            {
                float k = moveT / windup;
                Pose(move, false, out tr, out to, out ts);
                freq = Mathf.Clamp(1.3f / windup, 1.6f, 8f); damp = 0.85f;
                tellNow = glow ? k * k : 0f;
                if (windup > 0.45f) shake = Random.insideUnitSphere * 2.4f * k * k * power; // big ones tremble before they let go
            }
            else if (moveT < windup + strike) { Pose(move, true, out tr, out to, out ts); freq = 10f; damp = 0.5f; }
            else { freq = 3.2f; damp = 0.42f; if (moveT > windup + strike + 1.2f) moveT = -1f; }
        }
        if (power != 1f) { tr *= Mathf.Min(power, 1.15f); to *= power; ts = Vector3.one + (ts - Vector3.one) * Mathf.Min(power, 1.2f); } // big ones move further, but don't fold over

        float w = 2f * Mathf.PI * freq;
        int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.008f), 1, 8);
        float sdt = dt / n;
        for (int i = 0; i < n; i++)
        {
            Spring(ref rx, ref rv, tr, w, damp, sdt);
            Spring(ref ox, ref ov, to, w, damp, sdt);
            Spring(ref sx, ref sv, ts, w * 1.2f, damp, sdt);
        }

        // ---- put it together: the old body's bob and lean, then the walk, then the move
        Vector3 fd = follow != null ? follow.localPosition - fPos : Vector3.zero;
        Quaternion fr = follow != null ? follow.localRotation * Quaternion.Inverse(fRot) : Quaternion.identity;
        fd.y *= 0.6f;
        Vector3 e = rx + wr * loco + shake;
        transform.localRotation = Quaternion.Euler(e.x, 0f, e.z) * Quaternion.Euler(0f, e.y, 0f) * fr; // lean the way it faces, twist about its own middle
        transform.localPosition = new Vector3(fd.x, fd.y, fd.z) + (ox + wo * loco) * size;
        float sq = wsq * loco;
        transform.localScale = new Vector3(sx.x * (1f + sq * 0.5f), sx.y * (1f - sq), sx.z * (1f + sq * 0.5f));

        // ---- colour: a red glow building up before a hit, a white flash when struck
        flash = Mathf.MoveTowards(flash, 0f, dt * 7f);
        tellK = Mathf.MoveTowards(tellK, tellNow, dt * 6f);
        if (flash > 0.01f || tellK > 0.01f)
        {
            Color c = Color.Lerp(Color.white, tell * 1.8f, tellK * 0.7f);
            c = Color.Lerp(c, new Color(2.6f, 2.6f, 2.6f), flash);
            c.a = 1f;
            mpb.SetColor("_Color", c);
            mpb.SetColor("_BaseColor", c);
            foreach (var r in rends) if (r != null) r.SetPropertyBlock(mpb);
            tinted = true;
        }
        else if (tinted)
        {
            foreach (var r in rends) if (r != null) r.SetPropertyBlock(null);
            tinted = false;
        }
        if (limbs != null) limbs.Pose(dt);
    }
}

// a quick arc that sweeps across where a hit lands, so you can see the blow and not just your health drop
public class Slash : MonoBehaviour
{
    float t, dur = 0.18f, from, to;
    Transform arc;
    Vector3 baseScale;

    public static void Spawn(Vector3 center, Vector3 facing, float radius, Color c, bool wide = true)
    {
        var g = GameManager.I;
        if (g == null || g.world == null || g.world.Root == null) return;
        facing.y = 0;
        if (facing.sqrMagnitude < 1e-4f) facing = Vector3.forward;
        var root = Art.Node("Slash", g.world.Root, center);
        root.rotation = Quaternion.LookRotation(facing);
        var arc = Art.Node("arc", root, Vector3.zero);
        int n = wide ? 7 : 4;
        float span = wide ? 110f : 60f;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Lerp(-span / 2, span / 2, i / (float)(n - 1));
            float thick = 0.05f + 0.07f * Mathf.Sin(i / (float)(n - 1) * Mathf.PI); // fat in the middle, thin ends
            var piece = Art.P(PrimitiveType.Cube, arc, Quaternion.Euler(0, a, 0) * Vector3.forward * radius,
                new Vector3(radius * span * Mathf.Deg2Rad / n * 1.15f, thick, thick * 0.6f), new Vector3(0, a, 0), c, false, 1.6f);
            piece.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var s = root.gameObject.AddComponent<Slash>();
        s.arc = arc; s.from = wide ? 35f : 18f; s.to = -s.from; s.baseScale = Vector3.one;
        arc.localEulerAngles = new Vector3(0, s.from, wide ? -12f : 0f);
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / dur);
        float e = 1f - (1f - k) * (1f - k);
        var a = arc.localEulerAngles;
        arc.localEulerAngles = new Vector3(a.x, Mathf.Lerp(from, to, e), a.z);
        arc.localScale = new Vector3(1f + e * 0.25f, Mathf.Max(0.01f, 1f - k * k), 1f + e * 0.25f);
        if (t >= dur) Destroy(gameObject);
    }
}

// a ring of dust rolling out from a slam
public class Shockwave : MonoBehaviour
{
    float t, dur = 0.45f, r;
    Transform[] bits;

    public static void Spawn(Vector3 pos, float radius, Color c)
    {
        var g = GameManager.I;
        if (g == null || g.world == null || g.world.Root == null) return;
        var root = Art.Node("Shockwave", g.world.Root, new Vector3(pos.x, 0.08f, pos.z));
        var s = root.gameObject.AddComponent<Shockwave>();
        int n = Mathf.Max(8, Mathf.RoundToInt(16 * Settings.ParticleMult));
        s.bits = new Transform[n];
        s.r = radius;
        for (int i = 0; i < n; i++)
        {
            var b = Art.P(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.35f, 0.18f, 0.2f), new Vector3(0, i * 360f / n, 0), c);
            b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.bits[i] = b.transform;
        }
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / dur), e = 1f - (1f - k) * (1f - k) * (1f - k);
        for (int i = 0; i < bits.Length; i++)
        {
            float a = i * Mathf.PI * 2f / bits.Length;
            float rr = Mathf.Lerp(0.4f, r, e);
            bits[i].localPosition = new Vector3(Mathf.Sin(a) * rr, 0.15f * Mathf.Sin(k * Mathf.PI), Mathf.Cos(a) * rr);
            bits[i].localScale = new Vector3(0.35f + r * 0.12f * e, 0.18f * (1f - k), 0.2f);
        }
        if (t >= dur) Destroy(gameObject);
    }
}
