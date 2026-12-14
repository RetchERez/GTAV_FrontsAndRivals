// Fronts & Rivals: Office menu — Overview, History, Messages, Settings, Crew Styles, Gameplay, How It Works & Confirmations.
using System;
using System.Collections.Generic;
using GTA;
using LemonUI.Menus;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using FrontsAndRivals.Spawn;

namespace FrontsAndRivals.UI
{
    public sealed partial class OfficeMenu
    {
        private void ListOverview(Empire e)
        {
            SetTitles(_list, Lang.T("office.overview.title"), Lang.T("office.overview.subtitle"));
            int income = e.DailyIncome(), wages = e.DailyWages();
            int injured = 0, fallen = 0;
            foreach (GuardState g in e.State.Guards)
            {
                if (g.Status == GuardStatus.Injured) injured++;
                if (g.Status == GuardStatus.Dead) fallen++;
            }
            AddListRow(Info(Lang.T("office.overview.income.title"), Lang.T("office.overview.income.desc"), Money(income)), null, false);
            AddListRow(Info(Lang.T("office.overview.wages.title"), Lang.T("office.overview.wages.desc", "n", Economy.FreePayroll,
                "factor", Economy.PayrollFactor(e.LivingCount()).ToString("0.00")), Money(wages)), null, false);
            AddListRow(Info(Lang.T("office.overview.net.title"), Lang.T("office.overview.net.desc"), Money(income - wages)), null, false);
            AddListRow(Info(Lang.T("office.overview.week.title"), Lang.T("office.overview.week.desc"), Money((income - wages) * 7L)), null, false);
            AddListRow(Info(Lang.T("office.overview.lastMidnight.title"), Lang.T("office.overview.lastMidnight.desc"), Money(e.State.LastNet)), null, false);
            AddListRow(Info(Lang.T("office.overview.frontsHeld.title"), Lang.T("office.overview.frontsHeld.desc"), Lang.T("office.ofTotal", "n", e.OwnedCount(), "total", _content.Fronts.Count)), null, false);
            int held = e.OwnedCount();
            int heatNow = e.State.Heat;
            string heat = Lang.T("office.overview.heat.desc")
                + (_config.EmpirePressure ? " " + HeatDetail(held) : "");
            NativeItem heatRow = Info(Lang.T("office.overview.heat.title"), heat, Rules.Heat.Label(heatNow));
            heatRow.Panel = new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.heat"), heatNow));
            AddListRow(heatRow, null, false);
            AddListRow(Info(Lang.T("office.guards.title"), Lang.T("office.overview.guards.desc"), e.LivingCount() + (injured > 0 ? Lang.T("list.sep") + Lang.T("office.badge.hurt", "n", injured) : "")), null, false);
            if (fallen > 0) AddListRow(Info(Lang.T("office.overview.fallen.title"), Lang.T("office.overview.fallen.desc"), fallen.ToString()), null, false);
            AddHistory(e);
        }

