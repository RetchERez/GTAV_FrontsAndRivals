// Fronts & Rivals: the Office. One native GTA menu with submenus, like the Interaction Menu: a single column in the
// top-left corner, three levels deep, one level on screen at a time.
//
//   Office                      Fronts                       Car Wash
//    Next Step: Take the...      Hands On Car Wash  Yours >   Defense 18        $1,000/day
//    Fronts            1 >       Brouge Liquor  Dead Kings >  Fill Empty Posts
//    Guards            2 >       ...                          Arm This Front    $700
//    Hire Recruits     4 >                                    Post 1     Tomas Nguyen
//    Rivals              >                                    Cameras           $7,500
//    Messages            >
//    Overview            >
//    Settings            >
//
// Select (Enter / A) opens the next level, Back (Backspace / B) goes up one; Back at the top closes.
// Opened by the hotkey, the phone contact, or RB + D-pad Left on a controller.
// Native look: the game's banner and arrows, the description box under the menu, bars not numbers.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using GTA;
using GTA.Math;
using LemonUI;
using LemonUI.Elements;
using LemonUI.Menus;
using LemonUI.Scaleform;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using Weapon = FrontsAndRivals.Rules.Weapon;

namespace FrontsAndRivals.UI
{
    public sealed class OfficeMenu
    {
        private const int Rows = 12;          // like the game's own menus: scrolls past twelve rows
        private const float MenuWidth = 540f; // wider than the Interaction Menu (431): GTA's own font and size, with room so names and values never touch
        private const string Open = "";

        private enum Section { Overview, Fronts, Guards, Hire, Rivals, Messages, Settings }

        // What each row of the top level opens (null: the Next Step row, which jumps straight to its front).
        private readonly List<Section?> _sectionKeys = new List<Section?>();

        public readonly ObjectPool Pool = new ObjectPool();

        private readonly ContentDb _content;
        private readonly Config _config;
        private readonly Func<Empire> _empire;
        private readonly Func<Random> _rng;
        private readonly Action _changed; // empire changed: streamer + blips + save
        private readonly Action _save;

        private readonly NativeMenu _sections, _list, _detail;
        private readonly NativeMenu[] _panels;
        private int _focus;            // 0 sections, 1 list, 2 detail
        private bool _open;
        private bool _closingAll;
        private bool _hidingDetail; // switching levels in code must not count as Backspace
        private Section _section = Section.Overview;

        // What the list rows stand for, so the detail panel knows what to show.
        private readonly List<object> _listKeys = new List<object>();
        private int _letGoArmed;
        private bool _rebuild;

        /// <summary>Set when DevTools=true: Settings gets a "Dev tools" row (the controller's way in).</summary>
        public Action OpenDevTools;

        /// <summary>Wipes the empire and starts again (Main keeps a copy of the old one).</summary>
        public Action StartOver;

        /// <summary>Gives the city back to the crews but keeps your people (Main does the world side).</summary>
        public Action ResetCity;

        /// <summary>Starts a raid on a rival front (Main supplies the clock). Returns false if it couldn't start.</summary>
        public Func<FrontDef, bool> StartRaid;

        /// <summary>The map waypoint landed on this front: the next time the Office opens, it opens on its page.</summary>
        private string _openOn;
        public void OpenOn(string frontId) { _openOn = frontId; }

        public OfficeMenu(ContentDb content, Config config, Func<Empire> empire, Func<Random> rng, Action changed, Action save)
        {
            _content = content;
            _config = config;
            _empire = empire;
            _rng = rng;
            _changed = changed;
            _save = save;

            // Three levels in the same spot; only the one you're in is on screen.
            _sections = Panel(Lang.T("office.title"), "FRONTS & RIVALS", MenuWidth, 0f);
            _list = Panel(Lang.T("office.fronts.title"), "", MenuWidth, 0f);
            _detail = Panel("", "", MenuWidth, 0f);
            _panels = new[] { _sections, _list, _detail };

            _sections.SelectedIndexChanged += (s, e) => { if (_open) Safe("section", () => { Section? k = SectionAt(_sections.SelectedIndex); if (k.HasValue) { _section = k.Value; BuildList(true); } }); };
            _list.SelectedIndexChanged += (s, e) => { if (_open && _focus >= 1) Safe("detail", BuildDetail); };
            for (int i = 0; i < _panels.Length; i++)
            {
                int index = i;
                _panels[i].Closing += (s, e) => OnBack(index, e);
            }
        }

        private Section? SectionAt(int index) { return index >= 0 && index < _sectionKeys.Count ? _sectionKeys[index] : null; }

        /// <summary>The Language row: the current choice ("auto" or a code) and how to change it. Set by Main.</summary>
        public Func<string> LanguageNow;
        /// <summary>Call in the Crew: null when they're on the way, or a lang key saying why not. Set by Main.</summary>
        public Func<string> CallCrew;
        /// <summary>True while a called-in crew is on the way or with you. Set by Main.</summary>
        public Func<bool> CrewBusy;
        public Action<string> LanguageSet;

        private NativeMenu Panel(string title, string subtitle, float width, float x)
        {
            var m = new NativeMenu(title, subtitle, "");
            m.Width = width;
            m.Offset = new PointF(x, 0f);
            m.MaxItems = Rows;
            // The game's own Interaction Menu banner texture, titled in GTA's menu font (Chalet), like Rockstar's menus.
            MenuStyle.Banner(m, width);
            Pool.Add(m);
            return m;
        }

        public bool IsOpen { get { return _open; } }

        public void Toggle() { if (_open) CloseAll(); else OpenOffice(); }

        /// <summary>Opens the Office (phone contact, hotkey).</summary>
        public void OpenOffice()
        {
            if (_empire() == null) { GTA.UI.Notification.Show(Lang.T("office.stillLoading")); return; }
            if (_open) return;
            _open = true;
            Tips.Show(Tip.Office);
            _section = Section.Overview;
            Safe("open", () =>
            {
                BuildSections();
                _sections.SelectedIndex = 0;
                Section? first = SectionAt(0);
                if (first.HasValue) _section = first.Value;
                BuildList(true);
            });
            Focus(0);
            if (_openOn != null)
            {
                string id = _openOn;
                _openOn = null;
                Safe("open on front", () => JumpToFront(id));
            }
        }

        /// <summary>Straight to a front's page (a map waypoint, the Next Step row).</summary>
        private void JumpToFront(string id)
        {
            _sections.SelectedIndex = Math.Max(0, _sectionKeys.IndexOf(Section.Fronts)); // rebuilds the list for Fronts
            for (int i = 0; i < _listKeys.Count; i++)
            {
                var key = _listKeys[i] as FrontDef;
                if (key != null && key.Id == id) { _list.SelectedIndex = i; break; }
            }
            Focus(1);
            FocusRight(1);
        }

        private void CloseAll()
        {
            _open = false;
            _closingAll = true;
            foreach (NativeMenu m in _panels) m.Visible = false;
            _closingAll = false;
        }

        /// <summary>Backspace: up one level, or close from the top.</summary>
        private void OnBack(int panel, CancelEventArgs e)
        {
            if (_closingAll || _hidingDetail || !_open) return;
            if (panel == 0) { e.Cancel = true; CloseAll(); return; }
            e.Cancel = true;
            if (panel == _focus) Focus(panel - 1);
        }

        private void Focus(int panel)
        {
            _focus = panel;
            // One level on screen at a time, like the game's own menus. Hiding a level in code isn't a Back press.
            _hidingDetail = true;
            try { for (int i = 0; i < _panels.Length; i++) { _panels[i].Visible = _open && i == panel; _panels[i].AcceptsInput = i == panel; } }
            finally { _hidingDetail = false; }
            _letGoArmed = 0;
            // Bottom-right control hints say exactly what each key does in this panel.
            NativeMenu m = _panels[panel];
            m.Buttons.Clear();
            m.Buttons.Add(new InstructionalButton(Lang.T("office.button.select"), Control.FrontendAccept));
            m.Buttons.Add(new InstructionalButton(panel == 0 ? Lang.T("office.button.close") : Lang.T("office.button.back"), Control.FrontendCancel));
            if (panel > 0) m.Buttons.Add(new InstructionalButton(Lang.T("office.button.change"), Control.FrontendRight));
        }

