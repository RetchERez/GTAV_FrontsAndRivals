# Fronts & Rivals: handoff for version 3.5

Read this first, then `docs/V3_5_PLAN.md` (what to build) and `docs/handoff/RESEARCH_3.5.md` (the facts behind the
plan, with file:line references). `CLAUDE.md` in the repo root holds the project's hard rules; they apply to any agent.

## 1. What the project is

A free, single-player script mod for **GTA V Enhanced** (Story Mode), also meant to run on Legacy. You take real Los
Santos businesses ("fronts") from three rival crews (Dead Kings, Hellfire MC, Vinewood Elite), staff them with guards,
defend them, and run it all from "The Office", a GTA-style LemonUI menu opened with RB + D-pad Left or the O key (or a
phone contact via iFruitAddon2).

- Public repo: https://github.com/RetchERez/GTAV_FrontsAndRivals (releases there; the Nexus Mods upload is done by the
  owner by hand)
- Latest release: **v3.4.0** (2026-11-30). Next: **3.5**, fully planned in `docs/V3_5_PLAN.md`
- Version history: `CHANGELOG.md`. Player docs: `README.md` (GitHub), `README.txt` (ships in the zip)
- Author handle: Retch. Commits are made as `Retch <235805606+RetchERez@users.noreply.github.com>` only. Never put any
  personal email in a commit; check with `git log --format=%ae origin/main..HEAD` before pushing

## 2. Tech stack (do not change)

- C#, .NET Framework 4.8 (`src/FrontsAndRivals.csproj`, LangVersion 7.3), compiled against NuGet
  ScriptHookVDotNet3 3.6.0, LemonUI.SHVDN3 2.2.0, iFruitAddon2 3.1.1
- Unit tests: `tests/` (net8.0 console app that compiles the mod's pure files by path; see `tests/Tests.csproj`)
- Balance simulator: `tools/BalanceSim` (net8.0, runs the real rules for hundreds of games)
- Packaging: `tools/package.ps1` (Windows PowerShell) builds `dist/FrontsAndRivals-<version>.zip`
- Translation checker: `python tools/check_lang.py <code>`
- Outfit data builder: `tools/OutfitBuilder/build_extras.py`
- Any .NET SDK 8+ builds everything (the machine this came from used 9.0.319); .NET Framework 4.8 reference
  assemblies come from NuGet (Microsoft.NETFramework.ReferenceAssemblies)

## 3. Build, test, simulate, package

```
dotnet build src/FrontsAndRivals.csproj -c Release        # builds the DLL (and deploys to the game if GtaVDir is set)
cd tests && dotnet run                                     # must end with "ALL PASS"; exit code = failures
dotnet run --project tools/BalanceSim -c Release -- 150 30 # balance run: 150 games x 30 days per setting
python tools/check_lang.py tr                              # one language; run for all 13: fr de it es es-MX pt-BR pl ru tr ja ko zh-Hans zh-Hant
powershell -ExecutionPolicy Bypass -File tools/package.ps1 # release zip into dist/
```

Deploy to the game: copy `Directory.Build.props.user.example` to `Directory.Build.props.user` (git-ignored) and set
`GtaVDir` to the GTA V Enhanced folder (the one with `GTA5_Enhanced.exe`). Every build then copies the DLL, the lang
files and the data into `<GtaVDir>\scripts`. The INI is only copied if missing, so a tester's own settings survive;
in the tester's INI set `DevTools=true` (F10 opens the dev menu: Force Attack, Wardrobe Lineup, Font Check, money).
The shipped INI always has `DevTools=false`.

**The owner's PC currently has GTA V Enhanced uninstalled.** Before any in-game test: reinstall GTA V Enhanced (Steam
app 3240220), then Script Hook V (dev-c.com, the owner downloads it by hand; copy ScriptHookV.dll, dinput8.dll,
xinput1_4.dll and args.txt into the game folder), Script Hook V .NET Enhanced v1.1.0.6, LemonUI 2.2 (SHVDN3 build into
scripts\) and iFruitAddon2 3.1.1 (into scripts\). All mod code and tests can be worked on without the game.

