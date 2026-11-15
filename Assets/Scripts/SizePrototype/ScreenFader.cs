using System.Collections;
using UnityEngine;

// Fades the player's view to black and back (e.g. while the player is moved to a new
// viewpoint, so the jump is not felt). Put it on the head camera. It builds a small black
// quad just in front of the camera, which covers both eyes in VR (a screen-space overlay
// canvas is not drawn in Cardboard stereo).
public class ScreenFader : MonoBehaviour
{
    [Tooltip("Transparent unlit material (Assets/Materials/SizePrototype/ScreenFade). Its colour's alpha is animated.")]
    public Material fadeMaterial;
    [Tooltip("Seconds for one fade (to black, or back).")]
    public float duration = 0.3f;
    [Tooltip("Distance (m) of the black quad in front of the camera. Keep it just beyond the camera's near clip plane.")]
    public float distance = 0.1f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    Renderer quad;
    Material mat;
    float alpha;

    void Awake()
    {
        EnsureQuad();
        SetAlpha(0f);
    }

    void EnsureQuad()
    {
        if (quad != null) return;
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = "ScreenFadeQuad";
        Destroy(go.GetComponent<Collider>()); // must never block the gaze ray
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, distance);
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one * distance * 8f; // far wider than any field of view
        quad = go.GetComponent<Renderer>();
        quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quad.receiveShadows = false;
        if (fadeMaterial != null)
        {
            mat = new Material(fadeMaterial);
            quad.sharedMaterial = mat;
        }
        else
        {
            Debug.LogWarning("ScreenFader: no fade material assigned, fades are skipped.", this);
        }
    }

    void SetAlpha(float a)
    {
        alpha = Mathf.Clamp01(a);
        if (quad == null) return;
        quad.enabled = mat != null && alpha > 0.001f;
        if (mat != null) mat.SetColor(BaseColor, new Color(0f, 0f, 0f, alpha));
    }

    // Instantly black (e.g. at scene start, before the first viewpoint is set).
    public void SetBlack()
    {
        EnsureQuad();
        SetAlpha(1f);
    }

    public IEnumerator FadeOut() => FadeTo(1f, duration);
    public IEnumerator FadeIn() => FadeTo(0f, duration);
    // With their own length, e.g. a quick teleport blink.
    public IEnumerator FadeOut(float seconds) => FadeTo(1f, seconds);
    public IEnumerator FadeIn(float seconds) => FadeTo(0f, seconds);

    IEnumerator FadeTo(float target, float seconds)
    {
        EnsureQuad();
        float start = alpha;
        if (seconds <= 0f) { SetAlpha(target); yield break; }
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            SetAlpha(Mathf.Lerp(start, target, t / seconds));
            yield return null;
        }
        SetAlpha(target);
    }
}
