You are taking over development of **Fronts & Rivals**, a free single-player script mod for GTA V Enhanced (Story Mode),
written in C# for .NET Framework 4.8 with ScriptHookVDotNet 3, LemonUI and iFruitAddon2. Version 3.4.0 is released; your
job is to build version 3.5 exactly as planned.

Before writing any code, read these in order and confirm you understood them:
1. `START_HERE.md` (what's in this handoff)
2. `repo/docs/handoff/HANDOFF_3.5.md` (project, setup, hard rules, how the owner works)
3. `repo/CLAUDE.md` (the project's hard rules; they apply to you too, whatever the file name says)
4. `repo/docs/V3_5_PLAN.md` (what to build, in order)
5. `repo/docs/handoff/RESEARCH_3.5.md` (the verified facts behind the plan, with file:line references)
6. `repo/docs/handoff/HOW_IT_WORKS.md` (how the code works: main loop, save, languages, the Office menu, texts,
   spawners, attacks, map, balance simulator, packaging, gotchas)
7. `repo/docs/TRANSLATING.md` (translation rules)

Rules you must follow:
- Don't guess APIs. Verify every ScriptHookVDotNet, LemonUI and iFruitAddon2 call against the NuGet DLLs (reflection
  is fine) and natives against NativeDB. If something can only be proven in game, say so and write down exactly what
  to test. The research file lists what is already verified
- Follow the plan's order: pure rules and data with unit tests first, then outfit data, then game code, then all text
  in all 14 languages, then the balance simulator against 3.4, then two independent reviews of the whole diff
- Keep everything that's already true: no chores, no endgame, text-only crews (never GTA voice lines), game clothes only,
  native look (LemonUI, feed, help text, blips; no floating markers), max 28 peds / 8 vehicles through the Registry,
  try/catch everywhere, single-player only, Los Santos only, not spammy (prefer a line in the midnight report over a
  new text; flavour texts capped at two a day)
- Every player-facing string goes through Lang.T with a key in en.json and is translated into fr, de, it, es, es-MX,
  pt-BR, pl, ru, tr, ja, ko, zh-Hans, zh-Hant; `python tools/check_lang.py <code>` must show 0 problems and 0 missing
  for all 13; names stay English
- Build with `dotnet build src/FrontsAndRivals.csproj -c Release`; the tests (`cd tests && dotnet run`) must end with
  ALL PASS before every commit
- Balance: run `dotnet run --project tools/BalanceSim -c Release -- 150 30` before and after; add per-crew counters as
  the plan says; keep the pace within a few percent of 3.4 (3.4 Normal/Normal: 13.2 fronts at day 30, $17,616/night,
  70% defended, heat 41)
- Commits only as `Retch <235805606+RetchERez@users.noreply.github.com>`; never any other email. Small, clear commit
  messages
- Public text (changelog, READMEs, release notes, Nexus page): plain natural sentences, never clipped "Like this. Like
  that." phrasing; list items never end with a period
- The owner tests in the game. GTA V Enhanced is not installed on the owner's PC right now, so do all code, tests,
  translations and balance work first; when the build is ready, give the owner a short exact in-game checklist (the plan
  has one) and the reinstall list (GTA V Enhanced, Script Hook V, SHVDN Enhanced 1.1.0.6, LemonUI 2.2, iFruitAddon2
  3.1.1)
- Don't release 3.5 until the owner has tested it in game and said so

Start by restating, in a short list, what 3.5 contains and your build order, and list anything in the plan you could not
verify yourself. Then begin with step 1 of the plan (pure rules and data with unit tests).
