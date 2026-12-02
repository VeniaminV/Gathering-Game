using UnityEngine;

// walk cycle driven by how far you actually moved (not by a clock), so legs never pop
// when you start/stop, slow down near walls, or move at half speed on the joystick.
public class Gait
{
    public float stride, blend, speed;
    public bool stepped; // true on the frame a foot lands
    Vector3 last;
    bool init;

    public float radPerMeter = 2.3f; // one full left+right cycle every ~2.7 m (chibi legs, relaxed jog)

    public void Tick(Vector3 pos, float dt, float topSpeed)
    {
        stepped = false;
        if (!init || dt <= 0) { last = pos; init = true; return; }
        Vector3 d = pos - last; d.y = 0;
        last = pos;
        float dist = d.magnitude;
        if (dist > 2f) dist = 0; // teleported
        speed = Mathf.Lerp(speed, dist / dt, 1f - Mathf.Exp(-12f * dt));
        float want = Mathf.Clamp01(speed / (topSpeed * 0.8f));
        blend = Mathf.MoveTowards(blend, want, dt * (want > blend ? 6f : 4f));
        float before = stride;
        stride += dist * radPerMeter;
        if (blend < 0.05f) stride = Mathf.Lerp(stride, Mathf.Round(stride / Mathf.PI) * Mathf.PI, 1f - Mathf.Exp(-8f * dt)); // settle feet together
        if (Mathf.FloorToInt(stride / Mathf.PI) != Mathf.FloorToInt(before / Mathf.PI) && blend > 0.5f) stepped = true;
    }

    public void Reset(Vector3 pos) { last = pos; speed = 0; blend = 0; }

    public float Swing => Mathf.Sin(stride) * blend;                  // -1..1 leg swing
    public float Bob => Mathf.Abs(Mathf.Cos(stride)) * blend;         // 0..1 hop on each step
    public float Sway => Mathf.Sin(stride) * blend;                   // side-to-side roll
}
