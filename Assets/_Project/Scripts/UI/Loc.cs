using System;
using System.Collections.Generic;
using UnityEngine;

// Texts live in Assets/Resources/Localization.txt. Unknown texts are shown unchanged,
// so a missing translation never hides information.
// Do not call T() from field initializers: Unity forbids loading resources there.
public static class Loc
{
    const string Pref = "RF.Language";
    static Dictionary<string, string[]> table;
    static string[] codes, names;
    static int index;
    public static event Action Changed;

    public static string[] Languages { get { Load(); return names; } }
    public static int Index { get { Load(); return index; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { table = null; Changed = null; }

    public static void Set(int language)
    {
        Load();
        language = (language % names.Length + names.Length) % names.Length;
        if (language == index) return;
        index = language;
        PlayerPrefs.SetString(Pref, codes[index]);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    public static string T(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        Load();
        int from = 0, to = text.Length;
        while (from < to && text[from] == ' ') from++;
        while (to > from && text[to - 1] == ' ') to--;
        bool padded = from > 0 || to < text.Length;
        if (!table.TryGetValue(padded ? text.Substring(from, to - from) : text, out var row)) return text;
        string value = index < row.Length ? row[index] : "";
        if (value.Length == 0) return text;
        return padded ? text.Substring(0, from) + value + text.Substring(to) : value;
    }

    static void Load()
    {
        if (table != null) return;
        table = new Dictionary<string, string[]>(StringComparer.Ordinal);
        codes = new[] { "en" };
        names = new[] { "English" };
        var asset = Resources.Load<TextAsset>("Localization");
        if (!asset) { Debug.LogError("Resources/Localization.txt is missing."); return; }
        foreach (string raw in asset.text.Split('\n'))
        {
            string line = raw.Trim('\r', '\uFEFF');
            if (line.Length == 0 || line.StartsWith("# ")) continue;
            string[] cells = line.Split('¦');
            if (cells.Length < 2) continue;
            var values = new string[cells.Length - 1];
            for (int i = 0; i < values.Length; i++) values[i] = cells[i + 1].Trim().Replace("\\n", "\n");
            string key = cells[0].Trim().Replace("\\n", "\n");
            if (key == "@codes") codes = values;
            else if (key == "@names") names = values;
            else if (!table.TryAdd(key, values)) Debug.LogWarning("Localization.txt: duplicate key " + key);
        }
        string fallback = Application.systemLanguage == SystemLanguage.Slovak ? "sk" : "en";
        index = Mathf.Max(0, Array.IndexOf(codes, PlayerPrefs.GetString(Pref, fallback)));
    }
}
