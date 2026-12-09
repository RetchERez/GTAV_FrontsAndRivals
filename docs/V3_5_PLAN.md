# Fronts & Rivals 3.5 plan

Only what is known to be possible from the current code and data (checked 2026-12-09). No outfit editor: the outfit data is stored
as whole outfits, not a piece catalog, so an editor is a separate, riskier project for later.

Rules that stay: no chores, no endgame, text-only crews, game clothes only, Los Santos only, 28 people / 8 vehicles,
native look, every new line in all 14 languages, pop-ups capped, balance checked in tools/BalanceSim against 3.4,
two independent code reviews before the in-game test.

## 1. New crew styles: Tactical, Suits, Workwear, Club

- Four more choices in Office > Settings > Crew Style, next to Street, Smart, Biker and Mixed
- Built with tools/OutfitBuilder from the same clothing data (root-cause v-clothingnames + v-besttorso), men and women
- Colour: today's styles use pieces the game sells in every crew colour. Tactical gear and suits mostly come only in
  black, grey or khaki, so in these styles your colour comes from one accent piece (cap, bandana, shirt or tie)
- Outfit check stays: anything a player's game doesn't have is skipped
- Needs a look in game: the Wardrobe Lineup dev tool shows every new style in one row

## 2. Dress by rank

- New Office setting "Dress by Rank" (INI DressByRank, off by default)
- On: Recruits and Soldiers wear your chosen style, Veterans wear Tactical, Lieutenants wear Suits
- Each guard keeps the same look every time (seeded by guard id, as now)
- A promotion changes the outfit the next time the guard appears

## 3. Your crew's rides

- Your crew's cars match your style: Biker = motorbikes, Smart and Suits = sedans and SUVs, Street and Workwear =
  street cars and vans, Tactical = SUVs, Club = sports cars, Mixed = any of them
- Used by your hangout crews and by Call in the Crew (Call in the Crew needs four seats, so for Biker style it uses
  an SUV instead of bikes)
- Painted in your crew colour, as today

## 4. Rival crews fight their own way

Same attack system, different feel per crew:
- Dead Kings: more people, lighter guns; sometimes open fire from the car as they pull up before getting out
- Hellfire MC: arrive on bikes in a pack, fastest to arrive, a little less armour
- Vinewood Elite: one fewer attacker, best guns and armour, and police take longer to show up at their fights
- Balance: tuned in the simulator so each crew's attacks are held about as often as now on every difficulty
- Needs a look in game: Force Attack in the dev menu, once per crew

## 5. Turncoats

- When attackers at your front break and run (the existing morale rule), now and then one of them surrenders
- They turn up the next morning on the Hire page as a cheap recruit with a note: "Used to run with the Dead Kings"
- About one defense in five that ends with a crew breaking; never more than one waiting at a time
- Shown only on the Hire page: no pop-up
- Their old crew gets a little angrier (they lost a man to you)

## 6. Cops raid a rival front

- Some nights the midnight report says police hit a crew front: "Cops raided the Dead Kings at the Taco Libre last night"
- That front is short on people the next day (the same rule as tip-offs)
- About one night in eight; shares the midnight report, never its own text
- Never the front a tip-off already named that night

## 7. Front perks (no bars, clubs or lounges)

- Your car wash: stop your car at it and it's washed, on the house
- Your Atomic auto shop: stop your car at it and it's repaired and washed
- Your liquor stores, shops and food places: walk up to the door and your health is topped up
- One short feed line when it happens; each perk once every few minutes per front
- Not during an attack on that front, not while you're wanted, not in a mission (the mod pauses then anyway)
- INI FrontPerks (on by default) and an Office switch
- Needs a look in game: the stopping distance at each car wash

## Testing plan

1. Unit tests for every new rule, balance simulator against 3.4, language checker for all 13 translations
2. Two independent code reviews, fixes, then install with dev tools on
3. In game: Wardrobe Lineup (styles), Dress by Rank on, Force Attack once per crew, a defense that ends in a rout
   (turncoat), a midnight (cops raid line), each perk once
4. Fix what the look turns up, then release

## Later, not in 3.5

- Outfit editor (needs a new piece catalog; riskier)
- Vendetta ambushes and three-way takeovers (need more driving and fight tuning)
- Michael and Trevor mission-start markers (needs one dev session in game)
- Legacy edition test
