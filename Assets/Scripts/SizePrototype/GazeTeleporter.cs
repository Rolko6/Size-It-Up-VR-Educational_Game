using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Gaze teleport for Cardboard: look at a TeleportArea (e.g. a floor tile) - a dotted arc
// from your chest and a ring on the floor show where you would go - then tap the screen
// (the Cardboard button). The view blinks to black, you are moved there and it fades back
// in. No smooth movement, so it doesn't cause motion sickness.
// Put it on the Player root (the camera's parent).
//   - The control panel and score card ("carry") move with you and turn with you, so they
//     stay in the same place relative to the animal (e.g. front-left of you).
//   - Disabled while the rules screen is open or the next animal is being set up.
//   - In the editor without a touchscreen, a left mouse click works as the tap.
public class GazeTeleporter : MonoBehaviour
{
    public static GazeTeleporter Instance { get; private set; }

    [Tooltip("The head camera.")]
    public Transform head;
    [Tooltip("Fades the view to black during the jump (the ScreenFader on the camera). Optional.")]
    public ScreenFader fader;
    [Tooltip("Where the animals stand (the Animal Sequence object): the carried panel turns to keep the same angle towards it.")]
    public Transform faceTarget;
    [Tooltip("Objects that move and turn with the player (control panel, score card).")]
    public Transform[] carry;
    [Tooltip("Optional: teleport is off while its rules screen is open or it is switching animals.")]
    public SizeControlPanel controlPanel;
    [Tooltip("Objects that block the teleport gaze even without a collider (reference human, control panel, score card). UI canvases use their whole rectangle, other objects the box around their visible model.")]
    public Transform[] gazeBlockers;

    [Header("Rules")]
    [Tooltip("Only surfaces this flat count (1 = perfectly level).")]
    public float minUpNormal = 0.8f;
    public float minDistance = 0.5f;
    public float maxDistance = 20f;
    [Tooltip("Seconds for the blink to black and back (each way).")]
    public float blinkDuration = 0.15f;
    [Tooltip("If the animal hides the control panel after a jump, the panel comes closer, but not nearer than this (m).")]
    public float minPanelDistance = 1.2f;

    [Header("Sound")]
    [Tooltip("Played once when a teleport starts (after the tap on a valid spot). Empty = silent.")]
    public AudioClip teleportSound;
    [Range(0f, 1f)] public float teleportVolume = 1f;
    AudioSource audioSource;

    [Header("Look")]
    [Tooltip("Unlit transparent material for the arc and the ring (its colour is used).")]
    public Material material;
    public Color color = new Color(0.35f, 0.95f, 1f, 0.9f);
    [Tooltip("The arc starts this far below the eyes (chest), so it is visible and not just a dot.")]
    public float arcStartBelowEyes = 0.55f;
    public float arcStartForward = 0.35f;
    public float dotSize = 0.035f;
    public float dotSpacing = 0.14f;
    public float ringRadius = 0.28f;

    LineRenderer arc;
    Transform ring;
    Material lineMat, ringMat;
    bool busy;
    const int ArcPoints = 32;

