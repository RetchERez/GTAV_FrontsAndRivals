# Fronts & Rivals 4.0

A free single-player script mod for Grand Theft Auto V Enhanced (Story Mode). Not affiliated with or endorsed by Rockstar Games.

Take real Los Santos businesses from rival crews as fronts, post guards with names, faces, skills and ranks, and hold them against three rival crews who already own most of the city and fight each other for the rest. Attacks play out on their own while you're away and turn into real fights when you're close. Michael, Franklin and Trevor share one empire, and it runs alongside the whole story.

## Requirements

Install these yourself first. The mod never bundles them.

| What | Why | Where to get it |
|---|---|---|
| **GTA V Enhanced**, Story Mode | The game | Steam, Epic or the Rockstar Games Launcher |
| **BattlEye off** | Script mods can't load with it on | Rockstar Games Launcher > Settings > GTA V Enhanced, or add `-nobattleye` to the launch options |
| **Script Hook V** | Loads script mods into the game | http://www.dev-c.com/gtav/scripthookv/ |
| **Script Hook V .NET Enhanced** | Runs .NET script mods like this one | https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced/releases |
| **LemonUI** (the SHVDN3 build, 2.2 or later) | The game-style menus | https://github.com/LemonUIbyLemon/LemonUI/releases |
| **iFruitAddon2** (3.x) | The Office contact on your phone (optional: without it, press RB + D-pad Left or O to open the Office) | https://github.com/Bob74/iFruitAddon2/releases |
| **.NET Framework 4.8** | Needed by Script Hook V .NET (already on most Windows 10 and 11 PCs) | https://dotnet.microsoft.com/download/dotnet-framework/net48 |
| **Visual C++ Redistributable** (x64, latest) | Needed by Script Hook V .NET (already on most PCs) | https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist |

Tested with Script Hook V v3889.0, Script Hook V .NET Enhanced 1.1.0.6, LemonUI 2.2 and iFruitAddon2 3.1.1. After a GTA V update, wait for Script Hook V to update before playing or reporting bugs.

Playing on the older Legacy edition? It should work but hasn't been tested there yet. Use the Script Hook V .NET nightly build instead (3.6.0-nightly.89 or later): https://github.com/scripthookvdotnet/scripthookvdotnet-nightly/releases

## Install

As with any mod, back up your saves first: copy your GTA V save folder (`Documents/Rockstar Games/GTAV Enhanced/Profiles`) somewhere safe before installing. Fronts & Rivals never touches GTA's own saves, but a backup costs nothing.

1. Install everything in Requirements
2. Copy the contents of this zip's `scripts` folder into `<GTA V>\scripts\`: `FrontsAndRivals.dll`, `FrontsAndRivals.ini` and the `FrontsAndRivals` folder
3. Start Story Mode; after Franklin's first mission, a help box points you at a car wash the Dead Kings hold

Your empire is saved in `Documents\Fronts & Rivals`, outside the game folder, so reinstalling the mod or a mod manager can never wipe it.

## Getting started

- **Open the Office:** press RB + D-pad Left on a controller or O on keyboard, or call The Office on your phone
- **Take your first front:** go to the Hands On Car Wash in Strawberry, take out the three Dead Kings watching it (pistols and bats) and it's yours on the spot; then hire recruits in the Office and post them there
- **Follow the Next Step line** at the top of the Office: it always says what to do next
- **Hire and post guards** from the Office, then arm them and give them body armour
- **Get paid at midnight:** every front pays out at in-game midnight, after wages
- **Defend:** when a front is hit, a timer shows how long your guards can hold; race there and fight beside them, or leave it to them
- **Take rival fronts:** take out every soldier at a crew's front and it's yours on the spot; or send a crew from the Office

## What's in 4.0

### New in 4.0

- Two new crew styles (Club and Tactical), uniforms of your own in all 19 colours, multi-style picking, Matching vs Varied outfits, Dress by Rank and Dress for the Front under Office > Settings > Crew Styles, with instant live re-dressing
- Crew rides follow your styles for both hangouts and Call in the Crew (with 4-seat vehicles guaranteed for backup)
- Rival Colours under Office > Settings: pick a colour for each rival crew, and their clothes, cars, map icons, turf and names change on the spot; the Dead Kings are red by default now, so they're no longer mistaken for Franklin's Families
- Per-crew fighting styles: Dead Kings bring larger, lighter squads with passenger drive-bys on approach; Hellfire MC hit fast and tight; Vinewood Elite bring smaller, heavier-armed, better-armoured squads and delay police response
- Turncoats: routed attackers from a won live defense can turn up on tomorrow's Hire page at a discount; police raids can leave a rival front short-handed until the next midnight
- Front perks: free wash at Hands On, repair and wash at Atomic Service Center, health at shops and diners, and firearm ammo at depots and factories when you aren't wanted (a front with a perk shows it on its Office page)
- Cleaner Office Settings (Gameplay submenu), sorted Guards list, updated How It Works guides, and bug fixes

