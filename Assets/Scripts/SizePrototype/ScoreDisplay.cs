using UnityEngine;
using TMPro;

// Floating result card shown after the player confirms a guess: the animal's name, their
// guessed height, the real height, how far off they were, and 0-3 stars. With "Follow
// Model" on it places itself just above the taller of (guessed object, real-size ghost)
// and turns to face the player; with it off it stays where it was placed in the scene
// (e.g. next to the control panel, so it is in view even for huge animals).
// The stars are simple generated meshes, because the default TMP font has no star glyph -
// or, on a world-space Canvas card, UI Images (starImages) that are just tinted on/off.
public class ScoreDisplay : MonoBehaviour
{
    [Tooltip("3D TextMeshPro or Canvas TextMeshProUGUI.")]
    public TMP_Text text;
    [Tooltip("Optional: UI star Images on a Canvas card. When set, these are tinted instead of building mesh stars.")]
    public UnityEngine.UI.Image[] starImages;
    [Tooltip("Unlit material the stars are made from (tinted on/off). Referenced here so it ships in builds.")]
    public Material starMaterial;
    [Tooltip("The player's head camera the card turns to face. Leave empty to use Camera.main, then any active camera.")]
    public Transform viewer;
    [Tooltip("On: the card floats above the animal. Off: it stays where it is placed in the scene (keeps its position and rotation).")]
    public bool followModel = true;
    [Tooltip("Gap (m) between the top of the taller model and the bottom of the card (only with Follow Model).")]
    public float heightAboveModel = 0.25f;
    [Tooltip("Show the animal's name as the card's title.")]
    public bool showName = true;
    public float starSize = 0.12f;
    public float starSpacing = 0.3f;
    public Color starOnColor = new Color(1f, 0.82f, 0.1f);
    public Color starOffColor = new Color(0.35f, 0.35f, 0.4f);

    [Header("Before submit")]
    [Tooltip("Show the card before SUBMIT too, with grey stars and the message below, following the top of the animal while it is resized.")]
    public bool showBeforeSubmit = false;
    [TextArea(2, 4)]
    public string pendingMessage = "<b>How tall is it really?</b>\nResize it, then SUBMIT\nto see your score.";

    readonly GameObject[] stars = new GameObject[3];
    Material starOn, starOff;
    bool showing;
    SizeInteractable following; // set while the "before submit" card tracks the animal

    bool UseUIStars => starImages != null && starImages.Length > 0;

    void Awake()
    {
        if (!UseUIStars && stars[0] == null) BuildStars();
        if (!showing) gameObject.SetActive(false);
    }

    // Before SUBMIT: grey stars + pendingMessage, kept above the animal while it is resized.
    // Hides the card instead when showBeforeSubmit is off (the old behaviour).
    public void ShowPending(SizeInteractable target)
    {
        if (!showBeforeSubmit || target == null) { Hide(); return; }
        showing = true;
        following = target;
        if (!UseUIStars && stars[0] == null) BuildStars();
        gameObject.SetActive(true);

        if (text != null) text.text = Title(target.DisplayName) + pendingMessage;
        SetStars(0);
        FollowTarget();
    }

    string Title(string animalName)
    {
        if (!showName || string.IsNullOrEmpty(animalName)) return "";
        return $"<size=120%><b><color=#FFD84D>{animalName.ToUpperInvariant()}</color></b></size>\n";
    }

    void LateUpdate()
    {
        FollowTarget();
    }

    // Only once the animal's own Start has run (StartSize set): reading its size earlier
    // would make it measure itself before its idle pose is applied.
    void FollowTarget()
    {
        if (followModel && following != null && following.StartSize > 0f)
            PlaceAbove(following.transform.position, following.floorY + following.CurrentHeight);
    }

