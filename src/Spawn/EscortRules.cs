// Fronts & Rivals: bodyguards. Pure rules, no game calls, unit-tested.
// Bodyguards are earned: the first at 8 fronts, the second at 14, and only Soldiers or better (a Recruit isn't trusted
// with your back yet). They leave their post to follow you around the city and fight at your side.
// Their post stays theirs: send them back and they return to it.
using System.Collections.Generic;

namespace FrontsAndRivals.Spawn
{
    public static class EscortRules
    {
        public const int Max = 2;
        public const float LeftBehindRange = 200f;  // further than this (you drove off): they catch up, re-placed near you
        public const float BodyRange = 100f;        // a fallen bodyguard's body is cleared once you're this far away
        public const int Reserve = 10;              // ped slots always left for a live fight at a front

        /// <summary>Room for one more bodyguard ped without eating into the slots a live defense needs.</summary>
        public static bool Fits(int pedCount, int maxPeds) { return pedCount + 1 <= maxPeds - Reserve; }

        public const int WaitForRoomMs = 10000;     // kept out by a full street this long: they come anyway
        public const int ReserveWhenWaiting = 4;    // ...leaving only this much room

        /// <summary>The same for a bodyguard who has been waiting for room: they're yours, so a busy street can't keep them
        /// away for good. During a live fight its attackers are here already and nothing has to be kept free.</summary>
        public static bool Fits(int pedCount, int maxPeds, int waitedMs, bool liveFight)
        {
            if (liveFight) return pedCount + 1 <= maxPeds;
            return Fits(pedCount, maxPeds) || waitedMs >= WaitForRoomMs && pedCount + 1 <= maxPeds - ReserveWhenWaiting;
        }

        /// <summary>Lost them: too far behind for anyone to run, or well behind with nothing to keep them (out of your sight and not
        /// fighting).</summary>
        public static bool LeftBehind(float metres, bool seenOrFighting) { return metres > LeftBehindRange || metres > 90f && !seenOrFighting; }

        /// <summary>Fronts you must hold for the first and second bodyguard: a perk of a real empire.</summary>
        public const int FirstAt = 8, SecondAt = 14;

        /// <summary>How many bodyguards you've earned: none before 8 fronts, one at 8, two at 14.</summary>
        public static int Slots(int frontsHeld) { return frontsHeld >= SecondAt ? 2 : frontsHeld >= FirstAt ? 1 : 0; }

        /// <summary>Fronts needed for the next bodyguard, or -1 when you have both.</summary>
        public static int NextAt(int frontsHeld) { return frontsHeld < FirstAt ? FirstAt : frontsHeld < SecondAt ? SecondAt : -1; }

        /// <summary>Rank 1 (Soldier) or better.</summary>
        public static bool Trusted(int rank) { return rank >= 1; }

        /// <summary>Can this guard be called? Healthy, a Soldier or better, not already with you, and a slot free.</summary>
        public static bool CanCall(bool active, bool alreadyEscort, int escortsNow, int frontsHeld, int rank)
        {
            return active && !alreadyEscort && Trusted(rank) && escortsNow < Slots(frontsHeld);
        }

        /// <summary>Does this bodyguard appear with the character you're playing? With the lock on, a bodyguard stays with
        /// the character who called them (Michael, Franklin or Trevor); one from before 3.3 has nobody yet and joins
        /// whoever is playing. With the lock off, they follow anyone.</summary>
        public static bool WithCharacter(string escortWith, string playing, bool lockToCharacter)
        {
            return !lockToCharacter || string.IsNullOrEmpty(escortWith) || string.IsNullOrEmpty(playing) || escortWith == playing;
        }

        /// <summary>Call in the Crew: up to three of your guards drive to you once a day and fight at your side for three
        /// minutes, then head home. Reserve guards come first, then guards posted at fronts away from you.</summary>
        public const int CallSize = 3;

        /// <summary>What a called-in guard brings: their own gun, or a borrowed pistol if a knife is all they have (it's only
        /// for the call; what they own doesn't change).</summary>
        public static int CallWeapon(int owned) { return System.Math.Max(owned, (int)FrontsAndRivals.Rules.Weapon.Pistol); }

        public const int CallStayMs = 180000;

        // The drive to you: long enough to see them pull up, never a long wait. A car held up out of sight is moved closer.
        public const float StartNear = 70f, StartFar = 180f;         // where they set off, in a straight line from you
        public const float CatchUpNear = 45f, CatchUpFar = 110f;     // ...and where a car that fell behind carries on
        public const float OnFootRange = 80f;                        // close enough to get out and come the rest of the way on foot
        public const int CatchUpAfterMs = 18000, CatchUpEveryMs = 10000, StuckMs = 4000, DriveMaxMs = 60000;

        /// <summary>The best street to set off from: out of your sight, at the right distance, with the shortest way by road.
        /// Returns its index, or -1 when none will do.</summary>
        public static int BestStart(IList<float> straight, IList<float> byRoad, IList<bool> seen, float near, float far)
        {
            int best = -1;
            float shortest = float.MaxValue;
            for (int i = 0; i < straight.Count; i++)
            {
                if (seen[i] || straight[i] < near || straight[i] > far) continue;
                // No route known (the game answers 0 or 100000): only better than nothing.
                float way = byRoad[i] >= straight[i] * 0.9f && byRoad[i] < 5000f ? byRoad[i] : 5000f + straight[i];
                if (way < shortest) { shortest = way; best = i; }
            }
            return best;
        }

        /// <summary>Time to move their car closer (only ever done out of your sight)?</summary>
        public static bool ShouldCatchUp(int drivingMs, int sinceMovedMs, int stillMs, float metres)
        {
            if (metres <= CatchUpNear) return false;
            return sinceMovedMs >= CatchUpEveryMs && (drivingMs >= CatchUpAfterMs || stillMs >= StuckMs);
        }

        /// <summary>A crew call fits the ped budget: three more people and their car, with room left for a live fight.</summary>
        public static bool CallFits(int pedCount, int maxPeds, int carCount, int maxCars) { return pedCount + CallSize <= maxPeds - Reserve && carCount < maxCars; }

        /// <summary>null when the crew can come, or why not: "noFronts", "usedToday" or "nobody".</summary>
        public static string CallBlocked(int day, int lastCallDay, int frontsHeld, int teamSize)
        {
            if (frontsHeld == 0) return "noFronts";
            if (day == lastCallDay) return "usedToday";
            if (teamSize == 0) return "nobody";
            return null;
        }

        /// <summary>Franklin runs with his people: his bodyguards and called-in crew shoot a little straighter (+10 aim).</summary>
        public static int AimBonus(string who) { return who == "franklin" ? 10 : 0; }

        /// <summary>Old form: two slots, any rank (kept for the tests of the ped budget).</summary>
        public static bool CanCall(bool active, bool alreadyEscort, int escortsNow)
        {
            return active && !alreadyEscort && escortsNow < Max;
        }
    }
}
