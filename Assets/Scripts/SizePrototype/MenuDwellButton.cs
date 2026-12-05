using UnityEngine;
using UnityEngine.UI;

// Makes a normal uGUI Button work with the Cardboard gaze + tap, the same way the floor
// teleport (TeleportArea) and the OK button (ConfirmButton) do: it is an Interactive in Press
// mode, so TriggerInteract shows the press reticle while the player looks at it and calls
// Interact() when the player taps the screen (Cardboard button).
// Interact() just runs the Button's own On Click list, so what a button does is still set
// up in the Button component (e.g. MainMenu.Play, SizeControlPanel.Submit).
// CameraInteract finds it with a physics raycast, so the button needs a BoxCollider the
// size of its rectangle.
[RequireComponent(typeof(Button))]
public class MenuDwellButton : Interactive
{
    [Tooltip("Not used any more: buttons now fire on a tap (Press mode). Kept so existing scenes keep their serialized value.")]
    public bool useTwistHold = false;

    [Tooltip("Played once when the player's gaze lands on the button (not when it fires). Only for buttons that can be pressed right now. Empty = silent.")]
    public AudioClip hoverSound;
    [Range(0f, 1f)] public float hoverVolume = 1f;
    [Tooltip("Played once when the button fires (on the tap). Keeps playing even if the button loads another scene. Empty = silent.")]
    public AudioClip clickSound;
    [Range(0f, 1f)] public float clickVolume = 1f;

    AudioSource audioSource;

    void Awake()
    {
        // Look at the button and tap (like the teleport).
        interactModeOverride = InteractMode.Press;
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
