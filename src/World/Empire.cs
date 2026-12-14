// Fronts & Rivals: fronts and guards as data (the "Data" simulation tier). Pure: no game calls, unit-tested.
using System;
using System.Collections.Generic;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;

namespace FrontsAndRivals.Rules
{
    public sealed class Empire
    {
        public const int MaxReserve = 6;   // guards waiting at the HQ
        public const int MaxRoster = 70;   // most of a big empire can be staffed; wages past 12 guards are the real limit

        private readonly EmpireState _s;
        private readonly ContentDb _content;

        public Empire(EmpireState state, ContentDb content)
        {
            _s = state;
            _content = content;
            EnsureFronts();
        }

        public EmpireState State { get { return _s; } }

        /// <summary>INI [Economy] IncomeMultiplier and WageMultiplier (set by Main), so the Office shows what midnight pays.</summary>
        public double IncomeMult = 1.0, WageMult = 1.0;

        /// <summary>What a front pays a night before its bonuses, with the INI's multiplier.</summary>
        public int BaseIncome(FrontDef def) { return Economy.FrontIncome(def, null, 0, 1, IncomeMult); }

        /// <summary>Adds a FrontState for every front in content that the save doesn't know yet.</summary>
        public void EnsureFronts()
        {
            foreach (FrontDef def in _content.Fronts)
            {
                FrontState f = Find(def.Id);
                if (f == null) _s.Fronts.Add(new FrontState { Id = def.Id, Owner = def.StartOwner });
                else if (f.Owner == Owners.ForSale && Owners.IsCrew(def.StartOwner)) f.Owner = def.StartOwner; // nothing is sold any more
            }
            // Posts now depend on a front's size: anyone standing on a post that no longer exists goes to the reserve.
            foreach (GuardState g in _s.Guards)
            {
                if (!g.IsPosted) continue;
                FrontDef def = _content.Front(g.Front);
                if (def == null || g.Post >= def.Capacity) { g.Front = null; g.Post = GuardState.Reserve; }
            }
        }

        public FrontState FindFront(string frontId) { return Find(frontId); }

        public FrontState Find(string frontId)
        {
            for (int i = 0; i < _s.Fronts.Count; i++) if (_s.Fronts[i].Id == frontId) return _s.Fronts[i];
            return null;
        }

        public string OwnerOf(string frontId)
        {
            FrontState f = Find(frontId);
            return f == null ? null : f.Owner;
        }

        public bool PlayerOwns(string frontId) { return OwnerOf(frontId) == Owners.Player; }

        /// <summary>Changes hands. When the player loses a front, its guards walk back to the HQ reserve.</summary>
        public void SetOwner(string frontId, string owner)
        {
            if (!Owners.IsValid(owner)) throw new ArgumentException("bad owner " + owner);
            FrontState f = Find(frontId);
            if (f == null) return;
            if (owner == Owners.Player && f.Owner != Owners.Player) f.HeldSinceDay = _s.Day; // a fresh start on income growth
            f.Owner = owner;
            if (owner != Owners.Player)
            {
                foreach (GuardState g in _s.Guards)
                    if (g.Front == frontId) { g.Front = null; g.Post = GuardState.Reserve; }
            }
        }

        public int LivingCount()
        {
            int n = 0;
            foreach (GuardState g in _s.Guards) if (g.Status != GuardStatus.Dead) n++;
            return n;
        }

        public int ReserveCount()
        {
            int n = 0;
            foreach (GuardState g in _s.Guards) if (g.Status != GuardStatus.Dead && !g.IsPosted) n++;
            return n;
        }

        public GuardState Guard(int id)
        {
            foreach (GuardState g in _s.Guards) if (g.Id == id) return g;
            return null;
        }

        /// <summary>Who stands at a front's post, or null.</summary>
        public GuardState AtPost(string frontId, int post)
        {
            foreach (GuardState g in _s.Guards)
                if (g.Front == frontId && g.Post == post && g.Status != GuardStatus.Dead) return g;
            return null;
        }

        public enum HireResult { Ok, NotEnoughCash, RosterFull, ReserveFull, Gone }

        /// <summary>Every trait a recruit can roll (every recruit has exactly one).</summary>
        public static readonly Trait[] RecruitTraits =
        {
            Trait.Sharpshooter, Trait.Tough, Trait.Hothead, Trait.NightOwl, Trait.Medic, Trait.Loyal, Trait.Nervous
        };

