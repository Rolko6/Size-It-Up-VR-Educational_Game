using UnityEngine;
using TMPro;

// The YOUR HEIGHT page of the main menu: a slider (track + knob) the player sets just by
// looking at it, plus - and + buttons for fine steps of 1 cm.
//   Slider: look at a spot on the track for a moment and the knob glides there; looking
//           away leaves it where it is. (A short delay keeps a gaze that only passes over
//           the track from changing anything.)
//   - / + : normal gaze buttons (1.5 s); keep looking and they repeat.
// Every change is saved (PlayerHeightSettings) and the menu camera moves to the new eye
// height right away (PlayerEyeHeight.Apply).
public class HeightPanel : MonoBehaviour
{
    [Tooltip("The slider's track (needs a BoxCollider covering it for the gaze).")]
    public RectTransform track;
    public RectTransform knob;
    [Tooltip("Optional: the coloured part of the track left of the knob (Image, Filled horizontally).")]
    public UnityEngine.UI.Image fill;
    public TMP_Text valueText;
    [Tooltip("Moves the menu camera to the chosen eye height.")]
    public PlayerEyeHeight eyeHeight;
    public MenuDwellButton minusButton, plusButton;

    [Tooltip("Seconds of looking at the track before the knob starts to follow.")]
    public float gazeDelay = 0.35f;
    [Tooltip("How fast the knob follows the gaze (higher = snappier).")]
    public float followSpeed = 6f;
    [Tooltip("Seconds between repeats while looking at - / + after it fired.")]
    public float repeatInterval = 0.12f;

    float height;
    float gazeSince = -1f;
    int repeatDir;
    float nextRepeat;
    BoxCollider trackCollider;

    void OnEnable()
    {
        height = PlayerHeightSettings.Height;
        if (track != null) trackCollider = track.GetComponent<BoxCollider>();
        Refresh();
    }

    void OnDisable() => PlayerHeightSettings.Save(); // leaving the page (BACK / scene change)

    // Button actions (On Click).
    public void Plus() { Step(+1); }
    public void Minus() { Step(-1); }

    void Step(int dir)
    {
        SetHeight(Mathf.Round(height * 100f + dir) / 100f);
        repeatDir = dir;
        nextRepeat = Time.time + 0.5f;
    }

    void Update()
    {
        // keep stepping while the player keeps looking at the button that just fired
        if (repeatDir != 0)
        {
            MenuDwellButton held = repeatDir > 0 ? plusButton : minusButton;
            if (held == null || CameraInteract.selected != held) repeatDir = 0;
            else if (Time.time >= nextRepeat) { SetHeight(Mathf.Round(height * 100f + repeatDir) / 100f); nextRepeat = Time.time + repeatInterval; }
        }

        // the slider follows the gaze
        Camera cam = Camera.main;
        if (trackCollider == null || cam == null) return;
        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (trackCollider.Raycast(ray, out RaycastHit hit, 20f))
        {
            if (gazeSince < 0f) gazeSince = Time.time;
            if (Time.time - gazeSince < gazeDelay) return;
            Vector3 local = track.InverseTransformPoint(hit.point);
            Rect r = track.rect;
            float t = Mathf.Clamp01((local.x - r.xMin) / r.width);
            float target = Mathf.Lerp(PlayerHeightSettings.Min, PlayerHeightSettings.Max, t);
            float next = Mathf.Lerp(height, target, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));
            if (Mathf.Abs(next - height) > 0.0005f) SetHeight(next);
        }
        else gazeSince = -1f;
    }

    void SetHeight(float h)
    {
        height = Mathf.Clamp(h, PlayerHeightSettings.Min, PlayerHeightSettings.Max);
        PlayerHeightSettings.Height = height;
        if (eyeHeight != null) eyeHeight.Apply();
        Refresh();
    }

    void Refresh()
    {
        float t = Mathf.InverseLerp(PlayerHeightSettings.Min, PlayerHeightSettings.Max, height);
        if (valueText != null) valueText.text = $"<b>{Mathf.RoundToInt(height * 100f)} cm</b>";
        if (fill != null) fill.fillAmount = t;
        if (knob != null && track != null)
        {
            Rect r = track.rect;
            knob.anchoredPosition = new Vector2(Mathf.Lerp(r.xMin, r.xMax, t), knob.anchoredPosition.y);
        }
    }
}
