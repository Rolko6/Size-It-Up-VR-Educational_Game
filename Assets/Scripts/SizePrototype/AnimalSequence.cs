using System.Collections.Generic;
using UnityEngine;

// Hands out the animals of a level one after another (the NEXT button on the control
// panel asks for the next one). Each entry is a prefab that already has SizeInteractable
// set up - real height, limits, ghost material - so this only creates and removes them.
// A fresh copy is made every time, so each animal starts clean: measured in its idle pose,
// a new random wrong size, no ghost.
// The animal stands where this object is and faces the way this object faces.
// After the last animal it starts again from the first.
public class AnimalSequence : MonoBehaviour
{
    [Tooltip("Animals in play order (prefabs with SizeInteractable, e.g. Assets/MyPrefabs/Animals).")]
    public List<SizeInteractable> animals = new List<SizeInteractable>();

    [Tooltip("On: every spawned animal stands on Floor Y below (its feet), instead of the floorY saved in its prefab. Use it when this scene's floor is at a different height.")]
    public bool overrideFloorY = false;
    public float floorY = 0.6f;

    public SizeInteractable Current { get; private set; }
    public int CurrentIndex { get; private set; } = -1;
    public int Count => animals.Count;

    public SizeInteractable SpawnFirst() => SpawnAt(0);
    public SizeInteractable SpawnNext() => SpawnAt(CurrentIndex + 1);

    SizeInteractable SpawnAt(int index)
    {
        Clear();
        int n = animals.Count;
        if (n == 0) return null;
        index = ((index % n) + n) % n;

        // Skip empty slots in the list instead of breaking the game.
        for (int tries = 0; tries < n && animals[index] == null; tries++) index = (index + 1) % n;
        if (animals[index] == null) return null;

        CurrentIndex = index;
        Current = Instantiate(animals[index], transform.position, transform.rotation);
        Current.name = animals[index].name;
        if (overrideFloorY) Current.floorY = floorY; // before its Start places it on the floor
        return Current;
    }

    // Removes the current animal and its real-size ghost (the ghost is a separate object).
    void Clear()
    {
        if (Current == null) return;
        if (Current.Ghost != null) Destroy(Current.Ghost);
        Destroy(Current.gameObject);
        Current = null;
    }

#if UNITY_EDITOR
    // Shows where the animals will stand and which way they will face.
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.3f, 0.9f, 1f);
        Gizmos.DrawWireSphere(transform.position, 0.15f);
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 0.6f);
    }
#endif
}
