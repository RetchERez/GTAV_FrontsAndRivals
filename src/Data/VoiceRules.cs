// Fronts & Rivals: ambient GTA V voice banks for freemode guards and rival crew members.
// Every voice string and speech name here is verified against DurtyFree/gta-v-data-dumps (speeches.json).
// Gang-neutral Los Santos ambient voices only: never story characters, and never story-gang voices
// (Families, Ballas, Lost, Vagos) that shout other gangs' names. Pure: no game calls, unit-tested.
using System;

namespace FrontsAndRivals.Data
{
    public enum Bark { Greet, Ack, Warn, LastWarn, Fight, Rally, Curse, Thanks }

    public static class VoiceRules
    {
        public const int GlobalGapMs = 3500;       // never talk over another triggered bark
        public const int PedCooldownMs = 12000;    // same person doesn't repeat back to back
        public const int GreetCooldownMs = 45000;  // posted guards greet once per visit, not every second
        public const float GreetRange = 7.5f;      // close enough on foot for a natural nod/hello

        // Every single voice below carries 100% of: GENERIC_HI, GENERIC_YES, PROVOKE_GENERIC,
        // GENERIC_INSULT_HIGH, FIGHT, CHALLENGE_ACCEPTED_GENERIC, GENERIC_CURSE_HIGH, GENERIC_THANKS.
        private static readonly string[] StreetMale =
        {
            "A_M_Y_SOUCENT_01_BLACK_FULL_01", "A_M_Y_SOUCENT_02_BLACK_FULL_01",
            "A_M_Y_SOUCENT_03_BLACK_FULL_01", "A_M_Y_SOUCENT_04_BLACK_FULL_01",
            "A_M_Y_STBLA_01_BLACK_FULL_01", "A_M_Y_STBLA_02_BLACK_FULL_01",
            "A_M_Y_STLAT_01_LATINO_FULL_01", "A_M_Y_EASTSA_01_LATINO_FULL_01",
            "A_M_Y_EASTSA_02_LATINO_FULL_01", "A_M_Y_STWHI_01_WHITE_FULL_01",
            "A_M_Y_STWHI_02_WHITE_FULL_01", "A_M_Y_GENSTREET_01_WHITE_FULL_01",
            "A_M_Y_GENSTREET_02_BLACK_FULL_01", "A_M_Y_GENSTREET_02_LATINO_FULL_01",
            "A_M_Y_DOWNTOWN_01_BLACK_FULL_01", "A_M_Y_MEXTHUG_01_LATINO_FULL_01"
        };

        private static readonly string[] StreetFemale =
        {
            "A_F_Y_SOUCENT_01_BLACK_FULL_01", "A_F_Y_SOUCENT_02_BLACK_FULL_01",
            "A_F_Y_SOUCENT_03_LATINO_FULL_01", "A_F_Y_EASTSA_01_LATINO_FULL_01",
            "A_F_Y_EASTSA_02_WHITE_FULL_01", "A_F_Y_EASTSA_03_LATINO_FULL_01",
            "A_F_M_DOWNTOWN_01_BLACK_FULL_01", "A_F_M_SOUCENT_01_BLACK_FULL_01",
            "A_F_M_EASTSA_01_LATINO_FULL_01", "A_F_Y_SKATER_01_WHITE_FULL_01"
        };

        private static readonly string[] BikerMale =
        {
            "A_M_M_SALTON_01_WHITE_FULL_01", "A_M_M_SALTON_02_WHITE_FULL_01",
            "A_M_O_SALTON_01_WHITE_FULL_01", "A_M_Y_STWHI_01_WHITE_FULL_01",
            "A_M_Y_STWHI_02_WHITE_FULL_01", "A_M_Y_MEXTHUG_01_LATINO_FULL_01",
            "S_M_M_BOUNCER_01_BLACK_FULL_01", "S_M_M_BOUNCER_01_LATINO_FULL_01"
        };

        private static readonly string[] BikerFemale =
        {
            "A_F_M_SALTON_01_WHITE_FULL_01", "A_F_M_SALTON_01_WHITE_FULL_02",
            "A_F_M_SALTON_01_WHITE_FULL_03", "A_F_Y_EASTSA_02_WHITE_FULL_01",
            "A_F_Y_SKATER_01_WHITE_FULL_01", "A_F_Y_HIPSTER_01_WHITE_FULL_01"
        };