        /// <summary>Every tick, also while paused, so the menu never freezes.</summary>
        public void Process()
        {
            if (_open && _rebuild)
            {
                _rebuild = false;
                int s = _sections.SelectedIndex, l = _list.SelectedIndex, d = _detail.SelectedIndex;
                Safe("refresh", () =>
                {
                    BuildSections();
                    Restore(_sections, s);
                    BuildList(false);
                    Restore(_list, l);
                    if (_focus >= 2) { BuildDetail(); Restore(_detail, d); }
                });
            }
            Pool.Process();
        }

        private static void Restore(NativeMenu m, int index)
        {
            if (m.Items.Count > 0) m.SelectedIndex = Math.Max(0, Math.Min(index, m.Items.Count - 1));
        }

        /// <summary>Something changed: redraw all three panels on the next frame (never inside an item's own event).</summary>
        private void Changed(bool empire)
        {
            if (empire) _changed(); else _save();
            _rebuild = true;
        }

        private void Safe(string where, Action build)
        {
            try { build(); }
            catch (Exception ex) { Log.Error("Office " + where, ex); }
        }

        /// <summary>Strong / Fair / Weak against a typical attack on a front this size, from the same rules as the game.</summary>
        private string DefenseWord(Empire e, FrontDef def, double defense)
        {
            if (defense <= 0) return Lang.T("office.defense.none");
            double worst = 1.0;
            foreach (CrewDef crew in _content.Crews)
            {
                CrewState cs = Nemesis.Crew(e.State, crew.Id);
                int grudge = cs != null ? cs.Grudge : 0;
                int manpower = cs != null ? cs.Manpower : 10;
                int squad = crew.AdjustSquad(Resolver.SquadSize(def.Tier, grudge, manpower), manpower);
                double attack = Resolver.AttackStrength(squad, crew.SoldierPower, 10, false, grudge)
                    * crew.EffectiveStrengthFactor * Difficulty.Strength(e.State.Difficulty);
                worst = Math.Min(worst, Resolver.WinChance(defense, attack));
            }
            return worst >= 0.7 ? Lang.T("office.defense.strong") : worst >= 0.45 ? Lang.T("office.defense.fair") : Lang.T("office.defense.weak");
        }

        private static string HeatColored(int heat)
        {
            string label = Rules.Heat.Label(heat);
            return (heat < 15 ? "~b~" : heat < 40 ? "~y~" : heat < 70 ? "~o~" : "~r~") + label + "~s~";
        }

        private const string ConfirmResetFronts = "confirm:resetfronts", ConfirmStartOver = "confirm:startover", HowItWorks = "help:how";

        /// <summary>Settings > How It Works: one line per system, so nobody needs the readme to relearn the mod.</summary>
        private void DetailHelp()
        {
            SetTitles(_detail, Lang.T("office.help.title"), Lang.T("office.help.subtitle"));
            string[,] lines =
            {
                { Lang.T("office.help.office.title"), Lang.T("office.help.office.text", "keys", Tips.OfficeKeys(true)) },
                { Lang.T("office.help.taking.title"), Lang.T("office.help.taking.text") },
                { Lang.T("office.help.crew.title"), Lang.T("office.help.crew.text") },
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
                if (fronts) { if (ResetCity != null) ResetCity(); GTA.UI.Notification.Show(Lang.T("office.confirm.resetFronts.done")); }
                else if (StartOver != null) StartOver();
            });
            _detail.Add(no);
            _detail.Add(yes);
            _detail.SelectedIndex = 0;
        }

        /// <summary>Set by Main: the message log (newest first).</summary>
        public Func<List<MessageEntry>> Messages;

        private void ListMessages()
        {
            SetTitles(_list, Lang.T("office.messages.title"), Lang.T("office.messages.subtitle"));
            List<MessageEntry> log = Messages != null ? Messages() : null;
            if (log == null || log.Count == 0) { AddListRow(Row(Lang.T("office.messages.none.title"), Lang.T("office.messages.none.desc"), ""), null, false); return; }
            foreach (MessageEntry m in log)
                AddListRow(Info(m.Subject, Lang.T("office.messages.from", "sender", m.Sender, "message", m.Message), Lang.T("office.messages.when", "day", m.Day + 1, "time", m.When)), null, false);
        }

        // ---------- helpers ----------

        private static NativeItem Row(string title, string description, string badge)
        {
            return new NativeItem(title, description, badge ?? "");
        }

        /// <summary>A row that opens the next panel: GTA's own menu arrow on the right, like the Interaction Menu.</summary>
        private static NativeItem Opens(NativeItem item)
        {
            item.RightBadgeSet = new BadgeSet("commonmenu", "arrowright", "arrowright");
            return item;
        }

        /// <summary>An owner in its crew's map colour (yours in green), using the game's own text colour codes.</summary>
        private string OwnerColored(string owner)
        {
            Empire e = _empire();
            string key = owner == Owners.Player ? (e != null && e.State.CrewColor != null ? e.State.CrewColor : CrewColors.DefaultPlayer) : CrewColors.ForCrew(owner);
            return CrewColors.Get(key).Text + OwnerLabel(owner) + "~s~";
        }

        private static NativeItem Info(string title, string description, string value)
        {
            return new NativeItem(title, description, value ?? "");
        }

        private static string Money(long v) { return (v < 0 ? "-$" : "$") + Math.Abs(v).ToString("N0"); }

        private static int Hour() { return GTA.World.CurrentTimeOfDay.Hours; }

        private static int Bar(double value, double max) { return (int)Math.Max(0, Math.Min(100, Math.Round(value / max * 100.0))); }

        private static string OwnerLabel(string owner)
        {
            switch (owner)
            {
                case Owners.Player: return Lang.T("office.owner.yours");
                case Owners.ForSale: return Lang.T("office.owner.forSale");
                case Owners.CrownKings: return "Dead Kings";
                case Owners.Ironside: return "Hellfire MC";
                case Owners.Velvet: return "Vinewood Elite";
                default: return owner;
            }
        }

        /// <summary>The name of the other character a bodyguard stays with (Michael, Franklin, Trevor), or null when
        /// they're with you, follow anyone, or aren't a bodyguard.</summary>
        private string EscortElsewhere(GuardState g)
        {
            if (!g.Escort || !_config.BodyguardsStayWithCharacter || string.IsNullOrEmpty(g.EscortWith)) return null;
            string playing = FrontsAndRivals.Spawn.Escorts.CharacterNow();
            return playing == null || playing == g.EscortWith ? null : FrontsAndRivals.Spawn.Escorts.CharacterName(g.EscortWith);
        }

        private string PostLabel(GuardState g)
        {
            if (g.Status == GuardStatus.Injured) return Lang.T("office.guard.injured");
            if (g.Escort)
            {
                string with = EscortElsewhere(g);
                return with != null ? Lang.T("office.guard.bodyguardWith", "who", with) : Lang.T("office.guard.bodyguard");
            }
            if (_empire() != null && _empire().OnRaid(g)) return Lang.T("office.guard.onRaid");
            if (!g.IsPosted) return Lang.T("office.guard.reserve");
            FrontDef def = _content.Front(g.Front);
            return Lang.T("office.post.at", "front", def != null ? def.ShortName : g.Front, "n", g.Post + 1);
        }

        private static string Short(GuardState g) { return g.ShortName; }

        private static void SetTitles(NativeMenu m, string title, string subtitle)
        {
            m.BannerText.Text = title;
            MenuStyle.FitTitle(m); // measured, so it always fits
            m.Name = subtitle;
        }

        /// <summary>Select: down one level (the front's page, a guard, a recruit...).</summary>
        private void FocusRight(int from)
        {
            if (from == 1) BuildDetail();
            NativeMenu next = from == 0 ? _list : _detail;
            if (next.Items.Count == 0) return;
            Focus(from + 1);
            // Land on the first usable row.
            for (int i = 0; i < next.Items.Count; i++) if (next.Items[i].Enabled) { next.SelectedIndex = i; break; }
        }

        // ---------- left: sections ----------

