using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
#endif

// Dev tool for checking real-world scale: draws the model's measuring box (the tight 3D
// box around its mesh) with its height - and optionally length and width - in meters.
// Visible in the Scene view, and in the Game view when Gizmos are switched on. Not shown
// in builds.
//
// In edit mode it previews the in-game idle pose (the first frame of the Animator's
// default state), because that is what the player sees: e.g. the horse is 1.38 m tall in
// its editor pose but 1.86 m in its idle animation. Line reference cubes up against this
// box, not against the model as drawn in the editor.
public class SizeRuler : MonoBehaviour
{
    public Color color = new Color(1f, 0.85f, 0.1f);
    [Tooltip("Also show length (along the model's forward) and width.")]
    public bool showLengthAndWidth = true;

#if UNITY_EDITOR
    Bounds cachedBounds;
    bool cacheValid;
    Matrix4x4 cacheKey;
    bool cacheFromIdlePose;

    void OnDrawGizmos()
    {
        // Measure in the model's own yaw so length/width follow it when it is turned.
        Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Matrix4x4 frameToWorld = Matrix4x4.TRS(Vector3.zero, yaw, Vector3.one);
        if (!TryGetBounds(frameToWorld.inverse, out Bounds b, out bool idlePreview)) return;

        Gizmos.color = color;
        Matrix4x4 prev = Gizmos.matrix;
        Gizmos.matrix = frameToWorld;
        Gizmos.DrawWireCube(b.center, b.size);
        Gizmos.matrix = prev;

        string label = $"{b.size.y:0.00} m";
        if (showLengthAndWidth) label += $"\nL {b.size.z:0.00} m  W {b.size.x:0.00} m";
        if (idlePreview) label += "\n(in-game pose)";
        var style = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.LowerCenter };
        style.normal.textColor = color;
        Vector3 top = frameToWorld.MultiplyPoint3x4(new Vector3(b.center.x, b.max.y, b.center.z));
        Handles.Label(top + Vector3.up * 0.05f, label, style);
    }

    bool TryGetBounds(Matrix4x4 worldToFrame, out Bounds b, out bool idlePreview)
    {
        idlePreview = false;
        if (Application.isPlaying)
            return ModelMeasure.TryGetBounds(gameObject, worldToFrame, out b);

        // Edit mode: cache, and only re-measure when the object moves/scales/turns.
        Matrix4x4 key = transform.localToWorldMatrix;
        if (cacheValid && key == cacheKey)
        {
            b = cachedBounds;
            idlePreview = cacheFromIdlePose;
            return true;
        }

        bool ok = MeasureInIdlePose(worldToFrame, out b, out idlePreview);
        if (ok)
        {
            cachedBounds = b;
            cacheKey = key;
            cacheFromIdlePose = idlePreview;
            cacheValid = true;
        }
        return ok;
    }

    // Temporarily poses the model on the first frame of its default animation (via
    // AnimationMode, which restores everything afterwards), then measures it.
    bool MeasureInIdlePose(Matrix4x4 worldToFrame, out Bounds b, out bool posed)
    {
        posed = false;
        Animator animator = GetComponentInChildren<Animator>();
        AnimationClip clip = animator != null ? DefaultClip(animator.runtimeAnimatorController as AnimatorController) : null;
        if (clip == null || AnimationMode.InAnimationMode())
            return ModelMeasure.TryGetBounds(gameObject, worldToFrame, out b);

        AnimationMode.StartAnimationMode();
        try
        {
            AnimationMode.BeginSampling();
            AnimationMode.SampleAnimationClip(animator.gameObject, clip, 0f);
            AnimationMode.EndSampling();
            posed = true;
            return ModelMeasure.TryGetBounds(gameObject, worldToFrame, out b);
        }
        finally
        {
            AnimationMode.StopAnimationMode();
        }
    }

    static AnimationClip DefaultClip(AnimatorController controller)
    {
        if (controller == null || controller.layers.Length == 0) return null;
        AnimatorState state = controller.layers[0].stateMachine.defaultState;
        return state != null ? FirstClip(state.motion) : null;
    }

    static AnimationClip FirstClip(Motion motion)
    {
        if (motion is AnimationClip clip) return clip;
        if (motion is BlendTree tree)
            foreach (ChildMotion child in tree.children)
            {
                AnimationClip c = FirstClip(child.motion);
                if (c != null) return c;
            }
        return null;
    }

    void OnValidate() => cacheValid = false;
#endif
}
