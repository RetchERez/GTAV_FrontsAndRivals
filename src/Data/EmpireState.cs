// Fronts & Rivals: everything the save file holds. Pure data, no game calls.
// DataContract deserialization skips field initializers, so Migrations.Normalize fills any nulls.
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace FrontsAndRivals.Data
{
    [DataContract]
    public sealed class EmpireState
    {
        public const int CurrentSchema = 3; // 2: seven-step weapon ladder; 3: five steps (balance pass)

        [DataMember(Name = "schemaVersion", Order = 0)] public int SchemaVersion = CurrentSchema;
        [DataMember(Name = "createdUtc", Order = 1)] public string CreatedUtc;
        [DataMember(Name = "saveCount", Order = 2)] public int SaveCount;
        /// <summary>The save's random generator state (Core.Rng). One seeded generator per save.</summary>
        [DataMember(Name = "rngState", Order = 3)] public ulong RngState;
        /// <summary>Free-roam milliseconds played with the mod active.</summary>
        [DataMember(Name = "activeMs", Order = 4)] public long ActiveMs;
        [DataMember(Name = "ownedFronts", Order = 5)] public List<string> OwnedFronts = new List<string>(); // unused since M2; kept so old saves load
        [DataMember(Name = "grudge", Order = 6)] public Dictionary<string, int> Grudge = new Dictionary<string, int>();
        [DataMember(Name = "fronts", Order = 7)] public List<FrontState> Fronts = new List<FrontState>();
        [DataMember(Name = "guards", Order = 8)] public List<GuardState> Guards = new List<GuardState>();
        [DataMember(Name = "nextGuardId", Order = 9)] public int NextGuardId = 1;
        /// <summary>In-game days counted since the empire started.</summary>
        [DataMember(Name = "day", Order = 10)] public int Day;
        /// <summary>Game calendar date (yyyy-MM-dd) when midnights were last processed.</summary>
        [DataMember(Name = "lastGameDate", Order = 11)] public string LastGameDate;
        /// <summary>Today's recruits from the Broker (not on the roster until hired).</summary>
        [DataMember(Name = "offers", Order = 12)] public List<GuardState> Offers = new List<GuardState>();
        [DataMember(Name = "offersDay", Order = 13)] public int OffersDay = -1;
        /// <summary>Settings screen: attack frequency override (null = use the INI) and map blips.</summary>
        [DataMember(Name = "frequency", Order = 14)] public string Frequency;
        [DataMember(Name = "hideBlips", Order = 15)] public bool HideBlips;
        [DataMember(Name = "lastIncome", Order = 16)] public int LastNet;
        // ---- v1.0: crews and attacks ----
        [DataMember(Name = "crews", Order = 17)] public List<CrewState> Crews = new List<CrewState>();
        [DataMember(Name = "attack", Order = 18)] public AttackState Attack;
        [DataMember(Name = "lastAttackMs", Order = 19)] public long LastAttackMs;
        [DataMember(Name = "lastLossMs", Order = 20)] public long LastLossMs = -10000000;
        [DataMember(Name = "frontAttackedMs", Order = 21)] public Dictionary<string, long> FrontAttackedMs = new Dictionary<string, long>();
        [DataMember(Name = "nextMemberId", Order = 22)] public int NextMemberId = 1;
        [DataMember(Name = "introSent", Order = 23)] public bool IntroSent;
        [DataMember(Name = "memorial", Order = 24)] public List<string> Memorial = new List<string>();
        // Office Settings overrides (null/false = use the INI)
        [DataMember(Name = "turfFrequency", Order = 25)] public string TurfFrequency;
        [DataMember(Name = "notifyLevel", Order = 26)] public string NotifyLevel;
        [DataMember(Name = "liveDefenseOff", Order = 27)] public bool LiveDefenseOff;
        [DataMember(Name = "soundOff", Order = 28)] public bool SoundOff;
        [DataMember(Name = "guardsRecover", Order = 29)] public bool GuardsRecover; // Office: deaths become injuries
        [DataMember(Name = "routeOff", Order = 30)] public bool RouteOff;           // Office: no GPS route to attacks
        [DataMember(Name = "ruledAll", Order = 31)] public bool RuledAll;           // held every front at least once
        [DataMember(Name = "fearUntilDay", Order = 32)] public int FearUntilDay = -1; // you killed one of your own: recruits want danger money
        [DataMember(Name = "tipsSeen", Order = 33)] public int TipsSeen;
        [DataMember(Name = "raid", Order = 34)] public RaidState Raid;              // your guards out on a raid, or null
        [DataMember(Name = "difficulty", Order = 35)] public int Difficulty;        // Office: steps from Normal, -2 Relaxed .. +2 Brutal
        [DataMember(Name = "cityResets", Order = 36)] public int CityResets;        // times you've reset the city and gone again
        [DataMember(Name = "lastRaidDay", Order = 37)] public int LastRaidDay = -1;  // one raid a day
        [DataMember(Name = "lastHeldDay", Order = 38)] public int LastHeldDay;
        /// <summary>Street heat 0-100 (Rules.Heat): taking fronts raises it, every midnight cools it.</summary>
        [DataMember(Name = "heat", Order = 39)] public int Heat;
        /// <summary>Your crew's colour (Data.CrewColors key): your guards wear it, your fronts show it on the map.</summary>
        [DataMember(Name = "crewColor", Order = 40)] public string CrewColor;
        /// <summary>Your crew's first ticked style (CrewColors.Styles); the full set is CrewStyles.</summary>
        [DataMember(Name = "crewStyle", Order = 41)] public string CrewStyle;
        /// <summary>The Office's Messages page, newest first, kept with the save so it survives a reload.</summary>
        [DataMember(Name = "messages", Order = 42)] public List<MessageEntry> Messages;
        /// <summary>The Fronts & Rivals version that last saved this empire (a copy is kept before a different version uses it).</summary>
        [DataMember(Name = "modVersion", Order = 43)] public string ModVersion;
        [DataMember(Name = "turfMap", Order = 45)] public string TurfMap;           // Office: "map" (default), "radar" (map and radar) or "off"
        /// <summary>Counts for the Office's History page. Null in saves from before 3.4 (read as zeros).</summary>
        [DataMember(Name = "history", Order = 46)] public HistoryState History;
        /// <summary>The last day you called in the crew (one call a day).</summary>
        [DataMember(Name = "lastCrewCallDay", Order = 47)] public int LastCrewCallDay = -1;
        /// <summary>The last day a boss called in his crew at a takeover (once a day at most).</summary>
        [DataMember(Name = "lastReinforceDay", Order = 48)] public int LastReinforceDay = -1;
        /// <summary>3.5: false = Matching crew uniform (default, matches older saves); true = Varied looks from the style.</summary>
        [DataMember(Name = "crewVaried", Order = 49)] public bool CrewVaried;
        /// <summary>3.5: ticked crew styles (CrewColors.Styles). Null/empty in older saves falls back to CrewStyle.</summary>
        [DataMember(Name = "crewStyles", Order = 50)] public List<string> CrewStyles;
        /// <summary>3.5: Veterans wear Tactical, Lieutenants wear Club with leader extras.</summary>
        [DataMember(Name = "dressByRank", Order = 51)] public bool DressByRank;
        /// <summary>3.5: club guards wear Club; auto shop, depot and factory guards wear Tactical.</summary>
        [DataMember(Name = "dressForFront", Order = 52)] public bool DressForFront;
        /// <summary>3.5: a rival attacker who surrendered after a rout, queued for the next 06:00 Hire refresh (max one).</summary>
        [DataMember(Name = "turncoat", Order = 53)] public GuardState Turncoat;
        /// <summary>3.5: Office switch to turn off front perks (false = follow INI FrontPerks).</summary>
        [DataMember(Name = "frontPerksOff", Order = 54)] public bool FrontPerksOff;
        /// <summary>4.0: rival crew id to the colour you picked for them (Data.CrewColors key). Missing = their usual one.</summary>
        [DataMember(Name = "rivalColors", Order = 55)] public Dictionary<string, string> RivalColors;

        /// <summary>The JSON reader skips field initialisers: saves from before 3.4 would read these as day 0 ("already
        /// used today"). Set the defaults first; values in the save overwrite them.</summary>
        [OnDeserializing]
        private void Defaults34(StreamingContext c) { LastCrewCallDay = -1; LastReinforceDay = -1; }
        [DataMember(Name = "streetDay", Order = 44)] public int StreetDay = -1;      // the day each crew's StreetGrudgeToday counts for      // last midnight you held a front (Broker rescue)              // first-time tips already shown (UI.Tip flags)
    }

    [DataContract]
    public sealed class FrontState
    {
        [DataMember(Name = "id", Order = 0)] public string Id;
        /// <summary>Owners.Player, Owners.ForSale or a crew code.</summary>
        [DataMember(Name = "owner", Order = 1)] public string Owner;
        /// <summary>Crew this front was taken from (they want it back: x1.5 target score).</summary>
        [DataMember(Name = "takenFrom", Order = 2)] public string TakenFrom;
        // Upgrades (permanent while held; a lost front keeps them at half strength, see Attacks).
        [DataMember(Name = "cameras", Order = 3)] public bool Cameras;
        [DataMember(Name = "doors", Order = 4)] public bool Doors;
        [DataMember(Name = "floodlights", Order = 5)] public bool Floodlights;
        [DataMember(Name = "armory", Order = 6)] public bool Armory;
        /// <summary>Protected mode: a failed defense damages the front, no income at the next midnight.</summary>
        [DataMember(Name = "damaged", Order = 7)] public bool Damaged;
        /// <summary>After you repel this crew, their nearest front is weakened (-25% defense) until this day.</summary>
        [DataMember(Name = "weakUntilDay", Order = 8)] public int WeakUntilDay = -1;
        /// <summary>A crew that just took this front from you holds it until this day (the next midnight).</summary>
        [DataMember(Name = "dugInUntilDay", Order = 9)] public int DugInUntilDay;
        /// <summary>The day you last took or bought it: income grows the longer you keep it (Economy.EstablishedFactor).</summary>
        [DataMember(Name = "heldSinceDay", Order = 10)] public int HeldSinceDay;
        /// <summary>The last attack on this front while it was yours: the day, the crew, and whether it held (-1 = never).</summary>
        [DataMember(Name = "lastAttackDay", Order = 11)] public int LastAttackDay = -1;
        [DataMember(Name = "lastAttackCrew", Order = 12)] public string LastAttackCrew;
        [DataMember(Name = "lastAttackHeld", Order = 13)] public bool LastAttackHeld;
    }

    public static class GuardStatus
    {
        public const string Active = "active";
        public const string Injured = "injured";
        public const string Dead = "dead";
    }

    /// <summary>The Office's History page: what your empire has done, counted quietly (never announced).</summary>
    [DataContract]
    public sealed class HistoryState
    {
        [DataMember(Name = "taken", Order = 0)] public int Taken;       // fronts taken, by you or a raid
        [DataMember(Name = "lost", Order = 1)] public int Lost;         // fronts lost to an attack
        [DataMember(Name = "defended", Order = 2)] public int Defended; // attacks your guards held off
        [DataMember(Name = "bosses", Order = 3)] public int Bosses;     // crew bosses and lieutenants you took out
    }

    [DataContract]
    public sealed class MessageEntry
    {
        [DataMember(Name = "from", Order = 0)] public string Sender;
        [DataMember(Name = "subject", Order = 1)] public string Subject;
        [DataMember(Name = "text", Order = 2)] public string Message;
        [DataMember(Name = "when", Order = 3)] public string When;
        [DataMember(Name = "day", Order = 4)] public int Day;
    }

    [DataContract]
    public sealed class GuardState
    {
        public const int Reserve = -1;

        [DataMember(Name = "id", Order = 0)] public int Id;
        [DataMember(Name = "first", Order = 1)] public string First;
        [DataMember(Name = "nick", Order = 2)] public string Nick;
        [DataMember(Name = "last", Order = 3)] public string Last;
        [DataMember(Name = "model", Order = 4)] public string Model;
        /// <summary>Rules.Rank, Rules.Weapon and Rules.Trait as ints.</summary>
        [DataMember(Name = "rank", Order = 5)] public int Rank;
        [DataMember(Name = "weapon", Order = 6)] public int Weapon;
        [DataMember(Name = "trait", Order = 7)] public int Trait;
        [DataMember(Name = "xp", Order = 8)] public int Xp;
        [DataMember(Name = "kills", Order = 9)] public int Kills;
        [DataMember(Name = "defenses", Order = 10)] public int Defenses;
        [DataMember(Name = "status", Order = 11)] public string Status = GuardStatus.Active;
        /// <summary>Front the guard is posted at, or null for the HQ reserve.</summary>
        [DataMember(Name = "front", Order = 12)] public string Front;
        [DataMember(Name = "post", Order = 13)] public int Post = Reserve;
        /// <summary>Free-roam time (EmpireState.ActiveMs) when an injured guard is back on duty.</summary>
        [DataMember(Name = "recoverAtMs", Order = 14)] public long RecoverAtMs;
        /// <summary>Memorial line, e.g. where they fell.</summary>
        [DataMember(Name = "fellAt", Order = 15)] public string FellAt;
        /// <summary>Skills, 0-100, like the player's (Rules.Stats). They grow as the guard works for you.</summary>
        [DataMember(Name = "shooting", Order = 16)] public int Shooting;
        [DataMember(Name = "strength", Order = 17)] public int Strength;
        [DataMember(Name = "stamina", Order = 18)] public int Stamina;
        [DataMember(Name = "stealth", Order = 19)] public int Stealth;
        /// <summary>Following you as a bodyguard. They keep their post and go back to it when sent back.</summary>
        [DataMember(Name = "escort", Order = 20)] public bool Escort;
        /// <summary>Wears body armour: lasts longer in a live fight, hurt and killed less when it's decided without you.</summary>
        [DataMember(Name = "vest", Order = 21)] public bool Vest;
        /// <summary>Who this bodyguard is with: "michael", "franklin" or "trevor"; null when not a bodyguard (or from
        /// before 3.3, until someone plays with them).</summary>
        [DataMember(Name = "escortWith", Order = 22)] public string EscortWith;
        /// <summary>3.5: rival crew id ("CK", "IR", "VS") if this guard was a turncoat who switched sides; null otherwise.</summary>
        [DataMember(Name = "fromCrew", Order = 23)] public string FromCrew;
        /// <summary>The empire day they died, so the Office can list the latest ones (0 from before 4.0).</summary>
        [DataMember(Name = "fellDay", Order = 24)] public int FellDay;

        /// <summary>Mateo "Smoke" Alvarez</summary>
        public string FullName { get { return string.IsNullOrEmpty(Nick) ? First + " " + Last : First + " \"" + Nick + "\" " + Last; } }
        /// <summary>How the Office and texts name a guard: Andre "Smoke", or Andre Brooks when there's no street name.</summary>
        public string ShortName { get { return string.IsNullOrEmpty(Nick) ? First + " " + Last : First + " \"" + Nick + "\""; } }
        public bool IsPosted { get { return Front != null && Post >= 0; } }
    }
}
