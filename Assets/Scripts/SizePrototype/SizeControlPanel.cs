using UnityEngine;

// The in-world control board: rules for the player plus two buttons.
//   Restart - puts the object back to its starting size (and hides the result), in case
//             something goes wrong or the player wants another try.
//   Submit  - locks in the current guess: shows the real-size ghost and the score
//             (same as the old OK button; the scoring lives in ConfirmButton).
// Wire the buttons' onClick to Restart() / Submit().
public class SizeControlPanel : MonoBehaviour
{
    public SizeInteractable target;
    [Tooltip("Does the scoring and shows the result card.")]
    public ConfirmButton confirm;
    public UnityEngine.UI.Button submitButton;
    public UnityEngine.UI.Button restartButton;

    void Start()
    {
        RefreshButtons();
    }

    public void Submit()
    {
        if (target == null || target.Revealed) return;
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
        if (target == null) return;
        target.ResetGuess();
        if (confirm != null && confirm.scoreDisplay != null) confirm.scoreDisplay.Hide();
        RefreshButtons();
    }

    // Submit only makes sense before the reveal; after it, Restart is the way forward.
    void RefreshButtons()
    {
        if (submitButton != null) submitButton.interactable = target != null && !target.Revealed;
    }
}
