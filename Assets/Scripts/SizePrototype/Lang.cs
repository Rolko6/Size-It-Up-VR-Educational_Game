using System;
using System.Collections.Generic;
using UnityEngine;

public enum Language { English = 0, Finnish = 1 }

// The language of the game's texts (English / Finnish). Chosen with the flag buttons in the
// main menu (LanguageButton) and kept on the device (PlayerPrefs), so every scene uses it.
//   - Texts placed in the scenes have a LocalizedText component (English + Finnish version)
//     that follows the language, also when it is switched while the text is visible.
//   - Texts built in code (score card, animal names) ask Lang.T / Lang.Animal.
public static class Lang
{
    const string Key = "Language";
    static Language? current;

    // Raised after the language changes (LocalizedText and LanguageButton listen to it).
    public static event Action Changed;

    public static Language Current
    {
        get
        {
            if (current == null) current = (Language)PlayerPrefs.GetInt(Key, (int)Language.English);
            return current.Value;
        }
    }

    public static bool Finnish => Current == Language.Finnish;

    public static void Set(Language language)
    {
        if (language == Current) return;
        current = language;
        PlayerPrefs.SetInt(Key, (int)language);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    // The text in the current language (English if there is no Finnish version).
    public static string T(string english, string finnish) =>
        Finnish && !string.IsNullOrEmpty(finnish) ? finnish : english;

    // Animal names shown on the score card (SizeInteractable.DisplayName is English).
    static readonly Dictionary<string, string> animalsFinnish = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "Fox", "Kettu" },
        { "Deer", "Peura" },
        { "Stag", "Saksanhirvi" },
        { "Wolf", "Susi" },
        { "Bear", "Karhu" },
        { "T-Rex", "T-Rex" },
        { "Trex", "T-Rex" },
        { "Triceratops", "Triceratops" },
        { "Stegosaurus", "Stegosaurus" },
        { "Velociraptor", "Velociraptor" },
        { "Apatosaurus", "Apatosaurus" },
        { "Great White Shark", "Valkohai" },
        { "Shark", "Hai" },
        { "Manta Ray", "Manta" },
        { "MantaRay", "Manta" },
        { "Humpback Whale", "Ryhävalas" },
        { "Whale", "Valas" },
        { "Dolphin", "Delfiini" },
        { "Tuna", "Tonnikala" },
        { "Clownfish", "Vuokkokala" },
        { "Angelfish", "Enkelikala" },
    };

    public static string Animal(string englishName)
    {
        if (!Finnish || string.IsNullOrEmpty(englishName)) return englishName;
        return animalsFinnish.TryGetValue(englishName.Trim(), out string fi) ? fi : englishName;
    }
}
