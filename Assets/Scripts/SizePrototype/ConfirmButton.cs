using UnityEngine;
using TMPro;

// Prototype v0: look at the OK button and tap to confirm the current guess. The guessed object
// stays at the size the player chose, a translucent ghost at the real size appears on the
// same spot, and a score card (guess vs real in meters + 0-3 stars) floats above them.
public class ConfirmButton : Interactive
{
    public SizeInteractable target;
    public ScoreDisplay scoreDisplay;
    [Tooltip("Optional plain text fallback if no ScoreDisplay is assigned.")]
    public TextMeshPro infoText;
    public TrophyShelf trophyShelf;

    public int LastStars { get; private set; } = -1;

    GazeHighlight highlight;

    void Awake()
    {
        // Look at the button and tap (like the teleport).
        interactModeOverride = InteractMode.Press;
        // Grows while looked at (only when it is looked at directly, i.e. has a collider).
        if (GetComponent<Collider>() != null)
        {
            highlight = GazeHighlight.On(gameObject);
            highlight.canPress = () => target != null && !target.Revealed;
        }
    }

    public new void Interact()
    {
        if (target == null || target.Revealed) return;
        if (highlight != null) highlight.Press();

        float guess = target.CurrentSize;
        float real = target.realSizeMeters;
        int stars = StarsFor(guess, real);
        LastStars = stars;

        target.Reveal();

        if (scoreDisplay != null)
        {
            float topY = target.floorY + target.HeightForSize(Mathf.Max(guess, real));
            scoreDisplay.Show(guess, real, stars, target.transform.position, topY, target.DisplayName);
        }
        else if (infoText != null)
        {
            infoText.text = $"Stars: {stars} / 3\nReal: {real:0.##} m\nYou: {guess:0.##} m";
        }

        // 90%+ accuracy (within ~11%, e<=0.15) earns a spot in the trophy ring.
        if (stars == 3 && trophyShelf != null)
            trophyShelf.PlaceTrophy(target);
    }

    // Error is measured in doublings (log2), so being 2x too big is as bad as 2x too small.
    // 3 stars: within ~11%, 2 stars: within ~27%, 1 star: within ~62%.
    public static int StarsFor(float guess, float real)
    {
        float error = Mathf.Abs(Mathf.Log(guess / real, 2f));
        return error <= 0.15f ? 3 : error <= 0.35f ? 2 : error <= 0.70f ? 1 : 0;
    }
}