### New in 3.4

- Call in the Crew: once a day, up to three of your guards drive to you and fight at your side for a few minutes (Office > Guards)
- Bosses send threats when you take their fronts, and now and then call in more of their crew during a fight
- Tip-offs in the midnight report, good and bad nights at your fronts, and quieter takeovers between midnight and 5 am
- Michael, Franklin and Trevor each play a little differently, and `IncomeGoesTo` in the INI decides who gets the midnight cash
- A tidier map legend, crew names in their crew's colour, a History list in the Office Overview, and fewer pop-ups

### New in 3.3

- Bodyguards stay with the character who called them: Franklin's only show up when you play as Franklin, and Michael's and Trevor's are their own
- The Office shows who each bodyguard is with; set `BodyguardsStayWithCharacter=false` in the INI if you'd rather they follow whoever you're playing

### New in 3.2

- Fronts & Rivals in your language: GTA's 13 languages plus Turkish (see Languages below)
- It follows the game's own language unless you pick another one

### New in 3.0

- Only in free roam: everything pauses and clears away during story missions, Strangers and Freaks, heists, side jobs, minigames, friend activities and Director Mode, and nothing starts next to a mission's start
- Crew uniforms: every Dead King in the same dark green hoodie, every Hellfire MC biker in the same orange vest, every Vinewood Elite member in the same black suit with blue trousers
- Faces make them people: dozens of haircuts, beards, eyebrows and ages from their twenties to their forties, with each crew's own hats, shades and attack masks
- The turf map: every front's block shaded in its owner's colour on GTA's own map, so you can see who holds what at a glance
- Bosses in person: each crew's boss stands guard at its biggest front, named on the map in a fight, and taking him out sends the crew into hiding while a new boss takes over
- Raids that stay worth sending: a bigger party as your empire grows, and honest advice when a front is best taken yourself
- Fights feel alive: badly hurt attackers make a run for it, an outnumbered crew breaks and runs, and anyone who runs gets away in their own car, any car nearby, or on foot
- Street crews aren't trigger-happy: they look at you and tell you to move along, and only fight if you shoot near them, aim at one or hurt one
- One midnight report instead of a text for each thing, and texts that are never cut off


### Fronts

- 29 real businesses across Los Santos: bars, clubs, liquor stores, motels, diners, markets, factories and garages
- Every front starts in a crew's hands and nothing is for sale: you take them by force, in person or with a raid
- Bigger fronts pay more and fight harder: 3 kids with pistols and bats at the car wash, 3 soldiers at other small fronts, 5 at mid-size fronts and 8 at the biggest, with better guns and armour as they grow
- Taking a front plays out like finishing a job in Story Mode: the gold shard, the chime and a shot of the building
- Every front pays out at midnight, about what Story Mode properties pay, and more the longer you hold it and the more you own
- Guard posts and upgrades by size: small fronts take 2 guards, mid-size 3 and the biggest 4, with Cameras, Floodlights, Reinforced Doors and an Armory
- Staff at the front you're near: a cashier on the phone, a janitor sweeping, a chef on a smoke break

### Your Crew

- Guards with skills like the player's (Shooting, Strength, Stamina and Stealth) that grow on the job, with ranks, traits and a memorial for the fallen
- A weapon ladder: every guard starts with a knife and is armed one gun at a time at Ammu-Nation's prices, and better guns unlock with rank
- Body armour that stays on: guards heal and re-vest after every fight
- Bodyguards you earn: your first at 8 fronts and a second at 14, Soldiers or better only, who follow you and fight at your side
- Raids: send four reserve guards (up to six as your empire grows) to take a rival front without you, with the odds shown first
- Your colours: your guards wear your crew colour across any mix of styles you pick (Street, Smart, Biker, Club or Tactical), matching or varied, with optional Dress by Rank and Dress for the Front rules

### Rival Crews

