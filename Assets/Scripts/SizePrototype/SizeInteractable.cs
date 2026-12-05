using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// The one script every guessable object needs (horse, cube, any future animal or prop).
// Add it to the model's root, set "Real Size Meters" - that's it. On Start it:
//   - measures the model in the pose the player sees (idle animation, not the editor
//     pose), so "size" means a side of its 3D box: by default the height (floor to top
//     of head/ears), or the length / width for animals measured that way (Measure),
//   - gives it a random starting size that is clearly wrong (and within min/max), so the
//     player really has to resize it,
//   - keeps its lowest point on the floor whatever its size,
//   - adds a box collider for gaze if the model has none,
//   - stops walking/gravity scripts that would fight the resize.
// The player resizes it by looking at it and tilting their head left/right (roll), via
// CameraInteract's Twist mode, which sends TwistUpdate(roll) every frame while gazed at.
// On confirm (ConfirmButton) it shows a translucent ghost at the real size on the same spot.
public class SizeInteractable : Interactive
{
    // Which side of the model's 3D box is "the size" the player guesses.
    //   Height - floor to the very top (land animals).
    //   Length - nose to tail, along the model's forward (fish, sharks, whales).
    //   Width  - left to right across the model (e.g. a manta ray's wingspan).
    public enum MeasureAxis { Height, Length, Width }

    [Tooltip("Name shown to the player (e.g. \"T-Rex\"). Empty = the object's name without \"_Size\".")]
    public string displayName = "";
    [Tooltip("Optional shorter English word for the name puzzle (e.g. \"Shark\" for Great White Shark). Empty = the name above. In Finnish the Finnish name is used.")]
    public string puzzleWord = "";
    [Tooltip("What the size means: Height (land animals), Length nose-to-tail (fish, whales) or Width (e.g. manta wingspan). All size fields below are in this measure.")]
    public MeasureAxis measure = MeasureAxis.Height;
    [Tooltip("Real size of this thing in meters, in the chosen Measure. For Height: floor to the very top (for animals: top of the head/ears, head held up as in the idle animation).")]
    public float realSizeMeters = 1.3f;
    [Tooltip("Smallest size (m) the player can shrink it to.")]
    public float minSize = 0.05f;
    [Tooltip("Largest size (m) the player can grow it to. Keep it below the ceiling.")]
    public float maxSize = 10f;
    [Tooltip("World Y of the floor this object stands on; its lowest point stays on it while resizing.")]
    public float floorY = 0f;

    [Header("Random start size")]
    [Tooltip("Start at a random wrong size so the player has to resize it.")]
    public bool randomizeStartSize = true;
    [Tooltip("Start at least this many times bigger or smaller than the real size (1.5 = at least 50% off).")]
    public float startMinFactor = 1.5f;
    [Tooltip("Start at most this many times bigger or smaller than the real size.")]
    public float startMaxFactor = 4f;
    // Set by AnimalSequence ("Use Start Size Range"): the start size is picked inside this
    // range (m) instead, so the animal never starts tiny or huge - still at least
    // startMinFactor off the real size when the range allows it.
    [HideInInspector] public bool useStartRange = false;
    [HideInInspector] public float startRangeMin = 0.5f;
    [HideInInspector] public float startRangeMax = 2f;

    [Header("Twist-to-resize")]
    [Tooltip("Head roll (degrees) below this is ignored, so a level head doesn't drift the size.")]
    public float deadzoneDegrees = 10f;
    [Tooltip("Head roll (degrees) at or beyond this gives the fastest resize speed.")]
    public float fullTiltDegrees = 40f;
    [Tooltip("Doublings per second at full tilt.")]
    public float maxDoublingsPerSecond = 0.8f;
    [Tooltip("Flip this if tilting right shrinks instead of grows on your device.")]
    public bool invertDirection = true;
    [Tooltip("When off, head tilts don't resize (e.g. while the rules screen is open).")]
    public bool inputEnabled = true;

