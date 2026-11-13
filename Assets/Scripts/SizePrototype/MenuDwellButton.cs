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
    void Awake()
    {
        interactModeOverride = InteractMode.Dwell;
    }

    public new void Interact()
    {
        Button button = GetComponent<Button>();
        if (button.IsInteractable()) button.onClick.Invoke();
    }
}
