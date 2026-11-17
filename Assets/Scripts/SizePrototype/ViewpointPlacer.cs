using UnityEngine;

// Moves the player back from the animal so the whole animal fits in view at its real size
// (big dinosaurs) - and back to the starting spot for small animals. Put it on the Player
// root. The player only slides along the line from the spawn point to where they stand in
// the scene, so the view direction never changes; the control panel and score card
// ("carry") slide along with them. The reference human stays next to the animal.
// The distance where the player stands in the scene is the minimum: small animals don't
// move the player at all.
public class ViewpointPlacer : MonoBehaviour
{
    [Tooltip("Where the animals stand (the Animal Sequence object).")]
    public Transform anchor;
    [Tooltip("The head camera, for the eye height.")]
    public Transform head;
    [Tooltip("Objects that move together with the player (control panel, score card).")]
    public Transform[] carry;

    [Header("Framing")]
    [Tooltip("The top of the real-size animal should be at most this many degrees above eye level.")]
    public float maxLookUpDegrees = 30f;
    [Tooltip("The animal's width (as seen from the player) should fit within this many degrees left and right of straight ahead.")]
    public float maxSideDegrees = 45f;
    [Tooltip("Extra distance (m) on top of what the framing needs.")]
    public float extraDistance = 0.5f;
    [Tooltip("Never move the player further than this from the animal (m), e.g. to stay inside the clearing.")]
    public float maxDistance = 18f;

    [Header("Ground")]
    [Tooltip("Keep the player's height above the ground when the new spot is higher or lower.")]
    public bool followGround = true;
    [Tooltip("Only surfaces at most this much (m) above the starting ground count as ground, so the player never ends up on a rock or a log.")]
    public float maxGroundStep = 1.5f;
    [Tooltip("Only colliders at least this wide (m) count as ground (terrain pieces, not props).")]
    public float minGroundSize = 4f;

    Vector3 homePos;
    Vector3[] carryHome;
    Quaternion[] carryHomeRot;
    Vector3 awayDir;      // flat direction from the anchor towards the player
    float minDistance;    // flat distance anchor -> player in the scene
    float homeGroundY;
    bool initialized;

    public float CurrentDistance { get; private set; }

    void Awake() => Init();

    void Init()
    {
        if (initialized || anchor == null) return;
        initialized = true;
        homePos = transform.position;
        carryHome = new Vector3[carry != null ? carry.Length : 0];
        carryHomeRot = new Quaternion[carryHome.Length];
        for (int i = 0; i < carryHome.Length; i++)
            if (carry[i] != null) { carryHome[i] = carry[i].position; carryHomeRot[i] = carry[i].rotation; }

        Vector3 flat = homePos - anchor.position;
        flat.y = 0f;
        minDistance = flat.magnitude;
        awayDir = minDistance > 1e-3f ? flat / minDistance : -anchor.forward;
        homeGroundY = GroundY(homePos, homePos.y - 2f);
        initializedGround = true;
        CurrentDistance = minDistance;
    }

    // Call once the animal has measured itself (one frame after it is spawned).
    public void PlaceFor(SizeInteractable target)
    {
        Init();
        if (!initialized || target == null) return;
        float distance = DistanceFor(target);
        Vector3 pos = anchor.position + awayDir * distance;
        pos.y = homePos.y;
        if (followGround)
        {
            float g = GroundY(pos, float.NaN);
            if (!float.IsNaN(g)) pos.y = homePos.y + (g - homeGroundY);
        }
        MoveTo(pos);
        CurrentDistance = distance;
    }

    // Back to where the player stands in the scene.
    public void ResetToHome()
    {
        Init();
        if (initialized) MoveTo(homePos);
        CurrentDistance = minDistance;
    }

    void MoveTo(Vector3 pos)
    {
        Vector3 delta = pos - homePos;
        transform.position = pos;
        for (int i = 0; i < carryHome.Length; i++)
            if (carry[i] != null)
            {
                carry[i].position = carryHome[i] + delta;
                carry[i].rotation = carryHomeRot[i]; // undo any turn from a teleport (GazeTeleporter)
            }
        Physics.SyncTransforms(); // gaze raycasts must see the moved buttons right away
    }

    // Distance (anchor -> player, flat) at which the real-size animal fits the framing.
    float DistanceFor(SizeInteractable target)
    {
        float current = Mathf.Max(target.CurrentSize, 1e-4f);
        float k = target.realSizeMeters / current; // current size -> real size

        // Box of the model as seen from the player: x = across the view, z = along it.
        Matrix4x4 frame = Matrix4x4.TRS(target.transform.position, Quaternion.LookRotation(-awayDir, Vector3.up), Vector3.one).inverse;
        float width = 0f, centerZ = 0f;
        if (ModelMeasure.TryGetBounds(target.gameObject, frame, out Bounds b))
        {
            width = b.size.x * k;
            centerZ = b.center.z * k;
        }

        float eyeOverFloor = (head != null ? head.position.y : homePos.y) - (transform.position.y - homePos.y) - target.floorY;
        float above = target.HeightForSize(target.realSizeMeters) - eyeOverFloor;
        float forHeight = above > 0f ? above / Mathf.Tan(maxLookUpDegrees * Mathf.Deg2Rad) : 0f;
        float forWidth = (width * 0.5f) / Mathf.Tan(maxSideDegrees * Mathf.Deg2Rad);

        // The framing distance is to the middle of the animal (its box centre).
        float toCenter = Mathf.Max(forHeight, forWidth) + extraDistance;
        float distance = Mathf.Max(minDistance, toCenter + centerZ);
        return Mathf.Max(minDistance, Mathf.Min(distance, maxDistance));
    }

    // Highest ground surface under pos: large colliders only (terrain, not rocks or props),
    // at most maxGroundStep above the starting ground, ignoring triggers and steep faces.
    float GroundY(Vector3 pos, float fallback)
    {
        // Before the starting ground is known: anything below the player's own height counts.
        float limit = initializedGround ? homeGroundY + maxGroundStep : pos.y;
        Vector3 from = new Vector3(pos.x, Mathf.Max(pos.y, limit) + 2f, pos.z);
        float best = float.NegativeInfinity;
        foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.normal.y < 0.7f || h.point.y > limit) continue;
            if (h.collider.transform.IsChildOf(transform) || IsCarried(h.collider.transform)) continue;
            Vector3 size = h.collider.bounds.size;
            if (Mathf.Min(size.x, size.z) < minGroundSize) continue;
            if (h.point.y > best) best = h.point.y;
        }
        return float.IsNegativeInfinity(best) ? fallback : best;
    }

    bool initializedGround;

    bool IsCarried(Transform t)
    {
        if (carry == null) return false;
        foreach (Transform c in carry) if (c != null && t.IsChildOf(c)) return true;
        return false;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (anchor == null) return;
        Gizmos.color = new Color(1f, 0.6f, 0.1f);
        Gizmos.DrawLine(anchor.position, transform.position);
    }
#endif
}
