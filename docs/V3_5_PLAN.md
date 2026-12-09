# Fronts & Rivals 3.5 plan (fact-checked 2026-12-09)

Every item below was checked against the code (file:line), the game clothing and vehicle data the mod is built from
(root-cause/v-clothingnames v3889 commit 84020cfa, v-besttorso a2eba9f8, DurtyFree vehicles.json 2025-12-15) and the
Script Hook V .NET 3.6.0 library by reflection. Each item says what is certain, what has a known limit, and what can
only be judged in game. Nothing here is a guess; anything unproven is marked "in-game check".

Rules that stay: no chores, no endgame, text-only crews, game clothes only, Los Santos only, 28 people / 8 vehicles,
native look, every new line in all 14 languages, pop-ups capped, balance checked in tools/BalanceSim against 3.4, two
independent code reviews before the in-game test.

**Before testing: GTA V Enhanced is not installed on this PC right now** (no Steam manifest, empty folder). It has to be
reinstalled, with Script Hook V, SHVDN Enhanced, LemonUI and iFruitAddon2, before the in-game check.

---

## 1. Outfits

### How it works today (facts)
- Looks are whole outfits in src/Content/outfits.json; one style = a list of looks (Data/Outfits.cs:29-45)
- A look "wears" a crew colour only if one of its clothing pieces (components) has a texture in that colour
  (Outfits.cs:39-44); hats and glasses (props) never count
- Each style starts with a "uniform" look; when the uniform comes in the crew colour, every guard wears it
  (Outfits.cs:268): that is why most crews look identical. Mixed has 24 looks and no uniform
- A guard's look is stable: seeded by guard id (Spawn/Wardrobe.cs:99-104)
- The style is one saved string, EmpireState.CrewStyle (EmpireState.cs:65), picked in a one-choice Office row
  (OfficeMenu.cs:702-704)
- The raw clothing data is on this PC (scratchpad\clothes, byte-identical to upstream), and tools/OutfitBuilder/
  build_extras.py reproduces the shipped outfits.json exactly. The original script that made the base looks is gone,
  so new base looks are added by extending build_extras.py
- Every piece is checked against the player's game at start (Wardrobe.SelfCheck, IS_PED_COMPONENT_VARIATION_VALID);
  anything missing is dropped, never shown broken

### 1a. Matching or Varied (certain)
- New Office setting: Matching (today's crew uniform) or Varied (skip the uniform rule at Outfits.cs:268, so each guard
  gets a different look from the style, still in the crew colour)
- One saved field (default Matching, so old saves look the same)

### 1b. Pick several styles (certain, one known limit)
- The style row becomes a list of tick boxes (NativeCheckboxItem, already used in the dev menu)
- Each guard's style is picked from the ticked ones by guard id, then dressed as today
- Saved as a new list field; the old CrewStyle stays so older versions still read a style
- Limit: ticking or unticking a style re-deals some guards' looks (stable only while the set is unchanged)

### 1c. Dress by rank, dress for the front (certain, one known limit)
- Dress by Rank (off by default): Veterans in Tactical, Lieutenants in Club or Suits-like looks (see 1e), and
  Lieutenants also get the leader extras (chain, watch, shades) that rival bosses already use (lead=true)
- Dress for the Front (off by default): guards at club fronts (club_cockatoos, club_hornbills) in Club, at the auto
  shop and car wash (autoshop_atomic, carwash_handson) in Workwear-style looks (see 1e); fronts have no type field, the
  type comes from the id prefix (Spawn/WorkerRules.cs:34-39)
- Limit: a promotion or a new post changes the outfit the next time the guard appears, not instantly (re-dress keys at
  Streamer.cs:369-372 and Escorts.cs:108 only cover colour and style)
- Order: rank first, then front, then the ticked styles

