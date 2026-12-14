// Fronts & Rivals: the Director. Runs every attack from start to finish, and the claiming of rival fronts.
//   plan (cooldown, then 25% a minute) -> warning text (+ a taunt from a Showboat) -> window opens at the front
//   -> within 300 m: live defense, else auto-resolve when the window closes -> result, banner, nemesis texts.
// Every rule lives in Rules.Attacks / Rules.Nemesis (pure, tested); this class does the game side.
using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using FrontsAndRivals.Spawn;
using FrontsAndRivals.UI;

namespace FrontsAndRivals.Attacks
{
    public sealed class Director
    {

        private readonly ContentDb _content;
        private readonly Config _config;
        private readonly Func<Empire> _empire;
        private readonly Func<Random> _rng;
        private readonly Func<long> _now;          // free-roam clock
        private readonly Func<long> _sinceLoad;    // free-roam time since this session started
        private readonly Action _changed;          // streamer + blips + save
        private readonly Banners _banners;
        private readonly Notifier _notifier;
        private readonly Streamer _streamer;
        private readonly LiveDefense _live;

        private long _nextPlanRoll;
        private AttackState _liveFailed; // a convoy that could not spawn: auto-resolve, don't retry every 2 s
        private bool _forceRequested;

        public Director(ContentDb content, Config config, Func<Empire> empire, Func<Random> rng, Func<long> now, Func<long> sinceLoad,
                        Action changed, Banners banners, Notifier notifier, Streamer streamer, LiveDefense live)
        {
            _content = content; _config = config; _empire = empire; _rng = rng; _now = now; _sinceLoad = sinceLoad;
            _changed = changed; _banners = banners; _notifier = notifier; _streamer = streamer; _live = live;
            _streamer.OnCrewGuardDown = OnCrewGuardDown;
            _streamer.OnCrewLeaderDown = OnCrewLeaderDown;
        }

        /// <summary>Dev tools: start an attack on one of your fronts right away.</summary>
        public void RequestForcedAttack()
        {
            _forceRequested = true;
            Log.Write("Director: forced attack requested");
        }

        public bool ForceRequested { get { return _forceRequested; } }

        private EmpireState State { get { return _empire().State; } }

        private string Frequency { get { string f = State.Frequency; return string.IsNullOrEmpty(f) ? _config.Frequency.ToString() : f; } }

        /// <summary>Every 2 s while the pause gate is open.</summary>
        public void Update()
        {
            Empire e = _empire();
            if (e == null) return;
            EmpireState s = e.State;
            long now = _now();
            int hour = GTA.World.CurrentTimeOfDay.Hours;

            NemesisTexts(s, now);
            if (s.Raid != null && now >= s.Raid.EndsMs) FinishRaid(e, hour, now);

            if (s.Attack == null)
            {
                bool force = _forceRequested;
                if (force || now >= _nextPlanRoll)
                {
                    _nextPlanRoll = now + Rules.Attacks.Minute;
                    bool can = force ? s.Attack == null
                             : Rules.Attacks.CanPlan(s, now, _sinceLoad(), Frequency, _config.CooldownMinutes, _config.FirstAttackDelayMinutes, _config.EmpirePressure);
                    if (can && (force || _rng().NextDouble() < Rules.Attacks.PlanChancePerMinute)) Plan(e, hour, now, force);
                    _forceRequested = false;
                }
                return;
            }

            AttackState a = s.Attack;
            FrontDef front = _content.Front(a.Front);
            if (front == null || !e.PlayerOwns(a.Front))
            {
                Log.Write("Director: target " + a.Front + " no longer yours, attack called off");
                if (_live.Active) _live.Abort("called off"); // they leave, and are cleaned up like after any fight
                s.Attack = null;
                _changed();
                return;
            }

            if (a.Phase == AttackPhase.Warning)
            {
                // Only an attack saved by an older version is ever in this phase: start it now, with the alert.
                a.Phase = AttackPhase.Window;
                a.WindowEnds = Math.Max(a.WindowEnds, now + Rules.Attacks.DefaultHoldMinutes * Rules.Attacks.Minute);
                Alert(e, a, now);
            }
            if (a.Phase == AttackPhase.Window)
            {
                Vector3 p = Game.Player.Character.Position;
                bool liveOn = _config.LiveDefense && !State.LiveDefenseOff;
                bool near = liveOn && front.IsScouted && front.Door.DistanceTo(p.X, p.Y, p.Z) < Rules.Attacks.LiveRange
                            && !MissionStarts.Near(new GTA.Math.Vector3(front.Door.X, front.Door.Y, front.Door.Z)); // a fight by a mission start plays out off-screen
                if (near && _liveFailed != a && StartLive(e, a, front)) return;
                float dist = front.Door.DistanceTo(p.X, p.Y, p.Z);
                if (now >= a.WindowEnds && liveOn && !a.Waited && _liveFailed != a && front.IsScouted
                    && dist >= Rules.Attacks.LiveRange && dist < Rules.Attacks.OnTheWayRange)
                {
                    // You're on your way: the crew gathers outside a little longer, once.
                    a.Waited = true;
                    a.WindowEnds = now + Rules.Attacks.OnTheWayMs;
                    CrewDef waiting = _content.Crew(a.Crew);
                    FrontsAndRivals.UI.OnScreen.Subtitle(Lang.T("attack.window.onTheWay", "front", Paint.Front(front), "crew", waiting != null ? waiting.Tagged : Lang.T("attack.crewFallback")), 6000);
                }
                if (now >= a.WindowEnds) FinishAuto(e, a, front, hour, now, null, 0);
            }
            else if (a.Phase == AttackPhase.Live && !_live.Active)
            {
                // The live fight ended without reporting (cleared by a mission): auto-resolve what's left.
                FinishAuto(e, a, front, hour, now, null, 0);
            }
        }

