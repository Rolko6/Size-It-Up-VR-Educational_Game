using TMPro;
using UnityEngine;

// Put it on a TextMeshPro text that the player reads: it shows the English or the Finnish
// version, following Lang (the flag buttons in the main menu). Rich text tags (<b>, <color>,
// <size> ...) work in both versions. Leave Finnish empty to keep the English text.
// Not for texts that a script rewrites (height value, score card) - those use Lang.T.
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [TextArea(2, 10)] public string english;
    [TextArea(2, 10)] public string finnish;

    TMP_Text label;

    void Awake()
    {
        label = GetComponent<TMP_Text>();
        if (string.IsNullOrEmpty(english)) english = label.text;
    }

    void OnEnable()
    {
        Lang.Changed += Apply;
        Apply();
    }

    void OnDisable() => Lang.Changed -= Apply;

    public void Apply()
    {
        if (label == null) label = GetComponent<TMP_Text>();
        label.text = Lang.T(english, finnish);
    }
}
