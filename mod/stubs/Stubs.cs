#pragma warning disable
using System;
namespace Il2CppInterop.Runtime.InteropTypes {
  public class Il2CppObjectBase { public IntPtr Pointer => IntPtr.Zero; public T Cast<T>() where T : Il2CppObjectBase => default; }
}
namespace Il2CppInterop.Runtime.InteropTypes.Arrays {
  public class Il2CppStructArray<T> : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase where T : unmanaged {
    public static implicit operator Il2CppStructArray<T>(T[] a) => null; }
  public class Il2CppReferenceArray<T> : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase {
    public Il2CppReferenceArray(T[] a) {} public System.Collections.Generic.IEnumerator<T> GetEnumerator() { yield break; } }
}
namespace Il2CppInterop.Runtime { public static class Il2CppType { public static Il2CppSystem.Type Of<T>() => null; }
  public static class Il2CppClassPointerStore { public static IntPtr GetNativeClassPointer(System.Type t) => IntPtr.Zero; }
  public static class IL2CPP { public static IntPtr il2cpp_object_new(IntPtr k) => IntPtr.Zero; } }
namespace Il2CppSystem {
  public class Object : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase {}
  public class Type : Object {}
  public class Action : Object { public static implicit operator Action(System.Action a) => null; }
}
namespace Il2CppSystem.Collections.Generic {
  public class List<T> : Il2CppSystem.Object { public int Count => 0; public T this[int i] { get => default; set {} } public void Add(T t) {} public void Insert(int i, T t) {} }
  public class Dictionary<K,V> : Il2CppSystem.Object { public V this[K k] { get => default; set {} } }
}
namespace UnityEngine {
  [Flags] public enum HideFlags { None = 0, DontUnloadUnusedAsset = 32 }
  public class Object : Il2CppSystem.Object { public string name; public HideFlags hideFlags;
    public static void DontDestroyOnLoad(Object o) {}
    public static bool operator ==(Object a, Object b) => true; public static bool operator !=(Object a, Object b) => false; }
  public class ScriptableObject : Object { public static ScriptableObject CreateInstance(Il2CppSystem.Type t) => null; }
  public enum TextureFormat { Alpha8 = 1 }
  public enum FilterMode { Point, Bilinear }
  public enum TextureWrapMode { Repeat, Clamp }
  public class Texture2D : Object { public Texture2D(int w, int h, TextureFormat f, bool mip, bool linear) {}
    public FilterMode filterMode { get; set; } public TextureWrapMode wrapMode { get; set; }
    public void LoadRawTextureData(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte> d) {}
    public void Apply(bool a, bool b) {} }
  public class Shader : Object { public static Shader Find(string n) => null; }
  public class Material : Object { public Material(Material m) {} public Material(Shader s) {}
    public void SetTexture(string n, Texture2D t) {} public void SetFloat(string n, float v) {} }
  public static class Resources { public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<T> FindObjectsOfTypeAll<T>() where T : Object => null; }
}
namespace Il2CppInterop.Runtime.InteropTypes.Arrays {
  public partial class Il2CppReferenceArray2 {}
}
namespace UnityEngine.TextCore {
  public struct GlyphMetrics { public float m_Width, m_Height, m_HorizontalBearingX, m_HorizontalBearingY, m_HorizontalAdvance; }
  public struct GlyphRect { public int m_X, m_Y, m_Width, m_Height; }
  public class Glyph : Il2CppSystem.Object { public uint m_Index; public GlyphMetrics m_Metrics; public GlyphRect m_GlyphRect; public float m_Scale; public int m_AtlasIndex; }
  public class FaceInfo : Il2CppSystem.Object { public string m_FamilyName, m_StyleName; public int m_PointSize, m_UnitsPerEM; public float m_Scale, m_LineHeight, m_AscentLine, m_CapLine, m_MeanLine, m_Baseline, m_DescentLine, m_SuperscriptOffset, m_SuperscriptSize, m_SubscriptOffset, m_SubscriptSize, m_UnderlineOffset, m_UnderlineThickness, m_StrikethroughOffset, m_StrikethroughThickness, m_TabWidth; }
}
namespace UnityEngine.TextCore.LowLevel { public enum GlyphRenderMode { SDFAA = 4169 } }
namespace Il2CppTMPro {
  using UnityEngine; using UnityEngine.TextCore; using UnityEngine.TextCore.LowLevel;
  public enum AtlasPopulationMode { Static, Dynamic }
  public enum TextElementType { Character = 1, Sprite = 2 }
  public enum TextAlignmentOptions { TopLeft = 257 }
  public class TMP_Asset : ScriptableObject { public string m_Version; public FaceInfo m_FaceInfo; public Material material; public FaceInfo faceInfo => null; }
  public class TMP_Character : Il2CppSystem.Object { public TextElementType m_ElementType; public uint m_Unicode; public TMP_Asset m_TextAsset; public Glyph m_Glyph; public uint m_GlyphIndex; public float m_Scale; }
  public class TMP_FontAsset : TMP_Asset {
    public AtlasPopulationMode m_AtlasPopulationMode; public GlyphRenderMode m_AtlasRenderMode;
    public int m_AtlasWidth, m_AtlasHeight, m_AtlasPadding, m_AtlasTextureIndex; public bool m_IsMultiAtlasTexturesEnabled;
    public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Texture2D> m_AtlasTextures;
    public Il2CppSystem.Collections.Generic.List<Glyph> m_GlyphTable; public Il2CppSystem.Collections.Generic.List<TMP_Character> m_CharacterTable;
    public Il2CppSystem.Collections.Generic.List<TMP_FontAsset> fallbackFontAssetTable { get; set; }
    public void ReadFontAssetDefinition() {} }
  public class TMP_Settings : Object { public static Il2CppSystem.Collections.Generic.List<TMP_FontAsset> fallbackFontAssets => null; }
  public class TMP_Text : Object { public virtual string text { get; set; } public void SetText(string sourceText, bool syncTextInputBox = true) {}
    public TextAlignmentOptions alignment { get; set; } public bool isRightToLeftText { get; set; } }
}
namespace Il2CppNinjaKiwi.Localization {
  public enum Language { English }
  public class LocalizationManager : Il2CppSystem.Object { public static LocalizationManager Instance => null;
    public Il2CppSystem.Collections.Generic.Dictionary<string,string> textTable, defaultTable; public Language ActiveLanguage => default;
    public void add_OnLanguageChanged(Il2CppSystem.Action a) {} public void UpdateAllTextObjectsForLanguageAsync() {} }
}
namespace MelonLoader {
  [AttributeUsage(AttributeTargets.Assembly)] public class MelonInfoAttribute : Attribute { public MelonInfoAttribute(System.Type t, string n, string v, string a) {} }
  [AttributeUsage(AttributeTargets.Assembly)] public class MelonGameAttribute : Attribute { public MelonGameAttribute(string d, string g) {} }
  public class MelonLogger { public static void Msg(string s) {} public static void Error(string s) {} public class Instance { public void Msg(string s) {} public void Warning(string s) {} public void Error(string s) {} } }
}
namespace BTD_Mod_Helper {
  public abstract class BloonsTD6Mod { protected MelonLoader.MelonLogger.Instance LoggerInstance => null; protected HarmonyLib.Harmony HarmonyInstance => null;
    public virtual void OnApplicationStart() {} public virtual void OnTitleScreen() {} public virtual void OnMainMenu() {} }
}
namespace BTD_Mod_Helper.Api.ModOptions {
  public abstract class ModSetting<T> { public string displayName, description; public bool requiresRestart; protected ModSetting(T v) {} public T GetValue() => default; }
  public class ModSettingBool : ModSetting<bool> { public ModSettingBool(bool v) : base(v) {} public static implicit operator bool(ModSettingBool s) => true; }
  public abstract class ModSettingNumber<T> : ModSetting<T> where T : struct { public T? min, max; public bool slider; protected ModSettingNumber(T v) : base(v) {} }
  public class ModSettingDouble : ModSettingNumber<double> { public float stepSize; public ModSettingDouble(double v) : base(v) {} public static implicit operator double(ModSettingDouble s) => 0; }
}
namespace HarmonyLib {
  public enum MethodType { Normal, Getter, Setter }
  [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
  public class HarmonyPatch : Attribute { public HarmonyPatch() {} public HarmonyPatch(System.Type t, string m, MethodType mt) {} public HarmonyPatch(System.Type t, string m, params System.Type[] a) {} }
  public class HarmonyPrefix : Attribute {}
  public class HarmonyMethod { public HarmonyMethod(System.Type t, string name, System.Type[] a = null) {} }
  public class Harmony { public System.Reflection.MethodInfo Patch(System.Reflection.MethodBase original, HarmonyMethod prefix = null, HarmonyMethod postfix = null) => null; }
  public static class AccessTools { public static System.Reflection.MethodInfo PropertySetter(System.Type t, string n) => null; public static System.Reflection.MethodInfo Method(System.Type t, string n, System.Type[] a = null) => null; }
}