        /// <summary>Every 0.5 s: steps the live defense and tidies up after it.</summary>
        public void UpdateLive()
        {
            Empire e = _empire();
            if (e == null) return;
            _live.Cleanup();
            if (!_live.Active) return;
            LiveDefense.Result r = _live.Update();
            if (r == null) return;
            EmpireState s = e.State;
            AttackState a = s.Attack;
            if (a == null) return;
            FinishLive(e, a, r);
        }

        /// <summary>A mission started or the world is being cleared: stop the fight and auto-resolve the rest.</summary>
        public void OnWorldCleared()
        {
            Empire e = _empire();
            if (e == null || !_live.Active) return;
            LiveDefense.Result r = _live.Abort("world cleared");
            _live.ForceClear();
            AttackState a = e.State.Attack;
            if (a != null && r != null) FinishLive(e, a, r);
        }

        // ---------------------------------------------------------------- planning

        private void Plan(Empire e, int hour, long now, bool force)
        {
            EmpireState s = e.State;
            int bonus = Rules.Attacks.SquadBonus(s, _config.EmpirePressure);
            AttackState a = Rules.Attacks.Plan(s, _content, e, _rng(), _config.HoldMinutes, hour, now, bonus);
            if (a == null) { if (force) DevNotice("No crew can attack right now (do you own a front?)."); return; }
            s.Attack = a;
            CrewDef crew = _content.Crew(a.Crew);
            CrewMember leader = Nemesis.Crew(s, a.Crew).Member(a.Leader);
            FrontDef front = _content.Front(a.Front);
            Log.Write("Director: " + crew.Name + " led by " + leader.DisplayName + " will hit " + a.Front + " (squad " + a.Squad + ", A " + a.Strength.ToString("0") + ")");

            Alert(e, a, now);
        }

        /// <summary>The attack is on: one alert from the Office, with how long your people can hold and what it pays to be there.</summary>
        private void Alert(Empire e, AttackState a, long now)
        {
            EmpireState s = e.State;
            CrewDef crew = _content.Crew(a.Crew);
            CrewMember leader = Nemesis.Crew(s, a.Crew).Member(a.Leader);
            FrontDef front = _content.Front(a.Front);
            if (crew == null || front == null) return;
            var tokens = Tokens(crew, front, leader, null);
            Sounds.Play(Cue.AttackStarted);
            int minutes = (int)Math.Max(1, Math.Round((a.WindowEnds - now) / (double)Rules.Attacks.Minute));
            bool live = _config.LiveDefense && !s.LiveDefenseOff;
            if (live) Tips.Show(Tip.Attack); // with live defenses off there is nothing to drive to
            string text = leader != null
                ? Lang.Plural("attack.alert.led", minutes, "crew", crew.Tagged, "front", Paint.Front(front), "leader", Paint.Of(a.Crew, leader.DisplayName))
                : Lang.Plural("attack.alert.unled", minutes, "crew", crew.Tagged, "front", Paint.Front(front));
            _notifierPost(NoteKind.AttackWarning, Lang.T("attack.office"), Lang.T("attack.alert.subject", "front", Paint.Front(front)), text);
            if (leader != null && leader.LeaderTrait == LeaderTrait.Showboat)
                _notifierPost(NoteKind.Taunt, Paint.Of(a.Crew, leader.DisplayName), crew.Tagged, _content.Lines.Pick(_rng(), "taunt", tokens));
            Nemesis.Crew(s, a.Crew).LastMove = Lang.T("attack.lastMove.hitting", "front", front.ShortName);
            Log.Write("Director: " + crew.Name + " hitting " + a.Front + ", guards hold " + minutes + " min");
            _changed();
        }

        // ---------------------------------------------------------------- the hold timer (top-centre banner while you race there)

