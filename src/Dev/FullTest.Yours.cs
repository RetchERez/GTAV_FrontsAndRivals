// Fronts & Rivals dev tools: the part of the Full Test that does what used to be checked by hand: opening the Office
// with the controller, the phone and the key, hiring, raiding and changing the language from the Office's own rows, a
// mission starting (the mod is told there's one for a few seconds; the game's own mission flag is never touched), and a real switch to another character and back.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GTA;
using GTA.Math;
using GTA.Native;
using FrontsAndRivals.UI;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using FrontsAndRivals.Spawn;

namespace FrontsAndRivals.Dev
{
    public sealed partial class AutoTest
    {
        private bool _expectPause;   // this stage closes the gate on purpose, so that doesn't cancel the test
        private bool _holdButtons, _buttonsSeen;
        private string _returnCharacter;

        private int _stuckSince;

        /// <summary>What the mod is told is going on while no real pause is: only the mission stage sets it.</summary>
        public PauseReason Pretend { get; private set; }

        /// <summary>Every 0.5 s while the mod is paused. Only a stage that paused it on purpose goes on; a pause nobody
        /// asked for that lasts ends the test and puts everything back, so it can never hang.</summary>
        public void UpdatePaused()
        {
            if (!Running || _h.Gate() == PauseReason.None) { _stuckSince = 0; return; }
            if (_expectPause) { _stuckSince = 0; Update(); return; }
            if (_stuckSince == 0) _stuckSince = Game.GameTime;
            else if (Game.GameTime - _stuckSince > 20000) Cancel("the game was busy for 20 seconds (" + _h.Gate() + ")");
        }

        /// <summary>Every tick: RB + D-pad Left held down, for the controller check.</summary>
        private void HoldOfficeButtons()
        {
            if (_h.Office.IsOpen) _holdButtons = false; // let go at once, or it would close again
            if (!_holdButtons) return;
            if (Game.IsControlPressed(GTA.Control.FrontendLeft) && Game.IsControlPressed(GTA.Control.FrontendRb)
                && (Game.IsControlJustPressed(GTA.Control.FrontendLeft) || Game.IsControlJustPressed(GTA.Control.FrontendRb))) _buttonsSeen = true;
            Game.SetControlValueNormalized(GTA.Control.FrontendLeft, 1f);
            Game.SetControlValueNormalized(GTA.Control.FrontendRb, 1f);
        }

        // ---------------------------------------------------------------- the Office, your way

        private void AddOfficeYourWay()
        {
            if (!_h.Config.OfficeButton) Note("The controller's Office button is off in the INI, so it wasn't tested.");
            else
                Add("The Office with the controller", 10, () =>
                {
                    _h.Office.Close();
                    _buttonsSeen = false;
                    _holdButtons = true;
                    _undo.Add(() => { _holdButtons = false; _h.Office.Close(); });
                }, () =>
                {
                    if (_h.Office.IsOpen) { Result(true, "Office: RB + D-pad Left opens it"); return true; }
                    if (InStage < 2000) return false;
                    bool pad = Game.LastInputMethod == InputMethod.GamePad;
                    if (_buttonsSeen && pad) Result(false, "Office: RB + D-pad Left were pressed, but it didn't open");
                    else Note("The controller's Office button wasn't tested: " + (pad ? "the game didn't take the pressed buttons." : "you started the test with the keyboard. Start it with the controller to test this too."));
                    return true;
                });

            if (!_h.PhoneContact()) Note("The phone contact isn't there, so the call wasn't tested.");
            else
                Add("Calling The Office", 20, () =>
                {
                    _h.Office.Close();
                    _undo.Add(_h.Office.Close);
                    _h.CallOffice();
                }, () =>
                {
                    if (!_h.Office.IsOpen || InStage < 3500) return false; // the phone goes away after the call
                    Result(true, "Phone: calling The Office opens it");
                    return true;
                });

            Keys key = _h.OfficeKey();
            if (key == Keys.None) { Note("No Office key is set in the INI, so it wasn't tested."); return; }
            Add("The Office with your key", 15, () =>
            {
                _h.Office.Close();
                _undo.Add(() => { GameKeys.Release(); _h.Office.Close(); });
            }, () =>
            {
                switch (_mark)
                {
                    case 0:
                        if (InStage < 1000) return false;
                        if (!GameKeys.Press(key)) { Note("The Office key wasn't tested: the game wasn't the window in front."); return true; }
                        _mark = 1;
                        return false;
                    case 1:
                        GameKeys.Release();
                        if (!_h.Office.IsOpen) return false;
                        Result(true, "Office: the " + key + " key opens it");
                        if (!GameKeys.Press(key)) { Note("Closing the Office with its key wasn't tested: the game wasn't the window in front."); return true; }
                        _mark = 2;
                        return false;
                    default:
                        GameKeys.Release();
                        if (_h.Office.IsOpen) return false;
                        Result(true, "Office: the " + key + " key closes it again");
                        return true;
                }
            });
        }

