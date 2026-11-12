using UnityEngine;

// Makes a normal uGUI Button usable with the Cardboard gaze controls, and gives it clear
// feedback: while the player looks at it, it grows a little, brightens, and a bar fills
// up across it for the dwell time. When the bar is full the Button's own onClick runs.
// Mouse clicks through the EventSystem keep working too (handy in the editor). CameraInteract finds things with a physics raycast, so this adds
// a thin BoxCollider matching the button's rectangle.
[RequireComponent(typeof(UnityEngine.UI.Button))]
public class GazeButton : Interactive
{
    [Tooltip("Tint while the player's gaze is on the button.")]
    public Color gazeTint = new Color(1f, 1f, 0.8f);
    [Tooltip("How much bigger the button gets while looked at.")]
    public float gazeScale = 1.08f;
    [Tooltip("Show a bar filling across the button during the dwell time.")]
    public bool showDwellProgress = true;
    public Color dwellBarColor = new Color(1f, 1f, 1f, 0.28f);

    // After any gaze click, no button can fire again until the head has moved a bit.
    // Without this, a click that swaps the page (HOW TO PLAY -> BACK, BACK -> QUIT...) leaves
    // the gaze resting on whatever new button appeared under it, which then fires too.
    const float LookAwayDegrees = 4f;
    static bool lockedAfterClick;
    static Vector3 lockDirection;
    // The button clicked last can't fire again until the gaze has left it once
    // (small head jitter must not repeat e.g. RESTART).
    static GazeButton lastClicked;
    // Also locked when the game starts: whatever button happens to be straight ahead
    // must not fire before the player has moved their head at all.
    static bool armedAtStart;

    // Statics survive between Play sessions when domain reload is off; start clean.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        lockedAfterClick = false;
        lastClicked = null;
        armedAtStart = false;
    }

    UnityEngine.UI.Button button;
    BoxCollider box;
    RectTransform dwellBar;
    bool wasGazed;
    float gazeStart;
    Vector3 baseScale;

    void Awake()
    {
        interactModeOverride = InteractMode.Dwell;
        button = GetComponent<UnityEngine.UI.Button>();
        baseScale = transform.localScale;
        if (showDwellProgress) CreateDwellBar();
    }

    void Start()
    {
        FitCollider();
    }

    // Layout Groups size their children during the canvas update, which can happen after
    // Start; refit the gaze collider whenever the button's rectangle changes.
    void OnRectTransformDimensionsChange()
    {
        FitCollider();
    }

    void OnDisable()
    {
        // Leave a clean state if the page/menu is hidden mid-gaze.
        if (lastClicked == this) lastClicked = null;
        wasGazed = false;
        transform.localScale = baseScale;
        SetBar(0f);
        if (button != null && button.targetGraphic != null)
            button.targetGraphic.CrossFadeColor(Color.white, 0f, true, true);
    }

    // CameraInteract sends this when its own dwell timer runs out. We ignore it and click
    // from Update when our bar is full instead, so the bar and the click always agree
    // (CameraInteract won't re-fire for the same target, which could leave a full bar
    // that does nothing).
    public new void Interact() { }

    void Click()
    {
        Camera cam = Camera.main;
        lockedAfterClick = cam != null;
        if (cam != null) lockDirection = cam.transform.forward;
        lastClicked = this;
        SetBar(0f);
        button.onClick.Invoke();
    }

    void Update()
    {
        Camera cam = Camera.main;
        if (!armedAtStart && cam != null)
        {
            armedAtStart = true;
            lockedAfterClick = true;
            lockDirection = cam.transform.forward;
        }
        if (lockedAfterClick && (cam == null || Vector3.Angle(cam.transform.forward, lockDirection) > LookAwayDegrees))
            lockedAfterClick = false;
        bool looking = CameraInteract.selected == this;
        if (lastClicked == this && !looking) lastClicked = null;

        bool gazed = looking && !lockedAfterClick && lastClicked != this && button != null && button.IsInteractable();
        if (gazed != wasGazed)
        {
            wasGazed = gazed;
            gazeStart = Time.time;
            if (button != null && button.targetGraphic != null)
                button.targetGraphic.CrossFadeColor(gazed ? gazeTint : Color.white, 0.1f, true, true);
        }

        // Smooth grow/shrink.
        Vector3 target = gazed ? baseScale * gazeScale : baseScale;
        transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-15f * Time.deltaTime));

        float dwell = Mathf.Max(0.01f, CameraInteract.dwellTimer);
        float progress = gazed ? Mathf.Clamp01((Time.time - gazeStart) / dwell) : 0f;
        SetBar(progress);
        if (gazed && progress >= 1f) Click();
    }

    void CreateDwellBar()
    {
        var go = new GameObject("DwellBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        go.layer = gameObject.layer;
        dwellBar = (RectTransform)go.transform;
        dwellBar.SetParent(transform, false);
        dwellBar.SetSiblingIndex(0); // behind the label
        dwellBar.anchorMin = Vector2.zero;
        dwellBar.anchorMax = new Vector2(0f, 1f);
        dwellBar.offsetMin = Vector2.zero;
        dwellBar.offsetMax = Vector2.zero;
        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.color = dwellBarColor;
        img.raycastTarget = false;
    }

    void SetBar(float t)
    {
        if (dwellBar != null) dwellBar.anchorMax = new Vector2(t, 1f);
    }

    public void FitCollider()
    {
        var rt = transform as RectTransform;
        if (rt == null) return;
        Rect r = rt.rect;
        if (r.width <= 0f || r.height <= 0f) return; // not laid out yet; keep the previous size
        if (box == null) box = GetComponent<BoxCollider>();
        if (box == null) box = gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(r.center.x, r.center.y, 0f);
        box.size = new Vector3(r.width, r.height, 10f);
    }
}
