using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppTMPro;

namespace HebrewKids;

/// <summary>
/// Every string that reaches a TextMeshPro component passes through here. Strings containing
/// Hebrew are made RTL-ready (HebrewText.Prepare) and the component is switched to TMP's
/// right-to-left layout; when the component later shows non-Hebrew text again it's switched back.
/// </summary>
[HarmonyPatch]
public static class TextPatches
{
    public static bool Active = true;

    // components we switched to RTL -> their original alignment
    private static readonly Dictionary<IntPtr, TextAlignmentOptions> Switched = new();
    private static readonly HashSet<string> LoggedMissing = new();

    /// <summary>
    /// Text entry points differ between TMP versions (Unity 6 adds SetText(string)), so targets
    /// are discovered at runtime; a missing overload must not break the other patches.
    /// </summary>
    private static IEnumerable<MethodBase> TargetMethods()
    {
        var setter = AccessTools.PropertySetter(typeof(TMP_Text), nameof(TMP_Text.text));
        if (setter != null) yield return setter;
        // Patch only ONE of the SetText overloads: in the game build, SetText(string) and
        // SetText(string, bool) are compiled to the same native function. Hooking both detours it
        // twice, the "original" call re-enters the patch, and the game dies with a stack overflow.
        var setText = AccessTools.Method(typeof(TMP_Text), nameof(TMP_Text.SetText), new[] { typeof(string), typeof(bool) })
                      ?? AccessTools.Method(typeof(TMP_Text), nameof(TMP_Text.SetText), new[] { typeof(string) });
        if (setText != null) yield return setText;
        // Unity 6 TMP routes text through an internal method as well; patching it too is harmless
        // (HebrewText.Prepare is idempotent) and catches callers that bypass the public entry points.
        var internalSet = AccessTools.Method(typeof(TMP_Text), "SetTextInternal", new[] { typeof(string) });
        if (internalSet != null) yield return internalSet;
    }

    [HarmonyPrefix]
    private static void Prefix(TMP_Text __instance, ref string __0) => Handle(__instance, ref __0);

    private static void Handle(TMP_Text text, ref string s)
    {
        if (!Active || text == null || s == null) return;
        try
        {
            var prepared = HebrewText.Prepare(s);
            var ptr = text.Pointer;
            if (prepared != null)
            {
                s = prepared;
                if (!Switched.ContainsKey(ptr))
                {
                    var align = text.alignment;
                    Switched[ptr] = align;
                    if (HebrewKidsMod.AlignRight && ((int)align & 0xFF) == 0x1) // horizontal Left
                        text.alignment = (TextAlignmentOptions)(((int)align & ~0xFF) | 0x4); // -> Right
                }
                if (!text.isRightToLeftText) text.isRightToLeftText = true;
            }
            else
            {
                if (Switched.Remove(ptr, out var original))
                {
                    text.isRightToLeftText = false;
                    if (text.alignment != original) text.alignment = original;
                }
                if (HebrewKidsMod.LogMissing) LogMissing(s);
            }
        }
        catch (Exception e)
        {
            Active = false; // never break the game's UI; disable ourselves and report
            HebrewKidsMod.Log.Error("Hebrew text patch failed and was disabled: " + e);
        }
    }

    private static void LogMissing(string s)
    {
        if (s.Length < 3 || LoggedMissing.Count > 5000) return;
        var letters = 0;
        foreach (var c in s)
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) letters++;
        if (letters < 3 || !LoggedMissing.Add(s)) return;
        HebrewKidsMod.Log.Msg("[untranslated] " + s.Replace("\n", "\\n"));
    }
}