        /// <summary>What the timer says this frame, null when it isn't up.</summary>
        public string HoldText { get; private set; }

        /// <summary>The live fight's line at the top of the screen, or null.</summary>
        public string LiveText { get { return _live.HudText; } }

        /// <summary>Every frame with the gate open: "CAR WASH HOLDS 3:42" while your people hold and you're not there yet.</summary>
        public void DrawHold()
        {
            HoldText = null;
            Empire e = _empire();
            AttackState a = e != null ? e.State.Attack : null;
            if (a == null || a.Phase != AttackPhase.Window || _live.Active) return;
            FrontDef front = _content.Front(a.Front);
            long left = Math.Max(0, a.WindowEnds - _now());
            string title = Lang.T("attack.hold.title", "front", front != null ? front.ShortName : Lang.T("attack.hold.frontFallback")).ToUpperInvariant();
            if (front != null) title = title.Replace(front.ShortName.ToUpperInvariant(), Paint.Of(Paint.OwnerOf != null ? Paint.OwnerOf(front.Id) : null, Paint.Place(front.ShortName.ToUpperInvariant())));
            string info = (left / 60000) + ":" + ((left / 1000) % 60).ToString("00");
            HoldText = title + " " + info;
            UI.FightHud.Draw(HoldText); // top centre, like a mission timer
        }

        // ---------------------------------------------------------------- live defense

        private bool StartLive(Empire e, AttackState a, FrontDef front)
        {
            if (_live.Active) return true;
            CrewDef crew = _content.Crew(a.Crew);
            CrewMember leader = Nemesis.Crew(e.State, a.Crew).Member(a.Leader);
            if (!_live.Start(a, front, crew, leader, _config.PoliceRespond, _config.DriveBy)) { _liveFailed = a; return false; }
            a.Phase = AttackPhase.Live;
            _streamer.SetFighting(front.Id, true);
            FrontsAndRivals.UI.OnScreen.Subtitle(Lang.T("attack.live.coming", "crew", crew.Tagged, "front", Paint.Front(front)), 6000);
            _changed();
            return true;
        }

        private void FinishLive(Empire e, AttackState a, LiveDefense.Result r)
        {
            EmpireState s = e.State;
            FrontDef front = _content.Front(a.Front);
            long now = _now();
            int hour = GTA.World.CurrentTimeOfDay.Hours;

            // Kill credit: 1 XP per 3 kills.
            foreach (KeyValuePair<int, int> kv in r.KillsByGuard)
            {
                GuardState g = e.Guard(kv.Key);
                if (g == null) continue;
                g.Kills += kv.Value;
                g.Xp += (g.Kills / 3) - ((g.Kills - kv.Value) / 3);
                Stats.Add(g, Stats.Kills(kv.Value));
            }

            if (!r.Finished)
            {
                // Aborted: the rest of the squad is auto-resolved with what's left of it.
                if (r.AttackersLeft <= 0) { FinishLiveResolved(e, a, front, true, r, hour, now); return; }
                CrewDef crew = _content.Crew(a.Crew);
                CrewMember leader = Nemesis.Crew(s, a.Crew).Member(a.Leader);
                double man = crew.ManStrength(a.Squad); // from the squad that came, not what's left of it
                a.Squad = r.AttackersLeft;
                a.Strength = Resolver.AttackStrength(a.Squad, crew.SoldierPower * man, r.LeaderKilled ? 0 : Nemesis.LeaderBonus(leader),
                    leader != null && leader.LeaderTrait == LeaderTrait.Ruthless, Nemesis.Crew(s, a.Crew).Grudge)
                    * crew.EffectiveStrengthFactor * Difficulty.Strength(s.Difficulty);
                if (r.LeaderKilled && leader != null && leader.Alive)
                {
                    leader.Alive = false;
                    Rules.Attacks.History(s).Bosses++;
                    leader.AddLog(Lang.T("attack.log.killedAt", "front", front.ShortName));
                    foreach (Nemesis.Event ev in Nemesis.OnMemberDied(s, _content, Nemesis.Crew(s, a.Crew), leader, front.ShortName, _rng(), s.Day))
                    {
                        string line = _content.Lines.Pick(_rng(), ev.Moment, Colored(ev.Tokens, crew));
                        if (!string.IsNullOrEmpty(line)) _notifierPost(KindFor(ev.Moment), crew.Tagged, Title(ev.Moment), line);
                    }
                }
                Nemesis.Crew(s, a.Crew).Manpower = Math.Max(0, Nemesis.Crew(s, a.Crew).Manpower - r.AttackersLost);
                FinishAuto(e, a, front, hour, now, null, 0);
                return;
            }
            FinishLiveResolved(e, a, front, r.DefendersWon, r, hour, now);
        }