        /// <summary>The Broker's offers for the day: new faces each day, unhired ones are gone.
        /// Any turncoat who surrendered after a routed attack joins the Hire list at the 06:00 refresh.</summary>
        public void RefreshOffers(Random rng, int day)
        {
            _s.Offers.Clear();
            if (_s.Turncoat != null)
            {
                _s.Offers.Add(_s.Turncoat);
                _s.Turncoat = null;
            }
            for (int i = 0; i < Economy.RecruitsPerDay; i++)
            {
                GuardState g = NewGuard(rng);
                g.Id = 0; // gets a real id when hired
                g.Trait = (int)RecruitTraits[rng.Next(RecruitTraits.Length)];
                Stats.Set(g, Stats.Seed((Trait)g.Trait, rng));
                _s.Offers.Add(g);
            }
            _s.OffersDay = day;
        }

        public const double TurncoatChance = 0.20;   // about one rout in five
        public const double TurncoatDiscount = 0.70; // 30% off usual hire price
        public const int TurncoatGrudge = 3;         // their old crew +3 anger

        /// <summary>When attackers break and run in a finished live defense you won, sometimes one surrenders and
        /// turns up on tomorrow's Hire page. Never more than one waiting; uses a normal guard model via NewGuard.</summary>
        public bool MaybeQueueTurncoat(string crewId, int attackersFled, Random rng)
        {
            if (attackersFled <= 0 || _s.Turncoat != null || !Owners.IsCrew(crewId) || rng == null) return false;
            if (rng.NextDouble() >= TurncoatChance) return false;
            GuardState g = NewGuard(rng);
            g.Id = 0;
            g.Trait = (int)RecruitTraits[rng.Next(RecruitTraits.Length)];
            Stats.Set(g, Stats.Seed((Trait)g.Trait, rng));
            g.FromCrew = crewId;
            _s.Turncoat = g;
            CrewState cs = Nemesis.Crew(_s, crewId);
            if (cs != null) Nemesis.AddGrudge(cs, TurncoatGrudge);
            return true;
        }

        public int OfferPrice(GuardState offer)
        {
            int price = Economy.HirePrice((Trait)offer.Trait, Stats.Overall(offer));
            if (!string.IsNullOrEmpty(offer.FromCrew))
                price = Math.Max(Economy.MinHire, (int)(Math.Round(price * TurncoatDiscount / 25.0) * 25));
            return _s.Day <= _s.FearUntilDay ? (int)(Math.Round(price * DangerMoney / 50.0) * 50) : price;
        }

        /// <summary>Recruits ask this much more for a day after you kill one of your own guards.</summary>
        public const double DangerMoney = 1.25;

        /// <summary>You killed one of your own guards (or a bodyguard). Word gets around: hiring costs more until tomorrow.</summary>
        public void KilledByBoss(GuardState g)
        {
            _s.FearUntilDay = _s.Day + 1;
        }

        /// <summary>Hires one of today's offers. The caller takes the returned price from the player's cash.</summary>
        public HireResult Hire(GuardState offer, long cash, out int price)
        {
            price = 0;
            if (offer == null || !_s.Offers.Contains(offer)) return HireResult.Gone;
            price = OfferPrice(offer);
            if (cash < price) return HireResult.NotEnoughCash;
            if (LivingCount() >= MaxRoster) return HireResult.RosterFull;
            if (ReserveCount() >= MaxReserve) return HireResult.ReserveFull;
            _s.Offers.Remove(offer);
            offer.Id = _s.NextGuardId++;
            offer.Front = null;
            offer.Post = GuardState.Reserve;
            offer.Status = GuardStatus.Active;
            _s.Guards.Add(offer);
            return HireResult.Ok;
        }

        /// <summary>Lets a guard go. They leave the roster for good.</summary>
        // ---- one-click front management ----

        /// <summary>A guard's power on their own, for picking the best free guards.</summary>
        public static double Power(GuardState g) { return DefenseRating.GuardPower(Record(g), new FrontUpgrades(), 12); }

        /// <summary>Healthy guards waiting in the reserve (not posted, not a bodyguard).</summary>
        public List<GuardState> FreeGuards()
        {
            var free = new List<GuardState>();
            foreach (GuardState g in _s.Guards) if (g.Status == GuardStatus.Active && !g.IsPosted && !g.Escort && !Away(g)) free.Add(g);
            free.Sort((a, b) => Power(b).CompareTo(Power(a)));
            return free;
        }

