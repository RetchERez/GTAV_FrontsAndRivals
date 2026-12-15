# Fronts & Rivals 4.0.0

More styles and matching rides for your crew, distinct fighting styles for every rival crew, turncoats, police raids, front perks, and a cleaner Office menu. Your empire carries over.

## Your crew's wardrobe & rides

- Two new styles under Office > Settings > Crew Styles: Club (short-sleeve and fitted shirts, cardigans, gilets and baseball jackets) and Tactical (black combat tops with a beanie or cap in your crew colour)
- Your crew has uniforms of its own now, one per style and each in all 19 colours, instead of borrowing the rival crews' uniforms
- Your crew starts out in dark green now instead of white (if you never picked a colour, yours changes too)
- Pick one or more styles at once, switch between Matching and Varied, or turn on Dress by Rank (Veterans in Tactical, Lieutenants in Club with gold extras) and Dress for the Front (Club at clubs, Tactical at the auto shop, depots and factories)
- With Dress by Rank or Dress for the Front on, promotions and transfers re-dress spawned guards and bodyguards on the spot
- Women's outfits now wear chains too, and beanies and caps come in all 19 crew colours
- Hangout cars and Call in the Crew rides match the styles your crew is wearing, with 4-seat vehicles guaranteed when calling in backup
- Guards you call in who only own a knife borrow a pistol for the call

## Faces

- Your crew and every rival crew are a real mix now: Black, white, Latino, East Asian, South Asian and Middle Eastern faces, with a mix in every group you meet (your guards get a new face once; names, ranks and clothes stay)
- Hair colours suit the face: blond and red hair only on white faces, dark or brown hair on everyone else, and grey only on older people
- Rival bosses and lieutenants have the right gender for their name, and the same face wherever you meet them
- Staff at your fronts are more mixed too

## Rival crews

- Rival Colours under Office > Settings: pick a colour for each rival crew, and their clothes, cars, map icons, turf and names change on the spot
- Car washes, bars and stores have solid map icons now, so you can see at a glance who owns them
- The Dead Kings are red now instead of forest green, so they're no longer mistaken for Franklin's Families (if your own crew is already red, they stay green in your save)
- Each crew fights its own way: Dead Kings send larger, lighter-armed squads and fire passenger drive-bys on approach (turn off with `DriveBy=false` in the INI); Hellfire MC arrive faster in tighter biker formations with lighter armour; Vinewood Elite send smaller, heavier-armed, better-armoured squads and hold off police response longer
- Turncoats: when attackers break and run in a live defense you win, one sometimes turns up on tomorrow's Hire page at 30% off (adding +3 anger to their old crew)
- Police raids: some nights the LSPD hits a rival front, leaving it short-handed until the next midnight

## Front perks

- Owned fronts give small free perks when you aren't wanted (5-minute cooldown per front; toggle under Settings > Gameplay or `FrontPerks=false` in the INI): car wash at Hands On, repair and wash at Atomic Service Center, health at shops, markets, liquor stores and diners, and firearm ammo top-up at depots and factories
- A front with a perk shows it on its Office page

## Office & polish

- Tidier Settings menu: difficulty, frequencies, live defenses, permanent death and front perks now sit under Settings > Gameplay, and How It Works comes first
- A front of yours shows its defense and what it pays on two separate lines
- Less clutter: a front's page only lists what there is to do there, the Overview no longer repeats the first page, and the Guards list shows only the last five who died
- In a live defense the line at the top of the screen names the front you're defending instead of just "FRONT"
- The highlighted row is in plain dark text, so it can always be read
- While the Office is open, notifications no longer cover it: they wait and show once you close it
- Send Crew Home lets you send called-in backup home early from Office > Guards, and the Office tells you when you take a rival crew's last front, when every front in Los Santos is yours, or that it's closed if you press O or call it during a mission
- Fixed live defenses where some attackers never showed up: one who gets stuck on the way is brought closer out of your sight, and gives up if they still can't get there, so you're never left waiting for "2 attackers" or losing the front to them
- Fixed bodyguards who vanished and wouldn't come back until the scripts were reloaded: a busy street no longer keeps them away, and one who falls behind, gets stuck or is removed by the game comes back on their own
- Street events: the first time one sends your bodyguards away, a short tip says so and that they'll be back
- If part of the mod runs into trouble and switches itself off, it starts again by itself after three minutes instead of staying off until you reload the scripts
- Every attacker on foot shows on the map during a live defense, however far from the front they are
- Fixed a bug where guards without nicknames showed their surname twice on the Guards list, and sorted guards cleanly (Bodyguards, Reserve, Posted, Injured)
- Expanded Settings > How It Works with guides for Crew Styles & Rides, Front Perks, and Backup & Turncoats

Balance checked with the balance simulator against 3.4 on Relaxed, Normal and Brutal with six play styles: defense win rates stay within 4 points and nightly income within 9% while each crew feels distinct. All new text is in all 14 languages.

## Works with Jobs & Gigs

Fronts & Rivals 4.0 is made to run side by side with [Jobs & Gigs](https://github.com/RetchERez/GTAV_JobsAndGigs), a single-player jobs mod by the same author, and its final test was run with both installed:

- Each has its own phone contact, menu, keys and save folder, and their menus never open on top of each other
- While you're on a job, front crews leave you alone unless you attack them; attacking one fails the job
- Jobs & Gigs names places in the colour of the crew that owns them, just like Fronts & Rivals does
- Your bodyguards and called-in crew can ride along on jobs
- Neither mod needs the other; without Jobs & Gigs, Fronts & Rivals plays exactly as before

## Download

`FrontsAndRivals-4.0.0.zip` below. Copy the contents of its scripts folder into your GTA V scripts folder, replacing the old files, including FrontsAndRivals.ini (for the new settings) and the `FrontsAndRivals` folder.

Requires Script Hook V, Script Hook V .NET Enhanced and LemonUI (SHVDN3 build). iFruitAddon2 is optional. Single-player only, and free.