        private void FinishLiveResolved(Empire e, AttackState a, FrontDef front, bool won, LiveDefense.Result r, int hour, long now)
        {
            EmpireState s = e.State;
            CrewState cs = Nemesis.Crew(s, a.Crew);
            CrewDef crew = _content.Crew(a.Crew);
            CrewMember leader = cs.Member(a.Leader);
            var guards = new List<GuardState>();
            foreach (GuardState g in s.Guards) if (g.Front == a.Front && g.Status == GuardStatus.Active && !g.Escort && !e.Away(g)) guards.Add(g);

            Rules.Attacks.Outcome o = Rules.Attacks.Resolve(s, _content, e, a, _rng(), hour, now, e.PermanentDeath(_config.PermanentDeath), _config.ProtectedMode,
                won, r.AttackersLost, InjuryRecoveryMs);
            // Live rewards: 2 XP per surviving guard (Resolve already gave 1).
            if (won) foreach (GuardState g in guards) if (g.Status == GuardStatus.Active) { g.Xp++; Rules.Attacks.Promote(g); }

            if (leader != null)
            {
                if (r.LeaderKilled && leader.Alive)
                {
                    leader.Alive = false;
                    Rules.Attacks.History(s).Bosses++;
                    leader.AddLog(Lang.T("attack.log.killedAt", "front", front.ShortName));
                    o.Events.AddRange(Nemesis.OnMemberDied(s, _content, cs, leader, front.ShortName, _rng(), s.Day));
                    _banners.Show(Lang.T("attack.banner.nemesisKilled"), Lang.T("attack.banner.wontBeBack", "leader", Paint.Of(crew.Id, leader.DisplayName)));
                    Sounds.Play(Cue.NemesisKilled);
                }
                else if (won && leader.Alive)
                {
                    leader.Rep += 1;
                    leader.Scars.Add(Nemesis.ScarRan + front.ShortName);
                    leader.AddLog(Lang.T("attack.log.ranFrom", "front", front.ShortName));
                    leader.ReturnTextAt = now + Nemesis.ReturnTextDelayMs;
                    o.Events.Add(Nemesis.Ev("leaderEscaped", "leader", leader.DisplayName, "front", front.ShortName));
                }
            }
            // 3.5 Turncoats: after a finished live defense you won where attackers broke and ran, one may offer to switch
            // sides next morning on the Hire page (no pop-up).
            if (won && r.Finished && r.Routed && r.AttackersFled > 0 && e.MaybeQueueTurncoat(a.Crew, r.AttackersFled, _rng()))
                Log.Write("Director: a routed " + (crew != null ? crew.Name : a.Crew) + " attacker will appear on tomorrow's Hire page");
            Report(e, a, front, crew, leader, o, true);
        }

        // ---------------------------------------------------------------- auto-resolve and reporting

        private const long InjuryRecoveryMs = 96L * 60000;

        private void FinishAuto(Empire e, AttackState a, FrontDef front, int hour, long now, bool? live, int lost)
        {
            EmpireState s = e.State;
            CrewState cs = Nemesis.Crew(s, a.Crew);
            CrewDef crew = _content.Crew(a.Crew);
            CrewMember leader = cs != null ? cs.Member(a.Leader) : null;
            Rules.Attacks.Outcome o = Rules.Attacks.Resolve(s, _content, e, a, _rng(), hour, now, e.PermanentDeath(_config.PermanentDeath), _config.ProtectedMode, live, lost, InjuryRecoveryMs);
            Report(e, a, front, crew, leader, o, false);
        }

