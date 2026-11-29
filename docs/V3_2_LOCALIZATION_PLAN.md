# Fronts & Rivals 3.2: languages (plan)

Status: draft for Retch's approval (2026-11-28). Prompted by a Nexus request for Turkish ("TR langue pls").

## What GTA V does

- **13 languages**, set in the game's own settings: English, French, German, Italian, Spanish, Brazilian
  Portuguese, Polish, Russian, Korean, Traditional Chinese, Japanese, Mexican Spanish, Simplified Chinese.
  Script Hook V .NET reads the current one as `Game.Language` (values 0-12 in that order).
- **No Turkish.** Rockstar has never shipped it; Turkish players play in English or use fan translations.
  So Turkish can't follow the game's setting: it needs a manual choice.
- **The game's own text** (weapon names, areas, vehicles) is stored as labels the game translates itself,
  and a script can ask for the translated version (`Game.GetLocalizedString`). Reading them is text, not
  voice, so it's within the guidelines.
- **Fonts:** GTA's fonts only carry the characters of the language the game runs in. Chinese, Japanese and
  Korean text only shows when the game itself is in that language. Turkish letters (ğ ş ı İ) are a known
  problem in some GTA fonts: a Turkish Menyoo translation reports the Pricedown and Caps fonts can't show
  them. The mod uses Chalet London (menus, texts, help, the fight line), which needs an in-game check.

## How much text

- About 650 player-facing strings in the code (Office menu ~350, attacks ~100, startup and texts ~100,
  the rest spread out) plus 62 crew lines: about 5,000 words per language.
- Many sentences are glued together from pieces ("Raid on the " + front + " called off"), which breaks in
  languages with a different word order, so each becomes one whole sentence with named gaps
  ("Raid on the {front} called off").
- Stays in English everywhere (like GTA itself): business, crew, gang member and place names.

## The plan

**Step 1: font check (one in-game test, before anything else)**
A dev button shows every place the mod draws text (text message, help box, notification, Office menu,
banner, fight line) with "ğüşıöç ĞÜŞİÖÇ", "ёжщ ЁЖЩ", "ąęłńóśźż" and "ñáéíú". Whatever can't show those
decides which languages are possible and in which font.

**Step 2: the string table**
- Every player-facing string moves to `scripts/FrontsAndRivals/lang/en.json` with a key and named gaps.
- `Language` setting in the INI and the Office: **Auto** (follow the game's language) or a fixed one.
  Turkish (and any other non-game language) is a fixed choice.
- Anything missing in a language falls back to English, never to a blank or a key name.
- Weapon and area names come from the game's own translations.
- Plurals handled per language (Polish and Russian have three forms).

**Step 3: checks so nothing slips**
- A test fails if any player-facing string is still written in the code instead of the table.
- A test checks every language file has every key and the same named gaps.
- A "pseudo-language" (accented and 30% longer, e.g. "[Ŕàîð ŏñ ţĥé {front} çàļļéð ŏƒƒ]") to spot text
  that runs out of a menu row or off the screen.

**Step 4: translations**
- Turkish first (the request). Then the game's languages in order of likely players: Russian, Spanish and
  Mexican Spanish, Brazilian Portuguese, German, French, Polish, Italian; then Japanese, Korean and both
  Chinese if the fonts allow it.
- Translations written with Claude from the English file, with the game's own terms where it has them, and
  marked "machine-assisted, corrections welcome" in the readme and on Nexus. Players can correct a language
  file and post it; the fix goes into the next update.

**Step 5: docs**
- The readme and Nexus page stay English, with a short "Languages" section saying which languages are in,
  how to pick one, and how to send corrections.

## Order of work and size

1. Font check (needs one in-game screenshot)
2. String table and the move of all ~650 strings (the bulk of the work)
3. Checks and the pseudo-language pass (needs one in-game look at the Office in the long pseudo-language)
4. Turkish, then the other languages
5. Docs, balance unchanged (no gameplay changes), release as 3.2

## Not in 3.2

- Voices (text only, as decided)
- Translating business, crew or place names