### 1d. Accessory variety (certain, needs a data rebuild and one test change)
- Hats, glasses, chains and watches already exist as per-style "extras" with a chance each (Outfits.cs:198-231)
- Add the missing colour names to build_extras.py so the wool beanie covers all 19 crew colours (today only 13)
- Add trucker caps (male 181/182, female 180/181), which come in all 19 colours
- Add the women's chains by their real names (Gold/Silver Necklace 7, chains 53-56); today women never get one
- Test tests/FrontTests.cs:333-334 ("no red beanie") must be updated, since a red beanie will now exist

### 1e. New styles (what the clothing data really allows)
| Style | Colour match | Pieces (component/drawable, from the data) | Verdict |
|---|---|---|---|
| **Club** | All 19 colours | Male: Revere Collar 405/428, Cardigan 423, Baseball Jacket 499/500, Fleece Gilet 510. Female: Revere 429/458, Mini Dress 416, Sun Dress 433, Corset 487, Dotted Tank 575, Romper 583; chains on open collars; Snap Joggers and 26-colour shoes | **Certain** |
| **Tactical** | Gear is neutral (black/grey/tan/forest); the crew colour has to come from a cap or beanie | Combat Top 49, Combat Sweater 50, Tactical Blouson 244, Field 232/233 (female 42/43, 252, 242/243); Combat Pants m31/f30, Cargos m9/m15/f11; Tactical Boots m25/f25 | **Doable with a code change**: let a hat count as the colour piece (Outfits.cs:39-44 only counts clothing today). Body-armour plates (component 9) are not in the data and are left out |
| **Suits** | Jackets are neutral; colour only from a tie, and ties exist in about 11 of the 19 colours | Long Suit m140/f137, Suit Vest m120, Blazer f25; Suit Pants m24/25, f37; Oxfords m10/18/20, Heels f20/42; ties m10/12/24-29 | **Limited**: can only be a neutral suit style with a tie where the colour exists. Not recommended as a colour style |
| **Workwear** | Neutral; no hi-vis or hard hat in the named data; no women's work pants | Work Shirt m123/f119, Chore Jacket m388/390 f409/411, Work Pants m7, Overalls m89/f92, Work Boots m12 | **Limited**: possible only as neutral workwear with a cap in the crew colour; women's version thinner |

Recommendation: ship **Club** and **Tactical** (with the hat-counts-as-colour change) as new styles. Leave Suits and
Workwear out of the style list; Lieutenants and the auto shop use Club or Tactical looks instead.

### Tests and tools
- tests/FrontTests.cs:286-294 checks every style in every colour for both genders: Club and Tactical must pass it
- New lang keys data.styles.club and data.styles.tactical (and the new Office rows) in all 14 languages
- Wardrobe Lineup (dev tool) only shows the current style today (WardrobeLineup.cs:25-36): extend it to show every
  style, so the in-game check sees all looks at once
- In-game check: the drawable numbers come from game build v3889 (Legacy). The same clothing family is already in the
  shipped styles, but whether every new piece exists on Enhanced is confirmed only by the start-up outfit check in the log

---

## 2. Your crew's rides (certain)

- Today your crew's hangout cars are a fixed list (washington, schafter2, primo2, baller3; Hangouts.cs:316-322), and
  Call in the Crew always uses a granger (CrewCall.cs:19)
- New: a list per style, in a pure file with tests; all names exist in DurtyFree vehicles.json, seats include the driver

| Style | Hangout cars | Call in the Crew (4+ seats) |
|---|---|---|
| Street | emperor, primo, tornado, manana, buffalo | same |
| Smart | washington, schafter2, tailgater, oracle2 | same |
| Biker | daemon, hexer, bagger, avarus, wolfsbane (bikes, 2 seats) | granger, mesa |
| Club | sultan, buffalo2, kuruma, banshee, carbonizzare, comet2, ninef | sultan, buffalo2, kuruma, schafter3 |
| Tactical | granger, mesa, dubsta2, baller5, xls2 | same |
| Mixed | all of the above | every 4-seat list |

