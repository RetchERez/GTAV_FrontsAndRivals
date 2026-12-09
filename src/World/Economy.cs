// Fronts & Rivals: prices, wages and the midnight payout. Pure: no game calls, unit-tested.
// Numbers from design doc v1.0 (Guards, Fronts). Starting values; multipliers come from the INI.
using System;
using System.Collections.Generic;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;

namespace FrontsAndRivals.Rules
{
    public static class Economy
    {
        /// <summary>The three characters, as the save and the INI name them.</summary>
        public static readonly string[] Characters = { "michael", "franklin", "trevor" };

        /// <summary>INI [Economy] IncomeGoesTo: "playing" (whoever you play at midnight), "split" (three ways) or one
        /// character. Anything else reads as "playing".</summary>
        public static string IncomeMode(string setting)
        {
            string s = (setting ?? "").Trim().ToLowerInvariant();
            if (s == "split" || Array.IndexOf(Characters, s) >= 0) return s;
            return "playing";
        }

        /// <summary>Who gets the night's cash, and how much: everything to whoever is playing, a three-way split (the odd
        /// dollar or two to whoever is playing), or everything to one character. The total is always the night's net.
        /// "playing" stands for the current character when you're none of the three.</summary>
        public static Dictionary<string, int> CashShares(int net, string mode, string playing)
        {
            var shares = new Dictionary<string, int>();
            string me = Array.IndexOf(Characters, playing ?? "") >= 0 ? playing : "playing";
            mode = IncomeMode(mode);
            if (mode == "playing") { shares[me] = net; return shares; }
            if (mode != "split") { shares[mode] = net; return shares; }
            int each = net / 3;
            foreach (string c in Characters) shares[c] = each;
            string extraTo = me == "playing" ? "franklin" : me;
            shares[extraTo] += net - each * 3;
            return shares;
        }


        /// <summary>Story Mode scale. A front pays about what a Story Mode property does (a small one about $7,000 a week,
        /// like Smoke on the Water's $9,300) and the running costs scale with it. Front prices don't: like property, a
        /// front takes a good while to pay for itself. fronts.json keeps the design-doc incomes; this brings them down.</summary>
        public const double StoryScale = 0.25;

        /// <summary>What a front pays a night before its bonuses.</summary>
        public static int BaseIncome(FrontDef def) { return def == null ? 0 : (int)Math.Round(def.Income * StoryScale); }

        /// <summary>The Broker's first text comes after Franklin's first mission; this is the fallback for a game already
        /// past it (ten minutes of free roam).</summary>
        public const long BrokerFallbackMs = 10 * 60000L;
        public static bool BrokerReady(long freeRoamMs)
        {
            return freeRoamMs > BrokerFallbackMs;
        }

        public const int RecruitsPerDay = 4;
        public const int MaxNightsPaidOnSkip = 3; // sleeping across midnights pays at most 3

        /// <summary>Wage per in-game day by rank.</summary>
        public static int Wage(Rank r)
        {
            // Fun over realism: cheap for a small crew. A big crew gets expensive through PayrollFactor, not these.
            switch (r)
            {
                case Rank.Recruit: return 150;
                case Rank.Soldier: return 250;
                case Rank.Veteran: return 350;
                default: return 500;
            }
        }

        /// <summary>Hiring price for a recruit: the trait's price, then more for better skills and less for weaker ones
        /// (x0.86 at overall 20, x1.0 at 38, x1.18 at 60), rounded to $50.</summary>
        public const int MinHire = 150;

        /// <summary>What a recruit asks: their trait's price scaled by their skills, from about x0.9 for a weak one (skills
        /// around 20) to x2 for a standout (65), never under $150. A typical recruit costs $250-$450, the best about $700.</summary>
        public static int HirePrice(Trait t, int overallSkill)
        {
            double f = 0.4 + Math.Max(0, Math.Min(100, overallSkill)) / 40.0;
            return Math.Max(MinHire, (int)(Math.Round(HirePrice(t) * f / 25.0) * 25));
        }

