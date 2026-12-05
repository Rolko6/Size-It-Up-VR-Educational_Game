using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Name puzzle shown after SUBMIT (started by SizeControlPanel): the player spells the
// animal's name with letter cubes.
//   - A row of slots, one per letter, floats between the player and the animal, a little
//     below eye level. Under it a tray holds the missing letters as cubes, shuffled.
//   - Look at a cube and tap: the right next letter flies into its slot, a wrong one shakes.
//   - Long names (more than Max Cubes letters) have some letters already filled in, so the
//     player never has more than Max Cubes cubes to place. Spaces and '-' are given too.
//   - When the name is complete, Finished is raised (the panel then unlocks NEXT and shows
//     the name on the score card).
// The word is SizeInteractable.PuzzleWord (English, or the Finnish name in Finnish).
// Everything is built from code with a few cubes and 3D texts, so it is cheap to draw.
public class NamePuzzle : MonoBehaviour
{
    [Header("Look")]
    [Tooltip("Material for the cubes and slots (tinted with the colours below), e.g. URP Unlit so the colours stay bright in dark scenes. Referenced here so it ships in builds.")]
    public Material cubeMaterial;
    [Tooltip("Font of the letters. Empty = TextMeshPro's default font.")]
    public TMP_FontAsset font;
    public Color cubeColor = new Color(1f, 0.78f, 0.3f);
    [Tooltip("Letters that are already filled in (long names, spaces, '-').")]
    public Color givenColor = new Color(0.6f, 0.78f, 0.95f);
    public Color placedColor = new Color(0.5f, 0.88f, 0.45f);
    public Color wrongColor = new Color(0.95f, 0.32f, 0.25f);
    public Color slotColor = new Color(0.18f, 0.18f, 0.2f);
    [Tooltip("The slot where the next letter goes.")]
    public Color nextSlotColor = new Color(1f, 0.85f, 0.25f);
    public Color letterColor = new Color(0.12f, 0.1f, 0.08f);
    public Color promptColor = Color.white;

    [Header("On the score board")]
    [Tooltip("Row where the name is spelled, e.g. on the score card in place of its title. Empty = the puzzle floats in front of the player instead (layout below).")]
    public RectTransform nameRow;
    [Tooltip("Where the letter cubes wait, e.g. the bottom of the score card. Used together with Name Row.")]
    public RectTransform tray;
    [Tooltip("Optional text shown while the puzzle is on (\"Spell the animal's name!\"). Empty = a 3D text above the slots.")]
    public TMP_Text prompt;
    [Tooltip("Hidden while the puzzle is shown, e.g. the card's \"???\" title whose place the name row takes.")]
    public GameObject hideWhileShown;

    [Header("Layout in front of the player (only without Name Row)")]
    [Tooltip("The player's head camera. Empty = Camera.main.")]
    public Transform head;
    [Tooltip("Distance (m) in front of the eyes.")]
    public float distance = 1.6f;
    [Tooltip("How far (m) below the eyes the row of slots is.")]
    public float slotsBelowEyes = 0.3f;
    [Tooltip("How far (m) below the eyes the tray with the cubes is.")]
    public float trayBelowEyes = 0.62f;
    [Tooltip("The tray is this much (m) closer to the player than the slots.")]
    public float trayCloser = 0.15f;
    [Tooltip("Size (m) of a cube (on the board: at most, they also have to fit the rows).")]
    public float cubeSize = 0.16f;
    [Tooltip("Gap (m) between cubes.")]
    public float gap = 0.04f;
    [Tooltip("The row of slots is never wider than this (m); long names get smaller slots.")]
    public float maxSlotsWidth = 1.7f;
    [Tooltip("At most this many cubes to place; longer names get some letters filled in.")]
    public int maxCubes = 6;
    [Tooltip("Thickness of a letter tile as a part of its size (1 = a cube, 0.35 = a flat tile like in Scrabble).")]
    [Range(0.1f, 1f)] public float tileDepth = 0.35f;

    [Header("Sounds")]
    public AudioClip correctSound;
    public AudioClip wrongSound;
    public AudioClip solvedSound;
    [Range(0f, 1f)] public float volume = 1f;

    // Raised once when the name is complete.
    public event Action Finished;

    public bool Active { get; private set; }
    public bool IsSolvedFor(SizeInteractable t) => t != null && solvedFor == t;