        /// <summary>Who answers Call in the Crew: reserve guards first, then posted guards whose front isn't one you're near
        /// (nearFront says so; their post stays theirs). Healthy, not a bodyguard, not on a raid. Best first.</summary>
        public List<GuardState> CrewCallTeam(Func<string, bool> nearFront)
        {
            var team = new List<GuardState>(FreeGuards());
            var posted = new List<GuardState>();
            foreach (GuardState g in _s.Guards)
                if (g.Status == GuardStatus.Active && g.IsPosted && !g.Escort && !Away(g) && (nearFront == null || !nearFront(g.Front))) posted.Add(g);
            posted.Sort((a, b) => Power(b).CompareTo(Power(a)));
            team.AddRange(posted);
            if (team.Count > FrontsAndRivals.Spawn.EscortRules.CallSize) team.RemoveRange(FrontsAndRivals.Spawn.EscortRules.CallSize, team.Count - FrontsAndRivals.Spawn.EscortRules.CallSize);
            return team;
        }

        public int EmptyPosts(string frontId)
        {
            FrontDef def = _content.Front(frontId);
            if (def == null) return 0;
            int n = 0;
            for (int p = 0; p < def.Capacity; p++) if (AtPost(frontId, p) == null) n++;
            return n;
        }

        /// <summary>Puts the strongest free guards on this front's empty posts. Returns how many were posted.</summary>
        public int FillPosts(string frontId)
        {
            FrontDef def = _content.Front(frontId);
            if (def == null || !PlayerOwns(frontId)) return 0;
            List<GuardState> free = FreeGuards();
            int placed = 0;
            for (int p = 0; p < def.Capacity && placed < free.Count; p++)
                if (AtPost(frontId, p) == null && Assign(free[placed], frontId, p)) placed++;
            return placed;
        }

        private List<GuardState> AtFront(string frontId)
        {
            var list = new List<GuardState>();
            foreach (GuardState g in _s.Guards) if (g.Front == frontId && g.Status != GuardStatus.Dead) list.Add(g);
            return list;
        }

        /// <summary>What one step up the weapon ladder costs for every guard posted here.</summary>
        public int ArmFrontPrice(string frontId)
        {
            int total = 0;
            foreach (GuardState g in AtFront(frontId)) { int p = WeaponUpgradePrice(g); if (p > 0 && !WeaponLocked(g)) total += p; }
            return total;
        }

        /// <summary>Body armour for everyone posted here who doesn't have it yet: the total price.</summary>
        public int VestFrontPrice(string frontId)
        {
            int n = 0;
            foreach (GuardState g in AtFront(frontId)) if (!g.Vest) n++;
            return n * Economy.VestPrice;
        }

        /// <summary>Puts everyone posted here in body armour. Returns how many got a vest.</summary>
        public int VestFront(string frontId)
        {
            int n = 0;
            foreach (GuardState g in AtFront(frontId)) if (!g.Vest) { g.Vest = true; n++; }
            return n;
        }

        /// <summary>Every guard posted here gets their next gun. Returns how many were upgraded.</summary>
        public int ArmFront(string frontId)
        {
            int n = 0;
            foreach (GuardState g in AtFront(frontId)) if (WeaponUpgradePrice(g) > 0 && !WeaponLocked(g)) { UpgradeWeapon(g); n++; }
            return n;
        }

        // ---- raids ----

        /// <summary>Guards out with you on a crew call right now (not saved: a reload sends them home). They aren't at
        /// their post, can't be raided, called as bodyguards or counted defending their front until they're back.</summary>
        public readonly HashSet<int> CalledOut = new HashSet<int>();
        public bool Away(GuardState g) { return g != null && (OnRaid(g) || CalledOut.Contains(g.Id)); }

        public bool OnRaid(GuardState g) { return g != null && _s.Raid != null && _s.Raid.GuardIds.Contains(g.Id); }