        // ---------------------------------------------------------------- choosing things in the Office

        private void AddOfficeChoices()
        {
            int people = 0, cash = 0, price = 0;
            GuardState offer = null;
            Add("Hiring from the Office", 15, () =>
            {
                Empire e = _h.Empire();
                foreach (GuardState g in e.FreeGuards().Take(2).ToList()) e.LetGo(g); // room in the reserve
                e.RefreshOffers(new Random(9), e.State.Day);
                Game.Player.Money = Math.Max(Game.Player.Money, 100000); // your own cash comes back at the end
                offer = e.State.Offers.First();
                price = e.OfferPrice(offer);
                people = e.State.Guards.Count; cash = Game.Player.Money;
                _undo.Add(_h.Office.Close);
                _h.Office.TestPage("Hire");
            }, () =>
            {
                Empire e = _h.Empire();
                if (_mark == 0 && InStage > 1500)
                {
                    bool opened = _h.Office.TestOpen(k => k == offer);
                    bool chosen = opened && _h.Office.TestChoose(Lang.T("office.recruit.hire.title", "cash", "$" + price.ToString("N0")));
                    if (!chosen) { Result(false, "Hiring from the Office: " + (opened ? "the Hire row" : "the recruit's page") + " can't be chosen"); return true; }
                    _mark = 1;
                    return false;
                }
                if (_mark == 0 || InStage < 3000) return false;
                int paid = cash - Game.Player.Money;
                Result(e.State.Guards.Contains(offer) && e.State.Guards.Count == people + 1 && paid == price,
                       "Hiring from the Office: " + offer.First + " joined and $" + paid + " was paid" + (paid == price ? "" : " instead of $" + price));
                if (offer.Rank < 1) offer.Rank = 1;
                return true;
            });

            AddOfficePages();

            if (!_h.Config.Raids) Note("Raids are off in the INI, so sending one from the Office wasn't tested.");
            else
                Add("A raid from the Office", 20, () =>
                {
                    EmpireState s = _h.Empire().State;
                    s.Raid = null; s.LastRaidDay = s.Day - 1; s.Attack = null;
                    _undo.Add(() => { if (_h.Empire().State.Raid != null) _h.Empire().CancelRaid(); _h.Office.Close(); });
                    _h.Office.TestPage("Fronts");
                }, () =>
                {
                    Empire e = _h.Empire();
                    if (_mark == 0 && InStage > 2000)
                    {
                        int plain = _h.Office.TestNotBold();
                        Result(plain == 0, "Office: every place name in the Fronts list is bold" + (plain > 0 ? ", except " + plain : ""));
                        Picture("the Fronts list");
                        if (!_h.Office.TestOpen(k => k == _rival)) { Result(false, "A raid from the Office: the " + _rival.ShortName + " isn't in the Fronts list"); return true; }
                        _mark = 1;
                        return false;
                    }
                    if (_mark == 1 && InStage > 4000)
                    {
                        Picture("a rival front's page");
                        string blocked = e.RaidBlocked(_rival);
                        if (!_h.Office.TestChoose(Lang.T("office.raid.send.title"))) { Result(false, "A raid from the Office: it can't be sent (" + (blocked ?? "the row isn't there") + ")"); return true; }
                        Result(e.State.Raid != null && e.State.Raid.Front == _rival.Id, "A raid from the Office: your people set off for the " + _rival.ShortName);
                        _mark = 2;
                        return false;
                    }
                    if (_mark < 2 || InStage < 6000) return false;
                    bool back = _h.Office.TestChoose(Lang.T("office.raid.callBack.title"));
                    Result(back && e.State.Raid == null, "A raid from the Office: it can be called back");
                    int waited = OnScreen.Waiting;
                    _h.Office.Close();
                    Result(waited > 0 && OnScreen.Waiting == 0, "Office: no messages cover it; its replies wait and show once it closes (" + waited + " waited)");
                    return true;
                });

            Add("Changing the language in the Office", 20, () =>
            {
                string was = _h.LanguageNow(), file = Path.Combine(Folder, "language.txt");
                bool had = File.Exists(file);
                _undo.Add(() =>
                {
                    _h.Office.Close();
                    _h.LanguageSet(was);
                    if (!had && File.Exists(file)) File.Delete(file); // you never chose one: the INI or the game decides again
                });
                _h.Office.TestPage("Settings");
            }, () =>
            {
                if (_mark == 0 && InStage > 1500)
                {
                    string code = Lang.Current == "de" ? "fr" : "de", name = Lang.Names[Array.IndexOf(Lang.Codes, code)];
                    bool set = _h.Office.TestSet(Lang.T("office.settings.language.title"), name);
                    Result(set && Lang.Current == code && _h.LanguageNow() == code, "Office: choosing " + name + " changes the whole mod to it at once");
                    _mark = 1;
                    return false;
                }
                if (_mark == 0 || InStage < 3500) return false;
                Result(_h.Office.IsOpen && _h.Office.TestTitle == Lang.T("office.title"), "Office: it stays open and is titled \"" + Lang.T("office.title") + "\" in that language");
                Picture("the Office in another language");
                return true;
            });
        }

