using UnityEngine;

// angled top-down camera that follows the player (or a cutscene focus point)
public class CameraRig : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0, 14f, -11f);
    public Vector3? focus;
    public Vector3 lead; // set by the player: look a bit ahead of where you're running
    public Camera Cam { get; private set; }
    float shake;

    void Awake() { Cam = GetComponent<Camera>(); }

    Vector3 Want
    {
        get
        {
            Vector3 p = focus ?? (target != null ? target.position : Vector3.zero);
            return p + offset + (focus.HasValue ? Vector3.zero : lead);
        }
    }

    public void Snap()
    {
        transform.position = Want;
        transform.rotation = Quaternion.LookRotation(-offset);
    }

    public void Shake(float s) { if (Settings.Shake) shake = Mathf.Max(shake, s); }

    void LateUpdate()
    {
        float speed = focus.HasValue ? 2f : 7f;
        transform.position = Vector3.Lerp(transform.position, Want, 1f - Mathf.Exp(-speed * Time.deltaTime));
        transform.rotation = Quaternion.LookRotation(-offset);
        if (shake > 0)
        {
            transform.position += Random.insideUnitSphere * shake * 0.5f;
            shake -= Time.deltaTime;
        }
    }
}