- Call in the Crew today has no seat check: on a 2-seat bike the third guard would be left standing (CrewCall.cs:139-162).
  New: only 4-seat models in the crew-call lists, plus a check after spawning that falls back to the granger
- Painted in your crew colour as today (Hangouts.cs:354-356); one car per group as today, so the 8-vehicle limit is unchanged
- Every model is checked with Model.IsVehicle before loading (not done today)

---

## 3. Rival crews fight their own way

### Facts today
- A live attack is a convoy of the crew's tier cars (LiveDefense.cs:246-314); only the driver has a task
  (DriveTo at 22 speed); passengers do nothing until they get out within 30 m of the door
- Per-crew today: cars, guns and explosives (crews.json), SoldierPower (CK 12, IR 16, VS 14), Vinewood Elite targets
  your weakest front (Attacks.cs:160). Squad size, speed, spacing and police timing are the same for every crew
- SoldierPower is shared by attacks, raids, the Office estimate and live aim/armour, so it is not touched; new
  separate crew fields are added instead
- Police come 90 s into a live fight (LiveDefense.cs:41, :284), the same for every crew

### Design
| Crew | Change | Certainty |
|---|---|---|
| Dead Kings | +1 attacker, lighter guns (lower heavy-gun share), passengers sometimes shoot from the car as they pull up (last ~70 m) | +1 and guns certain. Drive-by uses TASK_DRIVE_BY on passengers only (driver keeps driving; unload already clears tasks). The native is documented but community notes call it unproven: **in-game check**, dropped if it doesn't fire reliably |
| Hellfire MC | bikes ride closer together (spacing per crew, 9 m today) and faster (speed per crew), a little less armour (new armour field) | Certain in code; pack spacing and bike pathing: **in-game check** |
| Vinewood Elite | one fewer attacker (never below 1), best guns and armour, police arrive later (150 s instead of 90 s) | Certain. Limit: if you get a wanted level yourself, the game sends police on its own schedule |

### Balance
- New fields: squad offset and a strength factor per crew, applied in Attacks.Plan (Attacks.cs:191-199) and the abort
  recompute (Director.cs:259), so off-screen attacks and the simulator use them
- tools/BalanceSim gets per-crew counters, so held-% can be compared per crew against 3.4 on Relaxed, Normal, Brutal
- Drive-bys, bike speed and police delay are live-only and can't be simulated: **in-game check** with Force Attack once
  per crew
- Tests that pin today's values (tests/AttackTests.cs:88-91, 149-163; RulesTests.cs:80-95) are updated

---

## 4. Turncoats (certain, small additions)

- When attackers at your front break and run (existing rule, LiveDefense.cs:451-476) and you win, sometimes one
  surrenders and shows up next morning on the Hire page: "Used to run with the Dead Kings"
- Additions: LiveDefense.Result gets a fled count; GuardState gets a FromCrew field (crew id, so the line follows the
  language); EmpireState gets one pending turncoat slot, added to the offers at the 06:00 refresh (which clears the
  list today, Empire.cs:112-124)
- Hook: Director.FinishLiveResolved (Director.cs:279-317), only for finished live defenses you won
- About one rout in five; never more than one waiting; their old crew +3 anger
- The turncoat gets a normal guard model through NewGuard (a crew model would be swapped on load, Nemesis.cs:56-66)
- Price: the usual hire price with a discount; one recruit is negligible for the economy (hires are $150-$600, the
  smallest front pays $1,000 a night)
- No pop-up: only the Hire page

## 5. Cops raid a rival front (certain)

- Some nights (about 1 in 8) the midnight report says police hit a crew front; that front is thin the next day
- Same rule as tip-offs: FrontState.WeakUntilDay = Day, which already drives live soldier count, raid odds and the Office
  short-handed text (Raids.cs:26-35, Streamer.cs:448-449)