        /// <summary>Your strongest healthy guards waiting in the reserve: up to four, five once you hold 10 fronts, six at 20
        /// (Raids.PartySize). Guards standing a post never go:
        /// a raid squad is something you choose to keep, at the cost of posting fewer people.</summary>
        public List<GuardState> RaidTeam()
        {
            var team = new List<GuardState>();
            foreach (GuardState g in _s.Guards) if (g.Status == GuardStatus.Active && !g.IsPosted && !g.Escort && !Away(g)) team.Add(g);
            team.Sort((a, b) => Power(b).CompareTo(Power(a)));
            int size = Raids.PartySize(OwnedCount());
            if (team.Count > size) team.RemoveRange(size, team.Count - size);
            return team;
        }

        /// <summary>Why a raid on this front can't go ahead, or null if it can.</summary>
        public string RaidBlocked(FrontDef def)
        {
            if (def == null) return Lang.T("world.empire.raidBlocked.unknownFront");
            string owner = OwnerOf(def.Id);
            if (!Owners.IsCrew(owner)) return Lang.T("world.empire.raidBlocked.notCrew");
            if (_s.Raid != null) return Lang.T("world.empire.raidBlocked.underWay");
            if (_s.Day <= _s.LastRaidDay) return Lang.T("world.empire.raidBlocked.oneADay");
            if (Attacks.DugIn(_s, Find(def.Id))) return Lang.T("world.empire.raidBlocked.dugIn");
            if (!Trusted(def)) return Lang.Plural("world.empire.raidBlocked.tooBig", Economy.TrustNeeded(def.Tier));
            if (RaidTeam().Count == 0) return Lang.T("world.empire.raidBlocked.noTeam");
            return null;
        }

        /// <summary>The crew holding this front is short of people today, so fewer soldiers than usual stand guard there.</summary>
        public bool ShortHanded(FrontDef def)
        {
            CrewState crew = Nemesis.Crew(_s, OwnerOf(def.Id));
            return crew != null && Raids.Soldiers(def, Find(def.Id), crew, _s.Day) < FrontDef.CrewSoldiers(def);
        }

        /// <summary>The odds of taking this front with the team you'd send right now.</summary>
        public double RaidOdds(FrontDef def, int hour)
        {
            CrewState crew = Nemesis.Crew(_s, OwnerOf(def.Id));
            CrewDef cd = _content.Crew(OwnerOf(def.Id));
            var records = new List<GuardRecord>();
            foreach (GuardState g in RaidTeam()) records.Add(Record(g));
            int soldiers = Raids.Soldiers(def, Find(def.Id), crew, _s.Day);
            if (soldiers == 0) return 0.95;
            return Raids.WinChance(Raids.TeamPower(records, hour), Raids.FrontDefense(cd, def, soldiers, _s.Heat) * Difficulty.Strength(_s.Difficulty));
        }

        /// <summary>What to do next, for the top of the Office (like the game's own objective text). Title, a line of
        /// explanation, and the front it's about (or null). Most urgent first.</summary>
        public sealed class Hint { public string Title, Text, FrontId, Kind; } // Kind: "hire", "arm", "post" or null, for where the Office row goes

        public Hint NextStep(bool raidsOn) { return NextStep(raidsOn, 12); }