    [Header("Setup")]
    [Tooltip("Disable walking/gravity scripts (e.g. the animal CreatureMover) so they can't fight the resize and make the model bob up and down.")]
    public bool freezeLocomotion = true;
    [Tooltip("Add a box collider around the model if it has none, so the player's gaze can hit it.")]
    public bool autoGazeCollider = true;
    [Tooltip("Material for the translucent real-size ghost shown after OK (SizeItUp/Ghost shader). Filled in automatically when the component is added.")]
    public Material ghostMaterial;

    [Header("Sound")]
    [Tooltip("Loops while the player is resizing the object (e.g. a ratchet 'click-click'), stops as soon as the size stops changing. Empty = silent. Usually filled in by the AnimalSequence.")]
    public AudioClip sizingSound;
    [Range(0f, 1f)] public float sizingVolume = 0.8f;
    AudioSource sizingSource;
    float lastResizeTime = -1f;
    const float SizingSoundHold = 0.1f; // seconds without a size change before it stops

    // Measured once, per unit of localScale: the guessed size (in the chosen measure), the
    // model's height, and the lowest point's offset from the pivot along Y (negative = below
    // pivot; -0.5 for a centered cube, ~0 for an animal whose pivot is at its feet).
    float sizePerScale = 1f;
    float heightPerScale = 1f;
    float bottomOffsetPerScale = -0.5f;
    bool measured;

    public float CurrentSize
    {
        get { EnsureMeasured(); return transform.localScale.y * sizePerScale; }
    }

    // Height (floor to top, m) of the model at its current size / at a given size. Same as
    // the size when measuring Height; used to place things above the model and to frame it.
    public float CurrentHeight => HeightForSize(CurrentSize);
    public float HeightForSize(float sizeMeters) { EnsureMeasured(); return sizeMeters / sizePerScale * heightPerScale; }
    public float StartSize { get; private set; }