        /// <summary>A trait's base hiring price, $150-$300 (skills then scale it).</summary>
        public static int HirePrice(Trait t)
        {
            switch (t)
            {
                // Before skills: about what a Story Mode character pays someone to watch their back for a while.
                case Trait.Sharpshooter: return 300;
                case Trait.Tough: return 275;
                case Trait.Medic: return 275;
                case Trait.Hothead: return 250;
                case Trait.NightOwl: return 225;
                case Trait.Loyal: return 225;
                case Trait.Nervous: return 150;
                default: return 200;
            }
        }

        public static string TraitName(Trait t)
        {
            switch (t)
            {
                case Trait.Sharpshooter: return Lang.T("world.economy.trait.sharpshooter");
                case Trait.Tough: return Lang.T("world.economy.trait.tough");
                case Trait.Hothead: return Lang.T("world.economy.trait.hothead");
                case Trait.NightOwl: return Lang.T("world.economy.trait.nightOwl");
                case Trait.Lookout: return Lang.T("world.economy.trait.lookout");
                case Trait.Medic: return Lang.T("world.economy.trait.medic");
                case Trait.Loyal: return Lang.T("world.economy.trait.loyal");
                case Trait.Nervous: return Lang.T("world.economy.trait.nervous");
                case Trait.None: return Lang.T("world.economy.trait.none");
                default: return t.ToString();
            }
        }

        public static string TraitEffect(Trait t)
        {
            switch (t)
            {
                case Trait.Sharpshooter: return Lang.T("world.economy.traitEffect.sharpshooter");
                case Trait.Tough: return Lang.T("world.economy.traitEffect.tough");
                case Trait.Hothead: return Lang.T("world.economy.traitEffect.hothead");
                case Trait.NightOwl: return Lang.T("world.economy.traitEffect.nightOwl");
                case Trait.Medic: return Lang.T("world.economy.traitEffect.medic");
                case Trait.Loyal: return Lang.T("world.economy.traitEffect.loyal");
                case Trait.Nervous: return Lang.T("world.economy.traitEffect.nervous");
                default: return "";
            }
        }

        public static string RankName(Rank r)
        {
            switch (r)
            {
                case Rank.Recruit: return Lang.T("world.economy.rank.recruit");
                case Rank.Soldier: return Lang.T("world.economy.rank.soldier");
                case Rank.Veteran: return Lang.T("world.economy.rank.veteran");
                case Rank.Lieutenant: return Lang.T("world.economy.rank.lieutenant");
                default: return r.ToString();
            }
        }

        public static string WeaponName(Weapon w)
        {
            switch (w)
            {
                case Weapon.Knife: return Lang.T("world.economy.weapon.knife");
                case Weapon.Pistol: return Lang.T("world.economy.weapon.pistol");
                case Weapon.Shotgun: return Lang.T("world.economy.weapon.shotgun");
                case Weapon.Smg: return Lang.T("world.economy.weapon.smg");
                default: return Lang.T("world.economy.weapon.carbineRifle");
            }
        }

        /// <summary>"a pistol", "an SMG", "a carbine rifle": a whole line per gun, so each language puts its own article.</summary>
        public static string WithArticle(Weapon w)
        {
            switch (w)
            {
                case Weapon.Knife: return Lang.T("world.economy.weaponWithArticle.knife");
                case Weapon.Pistol: return Lang.T("world.economy.weaponWithArticle.pistol");
                case Weapon.Shotgun: return Lang.T("world.economy.weaponWithArticle.shotgun");
                case Weapon.Smg: return Lang.T("world.economy.weaponWithArticle.smg");
                default: return Lang.T("world.economy.weaponWithArticle.carbineRifle");
            }
        }

