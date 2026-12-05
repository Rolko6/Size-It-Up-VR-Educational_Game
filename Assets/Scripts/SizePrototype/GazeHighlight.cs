using System;
using UnityEngine;
using UnityEngine.UI;

// Shows the player that what they look at can be tapped: while the gaze (CameraInteract) is
// on it, it grows a little and - for UI buttons - gets a yellow edge; a tap makes it dip and
// spring back. CameraInteract sends GazeEnter / GazeExit to the object it looks at.
// MenuDwellButton and ConfirmButton add it on their own, so every button gets it. It can also
// be put by hand on any other Interactive (it is looked at through that object's collider).
// Only the size changes - on top of whatever size other scripts give the object (e.g. the
// smaller inactive language flag) - never the colours.
[DisallowMultipleComponent]
public class GazeHighlight : MonoBehaviour
{
    [Tooltip("Size while looked at (1 = no change).")]
    public float hoverScale = 1.08f;
    [Tooltip("Size it dips to on a tap before springing back.")]
    public float pressScale = 0.92f;
    [Tooltip("How fast the size follows (higher = snappier).")]
    public float speed = 18f;
    [Tooltip("UI buttons only: edge drawn around the button while looked at.")]
    public Color edgeColor = new Color(1f, 0.78f, 0.2f, 1f);
    [Tooltip("Width of the edge in canvas units. 0 = no edge.")]
    public float edgeWidth = 6f;

    // Set by the owning button: returns false when it can't be pressed right now (no highlight then).
    public Func<bool> canPress;

    bool hovered;
    float factor = 1f;     // current size multiplier
    Vector3 restScale;     // size without the highlight
    Vector3 lastWritten;   // size this script set last (to notice when another script changes it)
    Outline edge;
    bool edgeMade;

    // The GazeHighlight on this object (added if there is none yet).
    public static GazeHighlight On(GameObject go)
    {
        var h = go.GetComponent<GazeHighlight>();
        return h != null ? h : go.AddComponent<GazeHighlight>();
    }

    void OnEnable()
    {
        restScale = lastWritten = transform.localScale;
        factor = 1f;
        hovered = false;
    }

    // E.g. the menu page was switched while the player looked at the button (it gets no
    // GazeExit then): it comes back at its normal size next time.
    void OnDisable()
    {
        hovered = false;
        if (transform.localScale == lastWritten) transform.localScale = restScale;
        factor = 1f;
        ShowEdge(false);
    }

    void GazeEnter() => hovered = true;
    void GazeExit() => hovered = false;

    // Called by the button when it fires.
    public void Press() => factor = Mathf.Min(factor, pressScale);

    void LateUpdate()
    {
        bool show = hovered && (canPress == null || canPress());
        ShowEdge(show);

        // Another script changed the size (e.g. LanguageButton): that is the new normal size.
        if (transform.localScale != lastWritten) restScale = transform.localScale;

        float target = show ? hoverScale : 1f;
        factor = Mathf.Abs(factor - target) < 0.001f
            ? target
            : Mathf.Lerp(factor, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));

        Vector3 scale = restScale * factor;
        if (scale != transform.localScale) transform.localScale = scale;
        lastWritten = scale;
    }

    // The edge is an Outline on the button's picture, made the first time it is needed.
    void ShowEdge(bool on)
    {
        if (!edgeMade)
        {
            if (!on) return;
            edgeMade = true;
            if (edgeWidth <= 0f) return;
            Graphic graphic = null;
            var selectable = GetComponent<Selectable>();
            if (selectable != null) graphic = selectable.targetGraphic;
            if (graphic == null) graphic = GetComponent<Graphic>();
            if (graphic == null) return; // 3D object: size only
            edge = graphic.gameObject.AddComponent<Outline>();
            edge.effectColor = edgeColor;
            edge.effectDistance = new Vector2(edgeWidth, -edgeWidth);
            edge.useGraphicAlpha = true;
        }
        if (edge != null && edge.enabled != on) edge.enabled = on;
    }
}
