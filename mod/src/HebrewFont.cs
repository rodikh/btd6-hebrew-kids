using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppTMPro;
using UnityEngine;

namespace HebrewKids;

/// <summary>
/// Builds a static SDF TMP_FontAsset from the pre-baked atlas (tools/build_font.py) and adds it
/// as a fallback font to every TMP font in the game.
///
/// Design notes:
///  * Only serialized fields (m_*) are written — never internal setters — because IL2CPP may strip
///    code the game never calls, but serialized fields always survive.
///  * UnityEngine.TextCore types (Glyph, GlyphMetrics, GlyphRect, FaceInfo, GlyphRenderMode) are
///    used through reflection only. That keeps the mod compilable against the public BTD6 CI
///    reference assemblies (which don't include TextCoreFontEngineModule) and makes it tolerant
///    of field type differences between Unity versions (e.g. int vs float point size).
/// </summary>
public static class HebrewFont
{
    public static TMP_FontAsset Font { get; private set; }

    private const BindingFlags Inst = BindingFlags.Public | BindingFlags.Instance;

    private static Stream Resource(string name) =>
        typeof(HebrewFont).Assembly.GetManifestResourceStream("HebrewKids." + name)
        ?? throw new FileNotFoundException("embedded resource missing: " + name);

    public static void Install(float scale)
    {
        if (Font == null)
        {
            Font = Build(scale);
            HebrewKidsMod.Msg($"Hebrew font ready: {Font.m_CharacterTable.Count} glyphs");
        }
        AttachToAllFonts();
    }