        /// <summary>What each gun costs: its Story Mode Ammu-Nation price (GTABase). At Story Mode scale these fit:
        /// a pistol is a third of a small front's night, a carbine about two nights. Rank gates the top (MaxWeapon).</summary>
        public static int WeaponPrice(Weapon w)
        {
            switch (w)
            {
                case Weapon.Knife: return 0;
                case Weapon.Pistol: return 350;
                case Weapon.Shotgun: return 550;
                case Weapon.Smg: return 1300;
                default: return 2100; // carbine rifle
            }
        }

        // ---- 2. guns unlock with rank ----

        /// <summary>Body armour for one guard. Every rank can wear it; it's money, not experience.</summary>
        public const int VestPrice = 750;

        /// <summary>The best gun a guard of this rank will carry: Recruits up to the pump shotgun, Soldiers the SMG,
        /// Veterans and Lieutenants the carbine rifle.</summary>
        public static Weapon MaxWeapon(Rank r)
        {
            switch (r)
            {
                case Rank.Recruit: return Weapon.Shotgun;
                case Rank.Soldier: return Weapon.Smg;
                default: return Weapon.CarbineRifle;
            }
        }

        /// <summary>The rank a guard needs before they can carry this gun.</summary>
        public static Rank RankFor(Weapon w)
        {
            if (w <= Weapon.Shotgun) return Rank.Recruit;
            if (w == Weapon.Smg) return Rank.Soldier;
            return Rank.Veteran;
        }

        // ---- 3. the Broker's trust ----

        /// <summary>Fronts you must already hold before the Broker sells you, or backs your claim on, a front of this tier:
        /// small ones from the start, mid-size from 3, the biggest (clubs, factories, depots) from 8.</summary>
        public static int TrustNeeded(int tier) { return tier >= 2 ? 8 : tier == 1 ? 3 : 0; }

        /// <summary>XP needed for the next rank, or -1 at Lieutenant.</summary>
        public static int NextRankXp(Rank r)
        {
            switch (r)
            {
                case Rank.Recruit: return 3;
                case Rank.Soldier: return 8;
                case Rank.Veteran: return 15;
                default: return -1;
            }
        }

        /// <summary>Price of the next gun up the ladder (its Ammu-Nation price), or -1 at the carbine rifle.</summary>
        public static int UpgradePrice(Weapon current)
        {
            return current >= DefenseRating.TopWeapon ? -1 : WeaponPrice(current + 1);
        }

        /// <summary>Total to take one guard from a knife to the carbine rifle.</summary>
        public static int FullLadderPrice()
        {
            int sum = 0;
            for (Weapon w = Weapon.Knife; w < DefenseRating.TopWeapon; w++) sum += UpgradePrice(w);
            return sum;
        }

        public sealed class Payout
        {
            public int Income;
            public int Wages;
            public int Net { get { return Income - Wages; } }
            public List<GuardState> Quit = new List<GuardState>();
            /// <summary>A good or bad night at one front (0 when every front had an ordinary night).</summary>
            public string SwingFront;
            public int SwingAmount;
            public int DamagedSkipped;
        }

        /// <summary>One in-game midnight. Wages come out before income; if the player can't cover them,
        /// the newest non-Loyal guard quits (one at a time until the rest can be paid).</summary>
        public const int FreePayroll = 12;

        /// <summary>Wages only bite with a big crew: up to 12 guards pay the base wage; every guard past 12 adds 4% to
        /// everyone's wage, up to x3 (60 guards is about x2.9).</summary>
        public static double PayrollFactor(int livingGuards)
        {
            return Math.Min(3.0, 1.0 + 0.04 * Math.Max(0, livingGuards - FreePayroll));
        }

        /// <summary>Tonight's wage for one guard, with the big-crew surcharge.</summary>
        public static int WageFor(Rank r, int livingGuards, double wageMult)
        {
            return (int)Math.Round(Wage(r) * StoryScale * PayrollFactor(livingGuards) * wageMult);
        }

