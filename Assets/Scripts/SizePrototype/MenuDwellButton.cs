using UnityEngine;
using UnityEngine.UI;

// Makes a normal uGUI Button work with the Cardboard gaze, the same way the OK button
// (ConfirmButton) does: it is an Interactive in Dwell mode, so CameraInteract shows its
// dwell circle while the player looks at it and calls Interact() when the time is up.
// Interact() just runs the Button's own On Click list, so what a button does is still set
// up in the Button component (e.g. MainMenu.Play, SizeControlPanel.Submit).
// CameraInteract finds it with a physics raycast, so the button needs a BoxCollider the
// size of its rectangle.
[RequireComponent(typeof(Button))]
public class MenuDwellButton : Interactive
{
    [Tooltip("On: twist & hold - look at the button, tilt the head and hold it until the circle fills (no accidental presses). Off: the old dwell - just looking at it fires it.")]
    public bool useTwistHold = false;

    [Tooltip("Played once when the player's gaze lands on the button (not when it fires). Only for buttons that can be pressed right now. Empty = silent.")]
    public AudioClip hoverSound;
    [Range(0f, 1f)] public float hoverVolume = 1f;
    [Tooltip("Played once when the button fires (the circle is full). Keeps playing even if the button loads another scene. Empty = silent.")]
    public AudioClip clickSound;
    [Range(0f, 1f)] public float clickVolume = 1f;

    AudioSource audioSource;

    void Awake()
    {
        interactModeOverride = useTwistHold ? InteractMode.TwistHold : InteractMode.Dwell;
    }

    // Sent by CameraInteract when the gaze moves onto this button.
    void GazeEnter()
    {
        if (hoverSound == null || !GetComponent<Button>().IsInteractable()) return;
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f; // 2D: same loudness wherever the panel is
        }
        audioSource.PlayOneShot(hoverSound, hoverVolume);
    }

    public new void Interact()
    {
        Button button = GetComponent<Button>();
        if (!button.IsInteractable()) return;
        PlayClick();
        button.onClick.Invoke();
    }

    // On its own little object that survives a scene change (the MENU button loads another
    // scene right away) and removes itself when the sound is over.
    void PlayClick()
    {
        if (clickSound == null) return;
        var go = new GameObject("ButtonClickSound");
        DontDestroyOnLoad(go);
        var src = go.AddComponent<AudioSource>();
        src.spatialBlend = 0f;
        src.PlayOneShot(clickSound, clickVolume);
        Destroy(go, clickSound.length + 0.1f);
    }
}
