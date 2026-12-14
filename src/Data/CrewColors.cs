// Fronts & Rivals: crew colours. One table ties a colour name to its map blip (GTA.BlipColor numbers), its text
// colour code in menus, and the paint for crew vehicles. The rival crews have fixed colours (Dead Kings forest green,
// Hellfire MC orange, Vinewood Elite royal blue); your own crew wears whichever you pick in Office > Settings.
// Pure: no game calls, unit-tested.
using System;
using System.Collections.Generic;
using FrontsAndRivals.Core;

namespace FrontsAndRivals.Data
{
    public sealed class CrewColor
    {
        /// <summary>Shown in Settings: looked up from the key when used, so it follows the chosen language.</summary>
        public string Name { get { return Lang.T("data.colors." + Key); } }
        public string Key;       // saved, and used to pick clothing textures
        public int Blip;         // GTA.BlipColor value (SHVDN enum order)
        public string Text;      // GTA text colour code for menus
        public int R, G, B;      // vehicle paint
    }

    /// <summary>Colour inside messages, help boxes and subtitles. Kept to what matters: a person, crew or front wears the
    /// colour of the gang it belongs to (yours is the one you picked), places are bold, and money is green. The big banners too. Not for blips or menu titles.</summary>
    public static class Paint
    {
        /// <summary>Who owns a front right now, and the colour you picked (Main supplies both).</summary>
        public static Func<string, string> OwnerOf;
        public static Func<string> PlayerColor;

        private static string Code(string owner)
        {
            if (string.IsNullOrEmpty(owner) || owner == Owners.ForSale) return "~s~";
            string key = owner == Owners.Player ? (PlayerColor != null ? PlayerColor() : null) ?? CrewColors.DefaultPlayer : CrewColors.ForCrew(owner);
            CrewColor c = CrewColors.Get(key);
            return c != null ? c.Text : "~s~";
        }

        private static string Wrap(string code, string text) { return string.IsNullOrEmpty(text) || code == "~s~" ? text : code + text + "~s~"; }

        /// <summary>A name in the colour of the gang it belongs to.</summary>
        public static string Of(string owner, string name) { return Wrap(Code(owner), name); }

        /// <summary>A place's name: bold.</summary>
        public static string Place(string name) { return string.IsNullOrEmpty(name) ? name : "~h~" + name + "~h~"; }

        /// <summary>A front's name: bold, in its owner's colour. One that's for sale is only bold.</summary>
        public static string Front(FrontDef f) { return Of(OwnerOf != null ? OwnerOf(f.Id) : null, Place(f.ShortName)); }
        public static string FrontFull(FrontDef f) { return Of(OwnerOf != null ? OwnerOf(f.Id) : null, Place(f.Name)); }

        /// <summary>Every front, so Within can find their names (Main supplies it).</summary>
        public static Func<IEnumerable<FrontDef>> Fronts;

        /// <summary>A sentence saved as plain text (a rival's last move, where a guard fell), with the fronts in it painted
        /// as they'd be in a message. A name two fronts share is only bold.</summary>
        public static string Within(string text)
        {
            if (string.IsNullOrEmpty(text) || Fronts == null || text.IndexOf('~') >= 0) return text;
            var names = new Dictionary<string, string>();
            foreach (FrontDef f in Fronts())
                foreach (string name in f.Name == f.ShortName ? new[] { f.Name } : new[] { f.Name, f.ShortName })
                    names[name] = names.ContainsKey(name) ? Place(name) : Of(OwnerOf != null ? OwnerOf(f.Id) : null, Place(name));
            if (names.Count == 0) return text;
            var longest = new List<string>(names.Keys);
            longest.Sort((a, b) => b.Length.CompareTo(a.Length));
            string any = string.Join("|", longest.ConvertAll(System.Text.RegularExpressions.Regex.Escape).ToArray());
            return System.Text.RegularExpressions.Regex.Replace(text, any, m => names[m.Value]);
        }

        /// <summary>Every owned front's door and its owner's text colour, "x,y,code;x,y,code", for other mods (see Working).</summary>
        public static string Places(IEnumerable<FrontDef> fronts)
        {
            var list = new List<string>();
            foreach (FrontDef f in fronts)
            {
                string owner = OwnerOf != null ? OwnerOf(f.Id) : null;
                if (f.Door == null || !f.Door.IsSet || string.IsNullOrEmpty(owner) || owner == Owners.ForSale) continue;
                list.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00},{1:0.00},{2}", f.Door.X, f.Door.Y, Code(owner)));
            }
            return string.Join(";", list.ToArray());
        }