    SizeInteractable current, solvedFor;
    GameObject board;
    string word;
    readonly List<int> blanks = new List<int>();          // indices in word the player fills, in order
    readonly List<Vector3> slotPos = new List<Vector3>(); // local position of each letter of word
    readonly Dictionary<int, Renderer> slotPlates = new Dictionary<int, Renderer>();
    readonly List<Transform> letters = new List<Transform>(); // given + placed cubes, for the final hop
    int nextBlank;
    float slotCube;
    Material matCube, matGiven, matPlaced, matWrong, matSlot, matNextSlot;
    AudioSource audioSource;

    void Awake()
    {
        Material baseMat = cubeMaterial;
        if (baseMat == null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            baseMat = s != null ? new Material(s) : new Material(Shader.Find("Standard"));
            Debug.LogWarning("NamePuzzle: no Cube Material set, the cubes may not show in a build.", this);
        }
        matCube = Tinted(baseMat, cubeColor);
        matGiven = Tinted(baseMat, givenColor);
        matPlaced = Tinted(baseMat, placedColor);
        matWrong = Tinted(baseMat, wrongColor);
        matSlot = Tinted(baseMat, slotColor);
        matNextSlot = Tinted(baseMat, nextSlotColor);
    }

    // Drawn in the Transparent queue, i.e. after the real-size ghost (SizeItUp/Ghost draws on
    // top of everything at Transparent-1), so the ghost never covers the cubes in front of it.
    // The cubes stay solid (the material's own blending/depth is unchanged).
    static Material Tinted(Material baseMat, Color c) =>
        new Material(baseMat) { color = c, renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent };

    // Builds the puzzle for this animal (replacing any previous one).
    public void Begin(SizeInteractable target)
    {
        Clear();
        if (target == null) return;
        word = target.PuzzleWord.Trim().ToUpperInvariant();
        if (word.Length == 0) return;
        current = target;
        Active = true;
        Build(target);
    }

    // Removes the board. The animal stays solved if it was.
    public void Clear()
    {
        StopAllCoroutines();
        if (board != null) Destroy(board);
        board = null;
        if (prompt != null) prompt.gameObject.SetActive(false);
        if (hideWhileShown != null) hideWhileShown.SetActive(true);
        Active = false;
        current = null;
        blanks.Clear();
        slotPos.Clear();
        slotPlates.Clear();
        letters.Clear();
    }

    void Build(SizeInteractable target)
    {
        // The board's forward points away from the player (like a world-space canvas), so the
        // cubes sit on its -z side, facing the player.
        board = new GameObject("NamePuzzleBoard");
        Vector3 rowCenter, trayCenter;
        float rowWidth, rowCube, trayCube, lift;
        bool onCard = nameRow != null && tray != null;
        if (onCard)
        {
            // On the score card: the name row takes the title's place, the tray is at the bottom.
            board.transform.SetPositionAndRotation(nameRow.position, nameRow.rotation);
            rowCenter = Vector3.zero;
            trayCenter = board.transform.InverseTransformPoint(tray.position);
            trayCenter.z = 0f;
            rowWidth = nameRow.rect.width * nameRow.lossyScale.x;
            rowCube = Mathf.Min(cubeSize, nameRow.rect.height * nameRow.lossyScale.y * 0.85f);
            trayCube = Mathf.Min(cubeSize, tray.rect.height * tray.lossyScale.y * 0.85f);
            float trayWidth = tray.rect.width * tray.lossyScale.x;
            int maxTray = Mathf.Max(1, maxCubes);
            trayCube = Mathf.Min(trayCube, trayWidth / maxTray - gap);
            lift = 0.01f; // in front of the card, not inside it
        }
        else
        {
            Transform eyes = head != null ? head : (Camera.main != null ? Camera.main.transform : null);
            if (eyes == null) { Debug.LogWarning("NamePuzzle: no head camera.", this); Destroy(board); board = null; Active = false; return; }
            Vector3 dir = target.transform.position - eyes.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) { dir = eyes.forward; dir.y = 0f; }
            dir.Normalize();
            board.transform.SetPositionAndRotation(eyes.position + dir * distance, Quaternion.LookRotation(dir, Vector3.up));
            rowCenter = new Vector3(0f, -slotsBelowEyes, 0f);
            trayCenter = new Vector3(0f, -trayBelowEyes, -trayCloser);
            rowWidth = maxSlotsWidth;
            rowCube = trayCube = cubeSize;
            lift = 0f;
        }

