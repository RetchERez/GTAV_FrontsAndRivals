# How Fronts & Rivals works (code guide for the next developer)

Read with `HANDOFF_3.5.md` (rules, setup) and `RESEARCH_3.5.md` (facts for the 3.5 plan). File:line references are
for the repo state at v3.4.0 plus the 3.5 plan commits (main @ 9a9643f).

## 1. Start-up and the main loop (src/Core/Main.cs)

- `Main : GTA.Script` is the only script. Its constructor: `Log.Init`, `Config.Load(scripts\FrontsAndRivals.ini)`,
  language (`UseLanguage`), content (`ContentDb` from `scripts\FrontsAndRivals\*.json`), save folder
  `Documents\Fronts & Rivals` (copied once from the old location), all systems, then scheduler jobs
- Checks at start: LemonUI present and >= 2.2 (otherwise one feed message and the mod stays off), installed twice
  warning, save lock
- `OnTick`: `PauseGate.Check()` gives a `PauseReason`; on a change it logs it and, for reasons that clear the world
  (missions, switches, minigames, side jobs, etc.; `PauseGate.ClearsWorld`), calls `ClearWorld` which deletes every
  mod entity through the Registry and calls `Forget()` on every spawner. `Online` shuts the mod down for good
- `_scheduler.Update(now, open)`: every system is a job with a period; jobs without `runWhilePaused` only run while the
  gate is open (true free roam). A job that throws 3 times in 60 s is off for 3 minutes, the third time
  for the session (one feed line)
- Jobs (Main.cs ~305-330): Notifier, Office, Phone, Banners (every tick, also paused); Prompts, HoldBar, Shot;
  Waypoint 1 s; Clock 2 s (midnight, recruits); Streamer 0.5 s; AutoPosts 1 s; Workers 1 s; Escorts 0.5 s;
  CrewCall 0.25 s; Hangouts 1 s; Blips 2 s; World 60 s; Director 2 s; Saver periodic
- Midnight (Main.cs ~800-905): counted from the game calendar (`GameCalendar.MidnightsSince`, max 3 skipped days):
  heat and anger band texts, crew rebuilds, turf moves (`Turf`), Broker rescue, `Economy.Midnight` payout (good/bad
  night swing), tip-off line, promotions, quits, then ONE midnight report text. Cash goes through `PayCharacters`
  (INI IncomeGoesTo; other characters via SP0/SP1/SP2_TOTAL_CASH stats)

## 2. Pure rules vs game code

- Pure (no GTA calls, compiled into tests and the balance sim by path): `src/World/*.cs`, `src/Data/*.cs` except
  game-facing bits, `src/Spawn/*Rules.cs`, `src/Core/{Lang,Config,Scheduler,NotifyQueue,FreeRoamRules,Rng,...}.cs`.
  `tests/Tests.csproj` and `tools/BalanceSim/BalanceSim.csproj` list them; a file listed there must not reference GTA
- Game code: `src/Spawn/{Streamer,Hangouts,Escorts,CrewCall,Workers,Wardrobe,...}.cs`, `src/Attacks/*`, `src/UI/*`,
  `src/Dev/*`, `src/Core/Main.cs`, `PauseGate.cs`
- New feature pattern: put the decision in a pure static method (unit-tested), call it from the game code

## 3. Save (src/Data/EmpireState.cs, SaveService.cs, Migrations.cs)

- `DataContractJsonSerializer`, file `Documents\Fronts & Rivals\empire.json` (+ backups, `empire.before-<ver>.json`)
- Every field is `[DataMember(Name=..., Order=N)]`; new fields take the next free Order (EmpireState top level: 48 is the
  last used; GuardState: 22). Old saves read new fields as default(T): the serializer skips field initialisers, so
  non-zero defaults need an `[OnDeserializing]` method (EmpireState.Defaults34 is the example)
- Store ids/keys, never translated text (so the language can change). Saved enum-like values stay English ids
- `SchemaVersion` + `Migrations.Upgrade` for real format changes

