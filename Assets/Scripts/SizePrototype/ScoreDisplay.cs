using UnityEngine;
using TMPro;

// Floating result card shown after the player confirms a guess: their guessed height, the
// real height, how far off they were, and 0-3 stars. It places itself just above the
// taller of (guessed object, real-size ghost) and turns to face the player.
// The stars are simple generated meshes, because the default TMP font has no star glyph.
public class ScoreDisplay : MonoBehaviour
{
    public TextMeshPro text;
    [Tooltip("Unlit material the stars are made from (tinted on/off). Referenced here so it ships in builds.")]
    public Material starMaterial;
    [Tooltip("Gap (m) between the top of the taller model and the bottom of the card.")]
    public float heightAboveModel = 0.25f;
    public float starSize = 0.12f;
    public float starSpacing = 0.3f;
    public Color starOnColor = new Color(1f, 0.82f, 0.1f);
    public Color starOffColor = new Color(0.35f, 0.35f, 0.4f);

    readonly GameObject[] stars = new GameObject[3];
    Material starOn, starOff;
    bool showing;

    void Awake()
    {
        if (stars[0] == null) BuildStars();
        if (!showing) gameObject.SetActive(false);
    }

    public void Show(float guessMeters, float realMeters, int starCount, Vector3 anchor, float modelTopY)
    {
        showing = true;
        if (stars[0] == null) BuildStars();
        gameObject.SetActive(true);

        float diffPercent = (guessMeters / realMeters - 1f) * 100f;
        string verdict = starCount == 3 ? "Excellent!" : starCount == 2 ? "Close!" : starCount == 1 ? "Not bad" : "Way off";
        if (text != null)
        {
            text.text =
                $"<b>{verdict}</b>\n" +
                $"Your guess: <b>{guessMeters:0.00} m</b>\n" +
                $"Real size: <b><color=#8CCBFF>{realMeters:0.00} m</color></b>\n" +
                $"<size=80%>{(diffPercent >= 0 ? "+" : "")}{diffPercent:0}% {(diffPercent >= 0 ? "too big" : "too small")}</size>";
        }

        for (int i = 0; i < stars.Length; i++)
            stars[i].GetComponent<MeshRenderer>().sharedMaterial = i < starCount ? starOn : starOff;

        // Hover above the taller model, turned to face the player (yaw only, stays upright).
        transform.position = new Vector3(anchor.x, modelTopY + heightAboveModel, anchor.z);
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 toCam = cam.transform.position - transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
        }
    }

    public void Hide()
    {
        showing = false;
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