    public string DisplayName
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(displayName)) return displayName.Trim();
            string n = name.Replace("(Clone)", "").Trim();
            if (n.EndsWith("_Size")) n = n.Substring(0, n.Length - "_Size".Length);
            return n.Replace('_', ' ');
        }
    }
    // The word the player spells in the NamePuzzle, in the game's language.
    public string PuzzleWord =>
        Lang.Finnish ? Lang.Animal(DisplayName)
                     : (string.IsNullOrWhiteSpace(puzzleWord) ? DisplayName : puzzleWord.Trim());

    public bool Revealed { get; private set; }
    public GameObject Ghost { get; private set; }

    void Awake()
    {
        interactModeOverride = InteractMode.Twist;

        if (freezeLocomotion)
        {
            // These move the model through a CharacterController with gravity every frame,
            // which fights our positioning and makes the model jump while it resizes.
            var mover = GetComponent<ithappy.Animals_FREE.CreatureMover>();
            if (mover != null) mover.enabled = false;
            var input = GetComponent<ithappy.Animals_FREE.MovePlayerInput>();
            if (input != null) input.enabled = false;
            // Nothing walks any more, so no step offset is needed - and Unity logs an error
            // when it is bigger than the scaled controller (a shrunk dog, or its ghost copy).
            var controller = GetComponent<CharacterController>();
            if (controller != null) controller.stepOffset = 0f;
        }
    }

    // Start, not Awake: the Animator is initialized by now, so the idle pose can be applied
    // before measuring.
    void Start()
    {
        EnsureMeasured();
        if (autoGazeCollider) EnsureGazeCollider();
        if (randomizeStartSize) SetSize(PickStartSize());
        else SetSize(CurrentSize); // still snap it onto the floor
        StartSize = CurrentSize;
    }

    // ---------------------------------------------------------------- measuring

    void EnsureMeasured()
    {
        if (measured) return;
        measured = true;

        float scaleY = transform.localScale.y;
        ModelMeasure.RefreshPose(gameObject);
        if (!TryGetVisualYRange(out float minY, out float maxY) || scaleY <= 0f) return;

        float pivotY = transform.position.y;
        heightPerScale = Mathf.Max((maxY - minY) / scaleY, 1e-4f);
        bottomOffsetPerScale = (minY - pivotY) / scaleY;
        sizePerScale = heightPerScale;

        // Length / width: the box in the model's own yaw (so they follow the model when it
        // is turned), x = across, z = along its forward.
        if (measure != MeasureAxis.Height)
        {
            Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Matrix4x4 frame = Matrix4x4.TRS(transform.position, yaw, Vector3.one).inverse;
            if (ModelMeasure.TryGetBounds(gameObject, frame, out Bounds local))
            {
                float extent = measure == MeasureAxis.Length ? local.size.z : local.size.x;
                sizePerScale = Mathf.Max(extent / scaleY, 1e-4f);
            }
        }
    }

    bool TryGetVisualYRange(out float minY, out float maxY)
    {
        minY = maxY = 0f;
        if (ModelMeasure.TryGetWorldBounds(gameObject, out Bounds b))
        {
            minY = b.min.y;
            maxY = b.max.y;
            return true;
        }

        // No mesh (e.g. empty placeholder): fall back to colliders.
        bool found = false;
        minY = float.MaxValue;
        maxY = float.MinValue;
        foreach (Collider col in GetComponentsInChildren<Collider>())
        {
            minY = Mathf.Min(minY, col.bounds.min.y);
            maxY = Mathf.Max(maxY, col.bounds.max.y);
            found = true;
        }
        return found;
    }

    void EnsureGazeCollider()
    {
        // Any collider counts, even a disabled one (the menu switches them off while open).
        if (GetComponentsInChildren<Collider>(true).Length > 0) return;

        // Box in the object's own space, so it scales and turns with the model.
        if (!ModelMeasure.TryGetBounds(gameObject, transform.worldToLocalMatrix, out Bounds local)) return;
        var box = gameObject.AddComponent<BoxCollider>();
        box.center = local.center;
        box.size = local.size;
    }

    // ---------------------------------------------------------------- sizing

    // A random height that is clearly wrong: between startMinFactor and startMaxFactor
    // times bigger or smaller than the real size (picked evenly in "doublings", so 2x too
    // big is as likely as 2x too small), and always inside [minSize, maxSize].
    public float PickStartSize()
    {
        if (useStartRange) return PickStartSizeInRange();
        float real = Mathf.Clamp(realSizeMeters, minSize, maxSize);
        float lo = Mathf.Log(Mathf.Max(1.01f, startMinFactor), 2f);
        float hi = Mathf.Max(lo, Mathf.Log(Mathf.Max(1.01f, startMaxFactor), 2f));
        float roomUp = Mathf.Log(maxSize / real, 2f);    // doublings available above real
        float roomDown = Mathf.Log(real / minSize, 2f);  // doublings available below real

        bool canGrow = roomUp >= lo, canShrink = roomDown >= lo;
        float dir;
        if (canGrow && canShrink) dir = Random.value < 0.5f ? 1f : -1f;
        else if (canGrow) dir = 1f;
        else if (canShrink) dir = -1f;
        else return roomUp >= roomDown ? maxSize : minSize; // limits too tight: go as far off as allowed

        float room = dir > 0f ? roomUp : roomDown;
        float doublings = Random.Range(lo, Mathf.Min(hi, room));
        return Mathf.Clamp(real * Mathf.Pow(2f, dir * doublings), minSize, maxSize);
    }

    // A start size inside [startRangeMin, startRangeMax] (and the min/max limits) that is at
    // least startMinFactor times too big or too small, picked evenly in "doublings". If the
    // range doesn't allow that much, the end of the range farthest from the real size.
    float PickStartSizeInRange()
    {
        float lo = Mathf.Max(Mathf.Min(startRangeMin, startRangeMax), minSize);
        float hi = Mathf.Min(Mathf.Max(startRangeMin, startRangeMax), maxSize);
        if (hi < lo) return Mathf.Clamp(startRangeMin, minSize, maxSize); // limits don't overlap the range
        float real = Mathf.Max(realSizeMeters, 1e-4f);
        float f = Mathf.Max(1.01f, startMinFactor);

        float aLo = lo, aHi = Mathf.Min(hi, real / f);  // clearly too small
        float bLo = Mathf.Max(lo, real * f), bHi = hi;  // clearly too big
        float la = aHi > aLo ? Mathf.Log(aHi / aLo) : 0f;
        float lb = bHi > bLo ? Mathf.Log(bHi / bLo) : 0f;
        if (la + lb > 1e-4f)
        {
            float r = Random.value * (la + lb);
            return r < la ? aLo * Mathf.Exp(r) : bLo * Mathf.Exp(r - la);
        }
        if (aHi >= aLo) return aLo;
        if (bHi >= bLo) return bHi;
        return Mathf.Abs(Mathf.Log(lo / real)) >= Mathf.Abs(Mathf.Log(hi / real)) ? lo : hi;
    }

    void TwistUpdate(float rollDegrees)
    {
        if (Revealed || !inputEnabled) return;

        float magnitude = Mathf.Clamp01((Mathf.Abs(rollDegrees) - deadzoneDegrees) / (fullTiltDegrees - deadzoneDegrees));
        if (magnitude <= 0f) return;

        float sign = invertDirection ? -1f : 1f;
        float direction = Mathf.Sign(rollDegrees) * sign;
        float doublings = direction * magnitude * maxDoublingsPerSecond * Time.deltaTime;
        float before = CurrentSize;
        SetSize(CurrentSize * Mathf.Pow(2f, doublings));
        if (!Mathf.Approximately(before, CurrentSize)) lastResizeTime = Time.time; // not when stuck at min/max
    }

    // True while the player is changing the size (and shortly after the last change), e.g.
    // for the laser gun's beam and sound.
    public bool IsResizing => lastResizeTime >= 0f && Time.time - lastResizeTime < SizingSoundHold;

    // The sizing sound: loops while the size keeps changing, stops shortly after it stops.
    void Update()
    {
        bool resizing = sizingSound != null && IsResizing;
        if (resizing)
        {
            if (sizingSource == null)
            {
                sizingSource = gameObject.AddComponent<AudioSource>();
                sizingSource.playOnAwake = false;
                sizingSource.loop = true;
                sizingSource.spatialBlend = 0f; // 2D
            }
            sizingSource.clip = sizingSound;
            sizingSource.volume = sizingVolume;
            if (!sizingSource.isPlaying) sizingSource.Play();
        }
        else if (sizingSource != null && sizingSource.isPlaying)
        {
            sizingSource.Stop();
        }
    }

    // Sets the object's size in meters (in the chosen measure), keeping its lowest point on floorY.
    public void SetSize(float size)
    {
        EnsureMeasured();
        size = Mathf.Clamp(size, minSize, maxSize);
        float scale = size / sizePerScale;

        transform.localScale = Vector3.one * scale;
        Vector3 pos = transform.position;
        transform.position = new Vector3(pos.x, floorY - bottomOffsetPerScale * scale, pos.z);

        // Auto Sync Transforms is off in this project: push the new pose to physics right
        // away so the gaze raycast and any CharacterController see where the model really is.
        Physics.SyncTransforms();
    }

    // localScale that gives this object the given size, and the pivot Y that keeps its
    // lowest point on floorY at that scale.
    public float ScaleForSize(float sizeMeters) { EnsureMeasured(); return sizeMeters / sizePerScale; }
    public float PivotYForScale(float scale) { EnsureMeasured(); return floorY - bottomOffsetPerScale * scale; }
    // Height of the pivot above the object's lowest point, for a given scale (used to stand
    // copies of this object on other surfaces, e.g. trophy pedestals).
    public float PivotAboveBottom(float scale) { EnsureMeasured(); return -bottomOffsetPerScale * scale; }

    // ---------------------------------------------------------------- reveal

    // Leaves the guessed object exactly as the player sized it and overlays a translucent
    // ghost of the same object at its real size, on the same spot, so the player sees how
    // far off they were.
    public void Reveal()
    {
        if (Revealed) return;
        Revealed = true;
        Ghost = CreateGhost();
    }

    // Starts a fresh round: removes the ghost (if any) and gives the object a new random
    // wrong size. Used by the Restart button.
    public void ResetGuess()
    {
        if (Ghost != null) Destroy(Ghost);
        Ghost = null;
        Revealed = false;
        SetSize(PickStartSize());
        StartSize = CurrentSize;
    }

    static Material fallbackGhostMaterial;

    GameObject CreateGhost()
    {
        GameObject ghost = Instantiate(gameObject, transform.parent);
        ghost.name = gameObject.name + "_Ghost";
        MakeInert(ghost);

        float scale = ScaleForSize(realSizeMeters);
        ghost.transform.localScale = Vector3.one * scale;
        Vector3 pos = transform.position;
        ghost.transform.position = new Vector3(pos.x, PivotYForScale(scale), pos.z);
        ghost.transform.rotation = transform.rotation;

        Material mat = ghostMaterial;
        if (mat == null)
        {
            if (fallbackGhostMaterial == null)
            {
                Shader s = Shader.Find("SizeItUp/Ghost");
                if (s != null) fallbackGhostMaterial = new Material(s);
            }
            mat = fallbackGhostMaterial;
        }
        if (mat != null)
        {
            foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>())
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        // Keep the ghost's animation in step with the original so they overlap nicely.
        Animator src = GetComponentInChildren<Animator>();
        Animator dst = ghost.GetComponentInChildren<Animator>();
        if (src != null && dst != null && src.isActiveAndEnabled && src.runtimeAnimatorController != null)
        {
            AnimatorStateInfo state = src.GetCurrentAnimatorStateInfo(0);
            dst.Play(state.fullPathHash, 0, state.normalizedTime);
        }
        return ghost;
    }

    // Turns a copy of an interactive object into pure decoration: no gaze target, no
    // scripts, no physics - but the Animator keeps playing so animals still look alive.
    // Components are disabled rather than destroyed because e.g. CreatureMover requires
    // its CharacterController, so destroying the collider first would fail.
    // Called right after Instantiate, so the copy's Start never runs (no random size).
    public static void MakeInert(GameObject go)
    {
        foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>())
            if (!(mb is SizeRuler)) mb.enabled = false;
        foreach (Collider col in go.GetComponentsInChildren<Collider>())
            col.enabled = false;
        foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>())
            rb.isKinematic = true;
        foreach (AudioSource a in go.GetComponentsInChildren<AudioSource>())
        {
            a.Stop();
            a.enabled = false; // e.g. the copied sizing sound
        }
    }

    // ---------------------------------------------------------------- editor

    void OnValidate()
    {
        realSizeMeters = Mathf.Max(0.01f, realSizeMeters);
        minSize = Mathf.Clamp(minSize, 0.01f, realSizeMeters);
        maxSize = Mathf.Max(maxSize, realSizeMeters);
        startMinFactor = Mathf.Max(1.01f, startMinFactor);
        startMaxFactor = Mathf.Max(startMinFactor, startMaxFactor);
    }

#if UNITY_EDITOR
    // Runs when the component is added in the editor: fill in the ghost material and add
    // the size ruler, so a new guessable object works with zero manual setup.
    void Reset()
    {
        string[] guids = AssetDatabase.FindAssets("Ghost t:Material", new[] { "Assets/Materials/SizePrototype" });
        if (guids.Length > 0)
            ghostMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guids[0]));
        if (GetComponent<SizeRuler>() == null)
            Undo.AddComponent<SizeRuler>(gameObject);
    }
#endif
}
