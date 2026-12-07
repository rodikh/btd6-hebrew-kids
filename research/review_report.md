# Nikud and grammar review: 250-entry random sample

Source: `research/review_sample.json`. Fixes went into `mod/translations/*.json`. After the fixes, `validate.py` reports **0 errors** across 2431 entries (1 old warning: the `x` in `Loot.Base.Description`).

## Changes

| key (file) | before | after | reason |
|---|---|---|---|
| Plasma Monkey Fan Club (towers_DartMo_…) | מוֹעֲדוֹן קוֹף פְּלַסְמָה | מוֹעֲדוֹן קוֹף פְּלַזְמָה | Spelling: plasma is פְּלַזְמָה with ז. The corpus already uses פְּלַזְמָה in "Plasma Blasts". |
| Gwendolin Description (heroes_2) | גְּוֶנְדוֹלִין … | גְּוֶנְדּוֹלִין … | Missing dagesh kal: ד after shva nach (גְּוֶנְ־דּוֹ). The corpus does the same thing correctly in קוֹנְדּוֹר. |
| Gwendolin (heroes_2) *(not in sample, changed so the name matches)* | גְּוֶנְדוֹלִין | גְּוֶנְדּוֹלִין | Same name, same fix. |
| BombShooter Paragon Description (towers_DartMo_…) | יֵשׁ לוֹ אֶת כָּל הַפְּצָצוֹת! … | יֵשׁ לוֹ כָּל הַפְּצָצוֹת! … | Grammar: "יֵשׁ לוֹ אֶת" is spoken slang. Standard Hebrew has no אֶת after יֵשׁ. |
| Double Gun Description (towers_Banana_…) | שְׁנֵי רוֹבֵי מַסְמְרִים בְּמָקוֹם אֶחָד. … | שְׁנֵי רוֹבֵי מַסְמְרִים בִּמְקוֹם אֶחָד. … | Wrong vocalization for the meaning. The intended word is "instead of one" (בִּמְקוֹם), not "in one place" (בְּמָקוֹם). |
| Scrap Belcher (misc_upgrades_…) | מְגַהֵק גְּרוּטָאוֹת | מְגַהֵק בַּרְזֶל | Too hard: a 6-year-old won't know גְּרוּטָאוֹת. בַּרְזֶל is concrete and familiar. |

## Counts (out of 250 sampled entries)

- Entries with nikud or spelling errors: **3** (Plasma Monkey Fan Club, Gwendolin Description, Double Gun Description)
- Entries with grammar errors: **1** (BombShooter Paragon Description)
- Entries with too-hard words: **1** (Scrap Belcher)
- Total entries changed: **5 / 250 (2%)**, plus 1 entry outside the sample changed so the name matches.

The other 245 entries are correct: nikud is complete, kamatz katan is used where needed (כָּל, חָפְשִׁי, צָרְפָתִית), dagesh hazak after ה' הידיעה is right, mappiq is right (שֶׁלָּהּ, אוֹתָהּ), gender matches the female heroes (Gwendolin, Psi, Sauda, Brickell, Patch) and feminine nouns (חֶרֶב → מַכָּה, צוֹלֶלֶת → יְכוֹלָה, מַלְכֹּדֶת → מְגַלָּה), and every placeholder and tag is kept.

## Systematic patterns in the other ~2,150 strings (found by scanning the whole corpus, not fixed)

1. **רַחְפָן (drone) has no dagesh in the פ**, so it reads "rachfan". It should be רַחְפָּן / רַחְפָּנִים / הָרַחְפָּנִים, and the construct רַחְפַּן קְרָב. There are **24 entries**: the Etienne entries in heroes_1, plus DroneAmbusNetwork(+Description) and TriggerHappyDrones(+Description) in misc_upgrades. Regex on NFD text: `רַחְפ(?![ְ-ׇֻׁׂ]*ּ)`. A simpler search is the consonants `רחפ` on text with the nikud stripped.
2. **Construct form after the definite article**: `Glue Soak Description` has הַשִּׁכְבוֹת, which should be הַשְּׁכָבוֹת. Regex: `הַשִּׁ?כְבוֹת` (NFD: `הַש[ְ-ׇ]*כְבוֹת`). In general, look for הַ + a construct form, such as הַשִּׁכְבוֹת, הָרוֹבֵי or הַחִצֵּי. Only one instance was found.
3. **"יֵשׁ לְ… אֶת"** (spoken slang): `Already Own Upgrade Body` (כְּבָר יֵשׁ לְךָ אֶת הַשִּׁדְרוּג הַזֶּה) and `Alternate Hint 7` (עוֹד יֵשׁ לְךָ אֶת כָּל הַחַיִּים?). Regex: `יֵשׁ\s+\S+\s+אֶת\s`.
4. **פְּלַסְמָה with ס**: `DartMonkey Paragon` (מֶלֶךְ הַפְּלַסְמָה). On text with the nikud stripped, the regex is `פלסמ`.
5. **Too-hard word גְּרוּטָאוֹת**, still in `Scrap Belcher Description`, `Scrap Chomper` and `Scrapyard`. Suggested replacement: בַּרְזֶל / בַּרְזֶל יָשָׁן. `Scrap Belcher Description` should now match the new name מְגַהֵק בַּרְזֶל.
6. Minor, low priority: **dagesh kal after shva nach in foreign words**, as in בּוּמֵרַנְג (final ג). It is not audible. Deliberately soft letters such as גְּרִינְפוּט (f) and נוֹרְבֶגִית (v) are correct as written.

Corpus-wide scans that came back clean: unpointed letters, ש without a shin/sin dot, וְ where it should be וּ (before בומ"פ or a shva), double shva after בכ"ל, ה' הידיעה without dagesh (only hif'il forms showed up, and they are correct), and final ך without a shva.

## Overall assessment

The quality is high. Nikud is complete and almost always correct, the language is simple and right for the age, and gender agreement is consistent. The errors are rare and clustered (one word family, רַחְפָן, makes up most of the remaining corpus-wide nikud errors). Fixing the 5 patterns above should bring the whole corpus to the same level as the sample.