- Three original crews on their own turf: the Dead Kings in South LS, Hellfire MC on the east side and the Vinewood Elite out west, each with a boss and three lieutenants
- Every crew member wears their crew colour on a major piece of clothing, so you always know who you're fighting
- Crews remember who hurts them: kill their people on the street, yourself or through your guards, and that crew gets angrier, from Calm to Vendetta (shown on its Rivals page)
- A nemesis loop: leaders who escape come back with scars and text you about it, and dead lieutenants are replaced by promoted survivors
- A city that moves without you: once you've taken your first front, the crews feud and take each other's fronts at night

### Soldiers on Alert

- Walk up on foot and rival soldiers watch you, then raise their guns and warn you off, and they open fire if you stay, walk right up, aim at one or shoot
- Back off and they go back to work
- Tempers vary: small fronts warn longest, hot streets and angry crews barely warn, and Hellfire MC have the shortest fuse
- Sneak up if you'd rather: they only notice what they can see, crouching and darkness let you get much closer, and silenced shots are only heard up close
- Street crews hanging out on their turf tell you to move along if you get in their face, and only fight if you start it

### Street Life

- Crews on their streets, like Saints Row: they hang out, walk the block or cruise their turf in their colours, and your own crew does the same around your fronts
- A rougher city: now and then crew members mug people, carjack drivers, get chased by the police or bundle someone into a car, and rival crews shoot it out on turf borders
- A big, mixed cast of ordinary Los Santos street people, women and men, with nicknames for only some of them

### Fights

- Attacks with no warning: one alert, a timer showing how long your guards can hold (about 5 minutes, more with Cameras), a GPS route if you want to fight beside your guards
- Live defenses within 300 m: crews arrive in convoys in their own vehicles (Hellfire MC on motorcycles), with their own guns and the odd explosive
- Everyone in a fight, yours and theirs, has twice an ordinary person's health, so fights last
- Running soldiers over counts, but the whole front opens fire on your car and calls for backup
- Street heat, shown in the Office: every front you take raises it and every night cools it, and the hotter it is, the sooner the crews hit back, so lying low for a night or two pays off
- A text tells you when the streets heat up or cool down, and when a crew gets furious or calms down

### Made For Story Mode

- Progression money can't skip: guns unlock with rank, bigger fronts need a bigger empire (3 and 8 fronts held) and new fronts get two quiet days
- Difficulty from Relaxed to Brutal, Reset All Fronts to take the city again with the crew you built, and Start a New Empire for a new story game
- Settings > How It Works explains every system in the game, and first-time tips show in GTA's help box
- The game's own sounds, a message queue that never spams and full controller support
- Nothing to collect and no upkeep chores: good guards win without you

## Controls

