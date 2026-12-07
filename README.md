# BTD6 in Hebrew for kids (עִבְרִית עִם נִקּוּד)

A [Bloons TD6](https://store.steampowered.com/app/960090/Bloons_TD_6/) mod that shows the game in **simple Hebrew with full nikud**, for a child who is just learning to read. Text is right-to-left and the nikud is placed correctly.

![preview](preview_sample.png)

## What's translated
| Area | Strings |
|---|---|
| All 25 monkeys: names, descriptions, every upgrade (name + description), paragons | 855 |
| All heroes: names, titles, descriptions, level 1–20 texts | 414 |
| Bloons, maps, powers, extra upgrades | 320 |
| Core UI: main menu, map/difficulty/mode select, in-game HUD and tower panel, pause and settings, victory and defeat, first tutorial | 827 |

That's 2,416 of the game's 13,522 strings. Everything else (cosmetics, store, events, Frontier, Rogue Legends, quest dialogue and so on) stays in English. The translations are simplified on purpose: jokes, flavour text and exact percentages were dropped in favour of short sentences a 6-year-old can sound out.

## Installation (Windows, Steam)

Built for **BTD6 v58.1**, **MelonLoader 0.7.3** and **BTD Mod Helper 3.6.14**.

1. **Install MelonLoader.**
   - Download `MelonLoader.Installer.exe` from the [MelonLoader releases](https://github.com/LavaGang/MelonLoader/releases/latest) and run it.
   - Choose your `BloonsTD6.exe`. It's usually in `C:\Program Files (x86)\Steam\steamapps\common\BloonsTD6`; in Steam you can find it with right-click **BTD6 → Manage → Browse local files**.
   - Pick version **0.7.3** or newer and click **Install**.
2. **Start BTD6 once and close it.** The first launch with MelonLoader takes a few minutes while it prepares the game files. This creates a `Mods` folder in the game folder.
3. **Install BTD Mod Helper.** Download `Btd6ModHelper.dll` from the [Mod Helper releases](https://github.com/gurrenm3/BTD-Mod-Helper/releases/latest) and put it in `<BloonsTD6>\Mods\`.
4. **Install this mod.**
   - Download `HebrewKids.dll` from this repo's [latest release](https://github.com/rodikh/btd6-hebrew-kids/releases/latest) and put it in `<BloonsTD6>\Mods\` as well.
   - If Windows blocks it, right-click the file, choose **Properties**, tick **Unblock**, then click **OK**.
5. **Start the game** and leave the game language on **English**. The mod replaces the English text with Hebrew.

Your `Mods` folder should now contain:
```
BloonsTD6\Mods\Btd6ModHelper.dll
BloonsTD6\Mods\HebrewKids.dll
```

**Uninstall:** delete `HebrewKids.dll` from the `Mods` folder.

### In-game settings
Open Mods, then Hebrew for Kids, then the settings button:
- **Hebrew translation:** turn the mod on or off (needs a restart).
- **Hebrew letter size:** default 1.1 (needs a restart).
- **Right-align Hebrew text:** left-aligned boxes become right-aligned while they show Hebrew.
- **Log untranslated text (debug):** writes the English strings you see on screen to `MelonLoader\Latest.log`, so you can choose what to translate next.
- **Extra text hooks (experimental):** off by default, and needs a restart. Turn it on only if some Hebrew text shows backwards. Version 0.1.0 always had these hooks on, and it crashed while the game was loading.

### Troubleshooting
- **Is the mod loaded?** Open `<BloonsTD6>\MelonLoader\Latest.log` and look for lines from `Hebrew for Kids`. They should include `patched TMP_Text.text setter`, `Hebrew font ready`, `Hebrew font attached as fallback…` and `Applied … Hebrew strings`.
- **The game crashes:** the mod logs each startup step, so the last `Hebrew for Kids` line in `Latest.log` shows how far it got. Please open an issue and attach the log.
- **Hebrew letters show as boxes or don't appear:** the font failed to build. The log will contain `Failed to build the Hebrew font`; please open an issue and attach the log.
- **Text is still in English:** make sure the game language is English and that only one copy of `HebrewKids.dll` is in `Mods`.
- **The game updated and the mod stopped working:** update MelonLoader and Mod Helper first, then check here for a new release.

## Building from source
Most people don't need this; the release DLL is enough.

1. Do steps 1–3 above, then start the game once more. Mod Helper creates `Documents\BTD6 Mod Sources\btd6.targets`.
2. Install the [.NET SDK](https://dotnet.microsoft.com/download), version 8 or newer.
3. Copy the `mod` folder to `Documents\BTD6 Mod Sources\HebrewKids`.
4. Run `dotnet build -c Release` there. The DLL is copied into `<BloonsTD6>\Mods` automatically.

CI does the same without the game: `.github/workflows/build.yml` builds against the public [btd6-ci-dependencies](https://github.com/doombubbles/btd6-ci-dependencies) reference assemblies.

## How it works
- **Font with nikud.** The game's TextMeshPro can't position nikud and has no Hebrew glyphs.
  - `tools/build_font.py` uses HarfBuzz to shape every letter-and-nikud combination found in the translations, and bakes each one into a single SDF glyph in a Private Use Area codepoint.
  - At runtime the mod builds a `TMP_FontAsset` from that atlas and adds it as a fallback to every game font.
  - Nikud placement comes from the font designer's own anchors, so it's correct whatever TMP version the game uses.
- **Right-to-left.** A Harmony prefix on the `TMP_Text.text` setter catches any string that contains Hebrew.
  - It turns on TMP's `isRightToLeftText`, which lays out right to left and wraps lines correctly.
  - It also reverses digit and Latin runs and mirrors brackets, which TMP doesn't do itself.
  - The logic is in `mod/src/HebrewText.cs`. `tools/rtl.py` is the reference implementation, and `tools/test_rtl_parity.py` checks the two agree.
- **Text.** The translations are written into `LocalizationManager.textTable`, and rewritten whenever the language changes.
- **Font.** Rubik, by Hubert & Fischer, under the SIL Open Font License (`fonts/`).

## Editing or adding translations (any OS, needs Python 3.10+ and `uv`)
```
cd tools && uv venv .venv && uv pip install --python .venv/bin/python numpy scipy fonttools uharfbuzz freetype-py pillow
# edit/add mod/translations/*.json   (key -> Hebrew with nikud; see STYLE_GUIDE.md)
./build_resources.sh                  # validate + bake font atlas + render-ready strings into mod/Resources
.venv/bin/python preview.py --data ../mod/Resources --font "../fonts/Rubik[wght].ttf" --sample 30 --out preview.png
```
Then rebuild the mod.

`validate.py` checks keys, the `{0}` and tag tokens, and that nikud is present. On first run it downloads the game's English text table (v58.1) from the Mod Helper game-data export.

To translate more of the game:
1. Turn on *Log untranslated text*.
2. Play for a while.
3. Look up the keys for the logged strings in the English table.

## Status
v0.1.2 loads in the game on Windows with MelonLoader 0.7.3: the font builds and all translations apply. The on-screen layout hasn't been reviewed yet. v0.1.0 crashed while the game was loading because it hooked two `SetText` overloads that share one native function; since 0.1.1 the extra text hooks are off by default and each startup step is logged. Already tested offline:
- the font atlas and nikud rendering, using a simulated TMP layout
- the RTL logic in both implementations
- the translations, with the validator plus a proofreading sample: 5 errors in 250 strings, all fixed

Please report any problems with the log attached.
