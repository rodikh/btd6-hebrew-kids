using System.Collections.Generic;
using System.Text.Json;
using Il2CppNinjaKiwi.Localization;

namespace HebrewKids;

/// <summary>Writes the Hebrew strings into the game's localization tables.</summary>
public static class Translations
{
    private static Dictionary<string, string> table;

    public static IReadOnlyDictionary<string, string> Table => table ??= Load();

    private static Dictionary<string, string> Load()
    {
        using var s = typeof(Translations).Assembly.GetManifestResourceStream("HebrewKids.translations.json");
        if (s == null)
        {
            HebrewKidsMod.Error("embedded translations.json missing");
            return new Dictionary<string, string>();
        }
        return JsonSerializer.Deserialize<Dictionary<string, string>>(s) ?? new Dictionary<string, string>();
    }

    public static void Apply()
    {
        var lm = LocalizationManager.Instance;
        if (lm == null) return;

        var active = lm.textTable;
        var fallback = lm.defaultTable;
        var count = 0;
        foreach (var (key, value) in Table)
        {
            if (active != null) active[key] = value;
            if (fallback != null && (active == null || fallback.Pointer != active.Pointer)) fallback[key] = value;
            count++;
        }
        HebrewKidsMod.Msg($"Applied {count} Hebrew strings (language: {lm.ActiveLanguage})");
        HebrewKidsMod.Msg("refreshing on-screen text");
        lm.UpdateAllTextObjectsForLanguageAsync();
    }
}