        /// <param name="hour">The game hour, so the raid odds here are the ones on the front's own page.</param>
        public Hint NextStep(bool raidsOn, int hour)
        {
            AttackState a = _s.Attack;
            if (a != null && a.Phase != AttackPhase.Warning)
            {
                FrontDef af = _content.Front(a.Front);
                return new Hint { Title = Lang.T("world.empire.hint.defend.title", "front", af != null ? af.ShortName : Lang.T("world.empire.hint.defend.anyFront")), Text = Lang.T("world.empire.hint.defend.text"), FrontId = a.Front };
            }
            if (OwnedCount() == 0)
            {
                foreach (FrontDef d in _content.Fronts)
                    if (d.Starter && Owners.IsCrew(OwnerOf(d.Id)))
                        return new Hint { Title = Lang.T("world.empire.hint.takeStarter.title", "front", d.ShortName), Text = Lang.T("world.empire.hint.takeStarter.text", "area", Paint.Place(d.Area)), FrontId = d.Id };
                return new Hint { Title = Lang.T("world.empire.hint.takeAny.title"), Text = Lang.T("world.empire.hint.takeAny.text"), FrontId = null };
            }
            List<GuardState> free = FreeGuards();
            foreach (FrontDef d in _content.Fronts)
                if (PlayerOwns(d.Id) && EmptyPosts(d.Id) > 0 && free.Count > 0)
                    return new Hint { Title = Lang.T("world.empire.hint.post.title", "front", d.ShortName), Text = Lang.Plural("world.empire.hint.post.text", EmptyPosts(d.Id)), FrontId = d.Id, Kind = "post" };
            int empty = 0;
            foreach (FrontDef d in _content.Fronts) if (PlayerOwns(d.Id)) empty += EmptyPosts(d.Id);
            if (empty > 0 && _s.Offers.Count > 0)
                return new Hint { Title = Lang.T("world.empire.hint.hire.title"), Text = Lang.Plural("world.empire.hint.hire.text", empty), FrontId = null, Kind = "hire" };
            foreach (FrontDef d in _content.Fronts)
                if (PlayerOwns(d.Id) && ArmFrontPrice(d.Id) > 0)
                    foreach (GuardState g in _s.Guards)
                        if (g.Front == d.Id && g.Weapon == (int)Weapon.Knife)
                            return new Hint { Title = Lang.T("world.empire.hint.arm.title", "front", d.ShortName), Text = Lang.T("world.empire.hint.arm.text"), FrontId = d.Id, Kind = "arm" };
            if (raidsOn && _s.Raid == null)
            {
                FrontDef best = null;
                double bestOdds = 0;
                foreach (FrontDef d in _content.Fronts)
                    if (RaidBlocked(d) == null) { double o = RaidOdds(d, hour); if (o > bestOdds) { bestOdds = o; best = d; } }
                if (best != null && bestOdds >= 0.5)
                    return new Hint { Title = Lang.T("world.empire.hint.raid.title", "front", best.ShortName), Text = Lang.T("world.empire.hint.raid.text", "odds", (int)Math.Round(bestOdds * 100)), FrontId = best.Id };
            }
            int held = OwnedCount();
            if (held < 3) return new Hint { Title = Lang.T("world.empire.hint.grow3.title"), Text = Lang.T("world.empire.hint.grow3.text"), FrontId = null };
            if (held < 8) return new Hint { Title = Lang.T("world.empire.hint.grow8.title"), Text = Lang.T("world.empire.hint.grow8.text"), FrontId = null };
            return new Hint { Title = Lang.T("world.empire.hint.hold.title"), Text = Lang.T("world.empire.hint.hold.text"), FrontId = null };
        }

        /// <summary>The car wash crew: take the car wash as your first front and two of its workers sign on, already on
        /// their posts (knives only), so a broke early-story character isn't left with a front nobody guards.</summary>
        public int StarterCrew(FrontDef def, Random rng)
        {
            if (def == null || !def.Starter || LivingCount() > 0) return 0;
            int n = 0;
            for (int post = 0; post < def.Capacity && n < 2; post++)
            {
                GuardState g = Recruit(rng);
                if (g == null) break;
                Assign(g, def.Id, post);
                n++;
            }
            return n;
        }

        public const int RescueAfterDays = 2;

        /// <summary>Safety net for a player who lost everything: after two in-game days with no fronts, the car wash goes
        /// back to its old crew with only one soldier left watching it for two days, an easy way back in.
        /// Only for someone who has held a front before. Call once a midnight. Returns true when it happened.</summary>
        public bool BrokerRescue()
        {
            if (OwnedCount() > 0) { _s.LastHeldDay = _s.Day; return false; }
            if (_s.LastHeldDay <= 0 || _s.Day - _s.LastHeldDay < RescueAfterDays) return false;
            foreach (FrontDef def in _content.Fronts)
            {
                if (!def.Starter) continue;
                FrontState f = Find(def.Id);
                if (f == null) return false;
                if (Owners.IsCrew(def.StartOwner)) f.Owner = def.StartOwner;
                f.WeakUntilDay = _s.Day + 1;
                _s.LastHeldDay = _s.Day; // don't repeat every night
                return true;
            }
            return false;
        }

        /// <summary>Calls the crew back before word comes in: nobody fights, everyone goes home.</summary>
        public void CancelRaid() { _s.Raid = null; }