        // ---- more fronts, more money ----

        /// <summary>A front pays more the longer you keep it: +3% for every in-game day held, up to +30% (ten days).
        /// Losing it resets this. Gentle on purpose, so money still matters in the mid-game.</summary>
        public static double EstablishedFactor(int daysHeld) { return 1.0 + Math.Min(0.3, 0.03 * Math.Max(0, daysHeld)); }

        /// <summary>Every front you hold makes the rest pay more (shared suppliers, laundering, reputation):
        /// +1.5% on all fronts per front past the first, up to +20%. More fronts always means more money, never runaway.</summary>
        public static double NetworkFactor(int frontsHeld) { return 1.0 + Math.Min(0.2, 0.015 * Math.Max(0, frontsHeld - 1)); }

        /// <summary>Which upgrades a front can take, by size: small shops Cameras and Floodlights; mid-size places add
        /// Reinforced Doors; the big ones add an Armory. (Anything bought before this rule stays.)</summary>
        public static bool CanInstall(string upgrade, int tier)
        {
            switch (upgrade)
            {
                case "Cameras": case "Floodlights": return true;
                case "Reinforced Doors": return tier >= 1;
                case "Armory": return tier >= 2;
                default: return false;
            }
        }

        public static int UpgradeSlots(int tier) { return tier >= 2 ? 4 : tier == 1 ? 3 : 2; }

        /// <summary>Front upgrades cost more on bigger businesses: x1 small, x1.5 mid-size, x2.5 big. Kitting out a club
        /// stays a real decision even when the money is rolling in.</summary>
        public static int UpgradePrice(int basePrice, int tier)
        {
            double f = tier >= 2 ? 2.5 : tier == 1 ? 1.5 : 1.0;
            return (int)(Math.Round(basePrice * 0.5 * f / 250.0) * 250); // half the design price at Story Mode scale
        }

        /// <summary>What one front pays tonight.</summary>
        public static int FrontIncome(FrontDef def, FrontState f, int day, int frontsHeld, double incomeMult)
        {
            if (def == null) return 0;
            return (int)Math.Round(def.Income * StoryScale * EstablishedFactor(day - (f != null ? f.HeldSinceDay : day)) * NetworkFactor(frontsHeld) * incomeMult);
        }

        /// <summary>Tip-offs: about one morning in five, the street says one crew front is short-handed today. It is: that
        /// front has fewer soldiers until midnight (FrontState.WeakUntilDay). Never the crew's boss front, never one
        /// already thin. Returns the front's id, or null for no tip today.</summary>
        public const double TipOffChance = 0.2;

        /// <summary>Cops raid a rival front: about one night in eight, police hit a crew front so it's short-handed the
        /// next day. Rolled after the tip-off; skips fronts already thinned (so never the tip-off front).</summary>
        public const double CopsRaidChance = 0.125;

        public static string PickTipOff(EmpireState s, ContentDb content, Random rng)
        {
            return PickThinnedFront(s, content, rng, TipOffChance);
        }

        public static string PickCopsRaid(EmpireState s, ContentDb content, Random rng)
        {
            return PickThinnedFront(s, content, rng, CopsRaidChance);
        }

        private static string PickThinnedFront(EmpireState s, ContentDb content, Random rng, double chance)
        {
            if (rng == null || rng.NextDouble() >= chance) return null;
            bool any = false;
            foreach (FrontState f in s.Fronts) if (f.Owner == Owners.Player) { any = true; break; }
            if (!any) return null; // only once you're in the game
            var picks = new List<FrontState>();
            foreach (FrontState f in s.Fronts)
            {
                if (!Owners.IsCrew(f.Owner) || f.WeakUntilDay >= s.Day) continue;
                FrontDef def = content.Front(f.Id);
                if (def == null || !def.Door.IsSet) continue;
                if (f.Id == Nemesis.BossFront(s, content, f.Owner)) continue;
                picks.Add(f);
            }
            if (picks.Count == 0) return null;
            FrontState pick = picks[rng.Next(picks.Count)];
            pick.WeakUntilDay = s.Day;
            return pick.Id;
        }

