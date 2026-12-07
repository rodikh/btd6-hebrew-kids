# Translation style guide: BTD6 in Hebrew for a 6-year-old beginning reader

## Who reads this
A 6-year-old who is just starting to read Hebrew. They know the letters and nikud but read slowly. Every word they don't need is one more word to sound out.

## Rules
1. **Full nikud on every word.** Write in *ktiv menukad*, the defective spelling used with nikud in children's books (e.g. כֻּלָּם, not כּוּלָּם). Mark dagesh, the shin/sin dots and every vowel. The only bare letters are silent final letters: a final ה or א with no vowel, and the ו or י of a mater lectionis that already carries its vowel (וֹ, וּ, ִי).
   - Use kamatz katan where it's correct: כָּל, חָכְמָה, צָהֳרַיִם.
   - Use shva na and shva nach the normal way (the symbol is the same).
2. **Short and simple.** At most about 8 words per sentence, and 1–2 sentences per description. Split a long English sentence into two short Hebrew ones. Cut whatever isn't essential.
3. **Simple, concrete words.** Use words a kindergartener knows: זוֹרֵק, יוֹרֶה, מַהֵר, חָזָק, גָּדוֹל, רָחוֹק, הַרְבֵּה, כֶּסֶף, פִּיצוּץ. Avoid abstract terms such as "pierce", "attack speed", "range" or "damage type". Say what happens instead:
   - pierce → "פּוֹגֵעַ בְּיוֹתֵר בָּלוֹנִים" (hits more bloons)
   - attack speed → "יוֹרֶה מַהֵר יוֹתֵר" (shoots faster)
   - range → "רוֹאֶה רָחוֹק יוֹתֵר" (sees farther)
   - damage → "חָזָק יוֹתֵר" or "מְפוֹצֵץ שְׁתֵּי שְׁכָבוֹת" (pops two layers)
   - camo detection → "רוֹאֶה בָּלוֹנִים מֻסְוִים" (sees hidden bloons)
4. **No jokes, puns, pop-culture references or sarcasm.** Replace them with a plain description of the effect. A flavour text with no gameplay meaning can become a short, friendly sentence.
5. **Keep numbers** only when they matter and are simple: "3 חִצִּים". Write them as digits and leave out complex percentages unless needed.
6. **Names of towers and upgrades:** a short descriptive name a child understands (e.g. "Super Monkey" → "סוּפֶּר קוֹף", "Ninja Monkey" → "קוֹף נִינְגָּ'ה"). Keep them to 1–3 words. Upgrade names can describe what they do ("חִצִּים חַדִּים").
7. **Keep formatting tokens exactly as they are:** `{0}`, `{1}`, `%s`, `\n`, `<color=...>`, `</color>`, `<sprite ...>`, `<b>` and the like. Keep each one, in the same count, and place it where it makes sense in the Hebrew sentence.
8. **No English letters** unless the original is a code-like token (MOAB, BAD, ZOMG, DDT and BFB are translated, see the glossary). Avoid parentheses where you can.
9. **Gender and number:** address the player in masculine singular imperative/present ("לְחַץ", "בְּחַר"). The game addresses the player directly, so keep it consistent.
10. **Punctuation:** normal Hebrew punctuation, ending with ! or . Don't use the Hebrew maqaf; use a normal space.

## Glossary (use exactly these)
| English | Hebrew |
|---|---|
| Bloon(s) | בָּלוֹן / בָּלוֹנִים |
| Monkey | קוֹף |
| Tower | קוֹף (the player's towers are monkeys) |
| Pop / popping | לְפוֹצֵץ / פּוֹצֵץ / פִּצּוּץ |
| Upgrade | שִׁדְרוּג |
| Path | מַסְלוּל |
| Round | סִבּוּב |
| Lives | חַיִּים |
| Cash / Money | כֶּסֶף |
| Monkey Money | כֶּסֶף שֶׁל קוֹפִים |
| Hero | גִּבּוֹר |
| Map | מַפָּה |
| Track | שְׁבִיל |
| Easy / Medium / Hard | קַל / בֵּינוֹנִי / קָשֶׁה |
| Impoppable | בִּלְתִּי אֶפְשָׁרִי |
| Chimps (mode) | צִ'ימְפְּס |
| Camo | מֻסְוֶה (hidden) |
| Lead bloon | בָּלוֹן עוֹפֶרֶת |
| Regrow | בָּלוֹן שֶׁגָּדֵל שׁוּב |
| Fortified | מְחֻזָּק |
| Ceramic | בָּלוֹן קֵרָמִי |
| MOAB | סְפִינַת בָּלוֹנִים |
| BFB | סְפִינַת בָּלוֹנִים עֲנָקִית |
| ZOMG | סְפִינַת עַל |
| DDT | סְפִינָה שְׁחֹרָה מְהִירָה |
| BAD | סְפִינַת הָעֲנָק |
| Boss | בּוֹס / אוֹיֵב גָּדוֹל |
| Ability | כֹּחַ מְיֻחָד |
| Sell | לִמְכֹּר / מְכִירָה |
| Play | שַׂחֵק |
| Settings | הַגְדָּרוֹת |
| Back | חֲזֹר |
| Continue | הַמְשֵׁךְ |
| Restart | מֵהַהַתְחָלָה |
| Home | בַּיִת |
| Victory | נִצַּחְתָּ! |
| Defeat / Game Over | הִפְסַדְתָּ |
| Freeplay | מִשְׂחָק חָפְשִׁי |
| Primary / Military / Magic / Support | קוֹפִים רְגִילִים / קוֹפֵי צָבָא / קוֹפֵי קֶסֶם / קוֹפִים עוֹזְרִים |
| Fast forward | מַהֵר |
| Achievement | הֶשֵּׂג |
| Trophy | גָּבִיעַ |
| Insta Monkey | קוֹף מִיָּדִי |
| Power(s) | כֹּחוֹת |
| Knowledge (Monkey Knowledge) | יֶדַע |
| XP | נְקֻדּוֹת נִסָּיוֹן |
| Co-op | מְשַׂחֲקִים יַחַד |

## Format
A JSON object: `"<exact game key>": "<Hebrew with nikud>"`. Keys must match the source exactly. Skip any string you think shouldn't be translated (debug or dev text): leave it out rather than copying the English.