        private void Report(Empire e, AttackState a, FrontDef front, CrewDef crew, CrewMember leader, Rules.Attacks.Outcome o, bool wasThere)
        {
            Random rng = _rng();
            _notifier.AttackOver();
            string guardName = Lang.T("attack.yourPeople");
            foreach (GuardState g in e.State.Guards) if (g.Front == a.Front && g.Status != GuardStatus.Dead) { guardName = g.ShortName; break; }
            var tokens = Tokens(crew, front, leader, guardName);
            tokens["lost"] = o.AttackersLost.ToString();
            tokens["lostPeople"] = o.AttackersLost <= 0 ? Lang.T("attack.lostPeople.none") : Lang.Plural("attack.lostPeople", o.AttackersLost);

            if (o.DefendersWon)
            {
                Rules.Attacks.History(e.State).Defended++;
                _notifierPost(NoteKind.AttackResult, Lang.T("attack.office"), Lang.T("attack.subject.held", "front", Paint.Front(front)), _content.Lines.Pick(rng, o.AttackersLost > 0 ? "held" : "heldClean", tokens)); // nobody of theirs went down: they backed off
                if (wasThere)
                {
                    // No pay for defending your own front: keeping it is the reward.
                    _banners.Show(Lang.T("attack.banner.frontDefended"), Lang.T("attack.banner.frontDefendedText", "crew", crew.Tagged, "front", Paint.Front(front)));
                    Log.Write("Director: defended in person");
                }
                Sounds.Play(Cue.FrontDefended);
                if (leader != null && leader.LeaderTrait == LeaderTrait.Showboat && leader.Alive)
                    _notifierPost(NoteKind.Taunt, Paint.Of(a.Crew, leader.DisplayName), crew.Tagged, _content.Lines.Pick(rng, "tauntAfterLoss", tokens));
            }
            else if (o.FrontDamaged)
            {
                _notifierPost(NoteKind.AttackResult, Lang.T("attack.office"), Lang.T("attack.subject.damaged", "front", Paint.Front(front)), _content.Lines.Pick(rng, "damaged", tokens));
            }
            else
            {
                Rules.Attacks.History(e.State).Lost++;
                _notifierPost(NoteKind.AttackResult, Lang.T("attack.office"), Lang.T("attack.subject.lost", "front", Paint.Front(front)), _content.Lines.Pick(rng, "lost", tokens));
                _banners.Show(Lang.T("attack.banner.frontLost"), Lang.T("attack.banner.frontLostText", "crew", crew.Tagged, "front", Paint.Front(front)));
                Sounds.Play(Cue.FrontLost);
                if (leader != null && leader.LeaderTrait == LeaderTrait.Showboat)
                    _notifierPost(NoteKind.Taunt, Paint.Of(a.Crew, leader.DisplayName), crew.Tagged, _content.Lines.Pick(rng, "tauntAfterWin", tokens));
            }
            foreach (GuardState g in o.Dead)
                _notifierPost(NoteKind.GuardDeath, Lang.T("attack.office"), Lang.T("attack.subject.guardDown"), _content.Lines.Pick(rng, "guardDied", Tokens(crew, front, leader, g.ShortName)));
            foreach (Nemesis.Event ev in o.Events)
            {
                string line = _content.Lines.Pick(rng, ev.Moment, Merge(tokens, Colored(ev.Tokens, crew)));
                if (!string.IsNullOrEmpty(line)) _notifierPost(KindFor(ev.Moment), crew.Tagged, Title(ev.Moment), line);
            }
            Log.Write("Director: " + a.Front + " " + (o.DefendersWon ? "held" : o.FrontDamaged ? "damaged" : "lost") + ", dead " + o.Dead.Count + ", injured " + o.Injured.Count
                      + ", attackers lost " + o.AttackersLost + (o.LeaderDied ? ", leader died" : o.LeaderEscaped ? ", leader escaped" : ""));
            _changed();
        }

        private static string Title(string moment)
        {
            switch (moment)
            {
                case "promotion": return Lang.T("attack.title.promotion");
                case "newBoss": return Lang.T("attack.title.newBoss");
                case "collapsed": return Lang.T("attack.title.collapsed");
                case "rebuilt": return Lang.T("attack.title.rebuilt");
                case "leaderDied": return Lang.T("attack.title.leaderDied");
                case "leaderEscaped": return Lang.T("attack.title.leaderEscaped");
                case "counterStrike": return Lang.T("attack.title.counterStrike");
                default: return Lang.T("attack.title.word");
            }
        }

        /// <summary>Leaders who escaped text you two in-game days later, quoting their scar.</summary>
        private void NemesisTexts(EmpireState s, long now)
        {
            foreach (CrewState cs in s.Crews)
                foreach (CrewMember m in cs.Members)
                {
                    if (!m.Alive || m.ReturnTextAt <= 0 || now < m.ReturnTextAt) continue;
                    m.ReturnTextAt = 0;
                    CrewDef crew = _content.Crew(cs.Id);
                    var t = new Dictionary<string, string>
                    {
                        { "leader", Paint.Of(cs.Id, m.DisplayName) }, { "crew", crew != null ? crew.Tagged : cs.Id },
                        { "scar", m.Scars.Count > 0 ? Nemesis.ScarText(m.Scars[m.Scars.Count - 1]) : Lang.T("attack.nemesis.scarFallback") },
                        { "front", m.Scars.Count > 0 ? Nemesis.ScarFront(m.Scars[m.Scars.Count - 1]) : Lang.T("attack.nemesis.frontFallback") }
                    };
                    string scarFront = m.Scars.Count > 0 ? Nemesis.ScarFront(m.Scars[m.Scars.Count - 1]) : null;
                    FrontDef scarred = FrontNamed(scarFront);
                    if (scarred != null) { t["front"] = Paint.Front(scarred); t["scar"] = t["scar"].Replace(scarFront, t["front"]); }
                    _notifierPost(NoteKind.Nemesis, Paint.Of(cs.Id, m.DisplayName), crew != null ? crew.Tagged : cs.Id, _content.Lines.Pick(_rng(), "nemesisReturns", t));
                    Log.Write("Nemesis: " + m.DisplayName + " is back");
                }
        }