        /// <summary>Good and bad nights: about one night in five, one of your fronts makes half again its take, or half of
        /// it goes missing. Up and down are equally likely and the same size, so over time they cancel out.</summary>
        public const double SwingChance = 0.2, SwingPart = 0.5;

        public static Payout Midnight(EmpireState s, ContentDb content, long playerCash, double incomeMult, double wageMult)
        {
            return Midnight(s, content, playerCash, incomeMult, wageMult, null);
        }

        /// <param name="rng">For good and bad nights; null for an ordinary night everywhere.</param>
        public static Payout Midnight(EmpireState s, ContentDb content, long playerCash, double incomeMult, double wageMult, Random rng)
        {
            var p = new Payout();
            var earned = new List<FrontState>(); // fronts that made money tonight (a damaged one is skipped)
            int held = 0;
            foreach (FrontState f in s.Fronts) if (f.Owner == Owners.Player) held++;
            foreach (FrontState f in s.Fronts)
            {
                if (f.Owner != Owners.Player) continue;
                if (f.Damaged) { f.Damaged = false; p.DamagedSkipped++; continue; } // protected mode: no take tonight, fixed by morning
                p.Income += FrontIncome(content.Front(f.Id), f, s.Day, held, incomeMult);
                if (content.Front(f.Id) != null) earned.Add(f);
            }
            if (rng != null && held > 0 && rng.NextDouble() < SwingChance)
            {
                var open = earned;
                if (open.Count > 0)
                {
                    FrontState lucky = open[rng.Next(open.Count)];
                    int take = FrontIncome(content.Front(lucky.Id), lucky, s.Day, held, incomeMult);
                    int amount = (int)Math.Round(take * SwingPart) * (rng.Next(2) == 0 ? 1 : -1);
                    if (amount != 0) { p.Income = Math.Max(0, p.Income + amount); p.SwingFront = lucky.Id; p.SwingAmount = amount; }
                }
            }
            while (true)
            {
                p.Wages = 0;
                int living = 0;
                foreach (GuardState g in s.Guards) if (g.Status != GuardStatus.Dead) living++;
                foreach (GuardState g in s.Guards)
                    if (g.Status != GuardStatus.Dead) p.Wages += WageFor((Rank)g.Rank, living, wageMult);
                if (playerCash + p.Income >= p.Wages) break;

                GuardState newest = null;
                foreach (GuardState g in s.Guards)
                    if (g.Status != GuardStatus.Dead && g.Trait != (int)Trait.Loyal && (newest == null || g.Id > newest.Id)) newest = g;
                if (newest == null) break; // only Loyal guards left: they wait for their money
                s.Guards.Remove(newest);
                p.Quit.Add(newest);
            }
            return p;
        }
    }

    /// <summary>Counts in-game midnights from the game's calendar date, so sleeping or a character switch
    /// that jumps the clock still pays each skipped day (at most 3).</summary>
    public static class GameCalendar
    {
        public static string Stamp(DateTime gameDate) { return gameDate.ToString("yyyy-MM-dd"); }

        /// <summary>How many midnights to process since the last seen date. 0 the first time.</summary>
        public static int MidnightsSince(string lastStamp, DateTime gameDate)
        {
            if (string.IsNullOrEmpty(lastStamp)) return 0;
            DateTime last;
            if (!DateTime.TryParseExact(lastStamp, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out last)) return 0;
            int days = (int)(gameDate.Date - last.Date).TotalDays;
            if (days <= 0) return 0; // a clock set backwards never pays
            return Math.Min(days, Economy.MaxNightsPaidOnSkip);
        }
    }
}