## 4. Hard rules (from CLAUDE.md and the owner, all still in force)

- All code original. Never copy code, structure or names from other mods
- Rockstar's mod guidelines: no story/mission/character changes, no voice reuse, single-player only (the mod shuts
  itself off if NETWORK_IS_SESSION_STARTED), free, no Rockstar logos
- No chores: nothing mandatory, no collecting, no upkeep tasks. No endgame system
- Native look only: phone, feed, banners, blips, help text, LemonUI. No floating markers
- Crews are text only: never reuse GTA voice lines
- Stability: max 28 peds and 8 vehicles at once, every entity created through `Registry` (budget + cleanup), FR_
  relationship groups and FR plates, no Wait loops on the game thread, everything in try/catch
- No internet calls from the mod. Everything pauses during missions, cutscenes, switches (see `src/Core/PauseGate.cs`)
- Don't guess APIs: verify against the SHVDN/LemonUI/iFruitAddon2 DLLs (reflection is fine) and NativeDB. If
  something can only be confirmed in game, say so and say exactly what to test
- 29 fronts, Los Santos city only, never Blaine County
- Game clothes only (no add-on clothing packs)
- Versions are whole-number style (3.4, 3.5); follow-up fixes fold into the current version
- Commit only after the tests print ALL PASS
- Every player-facing string goes through `Lang.T` / `Lang.Plural` with a key in `src/Content/lang/en.json`, and is
  translated into all 13 other languages (fr, de, it, es, es-MX, pt-BR, pl, ru, tr, ja, ko, zh-Hans, zh-Hant). Rules:
  `docs/TRANSLATING.md`. Business, crew, people and place names stay English (Michael, Franklin, Trevor too). Keep every
  {gap} and ~colour~ code. `check_lang.py` must report 0 problems and 0 missing for every language. A unit test fails if
  a display call has an English literal in it
- Crew names inside sentences use `CrewDef.Tagged` (crew colour codes ~g~/~o~/~b~); never in blip names, banner titles,
  notification senders/subjects or saved log text
- Writing style for anything public (README, changelog, Nexus page, release notes): plain, natural sentences; never
  clipped "Like this. Like that." phrasing. **List items never end with a period**; join clauses with ";"
- Not spammy: flavour texts (gossip, taunts) are capped at two pop-ups per game day each (`NotifyQueue.DailyCap`),
  texts are spaced 30 s apart by default, and new events prefer a line in the midnight report over a new text
- Balance: any change to economy, attacks or fights is compared in `tools/BalanceSim` against the previous version on
  every difficulty and play style; the pace (fronts held by day 30, net per night, defended %, heat) stays within a few
  percent unless the owner asks otherwise
- Before a release: two independent code reviews of the whole version's diff, all findings fixed, then the owner's
  in-game test

## 5. How the owner works

- The owner tests in GTA V and reports back; nothing is "done" until it has been seen in game. Give a short, exact
  "what to test in game" checklist for every build
- Releases: the owner has given a standing OK to push to `main` and publish GitHub releases for new versions (tag
  `vX.Y.0`, zip attached, notes from `docs/release/GITHUB_RELEASE_vX.Y.0.md`). Force-moving a tag needs an explicit OK
- The Nexus page text is `docs/release/NEXUS_DESCRIPTION.bbcode`: keep the owner's layout (title, "by Retch*", the
  two-line Localized row, then only ONE "NEW IN vX.Y" section with the full changelog of that version, then the fixed
  sections). Older "New in" sections never go back in

## 6. Where things are

