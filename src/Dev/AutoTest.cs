// Fronts & Rivals dev tools: "Auto-Test". One button, hands off for a few minutes: it plays through the mod's main
// systems on its own and logs PASS or FAIL for each, then puts everything back as it was (your empire, cash, position,
// the time of day). Steps: free roam check, taking a rival front, staffing it, a live defense, an attack while you're
// away, a raid, a midnight payout and a save. The full report goes to the log and to autotest-report.txt.
// A state machine stepped from the Streamer job: no Wait loops on the game thread. A mission or any pause cancels it,
// and it restores everything at once.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using FrontsAndRivals.Attacks;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using FrontsAndRivals.Spawn;

namespace FrontsAndRivals.Dev
{
    public sealed partial class AutoTest
    {
        /// <summary>What the test needs from Main.</summary>
        public sealed class Host
        {
            public Func<Empire> Empire;
            public ContentDb Content;
            public Registry Registry;
            public Director Director;
            public Func<long> Now;
            public Func<PauseReason> Gate;
            public Action SaveNow;
            public Func<string> SavePath;
            public Func<bool> Snapshot;   // copies the empire aside; false = don't run
            public Action Restore;        // puts the copy back and reloads it

            // For the Full Test (FullTest.cs).
            public Config Config;
            public Streamer Streamer;
            public CrewCall CrewCall;
            public Hangouts Hangouts;
            public UI.OfficeMenu Office;
            public UI.Banners Banners;
            public Action Changed;             // the empire changed: guards, map icons, save
            public Action ResetPerks;
            public string LangDir;
            public Action<string> TryLanguage; // for a moment; nothing is saved
            public Action RestoreLanguage;
            public UI.FrontBlips Blips;
            public Func<int> Icons;
            public Func<bool> PhoneContact;
            public Func<string> JobsOff;
            public Action OpenOffice;          // what the key and the phone do
            public Func<System.Windows.Forms.Keys> OfficeKey;
            public Action CallOffice;
            public Func<string> LanguageNow;
            public Action<string> LanguageSet;
            public Action<string, string, string> SendMessage;
            public Func<int> MessagesWaiting;
        }

        private enum Step { Idle, FreeRoam, Boss, WaitBoss, GoToFront, WaitSoldiers, WaitTaken, CheckAfterTake, Staff, WaitGuards,
                            ForceLive, WaitLiveEnd, GoAway, ForceAway, WaitAwayEnd, Raid, WaitRaid, Midnight, WaitMidnight, Save, Extra, Done }

        private readonly Host _h;
        private Step _step = Step.Idle;
        private int _stepAt;
        private readonly List<string> _report = new List<string>();
        private int _pass, _fail;
        private FrontDef _target;
        private Vector3 _returnPos;
        private float _returnHeading;
        private bool _sawAttack, _sawLive, _liveLineOk;
        private int _timerSince;
        private int _returnMoney, _returnHour, _returnMinute, _returnDay, _returnMonth, _returnYear, _dayBefore, _returnHealth, _returnArmor;

        public bool Running { get { return _step != Step.Idle; } }

        public AutoTest(Host host) { _h = host; }

        public void Start() { Start(false); }

        /// <summary>full: the fights, then everything else (FullTest.cs). Chosen again while it runs, it stops.</summary>
        /// <param name="quick">Only taking and defending a front, the Office, a mission and a character switch.</param>
        public void Start(bool full, bool quick = false)
        {
            if (Running) { Cancel("you stopped it"); return; }
            if (_h.Gate() != PauseReason.None) { DevTools.Notify("Auto-Test needs free roam."); return; }
            if (!_h.Snapshot()) { DevTools.Notify("Couldn't copy your empire aside, so Auto-Test didn't start. See log."); return; }
            Ped me = Game.Player.Character;
            _returnPos = me.Position; _returnHeading = me.Heading; _returnMoney = Game.Player.Money;
            _returnHour = GTA.World.CurrentTimeOfDay.Hours; _returnMinute = GTA.World.CurrentTimeOfDay.Minutes;
            _returnDay = Function.Call<int>(Hash.GET_CLOCK_DAY_OF_MONTH); _returnMonth = Function.Call<int>(Hash.GET_CLOCK_MONTH); _returnYear = Function.Call<int>(Hash.GET_CLOCK_YEAR);
            _returnHealth = me.Health; _returnArmor = me.Armor;
            _report.Clear(); _pass = _fail = 0;
            _full = full; _quick = quick;
            _expectPause = _holdButtons = false;
            Pretend = PauseReason.None; _stuckSince = 0;
            _returnCharacter = Escorts.CharacterNow();
            _undo.Clear(); _atEnd.Clear();
            RememberCash();
            _h.Office.Close();
            if (full) StartFull();
            me.IsInvincible = true;
            Function.Call(Hash.SET_MAX_WANTED_LEVEL, 0);
            Game.Player.WantedLevel = 0;
            Log.Write("AutoTest: starting (your empire is copied aside and comes back at the end)");
            DevTools.Notify((quick ? "Quick Test running, about 5 minutes." : full ? "Full Test running, about 12 minutes." : "Auto-Test running, about 5 minutes.") + " Hands off. Choose it again to stop.");
            Go(Step.FreeRoam);
        }