    void Awake()
    {
        Instance = this;
        if (head == null && Camera.main != null) head = Camera.main.transform;
        BuildVisuals();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    bool Allowed => !busy && (controlPanel == null || (!controlPanel.IntroOpen && !controlPanel.IsSwitching));

    // The spot the player is looking at, if it is a valid teleport target. Own raycast that
    // looks through the animal's (invisible, box-shaped) gaze collider, which is much bigger
    // than the animal itself and would otherwise hide half the floor - but not through the
    // animal's visible body. Anything else in the way (rocks, the panel buttons) still blocks
    // it, and so do the gazeBlockers (human, whole panel, score card), which have no collider.
    readonly RaycastHit[] hits = new RaycastHit[32];
    bool TryGetTarget(out Vector3 point)
    {
        point = default;
        Ray ray = new Ray(head.position, head.forward);
        int n = Physics.RaycastNonAlloc(ray, hits, maxDistance + 10f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, 0, n, HitComparer);
        for (int i = 0; i < n; i++)
        {
            Collider c = hits[i].collider;
            SizeInteractable animal = c.GetComponentInParent<SizeInteractable>();
            if (animal != null)
            {
                if (VisualHit(animal.transform, ray, hits[i].distance + 1000f)) return false; // looking at the animal itself
                continue; // only its gaze box: look through
            }
            if (c.GetComponent<TeleportArea>() == null || hits[i].normal.y < minUpNormal) return false;
            if (BlockedByBlockers(ray, hits[i].distance)) return false;
            Vector3 flat = hits[i].point - head.position; flat.y = 0f;
            if (flat.magnitude < minDistance || flat.magnitude > maxDistance) return false;
            if (InsideAnimal(hits[i].point)) return false; // can't stand inside the animal
            point = hits[i].point;
            return true;
        }
        return false;
    }

    bool BlockedByBlockers(Ray ray, float maxDist)
    {
        if (gazeBlockers == null) return false;
        foreach (Transform b in gazeBlockers)
            if (b != null && b.gameObject.activeInHierarchy && VisualHit(b, ray, maxDist)) return true;
        return false;
    }

    // Does the ray hit what the player sees of this object, closer than maxDist?
    // UI canvas (RectTransform): its whole rectangle. Anything else: the box around each
    // visible renderer (the animal's body, the human), not its colliders.
    static readonly Vector3[] corners = new Vector3[4];
    static bool VisualHit(Transform t, Ray ray, float maxDist)
    {
        if (t is RectTransform rt)
        {
            rt.GetWorldCorners(corners); // bottom-left, top-left, top-right, bottom-right
            Vector3 right = corners[3] - corners[0], up = corners[1] - corners[0];
            var plane = new Plane(Vector3.Cross(up, right).normalized, corners[0]);
            if (!plane.Raycast(ray, out float d) || d > maxDist) return false;
            Vector3 local = ray.GetPoint(d) - corners[0];
            float u = Vector3.Dot(local, right) / right.sqrMagnitude, v = Vector3.Dot(local, up) / up.sqrMagnitude;
            return u >= 0f && u <= 1f && v >= 0f && v <= 1f;
        }
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r.forceRenderingOff) continue;
            if (r.bounds.IntersectRay(ray, out float d) && d <= maxDist) return true;
        }
        return false;
    }

    static readonly System.Collections.Generic.IComparer<RaycastHit> HitComparer = Comparer.Instance;
    class Comparer : System.Collections.Generic.IComparer<RaycastHit>
    {
        public static readonly Comparer Instance = new Comparer();
        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
    }

    // True if the spot is inside the current animal's body box (at about knee height).
    readonly Collider[] overlap = new Collider[16];
    bool InsideAnimal(Vector3 floorPoint)
    {
        int n = Physics.OverlapSphereNonAlloc(floorPoint + Vector3.up * 0.5f, 0.15f, overlap, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (overlap[i].GetComponentInParent<SizeInteractable>() != null) return true;
        return false;
    }

    void Update()
    {
        // The tap is read here (not only through TriggerInteract), because while you look at
        // the floor through an animal, the gaze system has the animal selected, not the floor.
        bool tapped = Touchscreen.current != null
            ? Touchscreen.current.primaryTouch.press.wasPressedThisFrame
            : Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; // editor / PC
        if (tapped) TryTeleportToGaze();
    }

    void LateUpdate()
    {
        bool show = Allowed && head != null && TryGetTarget(out Vector3 target);
        arc.enabled = show;
        ring.gameObject.SetActive(show);
        if (!show) return;

        TryGetTarget(out target);
        Vector3 flatFwd = head.forward; flatFwd.y = 0f;
        flatFwd = flatFwd.sqrMagnitude > 1e-4f ? flatFwd.normalized : Vector3.forward;
        Vector3 p0 = head.position + Vector3.down * arcStartBelowEyes + flatFwd * arcStartForward;
        Vector3 p2 = target + Vector3.up * 0.02f;
        float dist = Vector3.Distance(p0, p2);
        Vector3 p1 = (p0 + p2) * 0.5f + Vector3.up * (0.12f * dist + 0.2f);
        for (int i = 0; i < ArcPoints; i++)
        {
            float t = i / (ArcPoints - 1f);
            Vector3 a = Vector3.Lerp(p0, p1, t), b = Vector3.Lerp(p1, p2, t);
            arc.SetPosition(i, Vector3.Lerp(a, b, t));
        }

        ring.position = p2;
        float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 6f);
        ring.localScale = Vector3.one * ringRadius * pulse;
    }

    // Called by TeleportArea when the player taps while looking at it.
    public void TryTeleportToGaze()
    {
        if (!Allowed || head == null || !TryGetTarget(out Vector3 target)) return;
        StartCoroutine(Teleport(target));
    }

    IEnumerator Teleport(Vector3 target)
    {
        busy = true;
        arc.enabled = false;
        ring.gameObject.SetActive(false);
        if (teleportSound != null)
        {
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f; // 2D
            }
            audioSource.PlayOneShot(teleportSound, teleportVolume);
        }
        if (fader != null) yield return fader.FadeOut(blinkDuration);

        Vector3 oldPos = transform.position;
        // Put the head (not the player root) above the target, keep the eye height above the floor.
        Vector3 headOffset = head.position - transform.position; headOffset.y = 0f;
        float floorUnderMe = FloorY(head.position, target.y);
        Vector3 newPos = new Vector3(target.x, transform.position.y + (target.y - floorUnderMe), target.z) - headOffset;

        // Turn the carried panel by how much the direction to the animal changes.
        Quaternion turn = Quaternion.identity;
        if (faceTarget != null)
        {
            Vector3 before = faceTarget.position - head.position; before.y = 0f;
            Vector3 after = faceTarget.position - (newPos + headOffset); after.y = 0f;
            if (before.sqrMagnitude > 0.25f && after.sqrMagnitude > 0.25f)
                turn = Quaternion.FromToRotation(before.normalized, after.normalized);
        }

        transform.position = newPos;
        if (carry != null)
            foreach (Transform c in carry)
            {
                if (c == null) continue;
                Vector3 offset = c.position - oldPos;
                c.position = newPos + turn * offset;
                c.rotation = turn * c.rotation;
            }
        Physics.SyncTransforms(); // gaze raycasts must see the moved buttons right away
        PullPanelIntoView();

        if (fader != null) yield return fader.FadeIn(blinkDuration);
        busy = false;
    }

    // After a jump, a big animal can stand between you and the control panel, and its gaze
    // box would then swallow the gaze before it reaches the buttons. If so, bring the panel
    // (and everything carried with it) closer, step by step, until the buttons are in view.
    void PullPanelIntoView()
    {
        if (controlPanel == null || carry == null) return;
        Transform panel = controlPanel.transform;
        if (System.Array.IndexOf(carry, panel) < 0) return; // static panel: it never moves
        for (int step = 0; step < 60 && PanelBlocked(); step++)
        {
            Vector3 flat = panel.position - head.position; flat.y = 0f;
            float d = flat.magnitude;
            if (d <= minPanelDistance + 0.01f) break;
            Vector3 shift = -flat.normalized * Mathf.Min(0.2f, d - minPanelDistance);
            foreach (Transform c in carry) if (c != null) c.position += shift;
            Physics.SyncTransforms();
        }
    }

    bool PanelBlocked()
    {
        foreach (var b in new[] { controlPanel.submitButton, controlPanel.restartButton, controlPanel.nextButton })
        {
            if (b == null) continue;
            Vector3 to = b.transform.position - head.position;
            if (Physics.Raycast(head.position, to.normalized, out RaycastHit hit, to.magnitude + 0.5f, ~0, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<SizeInteractable>() != null)
                return true;
        }
        return false;
    }

    // Floor height under the player now (teleport areas only), so the eye height above the
    // floor stays the same when the target is higher or lower.
    float FloorY(Vector3 from, float fallback)
    {
        foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider.GetComponent<TeleportArea>() != null) return h.point.y;
        return fallback;
    }

    // ---------------------------------------------------------------- visuals

    void BuildVisuals()
    {
        Shader fallback = Shader.Find("Universal Render Pipeline/Unlit");
        lineMat = material != null ? new Material(material) : new Material(fallback);
        ringMat = material != null ? new Material(material) : new Material(fallback);
        lineMat.mainTexture = DotTexture();
        lineMat.color = color;
        ringMat.mainTexture = Texture2D.whiteTexture;
        ringMat.color = color;

        var arcGo = new GameObject("TeleportArc");
        arcGo.transform.SetParent(transform, false);
        arc = arcGo.AddComponent<LineRenderer>();
        arc.positionCount = ArcPoints;
        arc.useWorldSpace = true;
        arc.widthMultiplier = dotSize;
        arc.sharedMaterial = lineMat;
        arc.textureMode = LineTextureMode.Tile;
        arc.textureScale = new Vector2(1f / dotSpacing, 1f); // one dot every dotSpacing meters
        arc.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        arc.receiveShadows = false;
        arc.alignment = LineAlignment.View;
        arc.enabled = false;

        var ringGo = new GameObject("TeleportRing", typeof(MeshFilter), typeof(MeshRenderer));
        ringGo.transform.SetParent(transform, false);
        ringGo.GetComponent<MeshFilter>().sharedMesh = RingMesh();
        var mr = ringGo.GetComponent<MeshRenderer>();
        mr.sharedMaterial = ringMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        ring = ringGo.transform;
        ring.gameObject.SetActive(false);
    }

    // One round dot at the start of a 4:1 tile; the line repeats it every dotSpacing meters.
    static Texture2D DotTexture()
    {
        const int w = 128, h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(16f, 16f));
                byte a = (byte)(Mathf.Clamp01(14f - d) * 255f);
                px[y * w + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return tex;
    }

    // Flat ring (radius 1, outer edge) plus a small centre dot, in the XZ plane, both sides.
    static Mesh RingMesh()
    {
        const int seg = 48;
        const float inner = 0.78f, dot = 0.18f;
        var verts = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            verts.Add(d * inner);
            verts.Add(d);
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            tris.AddRange(new[] { a, c, b, b, c, d, a, b, c, b, d, c });
        }
        int center = verts.Count;
        verts.Add(Vector3.zero);
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            verts.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * dot);
        }
        for (int i = 0; i < seg; i++)
        {
            int a = center + 1 + i, b = center + 2 + i;
            tris.AddRange(new[] { center, b, a, center, a, b });
        }
        var mesh = new Mesh { name = "TeleportRing" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