    private static TMP_FontAsset Build(float scale)
    {
        using var metaStream = Resource("hebrew_font.json");
        using var doc = JsonDocument.Parse(metaStream);
        var root = doc.RootElement;
        var width = root.GetProperty("atlasWidth").GetInt32();
        var height = root.GetProperty("atlasHeight").GetInt32();
        var padding = root.GetProperty("padding").GetInt32();
        var face = root.GetProperty("face");
        Step($"metadata read: atlas {width}x{height}, padding {padding}");

        // --- atlas texture (Alpha8, rows already bottom-up) ---------------------------------
        byte[] raw;
        using (var s = Resource("hebrew_atlas.bytes"))
        using (var ms = new MemoryStream())
        {
            s.CopyTo(ms);
            raw = ms.ToArray();
        }
        if (raw.Length != width * height)
            throw new InvalidDataException($"atlas size {raw.Length} != {width}x{height}");

        Step("creating atlas texture");
        var tex = new Texture2D(width, height, TextureFormat.Alpha8, false, true)
        {
            name = "BTD6 Hebrew Nikud Atlas",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontUnloadUnusedAsset
        };
        tex.LoadRawTextureData((Il2CppStructArray<byte>)raw);
        tex.Apply(false, true);
        Step("atlas texture uploaded");

        // --- the font asset ------------------------------------------------------------------
        var template = FindTemplateFont()
                       ?? throw new InvalidOperationException("no TMP font found to use as a template");
        Step($"template font: {template.name}; creating font asset");
        var font = ScriptableObject.CreateInstance(Il2CppType.Of<TMP_FontAsset>()).Cast<TMP_FontAsset>();
        font.name = "BTD6 Hebrew Nikud SDF";
        font.hideFlags = HideFlags.DontUnloadUnusedAsset;
        font.m_Version = "1.1.0";

        // FaceInfo: copy the game font's (so unknown fields are sane), then overwrite metrics.
        var fontType = typeof(TMP_FontAsset);
        var fi = Get(template, "faceInfo") ?? Get(template, "m_FaceInfo");
        Set(fi, "m_FamilyName", face.GetProperty("familyName").GetString());
        Set(fi, "m_StyleName", "Regular");
        Set(fi, "m_PointSize", face.GetProperty("pointSize").GetDouble());
        Set(fi, "m_Scale", (double)scale);
        Set(fi, "m_UnitsPerEM", face.GetProperty("unitsPerEM").GetDouble());
        foreach (var (json, field) in new[]
                 {
                     ("lineHeight", "m_LineHeight"), ("ascentLine", "m_AscentLine"), ("capLine", "m_CapLine"),
                     ("meanLine", "m_MeanLine"), ("descentLine", "m_DescentLine"),
                     ("superscriptOffset", "m_SuperscriptOffset"), ("superscriptSize", "m_SuperscriptSize"),
                     ("subscriptOffset", "m_SubscriptOffset"), ("subscriptSize", "m_SubscriptSize"),
                     ("underlineOffset", "m_UnderlineOffset"), ("underlineThickness", "m_UnderlineThickness"),
                     ("strikethroughOffset", "m_StrikethroughOffset"),
                     ("strikethroughThickness", "m_StrikethroughThickness"), ("tabWidth", "m_TabWidth")
                 })
            Set(fi, field, face.GetProperty(json).GetDouble());
        Set(fi, "m_Baseline", 0.0);
        Set(font, "m_FaceInfo", fi);
        Step("face info set");

        font.m_AtlasPopulationMode = AtlasPopulationMode.Static;
        Set(font, "m_AtlasRenderMode", Get(template, "m_AtlasRenderMode")); // SDF like the game fonts
        font.m_AtlasWidth = width;
        font.m_AtlasHeight = height;
        font.m_AtlasPadding = padding;
        font.m_AtlasTextures = new Il2CppReferenceArray<Texture2D>(new[] { tex });
        font.m_AtlasTextureIndex = 0;
        font.m_IsMultiAtlasTexturesEnabled = false;

        // --- glyph + character tables ---------------------------------------------------------
        var glyphTableProp = fontType.GetProperty("m_GlyphTable", Inst)
                             ?? throw new MissingMemberException("TMP_FontAsset.m_GlyphTable");
        var glyphListType = glyphTableProp.PropertyType;                 // Il2Cpp List<Glyph>
        var glyphType = glyphListType.GetGenericArguments()[0];          // UnityEngine.TextCore.Glyph
        var glyphs = New(glyphListType);
        var addGlyph = glyphListType.GetMethod("Add", new[] { glyphType })
                       ?? throw new MissingMethodException("List<Glyph>.Add");
        var metricsType = glyphType.GetProperty("m_Metrics", Inst)?.PropertyType
                          ?? throw new MissingMemberException("Glyph.m_Metrics");
        var rectType = glyphType.GetProperty("m_GlyphRect", Inst)?.PropertyType
                       ?? throw new MissingMemberException("Glyph.m_GlyphRect");

        Step($"building glyph table ({glyphType.FullName})");
        var chars = new Il2CppSystem.Collections.Generic.List<TMP_Character>();
        foreach (var g in root.GetProperty("glyphs").EnumerateArray())
        {
            var index = (uint)g.GetProperty("index").GetInt32();

            var metrics = New(metricsType);
            Set(metrics, "m_Width", D(g, "width"));
            Set(metrics, "m_Height", D(g, "height"));
            Set(metrics, "m_HorizontalBearingX", D(g, "bearingX"));
            Set(metrics, "m_HorizontalBearingY", D(g, "bearingY"));
            Set(metrics, "m_HorizontalAdvance", D(g, "advance"));

            var rect = New(rectType);
            Set(rect, "m_X", D(g, "x"));
            Set(rect, "m_Y", D(g, "y"));
            Set(rect, "m_Width", D(g, "w"));
            Set(rect, "m_Height", D(g, "h"));

            var glyph = New(glyphType);
            Set(glyph, "m_Index", (double)index);
            Set(glyph, "m_Metrics", metrics);
            Set(glyph, "m_GlyphRect", rect);
            Set(glyph, "m_Scale", 1.0);
            Set(glyph, "m_AtlasIndex", 0.0);
            addGlyph.Invoke(glyphs, new[] { glyph });

            var ch = new TMP_Character();
            ch.m_ElementType = TextElementType.Character;
            ch.m_Unicode = (uint)g.GetProperty("unicode").GetInt32();
            ch.m_GlyphIndex = index;
            ch.m_Scale = 1f;
            ch.m_TextAsset = font;
            Set(ch, "m_Glyph", glyph);
            chars.Add(ch);
        }
        glyphTableProp.SetValue(font, glyphs);
        font.m_CharacterTable = chars;
        Step($"glyph table built: {chars.Count} characters");

        // --- material: copy the game font's material so outlines / shaders match --------------
        var mat = template.material != null
            ? new Material(template.material)
            : new Material(Shader.Find("TextMeshPro/Distance Field"));
        mat.name = "BTD6 Hebrew Nikud Material";
        mat.hideFlags = HideFlags.DontUnloadUnusedAsset;
        mat.SetTexture("_MainTex", tex);
        mat.SetFloat("_TextureWidth", width);
        mat.SetFloat("_TextureHeight", height);
        mat.SetFloat("_GradientScale", padding + 1);
        font.material = mat;
        Step("material set; reading font asset definition");

        font.ReadFontAssetDefinition();
        Step("font asset definition read");
        UnityEngine.Object.DontDestroyOnLoad(font);
        return font;
    }