        // Which letters the player places: all of them, or for long names an evenly spread
        // choice of Max Cubes letters (the rest are filled in).
        var letterIdx = new List<int>();
        for (int i = 0; i < word.Length; i++) if (char.IsLetter(word[i])) letterIdx.Add(i);
        int toPlace = Mathf.Min(letterIdx.Count, Mathf.Max(1, maxCubes));
        for (int k = 0; k < toPlace; k++)
        {
            int pick = Mathf.Clamp(Mathf.RoundToInt((k + 0.5f) * letterIdx.Count / toPlace - 0.5f), 0, letterIdx.Count - 1);
            if (!blanks.Contains(letterIdx[pick])) blanks.Add(letterIdx[pick]);
        }
        blanks.Sort();

        // Row of slots: smaller for long names so it never gets too wide.
        int n = word.Length;
        float step = Mathf.Min(rowCube + gap, rowWidth / n);
        slotCube = step * rowCube / (rowCube + gap);
        for (int i = 0; i < n; i++)
        {
            var p = rowCenter + new Vector3((i - (n - 1) * 0.5f) * step, 0f, onCard ? -(slotCube * tileDepth * 0.5f + lift) : 0f);
            slotPos.Add(p);
            if (word[i] == ' ') continue;
            if (blanks.Contains(i))
            {
                // Dark plate the tile will sit in front of.
                var plate = MakeBlock("Slot", p + Vector3.forward * (slotCube * tileDepth * 0.5f + 0.005f), new Vector3(slotCube, slotCube, 0.01f), matSlot);
                slotPlates[i] = plate.GetComponent<Renderer>();
            }
            else
            {
                var given = MakeBlock("Given " + word[i], p, TileScale(slotCube), matGiven);
                AddLetter(given.transform, word[i]);
                letters.Add(given.transform);
            }
        }

        // Tray with the missing letters, shuffled (never already in the right order).
        var trayLetters = new List<char>();
        foreach (int i in blanks) trayLetters.Add(word[i]);
        Shuffle(trayLetters);
        float trayStep = trayCube + gap;
        for (int k = 0; k < trayLetters.Count; k++)
        {
            var p = trayCenter + new Vector3((k - (trayLetters.Count - 1) * 0.5f) * trayStep, 0f, onCard ? -(trayCube * tileDepth * 0.5f + lift) : 0f);
            var go = MakeBlock("Letter " + trayLetters[k], p, TileScale(trayCube), matCube, keepCollider: true);
            AddLetter(go.transform, trayLetters[k]);
            var cube = go.AddComponent<LetterCube>();
            cube.puzzle = this;
            cube.letter = trayLetters[k];
            cube.restLocalPos = p;
            GazeHighlight.On(go).hoverScale = 1.15f;
        }

        // Short instruction: the card's own text, or a 3D text above the slots.
        string instruction = Lang.T("Spell the animal's name!", "Kirjoita eläimen nimi!");
        if (prompt != null)
        {
            prompt.text = instruction;
            prompt.gameObject.SetActive(true);
        }
        else
        {
            var t = new GameObject("Prompt").AddComponent<TextMeshPro>();
            t.transform.SetParent(board.transform, false);
            t.transform.localPosition = rowCenter + new Vector3(0f, slotCube * 0.5f + 0.08f, 0f);
            t.rectTransform.sizeDelta = new Vector2(rowWidth, 0.12f);
            if (font != null) t.font = font;
            t.text = instruction;
            t.fontSize = 0.6f;
            t.alignment = TextAlignmentOptions.Center;
            t.color = promptColor;
            t.fontStyle = FontStyles.Bold;
            NoShadows(t.GetComponent<Renderer>());
        }
        if (hideWhileShown != null) hideWhileShown.SetActive(false);