        /// <summary>Each page lists what it should and nothing more, and the highlighted row can always be read.</summary>
        private void AddOfficePages()
        {
            FrontDef mine = null;
            var fell = new List<string>();
            string fallen = Lang.T("office.guards.fallen"), fill = Lang.T("office.fill.title"), arm = Lang.T("office.arm.title"), vest = Lang.T("office.vest.title");
            int next = 0, presses = 0;
            Func<string[]> titles = () => _h.Office.TestShown.Items.Select(r => Paint.Plain(r.Title)).ToArray();
            Add("What the Office's pages list", 60, () =>
            {
                Empire e = _h.Empire();
                var rng = new Random(21);
                Game.Player.Money = Math.Max(Game.Player.Money, 500000); // your own cash comes back at the end
                fell.Clear();
                if (e.FreeGuards().Count > 5) e.LetGo(e.FreeGuards().Last()); // room in the reserve
                for (int i = 1; i <= 7; i++)
                {
                    GuardState g = e.Recruit(rng);
                    if (g == null) throw new InvalidOperationException("no room for another guard");
                    e.GuardDown(g, "the test", true, 0, 0);
                    g.FellDay = e.State.Day + i;
                    fell.Insert(0, g.FullName);
                }
                mine = _h.Content.Fronts.Where(f => e.PlayerOwns(f.Id)).OrderBy(f => f.Capacity).ThenBy(f => e.State.Guards.Count(g => g.Front == f.Id)).First();
                foreach (GuardState g in e.State.Guards.Where(g => g.Front == mine.Id).ToList()) e.SendToReserve(g);
                for (int i = 0; i < 8 && e.FreeGuards().Count < mine.Capacity; i++) e.Recruit(rng);
                e.Find(mine.Id).LastAttackCrew = null; // as if nobody had hit it yet
                next = 1500; presses = 0;
                _undo.Add(() =>
                {
                    _h.Office.Close();
                    foreach (GuardState g in _h.Empire().State.Guards.Where(g => g.Front == mine.Id).ToList()) { if (g.Rank < 1) g.Rank = 1; _h.Empire().SendToReserve(g); } // the next checks need people to spare
                });
                _h.Office.TestPage("Guards");
            }, () =>
            {
                if (InStage < next) return false;
                next = InStage + 1500;
                var shown = _h.Office.TestShown;
                string[] rows = titles();
                switch (_mark++)
                {
                    case 0:
                        string[] dead = shown.Items.Where(r => r.AltTitle == fallen).Select(r => Paint.Plain(r.Title)).ToArray();
                        Result(dead.SequenceEqual(fell.Take(5)), "Guards: only the last five who died are listed, newest first (" + dead.Length + " listed)");
                        _h.Office.TestPage("Overview");
                        return false;
                    case 1:
                        string[] want = new[] { "income", "wages", "net", "lastMidnight", "heat" }.Select(k => Lang.T("office.overview." + k + ".title")).ToArray();
                        Result(rows.Take(5).SequenceEqual(want) && !rows.Contains(Lang.T("office.guards.title")), "Overview: income, wages, net, last midnight and street heat, and nothing the first page already says");
                        Picture("the Overview");
                        return false;
                    case 2:
                        _h.Office.TestPage("Settings");
                        return false;
                    case 3:
                        Result(rows[0] == Lang.T("office.help.title") && rows[1] == Lang.T("office.settings.gameplay.title") && rows[rows.Length - 1] == Lang.T("office.settings.version.title"),
                               "Settings: How It Works comes first, then Gameplay, and the version is last");
                        Picture("Settings");
                        return false;
                    case 4:
                        _h.Office.TestPage("Fronts");
                        return false;
                    case 5:
                        Result(_h.Office.TestHighlightPlain(), "Office: the highlighted row is in plain text, so it can be read on white");
                        shown.SelectedIndex = 1;
                        return false;
                    case 6:
                        Result(Paint.Uncoloured(shown.Items[0].AltTitle) != shown.Items[0].AltTitle && _h.Office.TestHighlightPlain(), "Office: a row gets its colours back when you move on");
                        if (!_h.Office.TestOpen(k => k == mine)) { Result(false, "Your front's page: the " + mine.ShortName + " isn't in the Fronts list"); return true; }
                        return false;
                    case 7:
                        Result(rows[0] == Lang.T("office.stat.defense") && rows[1] == Lang.T("office.front.pays") && shown.Items[1].AltTitle.Contains("$"), "Your front's page: defense and pay are on two separate lines");
                        Result(!rows.Contains(Lang.T("office.lastAttack.title")), "Your front's page: no Last Attack line when nobody has hit it");
                        if (!_h.Office.TestChoose(fill)) { Result(false, "Your front's page: Fill Empty Posts can't be chosen"); return true; }
                        return false;
                    case 8:
                        Result(_h.Empire().EmptyPosts(mine.Id) == 0 && !rows.Contains(fill), "Your front's page: Fill Empty Posts fills them all, then goes away");
                        Result(shown.SelectedIndex == 0, "Your front's page: the highlight goes to the top after that, so a second press buys nothing");
                        return false;
                    case 9:
                        // Guns one step at a time until their rank allows no more, then vests.
                        if (presses++ < 8 && (_h.Office.TestChoose(arm) || _h.Office.TestChoose(vest))) { _mark = 9; return false; }
                        Result(!rows.Contains(arm) && !rows.Contains(vest) && _h.Empire().ArmFrontPrice(mine.Id) == 0 && _h.Empire().VestFrontPrice(mine.Id) == 0,
                               "Your front's page: Arm and Vest go away once everyone has the best they can carry");
                        Picture("your own front's page");
                        return false;
                    default:
                        return true;
                }
            });
        }