        private static readonly string[] UpscaleMale =
        {
            "A_M_Y_VINEWOOD_01_BLACK_FULL_01", "A_M_Y_VINEWOOD_02_WHITE_FULL_01",
            "A_M_Y_VINEWOOD_03_LATINO_FULL_01", "A_M_Y_VINEWOOD_03_WHITE_FULL_01",
            "A_M_Y_VINEWOOD_04_WHITE_FULL_01", "A_M_Y_BUSINESS_01_BLACK_FULL_01",
            "A_M_Y_BUSINESS_01_WHITE_FULL_01", "A_M_Y_BUSINESS_01_CHINESE_FULL_01",
            "A_M_Y_BUSINESS_02_BLACK_FULL_01", "A_M_Y_BUSINESS_02_WHITE_FULL_01",
            "A_M_M_BEVHILLS_01_WHITE_FULL_01", "A_M_M_BEVHILLS_02_BLACK_FULL_01",
            "A_M_M_MALIBU_01_LATINO_FULL_01"
        };

        private static readonly string[] UpscaleFemale =
        {
            "A_F_Y_VINEWOOD_01_WHITE_FULL_01", "A_F_Y_VINEWOOD_02_WHITE_FULL_01",
            "A_F_Y_VINEWOOD_03_CHINESE_FULL_01", "A_F_Y_VINEWOOD_04_WHITE_FULL_01",
            "A_F_Y_BUSINESS_01_WHITE_FULL_01", "A_F_Y_BUSINESS_02_WHITE_FULL_01",
            "A_F_Y_BUSINESS_03_LATINO_FULL_01", "A_F_Y_BUSINESS_04_BLACK_FULL_01",
            "A_F_Y_BEVHILLS_01_WHITE_FULL_01", "A_F_M_BEVHILLS_02_BLACK_FULL_01"
        };

        private static readonly string[] TacticalMale =
        {
            "S_M_M_GENERICSECURITY_01_BLACK_MINI_01", "S_M_M_GENERICSECURITY_01_BLACK_MINI_02",
            "S_M_M_GENERICSECURITY_01_LATINO_MINI_01", "S_M_M_GENERICSECURITY_01_LATINO_MINI_02",
            "S_M_M_GENERICSECURITY_01_WHITE_MINI_01", "S_M_M_GENERICSECURITY_01_WHITE_MINI_02",
            "S_M_Y_BLACKOPS_01_BLACK_MINI_01", "S_M_Y_BLACKOPS_01_WHITE_MINI_01",
            "S_M_Y_BLACKOPS_02_LATINO_MINI_01", "S_M_Y_BLACKOPS_02_WHITE_MINI_01"
        };

        /// <summary>Deterministic ambient voice matching gender and crew/style, so the same guard always keeps their voice.</summary>
        public static string Pick(string styleKey, bool female, int seed)
        {
            string[] pool = PoolFor(styleKey, female);
            uint h = unchecked((uint)(seed * 37 + 109) * 2654435761u);
            return pool[(int)(h % (uint)pool.Length)];
        }

        public static string[] PoolFor(string styleKey, bool female)
        {
            switch ((styleKey ?? "").ToLowerInvariant())
            {
                case "ir":
                case "player_biker":
                    return female ? BikerFemale : BikerMale;
                case "vs":
                case "player_smart":
                case "player_club":
                    return female ? UpscaleFemale : UpscaleMale;
                case "player_tactical":
                    return female ? StreetFemale : TacticalMale;
                default: // CK, player_street, player_mixed
                    return female ? StreetFemale : StreetMale;
            }
        }

        /// <summary>Native GTA V ambient speech context guaranteed present in every voice bank above.</summary>
        public static string SpeechName(Bark bark)
        {
            switch (bark)
            {
                case Bark.Greet: return "GENERIC_HI";
                case Bark.Ack: return "GENERIC_YES";
                case Bark.Warn: return "PROVOKE_GENERIC";
                case Bark.LastWarn: return "GENERIC_INSULT_HIGH";
                case Bark.Fight: return "FIGHT";
                case Bark.Rally: return "CHALLENGE_ACCEPTED_GENERIC";
                case Bark.Curse: return "GENERIC_CURSE_HIGH";
                case Bark.Thanks: return "GENERIC_THANKS";
                default: return "GENERIC_HI";
            }
        }

        /// <summary>True when neither the global voice gap nor this ped's cooldown is still active (handles GameTime rollback).</summary>
        public static bool CanSpeak(int nowMs, int lastPedMs, bool hasPed, int lastGlobalMs, bool hasGlobal, int pedCooldownMs, int globalGapMs)
        {
            if (hasGlobal && nowMs >= lastGlobalMs && (nowMs - lastGlobalMs) < globalGapMs) return false;
            if (hasPed && nowMs >= lastPedMs && (nowMs - lastPedMs) < pedCooldownMs) return false;
            return true;
        }
    }
}
