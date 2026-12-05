using UnityEngine;

// Game flow + the in-world controls.
//   Intro screen - shows the rules when the scene starts; resizing is locked until the
//                  player looks at START. "? RULES" on the side panel opens it again.
//   Submit       - locks in the current guess: shows the real-size ghost and the score
//                  (the scoring lives in ConfirmButton).
//   Restart      - starts a fresh round: hides the result and gives the object a new
//                  random wrong size.
//   Next         - unlocked after Submit: swaps in the next animal from the AnimalSequence
//                  (behind a quick fade, moving the player back for big animals when a
//                  ViewpointPlacer is set).
// Wire the buttons' onClick to Submit() / Restart() / Next() / ShowRules() / StartGame().
public class SizeControlPanel : MonoBehaviour
{
    [Tooltip("The object being sized. Filled in automatically when an Animal Sequence is set.")]
    public SizeInteractable target;
    [Tooltip("Does the scoring and shows the result card.")]
    public ConfirmButton confirm;
    [Tooltip("Optional: hands out the animals one after another. When set, the first one is created at start and NEXT moves on.")]
    public AnimalSequence sequence;
    public UnityEngine.UI.Button submitButton;
    public UnityEngine.UI.Button restartButton;
    public UnityEngine.UI.Button nextButton;

    [Header("Viewpoint")]
    [Tooltip("Optional: moves the player (with this panel and the score card) back for big animals so the whole animal is in view.")]
    public ViewpointPlacer viewpoint;
    [Tooltip("Optional: fades the view to black while the next animal appears and the player is moved.")]
    public ScreenFader fader;

    [Header("Intro / rules screen")]
    [Tooltip("Rules screen shown at the start. Leave empty to start playing right away.")]
    public GameObject introPanel;
    public bool showIntroOnStart = true;
    [Tooltip("Hide the animal (and its ghost) while the rules are open: a big random start size could otherwise poke through the rules screen. It appears when the player looks at START.")]
    public bool hideTargetDuringRules = true;

    [Header("Name puzzle")]
    [Tooltip("Optional: after SUBMIT the player spells the animal's name with letter cubes; NEXT unlocks when it is done. The name on the score card shows \"???\" until then.")]
    public NamePuzzle namePuzzle;

    bool PuzzleOn => namePuzzle != null && namePuzzle.isActiveAndEnabled;
    bool NameDone => !PuzzleOn || namePuzzle.IsSolvedFor(target);

    [Header("Main menu scene")]
    [Tooltip("Scene the MENU button goes back to (when there is no in-scene intro panel).")]
    public string menuSceneName = "MainMenu";

    public bool IntroOpen => introPanel != null && introPanel.activeSelf;

    ScoreDisplay Score => confirm != null ? confirm.scoreDisplay : null;

    // Before the reveal: the "submit to see your score" card (or nothing, if the
    // ScoreDisplay has showBeforeSubmit off). Hidden while the rules are open.
    void ShowPendingScore()
    {
        if (Score == null) return;
        if (target != null && !target.Revealed && !IntroOpen) Score.ShowPending(target);
        else if (target == null || !target.Revealed) Score.Hide();
    }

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
        if (namePuzzle != null) namePuzzle.Finished += OnNameSolved;
        if (sequence != null) SetTarget(sequence.SpawnFirst());
        if (introPanel != null)
        {
            if (showIntroOnStart) ShowRules();
            else StartGame();
        }
        RefreshButtons();
        if (viewpoint != null && target != null) StartCoroutine(PlaceFirst());
    }

    // True while the view is faded out and the next animal is being set up.
    bool switching;
    public bool IsSwitching => switching;

    // The first animal: start black, wait one frame so the animal has measured itself,
    // put the player at the right distance, then fade in.
    System.Collections.IEnumerator PlaceFirst()
    {
        switching = true;
        RefreshButtons();
        if (fader != null) fader.SetBlack();
        yield return null;
        if (target != null) viewpoint.PlaceFor(target);
        if (fader != null) yield return fader.FadeIn();
        switching = false;
        RefreshButtons();
    }

    System.Collections.IEnumerator NextRoutine()
    {
        switching = true;
        RefreshButtons();
        if (fader != null) yield return fader.FadeOut();
        SetTarget(sequence.SpawnNext());
        if (viewpoint != null && target != null)
        {
            yield return null; // the new animal's Start measures it
            viewpoint.PlaceFor(target);
        }
        if (fader != null) yield return fader.FadeIn();
        switching = false;
        RefreshButtons();
    }

    public void ShowRules()
    {
        if (introPanel != null) introPanel.SetActive(true);
        if (target != null) target.inputEnabled = false;
        SetTargetVisible(false);
        ShowPendingScore();
        RefreshButtons();
    }

    public void StartGame()
    {
        if (introPanel != null) introPanel.SetActive(false);
        if (target != null) target.inputEnabled = true;
        SetTargetVisible(true);
        ShowPendingScore();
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
        if (target == null || target.Revealed || IntroOpen || switching) return;
        if (confirm != null)
        {
            if (confirm.target == null) confirm.target = target;
            confirm.Interact();
        }
        else
        {
            target.Reveal();
        }
        if (PuzzleOn && target.Revealed && !NameDone) namePuzzle.Begin(target);
        RefreshButtons();
    }

    // The name was spelled: show it on the score card (with the bonus) and unlock NEXT.
    void OnNameSolved()
    {
        if (Score != null) Score.SetNameHidden(false, "<color=#FFD84D><b>" + Lang.T("Name: +1 bonus!", "Nimi: +1 bonus!") + "</b></color>");
        RefreshButtons();
    }

    public void Restart()
    {
        if (target == null || IntroOpen || switching) return;
        if (namePuzzle != null) namePuzzle.Clear(); // a solved name stays solved
        target.ResetGuess();
        ShowPendingScore();
        RefreshButtons();
    }

    // Only after the reveal: the player has seen the real size before moving on.
    public void Next()
    {
        if (sequence == null || target == null || !target.Revealed || IntroOpen || switching) return;
        if (viewpoint != null || fader != null) { StartCoroutine(NextRoutine()); return; }
        SetTarget(sequence.SpawnNext());
        RefreshButtons();
    }

    // Points the panel and the scoring at a new object and clears the old round's result.
    void SetTarget(SizeInteractable newTarget)
    {
        if (confirm != null && confirm.scoreDisplay != null) confirm.scoreDisplay.Hide();
        if (namePuzzle != null) namePuzzle.Clear();
        if (Score != null) Score.SetNameHidden(PuzzleOn); // "???" until the name is spelled
        hiddenColliders.Clear(); // they belonged to the previous object
        target = newTarget;
        if (confirm != null) confirm.target = newTarget;
        if (target != null)
        {
            target.inputEnabled = !IntroOpen;
            SetTargetVisible(!IntroOpen);
        }
        ShowPendingScore();
    }

    // Submit only makes sense before the reveal; after it, Restart or Next is the way forward.
    // While the rules are open, none of them does anything.
    void RefreshButtons()
    {
        if (submitButton != null) submitButton.interactable = target != null && !target.Revealed && !IntroOpen && !switching;
        if (restartButton != null) restartButton.interactable = target != null && !IntroOpen && !switching;
        if (nextButton != null) nextButton.interactable = sequence != null && target != null && target.Revealed && NameDone && !IntroOpen && !switching;
    }
}