        /// <summary>One of your own people: bold, in your colour, like your fronts. Bold alone is how White and Black show.</summary>
        public static string Guard(string name) { return Of(Owners.Player, Place(name)); }

        public static string Cash(string money) { return Wrap(money != null && money.StartsWith("-") ? "~r~" : "~g~", money); }

        /// <summary>The same text without its colours, still bold where it was: for a highlighted row.</summary>
        public static string Uncoloured(string text)
        {
            return text == null ? null : System.Text.RegularExpressions.Regex.Replace(text, "~(?!h~)[A-Za-z0-9_]+~", "");
        }

        /// <summary>The same text without ~r~-style colour codes, for menu titles.</summary>
        public static string Plain(string text)
        {
            return text == null ? null : System.Text.RegularExpressions.Regex.Replace(text, "~[a-z]~", "");
        }
    }

    public static class CrewColors
    {
        // Blip numbers from SHVDN's BlipColor enum: Red 1, Green 2, Blue 3, White 0, Purple 50, Orange 51,
        // BlueLight 53, Grey 55, GreyDark 40, Pink 61, Yellow 66, and 14 is the closest teal (NetPlayer9 is a
        // player colour, so teal uses BlueLight with its own paint).
        public static readonly CrewColor[] All =
        {
            new CrewColor { Key = "white", Blip = 0, Text = "~s~", R = 235, G = 235, B = 235 },
            new CrewColor { Key = "red", Blip = 1, Text = "~r~", R = 200, G = 20, B = 25 },
            new CrewColor { Key = "orange", Blip = 51, Text = "~o~", R = 235, G = 110, B = 20 },
            new CrewColor { Key = "yellow", Blip = 66, Text = "~y~", R = 240, G = 200, B = 30 },
            new CrewColor { Key = "green", Blip = 2, Text = "~g~", R = 20, G = 150, B = 60 },
            new CrewColor { Key = "forest", Blip = 52, Text = "~g~", R = 34, G = 109, B = 52 }, // GreenDark; paint 15% lighter than the first 30,95,45
            new CrewColor { Key = "teal", Blip = 53, Text = "~b~", R = 0, G = 140, B = 140 },
            new CrewColor { Key = "lightblue", Blip = 53, Text = "~b~", R = 90, G = 170, B = 235 },
            new CrewColor { Key = "blue", Blip = 54, Text = "~b~", R = 30, G = 70, B = 200 }, // BlueDark: the blue of the Vinewood Elite's trousers (Blue 3 is a pale sky blue)
            new CrewColor { Key = "purple", Blip = 50, Text = "~p~", R = 120, G = 81, B = 169 },
            new CrewColor { Key = "pink", Blip = 61, Text = "~q~", R = 230, G = 80, B = 160 },
            new CrewColor { Key = "burgundy", Blip = 76, Text = "~r~", R = 110, G = 20, B = 35 },
            new CrewColor { Key = "gold", Blip = 56, Text = "~y~", R = 205, G = 150, B = 30 },
            new CrewColor { Key = "cyan", Blip = 57, Text = "~b~", R = 0, G = 190, B = 220 },
            new CrewColor { Key = "lime", Blip = 69, Text = "~g~", R = 140, G = 210, B = 30 },
            new CrewColor { Key = "lavender", Blip = 50, Text = "~p~", R = 175, G = 140, B = 220 },
            new CrewColor { Key = "brightblue", Blip = 3, Text = "~b~", R = 20, G = 110, B = 240 },
            new CrewColor { Key = "black", Blip = 40, Text = "~s~", R = 15, G = 15, B = 15 },
            new CrewColor { Key = "grey", Blip = 55, Text = "~c~", R = 120, G = 120, B = 120 },
        };

        public const string DefaultPlayer = "forest"; // dark green (white up to 3.4)

        /// <summary>Your crew's look, picked in Settings: every guard wears it in your colour.</summary>
        public static readonly string[] Styles = { "Street", "Smart", "Biker", "Club", "Tactical" };

        /// <summary>The old "Mixed" style (up to 3.4) was a bit of these three; a save that has it reads as them ticked.</summary>
        public const string OldMixed = "Mixed";
        private static readonly string[] MixedWas = { "Street", "Smart", "Biker" };
        public const string DefaultStyle = "Street";
        /// <summary>A look's name as the player sees it (Styles holds the saved ids).</summary>
        public static string StyleLabel(string style) { return Lang.T("data.styles." + (Array.IndexOf(Styles, style) >= 0 ? style : DefaultStyle).ToLowerInvariant()); }

        public static string StyleKey(string style) { return "player_" + (Array.IndexOf(Styles, style) >= 0 ? style : DefaultStyle).ToLowerInvariant(); }

        private static bool Ticked(IList<string> saved, string style)
        {
            if (saved == null) return false;
            foreach (string want in saved)
            {
                if (string.Equals(style, want, StringComparison.OrdinalIgnoreCase)) return true;
                if (string.Equals(want, OldMixed, StringComparison.OrdinalIgnoreCase) && Array.IndexOf(MixedWas, style) >= 0) return true;
            }
            return false;
        }

        /// <summary>The styles your crew is wearing now: all the ticked ones on Varied; on Matching only the first, so
        /// everyone really does match.</summary>
        public static List<string> StylesInUse(IList<string> saved, string legacy, bool varied)
        {
            List<string> all = EffectiveStyles(saved, legacy);
            if (!varied && all.Count > 1) all.RemoveRange(1, all.Count - 1);
            return all;
        }

        /// <summary>The active set of ticked styles (always at least one, in Styles order). Falls back to the legacy
        /// single CrewStyle on saves from before 3.5.</summary>
        public static List<string> EffectiveStyles(IList<string> saved, string legacy)
        {
            var outList = new List<string>();
            foreach (string s in Styles) if (Ticked(saved, s)) outList.Add(s);
            if (outList.Count == 0 && string.Equals(legacy, OldMixed, StringComparison.OrdinalIgnoreCase)) outList.AddRange(MixedWas);
            if (outList.Count == 0)
            {
                string one = DefaultStyle;
                if (!string.IsNullOrEmpty(legacy))
                    foreach (string s in Styles)
                        if (string.Equals(s, legacy, StringComparison.OrdinalIgnoreCase)) { one = s; break; }
                outList.Add(one);
            }
            return outList;
        }

        /// <summary>Ticks or unticks one style. Returns the updated list (always at least one style left ticked).</summary>
        public static List<string> ToggleStyle(IList<string> current, string legacy, string style, bool on, out bool changed)
        {
            List<string> list = EffectiveStyles(current, legacy);
            string canonical = null;
            foreach (string s in Styles) if (string.Equals(s, style, StringComparison.OrdinalIgnoreCase)) { canonical = s; break; }
            if (canonical == null) { changed = false; return list; }
            bool has = list.Contains(canonical);
            if (on)
            {
                if (has) { changed = false; return list; }
                list.Add(canonical);
                list = EffectiveStyles(list, legacy); // keep canonical Styles order
                changed = true;
                return list;
            }
            if (!has || list.Count <= 1) { changed = false; return list; } // never leave zero styles ticked
            list.Remove(canonical);
            changed = true;
            return list;
        }

        /// <summary>Picks one style from the ticked set deterministically from a seed.</summary>
        public static string PickStyleForSeed(int seed, IList<string> styles, string legacy)
        {
            List<string> pool = EffectiveStyles(styles, legacy);
            if (pool.Count == 1) return pool[0];
            return pool[(int)(OutfitRules.Scatter(unchecked(seed * 31 + 17)) % (uint)pool.Count)];
        }

        /// <summary>Front style override when Dress for the Front is on, or null for no override.
        /// Fronts have no type field; the business kind comes from the id prefix.</summary>
        public static string FrontOverrideStyle(string frontId)
        {
            if (string.IsNullOrEmpty(frontId)) return null;
            int cut = frontId.IndexOf('_');
            string kind = cut > 0 ? frontId.Substring(0, cut) : frontId;
            if (kind == "club") return "Club";
            if (kind == "autoshop" || kind == "depot" || kind == "factory") return "Tactical";
            return null;
        }

        /// <summary>The style (and whether leader extras apply) for one guard.
        /// Order: Dress by Rank first (Veteran -> Tactical, Lieutenant -> Club + leader extras), then Dress for the Front
        /// (clubs -> Club, auto shop / depots / factories -> Tactical), then the ticked styles by guard id.</summary>
        public static string PickStyleForGuard(int guardId, int rank, string frontId, IList<string> styles, string legacy,
                                               bool byRank, bool forFront, out bool leadExtras)
        {
            leadExtras = false;
            if (byRank)
            {
                if (rank >= 3) { leadExtras = true; return "Club"; } // Rules.Rank.Lieutenant = 3
                if (rank == 2) return "Tactical";                     // Rules.Rank.Veteran = 2
            }
            if (forFront)
            {
                string frontStyle = FrontOverrideStyle(frontId);
                if (frontStyle != null) return frontStyle;
            }
            return PickStyleForSeed(guardId, styles, legacy);
        }

        /// <summary>Stable key describing the player's outfit settings (for live re-dress checks in Streamer and Escorts).</summary>
        public static string LookSignature(string colour, IList<string> styles, string legacy, bool varied, bool byRank, bool forFront)
        {
            List<string> eff = StylesInUse(styles, legacy, varied); // a ticked style nobody wears changes nothing
            return (colour ?? DefaultPlayer) + "/" + string.Join(",", eff.ToArray())
                   + "/" + (varied ? "V" : "M") + (byRank ? "R" : "") + (forFront ? "F" : "");
        }

        /// <summary>Per-guard look key: changes when global crew look settings change, or when this guard's
        /// rank or front changes (so Dress by Rank and Dress for the Front re-dress live without respawning).</summary>
        public static string GuardLookSignature(string baseSignature, int rank, string frontId)
        {
            return (baseSignature ?? "") + "|" + rank + "|" + (frontId ?? "");
        }

        /// <summary>The colour picked for a rival crew in the Office, or null for their usual one (Main supplies it).</summary>
        public static Func<string, string> RivalPick;

        /// <summary>A rival crew's colour now: their clothes, cars, fronts, map dots and names all come from here.</summary>
        public static string ForCrew(string crewId)
        {
            string pick = RivalPick != null ? RivalPick(crewId) : null;
            return pick != null ? Get(pick).Key : UsualFor(crewId);
        }

        /// <summary>What a rival crew wears until you pick something else.</summary>
        public static string UsualFor(string crewId)
        {
            switch (crewId)
            {
                case "CK": return "red";     // Dead Kings: not green, that's Franklin's Families (forest green up to 3.4)
                case "IR": return "orange";  // Hellfire MC
                case "VS": return "blue";    // Vinewood Elite, royal blue
                default: return DefaultPlayer;
            }
        }

        public static CrewColor Get(string key)
        {
            foreach (CrewColor c in All) if (string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase)) return c;
            return key == DefaultPlayer ? All[0] : Get(DefaultPlayer);
        }

        public static int IndexOf(string key)
        {
            for (int i = 0; i < All.Length; i++) if (string.Equals(All[i].Key, key, StringComparison.OrdinalIgnoreCase)) return i;
            return key == DefaultPlayer ? 0 : IndexOf(DefaultPlayer);
        }

        public static List<string> Names()
        {
            var l = new List<string>();
            foreach (CrewColor c in All) l.Add(c.Name);
            return l;
        }

        /// <summary>Two colours you couldn't tell apart on the map: the same one, or two that share a map colour.</summary>
        public static bool Clash(string a, string b) { return Get(a).Blip == Get(b).Blip; }

        /// <summary>The colours the Office offers a crew (or you, Owners.Player): the ones their clothes come in, without
        /// any that another crew has. The one worn now is always there.</summary>
        public static List<CrewColor> Choices(string owner, string playerColour, ICollection<string> wearable)
        {
            string now = owner == Owners.Player ? Get(playerColour).Key : ForCrew(owner);
            var l = new List<CrewColor>();
            foreach (CrewColor c in All)
            {
                bool free = wearable == null || wearable.Contains(c.Key);
                foreach (string other in new[] { Owners.Player, Owners.CrownKings, Owners.Ironside, Owners.Velvet })
                    if (other != owner && Clash(c.Key, other == Owners.Player ? playerColour : ForCrew(other))) free = false;
                if (free || c.Key == now) l.Add(c);
            }
            return l;
        }
    }
}