        // ---------------------------------------------------------------- a mission starts

        private void AddMission()
        {
            FrontDef wash = _h.Content.Front("carwash_handson");
            int since = 0, waiting = 0;
            Add("A mission starts", 60, () =>
            {
                StandAt(wash, 12f);
                _undo.Add(() => { Pretend = PauseReason.None; _expectPause = false; });
            }, () =>
            {
                switch (_mark)
                {
                    case 0:
                        if (InStage < 4000 || _h.Registry.PedCount == 0) return false;
                        _expectPause = true;
                        Pretend = PauseReason.Mission; // the game's own flag doesn't go off again when a script turns it on
                        _mark = 1;
                        return false;
                    case 1:
                        if (_h.Gate() != PauseReason.Mission) return false;
                        _h.SendMessage(Lang.T("main.office"), "Full Test", "This waited until the mission was over.");
                        _h.OpenOffice();
                        since = Game.GameTime;
                        _mark = 2;
                        return false;
                    case 2:
                        if (Game.GameTime - since < 6000) return false;
                        int near = GTA.World.GetNearbyPeds(Door(wash), 150f).Count(p => _h.Registry.Owns(p));
                        Result(_h.Registry.PedCount == 0 && _h.Registry.VehicleCount == 0 && near == 0, "Mission: the mod's people and cars are gone while it's on" + (near > 0 ? " (" + near + " still there)" : ""));
                        Result(!_h.Office.IsOpen, "Mission: the Office stays shut");
                        Result(_h.MessagesWaiting() > 0, "Mission: messages wait until it's over");
                        Picture("during a mission");
                        waiting = _h.MessagesWaiting();
                        Pretend = PauseReason.None;
                        since = Game.GameTime;
                        _mark = 3;
                        return false;
                    default:
                        if (_h.Gate() != PauseReason.None) return false;
                        _expectPause = false;
                        // The messages come one at a time, a good while apart, so it's enough that the first one came.
                        bool back = _h.Registry.PedCount > 0, told = _h.MessagesWaiting() < waiting;
                        int seconds = Math.Max(1, (Game.GameTime - since) / 1000);
                        if (!(back && told) && seconds < 35) return false;
                        Result(back && told, "Mission: " + (back && told ? "your people are back and the messages go on, " + seconds + " second" + (seconds == 1 ? "" : "s") + " after it ended"
                            : (back ? "" : "your people aren't back ") + (told ? "" : "no message came ") + "35 seconds after it ended"));
                        return true;
                }
            });
        }

