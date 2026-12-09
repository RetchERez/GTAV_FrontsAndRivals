# Research behind the 3.5 plan (facts only)

Four research passes on 2026-12-09, read-only, each fact with its source. Line numbers refer to main @ 9a9643f.
"In-game check" marks anything that can only be proven in the game.

Data sources used:
- Clothing: root-cause/v-clothingnames (commit 84020cfa "v3889 clothing names", 2026-07-15) and
  root-cause/v-besttorso (a2eba9f8 "v3889 support"); local copy in `research_data/clothes/` of the handoff zip
  (byte-identical to upstream); extra downloads in `research_data/research35/dl/`
- Vehicles: DurtyFree/gta-v-data-dumps vehicles.json (updated 2025-12-15, 921 vehicles) in `research_data/dl/`
- Library: ScriptHookVDotNet3 3.6.0 (net48 DLL from NuGet), checked by .NET reflection

---

## A. Verified library facts (SHVDN 3.6.0 unless noted)

| Need | Verified member |
|---|---|
| Vehicle wash / dirt | `Vehicle.Wash()`; `Vehicle.DirtLevel` float get/set |
| Vehicle repair | `Vehicle.Repair()`; `Vehicle.IsDamaged`, `BodyHealth`, `EngineHealth` |
| Health | `Entity.Health` int get/set; `Entity.MaxHealth` int get/set; `Entity.HealthFloat` |
| Ammo | `Ped.Weapons.Current` (Weapon); `Weapon.Ammo` int get/set; `Weapon.AmmoInClip` get/set; `Weapon.MaxAmmo` get; `Weapon.MaxAmmoInClip` get; `Weapon.Hash` get; `Weapon.IsPresent` |
| Wanted | `Player.WantedLevel` int get/set |
| Stopped / speed | `Entity.Speed`; `Vehicle.IsStopped`, `Ped.IsStopped` |
| In a car | `Ped.IsInVehicle()`, `IsInVehicle(Vehicle)`, `Ped.CurrentVehicle`, `Ped.LastVehicle`, `Ped.IsOnFoot` |
| Mission | `Game.IsMissionActive` |
| Groups | `PedGroup.Add(Ped, bool leader)`, `Remove(Ped)`, `Contains(Ped)`, `MemberCount`, `Leader`; `Ped.NeverLeavesGroup` |
| Seats | `VehicleSeat.Driver = -1`, `Passenger = 0`, `LeftRear = 1`, `RightRear = 2`; `Vehicle.PassengerCapacity`, `IsSeatFree` |
| Tasks | `TaskInvoker.DriveTo(Vehicle, Vector3, float radius, float speed, DrivingStyle)` (native 0x158BB33F920D360C); `LeaveVehicle(LeaveVehicleFlags)`, `LeaveVehicle(Vehicle, bool)`, `LeaveVehicle(Vehicle, LeaveVehicleFlags)` (there is no parameterless LeaveVehicle); `WanderAround()`, `WanderAround(Vector3, float)`; `FightAgainstHatedTargets(float)`; `VehicleShootAtPed(Ped)` (native 0x10AB107B887214D8 with fixed 20f); `ShootAt(Ped, int, FiringPattern)`; `VehicleChase(Ped)`; no TaskInvoker drive-by method |
| Drive-by natives | `TASK_DRIVE_BY(Ped driverPed, Ped targetPed, Vehicle targetVehicle, float x, float y, float z, float distanceToShoot, int pedAccuracy, BOOL p8, Hash firingPattern)` 0x2F8AF0E82773A171 (community notes: "needs working example"; won't shoot beyond distanceToShoot; p8 unknown); `TASK_VEHICLE_SHOOT_AT_PED(Ped, Ped, float p2)`; `SET_DRIVEBY_TASK_TARGET`, `IS_PED_DOING_DRIVEBY`; combat attribute `CA_DO_DRIVEBYS = 2`; `FiringPattern.BurstFireDriveby`; `Ped.IsDoingDriveBy` |
| Streets | `World.GetNextPositionOnStreet(Vector3, bool)` and `(Vector2, bool)` |
| Blips | `Blip.CategoryType` with `BlipCategoryType.Property = 10`, `OwnedProperty = 11` (legend headings, verified in game: works in Story Mode) |
| Models | `Model.IsValid`, `IsVehicle`, `IsPed`, `IsBike`, `IsLoaded`, `Request()`, `MarkAsNoLongerNeeded()` |
| Stats (cash of other characters) | natives `STAT_GET_INT(hash, out int, -1)`, `STAT_SET_INT(hash, int, bool save)` on `SP0_TOTAL_CASH` (Michael), `SP1_TOTAL_CASH` (Franklin), `SP2_TOTAL_CASH` (Trevor) — in-game check still pending |
| iFruitAddon2 3.1.1 | `iFruitContact.Name`, `Index`, `Active`, `DialTimeout`, `Icon`, `Bold` all settable (reflection); whether a rename redraws an existing contact: in-game check |
| Text colour codes | Rockstar tags `~r~ ~g~ ~b~ ~y~ ~o~ ~p~ ~q~ ~c~ ~m~ ~l~ ~d~ ~w~ ~s~` (reset), `~f~`, `~v~/~u~` script variables; `~HUD_COLOUR_x~` / `~HC_x~` exist per FiveM docs but are not confirmed in SP, so the mod uses only single-letter codes |

---

## B. Outfits

### How choosing works (src/Data/Outfits.cs)
- `OutfitPart` (15-26): `c` component, `d` drawable, `t` texture per colour key, `t0` fixed texture, `fallback` (extras
  only); `TextureFor` returns `t[colour]` or `t0`
- `OutfitLook` (29-45): `g` gender, `parts`, `under` (none/plain/shirt), `legs`/`shoes` (keys into the neutral pool, or
  null when trousers are a coloured part), `uniform`
- `Wears(colour)` (39-44): true if any **component** part has a texture for that colour. Props (hats, glasses) never
  count, so a hat cannot carry the crew colour without a code change
- `Choose` (255-298): style looks (259) -> female chance (261-262) -> keep looks of that gender that wear the colour
  (265); none: try the other gender (266); still none: return null, never dress out of colour (267) -> **uniform rule
  (268): if any fitting look is a uniform, drop every non-uniform look** -> pick by `Pick(seed, 11, n)` (269) -> trousers
  and shoes from `neutral[g]` (277-278), under-layer (280), hair (284), tint (285), face mix (287-290), extras (291),
  short hair under hats (293-295), faces (303-322)
- `ChooseExtras` (198-231): leader pieces replace style pieces per slot; `only` needs a matching under-layer (tie only
  with a shirt); `tops` limits a piece to listed tops (chains only on open collars); each piece rolls its chance; a
  coloured piece lacking the colour is skipped unless it has a fallback. Slots (66-68): hat = prop 0, glasses = prop 1,
  watch = prop 6, neck = component 7, mask = component 1
- Guards: `Wardrobe.ForGuard` seed `g.Id*977+13`, gender from `g.Model`, lead=false (Wardrobe.cs:99-104). Hangout
  crews: `PlayerDressing(g.Seed+k*131)` (Hangouts.cs:179, 331-335)
- Style saved in `EmpireState.CrewStyle` ("crewStyle", Order 41, EmpireState.cs:65); `CrewColors.Styles =
  {Street, Smart, Biker, Mixed}` (CrewColors.cs:52); `StyleKey` -> "player_"+lower, unknown -> Street (65); Office row
  is a one-choice `NativeListItem` (OfficeMenu.cs:702-704); lang keys `data.styles.*`
- Re-dress happens when the key `PlayerColour()+"/"+PlayerStyle()` changes (Streamer.cs:369-372, 389; Escorts.cs:108,
  186); rank/front changes don't re-dress until the guard re-appears
- outfits.json styles: CK 2, IR 2, VS 2, player_street 6, player_smart 8, player_biker 10, player_mixed 24 (no uniform).
  player_street/smart/biker each start with copies of the CK/VS/IR uniforms (build_extras.py:198-202)
- Uniform colour coverage: CK hoodie 384/407 = 13 colours (the data also has Cyan 15, Lime Green 21, Maroon 6 unused);
  IR 424/452 = 10; VS fixed black jacket 140/137 with coloured trousers (m 27: 9 colours, f 23: 8)
- Other player looks use 26-texture tops 499/538, 510/550, 405/428/429/458, 423/451: all 19 colours
- Tests: every style x 19 colours x both genders gets a look (tests/FrontTests.cs:286-294); uniform behaviour
  (306-308, 339-341); stable per seed (342); self-check pruning (296-299, 335-337); "no red beanie" (333-334)

### The builder
- `tools/OutfitBuilder/build_extras.py <clothes folder>` reads the v-clothingnames JSON (downloads missing files from
  raw.githubusercontent.com/root-cause/v-clothingnames/master/), patches `src/Content/outfits.json` in place (extras,
  hair, hatHair, uniforms, VS rebuild, per-crew legs/shoes). Run on a copy with the local data: output is identical to
  the shipped outfits.json (reproducible)
- The base style looks came from an older `make_outfits.py` whose input (a research JSON with `tops` and
  `coloured_legs`) is gone: new base looks must be added by extending build_extras.py (or editing the JSON)
- No upstream file for component 9 (body armour), 5 (bags) or 10 (decals)

### Colour mapping (26-colour shop palette -> 19 crew colours, as shipped)
white = Ice 3, red = Scarlet 8, orange 9, yellow = Lemon 11, green = Emerald 19, teal 14, lightblue 16, blue = Royal
Blue 12, purple 24, pink = Hot Pink 7, black 0, grey = Gray 2, forest = Dark Green 18, burgundy 6, gold = Amber 10,
brightblue = Blue 13, cyan 15, lime 21, lavender 23

### Everything that covers all 19 colours (whole data scanned)
| Kind | Male | Female |
|---|---|---|
| Tops (11) | Revere Collar 405, 428 (torso 198); Cardigan 423 (24/26); Baseball Jacket 499, 500; Fleece Gilet 510 (torso 4) | Revere 429 (0), 458 (129); Cardigan 451; Baseball 538, 539; Gilet 550; Mini Dress 416 (11); Sun Dress 433 (4); Corset 487 (4); Dotted Tank 575 (11); Romper 583 (11) |
| Legs (4) | Snap Joggers 173 | Snap Joggers 185; Above Knee 159 |
| Shoes (6) | Ugglies 114/115, Low Canvas 116, Designer Lace-Up 128, Cloth Clogs 139 | 118/119, 120, 132, 146 |
| Winter Boots (6) | 140/141 (21 of 26 names follow the palette; slot 6 Fuchsia, 0 Mono, 13 Cobalt) | 147/148 |
| Hats (prop 0) | Trucker Forwards 181, Trucker Backwards 182, Wool Beanie 183 | 180, 181, 182 |
| Flat Cap (prop 0) | 169 (slots 0-2 Ice/Ash/Mono: black/grey mapping unconfirmed) | 168 |
No undershirt (8), tie (7), mask (1) or tactical/suit/work item has the full palette.

### Candidate pieces per new style (component/drawable, torso in brackets)
**Tactical** (none covers more than ~10 colours)
- Male tops: Combat Top 49 (Black, Gray, Charcoal, Tan, Forest; 4); Combat Sweater 50 (4); Combat Shirt 220 (26 tex,
  mostly camo; 4); Tactical Blouson 244 (~10 crew colours; 14); Tactical Sleeveless 247 (114); Tactical Midlength 248
  (6); Closed/Open Field 232/233 (14); Armored Shirt 324 (4); Black Low Level Armor 327 (113); Utility Bomber 122 (9
  colours; 4)
- Female tops: 42 (3), 43 (3), 230 (3), Blouson 252 (5), Sleeveless 255 (131), Midlength 256 (9), Field 242/243 (6),
  Armored Shirt 336 (3), Low Level Armor 342 (130)
- Legs: Combat Pants m31/f30; Knee Pad Cargos m124/f130; Guarded Cargos m125/f131; Cargo m9, m15/f11
- Boots: Black Tactical Boots m25/f25; Tactical Boots m62/63, f65/66; Plated Boots m85/86, f89/90; female Combat Boots f7
- Gloves (component 3, e.g. Fingerless m52-62, 118, 125, f59-64): which glove drawable matches which arm torso is not
  in the data (unconfirmed)
- Plate carriers (component 9): not in the data; the mod never sets component 9
**Suits** (jackets mostly neutral)
- Male: Long Suit 140 (15 tex; 4; VS uses Black 6); Double Suit 119; Suit Vest 120; Boating Blazer 183. Female: Long
  Suit 137; Fitted Tux 57/58; Blazer 25; Fitted Vest 334 (25 tex; 14)
- Legs: Suit Pants m24/25, f37 (Black, Gray, Navy, Teal, Red, White, Brown); Chinos m27 (9 colours); f23; Slacks f133
- Shoes: Oxfords m10/18/20/40, Wingtips m23; Heels f20/42, Smart Oxfords f109
- Ties (component 7): male Tie 10, Skinny 12, 24-29 in about 11 crew colours (missing teal, lightblue, pink, burgundy,
  cyan, lime, lavender); Loose Bow Tie 132 similar; female Skinny Tie 21/27 (White/Gray/Black), 20/22/26/28 (~9)
**Workwear** (thin)
- No hi-vis, hard hat, coverall or jumpsuit in the named data (156 male / 168 female tops unnamed)
- Tops: Work Shirt m123 (0) / f119 (14) White/Navy/Black; Chore m388/390, f409/411; Green Work Jacket m124; Check Shirt
  m14 (no torso entry); Utility Bomber m122
- Legs: Work Pants m7 (16 tex), no female Work Pants; Overalls m89/f92; Denim Overalls m90/f93. Shoes: Work Boots m12;
  no female work boots found
**Club**
- The 26-palette tops already cover it (Revere Collar etc.; women: Mini Dress, Sun Dress, Dotted Tank, Corset, Romper)
- Others: Satin Jacket m153/f150 (7 colours); Smoking Jacket m108/f99; Leather Bomber m379/381, f397/399; Silk Bomber
  m150/f147; Blouse f404; Cocktail Dress f323
- Chains (component 7): male Gold/Silver/Bronze Chain 1, 2; Gold/Platinum 74-86. Female: no "Gold Chain" by that name
  (why female chain lists are empty today); equivalents Gold/Silver Necklace 7, Curb/Belcher chains 53-56

### Accent pieces that could carry the crew colour
- Components (count for `Wears` today): Snap Joggers, 26-palette shoes, Winter Boots, 26-palette tops, ties (~11)
- Props (don't count without a code change): Wool Beanie and Trucker caps (19), Flat Cap (~17), Low Beanie m120 (8),
  Bandana hat m14 (7); masks: Face Bandana 51 (5), Knit Balaclava 57 (10)
- The existing beanie extra maps only 13 of its 26 textures because `COLOUR_WORDS` (build_extras.py:24-30) lacks Ice,
  Scarlet, Lemon, Emerald, Hot Pink and Amber

### Enhanced
- Pieces are validated in game: `Wardrobe.SelfCheck` (Wardrobe.cs:68-76) -> `OutfitRules.Prune` (127-162),
  `PruneExtras` (167-193), `Whole` (151-157, swap 118-127), `Set` (194-203); props via
  `GET_NUMBER_OF_PED_PROP_DRAWABLE/TEXTURE_VARIATIONS` (`PropValid`, 186-192)
- Data is from Legacy build v3889; the 26-palette family already ships and works, but every new piece on Enhanced is
  only proven by the start-up log line "Outfit check ... dropped" (in-game check)
- Wardrobe Lineup dev tool (WardrobeLineup.cs:25-36) shows rival rows plus only the current player style

### Verdicts
| Feature | Verdict |
|---|---|
| Matching or Varied | Definitely doable: skip Outfits.cs:268 when Varied; one saved setting |
| Several styles | Doable: pick the style from the guard seed, then Choose; stable while the ticked set doesn't change; needs a new list field (keep CrewStyle for old versions) and checkbox rows |
| By rank / by front | Doable: `g.Rank` (EmpireState.cs:150; Rules.Rank Recruit/Soldier/Veteran/Lieutenant, Rules.cs:9), `g.Front` (158); front type from id prefix; shows on next appearance; Lieutenants can get lead=true extras |
| Accessory variety | Doable: palette words in COLOUR_WORDS, trucker caps, female chains by real names; update the "no red beanie" test |
| Club style | Certain, 19 colours both genders |
| Tactical style | Doable with the hat-counts-as-colour change |
| Suits, Workwear | Only as neutral styles with partial colour; left out of 3.5 |

---

## C. Crew rides

- Your crew has no CrewDef: hangout cars are hard-coded `{washington, schafter2, primo2, baller3}` picked at random,
  style not used (Hangouts.cs:316-322); rival hangouts use `crew.RidesFor(min(1, TierFor(grudge, heat)))` (323-328)
- A car is rolled for Cruise groups or HangOut with car (35%), only if `CanSpawnVehicle` (Hangouts.cs:160-162;
  HangoutRules.cs:24); paint = custom RGB from the crew colour (primary full, secondary /3) (344, 354-356); plate
  `MakePlate(0, "FR")` for yours (353); cruise seats trimmed to `PassengerCapacity+1` (365, 370, 388); group sizes
  Cruise 2-4, HangOut 1-3, Walk 1-2 (HangoutRules.cs:78-87); max 2-3 groups (HangoutRules.cs:56)
- Rival lists: crews.json `vehicles` + `vehicleSeats` and `vehicleTiers[3]{vehicles[2], seats[2]}` (Crews.cs:41-46,
  218-221); `SeatsOf` (90-104), `ConvoyPlan` (56-75, MaxConvoy 6); spawn clamps to `PassengerCapacity+1`
  (LiveDefense.cs:270, Streamer.cs:628, Hangouts.cs:365)
  - CK: manana/emperor, primo2/tornado5, dominator/buccaneer2 (2 seats)
  - IR: daemon/hexer, zombieb/daemon2, nightblade/gargoyle (all 2-seat bikes)
  - VS: washington/schafter2, cognoscenti/baller3, cognoscenti2/schafter5
- No `IsVehicle` check in game code (only DevTools.cs:175); invalid model -> skipped in the load wait, then
  CreateVehicle (returns null -> Walk; unconfirmed)
- CrewCall: team up to 3 (EscortRules.cs:45), seats Driver, 0, 1 (CrewCall.cs:147), **no seat check** (139-162); on a
  2-seat model the 3rd guard is left standing (most likely; unconfirmed); invalid model -> call cancelled after the load
  timeout
- Proposed per-style lists, all names in vehicles.json (seats include the driver; DLC models already proven in SP by
  the mod's current rides):

| Style | Hangouts | Call in the Crew (4+ seats) |
|---|---|---|
| Biker | daemon 2, hexer 2, bagger 2, avarus 2 (mpbiker), wolfsbane 2 (mpbiker) | granger 8, mesa 4 |
| Smart | washington 4, schafter2 4, tailgater 4, oracle2 4 | same |
| Suits (if ever) | cognoscenti 4, schafter3 4, superd 4, baller3 4, cavalcade2 4 | same |
| Street | emperor 4, primo 4, tornado 4, manana 4, buffalo 4 | same |
| Workwear (if ever) | speedo 4, burrito3 4, minivan 4, bison 6 | same |
| Tactical | granger 8, mesa 4, dubsta2 4, baller5 4 (armoured), xls2 4 (armoured) | same |
| Club | sultan 4, buffalo2 4, kuruma 4, banshee 2, carbonizzare 2, comet2 2, ninef 2 | sultan, buffalo2, kuruma, schafter3 |
| Mixed | all | all 4-seat lists |

- Avoid: gburrito/gburrito2 (gang van), fbi/fbi2/sheriff2 (emergency), sovereign (1 seat); buccaneer, voodoo2,
  sabregt, vigero are 2 seats; dominator shows 4 seats in the data (check in game); rumpo/pony liveries may hide paint
  (unconfirmed)
- Budget: one car per group/call as today; Registry MaxVehicles 8 (Registry.cs:12, 20)
- Where: `PickCar` in Hangouts.cs (320-321) and `CarModel` const in CrewCall.cs (19, used at 68); put the table in a
  pure file with tests (every style has a model; every crew-call model has >= 4 seats); add `IsVehicle` checks

---

## D. Rival crews fight their own way

### Live convoy (src/Attacks/LiveDefense.cs)
| Step | Where | What |
|---|---|---|
| Start | 107-142 | ride tier `CrewDef.TierFor(grudge, heat)` (124); `crew.ConvoyPlan(attack.Squad, tier)` (125); ped models from `Wardrobe.ForCrew` else `crew.Models` (129-135) |
| Spawn point | 170-200 | front `ConvoySpawns` or a road 300-520 m from the door, away from you |
| SpawnConvoy | 246-314 | cars 9 m apart in a line (257); 2000 health, no one-shot explosion (266-267); seats `min(SeatsOf, PassengerCapacity+1)` (270); seat 0 driver (281) |
| Weapons | 284-296 | leader `LeaderWeapon()`; others `WeaponFor(front.Number*31+placed, tier, grudge)`; max one explosive per squad (`ExplosiveFor`) |
| Aim/armour | 297-299 | accuracy `20 + SoldierPower`; armour 100 leader, `SoldierPower*2` others; health `Stats.CrewHealth` |
| Combat | 301-304 | BlockPermanentEvents false, attributes 0 (cover) and 5 (always fight), flee off; attribute 2 (drive-bys) never set |
| Drive in | 309-310 | only the driver: `DriveTo(v, door, 15f, 22f, Rushed)`; passengers have no task |
| Arrival | 323-353 | unload within 30 m (ArriveRange), stuck 8 s, or 90 s (MaxDriveMs, :41); `ClearAll` then `LeaveVehicle` |
| Push | 356-373 | every 4 s: on foot > 45 m -> GoTo door; closer -> FightAgainstHatedTargets(80) |
| Morale | 430-476 | leader runs below 30% strength; badly hurt run; squad breaks when outnumbered 2:1 (`StreamRules.Rout`); subtitle "attack.live.breaking" |
| Police | 41, 284, 502-513 | `PoliceAfterMs = 90000`; `CREATE_INCIDENT_WITH_ENTITY(1, attacker, 3, 0, out id, 0, 0)`, deleted at 568/688; INI PoliceRespond (Config.cs:70, 148) |

### Crew data today (crews.json, Crews.cs:24-169)
| Field | Dead Kings | Hellfire MC | Vinewood Elite |
|---|---|---|---|
| soldierPower | 12 | 16 | 14 |
| live accuracy / armour | 32 / 24 | 36 / 32 | 34 / 28 |
| aggression | 2.0 | 0.5 | 1.0 |
| weapons | pistol, microsmg | pistol, sawnoffshotgun | combatpistol, smg |
| heavyWeapons | sawnoffshotgun, assaultrifle | pumpshotgun, assaultrifle | carbinerifle |
| leader gun | assaultrifle | assaultrifle | carbinerifle |
| explosives | grenade, molotov | molotov, pipebomb | grenadelauncher, rpg |
- Already different: IR on 2-seat bikes (tests/AttackTests.cs:89, 149); VS targets your weakest front
  (Attacks.cs:160) and its fights hold 1 min less (175). No per-crew squad size, speed, spacing or police timing
- Today Hellfire MC has the best live aim/armour and Dead Kings the worst (reverse of the planned feel)

### Off-screen attacks and the simulator
- Strength `A = (n*SoldierPower + leaderBonus) * ruthless 1.2 * (1 + grudge/400)` (Rules.cs:135-140); squad
  `n = min(9, manpower, (tier0 ? 1 : 2) + tier + grudge/40 + bonus)` (149-153); win chance `D²/(D²+A²)` clamped 5-95%
  (126-132); attackers lost from squad size (188-190); Plan uses `def.SoldierPower` (Attacks.cs:192, 199), Resolve uses
  attack.Strength/Squad (258)
- SoldierPower also drives raid defence (Raids.cs:48), the Office estimate (OfficeMenu.cs:251) and live aim/armour:
  add new fields (squad offset, strength factor, armour, heavy-share multiplier, drive speed, spacing, police delay)
  instead. Apply squad offset/strength factor in `Attacks.Plan` (191-199) and the abort recompute (Director.cs:259)
- The sim calls the real Plan/Resolve (Program.cs:155, 177) but has no per-crew breakdown (Stats 27-38, Report 345-384
  need crew counters); live fights in the sim are a flat LiveWinBoost (163-169): drive-bys, speed and police delay
  can't be simulated
- Tests pinning current values: tests/AttackTests.cs:88-91, 149-163; RulesTests.cs:80-95

### Guns
- Names parsed by `Streamer.CrewWeapon` (Streamer.cs:908-912) against `WeaponHash`, unknown -> Pistol. `HeavyShare` is
  one formula for all crews (Crews.cs:122-125): needs a per-crew multiplier. More names exist in WeaponHash
  (SNSPistol, VintagePistol, MachinePistol, MiniSMG, CombatPDW, AssaultSMG, SpecialCarbine, AdvancedRifle, BullpupRifle,
  HeavyPistol...); DLC guns on both editions unconfirmed

### Verdicts
| Behaviour | Verdict / in-game tuning |
|---|---|
| CK +1 attacker | Doable (squad offset in Plan); seats fit (CK tier 2 = 4+2+4); sim strength factor to keep defended % |
| CK lighter guns | Doable (heavy-share multiplier or json lists) |
| CK drive-by on approach | Doable with limits: TASK_DRIVE_BY on passengers only (seat > 0) inside the seat loop (271-308) plus attribute 2, started when the car is within ~60-80 m (UpdateDriving 326-339); unload already clears tasks; never on the driver. In-game: does it fire, which guns work from cars, do they target guards, do they bail early |
| IR bike pack | Spacing per crew (fixed 9 m at 257); in-game: crashes, narrow roads |
| IR fastest | Speed per crew (fixed 22 at 310); bike pathing in-game |
| IR less armour | New armour field (armour is SoldierPower*2 today) |
| VS -1 attacker | Squad offset with a floor of 1 |
| VS best guns/armour | Heavy share, json, armour field |
| VS later police | Per-crew delay at :41/:284 (e.g. 150 s); live only; doesn't delay police from your own wanted level |

---

## E. Turncoats

- Offers: `EmpireState.Offers` + `OffersDay` (EmpireState.cs:30-31); `RefreshOffers` **clears** and rolls
  `RecruitsPerDay = 4` (Empire.cs:112-124, Economy.cs:58) at 06:00 or later when `OffersDay != Day` (Main.cs:920-924)
- Price `OfferPrice` = `Economy.HirePrice(trait, overall)` (x1.25 a day after killing your own) (Empire.cs:126-130);
  formula base $150-$300 x (0.4 + overall/40), rounded to $25, min $150 (Economy.cs:76-101); `Hire()` checks cash,
  70-guard roster, 6-guard reserve (Empire.cs:143-158)
- Hire page rows (OfficeMenu.cs:640-656), recruit detail (1257-1269), section badge (447); names via `NameTaken`,
  `NewGuard(rng)` private to Empire (587-600)
- GuardState fields Order 0-22 (EmpireState.cs:140-180); none can hold a "used to run with" note (FellAt is the
  memorial line): add `FromCrew` (crew id, Order 23); old saves read null
- Model trap: `Nemesis.RefreshModels` replaces guard models not in models.json guard lists (Nemesis.cs:56-66): a
  turncoat must get a guard model via NewGuard
- `LiveDefense.Result` (27-36) has Finished, DefendersWon, AttackersLost, AttackersLeft, LeaderKilled, LeaderEscaped,
  KillsByGuard: no fled count, no crew id; fled tracked privately in `_fleeing` (87); add `AttackersFled` in `Finish()`
  (535-543)
- Hook: `Director.FinishLiveResolved` (279-317) has e, a (a.Crew), cs, won, r, _rng(): queue when won && r.Finished &&
  fled > 0. Skip aborted fights and auto-resolve
- Pending slot needed because RefreshOffers wipes the list: e.g. `EmpireState.Turncoat` (GuardState, Order 49), appended
  at the refresh; at most one waiting
- Grudge: `Nemesis.AddGrudge` clamps 0-100 (Nemesis.cs:130-133); constants TakeFront 12, KillBoss 30, KillLieutenant 15,
  Repelled 8, DailyDecay 8; a held defense already adds +8 (Attacks.cs:293) and cuts manpower (287); turncoat +2 to +4
  fits; band changes are already announced at midnight (Main.cs:800-810)
- Economy: negligible (hires $150-$600, wage $150/day, smallest front $1,000/night). Sim hires from Offers
  (Program.cs:259-264); live fights are a chance roll (162-170)

## F. Cops raid a rival front

- `PickTipOff` (Economy.cs:312-336): 20%, only once you own a front, crew fronts with `WeakUntilDay < Day`, door set,
  not the boss front; sets `WeakUntilDay = Day`
- Midnight order (Main.cs:817-891): Day++ (819), rebuilds, turf moves, Broker rescue, payout, swing line, tip-off
  (861-870)
- 3.4 quirk: the tip-off is only rolled when StreetWord and Midnight texts are allowed (Main.cs:861), so settings change
  the game; the sim always rolls it (Program.cs:234). Fix in 3.5: always roll, gate only the report line
- `WeakUntilDay` effects: `Raids.Soldiers` -> max(1, n-1-tier) floored by the skeleton guard (Raids.cs:26-35), which
  drives raid odds, the Office "short-handed" text (Empire.cs:285-299) and live soldier count (Streamer.cs:448-449).
  Other writers: counter-strike Day+1 (Attacks.cs:310), Broker rescue Day+1 (Empire.cs:381), city reset clears (402)
- Roll after the tip-off and skip fronts with `WeakUntilDay >= Day` (excludes the tip-off front). Limits: a crew already
  at its skeleton guard doesn't get thinner; an extra RNG draw shifts sequences (sim numbers move slightly)
- Sim hook: right after PickTipOff, behind a switch (e.g. FR_NO35COPS); existing tip-off test at tests/FrontTests.cs:115-121

## G. Front perks

- Fronts by kind (id prefix, WorkerRules.cs:34-39; 29 fronts):
  - wash: carwash_handson (the only car wash)
  - repair + wash: autoshop_atomic
  - health: liquor_brewersdrop, liquor_brouge, liquor_robsmurrieta, liquor_robsdelperro, shop_krapea, market_gabriela,
    mall_chamberlain, plaza_arirang, cafe_noodleexchange, cafe_tacolibre, diner_hornys, restaurant_laspada, noodles_sho
  - ammo: depot_fridgit (867.8, -1639.7, 30.2), factory_pisswasser (930.4, -1807.9, 31.3), factory_bagco (764.8, -1355.1, 26.4)
  - none: bar_himen, bar_mirrorpark, bar_singletons, bar_bahamamamas, lounge_eclipse, club_cockatoos, club_hornbills,
    motel_alta, motel_bilingsgate, motel_crownjewels, jewelry_discountjewels
- Coordinates:
  - carwash_handson door 25.20, -1391.98, 28.91 (h 0); posts (22.71,-1390.84), (28.07,-1391.91), (31.66,-1390.38),
    (17.82,-1391.39) at z 30.25. docs/locations_found.md:25,36 gives the FiveM wash point 26.59, -1392.02, 27.36 (about
    1.4 m from the door) and an alt:V anchor 55.7, -1391.3. The door is in the wash bay; the guard posts are on the same
    east-west line, so guards may stand in the car's path (in-game check)
  - autoshop_atomic door 487.00, -1878.30, 26.20 (h 272); posts (491.17,-1879.02), (492.47,-1882.60), (485.67,-1873.51),
    (486.96,-1883.22)
  - No ownerSpot, convoySpawns or bay/parking field for either
- GTA's own car wash scripts (carwash1/carwash2 by name from game knowledge, not in the repo) are not in
  `FreeRoamRules.Blocking` (FreeRoamRules.cs:19-61); if the game's wash takes control, PauseGate returns NoControl
  (PauseGate.cs:52), non-UI jobs skip while paused (Scheduler.cs:87) and NoControl doesn't clear the world (100-104).
  The mod hides the game's car wash map icon at this front (FrontBlips.cs:106-133). In-game check: drive into the game's
  wash with the perk on
- Attack check pattern: `a != null && (a.Phase == AttackPhase.Live || (a.Front == id && a.Phase != AttackPhase.Warning))`
  (Workers.cs:56-57); also `LiveDefense.Active` / `FrontId` (103-104)
- Job: `_scheduler.Add("Perks", ..., 500, ...)` without runWhilePaused; checks WantedLevel == 0, the attack pattern,
  `Empire.PlayerOwns`, a per-front cooldown (Dictionary<string,int> of game time, not saved)
- In-game checks: where a car stops in the Hands On bay; the game's own wash with the perk on; Repair() vs dirt (Wash()
  is called too); health tops up to MaxHealth (200 for the protagonists, to confirm)

---

## H. Other facts from this project's history

- Legend headings Property/Owned Property: confirmed working in Story Mode by the owner (3.4)
- Script Hook V 3889.0 (for 1158.13) loaded on game build 1.0.1158.16 in Nov 2026
- dev-c.com refuses scripted downloads: the owner downloads Script Hook V by hand
- GTA title font (Pricedown/Caps) lacks Turkish Ş Ğ İ ı: banner titles fold them (Lang.BannerTitle); the menu font
  (Chalet) shows them
- "The specified user does not have a valid profile" on every SHVDN DLL = Wine/Proton prefix without a ProfileList key;
  fix `wineboot -u` in the game's prefix (scripthookvdotnet discussion #1414)
- Balance 3.4 vs 3.3: quiet night takes that cut heat made Normal 16 fronts instead of 13 by day 30 (too easy), so night
  takes now only halve the crew's anger; final 3.4 within a few percent of 3.3 everywhere