        /// <summary>History at the bottom of the Overview: read-only rows, each shown only once it has something to say.
        /// Nothing here is ever announced.</summary>
        private void AddHistory(Empire e)
        {
            HistoryState h = e.State.History ?? new HistoryState();
            AddListRow(Info(Lang.T("office.history.days.title"), Lang.T("office.history.days.desc"), (e.State.Day + 1).ToString()), null, false);
            if (h.Taken > 0) AddListRow(Info(Lang.T("office.history.taken.title"), Lang.T("office.history.taken.desc"), h.Taken.ToString()), null, false);
            if (h.Defended > 0) AddListRow(Info(Lang.T("office.history.defended.title"), Lang.T("office.history.defended.desc"), h.Defended.ToString()), null, false);
            if (h.Lost > 0) AddListRow(Info(Lang.T("office.history.lost.title"), Lang.T("office.history.lost.desc"), h.Lost.ToString()), null, false);
            if (h.Bosses > 0) AddListRow(Info(Lang.T("office.history.bosses.title"), Lang.T("office.history.bosses.desc"), h.Bosses.ToString()), null, false);
            FrontDef oldest = null; int oldestDays = -1;
            foreach (FrontDef d in _content.Fronts)
            {
                if (!e.PlayerOwns(d.Id)) continue;
                FrontState fs = e.Find(d.Id);
                int days = fs != null ? e.State.Day - fs.HeldSinceDay : 0;
                if (days > oldestDays) { oldestDays = days; oldest = d; }
            }
            if (oldest != null && oldestDays > 0)
                AddListRow(Info(Lang.T("office.history.longest.title"), Lang.T("office.history.longest.desc", "front", Paint.FrontFull(oldest)), Lang.Plural("office.history.daysBadge", oldestDays)), null, false);
            GuardState best = null;
            foreach (GuardState g in e.State.Guards)
                if (g.Status != GuardStatus.Dead && (best == null || g.Rank > best.Rank || (g.Rank == best.Rank && g.Xp > best.Xp))) best = g;
            if (best != null && best.Xp > 0)
                AddListRow(Info(Lang.T("office.history.best.title"), Lang.T("office.history.best.desc", "guard", Paint.Guard(best.FullName), "rank", Economy.RankName((Rank)best.Rank)), best.ShortName), null, false);
        }

        private static string HeatDetail(int held)
        {
            double f = Rules.Attacks.PressureCooldownFactor(held);
            int bonus = Rules.Attacks.PressureSquadBonus(held);
            if (f >= 1.0 && bonus == 0) return Lang.T("office.heat.sizeSoon");
            int faster = (int)Math.Round((1.0 / f - 1.0) * 100.0);
            return bonus > 0 ? Lang.Plural("office.heat.sizeBonus", bonus, "pct", faster) : Lang.T("office.heat.size", "pct", faster);
        }

        private void ListMessages()
        {
            SetTitles(_list, Lang.T("office.messages.title"), Lang.T("office.messages.subtitle"));
            List<MessageEntry> log = Messages != null ? Messages() : null;
            if (log == null || log.Count == 0) { AddListRow(Row(Lang.T("office.messages.none.title"), Lang.T("office.messages.none.desc"), ""), null, false); return; }
            foreach (MessageEntry m in log)
                AddListRow(Info(Paint.Plain(m.Subject), Lang.T("office.messages.from", "sender", m.Sender, "message", m.Message), Lang.T("office.messages.when", "day", m.Day + 1, "time", m.When)), null, false);
        }

        private void ListSettings(Empire e)
        {
            SetTitles(_list, Lang.T("office.settings.title"), Lang.T("office.settings.subtitle"));
            // What a new player looks for first, then your crew, the map, messages and sound, and the rare ones last.
            AddListRow(Row(Lang.T("office.help.title"), Lang.T("office.settings.help.desc"), ""), HowItWorks, true);
            AddListRow(Row(Lang.T("office.settings.gameplay.title"), Lang.T("office.settings.gameplay.desc"), Difficulty.Label(e.State.Difficulty)), GameplayPage, true);

            List<CrewColor> mine = CrewColors.Choices(Owners.Player, e.State.CrewColor, null);
            var color = new NativeListItem<string>(Lang.T("office.settings.colour.title"), Lang.T("office.settings.colour.desc"), mine.ConvertAll(c => c.Name).ToArray());
            color.SelectedIndex = Math.Max(0, mine.FindIndex(c => c.Key == CrewColors.Get(e.State.CrewColor).Key));
            color.ItemChanged += (s, a) => Safe("setting", () => { e.State.CrewColor = mine[color.SelectedIndex].Key; Changed(true); });
            AddListRow(color, null, false);

            AddListRow(Row(Lang.T("office.settings.rivalColours.title"), Lang.T("office.settings.rivalColours.desc"), ""), RivalColoursPage, true);
            AddListRow(Row(Lang.T("office.settings.styles.title"), Lang.T("office.settings.styles.desc"), StylesBadge(e)), CrewStylesPage, true);

            string[] turfModes = { Lang.T("office.settings.turfMap.pause"), Lang.T("office.settings.turfMap.radar"), Lang.T("office.settings.turfMap.off") };
            string[] turfKeys = { "map", "radar", "off" };
            var turfMap = new NativeListItem<string>(Lang.T("office.settings.turfMap.title"), Lang.T("office.settings.turfMap.desc"), turfModes);
            turfMap.SelectedIndex = Math.Max(0, Array.IndexOf(turfKeys, e.State.TurfMap ?? "map"));
            turfMap.ItemChanged += (s, a) => Safe("setting", () => { e.State.TurfMap = turfKeys[turfMap.SelectedIndex]; Changed(true); });
            AddListRow(turfMap, null, false);

            var blips = new NativeCheckboxItem(Lang.T("office.settings.blips.title"), Lang.T("office.settings.blips.desc"), !e.State.HideBlips);
            blips.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.HideBlips = !blips.Checked; Changed(true); });
            AddListRow(blips, null, false);

