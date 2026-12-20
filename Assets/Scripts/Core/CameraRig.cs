using UnityEngine;

// angled top-down camera that follows the player (or a cutscene focus point)
public class CameraRig : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0, 14f, -11f);
    public Vector3? focus;
    public Vector3 lead; // set by the player: look a bit ahead of where you're running
    public bool cinematic; // story scenes: a little closer and slowly circling the focus point
    float orbit, cine;
    public Camera Cam { get; private set; }
    float shake, shakeT;
    // v0.43: a short nudge in a direction (a melee hit lands, a slam), springing back
    Vector3 kick, kickVel;
    // v0.44: where the camera would be without shake or kick. The follow eases from here, not from the shaken
    // position (it used to, so a shake or kick fed back into the follow and dragged the camera along with it)
    Vector3 follow;
    bool hasFollow;
    public Vector3 Aim => Want;          // (for the tests) where the camera is heading
    public Vector3 Rest => follow;        // (for the tests) where it is without shake or kick
    public Vector3 KickOffset => kick;

    void Awake() { Cam = GetComponent<Camera>(); }

    Vector3 Want
    {
        get
        {
            Vector3 p = focus ?? (target != null ? target.position : Vector3.zero);
            return p + View + (focus.HasValue ? Vector3.zero : lead);
        }
    }

    // the camera offset, swung around and pulled in a little during cutscenes
    Vector3 View => Quaternion.Euler(0, orbit * cine, 0) * (offset * Settings.CamScale * Mathf.Lerp(1f, 0.78f, cine));

    public void Snap()
    {
        follow = Want; hasFollow = true; kick = kickVel = Vector3.zero;
        transform.position = Want;
        transform.rotation = Quaternion.LookRotation(-View);
    }

    public void Shake(float s) { if (Settings.Shake) shake = Mathf.Max(shake, s); }
    public float Shaking => shake;
    public float Kicked => kick.magnitude + kickVel.magnitude * 0.01f;
    public void Kick(Vector3 dir, float amount)
    {
        if (!Settings.Shake) return;
        dir.y = 0;
        if (dir.sqrMagnitude > 1e-4f) kickVel += dir.normalized * amount * 9f;
    }

    void LateUpdate()
    {
        cine = Mathf.MoveTowards(cine, cinematic ? 1f : 0f, Time.deltaTime * 0.8f);
        if (cinematic) orbit += Time.deltaTime * 5f; else if (cine <= 0f) orbit = 0f;
        float speed = focus.HasValue ? 2f : 7f;
        if (!hasFollow) { follow = transform.position; hasFollow = true; }
        follow = Vector3.Lerp(follow, Want, 1f - Mathf.Exp(-speed * Time.deltaTime));
        transform.position = follow;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-View), 1f - Mathf.Exp(-6f * Time.deltaTime));
        // v0.43: smooth noise that fades with the square of what's left (it used to jump to a new random spot every
        // frame, which looked jittery and got stronger at high frame rates)
        if (shake > 0)
        {
            shakeT += Time.deltaTime * 22f;
            float k = shake * 0.5f * (0.6f + 0.6f * shake); // about what the old shake moved at 0.15-0.8
            transform.position += new Vector3(Mathf.PerlinNoise(shakeT, 0.3f) - 0.5f, (Mathf.PerlinNoise(0.7f, shakeT) - 0.5f) * 0.6f, Mathf.PerlinNoise(shakeT, 5.1f) - 0.5f) * 2f * k;
            shake = Mathf.Max(0f, shake - Time.deltaTime * 1.2f);
        }
        // the kick: a stiff spring back to rest
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        kickVel += (-kick * 220f - kickVel * 24f) * dt;
        kick += kickVel * dt;
        if (kick.sqrMagnitude > 1e-6f) transform.position += kick;
    }
}
