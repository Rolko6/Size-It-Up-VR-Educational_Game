using UnityEngine;
using TMPro;

// Prototype v0: look at the OK cube and tap to confirm the current guess size.
public class ConfirmButton : Interactive
{
    public SizeInteractable target;
    public TextMeshPro infoText;
    public TrophyShelf trophyShelf;

    void Awake()
    {
        interactModeOverride = InteractMode.Dwell;
    }

    public new void Interact()
    {
        if (target == null || target.Revealed) return;

        float guess = target.CurrentSize;
        float real = target.realSizeMeters;
        float error = Mathf.Abs(Mathf.Log(guess / real, 2f));
        int stars = error <= 0.15f ? 3 : error <= 0.35f ? 2 : error <= 0.70f ? 1 : 0;

        target.Reveal();

        if (infoText != null)
            infoText.text = $"Stars: {stars} / 3\nReal: {real:0.##} m\nYou: {guess:0.##} m";

        // 90%+ accuracy (within ~11%, e<=0.15) earns a spot in the trophy ring.
        if (stars == 3 && trophyShelf != null)
            trophyShelf.PlaceTrophy(target.gameObject);
    }
}