        nextBlank = 0;
        MarkNextSlot();
    }

    Vector3 TileScale(float size) => new Vector3(size, size, size * tileDepth);

    GameObject MakeBlock(string name, Vector3 localPos, Vector3 localScale, Material mat, bool keepCollider = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (!keepCollider) Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(board.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = localScale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        NoShadows(r);
        return go;
    }

    // The letter on the cube's face that looks at the player.
    void AddLetter(Transform cube, char c)
    {
        var t = new GameObject("Text").AddComponent<TextMeshPro>();
        t.transform.SetParent(cube, false);
        t.transform.localPosition = new Vector3(0f, 0f, -0.51f);
        t.rectTransform.sizeDelta = new Vector2(0.9f, 0.9f);
        if (font != null) t.font = font;
        t.text = c.ToString();
        t.enableAutoSizing = true;
        t.fontSizeMin = 0.05f;
        t.fontSizeMax = 20f;
        t.alignment = TextAlignmentOptions.Center;
        t.fontStyle = FontStyles.Bold;
        t.color = letterColor;
        NoShadows(t.GetComponent<Renderer>());
    }

    static void NoShadows(Renderer r)
    {
        if (r == null) return;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    static void Shuffle(List<char> list)
    {
        if (list.Count < 2) return;
        string original = new string(list.ToArray());
        for (int tries = 0; tries < 10; tries++)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            if (new string(list.ToArray()) != original) return;
        }
    }

    void MarkNextSlot()
    {
        for (int k = 0; k < blanks.Count; k++)
            if (slotPlates.TryGetValue(blanks[k], out Renderer r))
                r.sharedMaterial = k == nextBlank ? matNextSlot : matSlot;
    }

    // Called by a LetterCube when the player taps it.
    public void OnTapped(LetterCube cube)
    {
        if (!Active || cube.placed || nextBlank >= blanks.Count) return;
        int index = blanks[nextBlank];
        if (cube.letter == word[index])
        {
            cube.placed = true;
            nextBlank++;
            var col = cube.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            var hl = cube.GetComponent<GazeHighlight>();
            if (hl != null) hl.enabled = false; // back to its normal size
            if (cube.anim != null) StopCoroutine(cube.anim);
            cube.anim = StartCoroutine(Fly(cube, slotPos[index], slotCube));
            letters.Add(cube.transform);
            Play(correctSound);
            MarkNextSlot();
            if (nextBlank >= blanks.Count) StartCoroutine(Solved());
        }
        else
        {
            if (cube.anim != null) StopCoroutine(cube.anim);
            cube.anim = StartCoroutine(Shake(cube));
            Play(wrongSound);
        }
    }

    IEnumerator Fly(LetterCube cube, Vector3 to, float endSize)
    {
        Transform t = cube.transform;
        Vector3 from = t.localPosition;
        float startSize = t.localScale.x;
        const float duration = 0.35f;
        for (float e = 0f; e < duration; e += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, e / duration);
            t.localPosition = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.12f);
            t.localScale = TileScale(Mathf.Lerp(startSize, endSize, k));
            yield return null;
        }
        t.localPosition = to;
        t.localScale = TileScale(endSize);
        t.GetComponent<Renderer>().sharedMaterial = matPlaced;
        cube.anim = null;
    }

    IEnumerator Shake(LetterCube cube)
    {
        Transform t = cube.transform;
        var r = t.GetComponent<Renderer>();
        r.sharedMaterial = matWrong;
        const float duration = 0.35f;
        for (float e = 0f; e < duration; e += Time.deltaTime)
        {
            float x = Mathf.Sin(e * 55f) * 0.025f * (1f - e / duration);
            t.localPosition = cube.restLocalPos + Vector3.right * x;
            yield return null;
        }
        t.localPosition = cube.restLocalPos;
        r.sharedMaterial = matCube;
        cube.anim = null;
    }

    // The whole name is there: a little wave over the letters, then the panel is told.
    IEnumerator Solved()
    {
        solvedFor = current;
        Active = false;
        yield return new WaitForSeconds(0.4f); // the last cube lands
        Play(solvedSound);
        if (prompt != null) prompt.text = Lang.T("Well done!", "Hienoa!");
        Finished?.Invoke();

        // Wave from left to right.
        letters.Sort((a, b) => a.localPosition.x.CompareTo(b.localPosition.x));
        var basePos = new List<Vector3>();
        foreach (Transform t in letters) basePos.Add(t.localPosition);
        const float hop = 0.3f, delay = 0.06f;
        float total = hop + delay * letters.Count;
        for (float e = 0f; e < total; e += Time.deltaTime)
        {
            for (int i = 0; i < letters.Count; i++)
            {
                if (letters[i] == null) continue;
                float k = Mathf.Clamp01((e - i * delay) / hop);
                letters[i].localPosition = basePos[i] + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.06f);
            }
            yield return null;
        }
        for (int i = 0; i < letters.Count; i++) if (letters[i] != null) letters[i].localPosition = basePos[i];
    }

    void Play(AudioClip clip)
    {
        if (clip == null) return;
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }
        audioSource.PlayOneShot(clip, volume);
    }

    void OnDestroy()
    {
        foreach (var m in new[] { matCube, matGiven, matPlaced, matWrong, matSlot, matNextSlot })
            if (m != null) Destroy(m);
    }
}
