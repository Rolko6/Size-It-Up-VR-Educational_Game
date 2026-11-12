using UnityEngine;

// Measures models the way the player sees them: the tight 3D box around all mesh
// vertices in the current pose, in world meters.
//
// Why vertices and not Renderer.bounds: skinned-mesh bounds are padded and lag behind
// animation, so they are typically 5-20% too big. Why the current pose and not the
// bind pose: many models are authored in a different pose than they play in (the horse
// stands with its head down in the editor at 1.38 m, but its idle animation lifts the
// head to 1.86 m), so measuring the bind pose makes everything scaled from it wrong.
public static class ModelMeasure
{
    static Mesh bakeBuffer;
    static readonly System.Collections.Generic.List<Vector3> verts = new System.Collections.Generic.List<Vector3>();

    // World-space (axis-aligned) bounding box of every mesh under root, in its current pose.
    public static bool TryGetWorldBounds(GameObject root, out Bounds bounds)
    {
        return TryGetBounds(root, Matrix4x4.identity, out bounds);
    }

    // Bounding box in an arbitrary frame (e.g. the model's own yaw, so length/width follow
    // the model when it is turned). worldToFrame maps world points into that frame.
    public static bool TryGetBounds(GameObject root, Matrix4x4 worldToFrame, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;

        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var r = mf.GetComponent<Renderer>();
            if (r != null && !r.enabled) continue;
            if (!mf.sharedMesh.isReadable)
            {
                // Static mesh without Read/Write: its renderer bounds are exact enough
                // (no skinning padding) and work in builds.
                if (r == null) continue;
                Bounds rb = r.bounds;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = new Vector3((c & 1) == 0 ? rb.min.x : rb.max.x, (c & 2) == 0 ? rb.min.y : rb.max.y, (c & 4) == 0 ? rb.min.z : rb.max.z);
                    Vector3 p = worldToFrame.MultiplyPoint3x4(corner);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
                found = true;
                continue;
            }
            mf.sharedMesh.GetVertices(verts);
            found |= Accumulate(worldToFrame * mf.transform.localToWorldMatrix, ref min, ref max);
        }

        foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (smr.sharedMesh == null || !smr.enabled) continue;
            if (bakeBuffer == null) bakeBuffer = new Mesh { name = "ModelMeasureBake" };
            // useScale: true -> vertices come out in the renderer's local space, so the full
            // localToWorldMatrix (including any parent scale) maps them to world space.
            smr.BakeMesh(bakeBuffer, true);
            bakeBuffer.GetVertices(verts);
            found |= Accumulate(worldToFrame * smr.transform.localToWorldMatrix, ref min, ref max);
        }

        if (found) bounds.SetMinMax(min, max);
        return found;
    }

    static bool Accumulate(Matrix4x4 toWorld, ref Vector3 min, ref Vector3 max)
    {
        if (verts.Count == 0) return false;
        for (int i = 0; i < verts.Count; i++)
        {
            Vector3 p = toWorld.MultiplyPoint3x4(verts[i]);
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        return true;
    }

    // In play mode, makes every Animator under root apply its current pose right now, so a
    // measurement taken on the first frame sees the idle pose instead of the bind pose.
    public static void RefreshPose(GameObject root)
    {
        if (!Application.isPlaying) return;
        foreach (Animator a in root.GetComponentsInChildren<Animator>())
            if (a.isActiveAndEnabled && a.runtimeAnimatorController != null)
                a.Update(0f);
    }
}