## 4. Languages (src/Core/Lang.cs, src/Content/lang/)

- `Lang.T(key, "gap", value, ...)`, `Lang.Plural(key, n, ...)` (forms .one/.few/.many/.other per language),
  `Lang.Lower` (culture-aware), `Lang.BannerTitle` (Turkish letters the title font lacks)
- Fallback: current language -> English (also embedded in the DLL) -> key
- Crew text messages: `src/Content/lines.json` (English) with `lang/lines.<code>.json` laid over it
- `Lang.Codes` = en fr de it es pt-BR pl ru ko zh-Hant ja es-MX zh-Hans tr; "auto" follows the game; "qps" is a test
  pseudo-language (accented, 30% longer)
- Tests (tests/CoreTests.cs): every key used in code exists in English; no English literals in display calls;
  translations have the same gaps and colour codes. `tools/check_lang.py <code>` does the same per language
- Korean, Japanese and Chinese only render when the game itself runs in that language (GTA loads those fonts then)

## 5. The Office menu (src/UI/OfficeMenu.cs, MenuStyle.cs) — how menus are done

Library: **LemonUI.SHVDN3 2.2** (`LemonUI.Menus.NativeMenu`, `NativeItem`, `NativeListItem<T>`, `NativeCheckboxItem`,
`NativeStatsPanel`, `ObjectPool`, `InstructionalButton`, `BadgeSet`).

Layout (OfficeMenu.cs:1-16): one GTA-style column top-left, three levels, ONE level on screen at a time:
```
Office (sections)  ->  list for that section  ->  detail page for the selected row
 Next Step              Fronts / Guards / Hire       a front, a guard, a recruit, a crew,
 Fronts, Guards,        Rivals / Messages /          a confirm page, How It Works
 Hire, Rivals,          Overview / Settings
 Messages, Overview,
 Settings
```
- Three `NativeMenu` panels `_sections`, `_list`, `_detail` (OfficeMenu.cs:93-96), all in one `ObjectPool`, created by
  `Panel()` (:117): width 540, 12 rows max, `MenuStyle.Banner` (the game's own `commonmenu/interaction_bgd` banner
  texture, Chalet title font, left alignment, safe-zone aware, mouse off, no camera spin)
- `Focus(panel)` (:188) shows only that panel (`Visible`, `AcceptsInput`) and sets the bottom-right instructional
  buttons (Select / Back or Close / Change)
- Back: each panel's `Closing` event is cancelled and turned into "up one level" (`OnBack`, :180); Back at the top closes
- Rows: `Row(title, description, badge)` (:323) and `Info(...)` (:343) make `NativeItem`s; `Opens(item)` (:329) adds
  GTA's own right arrow (`BadgeSet("commonmenu","arrowright")`). `AddListRow(item, key, opensDetail)` (:486) adds a
  row to the middle panel and remembers its key in `_listKeys`; `BuildDetail` (:784) switches on the key type
  (FrontDef, GuardState, CrewState, special strings) to build the right page
- Settings rows (ListSettings, :658): `NativeListItem<string>` for choices (left/right to change; `ItemChanged`),
  `NativeCheckboxItem` for on/off (`CheckboxChanged`). Saved values stay English ids; only the labels are translated
- Every handler runs inside `Safe("where", () => ...)` (:235) so one bad row never breaks the menu
- `Changed(empireChanged)` (:229) saves (and refreshes the world if the empire changed) and sets `_rebuild`; the menu is
  redrawn on the next frame in `Process()` (:205) with selections restored, never inside an item's own event
- Titles: `SetTitles(menu, title, subtitle)` (:392); `MenuStyle.FitTitle` measures and shrinks the banner text so it
  always fits
- Text colours inside rows use GTA's codes (`~y~`, `~g~`, `~o~`, `~b~`, `~r~`, `~s~` reset); crew names inside sentences
  use `CrewDef.Tagged`
