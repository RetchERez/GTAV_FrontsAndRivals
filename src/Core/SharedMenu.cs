// Fronts & Rivals: one mod menu at a time. Script Hook V .NET runs every mod in one script domain, so a named value there
// can say whose menu opened last. Any mod that follows the same rule takes turns with the Office; without one, nothing changes.
using System;

namespace FrontsAndRivals.Core
{
    public static class SharedMenu
    {
        public const string Key = "GTAV.OpenMenu", Me = "FrontsAndRivals";

        private static string Last
        {
            get { return AppDomain.CurrentDomain.GetData(Key) as string; }
            set { AppDomain.CurrentDomain.SetData(Key, value); }
        }

        /// <summary>The Office just opened.</summary>
        public static void Opened() { Last = Me; }

        /// <summary>The Office just closed. If another menu took over in the meantime, its name stays.</summary>
        public static void Closed() { if (Last == Me) Last = null; }

        /// <summary>Another mod's menu opened after the Office did, so the Office makes room.</summary>
        public static bool TakenOver { get { string last = Last; return last != null && last != Me; } }
    }
}
