using UnityEngine;

// Makes a normal uGUI Button usable with the Cardboard gaze controls: look at it for the
// dwell time (CameraInteract shows the filling circle) and it is clicked, running the
// Button's own onClick. Mouse clicks through the EventSystem keep working too (handy in
// the editor). CameraInteract finds things with a physics raycast, so this adds a thin
// BoxCollider matching the button's rectangle.
[RequireComponent(typeof(UnityEngine.UI.Button))]
public class GazeButton : Interactive
{
    [Tooltip("Tint while the player's gaze is on the button.")]
    public Color gazeTint = new Color(1f, 1f, 0.75f);

    UnityEngine.UI.Button button;
    BoxCollider box;
    bool wasGazed;

    void Awake()
    {
        interactModeOverride = InteractMode.Dwell;
        button = GetComponent<UnityEngine.UI.Button>();
        FitCollider();
    }

    // Called by CameraInteract (SendMessage) once the dwell timer completes.
    public new void Interact()
    {
        if (button != null && button.IsInteractable())
            button.onClick.Invoke();
    }

    void Update()
    {
        bool gazed = CameraInteract.selected == this;
        if (gazed == wasGazed) return;
        wasGazed = gazed;
        if (button != null && button.targetGraphic != null)
            button.targetGraphic.CrossFadeColor(gazed && button.IsInteractable() ? gazeTint : Color.white, 0.1f, true, true);
    }

    public void FitCollider()
    {
        var rt = (RectTransform)transform;
        if (box == null) box = GetComponent<BoxCollider>();
        if (box == null) box = gameObject.AddComponent<BoxCollider>();
        Rect r = rt.rect;
        box.center = new Vector3(r.center.x, r.center.y, 0f);
        box.size = new Vector3(r.width, r.height, 10f);
    }
}
