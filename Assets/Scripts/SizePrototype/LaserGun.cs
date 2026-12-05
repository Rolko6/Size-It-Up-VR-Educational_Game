using UnityEngine;

// The laser gun the player holds: put it under the head camera, so it moves with the head
// and points where the player looks. While the player resizes the animal, a blue beam goes
// from the muzzle to the spot on the animal the player is looking at, and the beam sound
// loops. Both stop as soon as the size stops changing.
public class LaserGun : MonoBehaviour
{
    [Tooltip("Gives the current animal (its target).")]
    public SizeControlPanel controlPanel;
    [Tooltip("The head camera. Empty = main camera.")]
    public Transform head;
    [Tooltip("Optional: an empty object at the end of the barrel. Empty = the front end of the gun's mesh (+Z).")]
    public Transform muzzle;

    [Header("Sound")]
    [Tooltip("Loops while the animal is being resized.")]
    public AudioClip beamSound;
    [Range(0f, 1f)] public float beamVolume = 0.7f;

    [Header("Beam")]
    [Tooltip("Unlit material for the beam (its colour is used).")]
    public Material beamMaterial;
    public Color beamColor = new Color(0.35f, 0.75f, 1f, 1f);
    [Tooltip("Beam thickness (m).")]
    public float beamWidth = 0.012f;
    [Tooltip("How much the beam's thickness flickers (0 = steady).")]
    [Range(0f, 1f)] public float flicker = 0.35f;

    AudioSource audioSource;
    LineRenderer line;
    Vector3 muzzleLocal;
    Material lineMat;

    void Start()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;

        // Front end of the mesh, in the gun's own space.
        var mf = GetComponentInChildren<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            Bounds b = mf.sharedMesh.bounds;
            Vector3 front = new Vector3(b.center.x, b.center.y, b.max.z);
            muzzleLocal = transform.InverseTransformPoint(mf.transform.TransformPoint(front));
        }

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = true;
        audioSource.spatialBlend = 0f; // 2D
        audioSource.clip = beamSound;

        var lineGo = new GameObject("LaserBeam");
        lineGo.transform.SetParent(transform, false);
        line = lineGo.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.alignment = LineAlignment.View;
        lineMat = beamMaterial != null ? new Material(beamMaterial) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        lineMat.color = beamColor;
        line.sharedMaterial = lineMat;
        line.enabled = false;
    }

    void OnDestroy()
    {
        if (lineMat != null) Destroy(lineMat);
    }

    void LateUpdate()
    {
        SizeInteractable target = controlPanel != null ? controlPanel.target : null;
        bool firing = target != null && head != null && target.IsResizing;

        audioSource.volume = beamVolume; // every frame, so it can be tuned in the Inspector while playing
        if (firing && beamSound != null) { if (!audioSource.isPlaying) audioSource.Play(); }
        else if (audioSource.isPlaying) audioSource.Stop();

        line.enabled = firing;
        if (!firing) return;

        Vector3 start = muzzle != null ? muzzle.position : transform.TransformPoint(muzzleLocal);
        Vector3 end;
        // The spot on the animal the player is looking at (its gaze box), else straight ahead
        // as far as the animal.
        if (Physics.Raycast(head.position, head.forward, out RaycastHit hit, 100f, ~0, QueryTriggerInteraction.Ignore)
            && hit.collider.GetComponentInParent<SizeInteractable>() == target)
            end = hit.point;
        else
            end = head.position + head.forward * Vector3.Distance(head.position, target.transform.position);

        line.SetPosition(0, start);
        line.SetPosition(1, end);
        float w = beamWidth * (1f + flicker * (Mathf.PerlinNoise(Time.time * 25f, 0f) - 0.5f) * 2f);
        line.widthMultiplier = Mathf.Max(0.001f, w);
    }
}