        // ---------------------------------------------------------------- people who get stuck

        /// <summary>Attackers who can't get to the front never hold up the fight, and bodyguards always find their way back.</summary>
        private void AddStuck()
        {
            FrontDef wash = _h.Content.Front("carwash_handson");
            FrontDef site = null;
            bool asked = false, closer = false;
            int came = 0;
            Add("Attackers who get stuck", 200, () =>
            {
                Empire e = _h.Empire();
                EmpireState s = e.State;
                asked = closer = false; came = 0;
                // A front of yours where a fight can go live: none does right by a mission's start.
                site = _h.Content.Fronts.Where(f => e.PlayerOwns(f.Id) && f.IsScouted && !MissionStarts.Near(Door(f))).OrderBy(f => Door(f).DistanceTo(Door(wash))).First();
                StandAt(site, 10f);
                ReadyCrews(s);
                _undo.Add(() =>
                {
                    EmpireState now = _h.Empire().State;
                    if (now.Attack != null) StandAt(site, 10f);
                    foreach (CrewState c in now.Crews) c.QuietUntilDay = now.Day + 30; // no more attacks in the other checks
                });
            }, () =>
            {
                Empire e = _h.Empire();
                EmpireState s = e.State;
                if (!asked) { if (InStage < 3000) return false; asked = true; _h.Director.RequestForcedAttack(); return false; }
                AttackState a = s.Attack;
                if (a == null)
                {
                    if (_mark == 0) return false; // not planned yet
                    Result(_mark == 2 && e.PlayerOwns(site.Id), _mark == 2 ? "Attackers who get stuck: they gave up after a while and the front is " + (e.PlayerOwns(site.Id) ? "still yours" : "lost") : "Attackers who get stuck: the fight was over before they could be held up");
                    return true;
                }
                if (a.Phase == AttackPhase.Window) { a.Front = site.Id; a.Squad = Math.Max(a.Squad, 3); _mark = 1; return false; }
                Vector3 door = Door(site);
                List<Ped> them = CrewPeds(door, 700f, a.Crew);
                if (them.Count == 0) return false;
                came = Math.Max(came, them.Count);
                if (_mark == 1)
                {
                    // Their car can't move: it has to carry on from closer by.
                    foreach (Ped p in them)
                    {
                        float far = p.Position.DistanceTo(door);
                        if (p.IsInVehicle()) p.CurrentVehicle.IsPositionFrozen = far > 200f;
                        if (far < 150f) closer = true;
                    }
                    if (!closer) return false;
                    Result(true, "Attackers who get stuck: a car that couldn't move carried on near the front, " + came + " attackers");
                    _mark = 2;
                    return false;
                }
                // Now none of them can get there at all.
                Vector3 nowhere = GTA.World.GetNextPositionOnStreet(door + new Vector3(220f, 0f, 0f), true);
                int i = 0;
                foreach (Ped p in them)
                {
                    i++;
                    if (p.Position.DistanceTo(door) > 170f && !p.IsInVehicle()) continue;
                    p.IsPositionFrozen = false;
                    p.Position = nowhere + new Vector3(i * 1.5f, 0f, 0f);
                    p.IsPositionFrozen = true;
                }
                return false;
            });

            if (!_h.Config.Bodyguards) return;
            var crowd = new List<Ped>();
            int since = 0;
            Add("Bodyguards who get lost", 170, () =>
            {
                Empire e = _h.Empire();
                crowd.Clear();
                StandAt(wash, 12f);
                foreach (GuardState g in e.State.Guards) e.SetEscort(g, false);
                foreach (GuardState g in e.FreeGuards().Take(2).ToList()) e.SetEscort(g, true, Escorts.CharacterNow());
                if (e.EscortCount() != 2) throw new InvalidOperationException(e.EscortCount() + " of 2 bodyguards could be called");
                _h.Changed();
                _undo.Add(() =>
                {
                    Pretend = PauseReason.None; _expectPause = false;
                    foreach (Ped p in crowd) _h.Registry.Despawn(p);
                    crowd.Clear();
                    foreach (GuardState g in _h.Empire().State.Guards) _h.Empire().SetEscort(g, false);
                });
            }, () =>
            {
                List<Ped> with = WithYou();
                switch (_mark)
                {
                    case 0:
                        if (with.Count < 2 || InStage < 4000) return false;
                        foreach (Ped p in with) p.Position = GTA.World.GetNextPositionOnStreet(p.Position + new Vector3(300f, 0f, 0f), true);
                        since = Game.GameTime;
                        _mark = 1;
                        return false;
                    case 1:
                        if (Game.GameTime - since < 2000 || with.Count < 2) return false;
                        Result(true, "Bodyguards who get lost: left 300 m behind, both were back in " + (Game.GameTime - since) / 1000 + " s");
                        with[0].Delete(); // as if the game or another mod had removed them
                        since = Game.GameTime;
                        _mark = 2;
                        return false;
                    case 2:
                        if (Game.GameTime - since < 2000 || with.Count < 2) return false;
                        Result(true, "Bodyguards who get lost: one the game removed was back in " + (Game.GameTime - since) / 1000 + " s");
                        // A full street: more of the mod's people about than bodyguards used to wait for.
                        Model m = with[1].Model;
                        for (int i = 0; i < 30 && _h.Registry.PedCount < 22; i++)
                        {
                            Ped p = GTA.World.CreatePed(m, Door(wash) + new Vector3(i % 6 * 1.5f - 4f, 6f + i / 6 * 1.5f, 0f));
                            if (p == null) break;
                            p.RelationshipGroup = Factions.Guards;
                            _h.Registry.Track(p);
                            p.Task.StandStill(-1);
                            crowd.Add(p);
                        }
                        with[0].Delete();
                        since = Game.GameTime;
                        _mark = 3;
                        return false;
                    case 3:
                        if (Game.GameTime - since < 2000 || with.Count < 2) return false;
                        Result(true, "Bodyguards who get lost: on a full street (" + _h.Registry.PedCount + " people) the missing one was back in " + (Game.GameTime - since) / 1000 + " s");
                        // A street event sends them away, and the first time a tip says why.
                        _h.Empire().State.TipsSeen &= ~(int)FrontsAndRivals.UI.Tip.StreetEvent;
                        _expectPause = true;
                        Pretend = PauseReason.RandomEvent;
                        since = Game.GameTime;
                        _mark = 4;
                        return false;
                    case 4:
                        if (Game.GameTime - since < 3000) return false;
                        bool told = GTA.UI.Screen.IsHelpTextDisplayed && (_h.Empire().State.TipsSeen & (int)FrontsAndRivals.UI.Tip.StreetEvent) != 0;
                        if (_h.Config.Tips && !told && Game.GameTime - since < 15000) return false; // another tip may be up first
                        Result(with.Count == 0, "Street event: your bodyguards keep away from it");
                        if (_h.Config.Tips) Result(told, "Street event: the first time, a tip says why");
                        Picture("a street event");
                        since = Game.GameTime;
                        _mark = 5;
                        return false;
                    case 5:
                        if (Game.GameTime - since < 1500) return false; // the picture first
                        Pretend = PauseReason.None;
                        since = Game.GameTime;
                        _mark = 6;
                        return false;
                    default:
                        if (_h.Gate() != PauseReason.None || with.Count < 2) return false;
                        _expectPause = false;
                        Result(true, "Street event: both were back " + Math.Max(1, (Game.GameTime - since) / 1000) + " s after it ended");
                        return true;
                }
            });
        }

