using UnityEngine;
using UnityEngine.UI;

// A tiny animation for the HOW TO PLAY cards: shows the frames (screenshots from the game)
// one after another on a UI Image, like a flipbook. Cheaper than a video on the phone.
//   - Finnish frames are used instead when the game is in Finnish (screenshots with Finnish
//     buttons); leave them empty when the pictures have no text.
//   - Ping-pong plays the frames forwards and then backwards (small -> big -> small).
//   - Tilt icon: an icon (e.g. a head) that leans right while the frames play forwards and
//     left while they play backwards, to show "tilt your head right = bigger".
[RequireComponent(typeof(Image))]
public class TutorialFlipbook : MonoBehaviour
{
    public Sprite[] frames;
    [Tooltip("Optional: frames with Finnish texts, used when the game is in Finnish.")]
    public Sprite[] framesFinnish;
    [Tooltip("Seconds per frame.")]
    public float frameTime = 1f;
    [Tooltip("How much longer the first and the last frame stay (1 = as long as the others).")]
    public float holdEnds = 1.5f;
    [Tooltip("Play forwards, then backwards, instead of jumping back to the first frame.")]
    public bool pingPong;

    [Header("Tilt icon (optional)")]
    public RectTransform tiltIcon;
    [Tooltip("Lean of the icon in degrees: to the right while playing forwards, to the left backwards.")]
    public float tiltDegrees = 20f;

    Image image;
    int index, dir = 1;
    float timer, angle;

    void OnEnable()
    {
        image = GetComponent<Image>();
        index = 0; dir = 1; timer = 0f; angle = 0f;
        Show();
    }

    Sprite[] Current => Lang.Finnish && framesFinnish != null && framesFinnish.Length > 0 ? framesFinnish : frames;

    void Update()
    {
        Sprite[] set = Current;
        if (set == null || set.Length == 0) return;
        if (index >= set.Length) index = 0;

        timer += Time.unscaledDeltaTime;
        bool atEnd = index == 0 || index == set.Length - 1;
        if (set.Length > 1 && timer >= frameTime * (atEnd ? holdEnds : 1f))
        {
            timer = 0f;
            if (pingPong)
            {
                if (index + dir >= set.Length || index + dir < 0) dir = -dir;
                index += dir;
            }
            else index = (index + 1) % set.Length;
            Show();
        }

        if (tiltIcon != null)
        {
            // Right lean = clockwise on screen (the icon is a head seen from behind).
            float target = (pingPong ? dir : 1) > 0 ? -tiltDegrees : tiltDegrees;
            angle = Mathf.Lerp(angle, target, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            tiltIcon.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    void Show()
    {
        Sprite[] set = Current;
        if (image != null && set != null && set.Length > 0) image.sprite = set[Mathf.Clamp(index, 0, set.Length - 1)];
    }
}