        private void BuildSections()
        {
            Empire e = _empire();
            SetTitles(_sections, Lang.T("office.title"), "FRONTS & RIVALS"); // again here, so a new language shows at once
            _sections.Clear();
            if (e == null) return;
            int net = e.DailyIncome() - e.DailyWages();
            int injured = 0;
            foreach (GuardState g in e.State.Guards) if (g.Status == GuardStatus.Injured) injured++;

            _sectionKeys.Clear();
            // What to do next, always first, like the game's objective text. Selecting it goes straight there.
            Empire.Hint next = e.NextStep(_config.Raids);
            NativeItem step = Row("~y~" + next.Title + "~s~", Lang.T("office.nextStep.desc", "text", next.Text), "");
            Section? goes = next.FrontId != null ? (Section?)null
                : next.Kind == "hire" ? Section.Hire : next.Kind == "arm" ? Section.Fronts
                : next.Kind == "post" ? Section.Guards : (Section?)Section.Fronts;
            Opens(step);
            if (next.FrontId != null)
            {
                string target = next.FrontId;
                step.Activated += (s, a) => Safe("next step", () => JumpToFront(target));
            }
            else
            {
                Section where = goes.Value;
                step.Activated += (s, a) => Safe("next step", () => { _section = where; BuildList(true); FocusRight(0); });
            }
            _sections.Add(step);
            _sectionKeys.Add(null);

            AddSection(Section.Fronts, Lang.T("office.fronts.title"), Lang.T("office.fronts.desc"), Lang.T("office.ofTotal", "n", e.OwnedCount(), "total", _content.Fronts.Count));
            int free = e.FreeGuards().Count;
            AddSection(Section.Guards, Lang.T("office.guards.title"), Lang.T("office.guards.desc"),
                e.LivingCount() + (free > 0 ? " · " + Lang.T("office.badge.free", "n", free) : "") + (injured > 0 ? " · " + Lang.T("office.badge.hurt", "n", injured) : ""));
            AddSection(Section.Hire, Lang.T("office.hire.title"), Lang.T("office.hire.desc", "n", Economy.RecruitsPerDay), Lang.T("office.hire.badge", "n", e.State.Offers.Count));
            AddSection(Section.Rivals, Lang.T("office.rivals.title"), Lang.T("office.rivals.sectionDesc"),
                Lang.T("office.rivals.heatBadge", "heat", HeatColored(e.State.Heat)));
            AddSection(Section.Messages, Lang.T("office.messages.title"), Lang.T("office.messages.desc"), (Messages != null ? Messages().Count : 0).ToString());
            AddSection(Section.Overview, Lang.T("office.overview.title"), Lang.T("office.overview.desc"), Lang.T("office.perDay", "cash", Money(net)));
            AddSection(Section.Settings, Lang.T("office.settings.title"), Lang.T("office.settings.desc"), "");
        }

        private NativeItem AddSection(Section key, string title, string description, string badge)
        {
            NativeItem item = Opens(Row(title, description, badge));
            item.Activated += (s, a) => Safe("open section", () => { _section = key; BuildList(true); FocusRight(0); });
            _sections.Add(item);
            _sectionKeys.Add(key);
            return item;
        }

        // ---------- middle: the section's list ----------

        private void BuildList(bool resetSelection)
        {
            Empire e = _empire();
            _list.Clear();
            _listKeys.Clear();
            if (e == null) return;
            switch (_section)
            {
                case Section.Overview: ListOverview(e); break;
                case Section.Fronts: ListFronts(e); break;
                case Section.Guards: ListGuards(e); break;
                case Section.Hire: ListRecruits(e); break;
                case Section.Settings: ListSettings(e); break;
                case Section.Rivals: ListRivals(e); break;
                case Section.Messages: ListMessages(); break;
            }
            if (resetSelection && _list.Items.Count > 0) _list.SelectedIndex = 0;
            if (resetSelection && _focus >= 2) BuildDetail();
        }