- Bars instead of numbers where it reads better: `NativeStatsPanel` (FrontBars, :801)
- Opening: hotkey O / controller RB + D-pad Left (Main.cs prompt tick), the phone contact (iFruitAddon2,
  `src/UI/PhoneContact.cs`, loaded through `PhoneHost` so a missing iFruitAddon2.dll only loses the contact), or a map
  waypoint on a front (`OpenOn`)
- Main wires extra hooks into the Office as delegates: `LanguageNow`, `LanguageSet`, `CallCrew`, `CrewBusy`
- To add a setting: add the state field (EmpireState, next Order), the INI default (Config.cs + FrontsAndRivals.ini with a
  comment), a row in ListSettings with `Safe` + `Changed`, lang keys `office.settings.<name>.title/.desc` in all 14
  languages, and a test if it has rules
- To add a page: a new key type or special string in `_listKeys`, a branch in `BuildDetail`, a `Detail...` method

Other menus: the dev menu (`src/Dev/DevTools.cs`, F10 when DevTools=true) uses the same MenuStyle with
`NativeCheckboxItem`/actions; it is English-only by design (dev).

## 6. Texts and messages (src/UI/Notifier.cs, src/Core/NotifyQueue.cs)

- `Notifier.Send(kind, sender, subject, message)`: remembered on the Office Messages page (last 25, saved), then queued
- `NoteKind` priorities: 0 must arrive (attack warnings/results, front changes, Broker), 1 story (deaths, nemesis,
  taunts, midnight, staff), 2 gossip (street word). Settings level All / Important / Minimal; Taunts and StreetWord
  switches; MinSecondsBetween (default 30) spacing; stale gossip dropped after 5 min; max 12 queued
- Daily cap: StreetWord and Taunt pop up at most 2 per game day each (`NotifyQueue.DailyCap`, counted in
  `Notifier.Update` when a note actually shows)
- Feed posts use the game's text-message style (`END_TEXT_COMMAND_THEFEED_POST_MESSAGETEXT`), long texts split in
  99-character pieces never inside a colour code; guard deaths can show the guard's mugshot (`PostWithMugshot`)
- Direct `GTA.UI.Notification.Show` is only for replies to the player's own action (Office confirmations)
- Subtitles (`GTA.UI.Screen.ShowSubtitle`) for in-the-moment warnings; help text for tips (`src/UI/Tips.cs`, each shown
  once); centre banners (`src/UI/Banners.cs`, LemonUI BigMessage) for big moments only

## 7. Entities: Registry, streaming, spawners

- `Registry` (src/Spawn/Registry.cs): MaxPeds 28, MaxVehicles 8; `Track(ped)` (FR_ relationship group set first),
  `Track(vehicle, plate)` (FR plate, persistent), `Despawn`, `Release(vehicle)` (hand a car back to the game),
  `DeleteAll`, `SweepOrphans` (FR plates / groups left from a crash, skipping the player's car)
- Models are requested and checked on later ticks (no Wait); give up after a timeout (`StreamRules.ModelTimeoutMs`)
- `Streamer` (src/Spawn/Streamer.cs): guards at your fronts and crew soldiers at rival fronts appear inside 250 m and go
  past 300 m; posts from `fronts.json`; rival soldier count = `Raids.Soldiers` (thin when `WeakUntilDay >= Day`); the
  watch state machine (Calm -> Watching -> Warning -> Hostile, `WatchRules`), backup car after a car kill, boss
  reinforcements (`MaybeReinforce`), front cleared -> claim
- `Hangouts` (src/Spawn/Hangouts.cs): crews hanging out, walking, cruising on their turf; your own crew near your fronts;
  street fights; street crime; cops
- `Escorts` (bodyguards, per character), `CrewCall` (Call in the Crew), `Workers` (front staff)
- `Wardrobe` (src/Spawn/Wardrobe.cs) dresses freemode peds from `outfits.json` via `OutfitRules.Choose`
  (src/Data/Outfits.cs); `SelfCheck` validates every piece against the player's game at start and prunes what's missing

## 8. Attacks and fights

- `Director` (src/Attacks/Director.cs) plans attacks (`Attacks.Plan`, src/World/Attacks.cs) on a 2 s tick; warning ->
  window -> live; if you're near, `LiveDefense` runs a real fight (convoy of crew cars, push to the door, morale, police
  after 90 s, timer bar); if not, `Attacks.Resolve` decides it with `Rules.WinChance` (D²/(D²+A²)); outcome texts,
  banners, nemesis events, history counts
