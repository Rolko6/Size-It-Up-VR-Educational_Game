using UnityEngine;

// Background decoration: swims this object (a fish or a whole school of fish as children)
// round and round an ellipse around the spot where it is placed in the scene, gently going
// up and down, always facing the way it swims. No NavMesh needed.
public class SwimAround : MonoBehaviour
{
    [Tooltip("Half-size (m) of the ellipse: x = left/right, y = forward/back (in the object's starting orientation).")]
    public Vector2 radius = new Vector2(6f, 4f);
    [Tooltip("Swimming speed in meters per second.")]
    public float speed = 1.2f;
    [Tooltip("How far (m) it goes up and down while swimming.")]
    public float bobHeight = 0.4f;
    [Tooltip("Seconds for one up-and-down.")]
    public float bobPeriod = 5f;
    public bool clockwise = false;
    [Tooltip("Turn if the model faces the wrong way (degrees around Y).")]
    public float modelYawOffset = 0f;

    Vector3 center;
    Quaternion baseRotation;
    float angle;
    float bobPhase;

    void Start()
    {
        baseRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        center = transform.position;
        angle = Random.Range(0f, Mathf.PI * 2f);
        bobPhase = Random.Range(0f, Mathf.PI * 2f);
        transform.position = PointAt(angle, 0f);
    }

    Vector3 PointAt(float a, float time)
    {
        Vector3 local = new Vector3(Mathf.Cos(a) * radius.x, 0f, Mathf.Sin(a) * radius.y);
        float bob = bobPeriod > 0f ? Mathf.Sin(time * Mathf.PI * 2f / bobPeriod + bobPhase) * bobHeight : 0f;
        return center + baseRotation * local + Vector3.up * bob;
    }

    void Update()
    {
        // Advance by arc length so the speed stays about the same on a stretched ellipse.
        float r = Mathf.Max(0.1f, Mathf.Sqrt((radius.x * radius.x + radius.y * radius.y) * 0.5f));
        angle += (clockwise ? -1f : 1f) * speed / r * Time.deltaTime;

        Vector3 pos = PointAt(angle, Time.time);
        Vector3 dir = pos - transform.position;
        transform.position = pos;
        if (dir.sqrMagnitude > 1e-8f)
            transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, modelYawOffset, 0f);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Vector3 c = Application.isPlaying ? center : transform.position;
        Quaternion q = Application.isPlaying ? baseRotation : Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Gizmos.color = new Color(0.3f, 0.8f, 1f);
        Vector3 prev = c + q * new Vector3(radius.x, 0f, 0f);
        for (int i = 1; i <= 32; i++)
        {
            float a = i / 32f * Mathf.PI * 2f;
            Vector3 p = c + q * new Vector3(Mathf.Cos(a) * radius.x, 0f, Mathf.Sin(a) * radius.y);
            Gizmos.DrawLine(prev, p);
            prev = p;
        }
    }
#endif
}
