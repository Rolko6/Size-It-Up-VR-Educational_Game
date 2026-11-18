using TMPro;
using UnityEngine;

public class FrameRateSetup : MonoBehaviour
{
    [Header("FPS counter (debug)")]
    [Tooltip("Ukáže FPS text pred kamerou. Zapnuté iba v scénach, kde to chceme merať.")]
    public bool showFps = false;
    [Tooltip("Ako často sa hodnota obnoví (s).")]
    public float updateInterval = 0.5f;
    [Tooltip("Pozícia textu voči kamere (m). Kúsok dole, aby nezavadzal.")]
    public Vector3 offsetFromCamera = new Vector3(0f, -0.12f, 0.6f);
    public float fontSize = 0.35f;

    TextMeshPro label;
    Transform cam;
    int frames;
    float elapsed;
    float worstFrame;

    void Awake()
    {
        QualitySettings.vSyncCount = 0;      // na mobile musí byť 0, inak sa targetFrameRate ignoruje
        Application.targetFrameRate = 120;    // alebo 120
    }

    void Update()
    {
        if (!showFps) return;

        float dt = Time.unscaledDeltaTime;
        frames++;
        elapsed += dt;
        if (dt > worstFrame) worstFrame = dt;

        if (elapsed < updateInterval) return;

        if (EnsureLabel())
        {
            float fps = frames / elapsed;
            float avgMs = elapsed * 1000f / frames;
            float hz = (float)Screen.currentResolution.refreshRateRatio.value;

            // zelená = drží obnovovaciu frekvenciu displeja, žltá = mierne padá, červená = výrazne padá
            string color = hz <= 0f || fps >= hz * 0.95f ? "#4CFF6A" : fps >= hz * 0.75f ? "#FFD84C" : "#FF5A4C";
            label.text = $"<color={color}><b>{fps:0} FPS</b></color>\n" +
                         $"avg {avgMs:0.0} ms | max {worstFrame * 1000f:0.0} ms\n" +
                         $"display {hz:0} Hz | target {Application.targetFrameRate}";
        }

        frames = 0;
        elapsed = 0f;
        worstFrame = 0f;
    }

    // Kamera v Cardboard scéne nemusí existovať hneď v Awake, preto sa text vytvorí až keď je kamera k dispozícii.
    bool EnsureLabel()
    {
        if (label != null) return true;

        if (cam == null)
        {
            Camera c = Camera.main;
            if (c == null) c = FindAnyObjectByType<Camera>();
            if (c == null) return false;
            cam = c.transform;
        }

        var go = new GameObject("FpsCounter");
        go.transform.SetParent(cam, false);
        go.transform.localPosition = offsetFromCamera;
        go.transform.localRotation = Quaternion.identity;

        label = go.AddComponent<TextMeshPro>();
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = Color.white;
        label.outlineWidth = 0.2f;
        label.outlineColor = Color.black;
        label.rectTransform.sizeDelta = new Vector2(0.5f, 0.1f);

        var r = label.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return true;
    }

    void OnDisable()
    {
        if (label != null) label.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        if (label != null) label.gameObject.SetActive(true);
    }
}