- Raids (`src/World/Raids.cs`): send reserve guards at a rival front, resolved off-screen
- Nemesis (`src/World/Nemesis.cs`): crew bosses and lieutenants with names, logs, grudge 0-100 (Calm/Angry/Furious/
  Vendetta), rebuilds
- Heat (`src/World/Heat.cs`): street heat from takes, cools nightly

## 9. Map (src/UI/FrontBlips.cs)

- One blip per front with the game's own icon for the business kind (`WorkerRules.MapIcon`), crew colour, flashing on
  threat/attack, red radius ring when attacked, GPS route; legend grouped with `BlipCategoryType.OwnedProperty`
  (yours) / `Property` (rest); turf shading = translucent radius blips hidden from the legend; the game's own
  duplicate icon at a front is hidden while the mod runs

## 10. Balance simulator (tools/BalanceSim)

- Plays N games x D days per difficulty and play style (Casual, Normal, Aggressive, Steamroller, Street Hunter) on
  the real rules; prints fronts held by day, milestones, net per night, cash, attacks/defended %, raids, heat, guards
  dead, spread and tails
- Modes: default, `normal` (Normal difficulty only), `city`, `story`, `trace`
- Env switches added in 3.4 to isolate rules: FR_NO34NIGHT, FR_NO34TIP, FR_NO34SWING
- Compare before/after on every change to economy or fights (3.4 baseline Normal/Normal: 13.2 fronts at day 30,
  $17,616 net/night, 70% defended, heat 41)

## 11. Packaging and release (tools/package.ps1, docs/release/)

- package.ps1 builds Release with no deploy, stages `scripts\FrontsAndRivals.dll`, the INI, `scripts\FrontsAndRivals\`
  (json data + lang), README.txt with the full version history appended from CHANGELOG.md, and zips to
  `dist/FrontsAndRivals-<Version>.zip` (forward-slash entries). Version comes from the csproj `<Version>`; keep
  `Main.ModVersion` the same
- Release steps used for 3.2-3.4: bump csproj Version + ModVersion, date the CHANGELOG entry, README.md/README.txt
  "What's in X.Y", `docs/release/GITHUB_RELEASE_vX.Y.0.md`, Nexus bbcode (owner's layout), package, check the zip
  (only our files, DevTools=false, 27 lang files), commit, push, tag, `gh release create vX.Y.0 dist/...zip --notes-file ...`

## 12. Gotchas learned the hard way

- Bash heredocs mangle backslashes in C# regex/strings: edit C# with a real editor or Python files, not heredoc sed
- The test runner prints PASS/FAIL lines and "ALL PASS"; an exception in a test aborts silently except for the trace:
  read the tail
- DataContract JSON ignores field initialisers (see section 3)
- Hellfire MC rides are all 2-seat bikes: never assume 4 seats; clamp with `PassengerCapacity + 1`
- `SoldierPower` is shared by attacks, raids, the Office estimate and live aim/armour: add new crew fields instead of
  changing it
- Notifications from the game thread only; never inside LemonUI item events rebuild the menu (use `Changed` + rebuild)
- Colour codes show as raw text in blip names and banner (shard) titles
- The free-roam gate pauses on NoControl too, so scripted game moments (e.g. GTA's own car wash) pause the mod
- Two independent code reviews found real bugs both times in 3.4; budget for them
