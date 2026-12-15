// Fronts & Rivals: The Office, one GTA-style menu with submenus (like the Interaction Menu).
// Single column top-left, one level on screen at a time, Select to go in, Back to come out:
//   Office (sections)  ->  Fronts / Guards / Hire / Rivals / Messages / Overview / Settings  ->  detail page
// Split into partial files by area: OfficeMenu.cs (core & nav), OfficeMenu.Fronts.cs, OfficeMenu.Guards.cs, OfficeMenu.Settings.cs.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using GTA;
using GTA.Native;
using LemonUI;
using LemonUI.Elements;
using LemonUI.Menus;
using LemonUI.Scaleform;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;

namespace FrontsAndRivals.UI
{
    public sealed partial class OfficeMenu
    {
        private const int Rows = 12;          // like the game's own menus: scrolls past twelve rows
        private const float MenuWidth = 540f; // wider than the Interaction Menu (431): GTA's own font and size, with room so names and values never touch

        private enum Section { Overview, Fronts, Guards, Hire, Rivals, Messages, Settings }

        private const string ConfirmResetFronts = "confirm:resetfronts", ConfirmStartOver = "confirm:startover",
                             HowItWorks = "help:how", CrewStylesPage = "settings:crewStyles", RivalColoursPage = "settings:rivalColours", GameplayPage = "settings:gameplay";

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

#if DEVTOOLS
        /// <summary>Set when DevTools=true: Settings gets a "Dev Tools" row (the controller's way in).</summary>
        public Action OpenDevTools;
#endif

        /// <summary>Wipes the empire and starts again (Main keeps a copy of the old one).</summary>
        public Action StartOver;

        /// <summary>Gives the city back to the crews but keeps your people (Main does the world side).</summary>
        public Action ResetCity;

        /// <summary>Starts a raid on a rival front (Main supplies the clock). Returns false if it couldn't start.</summary>
        public Func<FrontDef, bool> StartRaid;

        /// <summary>The Language row: the current choice ("auto" or a code) and how to change it. Set by Main.</summary>
        public Func<string> LanguageNow;
        public Action<string> LanguageSet;

        /// <summary>Call in the Crew: null when they're on the way, or a lang key saying why not. Set by Main.</summary>
        public Func<string> CallCrew;
        /// <summary>True while a called-in crew can be sent home early. Set by Main.</summary>
        public Func<bool> CrewOut;
        /// <summary>Sends the called-in crew home right away. Set by Main.</summary>
        public Func<bool> DismissCrew;

        /// <summary>Set by Main: the message log (newest first).</summary>
        public Func<List<MessageEntry>> Messages;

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

            // Only one panel is visible at a time; lists and details are built on demand when opened or refreshed,
            // never rebuilt invisibly on every arrow press.
            for (int i = 0; i < _panels.Length; i++)
            {
                int index = i;
                _panels[i].Closing += (s, e) => OnBack(index, e);
            }
        }

        private Section? SectionAt(int index) { return index >= 0 && index < _sectionKeys.Count ? _sectionKeys[index] : null; }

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

        public void Close() { if (_open) CloseAll(); }

        public void Toggle() { if (_open) CloseAll(); else OpenOffice(); }

