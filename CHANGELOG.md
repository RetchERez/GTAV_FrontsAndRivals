# Changelog

## 4.0.0 (2026-12-13)

Your crew's wardrobe & rides:

- Two new crew styles: Club (short-sleeve and fitted shirts, cardigans, gilets and baseball jackets) and Tactical (black combat tops with a beanie or cap in your crew colour, which stays on in a fight)
- Your crew has uniforms of its own now, one per style and each in all 19 colours: baseball jackets for Street, cardigans over a shirt for Smart (with a tie in the colours it comes in), fleece gilets for Biker, open-collar shirts for Club and combat gear for Tactical; they used to borrow the rival crews' uniforms, which made it hard to tell who was who
- Your crew starts out in dark green now instead of white; if you never picked a colour, your crew changes to it too, and you can pick any other under Office > Settings > Crew Colour
- Pick one or more styles under Office > Settings > Crew Styles instead of just one, and switch between Matching (everyone in the same uniform) and Varied (each guard gets their own look from all the styles you ticked, still in your colour)
- The old Mixed style is now simply Street, Smart and Biker ticked together on Varied, and saves that used it switch over on their own
- Dress by Rank: Veterans wear Tactical and Lieutenants wear Club with gold chains, watches and shades; Dress for the Front: club guards wear Club, and auto shop, depot and factory guards wear Tactical (rank rules come first)
- With Dress by Rank or Dress for the Front on, promotions and transfers re-dress spawned guards and bodyguards on the spot; a new colour or style also changes your street crew, your called-in crew and their cars
- Women's outfits now wear chains too, and beanies and caps come in all 19 crew colours
- Crew rides follow your styles: hangout cars and Call in the Crew rides match the styles your crew is wearing (Call in the Crew always sends 4-seat vehicles so your whole crew fits)

Faces:

- Everyone's face now comes from one of the game's own six groups: Black, white, Latino, East Asian, South Asian and Middle Eastern; the old random mix made most people look alike, and clearly Black characters were rare
- Every group turns up in your crew and in all three rival crews, and people who stand guard or attack together are always a mix
- Your guards get a new face once because of this; their names, ranks and clothes stay the same
- Rival bosses and lieutenants look the part: the right gender for their name, and the same face at their front and in every attack they lead
- Hair colours suit the face: blond and red hair only on white faces, dark or brown hair on everyone else, grey only on older people, and no dyed colours
- Staff at your fronts are more mixed too, and a few Native American surnames joined the name list

Rivals:

- Rival Colours under Office > Settings: pick a colour for each rival crew, and their clothes, cars, map icons, turf and names all change on the spot; each crew is offered the colours its uniform comes in, and two crews can never end up with the same one
- Dev tools: the Full Test now also opens the Office with the controller, the phone and your key, hires, raids and changes the language from the Office, checks what its pages list, starts a mission, switches character and back, and takes close-up pictures of every named rival and every group of faces; Quick Test does only those
- While the Office is open, notifications no longer cover it: they wait and show once you close it
- Place names are bold everywhere the game allows it: the Office's lists, posts and descriptions and the attack timer, not just the messages
- The game's own car wash icon stays hidden at the Hands On Car Wash; it used to come back next to yours now and then
- Car washes, bars and stores get solid map icons, so you can see at a glance which crew owns them; the old ones were black with only a thin line of colour
- The Dead Kings are red now instead of forest green, so they're no longer mistaken for Franklin's Families (if your own crew is already red, they stay green in your save)
- Attackers' cars show on the map in their crew's colour instead of always red
- Per-crew fighting styles: Dead Kings bring bigger, lighter-armed squads and fire passenger drive-bys on approach (disable with `DriveBy=false` in the INI); Hellfire MC arrive faster in tighter biker formations with lighter armour; Vinewood Elite send smaller, heavier-armed, better-armoured squads and hold off police response longer
- Turncoats: when attackers break and run in a live defense you win, one of them sometimes turns up on tomorrow's Hire page at a 30% discount (and adds +3 anger to their old crew)
- Police raids on rival fronts: some nights the LSPD hits a rival front, leaving it short-handed until the next midnight (reported in the midnight report)

Front perks:

- Owned fronts give small free perks when you aren't wanted (5-minute cooldown per front; toggle under Settings > Gameplay or `FrontPerks=false` in the INI): free car wash at Hands On, free repair and wash at Atomic Service Center, free health at shops, markets, liquor stores and diners, and free firearm ammo top-up at depots and factories
- A front with a perk shows it on its Office page

Office & polish:

- A front of yours shows its defense and what it pays on two separate lines, and How It Works is now the first thing in Settings
- Less clutter in the Office: a front's page only lists what there is to do there, the Overview no longer repeats the first page, and the Guards list shows only the last five who died
- In a live defense the line at the top of the screen names the front you're defending, in your crew's colour, instead of just "FRONT"
- The highlighted row is in plain dark text, so crew colours no longer get lost on the white bar
- Tidier Settings menu: Difficulty, Attack Frequency, Rival Turf Moves, Live Defenses, Permanent Death and Front Perks now live under Settings > Gameplay
- Send Crew Home: send called-in backup home early from Office > Guards; if they haven't reached you yet, you can still call them again that day
- The Office tells you when you take a rival crew's last front or when every front in Los Santos is yours; pressing O or calling it during a mission now tells you it's closed instead of doing nothing, and it stays open during street events
- Fixed live defenses where some attackers never showed up: one who gets stuck on the way is brought closer out of your sight, and gives up if they still can't get there, so you're never left waiting for "2 attackers" or losing the front to them
- Fixed bodyguards who vanished and wouldn't come back until the scripts were reloaded: a busy street no longer keeps them away, and one who falls behind, gets stuck or is removed by the game comes back on their own
- Street events: the first time one sends your bodyguards away, a short tip says so and that they'll be back
- If part of the mod runs into trouble and switches itself off, it starts again by itself after three minutes instead of staying off until you reload the scripts
- Every attacker on foot shows on the map during a live defense, however far from the front they are
- Fixed a bug where guards without nicknames showed their surname twice on the Guards list, and sorted the Guards list cleanly (Bodyguards, Reserve, Posted, Injured)
- Expanded Settings > How It Works with guides for Crew Styles & Rides, Front Perks, and Backup & Turncoats
- Other mods can tell this one that you're working a job: rival crews then leave you alone unless you attack them, and give you a full warning if you're still there when it ends
- The Office makes room for other mods that share the same one-menu-at-a-time rule; attackers running from a lost fight no longer take a car that a mission or another mod is using
- Every tip, timer and number in the Office was checked against what the game really does, and the wrong ones fixed: a front is yours the moment its last soldier drops, new recruits wait until the next morning, and income and wages now include the INI's multipliers
- Names in messages wear their gang's colour: the people, the crew and the front each in the colour of whoever they belong to, with money in green and place names and your own people's names in bold; the big Front Taken and Front Lost banners do it too, and long ones are no longer cut off in Russian, Korean or Japanese
- A crew's type and its leaders' characters are now translated in every language, and messages are never cut off in any alphabet
- Messages, tips and the attack alert are shorter in every language, and the midnight report shows what matters most with the rest under Messages
- An attack alert arrives right away instead of waiting its turn, and never after the attack is already over
- The mod no longer pauses for a moment when you pass the golf course, or while you drive around with no cutscene on screen
- Guards you call in who only own a knife borrow a pistol for the call
- Call in the Crew gets to you much sooner: they set off from a street with a short way to you, and a car held up in traffic is brought closer out of your sight
- The Office only lists languages your game can show, so Korean, Japanese and Chinese no longer turn into empty squares in an English game
- Outfits were checked one by one in the game: the fleece vest has arms again, open shirts and jackets have something under them, and shirts no longer poke through jackets
- The next-step line at the top of the Office is bold instead of yellow, so it can be read while selected
- Tough guards get hurt half as often on raids too, as their trait says, and guard deaths and injuries are kept on the Messages page
- Cleaned up internal HUD/menu code and cleared all compiler warnings

Balance: checked with the balance simulator against 3.4 on Relaxed, Normal and Brutal with six play styles; win rates stay within 4 points and nightly income within 9% while each crew feels distinct. All new text is in all 14 languages.

## 3.4.0 (2026-11-30)

Map:

- A tidier map legend: your fronts are listed once under the game's own Owned Property heading and rival fronts once under Property, instead of a line for every front
- Hovering a front on the map still shows its name and who holds it

Your crew:

- Call in the Crew (Office > Guards): once a day, up to three of your guards drive over to wherever you are, fight at your side for a few minutes, then head home
- Michael, Franklin and Trevor each play a little differently: crews give Michael longer warnings, Trevor shorter ones (and no boss sends more people to face him), and Franklin's bodyguards and called-in crew aim better

Rivals:

- Bosses send threats: take a crew's front and its boss lets you know what he thinks of it
- The boss calls in his crew: now and then, when you start a fight at a crew's front, a car of his people comes to help; only crews that are at least Angry with you, once you hold 3 fronts, at most once a day
- Tip-offs: some nights the midnight report says a crew front will be short on people the next day, and it is
- A quiet job: take a front yourself between midnight and 5 am and its crew gets half as angry

Money:

- Good and bad nights: now and then one front makes half again its take, or loses half of it; it evens out over time
- New INI setting IncomeGoesTo: the midnight cash can go to whoever you're playing (as before), be split between Michael, Franklin and Trevor, or always go to one of them

Office:

- History at the bottom of the Overview: days in business, fronts taken and lost, attacks held off, bosses taken out, your longest-held front and your best guard; it's only a page, never a message
- Changing the language now updates the Office title and the phone contact straight away

Easier to read:

- Crew names show in their crew's colour inside texts, help boxes, subtitles and the Office: Dead Kings in green, Hellfire MC in orange, Vinewood Elite in blue

Fewer pop-ups:

- Street gossip and crew taunts (boss threats included) pop up at most twice a game day each; the rest wait on the Messages page
- Texts are spaced at least 30 seconds apart by default (was 20)

Balance: checked with the balance simulator against 3.3 on every difficulty and play style; the pace and money stay where they were

## 3.3.0 (2026-11-30)

Bodyguards:

- Each bodyguard stays with the character who called them: call one as Franklin and they only show up when you play as Franklin, and Michael's and Trevor's are their own
- The Office shows who a bodyguard is with; untick one to send them back to their post, then tick again to take them yourself
- Michael, Franklin and Trevor share the bodyguards you've earned (one at 8 fronts, two at 14)
- Prefer the old way? Set BodyguardsStayWithCharacter=false in FrontsAndRivals.ini and they follow whoever you're playing
- Bodyguards you already had stay with whoever you play first after updating

## 3.2.0 (2026-11-28)

Languages:

- Fronts & Rivals now speaks GTA's 13 languages plus Turkish: English, French, German, Italian, Spanish, Brazilian
  Portuguese, Polish, Russian, Korean, Traditional Chinese, Japanese, Mexican Spanish, Simplified Chinese and Turkish
- It follows the game's own language by default; pick another under The Office > Settings > Language or with Language=
  in FrontsAndRivals.ini (Turkish, which GTA doesn't have, is picked there)
- Crew texts, the Office, alerts, tips and the fight line are all translated; names of businesses, crews, people and
  places stay in English, like the game itself
- Translations are machine-assisted; corrections are welcome (see docs/TRANSLATING.md)
- Anything not yet translated shows in English, never blank, and English is built into the DLL in case the lang
  folder is missing
- Turkish banner titles use S, G and I in place of Ş, Ğ and İ, which the game's title font doesn't have

## 3.1.0 (2026-11-27)

Fixes from player reports:

- Your empire is saved in Documents\Fronts & Rivals instead of the game's scripts folder, so reinstalling the mod, a
  mod manager or a game-folder cleanup can never wipe it; an existing save is copied over the first time
- If your save can't be read, the mod tells you and loads the last good backup instead of quietly starting a new
  empire (the unreadable file is kept)
- If the empire can't be saved (a read-only folder, a full disk, antivirus), the mod tells you once and logs why
- A save always reads back: numbers that can't be written as JSON never go into it
- Warns if Fronts & Rivals is installed twice, since two copies would fight over the save

## 3.0.0 (2026-11-23)

- Only in free roam: the mod pauses and clears away during story missions, Strangers and Freaks, heists, side jobs,
  minigames, friend activities, Director Mode and when you're not Michael, Franklin or Trevor; street crews and fights
  never start next to a mission's start
- The turf map: every front's block shaded in its owner's colour on GTA's map (Office > Settings > Turf Map)
- Bosses in person: each crew's boss stands guard at its biggest front, named on the map in a fight; taking him out
  feeds the nemesis loop and the crew lies low for a couple of days
- Raids: a bigger party as you grow (5 guards at 10 fronts, 6 at 20); the Office says when a crew is short of people
  and when a front is best taken in person; a raid rolls the odds you were shown, even if night falls on the way
- One midnight report instead of a text for each thing; front pages show the last attack
- A little more crew life deep in their own turf
- Street crews aren't trigger-happy any more: they look at you, tell you to move along if you get in their face, and
  only fight if you shoot near them, aim at one of them or hurt one (guarded fronts still warn you off and then shoot)
- The map never shows a business twice: the game's own car wash icon at the Hands On Car Wash is hidden while the mod
  runs (it comes back when the mod stops), your fronts read "(Yours)" in the map legend, and Brewer's Drop is called
  Brewer's Drop in texts instead of "the Liquor Store"
- Morale in a fight: a badly hurt attacker makes a run for it, and when you and your people outnumber the last few two
  to one they break and run; when nobody's left fighting, the front has held
- Survivors of a fight get away for real: back into their car, or any car nearby (pulling the driver out if they must),
  or on foot, and a fleeing leader does the same; nobody vanishes in front of you
- An attack that costs the crew nobody reads as them backing off
- Fight info sits at the top centre of the screen, like a mission timer ("ATTACKERS 3   FRONT 85%", "CAR WASH HOLDS
  3:42"), so nothing covers the bottom-right corner
- Crews wear uniforms: every Dead King in the same Dark Green hoodie, every Hellfire MC biker in the same Orange vinyl
  cut, every Vinewood Elite member in the same black long suit with blue trousers, with the same trousers and shoes
  across the crew; your crew wears the uniform of the style you pick when it comes in your colour
- Faces make them individuals: a wide range of haircuts, beards on most of the men, varied eyebrows, and ages from
  their twenties to around Michael's age, with a touch of grey for some of the older ones
- Each crew has its own headwear and cover: Dead Kings green beanies, Hellfire MC biker skull caps and wraparounds,
  Vinewood Elite royal blue trilbies, ties and aviators; anyone under a hat gets a short cut so hair never pokes through
- Crews hitting your fronts cover up their own way: Dead Kings pull up green bandanas, Hellfire MC skull bandanas, and
  the Vinewood Elite don't hide their faces
- Dead Kings cars are painted a forest green 15% lighter than before
- Map icons match the uniforms: Vinewood Elite fronts and fighters show in a deeper blue to match their trousers, and
  every crew icon (fronts, soldiers, street crews, attackers) takes its colour from one place
- Bosses and lieutenants dress a step up (gold watch, shades), so you can pick them out in a fight
- No more cash bonus for defending your own front in person: keeping it is the reward
- Long texts from the Office and the crews are never cut off any more
- Crew names stand alone in texts and alerts ("Vinewood Elite are hitting the Car Wash"), so they read shorter

## 2.2.0 (2026-11-23)

Fixes from player reports:

- Every front now ships with its guard spots already placed and checked in the game: clear of walls and ledges, on the door's level and spread out, so soldiers stand where they should from the first visit
- Extra soldiers at a big front spread out instead of standing on top of each other
- Guards and crew members are all fit young adults: old, overweight and homeless-looking people are gone from the lists, and older saves swap them out by themselves
- Every front gets guards: where the game gives no walkable spots by the door (some liquor stores and the Eclipse Lounge), the soldiers now stand on the ground around it instead of never turning up
- A crew worn down by your attacks still guards every front it holds, so its last fronts can always be cleared and taken
- Guard spots found near one front no longer reset a fight at another front
- The takeover camera shot is skipped while your phone is out, so the phone no longer fills the screen
- A raid rolls the odds you were shown when you sent it, even if night falls while your people are on the way
- A raid whose front changed hands before your people got there is called off, not failed, and doesn't use up the day's raid

Balance is unchanged: in 300 simulated games a steady player still reaches 8, 15 and 22 fronts by about day 9, 24
and 38, and holds 74% of attacks.

## 2.1.0 (2026-11-22)

Fixes from player reports:

- Every rival front is guarded: a crew short of people still keeps a skeleton guard on each front it holds (2 at a small front, 3 mid-size, 4 big), so no front is ever empty and free for the taking
- A front you clear is yours even if the fight pulled you away from its door, as long as you or your people dropped one of its soldiers
- A front always counts as cleared once every soldier who turned up is down, even if one never managed to appear
- Crew dots on the map disappear when the soldier or street crew member they belong to is killed
- No more guards with floating hands and missing arms: if a top or its arms can't be shown in your copy of the game, the guard wears another whole outfit in your colour instead

Balance is unchanged: in 300 simulated games a steady player still reaches 8, 15 and 22 fronts by about day 9, 24
and 39, and holds 74% of attacks.

## 2.0.0 (2026-11-21)

Crews remember who hurts them:

- Killing a crew's people on the street, yourself or through your guards and bodyguards, makes that crew angrier
  (+1 anger each, at most +5 a day per crew, and anger still fades 8 a day, so street fights alone never build a
  grudge up)
- Each crew's anger shows in words on its Rivals page: Calm, Angry, Furious or Vendetta
- An angry crew has a short fuse: its soldiers warn you as briefly as its anger says, even when the rest of the city
  is calm, and a crew with a vendetta barely warns you at all
- A text when the streets heat up and when they cool down again, and when a crew gets furious, wants you dead or
  calms down, so you know without opening the Office
- Settings > How It Works: a quick in-game guide to the Office, taking fronts, your crew, income, attacks, street heat,
  crew anger, warnings and sneaking
- Help boxes show the Office buttons for the device you're using (the game's own RB and D-pad icons on a controller,
  your key on keyboard), and follow your OfficeHotkey if you change it
- The readmes group the features under Fronts, Your Crew, Rival Crews, Soldiers on Alert, Street Life, Fights and
  Made For Story Mode
- Street heat still comes only from the fronts you take
- The keyboard Office key is now O, for Office, because F4 also opened the Script Hook V .NET console, and an old INI
  set to F4 or F11 switches to O by itself (an old AlertRange of 35 becomes the new 25 too)
- Fixes from a full code review of the alert system:
  - crouching no longer resets a warning (sneaking only helps before they've noticed you)
  - the warning only runs out while you're still in range, so walking away or a long pause never sets it off
  - standing near the door with every soldier round the back no longer counts as being heard
  - calm-down no longer snaps patrollers back to their posts
  - a soldier who turns up mid-warning joins the warning
  - single and silenced shots are always heard (the mod remembers your last shot instead of checking twice a second)
  - controller lock-on aiming counts as aiming
  - the heat texts and anger words line up with the rules: Blazing streets and a Vendetta both mean a 3 second
    warning, and full heat means none
  - no "cooled down" text after starting a new empire
- The GitHub project is now github.com/RetchERez/GTAV_FrontsAndRivals (old links still redirect)
- Balance checked over 300 simulated games per play style: a steady player still reaches about 8 fronts by day 14,
  15 by day 33 and 22 by day 48 and holds two thirds of attacks, the same as 1.5, and hunting street crews costs
  you only a few more attacks

## 1.5.0 (2026-11-21)

Rival soldiers are on alert, like GTA V's own gangs on their turf:

- Notice: walk up on foot within about 50 m and patrols stop and the soldiers turn to keep an eye on you
- Warn: within about 25 m they raise their guns, get blips in the crew's colour and tell you to leave in a subtitle
  (text only), with a last warning halfway through
- Fight: they open fire when the warning runs out, or straight away if you walk right up (8 m), aim at one of them,
  shoot nearby or hurt one
- Back off during a warning and they lower their guns, then go back to their posts and patrols
- Small fronts warn for about 8 seconds and bigger fronts about 5, hot streets (heat 70+) cut it to 3 and blazing
  streets (90+) skip the warning
- Each crew has its own temper: Hellfire MC have the shortest fuse and the Vinewood Elite talk longest
- Driving past still never bothers them, and before you own your first front they only warn (they fight only if you
  hurt one)
- Distances count from the nearest of the door and the soldiers, so walking up behind a patroller counts too
- Sneaking: calm soldiers only notice what's in front of them and in sight, crouching in stealth mode (better with
  your character's Stealth skill) and darkness shrink every distance, and silenced shots are only heard within 20 m
- Street crews hanging out on their turf now notice, warn and fight the same way, at 15 m and on a shorter fuse
  (crews in a street fight, mid-crime or cruising still only react to shots or a hurt member)
- A help box explains the warnings the first time a crew warns you
- INI Rivals.AlertRange is now the warning distance (default 25 m) and they start watching at twice that
- An old INI still set to F11 (the game's helmet visor key) now opens the Office with F4 instead

## 1.4.0 (2026-11-21)

- New Office controls: holding Back/View (or M) also opened the game's own Interaction Menu on top of the Office, so
  the Office no longer uses that button at all
  - Controller: press RB + D-pad Left to open or close the Office (the combo trainers like Menyoo use), in either
    order, and holding D-pad Left first keeps RB from ducking you into cover
  - Keyboard: F4 by default, changeable with OfficeHotkey in the INI (F4 does nothing in GTA V, while F9, F10 and
    F11 drop your weapon, drop ammo and flip your helmet visor)
  - The phone contact (with iFruitAddon2) works as before
- The game's Interaction Menu and the camera button behave exactly as in an unmodded game again
- Back up your saves note added to the install steps
- The release zip uses standard forward-slash folder paths, so every unzip tool and mod manager puts the files in
  the right folders

## 1.3.0 (2026-11-20)

Safeguards and a self-check, no new content.

- Outfit check: the first time you play each session, every clothing piece is checked against your copy of the game
  (on two hidden test characters, removed straight away). Any piece the game doesn't have is dropped before anyone
  wears it, so a mismatch between the Legacy-edition clothing data and Enhanced can never show as a broken outfit.
  The log says how many pieces were checked and dropped
- Real police: the cops who chase crew cars and break up street fights are now the game's own police, so shooting
  them gets you a wanted level like any cop. They're still counted and cleaned up by the mod
- Frame-rate safeguard: street groups are scenery, so when the game is struggling (under 40 FPS) only one is out, and
  under 30 none, until it recovers
- Before a different version of Fronts & Rivals uses your empire, a copy is kept as empire.before-<version>.json
- If LemonUI is missing from the scripts folder, a message says so on screen instead of the mod failing silently, and
  an older LemonUI than 2.2 is flagged in the log

## 1.2.0 (2026-11-20)

- Bodyguards are a perk of a real empire: the first at 8 fronts, the second at 14 (Soldiers or better). Lose fronts
  and drop below a threshold, and the extra bodyguard heads back to their post with a note saying why
- Your first front comes with nobody: you hire and post your own crew, and a help box shows how (hold Back/View or M
  to open the Office, Hire Recruits, then post them under Fronts, colour and style in Settings)
- The Office key is held back from the game while the Office uses it, so it can never open anything else at the same time

## 1.1.0 (2026-11-20)

Fixes and balance from a full code review and a fact check of every game function, model, scenario and clothing ID
against primary sources (citizenfx natives docs, alloc8or's native DB, DurtyFree's game data dumps, root-cause's clothing
datasets and the Script Hook V .NET source).

- Car kills count again, but the whole front opens fire and calls for backup once a visit: a crew car with two more
  soldiers about 20 seconds later, and the front isn't yours until they're down (it retries for 20 s if a car can't
  spawn yet, so a car kill never hands you a front for free)
- Street cops have their own police faction (they were landing on your side) and go after the crews
- Bodyguards change to a new crew colour, style or gun on the spot
- Hangouts: a car that fails to spawn never leaves an empty group blocking new ones, one bad group can't stop the
  system, street crimes are chosen after the group's car, and street crew you kill with your car count
- Crew vehicles: full documented health (1000 engine and tank) and no blowing up from a single explosion, instead of
  values past the documented maximum; paint codes fixed to match the crew colours (racing green, orange, bright blue)
- Attackers use the right "always fight" combat attribute (5, not 46)
- Muggers walk up behind their victim (the offset was going to the side)
- Dead Kings hoodies use the real Dark Green texture, so forest green differs from green
- Patrol points and bodyguard arrivals never pick a spot inside a building or in water
- The Office's Messages page is saved with your empire
- Reset All Fronts and Start a New Empire open a Yes/No confirmation page, No selected first
- Menu titles are fitted by their measured width, and menus are pinned top-left inside the safe zone
- Settings changes run inside the menu's safety net
- Recruits are rolled fresh every game (20-60 per skill, now and then a standout), and hiring costs $150-$700 by trait
  and skill, about $250-$450 for a typical recruit

Still to confirm in game (no source could settle these): that the clothing numbers from the Legacy edition match
Enhanced exactly, and the women's "no undershirt" slot. Any piece the game rejects is skipped and written to the log.

## 1.0.0 (2026-11-20)

First full release.

- The Office is one GTA-style menu with submenus, like the Interaction Menu: a single column top-left, one level on
  screen at a time (Office > Fronts > a front), Select to go in and Back to come out. The top row is always the next
  thing to do and goes straight there. Short banner titles that always fit; GTA's own menu arrow
  (the old arrow character drew as a white block); owners in their crew's colour on the Fronts list; a Messages page
  that keeps every text and alert to read again
- Crew colours on clothing, Saints Row style: every crew member wears their crew colour on a major piece (Dead Kings
  forest green hoodies, jackets and joggers; Hellfire MC orange vests and biker jackets; the Vinewood Elite in royal blue
  suits, shirts and cardigans), with varied looks, faces and hair. Your guards and bodyguards wear your colour in the
  style you pick (Office > Settings > Crew Style: Street, Smart, Biker or Mixed), and change on the spot when you switch.
  Built on GTA Online-style characters with the game's own documented clothing; any piece the game doesn't have is
  skipped rather than shown broken
- 19 crew colours to pick from (burgundy, gold, cyan, lime, lavender and bright blue added)
- Crews on their streets: anywhere on a crew's turf its people hang out (sometimes round a car), walk alone or in pairs,
  or cruise in a car together, two groups out at once on cool streets and three on warm ones. Around your fronts it's
  your own crew, friendly, in your colour. Rivals are calm until provoked; each kill costs their crew a soldier
  (INI Map Hangouts)
- Street crime, only ever by crew members and never more than one at a time (three minutes apart): muggings at
  gunpoint, carjackings, the odd shooting, crew cars chased by the police, and kidnappings into a crew car. Cops respond
  to 40% of street fights between crews (INI Attacks PoliceRespond turns police off)
- Street fights: where two crews' turfs meet, now and then a group from each runs into the other and they shoot it out
  (about 1 in 7 border groups); it costs both crews soldiers, never claims a front
- Your crew's street groups stay calm until you fight near them, and a front is only claimed if you're within 100 m
  when its last soldier drops
- Car kills: running a soldier over counts, but the whole front opens fire on you and calls for backup once a visit, a
  crew car with two more soldiers about 20 seconds later; the front isn't yours until they're down too
- Crew rides in three tiers, by revenge intensity (grudge plus half the street heat): Dead Kings Manana/Emperor, then
  Primo Custom/Tornado Custom, then Dominator/Buccaneer Custom; Hellfire MC Daemon/Hexer, then Zombie Chopper/Daemon
  Custom, then Nightblade/Gargoyle; Vinewood Elite Washington/Schafter, then Cognoscenti/Baller LE, then the armoured
  Cognoscenti and Schafter V12. All in their crew's paint (the Vinewood Elite now a bright metallic blue) and tougher than
  a street car, for every crew alike
- Bodyguards are earned: the first at 3 fronts, the second at 8, and only Soldiers or better. The guard page says
  what's needed for the next one
- Easier to read: the Office is 540 wide; the main menu shows free guards and street heat (Cool / Warm / Hot /
  Blazing, coloured); a front's defense reads Strong, Fair or Weak against a typical attack instead of a number
- No Broker: the first-front introduction is a GTA help box (and the car wash's map icon flashes); other messages come
  from the Office or the street. A front is yours the moment its last soldier drops, with no trip to the door
- Everyone in a fight (your guards, bodyguards, crew soldiers and attackers) has twice an ordinary ped's health
- Crew soldiers: 3 at small fronts (the car wash's 3 still only carry pistols and melee), 5 mid-size, 8 at the biggest.
  Soldiers in a fight and attackers wear a small blip in their crew's map colour; Hellfire MC is now bright red
- Takeovers only: every front starts in a crew's hands and nothing is for sale. The car wash is the easy way in: two
  Dead Kings kids with pistols, bats, knives and crowbars, no armour, and two of its workers join you when you take it
- Rivals scale with the front: small fronts hold 3 soldiers with everyday guns (aim 20, no armour), mid-size 5 (aim 27,
  25 armour, more rifles) and the biggest 7 (aim 34, 50 armour, the most heavy guns), standing in twos at their posts
- Street heat (Office > Overview, with a meter): +25 for every front you take, -15 every midnight. Cool streets mean
  calmer crews (attacks x1.25 further apart); blazing ones (70+) bring attacks sooner (down to x0.65), one more
  attacker, and crew fronts with up to +35 armour, heavier guns, +12 aim and x1.6 defense against raids (not the car wash)
- Taking a front plays like finishing a job in Story Mode: the gold mission-passed shard, the property chime and the
  establishing shot of the building
- The Broker's first text arrives when Franklin's first mission ends (or after ten minutes of free roam in a game
  that's already past it). If you lose every front, after two days the car wash is left with one soldier
- Balance (200 games per player type, 60 days, Normal): a steady player holds ~8 fronts by day 14 (about 11 hours),
  ~15 by day 33 and ~22 by day 52 (~40 hours, about the story's length); someone playing only the mod and hitting a
  front every few hours reaches 22 around day 14 (~11 hours) and wins about half their takeovers; staffed fronts hold
  ~70%; nobody is wiped out. Money stays below the story's: a mod-only player has ~$19k after 6 hours and ~$60k after
  12, next to the Jewel Store Job's ~$290k
- Quiet until you're in: before your first front the crews make no turf moves, no attacks and no texts, and their
  soldiers only fight if you hurt one
- Fixed: the takeover shot's hook was set before the Director existed, which stopped the mod loading

- 29 real businesses as fronts across Los Santos, with guard posts placed from the game's navigation data
- Crew territories (South LS, the east side, the west) and nightly turf moves: crews grab fronts for sale and fight each other for fronts
- Rival front soldiers stay calm while you drive past and fight when you walk up, shoot nearby or hurt one
- The Office: phone contact, native GTA menu style, control hints
- Guards: hiring from the Broker's daily recruits, traits, ranks and experience, permanent death, memorial
- Weapon ladder: guards start with a knife and step up through four guns, each at least +23% power
  (pistol $350, pump shotgun $550, SMG $1,300, carbine rifle $2,100); older saves keep each guard's gun
- The crews are renamed: the Dead Kings (South LS street gang), the Hellfire MC (east-side bikers) and the Vinewood Elite
  (west-side mob). Saves are unaffected
- Warring factions: the crews hate each other in the world as well as at night (rival soldiers shoot on sight if their
  paths cross), and Office > Rivals shows who each crew is at war with
- Crew arsenals: everyday and heavy guns per crew (Dead Kings: pistols, micro SMGs / sawn-offs, assault rifles; Hellfire:
  pistols, sawn-offs / pump shotguns, assault rifles; the Vinewood Elite: combat pistols, SMGs / carbines). Heavy guns are 10%
  of soldiers at small fronts, 35% mid-size, 60% big, more with grudge; front soldiers wear 0 / 25 / 50 armour; attack
  leaders carry the best gun and a full vest; about 1 attacker in 20 brings the crew's explosive (Dead Kings grenades and
  Molotovs, Hellfire Molotovs and pipe bombs, the Vinewood Elite a grenade launcher or an RPG), one per squad at most
- Body armour: $750 a guard (guard page, or Vest This Front for everyone at once). In a live fight they wear a full
  100-point vest; when a fight is decided without you they're hurt x0.75 and killed x0.65 as often (and x1.03 stronger).
  Bodyguards wear theirs too. A vest is the guard's for good, and after every fight guards heal back to full with the
  vest topped up (bodyguards ten seconds after they stop fighting)
- Crew rides: each crew has two signature vehicles and convoys seat the whole squad (Hellfire MC on Daemon and Hexer
  bikes two-up, the Dead Kings in Dominators and Mananas, the Vinewood Elite in Schafters and Washingtons)
- Variance pass (200 games per setting, 60 days, p10/p50/p90 and tails): every front holds a little by itself (6 / 10 / 14
  by size) so empty fronts aren't free wins, and the roster holds 70. Normal: staffed fronts hold ~68%, worst losing
  streaks down from 10 to 6, nobody wiped out, holding all 29 is a late-story goal (~day 45-60)
- Story-length pacing (60-day Monte Carlo): attacks wait 60 free-roam minutes on Normal (Low 90, High 35); crews now
  and then sell a front they can't hold so the market keeps about two for sale; raids are a fair fight (crews defend at
  x1.8: ~32% early, ~58% mid, ~73% late); a normal player holds ~15 fronts by day 30 and ~22 by day 40
- Office Overview starts with a Next Step line (defend, buy, post, hire, arm, raid, grow), and selecting it goes there
- More settings: Difficulty (starting), Raids, Bodyguards, PurchaseShot and Tips in the INI
- Buying a front plays a short establishing shot of the building with the banner, like buying Story Mode property
  (3.5 seconds, HUD hidden, any button skips, never blocks the game, always hands the camera back)
- Story Mode return rate: fronts for sale are priced like Story Mode property (about 20 weeks to pay back, ~5% a week;
  Smoke on the Water is ~4.6%). Buying is a late-story investment; early on you grow by taking fronts by force
- Safety nets: midnight wages never take your cash below $0; with no phone contact and no hotkey the controller hold is
  switched back on so the Office is always reachable; after two in-game days with no fronts the Broker buys the car wash
  back and offers it again (with its starter crew if you have nobody left)
- Playing alongside the story: the Broker's car wash comes with two of the old owner's people already posted, so a
  broke early Franklin can hold it; simulated from early-story ($10,000), mid ($50,000) and post-heist ($5M) starts:
  early players grow slower, rich ones still have to fight for 24 of the 29 fronts
- Story Mode economy by default: a front pays about what a Story Mode property does (small ~$1,000 a night, about $7,000
  a week; big ~$3,000), and wages, hiring and guns (Ammu-Nation prices) scale with it; fronts cost three days of their
  design income (12 nights at Story Mode scale; the car wash $10,000). Story Mode properties are untouched and separate.
  IncomeMultiplier in the INI raises it for anyone who wants more
- Map: each front shows the game's own icon for its kind of business (Car Wash, Bar, Store, Nightclub, Jewel, Repair,
  Warehouse, Business), the for-sale icons while it's for sale, and flashes for a few seconds when it changes hands
- Monte Carlo balance pass (tools/BalanceSim, the mod's own rules, 150 games per setting): raids now only take guards
  waiting in the reserve and run once a day; a front taken by raid can be staffed straight away (its posts are placed on
  your first visit); grudge is gentler (+12 per front taken, -8 a day, up to +25% strength and +2 attackers); empire
  pressure adds attackers at 10 and 22 fronts. Normal: a staffed front holds ~57%, Relaxed ~70%, Brutal ~47%
- Every menu item, setting and label in GTA-style Title Case; Settings ordered everyday first, rules next, rare last;
  quick actions first on a front's page and bought upgrades on one line
- Raids: Send a Crew on any rival front's page (your four strongest; odds shown; 3 minutes; win = the front is yours with
  the usual trust, dug-in and grace rules; lose = hurt or killed guards and an angrier crew); Call Them Back; one at a time
- GTA's map: a waypoint on a front makes the Office open on that front's page, with a text for rival fronts
- Guard posts by size: 2 for small fronts, 3 mid-size, 4 big (guards on removed posts go to the reserve); small fronts
  face one fewer attacker
- Difficulty (Relaxed, Easy, Normal, Hard, Brutal): crew attack strength and front defense x0.7 to x1.45, and the wait
  between attacks x1.5 to x0.7
- Reset the City: every front back to its start, crews back at full strength, your guards kept with ranks, skills and guns
- More fronts, more money: a front pays +3% for every day you hold it (up to +30%, reset if you lose it), and every
  front you hold adds +1.5% to all of them (up to +20%); upgrades by front size (small: Cameras, Floodlights; mid-size adds Reinforced Doors; big adds the Armory), costing
  x1 / x1.5 / x2.5; rival crews defend
  their own fronts at x1.5 against raids; wages are cheap (150 / 250 / 350 / 500) and only bite with a
  big crew: past 12 guards each extra one adds 4% to everyone's wage (up to x3); the defend-it-yourself bonus is tonight's take, bonuses included
- A front you lose is dug in until the next midnight before you can claim it back
- Guards gain 1 XP for every night on a post (promotions are texted), so ranks and the guns they unlock come with time served
- Progression: guns unlock with rank (Recruits up to the shotgun, Soldiers the SMG, Veterans the carbine); the Broker
  only sells or backs claims on mid-size fronts once you hold 3 and the biggest once you hold 8; a front you just bought
  or took is left alone for two in-game days
- Early game: rival soldiers ignore you until you own a front (unless you hurt one), and the Broker's first text waits
  until your character has the $10,000 for the car wash
- Office > Settings > Start a New Empire (two presses; the old empire is kept as empire.old.json)
- Fill Empty Posts (strongest free guards first) and Arm This Front (everyone's next gun, total shown) on each front's page
- First-time tips for the Office, posting, attacks, buying at the door and bodyguards; Show Tips Again in Settings
- The Office shrinks to fit 4:3 and 5:4 screens, and shows 12 rows so a whole front page fits
- Killing your own guard or bodyguard (shot, blown up or run over) is recognised: its own texts, the usual death or
  injury rules, and recruits ask 25% more until the next day
- Bodyguards: up to two guards join your own group (follow, ride along, fight); blue blips; their post waits for them;
  killed or hurt the same as at a post; gone during missions and back afterwards
- Guard skills (Shooting, Strength, Stamina, Stealth, 0-100, average 50) that grow with days on duty, fights, kills and
  promotions; they move power x0.8-x1.2, injury and death chances x0.7-x1.3, recovery time, and live-fight aim and health.
  Hire prices follow skills (x0.86-x1.18). Older saves get rank-based skills. Guards can be fired from their page
- Staff at your fronts (the nearest one only, budget-safe, neutral FR_STAFF group, women and men in every trade)
- A bigger, mixed NPC pool: guards are street people instead of uniformed security (35 men's and 18 women's looks, recruits
  are women about 4 times in 10), each crew has 23-30 looks including women, and names come from a much bigger pool;
  only about a third of recruits and half of new crew lieutenants go by a nickname, and full names never repeat
- Attacks come without warning: the alert arrives as the hit starts, and your guards hold about 3-7 minutes (5 at even
  odds) depending on their strength (Cameras add 2; the Lookout trait is gone, every guard keeps watch), shown on a GTA-style timer bar (HoldMinutes in the INI)
- The call to come defend: the alert tells you when the hit lands and what holding the door pays (one day of the
  front's takings), with a GPS route to the front (Office setting); if you're within 1 km when the window closes, the crew
  waits 90 more seconds for you
- Guards switch to a newly bought gun on the spot
- The endgame: crews recruit off the street every night (4 a night with no fronts), so they always come back for what you took;
  holding every front in the city gets its own moment
- Permanent death can be switched off in the Office (deaths become two-day injuries)
- Balance pass: a prepared front is now favoured (about 55-70%) and a neglected one loses; attack leaders add less
  (lieutenant +10, boss +30), wages are $300-$1,200, fronts cost five days of income, reinforced doors give +20 for $20,000,
  the Broker sends 4 recruits a day, the roster holds 60, and empire pressure never brings attacks closer than 20 minutes
- Fronts: buying the starter car wash, four upgrades (cameras, reinforced doors, floodlights, armory), defense and income bars
- Rival crews: Dead Kings, Hellfire MC and the Vinewood Elite, each with a named boss and three lieutenants
- Attacks: cooldown by frequency, the attack alert and taunts, the hold timer, auto-resolve, live defenses with convoys, timer bars,
  door integrity, a fleeing leader, police response, red blips on attackers on foot, a 6-minute cap, and a hand-off to auto-resolve
  if you die, leave or a mission starts (the whole squad is resolved if the convoy never arrived)
- Guard posts: on walkable outdoor ground, off roads, same floor as the door, in sight of the door, on solid ground with clear headroom
- Taking fronts: clear a crew front's soldiers and claim the door
- Nemesis loop: rep, scars, return texts, promotions, boss succession, collapse and rebuild
- Economy: midnight payouts (wages first), unpaid guards quit (Loyal ones never do), up to three skipped midnights paid
- Map: front blips with threatened and under-attack states, rival fronts in crew colours
- Stability: pause during missions, entity budget (28 peds, 8 vehicles), full cleanup, crash-safe saves with backups,
  every system self-disables after three errors in a minute
- Notifications go through one queue: a minimum gap (20 s default), important messages first, stale gossip dropped,
  and a level (All, Important, Minimal) with switches for taunts, street word and the midnight report
- Sound effects from the game's own HUD sound sets (attack warning and start, purchases, midnight take, banners), with an on/off setting
- Controller support: hold Back/View (or M) for half a second to open the Office, like GTA Online (a tap still changes the camera);
  every menu shows the pad's buttons, and with DevTools=true the dev menu opens from Office > Settings
- Empire pressure: past 3 fronts, attacks come sooner (down to 55% of the wait at 23+ fronts) and squads grow at 10 and 22 fronts;
  the Office Overview shows your street heat
- Options: attack frequency or exact cooldown, first-attack delay, hold minutes, live defenses on/off, police response, empire pressure,
  turf frequency, rival alert range, front price, income and wage multipliers, permanent death, protected mode, map blips,
  skip intro, Office hotkey; the everyday ones are also in the Office's Settings

## Development milestones

- 0.1 (M1): skeleton, pause gate, crash-safe save, dev tools (confirmed in game)
- 0.2 (M2): fronts, streamed guards, in-game scouting
- 0.3 (M3): the Office, hiring, payouts