        // ---------------------------------------------------------------- another character

        private static Keys KeyFor(string character) { return character == "michael" ? Keys.F5 : character == "franklin" ? Keys.F6 : Keys.F7; }

        private void AddSwitch()
        {
            if (!_h.Config.Bodyguards) return;
            FrontDef wash = _h.Content.Front("carwash_handson");
            string from = null, to = null;
            int pressed = 0, presses = 0, there = 0, asked = 0;
            // Presses the character's key until the game starts switching, a little longer each time. False once it clearly won't.
            Func<string, bool> ask = character =>
            {
                if (Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS) || Escorts.CharacterNow() == character) { GameKeys.Release(); return true; }
                if (presses > 0 && Game.GameTime - pressed > 700 * presses) GameKeys.Release();
                if (presses > 0 && Game.GameTime - pressed < 4000) return true;
                if (presses == 2) return false;
                if (GameKeys.Press(KeyFor(character))) { presses++; pressed = Game.GameTime; }
                else if (Game.GameTime - asked > 12000) return false; // the game isn't the window in front
                return true;
            };
            Add("Switching character", 240, () =>
            {
                Empire e = _h.Empire();
                from = Escorts.CharacterNow();
                to = from == "franklin" ? "michael" : "franklin";
                pressed = presses = there = 0;
                StandAt(wash, 12f);
                foreach (GuardState g in e.State.Guards) e.SetEscort(g, false);
                foreach (GuardState g in e.FreeGuards().Take(2).ToList()) e.SetEscort(g, true, from);
                if (e.EscortCount() != 2) throw new InvalidOperationException(e.EscortCount() + " of 2 bodyguards could be called");
                _h.Changed();
                _undo.Add(() =>
                {
                    GameKeys.Release();
                    _expectPause = false;
                    foreach (GuardState g in _h.Empire().State.Guards) _h.Empire().SetEscort(g, false);
                });
            }, () =>
            {
                Empire e = _h.Empire();
                Ped me = Game.Player.Character;
                string a = Escorts.CharacterName(from), b = Escorts.CharacterName(to);
                bool settled = _h.Gate() == PauseReason.None && !Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS);
                switch (_mark)
                {
                    case 0:
                        if (Beside() < 2 || InStage < 4000) return false;
                        _expectPause = true;
                        me.IsInvincible = false; // not left on whoever you leave behind
                        asked = Game.GameTime;
                        _mark = 1;
                        return false;
                    case 1:
                        if (!ask(to))
                        {
                            me.IsInvincible = true;
                            Note("Switching character wasn't tested: the game didn't switch to " + b + " with " + KeyFor(to) + ". Early in the story there's nobody to switch to.");
                            return true;
                        }
                        if (Escorts.CharacterNow() != to || !settled) return false;
                        GameKeys.Release();
                        me.IsInvincible = true;
                        there = Game.GameTime;
                        _mark = 2;
                        return false;
                    case 2:
                        if (!settled || Game.GameTime - there < 9000) return false; // long enough for bodyguards to have come
                        bool stay = _h.Config.BodyguardsStayWithCharacter;
                        int along = Beside();
                        Result(along == (stay ? 0 : 2), "Switching character: " + along + " of " + a + "'s 2 bodyguards came along to " + b + (stay ? ", as it should be when they stay with who called them" : ", as the INI asks"));
                        if (stay) Result(e.State.Guards.Count(g => g.Escort && g.EscortWith == from) == 2, "Switching character: they're still " + a + "'s");
                        Picture("playing as " + b);
                        me.IsInvincible = false;
                        pressed = presses = 0;
                        asked = Game.GameTime;
                        _mark = 3;
                        return false;
                    case 3:
                        if (!ask(from)) { me.IsInvincible = true; Result(false, "Switching character: the game didn't switch back to " + a); return true; }
                        if (Escorts.CharacterNow() != from || !settled) return false;
                        GameKeys.Release();
                        me.IsInvincible = true;
                        me.Task.ClearAllImmediately(); // the game may have put you in a car or in the middle of something
                        StandAt(wash, 12f);
                        _expectPause = false;
                        _mark = 4;
                        return false;
                    default:
                        if (Beside() < 2) return false;
                        Result(true, "Switching character: back as " + a + ", with both bodyguards beside you again");
                        Picture("back with your bodyguards");
                        return true;
                }
            });
        }

        // ---------------------------------------------------------------- your own shots

        private readonly List<Ped> _foes = new List<Ped>();
        private int _mine;

        private void NewFight() { _foes.Clear(); _mine = 0; new WeaponAsset(WeaponHash.Pistol).Request(); }

        /// <summary>Shoots at each of them with bullets that are yours, as if you'd pulled the trigger, and counts who fell
        /// to you. After too long the rest just go down, so one stuck behind a wall can't stop the test.</summary>
        private void Shoot(List<Ped> people, bool giveUp)
        {
            Ped me = Game.Player.Character;
            foreach (Ped p in people) if (!_foes.Contains(p)) _foes.Add(p);
            for (int i = _foes.Count - 1; i >= 0; i--)
            {
                Ped p = _foes[i];
                if (!p.Exists()) { _foes.RemoveAt(i); continue; }
                if (!p.IsDead) continue;
                Entity k = p.Killer;
                if (k != null && k.Handle == me.Handle) _mine++;
                _foes.RemoveAt(i);
            }
            var gun = new WeaponAsset(WeaponHash.Pistol);
            if (!gun.IsLoaded) { gun.Request(); if (!giveUp) return; }
            foreach (Ped p in people)
            {
                if (p.IsDead) continue;
                if (giveUp) { p.Kill(); continue; }
                Vector3 head = p.Bones[Bone.SkelHead].Position;
                GTA.World.ShootBullet(head + p.ForwardVector * 0.7f, head, me, gun, 500, -1f);
            }
        }
    }
}
