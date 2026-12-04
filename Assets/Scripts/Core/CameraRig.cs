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
    float shake;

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
        transform.position = Want;
        transform.rotation = Quaternion.LookRotation(-View);
    }

    public void Shake(float s) { if (Settings.Shake) shake = Mathf.Max(shake, s); }

    void LateUpdate()
    {
        cine = Mathf.MoveTowards(cine, cinematic ? 1f : 0f, Time.deltaTime * 0.8f);
        if (cinematic) orbit += Time.deltaTime * 5f; else if (cine <= 0f) orbit = 0f;
        float speed = focus.HasValue ? 2f : 7f;
        transform.position = Vector3.Lerp(transform.position, Want, 1f - Mathf.Exp(-speed * Time.deltaTime));
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(-View), 1f - Mathf.Exp(-6f * Time.deltaTime));
        if (shake > 0)
        {
            transform.position += Random.insideUnitSphere * shake * 0.5f;
            shake -= Time.deltaTime;
        }
    }
}
