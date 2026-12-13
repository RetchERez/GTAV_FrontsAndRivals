// Fronts & Rivals: raids. Send your guards to take a rival front without going yourself.
// The mirror of the crews' attacks on you, decided by the same guard rules. Pure: no game calls, unit-tested.
using System;
using System.Collections.Generic;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;

namespace FrontsAndRivals.Rules
{
    public static class Raids
    {
        public const long RaidMs = 3 * Attacks.Minute; // about how long until word comes back
        public const int MaxGuards = 4;

        /// <summary>How many guards a raid can take: 4, then 5 once you hold 10 fronts and 6 at 20 (the whole reserve).
        /// A bigger outfit sends a bigger party, so the big fronts stay worth raiding late in the game.</summary>
        public static int PartySize(int frontsHeld) { return frontsHeld >= 20 ? 6 : frontsHeld >= 10 ? 5 : MaxGuards; }

        /// <summary>Below this, the Office says the front is best taken in person.</summary>
        public const double LongShot = 0.25;
        public const double DugInBonus = 1.8;          // the crew fights hard at its own door: challenging, but a good crew has the edge

        /// <summary>How many crew soldiers hold this front tonight: its size, fewer if weakened or the crew is short of
        /// people, but never fewer than its skeleton guard (2 at a small front, 3 mid-size, 4 big). A crew always keeps
        /// someone on every front it holds, so no front is ever empty and free for the taking.</summary>
        public static int Soldiers(FrontDef def, FrontState f, CrewState crew, int day)
        {
            if (def == null || crew == null) return 0;
            int n = FrontDef.CrewSoldiers(def);
            if (f != null && f.WeakUntilDay >= day) n = Math.Max(1, n - 1 - def.Tier); // thinned out
            return Math.Max(Math.Min(n, MinGuard(def)), Math.Min(n, Math.Max(0, crew.Manpower)));
        }

        /// <summary>The skeleton guard a crew keeps on a front however short of people it is.</summary>
        public static int MinGuard(FrontDef def) { return def == null ? 0 : 2 + Math.Min(2, Math.Max(0, def.Tier)); }

        /// <summary>A front's defense against a raid, with street heat (the car wash's melee kids ignore it and count 60%).</summary>
        public static double FrontDefense(CrewDef crew, FrontDef def, int soldiers, int heat)
        {
            if (def != null && def.Starter) return CrewDefense(crew, soldiers) * StarterFactor;
            return CrewDefense(crew, soldiers) * Heat.CrewDefenseFactor(heat);
        }

        public const double StarterFactor = 0.6;

        public static double CrewDefense(CrewDef crew, int soldiers)
        {
            return crew == null ? 0 : soldiers * crew.SoldierPower * DugInBonus;
        }

        /// <summary>Your raiding party's strength: the same formula as guarding, without a front's upgrades.</summary>
        public static double TeamPower(IList<GuardRecord> team, int hour)
        {
            return DefenseRating.Compute(team, new FrontUpgrades(), hour);
        }

        public static double WinChance(double teamPower, double crewDefense) { return Resolver.WinChance(teamPower, crewDefense); }

        public sealed class Outcome
        {
            public bool Won;
            /// <summary>No fight: the front changed hands while they were on the way, or nobody could go.</summary>
            public bool Aborted;
            public string FrontId, CrewId;
            public List<GuardState> Dead = new List<GuardState>();
            public List<GuardState> Injured = new List<GuardState>();
            public int SoldiersLost;
        }

        /// <summary>Settles a raid. A win hands you the front (with the usual grace period); a loss angers the crew.
        /// Survivors gain 2 XP and skills either way.</summary>
        public static Outcome Resolve(EmpireState s, ContentDb content, Empire empire, Random rng, int hour, long nowMs,
                                      bool permanentDeath, long recoveryMs)
        {
            RaidState raid = s.Raid;
            var o = new Outcome();
            if (raid == null) return o;
            if (raid.Hour.HasValue) hour = raid.Hour.Value; // the odds you were shown were for the hour they left
            s.Raid = null;
            o.FrontId = raid.Front;
            o.CrewId = raid.Crew;
            FrontDef def = content.Front(raid.Front);
            FrontState fs = empire.Find(raid.Front);
            CrewDef crewDef = content.Crew(raid.Crew);
            CrewState crew = Nemesis.Crew(s, raid.Crew);
            if (def == null || fs == null || crewDef == null || crew == null) return o;

            var team = new List<GuardState>();
            var records = new List<GuardRecord>();
            foreach (int id in raid.GuardIds)
            {
                GuardState g = empire.Guard(id);
                if (g == null || g.Status != GuardStatus.Active) continue;
                team.Add(g);
                records.Add(Empire.Record(g));
            }
            // Someone else took it meanwhile, or nobody could go: the crew comes home.
            if (team.Count == 0 || fs.Owner != raid.Crew) { o.Aborted = true; return o; }

            int soldiers = Soldiers(def, fs, crew, s.Day);
            double power = TeamPower(records, hour), defense = FrontDefense(crewDef, def, soldiers, s.Heat) * Difficulty.Strength(s.Difficulty);
            o.Won = soldiers == 0 || rng.NextDouble() < WinChance(power, defense);
            double r = power + defense <= 0 ? 0.5 : defense / (power + defense);
            string where = Lang.T("world.raids.where", "front", def.ShortName);

            foreach (GuardState g in team)
            {
                double injury = (o.Won ? 0.5 : 0.8) * r * Stats.InjuryFactor(g.Stamina);
                double death = (o.Won ? 0.12 : 0.3) * r * Stats.DeathFactor(g.Stealth);
                if (g.Trait == (int)Trait.Tough) injury *= 0.5; // the trait says so, wherever they fight
                if (g.Trait == (int)Trait.Hothead) death *= 2.0;
                if (g.Vest) { injury *= DefenseRating.VestInjury; death *= DefenseRating.VestDeath; }
                double roll = rng.NextDouble();
                if (roll < death)
                {
                    empire.GuardDown(g, where, permanentDeath, nowMs, recoveryMs);
                    if (permanentDeath) { o.Dead.Add(g); s.Memorial.Add(Lang.T("world.raids.memorial", "name", g.FullName, "rank", Economy.RankName((Rank)g.Rank), "where", where)); }
                    else o.Injured.Add(g);
                }
                else if (roll < death + injury) { empire.GuardDown(g, where, false, nowMs, recoveryMs); o.Injured.Add(g); }
                else
                {
                    g.Xp += 2;
                    Stats.Add(g, Stats.Defense(o.Won));
                    Attacks.Promote(g);
                }
            }

            o.SoldiersLost = o.Won ? soldiers : Math.Max(1, (int)Math.Round(soldiers * 0.4));
            crew.Manpower = Math.Max(0, crew.Manpower - o.SoldiersLost);
            crew.LastContactDay = s.Day;
            if (o.Won)
            {
                Attacks.TakeFront(s, empire, fs, raid.Crew); // a raid is never a quiet job: a crowd of your people went in
                Attacks.GracePeriod(s, def.Id, nowMs);
            }
            else
            {
                Nemesis.AddGrudge(crew, Nemesis.GrudgeRepelled);
                crew.LastMove = Lang.T("world.raids.lastMove.beatOff", "front", def.ShortName);
            }
            return o;
        }
    }
}