        /// <summary>Opens the Office (phone contact, hotkey).</summary>
        public void OpenOffice()
        {
            if (_empire() == null) { OnScreen.Feed(Lang.T("office.stillLoading")); return; }
            if (_open) return;
            _open = true;
            SharedMenu.Opened();
            Tips.Show(Tip.Office);
            _section = Section.Overview;
            Safe("open", () =>
            {
                BuildSections();
                _sections.SelectedIndex = 0;
                Section? first = SectionAt(0);
                if (first.HasValue) _section = first.Value;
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
            _section = Section.Fronts;
            _sections.SelectedIndex = Math.Max(0, _sectionKeys.IndexOf(Section.Fronts));
            BuildList(true);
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
            SharedMenu.Closed();
            _closingAll = true;
            foreach (NativeMenu m in _panels) m.Visible = false;
            _closingAll = false;
            OnScreen.Flush(); // replies that waited while it was open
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
            if (_open && SharedMenu.TakenOver) CloseAll(); // another mod's menu opened on top: one at a time
            // The feed sits on the same side of the screen: hidden while the Office is open, so it never covers a row.
            if (_open) Function.Call(Hash.THEFEED_HIDE_THIS_FRAME);
            if (_open && _rebuild)
            {
                _rebuild = false;
                int s = _sections.SelectedIndex, l = _list.SelectedIndex, d = _detail.SelectedIndex;
                int rows = _detail.Items.Count;
                string row = d >= 0 && d < rows ? Paint.Plain(_detail.Items[d].Title) : null;
                object activeKey = l >= 0 && l < _listKeys.Count ? _listKeys[l] : null;
                Safe("refresh", () =>
                {
                    BuildSections();
                    Restore(_sections, s);
                    if (_focus >= 1)
                    {
                        BuildList(false);
                        int found = activeKey != null ? _listKeys.IndexOf(activeKey) : -1;
                        if (found >= 0)
                        {
                            Restore(_list, found);
                        }
                        else
                        {
                            Restore(_list, l);
                            // The item whose detail page was open disappeared from this list (hired, fired): step back to the list
                            // rather than silently switching the detail page onto a different person.
                            if (_focus >= 2 && activeKey != null) { Focus(1); return; }
                        }
                    }
                    if (_focus >= 2) { BuildDetail(); Restore(_detail, SameRow(row, d, rows)); }
                });
            }
            PlainHighlight();
            // RB + D-pad Left closes the Office, so with RB held the D-pad leaves the highlighted setting alone.
            if (_open && _config.OfficeButton)
            {
                bool rb = Game.LastInputMethod == InputMethod.GamePad && Game.IsControlPressed(GTA.Control.FrontendRb);
                foreach (NativeMenu m in _panels) if (m.Visible) m.AcceptsInput = !rb;
            }
            Pool.Process();
        }

        /// <summary>Where the highlight goes after a page is redrawn: the row it was on. When that row is gone (a front's
        /// last empty post filled, an upgrade bought), the top, so pressing twice never buys whatever took its place. Other
        /// pages have rows that only change their words (Buy Pistol, then Buy Pump Shotgun): there it stays put.</summary>
        private int SameRow(string title, int index, int rowsBefore)
        {
            for (int i = 0; title != null && i < _detail.Items.Count; i++) if (Paint.Plain(_detail.Items[i].Title) == title) return i;
            return _section == Section.Fronts || _detail.Items.Count < rowsBefore ? 0 : index;
        }

        private NativeItem _plainRow;
        private string _plainTitle, _plainAlt;

        /// <summary>The highlighted row sits on white, where the crews' colours can't be read: its text loses them until
        /// you move on.</summary>
        private void PlainHighlight()
        {
            NativeMenu m = _panels[_focus];
            NativeItem now = _open && m.SelectedIndex >= 0 && m.SelectedIndex < m.Items.Count ? m.Items[m.SelectedIndex] : null;
            if (now == _plainRow) return;
            if (_plainRow != null) { _plainRow.Title = _plainTitle; _plainRow.AltTitle = _plainAlt; }
            _plainRow = now;
            if (now == null) return;
            _plainTitle = now.Title; _plainAlt = now.AltTitle;
            string title = Paint.Uncoloured(_plainTitle), alt = Paint.Uncoloured(_plainAlt);
            if (title != _plainTitle) now.Title = title;
            if (alt != _plainAlt) now.AltTitle = alt;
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

#if DEVTOOLS
        private static readonly System.Text.RegularExpressions.Regex Unfilled = new System.Text.RegularExpressions.Regex(
            @"\{[a-zA-Z_]+\}|\b(office|main|attack|world|spawn|data|ui|perk|list)\.[a-z][A-Za-z.]*[A-Za-z]\b");

        /// <summary>Dev test: builds every page without showing it, and reports any that fails or still has a {gap} or a
        /// line's key in its text. Nothing is chosen or changed. Returns how many pages were built.</summary>
        public int TestPages(Action<string> problem)
        {
            Close();
            Section was = _section;
            int pages = 1;
            try
            {
                try { BuildSections(); Look(_sections, "top level", problem); } catch (Exception ex) { problem("top level: " + ex.GetType().Name); }
                foreach (Section s in Enum.GetValues(typeof(Section)))
                {
                    _section = s;
                    pages++;
                    try { BuildList(true); Look(_list, s.ToString(), problem); } catch (Exception ex) { problem(s + ": " + ex.GetType().Name); continue; }
                    for (int i = 0; i < _listKeys.Count; i++)
                    {
                        if (_listKeys[i] == null) continue;
                        pages++;
                        try { _list.SelectedIndex = i; BuildDetail(); Look(_detail, s + " row " + (i + 1), problem); }
                        catch (Exception ex) { problem(s + " row " + (i + 1) + ": " + ex.GetType().Name); }
                    }
                }
            }
            finally { _section = was; _sections.Clear(); _list.Clear(); _listKeys.Clear(); _detail.Clear(); }
            return pages;
        }

        private static void Look(NativeMenu m, string where, Action<string> problem)
        {
            foreach (NativeItem item in m.Items)
                foreach (string text in new[] { item.Title, item.Description, item.AltTitle })
                    if (!string.IsNullOrEmpty(text) && Unfilled.IsMatch(text)) problem(where + ": " + text);
        }
#endif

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
            int bonus = Rules.Attacks.SquadBonus(e.State, _config.EmpirePressure);
            foreach (CrewDef crew in _content.Crews)
            {
                CrewState cs = Nemesis.Crew(e.State, crew.Id);
                int grudge = cs != null ? cs.Grudge : 0;
                int manpower = cs != null ? cs.Manpower : 10;
                int squad = crew.AdjustSquad(Resolver.SquadSize(def.Tier, grudge, manpower, bonus), manpower);
                double attack = Resolver.AttackStrength(squad, crew.SoldierPower * crew.ManStrength(squad), 10, false, grudge)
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

        /// <summary>An owner in its crew's map colour, using the game's own text colour codes.</summary>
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
            return Lang.T("office.post.at", "front", Paint.Place(def != null ? def.ShortName : g.Front), "n", g.Post + 1);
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
            Empire.Hint next = e.NextStep(_config.Raids, Hour());
            NativeItem step = Row("~h~" + next.Title + "~h~", Lang.T("office.nextStep.desc", "text", next.Text), "");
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
        }

        private void AddListRow(NativeItem item, object key, bool opensDetail)
        {
            if (opensDetail) { Opens(item); item.Activated += (s, a) => FocusRight(1); }
            _list.Add(item);
            _listKeys.Add(key);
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
            if (key is string && (string)key == RivalColoursPage) { DetailRivalColours(e); return; }
            if (key is string && (string)key == GameplayPage) { DetailGameplay(e); return; }
            if (key is FrontDef) DetailFront(e, (FrontDef)key);
            else if (key is CrewState) DetailCrew(e, (CrewState)key);
            else if (key is GuardState && _section == Section.Hire) DetailRecruit(e, (GuardState)key);
            else if (key is GuardState) DetailGuard(e, (GuardState)key);
        }
    }
}
