# BTD6 Hebrew mod: research notes (source-verified, 2026-12-07)

The source that matters is **gurrenm3/BTD-Mod-Helper** (branch `master`, HEAD `1390736`, 2026-12-04, release 3.6.14).
`doombubbles/BTD-Mod-Helper` is an old fork that stopped at 3.0.0 in Aug 2022, so don't use it.
Paths below are relative to `https://github.com/gurrenm3/BTD-Mod-Helper/blob/master/`.

## 1. Unity, TMP, target framework, references

### Game version
- The current game is **v58.1**. `BloonsTD6 Mod Helper/CHANGELOG.md` has "3.6.13 (2026-12-03): Updated for BTD6 v58.1" and "3.6.11 (2026-12-01): Updated for BTD6 v58".

### Unity version, from MelonLoader logs posted in issues
- v52.2, v53.2, v54.3 and v55.1 ran on Unity **6000.0.58f2** (issues #339, #349, #350, #355, #356).
- v57.3 ran on Unity **6000.3.23f1** with MelonLoader v0.7.3 Open-Beta and `Runtime Type: net6`. Source: issue #370 (2026-10-21) and #368.
- No v58 log was found. Assume 6000.3.x.
- `messages.json` warns that MelonLoader 0.7.1 and older cannot run Unity 6000.0.58f1 or newer. **Use MelonLoader 0.7.3 or newer.**

### TextMeshPro
- `btd6.targets` references `$(Il2CppAssemblies)\Unity.TextMeshPro.dll`. Code uses `using Il2CppTMPro;` (for example `Api/UI/Fonts.cs`).
- On Unity 6, TMP ships inside `com.unity.ugui` 2.x. It is not the separate TMP 3.0.x package. The runtime assembly is still called `Unity.TextMeshPro`.
- That last point is general Unity knowledge. It is not in the Mod Helper source.
- The `Unity Assets/ProjectSettings/ProjectVersion.txt` file says 2021.3.28f1. That is only Mod Helper's own asset-bundle project, not the game's Unity version.

### Target framework and toolchain
- `BloonsTD6 Mod Helper/BloonsTD6 Mod Helper.csproj`:
  - `<TargetFramework>net6.0</TargetFramework>`
  - `LangVersion preview`
  - `PlatformTarget x64` (set in btd6.targets)
- `global.json`: SDK 10.0.0 with `rollForward latestMinor`.

### btd6.targets (`BloonsTD6 Mod Helper/btd6.targets`)
- `BloonsTD6` defaults to `C:\Program Files (x86)\Steam\steamapps\common\BloonsTD6`.
- `Il2CppAssemblies` = `$(BloonsTD6)\MelonLoader\Il2CppAssemblies`
- `ManagedFolder` = `$(BloonsTD6)\MelonLoader\net6`
- References from `MelonLoader\net6`, all with `Private=false`:
  - `MelonLoader.dll`
  - `0Harmony.dll`
  - `Il2CppInterop.Runtime.dll`
  - `Newtonsoft.Json.dll`
  - `UnityEngine.Il2CppAssetBundleManager.dll`
  - `UnityEngine.Il2CppImageConversionManager.dll`
- References from `Il2CppAssemblies`:
  - `Assembly-CSharp`
  - `Il2Cppmscorlib`
  - `Il2CppSystem`
  - `Il2CppSystem.Core`
  - `Il2CppNinjaKiwi.Common`
  - `Il2CppNinjaKiwi.Localization`
  - `Unity.TextMeshPro`
  - `UnityEngine.CoreModule`
  - `UnityEngine.UI`
  - `UnityEngine.TextRenderingModule`
  - `UnityEngine.AssetBundleModule`
  - and about 25 more
- Mod Helper itself is referenced from `$(BloonsTD6)\Mods\**\Btd6ModHelper.dll`.
- `Localization/**/*.json` is embedded automatically.
- After build, the dll is copied to `$(BloonsTD6)\Mods`.
- Mod Helper writes a btd6.targets into its "Mod Sources" folder when the game starts, with the `BloonsTD6` path already set.

Minimal csproj:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net6.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>disable</Nullable>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <BloonsTD6 Condition="'$(BloonsTD6)'==''">C:\Program Files (x86)\Steam\steamapps\common\BloonsTD6</BloonsTD6>
  </PropertyGroup>
  <!-- Easiest: Import the btd6.targets Mod Helper generates: -->
  <Import Project="..\btd6.targets" Condition="Exists('..\btd6.targets')" />
  <!-- or copy the <Reference> lists from btd6.targets verbatim -->
</Project>
```

## 2. Localization internals

### LocalizationManager
- Full name: `Il2CppNinjaKiwi.Localization.LocalizationManager`, in assembly `Il2CppNinjaKiwi.Localization.dll`.
- The game loads its text from XML files under `Assets/Data/Localization/Locs/<Language>/<Language>.xml`, plus `Frontier<Language>.xml`.
- This is visible in the btd6-game-data `resources.json`. The languages are:
  - English, Arabic, ChineseSimplified, ChineseTraditional, Danish, Dutch, Finnish, French, German, Italian, Japanese, Korean, Norwegian, Polish, Portuguese (Brazil), Russian, Spanish, Spanish (LATAM), Swedish, Thai, Turkish
  - **There is no Hebrew.**

Members used in Mod Helper:

| Member | Where it's used |
|---|---|
| `LocalizationManager.Instance` (static) | everywhere |
| `textTable` (`Il2CppSystem.Collections.Generic.Dictionary<string,string>`): the table for the active language. Settable; `ModLoadTask.cs` does `textTable = defaultTable` if it is null | `Extensions/UnityExtensions/LocalizationManagerExt.cs`, `Api/ModLoadTask.cs:119-123` |
| `defaultTable` (same type): the fallback/default table. Mod Helper writes mod text here | `Api/NamedModContent.cs:47`, `Api/ModContent.Methods.cs:638-640` |
| `string GetText(string key)`, `string GetTextEnglish(string key)` | `Patches/Resources/LocalizationManager_GetText.cs` |
| `Format(string, Il2CppSystem.Object[])` and `Format(string, Il2CppReferenceArray<Il2CppSystem.Object>)` | same patch |
| `bool ContainsKey(string)` | `NK_TextMeshProUGUIExt.cs`, `LocalizationManager_GetText.cs` |
| `ActiveLanguage` (enum `Language`), `SupportedLanguages`, `add_OnLanguageChanged(Action)` | `Api/Helpers/LocalizationHelper.cs` |
| `UpdateAllTextObjectsForLanguageAsync()`: re-applies text to all live text objects | `LocalizationHelper.cs:106,124` |

There is no `CurrentLanguage` member; the name is **`ActiveLanguage`**. The enum is `Language` (`Enum.GetValues<Language>()`).

### Harmony patch: `Patches/Resources/LocalizationManager_GetText.cs`
- `TargetMethods` covers `GetText`, `GetTextEnglish` and both `Format` overloads.
- Prefix: `bool Prefix(string key, ref string __result) => !ModTextOverride.TryGetOverride(key, out __result);`
- Postfix: `Postfix(LocalizationManager __instance, string key, ref string __result)` expands `[OtherKey]` references by calling `__instance.GetText(subKey)`.
- This is a good hook point for a Hebrew mod. An alternative is to overwrite `textTable[key]` in bulk.

### How Mod Helper injects text
- `NamedModContent.RegisterAllText()` and `LocalizationHelper.Initialize()` run in a `TitleScreen.Start` postfix (`Patches/UI/TitleScreen_Start.cs:34-35`).
- `LocalizationHelper.ImportLocalization(string json)` writes `table[key] = value` into `textTable` for each string value. It then calls `UpdateAllTextObjectsForLanguageAsync()`.
- Sources it imports from:
  - embedded resources whose names contain `Localization.<Language>` and end in `.json`
  - files in `Mods/BloonsTD6 Mod Helper/Localization/<Language>/*.json`, watched by a FileSystemWatcher
- It re-imports when `OnLanguageChanged` fires.
- Because Hebrew is not a `Language` value, a Hebrew mod has to write the strings itself. For example, write into `textTable` while the active language is English, or patch `GetText`.
- `ModContent.Localize(mod, key, text)` writes to `defaultTable[GetId(mod,key)]`.
- Export:
  - `GameModelExporter.cs:86` writes `Export(LocalizationManager.Instance.textTable, "textTable.json")`. This is the "Export Game Data" button.
  - "Export Localization" (`UI/Menus/ModsMenu.cs:133`, `LocalizationHelper.ExportCurrentLocalization`) exports only a mod's own keys.

### Text component
- Type: `Il2Cpp.NK_TextMeshProUGUI`. The namespace is `Il2Cpp`; see `Documentation/BTD_Mod_Helper.UI.BTD6.MainMenuUI.md`. There is also `Il2Cpp.NK_TextMeshProInputField`.
- Members used:
  - `string localizeKey` (field)
  - `bool AutoLocalize`
  - `SetText(string)` (TMP)
  - `font`, `fontSize`, `alignment`, `enableAutoSizing`, `fontSizeMin`/`fontSizeMax`, `overflowMode`, `lineSpacing`, `parseCtrlCharacters`
  - Source: `Api/Components/ModHelperText.cs:24-93`
- `ModHelperText.SetText` pattern: if `AutoLocalize` is true, it sets `localizeKey = text` and then calls `SetText(text.Localize())`.
- `Extensions/NkAssetExtensions/NK_TextMeshProUGUIExt.cs` comments out `LocalizeTextAsync()` as "broken in update 27.0".
- Mod Helper has no Harmony patch on NK_TextMeshProUGUI.

## 3. Fonts, and existing RTL work

### Fonts helper
- `Api/UI/Fonts.cs` (`BTD_Mod_Helper.Api.Fonts`) caches `Resources.FindObjectsOfTypeAll<TMP_FontAsset>()` by name. It is filled in a `MainMenu.Open` postfix.
- Properties:
  - `Btd6FontBody` ("Btd6FontBodySDF")
  - `Btd6FontTitle` ("Btd6FontTitleSDF")
  - `CurrencyExtras`
  - `LiberationSans`
  - `Inconsolata`, a `TMP_FontAsset` plus material plus atlas loaded with `ModContent.GetBundle<MelonMain>("unity_assets").LoadAssetSync<...>`. This is the only example of a font loaded from an asset bundle.

### Game fonts
- The game has a separate font set for each script: `Assets/UI - New/Fonts/<Script>/Btd6FontBodySDF.asset` and `Btd6FontTitleSDF.asset`, plus about 25 outline materials each (from btd6-game-data `resources.json`).
- Scripts: Latin, Arabic, ChineseSimplified, ChineseTraditional, Japanese, Korean, Russian, Thai, Turkish, MonkeyCipher.
- So the game swaps fonts by language and already supports Arabic, which is RTL. There is no Hebrew font.
- Skins refer to materials by name. Example: `"fontMaterial": "<guid>,Btd6FontTitleSDFHeroBlue"` in `Skins/Quincy/Quincy.json`.

### Other mods
- GitHub code search for `fallbackFontAssetTable`, `CreateFontAsset`, `TMP_FontAsset` + `Il2CppTMPro`/`BTD_Mod_Helper`, and Hebrew/RTL + Il2CppTMPro found nothing.
- Repo searches for "btd6 hebrew", "btd6 arabic", "btd6 translation" and "btd6 font" also found nothing.
- **No public BTD6 mod with custom fonts or RTL/Hebrew support was found.** The code search index may be incomplete.
- The only Arabic text in Mod Helper is `BloonsTD6 Mod Helper/Localization/Arabic.json`, which is machine translated. There is no RTL code in Mod Helper.

## 4. English text-table dump

**Best and newest:** `https://raw.githubusercontent.com/Btd6ModHelper/btd6-game-data/ecbe17b39eea7218afee4963bc4129abc6da0df2/textTable.json`
- Repo: Btd6ModHelper/btd6-game-data, "Information exported from BTD6 Mod Helper". Commit `ecbe17b` is "58.1" (2026-12-04).
- The repo has earlier commits for 58.0, 56.0, 55.2 and 55.1, so you can get older versions from git history.
- Saved to `/Users/rodikh/BLTD/research/english_loc/textTable.json` (1,002,060 bytes, sha256 `572e497a…6a07`).
- **13,522 entries**, plus a leading `"$type"` key that needs to be skipped.
- It includes Frontier/Legends strings (231 keys contain "Frontier").
- It has no Mod Helper keys.
- One value was changed by Mod Helper before export: `Round` → `"ROUND"`. `LocalizationManagerExt.MiscFixes` upper-cases it; the original is probably "Round".

Other dumps:
- `Antonzlo/btd6-tech-wiki` `data/textTable.en.json`: v58.0, 13,520 entries. Its `data/textTable.json` is **Russian**.
- `KyleDerZweite/btd6-atlas` `data/56.3-build-24829026/game-data/textTable.json`: v56.3.

Sample keys:

| key | value |
|---|---|
| `DartMonkey` | Dart Monkey |
| `DartMonkeys` | Dart Monkeys |
| `DartMonkey Description` | Throws a single dart at nearby Bloons… |
| `TackShooter` | Tack Shooter |
| `SuperMonkey Description` | Throws hundreds of darts at hypersonic speed… |
| `Sharp Shots` | Sharp Shots |
| `Sharp Shots Description` | Can pop 1 extra Bloon per shot. |
| `Quad Darts Description` | Shoots 4 darts per volley instead of 2. |
| `Buccaneer-Double Shot` | Double Shot |
| `DartMonkey Paragon` | Apex Plasma Master |
| `Quincy` / `Quincy Short Description` | Quincy / Archer |
| `Quincy Description` | Proud, strong and intelligent… |
| `Quincy Level 3 Description` | Rapid Shot: Triple attack speed… |
| `Rapid Shot Ability` / `Rapid Shot Ability Description` | Rapid Shot / Triple attack speed… |
| `Red` / `RedDesc` | Red / Red on the outside. And the inside. |
| `Moab` / `Bfb` / `Zomg` / `Ddt` / `Bad` | MOAB / BFB / ZOMG / DDT / BAD |
| `Red Fortified` | Fortified Red Bloon |
| `Play`, `HS Play` | Play, PLAY |
| `Monkeys`, `Heroes`, `Powers`, `Insta Monkeys`, `Settings`, `Achievements`, `Events`, `Odyssey`, `Daily_Challenges`, `CTTitleName`, `TrophyHeader`, `Monkey Knowledge` | main menu / store buttons |
| `Mode Standard`, `Mode Clicks` | Standard, CHIMPS |

### Key naming patterns

**Towers**
- `<TowerId>`: the name
- `<TowerId>s`: the plural
- `<TowerId> Description`
- Tower IDs are PascalCase, for example `DartMonkey` and `ObynGreenfoot`.

**Upgrades**
- `<upgrade name/id>` and `<upgrade id> Description`.
- Some IDs differ from the displayed name (76 of them). Examples: `Buccaneer-Grape Shot`, `Bionc Boomerang`, `<Tower> Paragon`.

**Heroes**
- `<HeroId>`
- `<HeroId> Description`
- `<HeroId> Short Description`: the title
- `<HeroId> Level N Description`, for N = 1 to 20
- `<Ability> Ability`
- `<Ability> Ability Description`
- Hero level-up "upgrades" (for example `Quincy Attack Speed`, `ObynGreenfoot-2-…`) have no name keys. The UI uses the Level descriptions instead.

**Bloons**
- `<BloonBaseId>`: Red/Blue/…/Ceramic/Moab/Bfb/Zomg/Ddt/Bad
- `<Id>Desc`, which exists only for some bloons
- `<Id> Fortified`

**Modes**
- `Mode <ModeId>`

**Format strings and markup**
- Values use `{0}` and `{1}` placeholders.
- They contain TMP rich text such as `<br>`, `<b>`, `<link=…>` and `<sup>`, and literal `\n`.
- Keep all of these intact when translating.

## 5. Upgrade name and description keys (verified)

- `Api/NamedModContent.cs:37-43`, `RegisterText(Dictionary<string,string> textTable)`:
  - `textTable[Id] = DisplayName`
  - `textTable[Id+"s"] = DisplayNamePlural`
  - `textTable[Id+" Description"] = Description`
  - `textTable[Id+" DetailedDescription"]`
- `ModUpgrade.RegisterText` (`Api/Towers/ModUpgrade.cs:150-164`) calls the base method, then adds `Id+" Title"` and `Id+" Body"` for confirmation popups.
- `ModVanillaUpgrade` (`Api/Towers/ModVanillaUpgrade.cs:33-41`) overrides vanilla text with `textTable[UpgradeId]` and `textTable[UpgradeId + " Description"]`.
- The displayed name is `GetText(upgrade.localizedNameOverride ?? upgrade.name)`; see `Api/Internal/BlocklyGenerator.cs:439`. In v58.1 every exported upgrade has `localizedNameOverride: ""`.
- Hero keys:
  - `ModHero.cs:206-207`: `Id+" Short Description"` and `Id+" Level 1 Description"`
  - `ModHeroLevel.cs`: Name is `Hero.Name+" Level "+Level`, and it adds `AbilityName+" Ability"` and `AbilityName+" Ability Description"`.
- `ModVanillaTower.cs:72-78` sets `TowerId`, `TowerId+"s"` and `TowerId+" Description"`.
