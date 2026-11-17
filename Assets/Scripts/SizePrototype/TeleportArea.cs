using UnityEngine;

// Marks a surface the player may teleport onto (e.g. the floor tiles). Put it on every
// object whose collider should count (the gaze raycast must hit this object's collider).
// It uses the Press mode of the Cardboard trigger system (so the press reticle shows):
// look at it and tap the screen, and the GazeTeleporter on the player moves you there.
// The GazeTeleporter also reads the tap itself, so the floor seen through an animal's
// gaze box works too; a double call in the same frame is ignored.
// While you look at it, the GazeTeleporter shows a dotted arc and a ring on the spot.
public class TeleportArea : Interactive
{
    void Awake()
    {
        interactModeOverride = InteractMode.Press;
    }

    public new void Interact()
    {
        if (GazeTeleporter.Instance != null)
            GazeTeleporter.Instance.TryTeleportToGaze();
    }
}