        // ---------------------------------------------------------------- taking rival fronts

        private void OnCrewGuardDown(FrontDef front, string crewId, Ped ped, bool lastOne, bool byYou)
        {
            Empire e = _empire();
            if (e == null) return;
            CrewState cs = Nemesis.Crew(e.State, crewId);
            if (!lastOne)
            {
                if (cs != null) { cs.Manpower = Math.Max(0, cs.Manpower - 1); cs.LastContactDay = e.State.Day; }
                return;
            }
            // Every soldier is down: the front is yours on the spot, unless it can't be taken yet. Only if you took part:
            // you or your people dropped one of them, or you're close by. Soldiers chase you in a fight, so how far you
            // ended up doesn't matter. A front cleared by anyone else (another crew) just restocks on your next visit.
            if (e.OwnerOf(front.Id) != crewId) return;
            Vector3 me = Game.Player.Character.Position;
            if (!byYou && front.Door.DistanceTo(me.X, me.Y, me.Z) > ClaimNear) { Log.Write("Director: " + front.Id + " cleared without you, not claimed"); return; }
            if (Rules.Attacks.DugIn(e.State, e.Find(front.Id)))
            {
                FrontsAndRivals.UI.OnScreen.Help(Lang.T("attack.claim.dugIn", "front", Paint.Front(front), "crew", CrewName(crewId)), 8000);
                return;
            }
            if (!e.Trusted(front))
            {
                FrontsAndRivals.UI.OnScreen.Help(Lang.Plural("attack.claim.notTrusted", Economy.TrustNeeded(front.Tier), "front", Paint.Front(front)), 8000);
                return;
            }
            Claim(e, front, crewId);
        }

        private const float ClaimNear = 100f;

        /// <summary>A crew's boss went down at their own front: the nemesis loop takes over (a lieutenant steps up and the
        /// crew lies low a couple of days, or it collapses).</summary>
        private void OnCrewLeaderDown(FrontDef front, string crewId, int memberId, bool byYou)
        {
            Empire e = _empire();
            if (e == null) return;
            CrewState cs = Nemesis.Crew(e.State, crewId);
            CrewDef crew = _content.Crew(crewId);
            CrewMember boss = cs != null ? cs.Member(memberId) : null;
            if (boss == null || !boss.Alive || crew == null) return;
            boss.Alive = false;
            boss.AddLog(Lang.T("attack.log.killedAt", "front", front.ShortName));
            if (byYou) Rules.Attacks.History(e.State).Bosses++;
            if (byYou) { _banners.Show(Lang.T("attack.banner.nemesisKilled"), Lang.T("attack.banner.wontBeBack", "leader", Paint.Of(crewId, boss.DisplayName))); Sounds.Play(Cue.NemesisKilled); }
            foreach (Nemesis.Event ev in Nemesis.OnMemberDied(e.State, _content, cs, boss, front.ShortName, _rng(), e.State.Day))
            {
                string line = _content.Lines.Pick(_rng(), ev.Moment, Colored(ev.Tokens, crew));
                if (!string.IsNullOrEmpty(line)) _notifierPost(KindFor(ev.Moment), crew.Tagged, Title(ev.Moment), line);
            }
            Log.Write("Director: " + crewId + " boss " + boss.DisplayName + " killed at " + front.Id + (byYou ? " by you" : ""));
            _changed();
        }

        private static readonly string[] BossThreats = { "attack.bossThreat.line1", "attack.bossThreat.line2", "attack.bossThreat.line3" };

        private string CrewName(string id) { CrewDef c = _content.Crew(id); return c != null ? c.Tagged : Lang.T("attack.crewFallback"); }

