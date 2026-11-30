// Fronts & Rivals: bodyguards. Pure rules, no game calls, unit-tested.
// Bodyguards are earned: the first at 8 fronts, the second at 14, and only Soldiers or better (a Recruit isn't trusted
// with your back yet). They leave their post to follow you around the city and fight at your side.
// Their post stays theirs: send them back and they return to it.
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
        public const int CallStayMs = 180000;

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