        /// <summary>Reset the city: every front goes back to where it started and the crews come back at full strength,
        /// but you keep your people (ranks, skills, guns) for another run. Money stays with your character.</summary>
        public void ResetCity(System.Random rng, long nowMs)
        {
            foreach (FrontState f in _s.Fronts)
            {
                FrontDef def = _content.Front(f.Id);
                f.Owner = def != null ? def.StartOwner : Owners.ForSale;
                f.TakenFrom = null;
                f.Cameras = f.Doors = f.Floodlights = f.Armory = false;
                f.Damaged = false;
                f.WeakUntilDay = -1;
                f.DugInUntilDay = 0;
                f.HeldSinceDay = _s.Day;
            }
            foreach (GuardState g in _s.Guards) { g.Front = null; g.Post = GuardState.Reserve; g.Escort = false; g.EscortWith = null; }
            _s.Crews.Clear();
            Nemesis.EnsureCrews(_s, _content, rng);
            _s.Attack = null;
            _s.Raid = null;
            _s.Turncoat = null;
            _s.RuledAll = false;
            _s.FrontAttackedMs.Clear();
            _s.LastAttackMs = nowMs; // a normal wait before the first attack of the new run
            _s.CityResets++;
        }

        /// <summary>Sends the team from the reserve.</summary>
        public bool StartRaid(FrontDef def, long nowMs, int hour)
        {
            if (RaidBlocked(def) != null) return false;
            var raid = new RaidState { Front = def.Id, Crew = OwnerOf(def.Id), EndsMs = nowMs + Raids.RaidMs, Odds = RaidOdds(def, hour), Hour = hour };
            foreach (GuardState g in RaidTeam()) raid.GuardIds.Add(g.Id);
            _s.Raid = raid;
            _s.LastRaidDay = _s.Day;
            return true;
        }

        public int EscortCount()
        {
            int n = 0;
            foreach (GuardState g in _s.Guards) if (g.Escort && g.Status != GuardStatus.Dead) n++;
            return n;
        }

        /// <summary>Calls a guard to follow you, or sends them back to their post. Returns false if not allowed.</summary>
        /// <summary>Lost fronts and dropped below a bodyguard threshold: the newest bodyguards go back to their posts until
        /// you're within your allowance again. Returns who was sent back.</summary>
        public List<GuardState> TrimEscorts()
        {
            var back = new List<GuardState>();
            int allowed = FrontsAndRivals.Spawn.EscortRules.Slots(OwnedCount());
            var on = new List<GuardState>();
            foreach (GuardState g in _s.Guards) if (g.Escort) on.Add(g);
            for (int i = on.Count - 1; i >= 0 && on.Count - back.Count > allowed; i--) { on[i].Escort = false; on[i].EscortWith = null; back.Add(on[i]); }
            return back;
        }

        public bool SetEscort(GuardState g, bool on) { return SetEscort(g, on, null); }

        /// <param name="who">The character calling them ("michael", "franklin", "trevor"), who they'll stay with.</param>
        public bool SetEscort(GuardState g, bool on, string who)
        {
            if (g == null) return false;
            if (!on) { g.Escort = false; g.EscortWith = null; return true; }
            if (OwnedCount() == 0) return false; // crews would fight them before you're even in the game
            if (Away(g)) return false;
            if (!FrontsAndRivals.Spawn.EscortRules.CanCall(g.Status == GuardStatus.Active, g.Escort, EscortCount(), OwnedCount(), g.Rank)) return false;
            g.Escort = true;
            g.EscortWith = who;
            return true;
        }

        /// <summary>A midnight on the payroll: every guard standing a post gets a little better at it.</summary>
        /// <summary>Also 1 XP a night on a post, so ranks (and the guns they unlock) come with time served, not only
        /// from the rare attack on their own front. Returns the guards who were promoted tonight.</summary>
        public List<GuardState> DayOnDuty()
        {
            var promoted = new List<GuardState>();
            foreach (GuardState g in _s.Guards)
            {
                if (g.Status != GuardStatus.Active || !g.IsPosted) continue;
                Stats.Add(g, Stats.DayOnDuty);
                int before = g.Rank;
                g.Xp++;
                Attacks.Promote(g);
                if (g.Rank > before) promoted.Add(g);
            }
            return promoted;
        }

        /// <summary>Fired: off the roster for good, no severance.</summary>
        public void LetGo(GuardState g)
        {
            if (g != null) _s.Guards.Remove(g);
        }

        /// <summary>Price of the next weapon tier for this guard, or -1 if they already carry a rifle.</summary>
        public int WeaponUpgradePrice(GuardState g) { return g == null ? -1 : Economy.UpgradePrice((Weapon)g.Weapon); }