        /// <summary>Takes the front: Story Mode's gold shard, the property chime, the establishing shot, then a text.</summary>
        private void Claim(Empire e, FrontDef front, string crewId)
        {
            FrontState fs = e.Find(front.Id);
            CrewDef crew = _content.Crew(crewId);
            Rules.Attacks.TakeFront(e.State, e, fs, crewId, GTA.World.CurrentTimeOfDay.Hours);
            Rules.Attacks.GracePeriod(e.State, front.Id, _now());
            bool first = e.OwnedCount() == 1 && e.LivingCount() == 0;
            bool ruledAll = CheckRuledAll(e);
            if (!ruledAll) _banners.Show(Lang.T("attack.banner.frontTaken"), Paint.FrontFull(front), true);
            Sounds.Play(Cue.FrontTaken);
            if (OnTaken != null) OnTaken(front);
            // One text per takeover: the whole city, or a crew's last front, says it all; then no threat on top either.
            bool wiped = !ruledAll && CheckCrewWiped(e, crewId, crew);
            if (!ruledAll && !wiped) _notifierPost(NoteKind.FrontChange, Lang.T("attack.office"), Lang.T("attack.subject.yours", "front", Paint.Front(front)), first
                ? Lang.T("attack.claim.firstText", "front", Paint.Front(front), "crew", crew.Tagged)
                : _content.Lines.Pick(_rng(), "frontTaken", Tokens(crew, front, null, null)));
            // The crew's boss lets you know how he feels about it (a crew text: two a day at most, also on Messages).
            CrewState owner = Nemesis.Crew(e.State, crewId);
            if (!first && !ruledAll && !wiped && owner != null && owner.Boss != null && owner.Boss.Alive && crew != null)
                _notifierPost(NoteKind.Taunt, Paint.Of(crewId, owner.Boss.DisplayName), crew.Tagged,
                    Lang.T(BossThreats[_rng().Next(BossThreats.Length)], "front", Paint.Front(front), "crew", crew.Tagged));
            // Your first front: once the shot is over, a help box shows how to staff it. Nobody comes free.
            if (first) _firstFrontHelpAt = Game.GameTime + 5000;
            Log.Write("Director: player took " + front.Id + " from " + crewId);
            _changed();
        }

        // ---------------------------------------------------------------- raids

        /// <summary>Word comes back from a raid: the front is yours, or your people come home beaten.</summary>
        private void FinishRaid(Empire e, int hour, long now)
        {
            Rules.Raids.Outcome o = Rules.Raids.Resolve(e.State, _content, e, _rng(), hour, now, e.PermanentDeath(_config.PermanentDeath), InjuryRecoveryMs);
            FrontDef front = _content.Front(o.FrontId);
            CrewDef crew = _content.Crew(o.CrewId);
            if (front == null || crew == null) { _changed(); return; }
            if (o.Aborted)
            {
                e.State.LastRaidDay = -1; // nobody fought, so today's raid isn't used up
                _notifierPost(NoteKind.AttackResult, Lang.T("attack.office"), Lang.T("attack.raid.calledOff"), Lang.T("attack.raid.calledOffText", "front", Paint.Front(front)));
                Log.Write("Director: raid on " + o.FrontId + " called off (the front changed hands or nobody could go)");
                _changed();
                return;
            }
            var lost = new List<string>();
            foreach (GuardState g in o.Dead) lost.Add(Lang.T("attack.raid.guardDead", "guard", Paint.Guard(g.ShortName)));
            foreach (GuardState g in o.Injured) lost.Add(Lang.T("attack.raid.guardHurt", "guard", Paint.Guard(g.ShortName)));
            string cost = lost.Count == 0 ? Lang.T("attack.raid.everyoneBack") : Lang.T("attack.raid.casualties", "list", NotifyQueue.Names(lost, Lang.T("list.sep")));
            if (o.Won)
            {
                Sounds.Play(Cue.FrontTaken);
                bool ruledAll = CheckRuledAll(e);
                if (!ruledAll) _banners.Show(Lang.T("attack.banner.frontTaken"), Lang.T("attack.raid.wonBanner", "front", Paint.FrontFull(front), "crew", crew.Tagged), true);
                _notifierPost(NoteKind.FrontChange, Lang.T("attack.office"), Lang.T("attack.subject.ours", "front", Paint.Front(front)), Lang.T("attack.raid.wonText", "crew", crew.Tagged, "front", Paint.Front(front), "cost", cost));
                bool wiped = !ruledAll && CheckCrewWiped(e, o.CrewId, crew); // the raid text stays: it has the cost
                CrewState raided = Nemesis.Crew(e.State, o.CrewId);
                if (!ruledAll && !wiped && raided != null && raided.Boss != null && raided.Boss.Alive)
                    _notifierPost(NoteKind.Taunt, Paint.Of(o.CrewId, raided.Boss.DisplayName), crew.Tagged,
                        Lang.T(BossThreats[_rng().Next(BossThreats.Length)], "front", Paint.Front(front), "crew", crew.Tagged));
            }
            else
            {
                Sounds.Play(Cue.FrontLost);
                _notifierPost(NoteKind.AttackResult, Lang.T("attack.office"), Lang.T("attack.raid.failed"), Lang.T("attack.raid.failedText", "crew", crew.Tagged, "front", Paint.Front(front), "cost", cost));
            }
            foreach (GuardState g in o.Dead)
                _notifierPost(NoteKind.GuardDeath, Lang.T("attack.office"), Lang.T("attack.subject.guardDown"), _content.Lines.Pick(_rng(), "guardDied", Tokens(crew, front, null, g.ShortName)));
            Log.Write("Director: raid on " + o.FrontId + (o.Won ? " won" : " failed") + ", dead " + o.Dead.Count + ", hurt " + o.Injured.Count);
            _changed();
        }