    private static void Step(string s) => HebrewKidsMod.Msg("font: " + s);

    private static double D(JsonElement e, string name) => e.GetProperty(name).GetDouble();

    // ---------------------------------------------------------------- reflection helpers ----

    /// <summary>Creates an instance of an Il2Cpp wrapper type (struct or class).</summary>
    private static object New(Type t)
    {
        if (t.IsValueType) return Activator.CreateInstance(t);
        var ctor = t.GetConstructor(Type.EmptyTypes);
        if (ctor != null) return ctor.Invoke(null);
        // parameterless constructor stripped from the game: allocate the il2cpp object directly
        var klass = Il2CppClassPointerStore.GetNativeClassPointer(t);
        if (klass == IntPtr.Zero) throw new MissingMemberException(t.FullName + " class pointer");
        var ptr = IL2CPP.il2cpp_object_new(klass);
        return Activator.CreateInstance(t, ptr);
    }

    private static object Get(object target, string name)
    {
        var t = target.GetType();
        var p = t.GetProperty(name, Inst);
        if (p != null) return p.GetValue(target);
        var f = t.GetField(name, Inst);
        return f?.GetValue(target);
    }

    /// <summary>Sets a field or property, converting numbers/enums to the member's real type.</summary>
    private static void Set(object target, string name, object value)
    {
        var t = target.GetType();
        var p = t.GetProperty(name, Inst);
        var f = p == null ? t.GetField(name, Inst) : null;
        var memberType = p?.PropertyType ?? f?.FieldType
                         ?? throw new MissingMemberException(t.FullName + "." + name);
        if (value != null && !memberType.IsInstanceOfType(value))
        {
            if (memberType.IsEnum) value = Enum.ToObject(memberType, Convert.ToInt64(value));
            else if (value is IConvertible && memberType.IsPrimitive)
                value = Convert.ChangeType(memberType == typeof(uint) || memberType == typeof(int)
                    ? Math.Round(Convert.ToDouble(value)) : value, memberType);
        }
        if (p != null) p.SetValue(target, value);
        else f.SetValue(target, value);
    }

    // ---------------------------------------------------------------- fallback wiring -------

    private static TMP_FontAsset FindTemplateFont()
    {
        TMP_FontAsset any = null;
        foreach (var fa in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (fa == null) continue;
            if (fa.name == "Btd6FontBodySDF") return fa;
            any ??= fa;
        }
        return any;
    }

    /// <summary>Adds the Hebrew font as a fallback of every loaded TMP font (idempotent).</summary>
    public static void AttachToAllFonts()
    {
        if (Font == null) return;
        var added = 0;
        foreach (var fa in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
        {
            if (fa == null || fa.Pointer == Font.Pointer) continue;
            var list = fa.fallbackFontAssetTable;
            if (list == null)
            {
                list = new Il2CppSystem.Collections.Generic.List<TMP_FontAsset>();
                fa.fallbackFontAssetTable = list;
            }
            if (Contains(list, Font)) continue;
            Step($"attaching to {fa.name}");
            // insert first so Hebrew never resolves to some other fallback with partial coverage
            list.Insert(0, Font);
            added++;
        }

        try
        {
            var global = TMP_Settings.fallbackFontAssets;
            if (global != null && !Contains(global, Font))
            {
                global.Add(Font);
                added++;
            }
        }
        catch (Exception e)
        {
            HebrewKidsMod.Error("Could not add global TMP fallback: " + e.Message);
        }

        if (added > 0) HebrewKidsMod.Msg($"Hebrew font attached as fallback to {added} font(s)");
    }

    private static bool Contains(Il2CppSystem.Collections.Generic.List<TMP_FontAsset> list, TMP_FontAsset font)
    {
        for (var i = 0; i < list.Count; i++)
            if (list[i] != null && list[i].Pointer == font.Pointer) return true;
        return false;
    }
}
