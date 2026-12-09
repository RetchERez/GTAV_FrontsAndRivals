// Fronts & Rivals: your crew's rides by style. Pure table and picking rules, no game calls, unit-tested.
// Every model name and seat count is verified against DurtyFree's GTA V vehicles.json (seats include the driver).
// Call in the Crew lists hold 4+-seat vehicles only so all three called-in guards always fit.
using System;
using System.Collections.Generic;
using FrontsAndRivals.Data;

namespace FrontsAndRivals.Spawn
{
    public static class CrewRides
    {
        public const string FallbackCallCar = "granger";

        private static readonly string[] StreetHangoutCars = { "emperor", "primo", "tornado", "manana", "buffalo" };
        private static readonly string[] StreetCallCars = { "emperor", "primo", "primo2", "buffalo" }; // tornado and manana are 2-door/2-seat in GTA V
        private static readonly string[] SmartCars = { "washington", "schafter2", "tailgater", "oracle2" };
        private static readonly string[] BikerBikes = { "daemon", "hexer", "bagger", "avarus", "wolfsbane" };
        private static readonly string[] BikerCallCars = { "granger", "mesa" };
        private static readonly string[] ClubHangoutCars = { "sultan", "buffalo2", "kuruma", "banshee", "carbonizzare", "comet2", "ninef" };
        private static readonly string[] ClubCallCars = { "sultan", "buffalo2", "kuruma", "schafter3" };
        private static readonly string[] TacticalCars = { "granger", "mesa", "dubsta2", "baller5", "xls2" };

        /// <summary>Verified total seat counts (including the driver) from DurtyFree vehicles.json.</summary>
        private static readonly Dictionary<string, int> Seats = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "emperor", 4 }, { "primo", 4 }, { "primo2", 4 }, { "tornado", 2 }, { "manana", 2 }, { "buffalo", 4 },
            { "washington", 4 }, { "schafter2", 4 }, { "tailgater", 4 }, { "oracle2", 4 },
            { "daemon", 2 }, { "hexer", 2 }, { "bagger", 2 }, { "avarus", 2 }, { "wolfsbane", 2 },
            { "granger", 8 }, { "mesa", 4 },
            { "sultan", 4 }, { "buffalo2", 4 }, { "kuruma", 4 }, { "banshee", 2 }, { "carbonizzare", 2 }, { "comet2", 2 }, { "ninef", 2 }, { "schafter3", 4 },
            { "dubsta2", 4 }, { "baller5", 4 }, { "xls2", 4 },
        };

        public static int KnownSeats(string model)
        {
            int n;
            return !string.IsNullOrEmpty(model) && Seats.TryGetValue(model, out n) ? n : 0;
        }

        /// <summary>Hangout and street-cruise rides for one style.</summary>
        public static List<string> HangoutFor(string style)
        {
            switch ((style ?? CrewColors.DefaultStyle).ToLowerInvariant())
            {
                case "street": return new List<string>(StreetHangoutCars);
                case "smart": return new List<string>(SmartCars);
                case "biker": return new List<string>(BikerBikes);
                case "club": return new List<string>(ClubHangoutCars);
                case "tactical": return new List<string>(TacticalCars);
                case "mixed": return Union(StreetHangoutCars, SmartCars, BikerBikes, ClubHangoutCars, TacticalCars);
                default: return new List<string>(StreetHangoutCars);
            }
        }

        /// <summary>Call in the Crew rides for one style (every model has at least 4 seats).</summary>
        public static List<string> CallFor(string style)
        {
            switch ((style ?? CrewColors.DefaultStyle).ToLowerInvariant())
            {
                case "street": return new List<string>(StreetCallCars);
                case "smart": return new List<string>(SmartCars);
                case "biker": return new List<string>(BikerCallCars);
                case "club": return new List<string>(ClubCallCars);
                case "tactical": return new List<string>(TacticalCars);
                case "mixed": return Union(StreetCallCars, SmartCars, BikerCallCars, ClubCallCars, TacticalCars);
                default: return new List<string>(StreetCallCars);
            }
        }

        /// <summary>Combined hangout rides across all ticked styles (deduplicated).</summary>
        public static List<string> HangoutPool(IList<string> styles, string legacy)
        {
            var pool = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string s in CrewColors.EffectiveStyles(styles, legacy))
                foreach (string m in HangoutFor(s))
                    if (seen.Add(m)) pool.Add(m);
            return pool;
        }

        /// <summary>Combined Call in the Crew rides across all ticked styles (all 4+ seats, deduplicated).</summary>
        public static List<string> CallPool(IList<string> styles, string legacy)
        {
            var pool = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string s in CrewColors.EffectiveStyles(styles, legacy))
                foreach (string m in CallFor(s))
                    if (seen.Add(m)) pool.Add(m);
            return pool;
        }

        public static string PickHangout(IList<string> styles, string legacy, int pick)
        {
            List<string> pool = HangoutPool(styles, legacy);
            return pool.Count > 0 ? pool[(int)((uint)pick % (uint)pool.Count)] : FallbackCallCar;
        }

        public static string PickCallCar(IList<string> styles, string legacy, int pick)
        {
            List<string> pool = CallPool(styles, legacy);
            return pool.Count > 0 ? pool[(int)((uint)pick % (uint)pool.Count)] : FallbackCallCar;
        }

        private static List<string> Union(params string[][] lists)
        {
            var pool = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] l in lists)
                foreach (string m in l)
                    if (seen.Add(m)) pool.Add(m);
            return pool;
        }
    }
}
