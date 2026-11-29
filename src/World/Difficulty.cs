// Fronts & Rivals: one difficulty setting (Office > Settings), Relaxed to Brutal. Pure: no game calls, unit-tested.
// Saved as a step from Normal (-2..+2), so saves from before the setting read as Normal.
using FrontsAndRivals.Core;

namespace FrontsAndRivals.Rules
{
    public static class Difficulty
    {
        /// <summary>The setting's ids, in step order (-2..+2): what the INI takes. Shown to the player through Label / Labels.</summary>
        public static readonly string[] Names = { "Relaxed", "Easy", "Normal", "Hard", "Brutal" };

        public static int Clamp(int step) { return step < -2 ? -2 : step > 2 ? 2 : step; }

        /// <summary>A step's name as the player sees it (same as Label).</summary>
        public static string Name(int step) { return Label(step); }

        /// <summary>A step's name in the player's language.</summary>
        public static string Label(int step) { return Lang.T("world.difficulty." + Names[Clamp(step) + 2].ToLowerInvariant()); }

        /// <summary>All five names in the player's language, Relaxed to Brutal (looked up when asked, so a language
        /// switch shows at once).</summary>
        public static string[] Labels()
        {
            var l = new string[Names.Length];
            for (int i = 0; i < Names.Length; i++) l[i] = Lang.T("world.difficulty." + Names[i].ToLowerInvariant());
            return l;
        }

        /// <summary>How hard the crews push: attack strength and the defense of their own fronts.</summary>
        public static double Strength(int step)
        {
            switch (Clamp(step))
            {
                case -2: return 0.7;
                case -1: return 0.85;
                case 1: return 1.2;
                case 2: return 1.45;
                default: return 1.0;
            }
        }

        /// <summary>The wait between attacks: longer when it's easier, shorter when it's harder.</summary>
        public static double Cooldown(int step)
        {
            switch (Clamp(step))
            {
                case -2: return 1.5;
                case -1: return 1.2;
                case 1: return 0.85;
                case 2: return 0.7;
                default: return 1.0;
            }
        }
    }
}
