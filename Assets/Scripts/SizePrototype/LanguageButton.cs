using UnityEngine;
using UnityEngine.UI;

// One flag button in the main menu (English / Finnish). Its Button's On Click calls Select()
// (it works with look + tap through MenuDwellButton, like the other menu buttons).
// The flag of the language in use has a yellow frame and full colour; the other flag is
// a bit smaller and dimmed.
public class LanguageButton : MonoBehaviour
{
    public Language language;
    [Tooltip("Yellow frame around the flag, shown only for the language in use.")]
    public Image frame;
    [Tooltip("The flag picture.")]
    public Image flag;
    [Range(0f, 1f)] public float inactiveAlpha = 0.45f;
    public float inactiveScale = 0.85f;

    void OnEnable()
    {
        Lang.Changed += Refresh;
        Refresh();
    }

    void OnDisable() => Lang.Changed -= Refresh;

    // Button action (On Click).
    public void Select() => Lang.Set(language);

    void Refresh()
    {
        bool on = Lang.Current == language;
        if (frame != null) frame.enabled = on;
        if (flag != null)
        {
            Color c = flag.color;
            c.a = on ? 1f : inactiveAlpha;
            flag.color = c;
        }
        transform.localScale = Vector3.one * (on ? 1f : inactiveScale);
    }
}