    public void Show(float guessMeters, float realMeters, int starCount, Vector3 anchor, float modelTopY, string animalName = null)
    {
        showing = true;
        following = null;
        if (!UseUIStars && stars[0] == null) BuildStars();
        gameObject.SetActive(true);

        float diffPercent = (guessMeters / realMeters - 1f) * 100f;
        string verdict = starCount == 3 ? "Excellent!" : starCount == 2 ? "Close!" : starCount == 1 ? "Not bad" : "Way off";
        if (text != null)
        {
            text.text =
                Title(animalName) +
                $"<b>{verdict}</b>\n" +
                $"Your guess: <b>{guessMeters:0.00} m</b>\n" +
                $"Real size: <b><color=#8CCBFF>{realMeters:0.00} m</color></b>\n" +
                $"<size=80%>{(diffPercent >= 0 ? "+" : "")}{diffPercent:0}% {(diffPercent >= 0 ? "too big" : "too small")}</size>";
        }

        SetStars(starCount);
        if (followModel) PlaceAbove(anchor, modelTopY);
    }

    void SetStars(int starCount)
    {
        if (UseUIStars)
        {
            for (int i = 0; i < starImages.Length; i++)
                if (starImages[i] != null) starImages[i].color = i < starCount ? starOnColor : starOffColor;
        }
        else
        {
            for (int i = 0; i < stars.Length; i++)
                stars[i].GetComponent<MeshRenderer>().sharedMaterial = i < starCount ? starOn : starOff;
        }
    }

    // Hover above the model, turned to face the player (yaw only, stays upright).
    void PlaceAbove(Vector3 anchor, float modelTopY)
    {
        transform.position = new Vector3(anchor.x, modelTopY + heightAboveModel, anchor.z);
        Transform cam = FindViewer();
        if (cam != null)
        {
            Vector3 toCam = cam.position - transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
        }
    }

    // On some XR devices Camera.main can come back empty, which left the card unturned
    // (and so seen from behind). Prefer the assigned viewer, then fall back.
    bool warnedNoViewer;
    Transform FindViewer()
    {
        if (viewer != null) return viewer;
        Camera cam = Camera.main;
        if (cam == null) cam = FindAnyObjectByType<Camera>();
        if (cam != null) return cam.transform;
        if (!warnedNoViewer)
        {
            warnedNoViewer = true;
            Debug.LogWarning("ScoreDisplay: no camera found to face, the card keeps its scene rotation.", this);
        }
        return null;
    }

    public void Hide()
    {
        showing = false;
        following = null;
        gameObject.SetActive(false);
    }

    void BuildStars()
    {
        Material baseMat = starMaterial != null ? starMaterial : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        starOn = new Material(baseMat) { color = starOnColor };
        starOff = new Material(baseMat) { color = starOffColor };
        Mesh mesh = CreateStarMesh();

        for (int i = 0; i < stars.Length; i++)
        {
            var star = new GameObject("Star" + (i + 1), typeof(MeshFilter), typeof(MeshRenderer));
            star.transform.SetParent(transform, false);
            star.transform.localPosition = new Vector3((i - 1) * starSpacing, starSize, 0f);
            star.transform.localScale = Vector3.one * starSize;
            star.GetComponent<MeshFilter>().sharedMesh = mesh;
            var mr = star.GetComponent<MeshRenderer>();
            mr.sharedMaterial = starOff;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            stars[i] = star;
        }
    }

    // Flat 5-pointed star in the XY plane, radius 1, visible from both sides.
    static Mesh CreateStarMesh()
    {
        const int points = 5;
        var verts = new Vector3[points * 2 + 1];
        verts[0] = Vector3.zero;
        for (int i = 0; i < points * 2; i++)
        {
            float r = i % 2 == 0 ? 1f : 0.45f;
            float a = Mathf.PI / 2f + i * Mathf.PI / points;
            verts[i + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
        }
        var tris = new int[points * 2 * 6];
        for (int i = 0; i < points * 2; i++)
        {
            int a = i + 1, b = (i + 1) % (points * 2) + 1;
            tris[i * 6 + 0] = 0; tris[i * 6 + 1] = a; tris[i * 6 + 2] = b;
            tris[i * 6 + 3] = 0; tris[i * 6 + 4] = b; tris[i * 6 + 5] = a;
        }
        var mesh = new Mesh { name = "Star", vertices = verts, triangles = tris };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