        public void UpgradeWeapon(GuardState g)
        {
            if (g != null && g.Weapon < (int)DefenseRating.TopWeapon && !WeaponLocked(g)) g.Weapon++;
        }

        /// <summary>Their next gun needs a higher rank than they have (Economy.MaxWeapon).</summary>
        public static bool WeaponLocked(GuardState g)
        {
            return g != null && g.Weapon < (int)DefenseRating.TopWeapon && (Weapon)(g.Weapon + 1) > Economy.MaxWeapon((Rank)g.Rank);
        }

        /// <summary>Does the Broker trust you with this front yet? (Economy.TrustNeeded)</summary>
        public bool Trusted(FrontDef def) { return def == null || OwnedCount() >= Economy.TrustNeeded(def.Tier); }

        /// <summary>Nothing is for sale in this version: every front is taken by force. Kept for old saves.</summary>
        public bool CanBuy(string frontId) { return OwnerOf(frontId) == Owners.ForSale; }

        /// <summary>A guard as the defense rules see them.</summary>
        public static GuardRecord Record(GuardState g)
        {
            var r = new GuardRecord { Name = g.First, Rank = (Rank)g.Rank, Weapon = (Weapon)g.Weapon, Trait = (Trait)g.Trait, Injured = g.Status == GuardStatus.Injured };
            if (Stats.HasSkills(g)) { r.Shooting = g.Shooting; r.Strength = g.Strength; r.Stamina = g.Stamina; r.Stealth = g.Stealth; }
            r.Vest = g.Vest;
            return r;
        }

        /// <summary>A front's defense rating right now (design doc formula, including the front's upgrades).</summary>
        public double Defense(string frontId, int hour)
        {
            var posted = new List<GuardRecord>();
            foreach (GuardState g in _s.Guards)
            {
                if (g.Front != frontId || g.Status == GuardStatus.Dead || g.Escort || Away(g)) continue; // with you, out on a raid or called in
                posted.Add(Record(g));
            }
            FrontState fs = Find(frontId);
            var up = fs == null ? new FrontUpgrades() : new FrontUpgrades { Cameras = fs.Cameras, Doors = fs.Doors, Floodlights = fs.Floodlights, Armory = fs.Armory };
            // The place itself fights back a little (staff, regulars, a locked door): an unguarded front is never a free win.
            FrontDef fdef = _content.Front(frontId);
            return DefenseRating.Compute(posted, up, hour) + DefenseRating.FrontBase(fdef != null ? fdef.Tier : 0);
        }

        /// <summary>You're in the game once you've taken a front (or held one before): until then the crews leave the
        /// city alone, with no turf moves, no attacks and no texts.</summary>
        public bool InTheGame() { return OwnedCount() > 0 || _s.LastHeldDay > 0; }

        public int OwnedCount()
        {
            int n = 0;
            foreach (FrontState f in _s.Fronts) if (f.Owner == Owners.Player) n++;
            return n;
        }

        /// <summary>Tonight's income from every front you own.</summary>
        public int DailyIncome()
        {
            int n = 0;
            foreach (FrontState f in _s.Fronts)
            {
                if (f.Owner != Owners.Player || f.Damaged) continue; // a trashed front (ProtectedMode) makes nothing tonight
                n += Economy.FrontIncome(_content.Front(f.Id), f, _s.Day, OwnedCount(), IncomeMult);
            }
            return n;
        }

        /// <summary>Tonight's take from one front, with its established and network bonuses.</summary>
        public int FrontIncome(string frontId)
        {
            FrontState f = Find(frontId);
            return f == null || f.Owner != Owners.Player || f.Damaged ? 0 : Economy.FrontIncome(_content.Front(frontId), f, _s.Day, OwnedCount(), IncomeMult);
        }

        public int DailyWages()
        {
            int n = 0;
            int living = LivingCount();
            foreach (GuardState g in _s.Guards) if (g.Status != GuardStatus.Dead) n += Economy.WageFor((Rank)g.Rank, living, WageMult);
            return n;
        }

        /// <summary>A new recruit with a name and a face. Returns null if the roster or reserve is full.</summary>
        public GuardState Recruit(Random rng)
        {
            if (LivingCount() >= MaxRoster || ReserveCount() >= MaxReserve) return null;
            GuardState g = NewGuard(rng);
            g.Id = _s.NextGuardId++;
            Stats.Set(g, Stats.Seed((Trait)g.Trait, rng));
            _s.Guards.Add(g);
            return g;
        }