        /// <summary>Every tick: no switching characters by accident while a test runs, which would cut it short.</summary>
        public void HoldControls()
        {
            if (!Running || _expectPause) return;
            HoldOfficeButtons();
            foreach (Control c in new[] { Control.CharacterWheel, Control.SelectCharacterMichael, Control.SelectCharacterFranklin, Control.SelectCharacterTrevor, Control.SelectCharacterMultiplayer })
                Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, (int)c, true);
        }

        /// <summary>A mission or other pause: stop and put everything back.</summary>
        public void Cancel(string why)
        {
            if (!Running || (_expectPause && why.StartsWith("gate ") && why != "gate Online")) return;
            Result(false, "Cancelled: " + why);
            Finish();
        }

        private void Go(Step s)
        {
            if (_quick && s == Step.Raid) s = Step.Extra; // the raid is sent from the Office instead
            _step = s; _stepAt = Game.GameTime;
        }
        private int Waited { get { return Game.GameTime - _stepAt; } }

        private void Result(bool ok, string what)
        {
            if (ok) _pass++; else _fail++;
            string line = (ok ? "PASS " : "FAIL ") + what;
            _report.Add(line);
            Log.Write("AutoTest: " + line);
        }

        /// <summary>Every 0.5 s from the Streamer job.</summary>
        public void Update()
        {
            if (!Running) { EndShot(); return; }
            if (_nextPicture != null)
            {
                if (Game.GameTime < _shotAt) return;
                string p = _nextPicture;
                EndShot();
                Picture(p);
            }
            try { Tick(); if (Running) Progress(); }
            catch (Exception ex)
            {
                Log.Error("AutoTest " + _step, ex);
                Result(false, _step + " threw " + ex.GetType().Name + " (see log)");
                if (_full && _step != Step.Extra) Go(Step.Extra); else Finish(); // the rest is still worth testing
            }
        }

