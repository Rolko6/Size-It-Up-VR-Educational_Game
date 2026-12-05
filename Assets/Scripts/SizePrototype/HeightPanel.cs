using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// The YOUR HEIGHT page of the main menu: - and + buttons change the height, the slider
// (track + knob) only shows it.
//   - / + : look and tap for 1 cm; keep the finger on the screen (and keep looking) and
//           they repeat faster.
// Every change is saved (PlayerHeightSettings) and the menu camera moves to the new eye
// height right away (PlayerEyeHeight.Apply).
public class HeightPanel : MonoBehaviour
{
    [Tooltip("The slider's track (only shows the height).")]
    public RectTransform track;
    public RectTransform knob;
    [Tooltip("Optional: the coloured part of the track left of the knob (Image, Filled horizontally).")]
    public UnityEngine.UI.Image fill;
    public TMP_Text valueText;
    [Tooltip("Moves the menu camera to the chosen eye height.")]
    public PlayerEyeHeight eyeHeight;
    public MenuDwellButton minusButton, plusButton;

    [Tooltip("Seconds between repeats while the tap is held on - / +.")]
    public float repeatInterval = 0.12f;

    float height;
    int repeatDir;
    float nextRepeat;

    void OnEnable()
    {
        height = PlayerHeightSettings.Height;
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
        // keep stepping while the player holds the tap and keeps looking at the button that just fired
        if (repeatDir != 0)
        {
            MenuDwellButton held = repeatDir > 0 ? plusButton : minusButton;
            if (held == null || CameraInteract.selected != held || !TapHeld()) repeatDir = 0;
            else if (Time.time >= nextRepeat) { SetHeight(Mathf.Round(height * 100f + repeatDir) / 100f); nextRepeat = Time.time + repeatInterval; }
        }
    }

    // Finger still on the screen (Cardboard button held); mouse in the editor.
    static bool TapHeld()
    {
        if (Touchscreen.current != null) return Touchscreen.current.primaryTouch.press.isPressed;
        return Mouse.current != null && Mouse.current.leftButton.isPressed;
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
