using UnityEngine;

// The player's body height, chosen in the main menu (YOUR HEIGHT) and kept on the device
// (PlayerPrefs), so every level puts the eyes where they really are. Cardboard only tracks
// head rotation, not height, so without this everybody would see the world from the same
// height - and judge the animals' sizes wrong.
public static class PlayerHeightSettings
{
    public const float Min = 1.0f, Max = 2.2f, Default = 1.7f;
    // Eyes are about 6% of the body height below the top of the head.
    public const float EyeRatio = 0.94f;
    const string Key = "PlayerHeight";

    public static float Height
    {
        get => Mathf.Clamp(PlayerPrefs.GetFloat(Key, Default), Min, Max);
        set => PlayerPrefs.SetFloat(Key, Mathf.Clamp(value, Min, Max));
    }

    // Writes it to the device's storage (not every frame - when the player is done).
    public static void Save() => PlayerPrefs.Save();

    public static float EyeHeight => Height * EyeRatio;
}

// Put it on the Player root (the camera's parent). On Awake - before the teleporter and the
// viewpoint placer remember where the player stands - it moves the player up or down so the
// eyes are PlayerHeightSettings.EyeHeight above the floor below. Apply() can be called
// again when the height changes (the menu's height slider does that).
[DefaultExecutionOrder(-200)]
public class PlayerEyeHeight : MonoBehaviour
{
    [Tooltip("The head camera. Empty = main camera.")]
    public Transform head;
    [Tooltip("Optional: objects that move up and down together with the eyes (e.g. the main menu panel, so its title stays at eye level).")]
    public Transform[] keepAtEyeLevel;

    void Awake() => Apply();

    public void Apply()
    {
        if (head == null && Camera.main != null) head = Camera.main.transform;
        if (head == null || !TryFloorBelow(head.position, out float floorY)) return;
        float delta = floorY + PlayerHeightSettings.EyeHeight - head.position.y;
        if (Mathf.Abs(delta) < 0.001f) return;
        transform.position += Vector3.up * delta;
        if (keepAtEyeLevel != null)
            foreach (Transform t in keepAtEyeLevel)
                if (t != null) t.position += Vector3.up * delta;
        Physics.SyncTransforms();
    }

    // The walkable floor under the head: a teleport tile if there is one, otherwise the
    // nearest level surface below that is not part of the player.
    bool TryFloorBelow(Vector3 from, out float y)
    {
        y = 0f;
        RaycastHit[] hits = Physics.RaycastAll(from + Vector3.up * 0.5f, Vector3.down, 50f, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit h in hits)
            if (h.collider.GetComponent<TeleportArea>() != null) { y = h.point.y; return true; }
        foreach (RaycastHit h in hits)
        {
            if (h.collider.transform.IsChildOf(transform) || h.normal.y < 0.7f) continue;
            if (h.collider.GetComponentInParent<SizeInteractable>() != null || h.collider.GetComponentInParent<Canvas>() != null) continue;
            y = h.point.y; return true;
        }
        return false;
    }
}
