using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using Il2CppTMPro;

namespace HebrewKids;

/// <summary>
/// Every string that reaches a TextMeshPro component through <c>TMP_Text.text</c> passes through here.
/// Strings containing Hebrew are made RTL-ready (HebrewText.Prepare) and the component is switched to
/// TMP's right-to-left layout; when the component later shows non-Hebrew text again it's switched back.
///
/// Patches are applied manually (not via [HarmonyPatch]) so each one is logged before and after it is
/// applied: a native crash then shows up in MelonLoader's Latest.log as the last line written.
/// The SetText and SetTextInternal hooks are opt-in. 0.1.0 crashed because it hooked both SetText
/// overloads, which share one native function. See <see cref="HebrewKidsMod.ExtraTextHooks"/>.
/// </summary>
public static class TextPatches
{
    public static bool Active = true;

    // components we switched to RTL -> their original alignment
    private static readonly Dictionary<IntPtr, TextAlignmentOptions> Switched = new();
    private static readonly HashSet<string> LoggedMissing = new();
    private static readonly HashSet<string> FirstCallLogged = new();
    private static int mainThread;

    public static void Apply(HarmonyLib.Harmony harmony, bool extraHooks)
    {
        mainThread = Thread.CurrentThread.ManagedThreadId;
        PatchOne(harmony, "TMP_Text.text setter",
            AccessTools.PropertySetter(typeof(TMP_Text), nameof(TMP_Text.text)), nameof(SetterPrefix));
        if (!extraHooks) return;
        // Patch only ONE of the SetText overloads: in the game build, SetText(string) and
        // SetText(string, bool) are compiled to the same native function. Hooking both detours it
        // twice, the "original" call re-enters the patch, and the game dies with a stack overflow.
        PatchOne(harmony, "TMP_Text.SetText",
            AccessTools.Method(typeof(TMP_Text), nameof(TMP_Text.SetText), new[] { typeof(string), typeof(bool) })
            ?? AccessTools.Method(typeof(TMP_Text), nameof(TMP_Text.SetText), new[] { typeof(string) }),
            nameof(SetTextPrefix));
        PatchOne(harmony, "TMP_Text.SetTextInternal(string)",
            AccessTools.Method(typeof(TMP_Text), "SetTextInternal", new[] { typeof(string) }),
            nameof(SetTextInternalPrefix));
    }

    private static void PatchOne(HarmonyLib.Harmony harmony, string label, MethodBase target, string prefix)
    {
        if (target == null)
        {
            HebrewKidsMod.Msg($"skip patch {label}: method not found");
            return;
        }
        HebrewKidsMod.Msg($"patching {label} ...");
        try
        {
            harmony.Patch(target, prefix: new HarmonyMethod(typeof(TextPatches), prefix));
            HebrewKidsMod.Msg($"patched {label}");
        }
        catch (Exception e)
        {
            HebrewKidsMod.Error($"could not patch {label}: {e}");
        }
    }

    private static void SetterPrefix(TMP_Text __instance, ref string value) => Handle(__instance, ref value, "text setter");
    private static void SetTextPrefix(TMP_Text __instance, ref string __0) => Handle(__instance, ref __0, "SetText");
    private static void SetTextInternalPrefix(TMP_Text __instance, ref string __0) => Handle(__instance, ref __0, "SetTextInternal");

    private static void Handle(TMP_Text text, ref string s, string hook)
    {
        if (!Active) return;
        try
        {
            if (FirstCallLogged.Count < 3 && FirstCallLogged.Add(hook))
                HebrewKidsMod.Msg($"first call of {hook} hook (thread {Thread.CurrentThread.ManagedThreadId}, main {mainThread})");
            if (text == null || s == null) return;
            if (Thread.CurrentThread.ManagedThreadId != mainThread) return; // UI is main-thread only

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
            HebrewKidsMod.Error("Hebrew text patch failed and was disabled: " + e);
        }
    }

    private static void LogMissing(string s)
    {
        if (s.Length < 3 || LoggedMissing.Count > 5000) return;
        var letters = 0;
        foreach (var c in s)
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z')) letters++;
        if (letters < 3 || !LoggedMissing.Add(s)) return;
        HebrewKidsMod.Msg("[untranslated] " + s.Replace("\n", "\\n"));
    }
}
