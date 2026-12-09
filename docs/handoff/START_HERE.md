# Fronts & Rivals: handoff package

Everything needed to continue the mod: the full source, its full git history, the released 3.4.0 build, the 3.5 plan,
the research behind it, and the data the research used.

## What's in this zip

| Path | What it is |
|---|---|
| `START_HERE.md` | This file |
| `ANTIGRAVITY_PROMPT.md` | The prompt to paste into the agent to start |
| `repo/` | The whole project at the latest commit on main (source, tests, tools, docs, data, translations) |
| `FrontsAndRivals.bundle` | The full git history; restore with `git clone FrontsAndRivals.bundle FrontsAndRivals`, then `git remote set-url origin https://github.com/RetchERez/GTAV_FrontsAndRivals.git` |
| `release/FrontsAndRivals-3.4.0.zip` | The released 3.4.0 mod, exactly as on GitHub |
| `research_data/clothes/` | root-cause v-clothingnames + v-besttorso JSON (game build v3889), input for tools/OutfitBuilder/build_extras.py |
| `research_data/dl/` | DurtyFree vehicles.json and other downloads used to verify vehicle names and seats |
| `research_data/research35/` | Scratch scripts and extra clothing files from the 3.5 outfit research |

## Read in this order
1. `repo/docs/handoff/HANDOFF_3.5.md`: the project, setup, rules and how the owner works
2. `repo/CLAUDE.md`: the hard rules
3. `repo/docs/V3_5_PLAN.md`: what to build next
4. `repo/docs/handoff/RESEARCH_3.5.md`: verified facts for the plan
5. `repo/docs/handoff/HOW_IT_WORKS.md`: how the code works, including the Office menu
6. `repo/CHANGELOG.md`, `repo/README.md`: what the mod does today

## Quick start
```
git clone FrontsAndRivals.bundle FrontsAndRivals      (or use repo/ directly)
cd FrontsAndRivals
dotnet build src/FrontsAndRivals.csproj -c Release
cd tests && dotnet run                                  (must end with ALL PASS)
```
Requires the .NET SDK 8 or newer on Windows, and Python 3 for the translation checker and the outfit builder.