| Area | Files |
|---|---|
| Entry point, midnight, money, language, wiring | `src/Core/Main.cs` |
| Settings | `src/Core/Config.cs`, `src/FrontsAndRivals.ini` |
| Languages | `src/Core/Lang.cs`, `src/Content/lang/*.json` (`<code>.json` + `lines.<code>.json`) |
| Save state | `src/Data/EmpireState.cs` (DataContract JSON; new fields need a new Order number; non-null defaults via `[OnDeserializing]`), `src/Data/SaveService.cs`, `src/Data/Migrations.cs` |
| Crews, rides, guns | `src/Content/crews.json`, `src/Data/Crews.cs` |
| Outfits | `src/Content/outfits.json`, `src/Data/Outfits.cs`, `src/Spawn/Wardrobe.cs`, `tools/OutfitBuilder/build_extras.py` |
| Fronts | `src/Content/fronts.json`, `src/Data/Content.cs`, `src/Spawn/WorkerRules.cs` (kind from id prefix) |
| Rules (pure, unit-tested) | `src/World/*.cs` (Empire, Economy, Attacks, Raids, Heat, Nemesis, Turf, Difficulty), `src/Spawn/*Rules.cs` |
| Live fights | `src/Attacks/Director.cs`, `src/Attacks/LiveDefense.cs` |
| Streaming guards and crews | `src/Spawn/Streamer.cs`, `src/Spawn/Hangouts.cs`, `src/Spawn/Escorts.cs`, `src/Spawn/CrewCall.cs`, `src/Spawn/Registry.cs` |
| Office menu | `src/UI/OfficeMenu.cs` |
| Map | `src/UI/FrontBlips.cs` |
| Texts | `src/UI/Notifier.cs`, `src/Core/NotifyQueue.cs` |
| Dev tools | `src/Dev/*` (Wardrobe Lineup, Force Attack, Auto-Test, Font Check) |
| Tests | `tests/*.cs` |
| Plans and research | `docs/V3_5_PLAN.md`, `docs/handoff/RESEARCH_3.5.md` |
| Release text | `CHANGELOG.md`, `README.md`, `README.txt`, `docs/release/*` |

## 7. What to build next (3.5), in order

Follow `docs/V3_5_PLAN.md` exactly. Summary:
1. Pure rules and data first, with unit tests: per-style ride table, turncoat rules, cops-raid roll, per-crew attack
   fields, outfit selection rules (Matching/Varied, several styles, by rank, by front)
2. Outfit data: Club and Tactical styles (Tactical needs the "a hat can carry the crew colour" change in
   `Outfits.cs`), accessory fixes (beanie colour names, trucker caps, women's chains), rebuilt with build_extras.py;
   the dev Wardrobe Lineup shows every style
3. Game code: style-matched rides (crew-call cars always 4 seats), the per-crew convoy differences (drive-by last, behind
   a switch, dropped if unreliable), turncoats, cops raid, front perks (wash, repair, health, ammo), Office rows
4. All new text in 14 languages; balance simulator with per-crew counters against 3.4
5. Two independent code reviews, fix everything real
6. The owner reinstalls the game; install the build; in-game checklist from the plan
7. Fix what the test finds, then release 3.5 (CHANGELOG, READMEs, release notes, Nexus bbcode, package, tag, GitHub
   release)

Not in 3.5: outfit editor, Suits/Workwear as colour styles, body-armour plates, Vendetta ambushes, three-way takeovers.

## 8. Known open items

- Michael's and Trevor's mission-start marker icons are unknown (the free-roam gate avoids spawning near mission starts
  only for Franklin's); needs one dev session in game
- Legacy edition is untested (Nexus page says so)
- iFruitAddon2: whether renaming the contact after a language change shows straight away is unconfirmed in game
- `IncomeGoesTo` paying another character through SP0/SP1/SP2_TOTAL_CASH is unconfirmed in game
- A player on Linux/Proton reported every SHVDN DLL failing with "The specified user does not have a valid profile":
  that's a Wine prefix issue (fix: `wineboot -u` in the game's prefix), not the mod