        private void Tick()
        {
            Empire e = _h.Empire();
            if (e == null) { Cancel("no empire"); return; }
            EmpireState s = e.State;
            Ped me = Game.Player.Character;

            switch (_step)
            {
                case Step.FreeRoam:
                {
                    Result(_h.Gate() == PauseReason.None, "Free roam: the mod is running (gate open)");
                    var running = new List<string>();
                    foreach (string name in FreeRoamRules.Blocking)
                        if (Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, Game.GenerateHash(name)) > 0) running.Add(name);
                    Result(running.Count == 0, "Free roam: no mission or activity script running" + (running.Count > 0 ? " (running: " + string.Join(", ", running.ToArray()) + ")" : ""));
                    Log.Write("AutoTest: " + MissionStarts.Count + " mission start blips on the map");
                    foreach (string line in MissionStarts.DumpAll(900)) Log.Write("AutoTest: blip " + line);
                    if (_quick) PickTarget(e, s, me); else Go(Step.Boss);
                    return;
                }
                case Step.Boss:
                {
                    // A crew's boss standing guard at its biggest front, in person.
                    _bossFront = null;
                    foreach (string crew in new[] { Owners.CrownKings, Owners.Ironside, Owners.Velvet })
                    {
                        string bf = Nemesis.BossFront(s, _h.Content, crew);
                        if (bf != null) { _bossFront = _h.Content.Front(bf); _bossCrew = crew; break; }
                    }
                    if (_bossFront == null) { Result(false, "Boss: no crew has a boss and a front right now"); PickTarget(e, s, me); return; }
                    double bh = _bossFront.Door.H * Math.PI / 180.0;
                    Vector3 near = Door(_bossFront) + new Vector3(-(float)Math.Sin(bh) * 40f, (float)Math.Cos(bh) * 40f, 0f);
                    Vector3 safeNear = GTA.World.GetSafeCoordForPed(near, true);
                    me.Position = safeNear != Vector3.Zero ? safeNear : near;
                    Go(Step.WaitBoss);
                    return;
                }
                case Step.WaitBoss:
                {
                    CrewState bc = Nemesis.Crew(s, _bossCrew);
                    string bossName = bc != null && bc.Boss != null ? bc.Boss.DisplayName : null;
                    bool seen = false;
                    foreach (Ped p in CrewPeds(Door(_bossFront), 90f, _bossCrew))
                        if (p.Armor >= 90 && p.MaxHealth > Rules.Stats.CrewHealth) seen = true;
                    if (seen || Waited > 25000)
                    {
                        Result(seen, "Boss: " + (bossName ?? "the boss") + " stands guard at the " + _bossFront.ShortName + " in person, better armed and tougher");
                        PickTarget(e, s, me);
                    }
                    return;
                }
                case Step.GoToFront:
                {
                    Vector3 door = Door(_target);
                    double h = _target.Door.H * Math.PI / 180.0;
                    Vector3 want = door + new Vector3(-(float)Math.Sin(h) * 40f, (float)Math.Cos(h) * 40f, 0f);
                    Vector3 safe = GTA.World.GetSafeCoordForPed(want, true);
                    me.Position = safe != Vector3.Zero ? safe : want;
                    Face(door);
                    Log.Write("AutoTest: at " + _target.Id + " (" + _target.Name + "), held by " + e.OwnerOf(_target.Id));
                    Go(Step.WaitSoldiers);
                    return;
                }
                case Step.WaitSoldiers:
                {
                    List<Ped> soldiers = CrewPeds(Door(_target), 90f, e.OwnerOf(_target.Id));
                    if (soldiers.Count >= 2 || Waited > 25000)
                    {
                        Picture("a rival front");
                        Result(soldiers.Count >= 2, "Taking a front: " + soldiers.Count + " soldiers guard the " + _target.ShortName);
                        NewFight();
                        Go(Step.WaitTaken);
                    }
                    return;
                }
                case Step.WaitTaken:
                {
                    Shoot(CrewPeds(Door(_target), 90f, null), Waited > 15000); // late arrivals and backup too
                    if (e.PlayerOwns(_target.Id))
                    {
                        Result(true, "Taking a front: clearing it makes it yours");
                        Result(_mine > 0, "Taking a front: " + _mine + " of them fell to your own shots");
                        Go(Step.CheckAfterTake);
                        return;
                    }
                    if (Waited > 30000) { Result(false, "Taking a front: still " + e.OwnerOf(_target.Id) + "'s 30 s after clearing it"); Go(Step.Staff); }
                    return;
                }
                case Step.CheckAfterTake:
                {
                    if (Waited >= 1500 && Waited < 2000) Picture("the takeover shot");
                    if (Waited < 7000) return; // the establishing shot is 3.5 s
                    Result(GTA.World.RenderingCamera == null || !GTA.World.RenderingCamera.Exists() || !GTA.World.RenderingCamera.IsActive,
                           "Taking a front: the camera is back with you after the takeover shot");
                    int dots = 0;
                    foreach (Ped p in GTA.World.GetNearbyPeds(Door(_target), 120f))
                        if (p.IsDead && p.AttachedBlip != null && p.AttachedBlip.Exists() && _h.Registry.Owns(p)) dots++;
                    Result(dots == 0, "Taking a front: no crew dots left on the bodies" + (dots > 0 ? " (" + dots + " left)" : ""));
                    Go(Step.Staff);
                    return;
                }
                case Step.Staff:
                {
                    if (_target == null || !e.PlayerOwns(_target.Id)) { Result(false, "Staffing: skipped, no front of yours to staff"); Go(Step.Raid); return; }
                    var rng = new Random(7);
                    for (int i = 0; i < 4; i++) e.Recruit(rng);
                    int posted = e.FillPosts(_target.Id);
                    Result(posted > 0, "Staffing: " + posted + " recruits posted at the " + _target.ShortName);
                    Go(Step.WaitGuards);
                    return;
                }
                case Step.WaitGuards:
                {
                    int guards = 0;
                    foreach (Ped p in GTA.World.GetNearbyPeds(Door(_target), 40f))
                        if (!p.IsDead && p.RelationshipGroup == Factions.Guards && _h.Registry.Owns(p)) guards++;
                    if (guards > 0 || Waited > 20000)
                    {
                        Result(guards > 0, "Staffing: " + guards + " of your guards standing at their posts");
                        Go(Step.ForceLive);
                    }
                    return;
                }
                case Step.ForceLive:
                {
                    if (s.Attack != null) { Result(false, "Live defense: another attack was already under way"); Go(Step.GoAway); return; }
                    ReadyCrews(s);
                    _sawAttack = _sawLive = false;
                    NewFight();
                    _h.Director.RequestForcedAttack();
                    Go(Step.WaitLiveEnd);
                    return;
                }
                case Step.WaitLiveEnd:
                {
                    if (s.Attack != null) _sawAttack = true;
                    if (s.Attack != null && s.Attack.Phase == AttackPhase.Live)
                    {
                        if (!_sawLive) _liveLineOk = false;
                        _sawLive = true;
                        string line = _h.Director.LiveText;
                        if (!_liveLineOk && line != null && line.Contains("~h~" + _target.ShortName.ToUpperInvariant() + "~h~")) { _liveLineOk = true; Picture("a live defense"); }
                    }
                    if (!_sawAttack && Waited > 15000) { Result(false, "Live defense: the forced attack never started (no crew could attack)"); Go(Step.GoAway); return; }
                    if (s.Attack != null && s.Attack.Phase == AttackPhase.Window && s.Attack.Front != _target.Id) s.Attack.Front = _target.Id; // the test front, where you are
                    if (s.Attack != null && s.Attack.Phase == AttackPhase.Live && Waited > 15000)
                        Shoot(CrewPeds(Door(_target), 200f, s.Attack.Crew), Waited > 75000); // let them arrive, then end it
                    if (_sawAttack && s.Attack == null)
                    {
                        Result(_sawLive && e.PlayerOwns(_target.Id), _sawLive ? "Live defense: a live fight at the " + _target.ShortName + ", fought off, still yours" : "Live defense: the attack never turned into a live fight");
                        if (_sawLive) Result(_liveLineOk, "Live defense: the line at the top names the " + _target.ShortName);
                        if (_sawLive) { Shoot(new List<Ped>(), false); Result(_mine > 0, "Live defense: " + _mine + " attackers fell to your own shots"); }
                        Go(Step.GoAway);
                        return;
                    }
                    if (Waited > 150000) { Result(false, "Live defense: still going after 150 s (phase " + (s.Attack != null ? s.Attack.Phase : "none") + ")"); Go(Step.GoAway); }
                    return;
                }
                case Step.GoAway:
                {
                    if (s.Attack != null) { if (Waited > 30000) { s.Attack.WindowEnds = _h.Now(); } return; } // let a leftover attack finish first
                    // Far enough that the attack can't turn live: the airport, or the beach at Vespucci if the front is near it.
                    Vector3 away = new Vector3(-1037f, -2738f, 13.8f);
                    if (away.DistanceTo(Door(_target)) < 1200f) away = new Vector3(1700f, 3290f, 41f);
                    me.Position = away;
                    Go(Step.ForceAway);
                    return;
                }
                case Step.ForceAway:
                {
                    if (Waited < 5000) return; // let the area load and the front stream out
                    if (me.Position.DistanceTo(Door(_target)) < Rules.Attacks.OnTheWayRange) { Result(false, "Attack while you're away: couldn't get far enough away to test it"); Go(Step.Raid); return; }
                    ReadyCrews(s);
                    _sawAttack = false;
                    _timerSince = 0;
                    _h.Director.RequestForcedAttack();
                    Go(Step.WaitAwayEnd);
                    return;
                }
                case Step.WaitAwayEnd:
                {
                    if (s.Attack != null) _sawAttack = true;
                    if (!_sawAttack && Waited > 15000) { Result(false, "Attack while you're away: the forced attack never started"); Go(Step.Raid); return; }
                    if (s.Attack != null && s.Attack.Phase == AttackPhase.Window && s.Attack.WindowEnds > _h.Now())
                    {
                        if (_timerSince == 0) { _timerSince = Game.GameTime; return; }
                        if (Game.GameTime - _timerSince < 3000) return; // time to see the timer
                        string timer = _h.Director.HoldText;
                        Result(timer != null && timer.Contains("~h~"), "Attack while you're away: the timer is at the top of the screen" + (timer == null ? ": missing" : ", with the place name in bold"));
                        Picture("the attack timer");
                        s.Attack.WindowEnds = _h.Now(); // skip the rest of it
                    }
                    if (_sawAttack && s.Attack == null)
                    {
                        Result(true, "Attack while you're away: settled off-screen (the " + _target.ShortName + " is " + (e.PlayerOwns(_target.Id) ? "still yours" : "lost") + ")");
                        Go(Step.Raid);
                        return;
                    }
                    if (Waited > 60000) { Result(false, "Attack while you're away: not settled after 60 s"); Go(Step.Raid); }
                    return;
                }
                case Step.Raid:
                {
                    var rng = new Random(11);
                    for (int i = 0; i < 4; i++) e.Recruit(rng);
                    FrontDef raidOn = PickRivalFront(e, s, me.Position);
                    if (raidOn == null) { Result(false, "Raid: no rival front to raid"); Go(Step.Midnight); return; }
                    string blocked = e.RaidBlocked(raidOn);
                    if (blocked != null) { Result(false, "Raid: blocked (" + blocked + ")"); Go(Step.Midnight); return; }
                    int hour = GTA.World.CurrentTimeOfDay.Hours;
                    bool sent = e.StartRaid(raidOn, _h.Now(), hour);
                    Result(sent && s.Raid != null, "Raid: sent on the " + raidOn.ShortName + " (shown odds " + (int)(e.RaidOdds(raidOn, hour) * 100) + "%)");
                    if (s.Raid != null) s.Raid.EndsMs = _h.Now(); // word comes back now
                    Go(Step.WaitRaid);
                    return;
                }
                case Step.WaitRaid:
                {
                    if (s.Raid == null) { Result(true, "Raid: word came back and the raid was settled"); Go(Step.Midnight); return; }
                    if (Waited > 20000) { Result(false, "Raid: not settled after 20 s"); Go(Step.Midnight); }
                    return;
                }
                case Step.Midnight:
                {
                    _dayBefore = s.Day;
                    Function.Call(Hash.SET_CLOCK_TIME, 23, 59, 40);
                    Go(Step.WaitMidnight);
                    return;
                }
                case Step.WaitMidnight:
                {
                    if (s.Day > _dayBefore) { Result(true, "Midnight: the day turned over and the payout ran (net $" + s.LastNet + ")"); Go(Step.Save); return; }
                    if (Waited > 45000) { Result(false, "Midnight: the day didn't turn over within 45 s"); Go(Step.Save); }
                    return;
                }
                case Step.Save:
                {
                    string path = _h.SavePath();
                    DateTime before = File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
                    _h.SaveNow();
                    bool ok = File.Exists(path) && File.GetLastWriteTimeUtc(path) >= before && new FileInfo(path).Length > 100;
                    Result(ok, "Save: the empire was written to disk");
                    if (_full) Go(Step.Extra); else Finish();
                    return;
                }
                case Step.Extra:
                {
                    if (ExtraTick()) Finish();
                    return;
                }
            }
        }

        private void Finish()
        {
            _step = Step.Idle;
            Pretend = PauseReason.None;
            try
            {
                Undo();
                Ped me = Game.Player.Character;
                _h.Restore();
                bool same = Escorts.CharacterNow() == _returnCharacter;
                if (same) { me.Position = _returnPos; me.Heading = _returnHeading; }
                else Note("You're not " + Escorts.CharacterName(_returnCharacter) + " any more. Switch back yourself. Everyone's cash is back as it was.");
                foreach (Action a in _atEnd) a();
                _atEnd.Clear();
                if (same) { Game.Player.Money = _returnMoney; me.Health = _returnHealth; me.Armor = _returnArmor; }
                Function.Call(Hash.SET_CLOCK_DATE, _returnDay, _returnMonth, _returnYear); // the test's midnight never counts as a real one
                Function.Call(Hash.SET_CLOCK_TIME, _returnHour, _returnMinute, 0);
                me.IsInvincible = false;
                Function.Call(Hash.SET_MAX_WANTED_LEVEL, 5);
                if (_full) AfterRestore();
            }
            catch (Exception ex) { Log.Error("AutoTest restore", ex); _report.Add("FAIL putting things back (see log)"); _fail++; }
            string file = _quick ? "quick-test-report.txt" : _full ? "full-test-report.txt" : "autotest-report.txt";
            string summary = TestName + " done: " + _pass + " passed, " + _fail + " failed.";
            Log.Write("AutoTest: " + summary);
            try { File.WriteAllLines(Path.Combine(Path.GetDirectoryName(_h.SavePath()), file),
                    new[] { summary, "Fronts & Rivals " + Main.ModVersion + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"), "" }
                    .Concat(_report.Where(l => l.StartsWith("FAIL"))).Concat(_report.Where(l => !l.StartsWith("FAIL"))) // what went wrong first
                    .Concat(_full ? ByEye() : new string[0]));
            }
            catch (Exception ex) { Log.Error("AutoTest report", ex); }
            DevTools.Notify(summary + " The report is in Documents, Fronts & Rivals, " + file + ".");
        }

        /// <summary>Every crew ready to attack and no front in its quiet days, so a forced attack can always start
        /// (the empire is put back afterwards).</summary>
        private static void ReadyCrews(EmpireState s)
        {
            foreach (CrewState c in s.Crews) { c.QuietUntilDay = -1; if (c.Manpower < 10) c.Manpower = 10; }
            s.FrontAttackedMs.Clear();
        }

        private FrontDef _bossFront;
        private string _bossCrew;

        private void PickTarget(Empire e, EmpireState s, Ped me)
        {
            _target = PickRivalFront(e, s, me.Position);
            if (_target == null) { Result(false, "Taking a front: no small rival front available to test on"); Go(Step.Staff); return; }
            Go(Step.GoToFront);
        }

        private static Vector3 Door(FrontDef f) { return new Vector3(f.Door.X, f.Door.Y, f.Door.Z); }

        /// <summary>A small rival front that can be taken right now (not dug in, not the car wash), nearest first.</summary>
        private FrontDef PickRivalFront(Empire e, EmpireState s, Vector3 from)
        {
            FrontDef best = null;
            float bestD = float.MaxValue;
            foreach (FrontDef f in _h.Content.Fronts)
            {
                string owner = e.OwnerOf(f.Id);
                if (!f.IsScouted || f.Tier != 0 || f.Starter || owner == Owners.Player || !(owner == Owners.CrownKings || owner == Owners.Ironside || owner == Owners.Velvet)) continue;
                if (FrontsAndRivals.Rules.Attacks.DugIn(s, e.Find(f.Id)) || !e.Trusted(f)) continue;
                float d = f.Door.DistanceTo(from.X, from.Y, from.Z);
                if (d < bestD) { bestD = d; best = f; }
            }
            return best;
        }

        /// <summary>Living mod people of a crew (any crew when null) within range.</summary>
        private List<Ped> CrewPeds(Vector3 at, float range, string crewId)
        {
            var list = new List<Ped>();
            foreach (Ped p in GTA.World.GetNearbyPeds(at, range))
            {
                if (p == null || !p.Exists() || p.IsDead || !_h.Registry.Owns(p)) continue;
                int g = p.RelationshipGroup.Hash;
                bool crew = crewId != null ? g == Factions.CrewGroup(crewId).Hash
                          : g == Factions.CrownKings.Hash || g == Factions.Ironside.Hash || g == Factions.Velvet.Hash;
                if (crew) list.Add(p);
            }
            return list;
        }
    }
}
