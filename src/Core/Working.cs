// Fronts & Rivals: peace while you work. Another mod can say in the script domain that you're on one of its jobs; rival
// crews then leave you alone unless you attack them, and the job's mod can see if you did. Without such a mod nothing
// changes. Plain values only, so neither mod needs the other.
using System;

namespace FrontsAndRivals.Core
{
    public static class Working
    {
        public const string Key = "GTAV.Working";                         // set by the job's mod: its name, or null
        public const string SupportKey = "FrontsAndRivals.WorkPeace";     // set here: "1" while this mod is running
        public const string AttackedKey = "FrontsAndRivals.CrewAttacked"; // set here: Game.GameTime (int) of the last attack on a peaceful crew

        /// <summary>You're on a job, or just finished one.</summary>
        public static bool Active { get { return !string.IsNullOrEmpty(AppDomain.CurrentDomain.GetData(Key) as string); } }

        /// <summary>Tells job mods this version keeps the peace.</summary>
        public static void Offer() { AppDomain.CurrentDomain.SetData(SupportKey, "1"); }

        public static void Withdraw() { AppDomain.CurrentDomain.SetData(SupportKey, null); }

        /// <summary>You attacked a crew that was leaving you alone.</summary>
        public static void CrewAttacked(int gameTime) { AppDomain.CurrentDomain.SetData(AttackedKey, gameTime); }
    }
}
