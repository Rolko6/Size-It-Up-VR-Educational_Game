using UnityEngine;

// One letter cube of the NamePuzzle. Look at it and tap (like the buttons): the puzzle checks
// whether it is the next letter of the name. Made and set up by NamePuzzle at runtime.
public class LetterCube : Interactive
{
    [HideInInspector] public NamePuzzle puzzle;
    [HideInInspector] public char letter;
    [HideInInspector] public Vector3 restLocalPos;   // its place on the tray
    [HideInInspector] public bool placed;            // already flown into its slot
    [HideInInspector] public Coroutine anim;

    void Awake()
    {
        interactModeOverride = InteractMode.Press;
    }

    public new void Interact()
    {
        if (puzzle != null && !placed) puzzle.OnTapped(this);
    }
}
