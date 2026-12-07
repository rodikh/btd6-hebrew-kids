using System;
using BTD_Mod_Helper;
using BTD_Mod_Helper.Api.ModOptions;
using HebrewKids;
using Il2CppNinjaKiwi.Localization;
using MelonLoader;

[assembly: MelonInfo(typeof(HebrewKidsMod), "Hebrew for Kids", "0.1.0", "rodikh")]
[assembly: MelonGame("Ninja Kiwi", "BloonsTD6")]

namespace HebrewKids;

/// <summary>
/// Hebrew (with full nikud, simplified for young readers) translation for BTD6.
///
/// How it works
///  1. A Hebrew font is built at runtime from pre-baked SDF atlas data (tools/build_font.py)
///     and added as a fallback to every TextMeshPro font in the game. Each letter+nikud
///     combination is one pre-composed glyph (Private Use Area), so nikud is always placed
///     correctly even though TMP itself can't position combining marks.
///  2. Translations are written into the game's LocalizationManager text table.
///  3. A Harmony patch on TMP_Text's text setters switches any text that contains Hebrew
///     to right-to-left layout and fixes numbers / Latin runs / brackets (HebrewText.Prepare).
/// </summary>
public class HebrewKidsMod : BloonsTD6Mod
{
    public static readonly ModSettingBool Enabled = new(true)
    {
        displayName = "Hebrew translation",
        description = "Show the game in Hebrew with nikud. Turning it off takes effect after a restart.",
        requiresRestart = true
    };

    public static readonly ModSettingDouble HebrewScale = new(1.1)
    {
        displayName = "Hebrew letter size",
        description = "Size of Hebrew letters relative to the game font (1.0 = same size).",
        min = 0.7, max = 1.6, slider = true, stepSize = 0.05f,
        requiresRestart = true
    };

    public static readonly ModSettingBool AlignRight = new(true)
    {
        displayName = "Right-align Hebrew text",
        description = "Left-aligned text boxes are right-aligned while they show Hebrew."
    };

    public static readonly ModSettingBool LogMissing = new(false)
    {
        displayName = "Log untranslated text (debug)",
        description = "Writes English text that appears on screen and has no translation to the MelonLoader log."
    };

    internal static MelonLogger.Instance Log;
    private static bool languageHookAdded;

    public override void OnApplicationStart()
    {
        Log = LoggerInstance;
        TextPatches.Active = Enabled;
    }

    public override void OnTitleScreen()
    {
        if (!Enabled) return;
        try
        {
            HebrewFont.Install((float)(double)HebrewScale);
        }
        catch (Exception e)
        {
            Log.Error("Failed to build the Hebrew font: " + e);
        }

        try
        {
            Translations.Apply();
        }
        catch (Exception e)
        {
            Log.Error("Failed to apply Hebrew translations: " + e);
        }

        if (!languageHookAdded)
        {
            languageHookAdded = true;
            LocalizationManager.Instance.add_OnLanguageChanged(new Action(() =>
            {
                // The game reloads its text table when the language changes; write Hebrew back.
                try { Translations.Apply(); } catch (Exception e) { Log.Error(e.ToString()); }
            }));
        }
    }

    public override void OnMainMenu()
    {
        if (!Enabled) return;
        // Fonts for some screens are loaded lazily; make sure they all get the Hebrew fallback.
        HebrewFont.AttachToAllFonts();
    }
}
