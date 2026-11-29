# Translating Fronts & Rivals

Two files per language, in `src/Content/lang/` (installed to `scripts\FrontsAndRivals\lang\`):

- `<code>.json`: every line from `en.json`, same keys, translated text
- `lines.<code>.json`: the crew text messages from `src/Content/lines.json`, same moments, translated lines (a moment may
  have a different number of lines than English)

Codes: fr, de, it, es, pt-BR, pl, ru, ko, zh-Hant, ja, es-MX, zh-Hans, tr.

## Rules

- **Keep every `{gap}` exactly**, spelled the same, in whatever place your grammar needs. Never translate gap names.
  In lines.json the tokens are `{crew}`, `{front}`, `{leader}` and so on: same rule.
- **Keep GTA's colour codes** (`~r~`, `~g~`, `~y~`, `~b~`, `~s~`, `~h~`) around the same words, in the same order. `~n~` is
  a line break and may move.
- **Names stay English**, like the game itself: business and front names, crew names (Dead Kings, Hellfire MC,
  Vinewood Elite), gang members' names, place and street names, "Los Santos" and "Fronts & Rivals". "The Office"
  (the menu and phone contact) and "the Broker" are labels: translate them.
- **Use the game's own words** for that language where GTA has them (weapons, wanted level, cash, the map, the phone).
- **Plurals**: English keys ending `.one` / `.other`. Add the forms your language needs, with the same base key:
  - Russian, Polish: `.one`, `.few`, `.many` (also give `.other`, same as `.many`)
  - French, Brazilian Portuguese: `.one` (0 and 1) and `.other`
  - Turkish, Japanese, Korean, Chinese: `.other` only (no `.one`)
  - German, Italian, Spanish, Mexican Spanish: `.one` and `.other`
- **Length**: menu row titles and list values must stay short (about as long as the English). Descriptions can be longer.
- **Tone**: street crime, casual, short, like GTA's own texts. Not formal.
- **Capitals**: English uses Title Case for menu rows and banners; use your language's normal style for headings.
- Lines may be left out: anything missing shows in English. Never leave a line empty.

The tests (`tests/`) fail if a language file has a key English doesn't, or drops or adds a gap or colour code.