        /// <summary>Called when you take a front in person (Main plays the establishing shot).</summary>
        public Action<FrontDef> OnTaken;

        /// <summary>A new empire (Office > Settings > Start a new empire): forget everything tied to the old one's clock.</summary>
        public void Reset()
        {
            _nextPlanRoll = 0;
            _liveFailed = null;
            _forceRequested = false;
        }

        private int _firstFrontHelpAt;

        /// <summary>Every tick while the gate is open. Fronts are claimed the moment their last soldier drops
        /// (OnCrewGuardDown); this only shows the first-front help box once the takeover shot is done.</summary>
        public void UpdateFrame()
        {
            if (_firstFrontHelpAt == 0 || Game.GameTime < _firstFrontHelpAt) return;
            _firstFrontHelpAt = 0;
            FrontsAndRivals.UI.OnScreen.Help(Lang.T("attack.claim.firstHelp", "keys", FrontsAndRivals.UI.Tips.OfficeKeys(false)), 20000);
        }

        /// <summary>The endgame moment, the first time every front in the city is yours. Shows its banner
        /// and returns true then. The crews still recruit off the street and will try to take fronts back.</summary>
        private bool CheckRuledAll(Empire e)
        {
            if (e.State.RuledAll) return false;
            foreach (FrontDef def in _content.Fronts)
                if (def.Door.IsSet && !e.PlayerOwns(def.Id)) return false;
            e.State.RuledAll = true;
            _banners.Show(Lang.T("attack.banner.ruledAll"), Lang.T("attack.banner.ruledAllText"), true);
            _notifierPost(NoteKind.FrontChange, Lang.T("attack.office"), Lang.T("attack.banner.ruledAll"), Lang.T("attack.ruledAll.text", "n", e.OwnedCount()));
            Log.Write("Director: player holds every front");
            return true;
        }

        /// <summary>When a rival crew loses its very last front in the city: one clean Office notice.</summary>
        private bool CheckCrewWiped(Empire e, string crewId, CrewDef crew)
        {
            if (crew == null || !Owners.IsCrew(crewId)) return false;
            foreach (FrontDef def in _content.Fronts)
                if (def.Door.IsSet && e.OwnerOf(def.Id) == crewId) return false;
            _notifierPost(NoteKind.FrontChange, Lang.T("attack.office"), Lang.T("attack.crewWiped.subject", "crew", crew.Tagged), Lang.T("attack.crewWiped.text", "crew", crew.Tagged));
            Log.Write("Director: " + crewId + " wiped off the map (0 fronts held)");
            return true;
        }

        // ---------------------------------------------------------------- helpers

        private Dictionary<string, string> Tokens(CrewDef crew, FrontDef front, CrewMember leader, string guard)
        {
            return new Dictionary<string, string>
            {
                { "crew", crew != null ? crew.Tagged : "" },
                { "front", front != null ? Paint.Front(front) : "" },
                { "area", front != null ? Paint.Place(front.Area) : "" },
                { "leader", leader != null ? Paint.Of(crew != null ? crew.Id : null, leader.DisplayName) : Lang.T("attack.theirLeader") },
                { "guard", guard != null ? Paint.Guard(guard) : Lang.T("attack.yourPeople") }
            };
        }

        private FrontDef FrontNamed(string shortName)
        {
            foreach (FrontDef f in _content.Fronts) if (f.ShortName == shortName) return f;
            return null;
        }

        /// <summary>The crew's news with its names in colour: the people and the crew in the crew's, the front in its owner's.</summary>
        private Dictionary<string, string> Colored(Dictionary<string, string> tokens, CrewDef crew)
        {
            var d = new Dictionary<string, string>(tokens);
            string v;
            foreach (string who in new[] { "leader", "guard_new" }) if (d.TryGetValue(who, out v)) d[who] = Paint.Of(crew.Id, v);
            if (d.ContainsKey("crew")) d["crew"] = crew.Tagged;
            if (d.TryGetValue("front", out v)) { FrontDef f = FrontNamed(v); if (f != null) d["front"] = Paint.Front(f); }
            return d;
        }

        private static Dictionary<string, string> Merge(Dictionary<string, string> a, Dictionary<string, string> b)
        {
            var d = new Dictionary<string, string>(a);
            foreach (var kv in b) d[kv.Key] = kv.Value;
            return d;
        }

        private void _notifierPost(NoteKind kind, string sender, string subject, string message)
        {
            _notifier.Send(kind, sender, subject, message);
        }

        private static NoteKind KindFor(string moment) { return moment == "counterStrike" ? NoteKind.StreetWord : NoteKind.Nemesis; }

        private static void DevNotice(string text) { FrontsAndRivals.UI.OnScreen.Feed("Fronts & Rivals dev: " + text); }
    }
}
