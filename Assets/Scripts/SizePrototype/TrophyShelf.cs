using UnityEngine;
using System.Collections.Generic;

// Prototype v0: holds the ring of trophy pedestals. When a guess is confirmed with
// enough accuracy (ConfirmButton), a small display copy of the revealed object is
// placed on the next free pedestal - the collection slowly surrounds the player.
public class TrophyShelf : MonoBehaviour
{
    public List<Transform> pedestals = new List<Transform>();
    public float trophyDisplaySize = 0.25f;

    int nextIndex = 0;

    public bool PlaceTrophy(GameObject source)
    {
        if (nextIndex >= pedestals.Count) return false;
        Transform pedestal = pedestals[nextIndex];
        nextIndex++;

        GameObject trophy = Instantiate(source, pedestal);
        trophy.name = source.name + "_Trophy";
        trophy.transform.localPosition = Vector3.zero;
        trophy.transform.localRotation = Quaternion.identity;
        trophy.transform.localScale = Vector3.one * trophyDisplaySize;

        foreach (Collider col in trophy.GetComponentsInChildren<Collider>())
            Destroy(col);
        foreach (MonoBehaviour comp in trophy.GetComponentsInChildren<MonoBehaviour>())
            Destroy(comp);

        return true;
    }
}
