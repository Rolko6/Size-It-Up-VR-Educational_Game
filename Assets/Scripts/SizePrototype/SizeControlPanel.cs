using UnityEngine;

// Game flow + the in-world controls.
//   Intro screen - shows the rules when the scene starts; resizing is locked until the
//                  player looks at START. "? RULES" on the side panel opens it again.
//   Submit       - locks in the current guess: shows the real-size ghost and the score
//                  (the scoring lives in ConfirmButton).
//   Restart      - starts a fresh round: hides the result and gives the object a new
//                  random wrong size.
// Wire the buttons' onClick to Submit() / Restart() / ShowRules() / StartGame().
public class SizeControlPanel : MonoBehaviour
{
    public SizeInteractable target;
    [Tooltip("Does the scoring and shows the result card.")]
    public ConfirmButton confirm;
    public UnityEngine.UI.Button submitButton;
    public UnityEngine.UI.Button restartButton;

    [Header("Intro / rules screen")]
    [Tooltip("Rules screen shown at the start. Leave empty to start playing right away.")]
    public GameObject introPanel;
    public bool showIntroOnStart = true;
    [Tooltip("Hide the animal (and its ghost) while the rules are open: a big random start size could otherwise poke through the rules screen. It appears when the player looks at START.")]
    public bool hideTargetDuringRules = true;

    [Header("Main menu scene")]
    [Tooltip("Scene the MENU button goes back to (when there is no in-scene intro panel).")]
    public string menuSceneName = "MainMenu";

    public bool IntroOpen => introPanel != null && introPanel.activeSelf;

    // MENU button: open the in-scene intro panel if there is one, otherwise go back to the
    // main menu scene (the round starts over when the player returns).
    public void OpenMainMenu()
    {
        if (introPanel != null) ShowRules();
        else if (!string.IsNullOrEmpty(menuSceneName))
            UnityEngine.SceneManagement.SceneManager.LoadScene(menuSceneName);
    }

    void Start()
    {
        if (introPanel != null)
        {
            if (showIntroOnStart) ShowRules();
            else StartGame();
        }
        RefreshButtons();
    }

    public void ShowRules()
    {
        if (introPanel != null) introPanel.SetActive(true);
        if (target != null) target.inputEnabled = false;
        SetTargetVisible(false);
        RefreshButtons();
    }

    public void StartGame()
    {
        if (introPanel != null) introPanel.SetActive(false);
        if (target != null) target.inputEnabled = true;
        SetTargetVisible(true);
        RefreshButtons();
    }

    // forceRenderingOff only stops drawing; the renderers stay enabled, so measuring keeps
    // working. The colliders are switched off too: a big animal's collider can reach in
    // front of the menu and would block the player's gaze to its buttons.
    readonly System.Collections.Generic.List<Collider> hiddenColliders = new System.Collections.Generic.List<Collider>();

    void SetTargetVisible(bool visible)
    {
        if (!hideTargetDuringRules || target == null) return;
        foreach (Renderer r in target.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = !visible;
        if (target.Ghost != null)
            foreach (Renderer r in target.Ghost.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = !visible;

        if (!visible)
        {
            foreach (Collider c in target.GetComponentsInChildren<Collider>())
                if (c.enabled) { c.enabled = false; hiddenColliders.Add(c); }
        }
        else
        {
            foreach (Collider c in hiddenColliders) if (c != null) c.enabled = true;
            hiddenColliders.Clear();
        }
    }

    public void Submit()
    {
        if (target == null || target.Revealed || IntroOpen) return;
        if (confirm != null)
        {
            if (confirm.target == null) confirm.target = target;
            confirm.Interact();
        }
        else
        {
            target.Reveal();
        }
        RefreshButtons();
    }

    public void Restart()
    {
        if (target == null || IntroOpen) return;
        target.ResetGuess();
        if (confirm != null && confirm.scoreDisplay != null) confirm.scoreDisplay.Hide();
        RefreshButtons();
    }

    // Submit only makes sense before the reveal; after it, Restart is the way forward.
    // While the rules are open, neither does anything.
    void RefreshButtons()
    {
        if (submitButton != null) submitButton.interactable = target != null && !target.Revealed && !IntroOpen;
        if (restartButton != null) restartButton.interactable = target != null && !IntroOpen;
    }
}