        /// <summary>About a third of recruits go by a street name; the rest are just first and last names.</summary>
        public const double NickChance = 0.35;
        /// <summary>Recruits are women about 4 times in 10.</summary>
        public const double FemaleChance = 0.4;

        /// <summary>Someone on the roster, in today's offers or in a crew already has this first and last name.</summary>
        public bool NameTaken(string first, string last)
        {
            foreach (GuardState g in _s.Guards) if (g.First == first && g.Last == last) return true;
            foreach (GuardState g in _s.Offers) if (g.First == first && g.Last == last) return true;
            if (_s.Turncoat != null && _s.Turncoat.First == first && _s.Turncoat.Last == last) return true;
            foreach (CrewState c in _s.Crews)
                if (c.Members != null) foreach (CrewMember m in c.Members) if (m.First == first && m.Last == last) return true;
            return false;
        }

        private GuardState NewGuard(Random rng)
        {
            NamesFile names = _content.Names;
            ModelsFile models = _content.Models;
            bool female = models.GuardsFemale.Count > 0 && (models.GuardsMale.Count == 0 || rng.NextDouble() < FemaleChance);
            string first, last;
            int tries = 0;
            do
            {
                first = Pick(rng, female ? names.FemaleNames : names.MaleNames);
                last = Pick(rng, names.Surnames);
            } while (NameTaken(first, last) && ++tries < 12);
            var g = new GuardState
            {
                Id = 0,
                First = first,
                Nick = rng.NextDouble() < NickChance ? Pick(rng, names.Nicknames) : "",
                Last = last,
                Model = Pick(rng, female ? models.GuardsFemale : models.GuardsMale),
                Rank = (int)Rank.Recruit,
                Weapon = (int)Weapon.Knife,
                Trait = (int)Trait.None,
                Status = GuardStatus.Active,
                Front = null,
                Post = GuardState.Reserve
            };
            return g;
        }

        /// <summary>Posts a guard. Only at fronts you own, only at posts the front has.
        /// Whoever stood there goes back to the reserve (the swap is allowed even when the reserve is full).</summary>
        public bool Assign(GuardState g, string frontId, int post)
        {
            if (g == null || g.Status == GuardStatus.Dead) return false;
            FrontDef def = _content.Front(frontId);
            if (def == null || !PlayerOwns(frontId)) return false;
            if (post < 0 || post >= def.Capacity) return false;
            GuardState current = AtPost(frontId, post);
            if (current == g) return true;
            if (current != null) { current.Front = g.Front; current.Post = g.Post; } // swap places
            g.Front = frontId;
            g.Post = post;
            return true;
        }

        public void SendToReserve(GuardState g)
        {
            if (g == null) return;
            g.Front = null;
            g.Post = GuardState.Reserve;
        }

        /// <summary>Is permanent death on? The INI must allow it and the Office's switch must not have turned it off.</summary>
        public bool PermanentDeath(bool iniPermanentDeath) { return iniPermanentDeath && !State.GuardsRecover; }

        /// <summary>Permanent death (or an injury when PermanentDeath=false). The guard leaves the post either way.</summary>
        public void GuardDown(GuardState g, string where, bool permanentDeath, long nowActiveMs, long recoveryMs)
        {
            if (g == null || g.Status == GuardStatus.Dead) return;
            g.Escort = false;
            if (permanentDeath)
            {
                g.Status = GuardStatus.Dead;
                g.FellAt = where;
                g.FellDay = _s.Day;
                g.Front = null;
                g.Post = GuardState.Reserve;
            }
            else
            {
                g.Status = GuardStatus.Injured;
                g.RecoverAtMs = nowActiveMs + (long)(recoveryMs * Stats.RecoveryFactor(Stats.HasSkills(g) ? g.Stamina : Stats.Average));
                // Injured guards keep their post and return to it by themselves.
            }
        }

        /// <summary>Back on duty once recovered. Returns how many came back.</summary>
        public int Recover(long nowActiveMs)
        {
            int n = 0;
            foreach (GuardState g in _s.Guards)
                if (g.Status == GuardStatus.Injured && nowActiveMs >= g.RecoverAtMs) { g.Status = GuardStatus.Active; n++; }
            return n;
        }

        private static string Pick(Random rng, List<string> list) { return list[rng.Next(list.Count)]; }
    }
}