| Action | Controller | Keyboard |
|---|---|---|
| Open or close the Office | RB + D-pad Left (hold D-pad Left first and you won't duck into cover) | O (change it with `OfficeHotkey`) |
| Move in the Office | D-pad | Arrow keys |
| Select or open | A | Enter |
| Back | B | Backspace |
| Change a post or a setting | D-pad left/right | Left/Right |

## Playing alongside the story

Fronts & Rivals is built to run for your whole Story Mode playthrough. Everything pauses during missions, cutscenes, random events and character switches, and attacks only count free-roam time, so a long mission never costs you a front.

Money is at Story Mode scale, and money can't buy you fronts: every one is taken by force. Early Franklin can take the car wash with a pistol; bigger fronts need guards, guns and a bigger empire. A steady player holds about 8 fronts after 10-12 hours, 15 after about 25 and 22 after about 40, roughly the length of the story; even someone fighting non-stop can't take the city in an evening.

## Settings

The everyday ones are in the game under **The Office > Settings**: notifications, sound effects, GPS routes to attacks, map blips, turf map, crew colour, Rival Colours, Crew Styles, and Gameplay (difficulty, attack frequency, rival turf moves, live defenses, permanent death and front perks).

Everything else is in `scripts\FrontsAndRivals.ini`, with each line explained in the file:

- General: `Language`, `OfficeHotkey`, `OfficeButton`, `PurchaseShot` (the establishing shot when you take a front), `Tips`, `FrontPerks`
- Attacks: `Difficulty`, `Frequency`, `CooldownMinutes`, `HoldMinutes`, `LiveDefense`, `PoliceRespond`, `EmpirePressure`, `DriveBy`
- Turf: `Frequency` for how often crews move at night
- Notifications: `Level`, `MinSecondsBetween`, `Taunts`, `StreetWord`, `MidnightReport`
- Economy: `IncomeMultiplier`, `WageMultiplier`, `IncomeGoesTo` (playing, split, michael, franklin or trevor)
- Guards: `PermanentDeath`, `ProtectedMode` (fronts can't be lost), `Raids`, `Bodyguards`, `BodyguardsStayWithCharacter` (each bodyguard stays with Michael, Franklin or Trevor, whoever called them)
- Map: `ShowRivalFronts`, `FrontStaff`

## Languages

English, French, German, Italian, Spanish, Mexican Spanish, Brazilian Portuguese, Polish, Russian, Turkish, Japanese, Korean, Simplified Chinese and Traditional Chinese.

- By default the mod uses the same language as the game; change it under **The Office > Settings > Language**, or with `Language=` in `FrontsAndRivals.ini` (for example `Language=tr`)
- Turkish isn't one of GTA's own languages, so pick it there; the big centre-screen banners show Turkish titles without Ş, Ğ and İ, because the game's title font doesn't have them
- Japanese, Korean and Chinese only show when the game itself is set to that language, since only then does GTA load those letters
- Business, crew, people and place names stay in English, like in the game itself
- Translations are machine-assisted; if a line reads wrong, tell me on Nexus or GitHub; see `docs/TRANSLATING.md` to fix or add a language
- Anything not translated yet shows in English, never blank

## Compatibility

- Single-player only; the mod switches itself off if a GTA Online session starts
- It never changes story missions, characters or GTA V's own save files
- It removes its people during missions, so missions never see them
- At most 28 people and 8 vehicles at once, all cleaned up when you leave, reload scripts or start a mission
- Job and money mods should be fine; they just give you more cash (lower `IncomeMultiplier` to compensate)
- Don't run it alongside other gang or turf-war overhauls; both would compete for the same people and gangs

## With Jobs & Gigs

Made to run side by side with [Jobs & Gigs](https://github.com/RetchERez/GTAV_JobsAndGigs), a single-player jobs mod by the same author, and tested with both installed:

- Each has its own phone contact, menu, keys and save folder, and their menus never open on top of each other
- While you're on a job, front crews leave you alone unless you attack them; attacking one fails the job
- Jobs & Gigs names places in the colour of the crew that owns them, just like Fronts & Rivals does
- Your bodyguards and called-in crew can ride along on jobs
- Neither mod needs the other; without Jobs & Gigs, Fronts & Rivals plays exactly as before

## Uninstall

Delete `FrontsAndRivals.dll`, `FrontsAndRivals.ini` and the `scripts\FrontsAndRivals` folder. Your empire stays in `Documents\Fronts & Rivals` in case you come back; delete that too for a clean slate. Cash the mod paid out stays with your characters.

## Known issues

- The Office contact sits at the end of the phone's contact list; that's where iFruitAddon2 puts mod contacts so story contacts are never overwritten
- A few fronts have fewer than four guard posts where the street layout leaves no safe spot

## How this was made

Fronts & Rivals was designed, directed and playtested by Retch, and its code, data and documentation were written with Claude, an AI assistant from Anthropic. The crew clothing numbers come from the community datasets credited below.

## Credits

- Clothing names and IDs: [root-cause/v-clothingnames](https://github.com/root-cause/v-clothingnames) and [root-cause/v-besttorso](https://github.com/root-cause/v-besttorso)
- Ped and vehicle data: [DurtyFree/gta-v-data-dumps](https://github.com/DurtyFree/gta-v-data-dumps)
- Menus: [LemonUI](https://github.com/LemonUIbyLemon/LemonUI); phone contact: [iFruitAddon2](https://github.com/Bob74/iFruitAddon2); scripting: Script Hook V and Script Hook V .NET Enhanced

## For developers

- `cd src; dotnet build -c Release` builds the DLL and, if `Directory.Build.props.user` sets `GtaVDir`, deploys it to `<GtaVDir>\scripts` (start from `Directory.Build.props.user.example`)
- `cd tests; dotnet run` runs the unit tests for every pure system
- `dotnet run --project tools/BalanceSim -c Release` runs the Monte Carlo balance simulator
- `powershell -File tools\package.ps1` builds the release zip in `dist\`
- The release DLL has no dev tools; `cd src; dotnet build -c Release -p:DevBuild=true` builds a test copy with them, and `DevTools=true` under `[Debug]` in that copy's INI turns on F9 (copy position), F10 (dev menu) and an entity counter
- Content lives in `scripts\FrontsAndRivals\`: `fronts.json`, `crews.json`, `lines.json`, `names.json`, `models.json`
