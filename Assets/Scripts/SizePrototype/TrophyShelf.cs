using UnityEngine;
using System.Collections.Generic;

// Prototype v0: holds the ring of trophy pedestals. When a guess is confirmed with
// enough accuracy (ConfirmButton), a small display copy of the revealed object is
// placed on the next free pedestal - the collection slowly surrounds the player.
public class TrophyShelf : MonoBehaviour
{
    public List<Transform> pedestals = new List<Transform>();
    [Tooltip("Height (m) of the small trophy copy.")]
    public float trophyDisplaySize = 0.25f;

    int nextIndex = 0;

    public bool PlaceTrophy(SizeInteractable source)
    {
        if (nextIndex >= pedestals.Count) return false;
        Transform pedestal = pedestals[nextIndex];
        nextIndex++;

        GameObject trophy = Instantiate(source.gameObject, pedestal);
        trophy.name = source.name + "_Trophy";
        SizeInteractable.MakeInert(trophy);

        // Size it by height in meters and stand its lowest point on the pedestal spot.
        float scale = source.ScaleForSize(trophyDisplaySize);
        trophy.transform.localRotation = Quaternion.identity;
        trophy.transform.localScale = Vector3.one * scale;
        trophy.transform.position = pedestal.position + Vector3.up * source.PivotAboveBottom(scale);

        return true;
    }
}