- Rolled after the tip-off and skips any front already thin (so never the tip-off front)
- Rolled always; only the report line respects the notification settings (fixes 3.4's tip-off, which is only rolled
  when the line would show: Main.cs:861)
- Simulator: rolled at midnight like the tip-off, with a switch to compare

## 6. Front perks (doable with limits)

All calls exist in SHVDN 3.6.0: Vehicle.Wash(), Vehicle.Repair(), Entity.Health/MaxHealth, Player.WantedLevel,
Vehicle.IsStopped, Ped.IsInVehicle/CurrentVehicle, Ped.Weapons.Current, Weapon.Ammo/MaxAmmo.

Why these and no more: the perks reward owning fronts without asking anything of the player (no chores), health
covers 13 of 29 fronts across the city, the rest are small extras; no money perks, so the balance stays where the
simulator has it.

| Perk | Fronts |
|---|---|
| Wash your car (stopped in the bay) | carwash_handson (the only car wash front) |
| Repair and wash your car | autoshop_atomic |
| Top up your health at the door | liquor_brewersdrop, liquor_brouge, liquor_robsmurrieta, liquor_robsdelperro, shop_krapea, market_gabriela, mall_chamberlain, plaza_arirang, cafe_noodleexchange, cafe_tacolibre, diner_hornys, restaurant_laspada, noodles_sho |
| Top up the ammo of the gun in your hands at the door | depot_fridgit (Fridgit Cold Storage), factory_pisswasser (Pisswasser Factory), factory_bagco (Los Santos Bag Co) |
| None | bars, lounge, clubs, motels, jewellery (by choice: no bar perks; motels would touch GTA's own sleep/save; jewellery would be a money perk) |

Ammo, checked by reflection on SHVDN 3.6.0: Ped.Weapons.Current (Weapon), Weapon.Ammo (get and set), Weapon.MaxAmmo
(get), Weapon.Hash. The perk sets Ammo to MaxAmmo for the gun you're holding; nothing when unarmed or holding a melee
weapon or a thrown weapon (MaxAmmo of 1 or less, or WeaponHash.Unarmed).

- Only when you own the front, it isn't under attack, you aren't wanted, and the mod isn't paused (missions etc.)
- Cooldown per front (a few minutes, not saved); one short feed line; INI FrontPerks and an Office switch
- Known limits (**in-game check**):
  - The car wash door (25.2, -1392.0) sits in the wash bay, and the car wash guard posts stand on the same line;
    guards may be standing where you'd stop
  - GTA's own drive-through car wash runs at the same place; while it controls your car the mod is paused (no control
    = pause), so they shouldn't clash, but this needs a look
  - Whether Repair() alone also cleans the car (Wash() is called too, so either way the car ends up clean)

---

## Order of work
1. Data and pure rules first, with tests: crew rides table, turncoats, cops raid, crew fields, outfit selection rules
2. Outfit data: Club and Tactical looks, accessory fixes, rebuilt with build_extras.py; Wardrobe Lineup shows all styles
3. Game code: rides, convoy differences (drive-by last, behind a switch), perks, Office rows
4. Text in all 14 languages; balance simulator per crew against 3.4
5. Two independent code reviews, fixes
6. Reinstall GTA V Enhanced + requirements, install the build, in-game check:
   Wardrobe Lineup, Matching/Varied, Dress by Rank, Force Attack once per crew, a defense that ends in a rout,
   a midnight, each perk once (wash, repair, health, ammo), the game's own car wash with the perk on
7. Fix what the look turns up, then release 3.5

## Not in 3.5
- Outfit editor (the data is whole outfits, not a piece catalog)
- Suits and Workwear as full colour styles (the game's clothes don't come in the crew colours)
- Body-armour plates on guards (component 9 isn't in the clothing data)
- Vendetta ambushes, three-way takeovers
- Michael and Trevor mission-start markers (needs one dev session in game), Legacy edition test
