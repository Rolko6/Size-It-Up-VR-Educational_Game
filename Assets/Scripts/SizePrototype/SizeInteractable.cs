using UnityEngine;

// Prototype v0: cube whose size the player changes just by looking at it and tilting
// their head left/right (roll) - no button needed. Tilt one way to grow, the other way
// to shrink; level your head (or look away) to stop. Hooks into CameraInteract's Twist
// mode via TwistUpdate(float), which it now sends every frame while the object is gazed
// at, instead of only firing once when a twist gesture crosses its threshold.
public class SizeInteractable : Interactive
{
    [Tooltip("The size (in meters) this object should end up at once revealed.")]
    public float realSizeMeters = 1.3f;
    public float minSize = 0.05f;
    public float maxSize = 10f;
    [Tooltip("World Y of the floor this object stands on; it stays anchored to it while resizing.")]
    public float floorY = 0f;

    [Header("Twist-to-resize")]
    [Tooltip("Head roll (degrees) below this is ignored, so a level head doesn't drift the size.")]
    public float deadzoneDegrees = 10f;
    [Tooltip("Head roll (degrees) at or beyond this gives the fastest resize speed.")]
    public float fullTiltDegrees = 40f;
    [Tooltip("Doublings per second at full tilt.")]
    public float maxDoublingsPerSecond = 0.8f;
    [Tooltip("Flip this if tilting right shrinks instead of grows on your device.")]
    public bool invertDirection = true;

    public float CurrentSize => transform.localScale.x;
    public bool Revealed { get; private set; }

    void Awake()
    {
        interactModeOverride = InteractMode.Twist;
    }

    void TwistUpdate(float rollDegrees)
    {
        if (Revealed) return;

        float magnitude = Mathf.Clamp01((Mathf.Abs(rollDegrees) - deadzoneDegrees) / (fullTiltDegrees - deadzoneDegrees));
        if (magnitude <= 0f) return;

        float sign = invertDirection ? -1f : 1f;
        float direction = Mathf.Sign(rollDegrees) * sign;
        float doublings = direction * magnitude * maxDoublingsPerSecond * Time.deltaTime;
        SetSize(CurrentSize * Mathf.Pow(2f, doublings));
    }

    public void SetSize(float size)
    {
        size = Mathf.Clamp(size, minSize, maxSize);
        transform.localScale = Vector3.one * size;
        Vector3 pos = transform.position;
        transform.position = new Vector3(pos.x, floorY + size * 0.5f, pos.z);
    }

    public void Reveal()
    {
        Revealed = true;
        SetSize(realSizeMeters);
        Renderer rend = GetComponent<Renderer>();
        if (rend != null) rend.material.color = new Color(0.3f, 0.85f, 0.4f);
    }
}