        private void AddListRow(NativeItem item, object key, bool opensDetail)
        {
            if (opensDetail) { Opens(item); item.Activated += (s, a) => FocusRight(1); }
            _list.Add(item);
            _listKeys.Add(key);
        }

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
                AddListRow(Info(Lang.T("office.history.longest.title"), Lang.T("office.history.longest.desc", "front", oldest.Name), Lang.Plural("office.history.daysBadge", oldestDays)), null, false);
            GuardState best = null;
            foreach (GuardState g in e.State.Guards)
                if (g.Status != GuardStatus.Dead && (best == null || g.Rank > best.Rank || (g.Rank == best.Rank && g.Xp > best.Xp))) best = g;
            if (best != null && best.Xp > 0)
                AddListRow(Info(Lang.T("office.history.best.title"), Lang.T("office.history.best.desc", "guard", best.FullName, "rank", Economy.RankName((Rank)best.Rank)), best.ShortName), null, false);
        }

        private static string HeatDetail(int held)
        {
            double f = Rules.Attacks.PressureCooldownFactor(held);
            int bonus = Rules.Attacks.PressureSquadBonus(held);
            if (f >= 1.0 && bonus == 0) return Lang.T("office.heat.sizeSoon");
            int faster = (int)Math.Round((1.0 / f - 1.0) * 100.0);
            return bonus > 0 ? Lang.Plural("office.heat.sizeBonus", bonus, "pct", faster) : Lang.T("office.heat.size", "pct", faster);
        }

        private void ListFronts(Empire e)
        {
            SetTitles(_list, Lang.T("office.fronts.title"), Lang.T("office.fronts.subtitle", "n", e.OwnedCount(), "total", _content.Fronts.Count));
            var ordered = new List<FrontDef>(_content.Fronts);
            ordered.Sort((x, y) =>
            {
                int c = OwnerRank(e.OwnerOf(x.Id)).CompareTo(OwnerRank(e.OwnerOf(y.Id)));
                return c != 0 ? c : string.Compare(x.Area + x.Name, y.Area + y.Name, StringComparison.Ordinal);
            });
            foreach (FrontDef def in ordered)
            {
                string owner = e.OwnerOf(def.Id);
                AttackState atk = e.State.Attack;
                string badge = owner == Owners.Player
                    ? (atk != null && atk.Front == def.Id ? Lang.T("office.fronts.underAttack") : OwnerColored(owner) + "  " + GuardsAt(e, def) + "/" + def.Capacity)
                    : OwnerColored(owner);
                NativeItem row = Row(def.Name, Lang.T("office.fronts.rowDesc", "area", def.Area, "owner", OwnerLabel(owner), "cash", Money(Economy.BaseIncome(def))), badge + Open);
                AddListRow(row, def, true);
            }
        }

        private static int OwnerRank(string owner)
        {
            switch (owner)
            {
                case Owners.Player: return 0;
                case Owners.ForSale: return 1;
                case Owners.CrownKings: return 2;
                case Owners.Ironside: return 3;
                default: return 4;
            }
        }

        private static int GuardsAt(Empire e, FrontDef def)
        {
            int n = 0;
            for (int p = 0; p < FrontDef.MaxPosts; p++) if (e.AtPost(def.Id, p) != null) n++;
            return n;
        }

        private void ListGuards(Empire e)
        {
            SetTitles(_list, Lang.T("office.guards.title"), Lang.T("office.guards.subtitle"));
            if (CallCrew != null && e.OwnedCount() > 0)
            {
                bool used = e.State.LastCrewCallDay == e.State.Day || (CrewBusy != null && CrewBusy());
                NativeItem call = Row(Lang.T("office.crewCall.title"), Lang.T("office.crewCall.desc", "n", FrontsAndRivals.Spawn.EscortRules.CallSize),
                    used ? Lang.T("office.crewCall.usedBadge") : Lang.T("office.crewCall.readyBadge"));
                call.Activated += (s, a) => Safe("crew call", () =>
                {
                    string why = CallCrew();
                    GTA.UI.Notification.Show(why == null ? Lang.T("office.crewCall.onTheWay") : Lang.T(why));
                    if (why == null) { Sounds.Play(Cue.Purchase); Changed(true); }
                });
                AddListRow(call, null, false);
            }
            int living = 0;
            foreach (GuardState g in e.State.Guards)
            {
                if (g.Status == GuardStatus.Dead) continue;
                living++;
                NativeItem row = Row(Short(g) + " " + g.Last,
                    Lang.T("office.guards.rowDesc", "rank", Economy.RankName((Rank)g.Rank), "trait", Economy.TraitName((Trait)g.Trait), "weapon", Economy.WeaponName((Weapon)g.Weapon), "skills", Stats.Overall(g)),
                    PostLabel(g) + Open);
                AddListRow(row, g, true);
            }
            if (living == 0)
            {
                NativeItem none = Row(Lang.T("office.guards.none.title"), Lang.T("office.guards.none.desc"), "");
                none.Enabled = false;
                AddListRow(none, null, false);
            }
            foreach (GuardState g in e.State.Guards)
            {
                if (g.Status != GuardStatus.Dead) continue;
                NativeItem row = Row(Short(g) + " " + g.Last, Lang.T("office.guards.fellAt", "place", g.FellAt ?? Lang.T("office.guards.aFront"), "rank", Economy.RankName((Rank)g.Rank)), Lang.T("office.guards.fallen"));
                row.Enabled = false;
                AddListRow(row, null, false);
            }
        }

        private void ListRecruits(Empire e)
        {
            SetTitles(_list, Lang.T("office.hire.title"), Lang.T("office.hire.subtitle"));
            if (e.State.Offers.Count == 0)
            {
                NativeItem none = Row(Lang.T("office.hire.none.title"), Lang.T("office.hire.none.desc"), "");
                none.Enabled = false;
                AddListRow(none, null, false);
                return;
            }
            foreach (GuardState offer in e.State.Offers)
            {
                Trait t = (Trait)offer.Trait;
                string desc = Lang.T("office.hire.rowDesc", "trait", Economy.TraitName(t), "effect", Economy.TraitEffect(t));
                if (!string.IsNullOrEmpty(offer.FromCrew))
                {
                    CrewDef from = _content.Crew(offer.FromCrew);
                    desc = Lang.T("office.turncoat.from", "crew", from != null ? from.Tagged : offer.FromCrew) + " " + desc;
                }
                NativeItem row = Row(offer.FullName, desc, Money(e.OfferPrice(offer)) + Open);
                AddListRow(row, offer, true);
            }
        }

        private void ListSettings(Empire e)
        {
            SetTitles(_list, Lang.T("office.settings.title"), Lang.T("office.settings.subtitle"));
            // Saved values stay English keys; only the shown labels come from the language table.
            string[] freq = { "Off", "Low", "Normal", "High" };
            string[] freqLabels = { Lang.T("office.settings.freq.off"), Lang.T("office.settings.freq.low"), Lang.T("office.settings.freq.normal"), Lang.T("office.settings.freq.high") };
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

            var route = new NativeCheckboxItem(Lang.T("office.settings.route.title"), Lang.T("office.settings.route.desc"), !e.State.RouteOff);
            route.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.RouteOff = !route.Checked; Changed(true); });
            AddListRow(route, null, false);

            var blips = new NativeCheckboxItem(Lang.T("office.settings.blips.title"), Lang.T("office.settings.blips.desc"), !e.State.HideBlips);
            blips.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.HideBlips = !blips.Checked; Changed(true); });
            AddListRow(blips, null, false);

            string[] turfModes = { Lang.T("office.settings.turfMap.pause"), Lang.T("office.settings.turfMap.radar"), Lang.T("office.settings.turfMap.off") };
            string[] turfKeys = { "map", "radar", "off" };
            var turfMap = new NativeListItem<string>(Lang.T("office.settings.turfMap.title"), Lang.T("office.settings.turfMap.desc"), turfModes);
            turfMap.SelectedIndex = Math.Max(0, Array.IndexOf(turfKeys, e.State.TurfMap ?? "map"));
            turfMap.ItemChanged += (s, a) => Safe("setting", () => { e.State.TurfMap = turfKeys[turfMap.SelectedIndex]; Changed(true); });
            AddListRow(turfMap, null, false);

            var color = new NativeListItem<string>(Lang.T("office.settings.colour.title"), Lang.T("office.settings.colour.desc"), CrewColors.Names().ToArray());
            color.SelectedIndex = CrewColors.IndexOf(e.State.CrewColor ?? CrewColors.DefaultPlayer);
            color.ItemChanged += (s, a) =>
            {
                e.State.CrewColor = CrewColors.All[color.SelectedIndex].Key;
                if (CrewColors.TakenByRival(e.State.CrewColor)) GTA.UI.Notification.Show(Lang.T("office.settings.colour.taken", "colour", Lang.Lower(CrewColors.All[color.SelectedIndex].Name)));
                Changed(true);
            };
            AddListRow(color, null, false);

            AddListRow(Row(Lang.T("office.settings.styles.title"), Lang.T("office.settings.styles.desc"), StylesBadge(e)), CrewStylesPage, true);

            var perks = new NativeCheckboxItem(Lang.T("office.settings.perks.title"), Lang.T("office.settings.perks.desc"), _config.FrontPerks && !e.State.FrontPerksOff);
            perks.Enabled = _config.FrontPerks;
            perks.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.FrontPerksOff = !perks.Checked; Changed(false); });
            AddListRow(perks, null, false);

            var diff = new NativeListItem<string>(Lang.T("office.settings.difficulty.title"), Lang.T("office.settings.difficulty.desc"),
                Difficulty.Labels());
            diff.SelectedIndex = Difficulty.Clamp(e.State.Difficulty) + 2;
            diff.ItemChanged += (s, a) => Safe("setting", () => { e.State.Difficulty = diff.SelectedIndex - 2; Changed(false); });
            AddListRow(diff, null, false);

            if (LanguageNow != null && LanguageSet != null)
            {
                var codes = new List<string> { "auto" };
                var names = new List<string> { Lang.T("office.settings.language.auto") };
                for (int i = 0; i < Lang.Codes.Length; i++) { codes.Add(Lang.Codes[i]); names.Add(Lang.Names[i]); }
                var lang = new NativeListItem<string>(Lang.T("office.settings.language.title"), Lang.T("office.settings.language.desc"), names.ToArray());
                int li = codes.FindIndex(c => c.Equals(LanguageNow(), StringComparison.OrdinalIgnoreCase));
                lang.SelectedIndex = li < 0 ? 0 : li;
                lang.ItemChanged += (s, a) => Safe("setting", () =>
                {
                    LanguageSet(codes[lang.SelectedIndex]);
                    int keep = _sections.SelectedIndex;
                    BuildSections(); // the Office title and section names in the new language right away
                    if (keep >= 0 && keep < _sections.Items.Count) _sections.SelectedIndex = keep;
                    GTA.UI.Notification.Show(Lang.T("office.settings.language.changed", "language", names[lang.SelectedIndex]));
                    Changed(false);
                });
                AddListRow(lang, null, false);
            }

            var f = new NativeListItem<string>(Lang.T("office.settings.attackFreq.title"), Lang.T("office.settings.attackFreq.desc"), freqLabels);
            int at = Array.IndexOf(freq, e.State.Frequency ?? "Normal");
            f.SelectedIndex = at < 0 ? 2 : at;
            f.ItemChanged += (s, a) => Safe("setting", () => { e.State.Frequency = freq[f.SelectedIndex]; Changed(false); });
            AddListRow(f, null, false);

            string turfAt = e.State.TurfFrequency ?? _config.TurfFrequency.ToString();
            var turf = new NativeListItem<string>(Lang.T("office.settings.turfFreq.title"), Lang.T("office.settings.turfFreq.desc"), freqLabels);
            int ta = Array.IndexOf(freq, turfAt);
            turf.SelectedIndex = ta < 0 ? 2 : ta;
            turf.ItemChanged += (s, a) => Safe("setting", () => { e.State.TurfFrequency = freq[turf.SelectedIndex]; Changed(false); });
            AddListRow(turf, null, false);

            var live = new NativeCheckboxItem(Lang.T("office.settings.live.title"), Lang.T("office.settings.live.desc"), _config.LiveDefense && !e.State.LiveDefenseOff);
            live.Enabled = _config.LiveDefense;
            live.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.LiveDefenseOff = !live.Checked; Changed(false); });
            AddListRow(live, null, false);

            var death = new NativeCheckboxItem(Lang.T("office.settings.death.title"), Lang.T("office.settings.death.desc"),
                e.PermanentDeath(_config.PermanentDeath));
            death.Enabled = _config.PermanentDeath && !_config.ProtectedMode;
            death.CheckboxChanged += (s, a) => Safe("setting", () => { e.State.GuardsRecover = !death.Checked; Changed(false); });
            AddListRow(death, null, false);


            if (OpenDevTools != null)
            {
                NativeItem dev = Row("Dev Tools", "Testing tools: force an attack, add cash, scout fronts. Shown because DevTools=true.", Open.Trim());
                dev.Activated += (s, a) => { CloseAll(); OpenDevTools(); };
                AddListRow(dev, null, false);
            }

            AddListRow(Row(Lang.T("office.help.title"), Lang.T("office.settings.help.desc"), ""), HowItWorks, true);

            NativeItem tips = Row(Lang.T("office.settings.tips.title"), Lang.T("office.settings.tips.desc"), "");
            tips.Activated += (s, a) => { Tips.Reset(); Changed(false); GTA.UI.Notification.Show(Lang.T("office.settings.tips.done")); };
            AddListRow(tips, null, false);

            if (ResetCity != null)
                AddListRow(Row(Lang.T("office.settings.resetFronts.title"), Lang.T("office.settings.resetFronts.desc"), ""), ConfirmResetFronts, true);

            if (StartOver != null)
                AddListRow(Row(Lang.T("office.settings.newEmpire.title"), Lang.T("office.settings.newEmpire.desc"), ""), ConfirmStartOver, true);

            NativeItem version = Row(Lang.T("office.settings.version.title"), Lang.T("office.settings.version.desc"), Main.ModVersion);
            version.Enabled = false;
            AddListRow(version, null, false);
        }

        // ---------- right: detail of the highlighted list row ----------

        private void BuildDetail()
        {
            Empire e = _empire();
            _detail.Clear();
            object key = _list.SelectedIndex >= 0 && _list.SelectedIndex < _listKeys.Count ? _listKeys[_list.SelectedIndex] : null;
            bool show = e != null && key != null;
            if (!show) { if (_focus == 2) Focus(1); return; }

            if (key is string && (string)key == ConfirmResetFronts) { DetailConfirm(e, true); return; }
            if (key is string && (string)key == ConfirmStartOver) { DetailConfirm(e, false); return; }
            if (key is string && (string)key == HowItWorks) { DetailHelp(); return; }
            if (key is string && (string)key == CrewStylesPage) { DetailCrewStyles(e); return; }
            if (key is FrontDef) DetailFront(e, (FrontDef)key);
            else if (key is CrewState) DetailCrew(e, (CrewState)key);
            else if (key is GuardState && _section == Section.Hire) DetailRecruit(e, (GuardState)key);
            else if (key is GuardState) DetailGuard(e, (GuardState)key);
        }

        private static NativeStatsPanel FrontBars(double defense, int income)
        {
            return new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.defense"), Bar(defense, 300)), new NativeStatsInfo(Lang.T("office.stat.income"), Bar(income, 3000)));
        }

        private void DetailFront(Empire e, FrontDef def)
        {
            string owner = e.OwnerOf(def.Id);
            double defense = owner == Owners.Player ? e.Defense(def.Id, Hour()) : 0;
            SetTitles(_detail, def.ShortName, (def.Name + " · " + def.Area + " · " + OwnerLabel(owner)).ToUpperInvariant());

            string pays;
            int tonight = Economy.BaseIncome(def);
            if (owner == Owners.Player)
            {
                FrontState fsHeld = e.Find(def.Id);
                int days = Math.Max(0, e.State.Day - fsHeld.HeldSinceDay);
                tonight = e.FrontIncome(def.Id);
                int est = (int)Math.Round((Economy.EstablishedFactor(days) - 1) * 100), net = (int)Math.Round((Economy.NetworkFactor(e.OwnedCount()) - 1) * 100);
                pays = Lang.Plural("office.front.paysHeld", days, "tonight", Money(tonight), "base", Money(Economy.BaseIncome(def)), "est", est, "net", net);
            }
            else pays = Lang.T("office.front.paysStart", "cash", Money(Economy.BaseIncome(def)));
            string rating = owner == Owners.Player ? DefenseWord(e, def, defense) : "";
            NativeItem header = Info(owner == Owners.Player ? Lang.T("office.front.defense", "rating", rating) : Lang.T("office.front.pays"), (owner == Owners.Player ? Lang.T("office.front.defenseHow") + " " : "") + pays, Lang.T("office.perDay", "cash", Money(tonight)));
            header.Panel = FrontBars(defense, Economy.BaseIncome(def));
            _detail.Add(header);

            if (owner == Owners.Player)
            {
                FrontState fsHist = e.Find(def.Id);
                if (fsHist != null && fsHist.LastAttackCrew != null && fsHist.LastAttackDay >= fsHist.HeldSinceDay) // older saves have no record (crew null), never a made-up attack
                {
                    CrewDef by = _content.Crew(fsHist.LastAttackCrew);
                    int ago = e.State.Day - fsHist.LastAttackDay;
                    string when = ago <= 0 ? Lang.T("office.lastAttack.today") : ago == 1 ? Lang.T("office.lastAttack.yesterday") : Lang.Plural("office.lastAttack.daysAgo", ago);
                    string crewName = by != null ? by.Tagged : Lang.T("office.lastAttack.aCrew");
                    NativeItem last = Info(Lang.T("office.lastAttack.title"), fsHist.LastAttackHeld ? Lang.T("office.lastAttack.heldDesc", "crew", crewName, "when", Lang.Lower(when))
                        : Lang.T("office.lastAttack.lostDesc", "crew", crewName, "when", Lang.Lower(when)), fsHist.LastAttackHeld ? Lang.T("office.lastAttack.heldBadge", "when", when) : when);
                    _detail.Add(last);
                }
                else _detail.Add(Info(Lang.T("office.lastAttack.title"), Lang.T("office.lastAttack.noneDesc"), Lang.T("office.lastAttack.noneBadge")));
                AddQuickActions(e, def);
                for (int post = 0; post < def.Capacity; post++) _detail.Add(PostRow(e, def, post));
            }
            else
            {
                int need = Economy.TrustNeeded(def.Tier);
                bool dug = Rules.Attacks.DugIn(e.State, e.Find(def.Id));
                NativeItem held = Row(Lang.T("office.front.heldBy", "crew", OwnerLabel(owner)), dug ? Lang.T("office.front.dugIn")
                    : e.Trusted(def) ? Lang.T("office.front.clearThem")
                    : Lang.T("office.front.tooBig", "need", need, "n", e.OwnedCount()), e.Trusted(def) ? "" : Lang.T("office.front.holdBadge", "need", need));
                held.Enabled = false;
                _detail.Add(held);
                CrewState holder = Rules.Nemesis.Crew(e.State, owner);
                if (holder != null && holder.Boss != null && Rules.Nemesis.BossFront(e.State, _content, owner) == def.Id)
                {
                    NativeItem bossRow = Row(Lang.T("office.front.boss.title"), Lang.T("office.front.boss.desc", "boss", holder.Boss.DisplayName, "crew", OwnerLabel(owner)), "");
                    bossRow.Enabled = false;
                    _detail.Add(bossRow);
                }
                if (_config.Raids) AddRaidRow(e, def);
            }

            if (owner == Owners.Player) AddUpgrades(e, def);

            NativeItem waypoint = Row(Lang.T("office.front.waypoint.title"), Lang.T("office.front.waypoint.desc"), "");
            waypoint.Activated += (s, a) =>
            {
                GTA.World.WaypointPosition = new Vector3(def.Door.X, def.Door.Y, def.Door.Z);
                GTA.UI.Notification.Show(Lang.T("office.front.waypoint.set", "front", def.Name));
            };
            waypoint.Enabled = def.Door.IsSet;
            _detail.Add(waypoint);
        }

        /// <summary>One row per post. Left/right steps through: Empty, then every guard who is free or already here,
        /// in hire order, so the order never jumps around.</summary>
        private NativeItem PostRow(Empire e, FrontDef def, int post)
        {

            GuardState current = e.AtPost(def.Id, post);
            var choices = new List<GuardState> { null };
            foreach (GuardState g in e.State.Guards)
            {
                if (g.Status == GuardStatus.Dead) continue;
                if (!g.IsPosted || g == current) choices.Add(g);
            }
            string[] labels = new string[choices.Count];
            int selected = 0;
            for (int i = 0; i < choices.Count; i++)
            {
                GuardState g = choices[i];
                labels[i] = g == null ? Lang.T("office.post.empty") : g.Status == GuardStatus.Injured ? Lang.T("office.post.hurt", "name", Short(g)) : Short(g);
                if (g != null && g == current) selected = i;
            }
            var item = new NativeListItem<string>(Lang.T("office.post.title", "n", post + 1),
                Lang.T("office.post.desc"), labels);
            item.SelectedIndex = selected;
            item.ItemChanged += (s, a) => Safe("assign", () =>
            {
                GuardState pick = choices[item.SelectedIndex];
                GuardState now = e.AtPost(def.Id, post);
                if (pick == null) { if (now != null) e.SendToReserve(now); }
                else e.Assign(pick, def.Id, post);
                Changed(true);
            });
            return item;
        }

        // ---------- upgrades ----------

        /// <summary>Send a crew: your strongest guards try to take this rival front without you.</summary>
        private void AddRaidRow(Empire e, FrontDef def)
        {
            RaidState current = e.State.Raid;
            if (current != null && current.Front == def.Id)
            {
                _detail.Add(Info(Lang.T("office.raid.underWay.title"), Lang.T("office.raid.underWay.desc", "front", def.ShortName, "odds", (int)Math.Round(current.Odds * 100)), Lang.T("office.raid.underWay.badge")));
                NativeItem back = Row(Lang.T("office.raid.callBack.title"), Lang.T("office.raid.callBack.desc"), "");
                back.Activated += (s, a) => Safe("call back", () =>
                {
                    e.CancelRaid();
                    GTA.UI.Notification.Show(Lang.T("office.raid.calledOff", "front", def.ShortName));
                    Changed(true);
                });
                _detail.Add(back);
                return;
            }
            string blocked = e.RaidBlocked(def);
            List<GuardState> team = e.RaidTeam();
            var names = new List<string>();
            foreach (GuardState g in team) names.Add(g.ShortName);
            int odds = blocked == null ? (int)Math.Round(e.RaidOdds(def, Hour()) * 100) : 0;
            CrewDef holder = _content.Crew(e.OwnerOf(def.Id));
            string shortNote = blocked == null && e.ShortHanded(def) ? " " + Lang.T("office.raid.shortHanded", "crew", holder != null ? holder.Tagged : Lang.T("office.raid.theCrew")) : "";
            string advice = odds < (int)(Rules.Raids.LongShot * 100) ? " " + Lang.T("office.raid.longShot") : "";
            NativeItem raid = Row(Lang.T("office.raid.send.title"), blocked ?? Lang.T("office.raid.send.desc", "names", string.Join(Lang.T("list.sep"), names.ToArray()), "odds", odds, "advice", advice, "short", shortNote),
                blocked == null ? Lang.T("office.raid.oddsBadge", "odds", odds) : "");
            raid.Enabled = blocked == null;
            raid.Activated += (s, a) => Safe("raid", () =>
            {
                if (StartRaid == null || !StartRaid(def)) return;
                Sounds.Play(Cue.Purchase);
                GTA.UI.Notification.Show(Lang.T("office.raid.sent", "front", def.ShortName));
                Changed(true);
            });
            _detail.Add(raid);
        }

        /// <summary>One click instead of four: fill every empty post, or give everyone here their next gun.</summary>
        private void AddQuickActions(Empire e, FrontDef def)
        {
            int empty = e.EmptyPosts(def.Id), free = e.FreeGuards().Count;
            NativeItem fill = Row(Lang.T("office.fill.title"), empty == 0 ? Lang.T("office.fill.covered")
                : free == 0 ? Lang.T("office.fill.nobody")
                : Lang.Plural("office.fill.desc", empty, "free", free),
                empty > 0 ? Lang.T("office.fill.emptyBadge", "n", empty) : Lang.T("office.fill.full"));
            fill.Enabled = empty > 0 && free > 0;
            fill.Activated += (s, a) => Safe("fill", () =>
            {
                int n = e.FillPosts(def.Id);
                if (n > 0) { Sounds.Play(Cue.Purchase); GTA.UI.Notification.Show(Lang.Plural("office.fill.done", n, "front", def.ShortName)); }
                Changed(true);
            });
            _detail.Add(fill);

            int cost = e.ArmFrontPrice(def.Id);
            NativeItem arm = Row(Lang.T("office.arm.title"), cost > 0 ? Lang.T("office.arm.desc")
                : Lang.T("office.arm.none"),
                cost > 0 ? Money(cost) : "");
            arm.Enabled = cost > 0;
            arm.Activated += (s, a) => Safe("arm", () =>
            {
                int total = e.ArmFrontPrice(def.Id);
                if (total <= 0) return;
                if (Game.Player.Money < total) { GTA.UI.Notification.Show(Lang.T("office.arm.needCash", "cash", Money(total), "front", def.ShortName)); return; }
                Game.Player.Money -= total;
                int n = e.ArmFront(def.Id);
                Sounds.Play(Cue.Purchase);
                GTA.UI.Notification.Show(Lang.Plural("office.arm.done", n, "front", def.ShortName, "cash", Money(total)));
                Changed(true);
            });
            _detail.Add(arm);

            int vests = e.VestFrontPrice(def.Id);
            NativeItem vest = Row(Lang.T("office.vest.title"), vests > 0 ? Lang.T("office.vest.desc", "cash", Money(Economy.VestPrice))
                : Lang.T("office.vest.none"), vests > 0 ? Money(vests) : "");
            vest.Enabled = vests > 0;
            vest.Activated += (s, a) => Safe("vests", () =>
            {
                int total = e.VestFrontPrice(def.Id);
                if (total <= 0) return;
                if (Game.Player.Money < total) { GTA.UI.Notification.Show(Lang.T("office.vest.needCash", "cash", Money(total), "front", def.ShortName)); return; }
                Game.Player.Money -= total;
                int n = e.VestFront(def.Id);
                Sounds.Play(Cue.Purchase);
                GTA.UI.Notification.Show(Lang.Plural("office.vest.done", n, "front", def.ShortName));
                Changed(true);
            });
            _detail.Add(vest);
        }

        private void AddUpgrades(Empire e, FrontDef def)
        {
            FrontState fs = e.Find(def.Id);
            if (fs == null) return;
            var owned = new List<string>();
            if (fs.Cameras) owned.Add(UpgradeLabel("Cameras"));
            if (fs.Doors) owned.Add(UpgradeLabel("Reinforced Doors"));
            if (fs.Floodlights) owned.Add(UpgradeLabel("Floodlights"));
            if (fs.Armory) owned.Add(UpgradeLabel("Armory"));
            if (owned.Count > 0)
            {
                NativeItem have = Info(Lang.T("office.upgrades.title"), Lang.T("office.upgrades.installed", "list", string.Join(Lang.T("list.sep"), owned.ToArray())),
                    Lang.T("office.ofTotal", "n", owned.Count, "total", Math.Max(owned.Count, Economy.UpgradeSlots(def.Tier))));
                have.Enabled = false;
                _detail.Add(have);
            }
            int t = def.Tier;
            AddUpgrade(fs, t, "Cameras", Economy.UpgradePrice(15000, t), Lang.T("office.upgrade.cameras.effect"), fs.Cameras, () => fs.Cameras = true);
            AddUpgrade(fs, t, "Reinforced Doors", Economy.UpgradePrice(20000, t), Lang.T("office.upgrade.doors.effect"), fs.Doors, () => fs.Doors = true);
            AddUpgrade(fs, t, "Floodlights", Economy.UpgradePrice(10000, t), Lang.T("office.upgrade.floodlights.effect"), fs.Floodlights, () => fs.Floodlights = true);
            AddUpgrade(fs, t, "Armory", Economy.UpgradePrice(30000, t), Lang.T("office.upgrade.armory.effect"), fs.Armory, () => fs.Armory = true);
        }

        /// <summary>The shown name of an upgrade; the English name stays its id (Economy.CanInstall, the log).</summary>
        private static string UpgradeLabel(string name)
        {
            switch (name)
            {
                case "Cameras": return Lang.T("office.upgrade.cameras");
                case "Reinforced Doors": return Lang.T("office.upgrade.doors");
                case "Floodlights": return Lang.T("office.upgrade.floodlights");
                case "Armory": return Lang.T("office.upgrade.armory");
                default: return name;
            }
        }

        private void AddUpgrade(FrontState fs, int tier, string name, int price, string effect, bool owned, Action install)
        {
            if (owned) return; // listed together on the Upgrades line
            if (!Economy.CanInstall(name, tier)) return; // too small a place for it
            NativeItem row = Row(UpgradeLabel(name), Lang.T("office.upgrade.permanent", "effect", effect), Money(price));
            row.Activated += (s, a) => Safe("upgrade", () =>
            {
                if (Game.Player.Money < price) { GTA.UI.Notification.Show(Lang.T("office.upgrade.needCash", "cash", Money(price), "upgrade", Lang.Lower(UpgradeLabel(name)))); return; }
                Game.Player.Money -= price;
                Sounds.Play(Cue.Purchase);
                install();
                Log.Write("Office: bought " + name + " at " + fs.Id);
                Changed(true);
            });
            _detail.Add(row);
        }

        /// <summary>Shooting, Strength, Stamina and Stealth as bars, like the player's Skills screen.</summary>
        private static NativeItem SkillsRow(GuardState g, string note)
        {
            NativeItem row = Info(Lang.T("office.skills.title"), Lang.T("office.skills.desc", "shooting", g.Shooting, "strength", g.Strength, "stamina", g.Stamina,
                "stealth", g.Stealth, "note", note), Lang.T("office.skills.overall", "n", Stats.Overall(g)));
            row.Panel = new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.shooting"), g.Shooting), new NativeStatsInfo(Lang.T("office.stat.strength"), g.Strength),
                                             new NativeStatsInfo(Lang.T("office.stat.stamina"), g.Stamina), new NativeStatsInfo(Lang.T("office.stat.stealth"), g.Stealth));
            return row;
        }

        private void DetailGuard(Empire e, GuardState g)
        {
            Rank rank = (Rank)g.Rank;
            int next = Economy.NextRankXp(rank);
            SetTitles(_detail, g.First + " " + g.Last, ((string.IsNullOrEmpty(g.Nick) ? "" : "\"" + g.Nick + "\" · ") + Economy.RankName(rank)).ToUpperInvariant());

            NativeItem header = Info(Economy.TraitName((Trait)g.Trait), Lang.T("office.guard.record", "effect", Economy.TraitEffect((Trait)g.Trait), "kills", g.Kills, "defenses", g.Defenses,
                "progress", next > 0 ? Lang.T("office.guard.xp", "xp", g.Xp, "next", next) : Lang.T("office.guard.topRank")), Economy.RankName(rank));
            header.Panel = new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.rank"), Bar((int)rank + 1, 4)), new NativeStatsInfo(Lang.T("office.stat.experience"), next > 0 ? Bar(g.Xp, next) : 100));
            _detail.Add(header);
            if (!string.IsNullOrEmpty(g.FromCrew))
            {
                CrewDef from = _content.Crew(g.FromCrew);
                _detail.Add(Info(Lang.T("office.turncoat.title"), Lang.T("office.turncoat.from", "crew", from != null ? from.Tagged : g.FromCrew), ""));
            }
            _detail.Add(SkillsRow(g, Lang.T("office.guard.skillsNote")));

            // Post: the reserve, or any post at a front you own (taking an occupied one swaps the two).
            var targets = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(null, -1) };
            var labels = new List<string> { Lang.T("office.guard.reserve") };
            int selected = 0;
            foreach (FrontDef def in _content.Fronts)
            {
                if (!e.PlayerOwns(def.Id)) continue;
                for (int post = 0; post < def.Capacity; post++)
                {
                    GuardState there = e.AtPost(def.Id, post);
                    if (g.Front == def.Id && g.Post == post) selected = labels.Count;
                    targets.Add(new KeyValuePair<string, int>(def.Id, post));
                    labels.Add(there != null && there != g ? Lang.T("office.post.swap", "front", def.ShortName, "n", post + 1, "name", there.First) : Lang.T("office.post.at", "front", def.ShortName, "n", post + 1));
                }
            }
            var postItem = new NativeListItem<string>(Lang.T("office.guard.post.title"), Lang.T("office.guard.post.desc"), labels.ToArray());
            postItem.SelectedIndex = selected;
            postItem.ItemChanged += (s, a) => Safe("reassign", () =>
            {
                KeyValuePair<string, int> t = targets[postItem.SelectedIndex];
                if (t.Key == null) e.SendToReserve(g); else e.Assign(g, t.Key, t.Value);
                Changed(true);
            });
            _detail.Add(postItem);

            int escorts = e.EscortCount(), held = e.OwnedCount();
            int slots = FrontsAndRivals.Spawn.EscortRules.Slots(held), nextAt = FrontsAndRivals.Spawn.EscortRules.NextAt(held);
            bool trusted = FrontsAndRivals.Spawn.EscortRules.Trusted(g.Rank);
            string why = slots == 0 ? Lang.T("office.escort.notYet", "first", FrontsAndRivals.Spawn.EscortRules.FirstAt, "held", held)
                : !trusted ? Lang.T("office.escort.notTrusted", "name", g.ShortName)
                : !g.Escort && escorts >= slots ? (nextAt > 0 ? Lang.Plural("office.escort.fullNext", slots, "at", nextAt) : Lang.Plural("office.escort.full", slots))
                : nextAt > 0 ? Lang.T("office.escort.howNext", "n", slots, "at", nextAt) : Lang.T("office.escort.how", "n", slots);
            string elsewhere = EscortElsewhere(g);
            if (elsewhere != null) why = Lang.T("office.escort.withOther", "who", elsewhere);
            else if (_config.BodyguardsStayWithCharacter && slots > 0 && trusted)
                why += " " + Lang.T(!g.Escort && escorts >= slots ? "office.escort.shared" : "office.escort.staysWith");
            var guard = new NativeCheckboxItem(Lang.T("office.guard.bodyguard"), why, g.Escort);
            guard.Enabled = g.Escort || (g.Status == GuardStatus.Active && trusted && escorts < slots);
            guard.CheckboxChanged += (s, a) => Safe("bodyguard", () =>
            {
                if (!e.SetEscort(g, guard.Checked, FrontsAndRivals.Spawn.Escorts.CharacterNow())) { GTA.UI.Notification.Show(why); }
                else
                {
                    GTA.UI.Notification.Show(guard.Checked ? Lang.T("office.escort.coming", "name", g.ShortName) : Lang.T("office.escort.goingBack", "name", g.ShortName));
                    if (guard.Checked) Tips.Show(Tip.Bodyguard);
                }
                Changed(true);
            });
            if (_config.Bodyguards) _detail.Add(guard);

            int price = e.WeaponUpgradePrice(g);
            Weapon w = (Weapon)g.Weapon;
            NativeItem weapon;
            if (price > 0 && Empire.WeaponLocked(g))
            {
                Weapon locked = w + 1;
                weapon = Row(Lang.T("office.weapon.next", "gun", Economy.WeaponName(locked)), Lang.T("office.weapon.locked", "current", Economy.WithArticle(w),
                    "rank", Economy.RankName(Economy.RankFor(locked)), "next", Economy.WithArticle(locked)), Economy.RankName(Economy.RankFor(locked)));
                weapon.Enabled = false;
            }
            else if (price > 0)
            {
                Weapon nextGun = w + 1;
                weapon = Row(Lang.T("office.weapon.buy", "gun", Economy.WeaponName(nextGun)),
                    Lang.T("office.weapon.buyDesc", "current", Economy.WithArticle(w), "power", DefenseRating.WeaponPower(w).ToString("0.0#"),
                    "gun", Economy.WeaponName(nextGun), "nextPower", DefenseRating.WeaponPower(nextGun).ToString("0.0#"),
                    "step", (int)nextGun, "top", (int)DefenseRating.TopWeapon), Money(price));
            }
            else weapon = Row(Lang.T("office.weapon.best.title"), Lang.T("office.weapon.best.desc"), Lang.T("office.weapon.best.badge"));
            weapon.Activated += (s, a) => Safe("weapon", () =>
            {
                int cost = e.WeaponUpgradePrice(g);
                if (cost <= 0) return;
                if (Game.Player.Money < cost) { GTA.UI.Notification.Show(Lang.T("office.weapon.needCash", "cash", Money(cost))); return; }
                Game.Player.Money -= cost;
                Sounds.Play(Cue.Purchase);
                e.UpgradeWeapon(g);
                Changed(true);
            });
            weapon.Enabled = price > 0 && !Empire.WeaponLocked(g);
            _detail.Add(weapon);

            NativeItem armour = g.Vest ? Info(Lang.T("office.armour.title"), Lang.T("office.armour.wornDesc"), Lang.T("office.armour.worn"))
                : Row(Lang.T("office.armour.buy"), Lang.T("office.armour.buyDesc"), Money(Economy.VestPrice));
            if (!g.Vest)
                armour.Activated += (s, a) => Safe("vest", () =>
                {
                    if (Game.Player.Money < Economy.VestPrice) { GTA.UI.Notification.Show(Lang.T("office.armour.needCash", "cash", Money(Economy.VestPrice))); return; }
                    Game.Player.Money -= Economy.VestPrice;
                    g.Vest = true;
                    Sounds.Play(Cue.Purchase);
                    Changed(true);
                });
            else armour.Enabled = false;
            _detail.Add(armour);

            NativeItem letGo = Row(_letGoArmed == g.Id ? Lang.T("office.fire.confirm", "name", g.First) : Lang.T("office.fire.title"),
                Lang.T("office.fire.desc"), "");
            letGo.Activated += (s, a) => Safe("fire", () =>
            {
                if (_letGoArmed != g.Id) { _letGoArmed = g.Id; _rebuild = true; return; }
                e.LetGo(g);
                Sounds.Play(Cue.Purchase);
                GTA.UI.Notification.Show(Lang.T("office.fire.done", "name", g.ShortName));
                Log.Write("Office: fired guard " + g.Id + " " + g.FullName);
                _letGoArmed = 0;
                Focus(1);
                Changed(true);
            });
            _detail.Add(letGo);
        }

        // ---------- rivals ----------

        private void ListRivals(Empire e)
        {
            SetTitles(_list, Lang.T("office.rivals.title"), Lang.T("office.rivals.subtitle"));
            foreach (CrewState c in e.State.Crews)
            {
                CrewDef def = _content.Crew(c.Id);
                if (def == null) continue;
                int held = 0;
                foreach (FrontState f in e.State.Fronts) if (f.Owner == c.Id) held++;
                bool quiet = Nemesis.IsQuiet(c, e.State.Day);
                string desc = Lang.Plural("office.rivals.rowDesc", held, "style", def.Style, "status", quiet ? Lang.T("office.rivals.quietDesc") : Lang.T("office.rivals.selectDesc"));
                NativeItem row = Row(def.Name, desc, (quiet ? Lang.T("office.rivals.quiet") : Nemesis.AngerLabel(c.Grudge)) + Open);
                AddListRow(row, c, true);
            }
        }

        private void DetailCrew(Empire e, CrewState c)
        {
            CrewDef def = _content.Crew(c.Id);
            SetTitles(_detail, def.Name, def.Style.ToUpperInvariant());
            NativeItem header = Info(Lang.T("office.crew.lastMove"), string.IsNullOrEmpty(c.LastMove) ? Lang.T("office.crew.noMove") : c.LastMove + ".", Nemesis.AngerLabel(c.Grudge));
            header.Panel = new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.anger"), c.Grudge), new NativeStatsInfo(Lang.T("office.stat.manpower"), Bar(c.Manpower, Nemesis.MaxManpower)));
            _detail.Add(header);

            if (!string.IsNullOrEmpty(c.FeudWith))
            {
                CrewDef enemy = _content.Crew(c.FeudWith);
                NativeItem feud = Info(Lang.T("office.crew.atWar.title"), Lang.T("office.crew.atWar.desc", "crew", enemy != null ? enemy.Tagged : c.FeudWith),
                    enemy != null ? enemy.Name : c.FeudWith);
                feud.Enabled = false;
                _detail.Add(feud);
            }

            CrewMember boss = c.Boss;
            if (boss != null) _detail.Add(MemberRow(boss, Lang.T("office.crew.boss")));
            foreach (CrewMember m in c.Lieutenants()) _detail.Add(MemberRow(m, Lang.T("office.crew.lieutenant")));
            foreach (CrewMember m in c.Members)
            {
                if (m.Alive) continue;
                NativeItem dead = Row(m.DisplayName, m.Log.Count > 0 ? m.Log[m.Log.Count - 1] : Lang.T("office.crew.deadDesc"), Lang.T("office.crew.dead"));
                dead.Enabled = false;
                _detail.Add(dead);
            }

            FrontDef theirs = null;
            foreach (FrontState f in e.State.Fronts) if (f.Owner == c.Id) { theirs = _content.Front(f.Id); break; }
            NativeItem waypoint = Row(Lang.T("office.crew.waypoint.title"),
                theirs != null ? Lang.T("office.crew.waypoint.desc", "front", theirs.Name) : Lang.T("office.crew.waypoint.none"), "");
            waypoint.Enabled = theirs != null && theirs.Door.IsSet;
            waypoint.Activated += (s, a) =>
            {
                GTA.World.WaypointPosition = new Vector3(theirs.Door.X, theirs.Door.Y, theirs.Door.Z);
                GTA.UI.Notification.Show(Lang.T("office.crew.waypoint.set", "front", theirs.Name, "crew", def.Tagged));
            };
            _detail.Add(waypoint);
        }

        private static NativeItem MemberRow(CrewMember m, string role)
        {
            string last = m.Log.Count > 0 ? " " + m.Log[m.Log.Count - 1] : "";
            string scars = m.Scars.Count > 0 ? Lang.T("list.sep") + Lang.Plural("office.member.scars", m.Scars.Count) : "";
            return Info(m.DisplayName, Lang.T("office.member.desc", "role", role, "trait", m.LeaderTrait, "rep", m.Rep, "scars", scars, "last", last), Lang.T("office.member.badge", "role", role, "rep", m.Rep));
        }

        private void DetailRecruit(Empire e, GuardState offer)
        {
            Trait t = (Trait)offer.Trait;
            SetTitles(_detail, offer.First + " " + offer.Last, (string.IsNullOrEmpty(offer.Nick) ? "" : "\"" + offer.Nick + "\" · ") + Lang.T("office.recruit.subtitle"));
            if (!string.IsNullOrEmpty(offer.FromCrew))
            {
                CrewDef from = _content.Crew(offer.FromCrew);
                _detail.Add(Info(Lang.T("office.turncoat.title"), Lang.T("office.turncoat.from", "crew", from != null ? from.Tagged : offer.FromCrew), from != null ? from.Name : offer.FromCrew));
            }
            _detail.Add(Info(Economy.TraitName(t), Economy.TraitEffect(t), ""));
            _detail.Add(SkillsRow(offer, Lang.T("office.recruit.skillsNote")));
            _detail.Add(Info(Lang.T("office.recruit.wage.title"), Lang.T("office.recruit.wage.desc", "n", Economy.FreePayroll),
                Lang.T("office.perDay", "cash", Money(Economy.WageFor(Rank.Recruit, e.LivingCount() + 1, 1.0)))));
            _detail.Add(Info(Lang.T("office.recruit.startsWith.title"), Lang.T("office.recruit.startsWith.desc"), Lang.T("office.recruit.startsWith.badge")));
            int price = e.OfferPrice(offer);
            NativeItem hire = Row(Lang.T("office.recruit.hire.title", "cash", Money(price)), Lang.T("office.recruit.hire.desc"), Money(price));
            hire.Activated += (s, a) => Safe("hire", () => Hire(e, offer));
            _detail.Add(hire);
        }

        private void Hire(Empire e, GuardState offer)
        {
            int price;
            Empire.HireResult r = e.Hire(offer, Game.Player.Money, out price);
            switch (r)
            {
                case Empire.HireResult.Ok:
                    Game.Player.Money -= price;
                    Sounds.Play(Cue.Purchase);
                    Log.Write("Office: hired " + offer.FullName + " for " + price);
                    GTA.UI.Notification.Show(Lang.T("office.recruit.hired", "name", Short(offer)));
                    Tips.Show(Tip.Posting);
                    Focus(1);
                    Changed(false);
                    break;
                case Empire.HireResult.NotEnoughCash: GTA.UI.Notification.Show(Lang.T("office.recruit.needCash", "cash", Money(price), "name", offer.First)); break;
                case Empire.HireResult.ReserveFull: GTA.UI.Notification.Show(Lang.T("office.recruit.reserveFull")); break;
                case Empire.HireResult.RosterFull: GTA.UI.Notification.Show(Lang.T("office.recruit.rosterFull", "n", Empire.MaxRoster)); break;
            }
        }

        private const string CrewStylesPage = "__crewStyles";

        private static string StylesBadge(Empire e)
        {
            List<string> eff = CrewColors.EffectiveStyles(e.State.CrewStyles, e.State.CrewStyle);
            string first = CrewColors.StyleLabel(eff[0]);
            return eff.Count == 1 ? first : Lang.T("office.settings.styles.more", "first", first, "extra", eff.Count - 1);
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
                        GTA.UI.Notification.Show(Lang.T("office.settings.styles.needOne"));
                        _rebuild = true;
                        return;
                    }
                    e.State.CrewStyles = next;
                    e.State.CrewStyle = next[0]; // keep legacy single-style field synced for older versions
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
    }
}