            var route = new NativeCheckboxItem(Lang.T("office.settings.route.title"), Lang.T("office.settings.route.desc"), !e.State.RouteOff);
            route.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.RouteOff = !route.Checked; Changed(true); });
            AddListRow(route, null, false);

            // Saved values stay English keys; only the shown labels come from the language table.
            string[] levels = { "All", "Important", "Minimal" };
            string[] levelLabels = { Lang.T("office.settings.notify.all"), Lang.T("office.settings.notify.important"), Lang.T("office.settings.notify.minimal") };
            var notes = new NativeListItem<string>(Lang.T("office.settings.notify.title"), Lang.T("office.settings.notify.desc"), levelLabels);
            int la = Array.IndexOf(levels, e.State.NotifyLevel ?? _config.NotifyLevel.ToString());
            notes.SelectedIndex = la < 0 ? 0 : la;
            notes.ItemChanged += (s, a) => Safe("setting", () => { e.State.NotifyLevel = levels[notes.SelectedIndex]; Changed(false); });
            AddListRow(notes, null, false);

            var sfx = new NativeCheckboxItem(Lang.T("office.settings.sound.title"), Lang.T("office.settings.sound.desc"), _config.SoundEffects && !e.State.SoundOff);
            sfx.Enabled = _config.SoundEffects;
            sfx.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.SoundOff = !sfx.Checked; Changed(false); if (sfx.Checked) Sounds.Play(Cue.Purchase); });
            AddListRow(sfx, null, false);

            if (LanguageNow != null && LanguageSet != null)
            {
                var codes = new List<string> { "auto" };
                var names = new List<string> { Lang.T("office.settings.language.auto") };
                for (int i = 0; i < Lang.Codes.Length; i++)
                {
                    // Korean, Japanese and Chinese only when the game has their letters (or the INI asks for them anyway).
                    if (!Lang.CanShow(Lang.Codes[i], (int)Game.Language) && !Lang.Codes[i].Equals(LanguageNow(), StringComparison.OrdinalIgnoreCase)) continue;
                    codes.Add(Lang.Codes[i]); names.Add(Lang.Names[i]);
                }
                var lang = new NativeListItem<string>(Lang.T("office.settings.language.title"), Lang.T("office.settings.language.desc"), names.ToArray());
                int li = codes.FindIndex(c => c.Equals(LanguageNow(), StringComparison.OrdinalIgnoreCase));
                lang.SelectedIndex = li < 0 ? 0 : li;
                lang.ItemChanged += (s, a) => Safe("setting", () =>
                {
                    LanguageSet(codes[lang.SelectedIndex]);
                    int keep = _sections.SelectedIndex;
                    BuildSections(); // the Office title and section names in the new language right away
                    if (keep >= 0 && keep < _sections.Items.Count) _sections.SelectedIndex = keep;
                    OnScreen.Feed(Lang.T("office.settings.language.changed", "language", names[lang.SelectedIndex]));
                    Changed(false);
                });
                AddListRow(lang, null, false);
            }

            NativeItem tips = Row(Lang.T("office.settings.tips.title"), Lang.T("office.settings.tips.desc"), "");
            tips.Activated += (s, a) => Safe("tips", () => { Tips.Reset(); Changed(false); OnScreen.Feed(Lang.T("office.settings.tips.done")); });
            AddListRow(tips, null, false);

            if (ResetCity != null)
                AddListRow(Row(Lang.T("office.settings.resetFronts.title"), Lang.T("office.settings.resetFronts.desc"), ""), ConfirmResetFronts, true);

            if (StartOver != null)
                AddListRow(Row(Lang.T("office.settings.newEmpire.title"), Lang.T("office.settings.newEmpire.desc"), ""), ConfirmStartOver, true);

            if (OpenDevTools != null)
            {
                NativeItem dev = Row("Dev Tools", "Testing tools: force an attack, add cash, scout fronts. Shown because DevTools=true.", "");
                Opens(dev);
                dev.Activated += (s, a) => { CloseAll(); OpenDevTools(); };
                AddListRow(dev, null, false);
            }

            NativeItem version = Row(Lang.T("office.settings.version.title"), Lang.T("office.settings.version.desc"), Main.ModVersion);
            version.Enabled = false;
            AddListRow(version, null, false);
        }

        private static string StylesBadge(Empire e)
        {
            List<string> eff = CrewColors.EffectiveStyles(e.State.CrewStyles, e.State.CrewStyle);
            string first = CrewColors.StyleLabel(eff[0]);
            return eff.Count == 1 ? first : Lang.T("office.settings.styles.more", "first", first, "extra", eff.Count - 1);
        }

        private void DetailRivalColours(Empire e)
        {
            SetTitles(_detail, Lang.T("office.settings.rivalColours.title"), Lang.T("office.settings.rivalColours.subtitle"));
            foreach (CrewDef crew in _content.Crews)
            {
                string id = crew.Id;
                List<CrewColor> free = CrewColors.Choices(id, e.State.CrewColor, Wardrobe.ColoursOf(id));
                var row = new NativeListItem<string>(crew.Name, Lang.T("office.settings.rivalColours.pick", "crew", crew.Tagged, "colour", Lang.Lower(CrewColors.Get(CrewColors.UsualFor(id)).Name)), free.ConvertAll(c => c.Name).ToArray());
                row.SelectedIndex = Math.Max(0, free.FindIndex(c => c.Key == CrewColors.ForCrew(id)));
                row.ItemChanged += (s, a) => Safe("setting", () =>
                {
                    if (e.State.RivalColors == null) e.State.RivalColors = new Dictionary<string, string>();
                    e.State.RivalColors[id] = free[row.SelectedIndex].Key;
                    Changed(true);
                });
                _detail.Add(row);
            }
        }

        private void DetailCrewStyles(Empire e)
        {
            SetTitles(_detail, Lang.T("office.settings.styles.title"), Lang.T("office.settings.styles.subtitle"));
            List<string> active = CrewColors.EffectiveStyles(e.State.CrewStyles, e.State.CrewStyle);
            foreach (string styleId in CrewColors.Styles)
            {
                string id = styleId;
                bool ticked = active.Contains(id);
                var cb = new NativeCheckboxItem(CrewColors.StyleLabel(id), Lang.T("office.settings.styles.pickDesc"), ticked);
                cb.CheckboxChanged += (s, a) => Safe("crewStyle", () =>
                {
                    bool changed;
                    List<string> next = CrewColors.ToggleStyle(e.State.CrewStyles, e.State.CrewStyle, id, cb.Checked, out changed);
                    if (!changed && !cb.Checked)
                    {
                        OnScreen.Feed(Lang.T("office.settings.styles.needOne"));
                        _rebuild = true;
                        return;
                    }
                    e.State.CrewStyles = next;
                    e.State.CrewStyle = next[0]; // keep legacy single-style field synced for older versions
                    if (cb.Checked && next.Count > 1) e.State.CrewVaried = true; // a second style only shows on Varied
                    Changed(true);
                });
                _detail.Add(cb);
            }

            string[] lookLabels = { Lang.T("office.settings.crewLook.matching"), Lang.T("office.settings.crewLook.varied") };
            var look = new NativeListItem<string>(Lang.T("office.settings.crewLook.title"), Lang.T("office.settings.crewLook.desc"), lookLabels);
            look.SelectedIndex = e.State.CrewVaried ? 1 : 0;
            look.ItemChanged += (s, a) => Safe("setting", () => { e.State.CrewVaried = look.SelectedIndex == 1; Changed(true); });
            _detail.Add(look);

            var byRank = new NativeCheckboxItem(Lang.T("office.settings.dressByRank.title"), Lang.T("office.settings.dressByRank.desc"), e.State.DressByRank);
            byRank.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.DressByRank = byRank.Checked; Changed(true); });
            _detail.Add(byRank);

            var forFront = new NativeCheckboxItem(Lang.T("office.settings.dressForFront.title"), Lang.T("office.settings.dressForFront.desc"), e.State.DressForFront);
            forFront.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.DressForFront = forFront.Checked; Changed(true); });
            _detail.Add(forFront);
        }

        private void DetailGameplay(Empire e)
        {
            SetTitles(_detail, Lang.T("office.settings.gameplay.title"), Lang.T("office.settings.gameplay.subtitle"));
            string[] freq = { "Off", "Low", "Normal", "High" };
            string[] freqLabels = { Lang.T("office.settings.freq.off"), Lang.T("office.settings.freq.low"), Lang.T("office.settings.freq.normal"), Lang.T("office.settings.freq.high") };

            var diff = new NativeListItem<string>(Lang.T("office.settings.difficulty.title"), Lang.T("office.settings.difficulty.desc"), Difficulty.Labels());
            diff.SelectedIndex = Difficulty.Clamp(e.State.Difficulty) + 2;
            diff.ItemChanged += (s, a) => Safe("setting", () => { e.State.Difficulty = diff.SelectedIndex - 2; Changed(false); });
            _detail.Add(diff);

            var f = new NativeListItem<string>(Lang.T("office.settings.attackFreq.title"), Lang.T("office.settings.attackFreq.desc"), freqLabels);
            int at = Array.IndexOf(freq, e.State.Frequency ?? "Normal");
            f.SelectedIndex = at < 0 ? 2 : at;
            f.ItemChanged += (s, a) => Safe("setting", () => { e.State.Frequency = freq[f.SelectedIndex]; Changed(false); });
            _detail.Add(f);

            string turfAt = e.State.TurfFrequency ?? _config.TurfFrequency.ToString();
            var turf = new NativeListItem<string>(Lang.T("office.settings.turfFreq.title"), Lang.T("office.settings.turfFreq.desc"), freqLabels);
            int ta = Array.IndexOf(freq, turfAt);
            turf.SelectedIndex = ta < 0 ? 2 : ta;
            turf.ItemChanged += (s, a) => Safe("setting", () => { e.State.TurfFrequency = freq[turf.SelectedIndex]; Changed(false); });
            _detail.Add(turf);

            var live = new NativeCheckboxItem(Lang.T("office.settings.live.title"), Lang.T("office.settings.live.desc"), _config.LiveDefense && !e.State.LiveDefenseOff);
            live.Enabled = _config.LiveDefense;
            live.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.LiveDefenseOff = !live.Checked; Changed(false); });
            _detail.Add(live);

            var death = new NativeCheckboxItem(Lang.T("office.settings.death.title"), Lang.T("office.settings.death.desc"), e.PermanentDeath(_config.PermanentDeath));
            death.Enabled = _config.PermanentDeath && !_config.ProtectedMode;
            death.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.GuardsRecover = !death.Checked; Changed(false); });
            _detail.Add(death);

            var perks = new NativeCheckboxItem(Lang.T("office.settings.perks.title"), Lang.T("office.settings.perks.desc"), _config.FrontPerks && !e.State.FrontPerksOff);
            perks.Enabled = _config.FrontPerks;
            perks.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.FrontPerksOff = !perks.Checked; Changed(false); });
            _detail.Add(perks);
        }

        /// <summary>Settings > How It Works: one line per system, so nobody needs the readme to relearn the mod.</summary>
        private void DetailHelp()
        {
            SetTitles(_detail, Lang.T("office.help.title"), Lang.T("office.help.subtitle"));
            string[,] lines =
            {
                { Lang.T("office.help.office.title"), Lang.T("office.help.office.text", "keys", Tips.OfficeKeys(true)) },
                { Lang.T("office.help.taking.title"), Lang.T("office.help.taking.text") },
                { Lang.T("office.help.crew.title"), Lang.T("office.help.crew.text") },
                { Lang.T("office.help.styles.title"), Lang.T("office.help.styles.text") },
                { Lang.T("office.help.perks.title"), Lang.T("office.help.perks.text") },
                { Lang.T("office.help.callAndTurncoats.title"), Lang.T("office.help.callAndTurncoats.text") },
                { Lang.T("office.help.income.title"), Lang.T("office.help.income.text") },
                { Lang.T("office.help.attacks.title"), Lang.T("office.help.attacks.text") },
                { Lang.T("office.help.heat.title"), Lang.T("office.help.heat.text") },
                { Lang.T("office.help.anger.title"), Lang.T("office.help.anger.text") },
                { Lang.T("office.help.warnings.title"), Lang.T("office.help.warnings.text") },
                { Lang.T("office.help.sneaking.title"), Lang.T("office.help.sneaking.text") },
                { Lang.T("office.help.turfMap.title"), Lang.T("office.help.turfMap.text") },
                { Lang.T("office.help.bosses.title"), Lang.T("office.help.bosses.text") },
                { Lang.T("office.help.freeRoam.title"), Lang.T("office.help.freeRoam.text") }
            };
            for (int i = 0; i < lines.GetLength(0); i++) _detail.Add(Info(lines[i, 0], lines[i, 1], ""));
            _detail.SelectedIndex = 0;
        }

        /// <summary>A confirmation page, like the game's own "are you sure" screens: No is highlighted first.</summary>
        private void DetailConfirm(Empire e, bool fronts)
        {
            SetTitles(_detail, fronts ? Lang.T("office.confirm.resetFronts.title") : Lang.T("office.confirm.newEmpire.title"), Lang.T("office.confirm.subtitle"));
            string what = fronts
                ? Lang.T("office.confirm.resetFronts.text", "n", e.OwnedCount(), "resets", e.State.CityResets)
                : Lang.T("office.confirm.newEmpire.text");
            NativeItem no = Row(fronts ? Lang.T("office.confirm.resetFronts.no") : Lang.T("office.confirm.newEmpire.no"), what, "");
            no.Activated += (s, a) => Focus(1);
            NativeItem yes = Row(fronts ? Lang.T("office.confirm.resetFronts.yes") : Lang.T("office.confirm.newEmpire.yes"), Lang.T("office.confirm.cantUndo", "what", what), "");
            yes.Activated += (s, a) => Safe("confirm", () =>
            {
                CloseAll();
                if (fronts) { if (ResetCity != null) ResetCity(); OnScreen.Feed(Lang.T("office.confirm.resetFronts.done")); }
                else if (StartOver != null) StartOver();
            });
            _detail.Add(no);
            _detail.Add(yes);
            _detail.SelectedIndex = 0;
        }
    }
}
