// Fronts & Rivals: crew outfits. Every crew member (and every one of your guards) is a GTA Online-style character
// dressed so a major piece of clothing - a hoodie, jacket, vest, suit or trousers - is always in the crew's colour.
// The clothing numbers come from the game's own shop names (root-cause/v-clothingnames, v-besttorso), compiled into
// Content/outfits.json. This file is the data and the picking rules: pure, no game calls, unit-tested.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace FrontsAndRivals.Data
{
    [DataContract]
    public sealed class OutfitPart
    {
        [DataMember(Name = "c")] public int Component;
        [DataMember(Name = "d")] public int Drawable;
        [DataMember(Name = "t")] public Dictionary<string, int> Textures; // by colour key, when this piece carries the colour
        [DataMember(Name = "t0")] public int FixedTexture;
        [DataMember(Name = "fallback")] public bool Fallback;   // t0 stands in for colours the piece doesn't come in

        public bool Coloured { get { return Textures != null && Textures.Count > 0; } }
        public bool Has(string colour) { return Textures != null && Textures.ContainsKey(colour); }
        public int TextureFor(string colour) { int t; return Textures != null && Textures.TryGetValue(colour, out t) ? t : FixedTexture; }
    }

    [DataContract]
    public sealed class OutfitLook
    {
        [DataMember(Name = "g")] public string Gender;         // "m" or "f"
        [DataMember(Name = "parts")] public List<OutfitPart> Parts;
        [DataMember(Name = "under")] public string Under;      // none / plain / shirt / suit
        [DataMember(Name = "legs")] public string Legs;        // street / biker / suit, or null when the trousers are coloured
        [DataMember(Name = "shoes")] public string Shoes;      // street / boots / formal
        [DataMember(Name = "uniform")] public bool Uniform;    // the crew's uniform: worn whenever it comes in the colour
        [DataMember(Name = "hatColour")] public bool HatColour; // 3.5: neutral gear (e.g. Tactical) where a guaranteed crew-coloured hat carries the colour

        /// <summary>A major piece of this look comes in the colour.</summary>
        public bool Wears(string colour)
        {
            if (Parts == null) return false;
            foreach (OutfitPart p in Parts) if (p.Has(colour)) return true;
            return false;
        }
    }

    /// <summary>An extra a style can add on top of a look: a hat, glasses, a chain or tie, a watch, or a mask for attacks.</summary>
    [DataContract]
    public sealed class ExtraPiece
    {
        [DataMember(Name = "slot")] public string Slot;        // hat, glasses, watch, neck, mask
        [DataMember(Name = "chance")] public double Chance;
        [DataMember(Name = "only")] public string Only;        // the under-layer the look must have (a tie needs a shirt)
        [DataMember(Name = "when")] public string When;        // "attack": only on people hitting your fronts
        [DataMember(Name = "tops")] public Dictionary<string, List<int>> Tops; // only with these tops (chains: open collars)
        [DataMember(Name = "m")] public List<OutfitPart> Male;
        [DataMember(Name = "f")] public List<OutfitPart> Female;
    }

    /// <summary>One extra a person actually wears.</summary>
    public sealed class WornExtra
    {
        public string Slot;
        public int Drawable, Texture;
        public bool AttackOnly;
        public bool IsProp { get { return Slot == "hat" || Slot == "glasses" || Slot == "watch"; } }
        /// <summary>The game's prop index (hat 0, glasses 1, watch 6) or component (neck 7, mask 1).</summary>
        public int Index { get { switch (Slot) { case "hat": return 0; case "glasses": return 1; case "watch": return 6; case "mask": return 1; default: return 7; } } }
    }

    [DataContract]
    public sealed class OutfitPiece { [DataMember(Name = "d")] public int Drawable; [DataMember(Name = "t")] public int Texture; }

    [DataContract]
    public sealed class OutfitNeutral
    {
        [DataMember(Name = "legs")] public Dictionary<string, List<OutfitPiece>> Legs;
        [DataMember(Name = "shoes")] public Dictionary<string, List<OutfitPiece>> Shoes;
        [DataMember(Name = "under")] public Dictionary<string, OutfitPiece> Under;
    }

    [DataContract]
    public sealed class OutfitData
    {
        [DataMember(Name = "styles")] public Dictionary<string, List<OutfitLook>> Styles;
        [DataMember(Name = "neutral")] public Dictionary<string, OutfitNeutral> Neutral;
        [DataMember(Name = "hair")] public Dictionary<string, List<int>> Hair;
        [DataMember(Name = "hairTints")] public List<int> HairTints;
        [DataMember(Name = "femaleChance")] public Dictionary<string, double> FemaleChance;
        [DataMember(Name = "extras")] public Dictionary<string, List<ExtraPiece>> Extras;
        [DataMember(Name = "hatHair")] public Dictionary<string, List<int>> HatHair; // short cuts for anyone under a hat

        public static OutfitData Load(string path)
        {
            if (!File.Exists(path)) return null;
            var ser = new DataContractJsonSerializer(typeof(OutfitData), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
            using (var s = new MemoryStream(Encoding.UTF8.GetBytes(File.ReadAllText(path))))
                return (OutfitData)ser.ReadObject(s);
        }
    }

    /// <summary>One person's whole look, decided from a stable number so the same guard always looks the same.</summary>
    public sealed class Dressing
    {
        public bool Female;
        public OutfitLook Look;
        public string Colour;
        public int Hair, HairTint, Mother, Father;
        public float ShapeMix, SkinMix;
        public OutfitPiece Legs, Shoes, Under;
        public List<WornExtra> Extras = new List<WornExtra>();
        /// <summary>0 in their twenties, 1 in their thirties, 2 around forty-five (Michael's age).</summary>
        public int Age;
        public float Ageing;                 // the face's ageing overlay strength (0 = none)
        public int AgeingStyle;
        public int Beard = -1;               // facial hair style, -1 = clean-shaven (women: always -1)
        public float BeardOpacity;
        public int Brows;                    // eyebrow style
        public float BrowsOpacity;
        public Heritage Heritage;            // the group both parents' faces come from (one in seven has a parent from another)
        public FaceHint Who;                 // set for a named rival: their fixed gender and background
    }

    /// <summary>The six groups the game itself sorts its 42 parent faces into.</summary>
    public enum Heritage { White, Black, Latino, EastAsian, SouthAsian, MiddleEastern }

    /// <summary>What a named person has to look like: null = anything goes.</summary>
    public sealed class FaceHint
    {
        public bool? Female;
        public Heritage? Heritage;
    }

    /// <summary>Whose face somebody gets. A face is blended from a father (0-20) and a mother (21-41); two parents picked at
    /// random nearly always blur into the same in-between look, so both come from one group.</summary>
    public static class HeritageRules
    {
        // Read off the names of the game's own head textures (mp_m_freemode_01/head_diff_NNN_a_whi, _bla, _lat, _chi, _pak, _ara).
        private static readonly int[][] Dads = { new[] { 0, 1, 12, 13 }, new[] { 2, 3, 14, 15 }, new[] { 4, 5, 16 }, new[] { 6, 7, 17, 18 }, new[] { 8, 9, 19 }, new[] { 10, 11, 20 } };
        private static readonly int[][] Mums = { new[] { 21, 22, 33, 34 }, new[] { 23, 24, 35, 36 }, new[] { 25, 26, 37, 38 }, new[] { 27, 28, 39, 40 }, new[] { 29, 30 }, new[] { 31, 32, 41 } };

        // Nine places going round. People who stand together have seeds 7, 131 or 977 apart, so they land on different
        // places: any three next to each other differ, and any nine cover every group.
        private static readonly Heritage[] Deck =
        {
            Heritage.Black, Heritage.Latino, Heritage.White, Heritage.Black, Heritage.Latino, Heritage.White,
            Heritage.EastAsian, Heritage.SouthAsian, Heritage.MiddleEastern
        };

        public static Heritage Of(int seed) { return Deck[((seed % Deck.Length) + Deck.Length) % Deck.Length]; }

        public static int[] Fathers(Heritage h) { return Dads[(int)h]; }
        public static int[] Mothers(Heritage h) { return Mums[(int)h]; }

        private static int Pick(int seed, int salt, int count) { return (int)(OutfitRules.Scatter(unchecked(seed * 31 + salt)) % (uint)count); }

        /// <summary>Gives somebody their parents. A named person always has both from their own group.</summary>
        public static void Set(Dressing d, int seed, Heritage? given)
        {
            Heritage h = given ?? Of(seed), other = h;
            if (given == null && Pick(seed, 109, 7) == 0) other = (Heritage)(((int)h + 1 + Pick(seed, 113, 5)) % 6);
            int[] dads = Dads[(int)(d.Female ? other : h)], mums = Mums[(int)(d.Female ? h : other)];
            d.Heritage = h;
            d.Father = dads[Pick(seed, 41, dads.Length)];
            d.Mother = mums[Pick(seed, 37, mums.Length)];
            // With a parent from another group the skin sits between the two, nearer their own gender's parent.
            if (other != h) d.SkinMix = d.Female ? 0.2f + Pick(seed, 53, 31) / 100f : 0.5f + Pick(seed, 53, 31) / 100f;
        }
    }

    /// <summary>What a hair colour looks like, sorted from the colour the game itself reports for it.</summary>
    public enum HairShade { Black, DarkBrown, Brown, Blond, Red, Grey, Dyed }

    /// <summary>Hair that suits the face: blond and red hair only on white faces, dark or brown hair on everyone else,
    /// grey for the older ones, and no dyed colours. The shades are measured in the game (GET_PED_HAIR_TINT_COLOR),
    /// never guessed from the colour numbers.</summary>
    public static class HairShades
    {
        public static HairShade Of(int r, int g, int b)
        {
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            double l = 0.299 * r + 0.587 * g + 0.114 * b;
            if (g > r + 10 || b > g + 15) return HairShade.Dyed;   // natural hair has at least as much red as green, and green as blue
            if (max - min < 20 && l >= 90) return HairShade.Grey;
            // Red before black: a deep red (the game's colour 20 is 100,15,10) is dark but still plainly red.
            if (r >= 60 && r - g >= 30 && r > g * 1.5) return HairShade.Red;
            if (l < 40) return HairShade.Black;
            if (l < 70) return HairShade.DarkBrown;
            if (l < 120) return HairShade.Brown;
            return HairShade.Blond;
        }

        public static bool Fits(Heritage h, HairShade s, int age)
        {
            switch (s)
            {
                case HairShade.Black: case HairShade.DarkBrown: return true;
                case HairShade.Brown: return h == Heritage.White || h == Heritage.Latino || h == Heritage.MiddleEastern;
                case HairShade.Blond: case HairShade.Red: return h == Heritage.White;
                case HairShade.Grey: return age == 2;
                default: return false;
            }
        }

        /// <summary>Keeps the hair colour if it suits them, otherwise picks one that does. An empty palette (not measured) changes nothing.</summary>
        public static int Choose(IList<KeyValuePair<int, HairShade>> palette, Heritage h, int age, int tint, int seed)
        {
            if (palette == null || palette.Count == 0) return tint;
            var fit = new List<int>();
            foreach (var p in palette)
            {
                if (p.Key == tint && Fits(h, p.Value, age)) return tint;
                if (Fits(h, p.Value, age) && p.Value != HairShade.Grey) fit.Add(p.Key);
            }
            return fit.Count == 0 ? tint : fit[(int)(OutfitRules.Scatter(unchecked(seed * 31 + 127)) % (uint)fit.Count)];
        }
    }

    public static class OutfitRules
    {
        /// <summary>Drops every clothing piece the game said isn't valid (valid(model, component, drawable, texture)):
        /// a colour a piece doesn't come in, a neutral piece that doesn't exist, a look left with no colour at all.
        /// Returns how many pieces were removed. Pure: the check itself is passed in.</summary>
        public static int Prune(OutfitData data, Func<bool, int, int, int, bool> valid)
        {
            if (data == null || data.Styles == null) return 0;
            int removed = 0;
            foreach (List<OutfitLook> looks in data.Styles.Values)
            {
                for (int i = looks.Count - 1; i >= 0; i--)
                {
                    OutfitLook l = looks[i];
                    bool female = l.Gender == "f", broken = false;
                    foreach (OutfitPart p in l.Parts)
                    {
                        if (p.Coloured)
                        {
                            foreach (string colour in new List<string>(p.Textures.Keys))
                                if (!valid(female, p.Component, p.Drawable, p.Textures[colour])) { p.Textures.Remove(colour); removed++; }
                            if (p.Textures.Count == 0) broken = true;
                        }
                        else if (!valid(female, p.Component, p.Drawable, p.FixedTexture)) { broken = true; removed++; }
                    }
                    if (broken) looks.RemoveAt(i);
                }
            }
            if (data.Neutral != null)
                foreach (KeyValuePair<string, OutfitNeutral> kv in data.Neutral)
                {
                    bool female = kv.Key == "f";
                    foreach (KeyValuePair<string, List<OutfitPiece>> legs in kv.Value.Legs) removed += legs.Value.RemoveAll(x => !valid(female, 4, x.Drawable, x.Texture));
                    foreach (KeyValuePair<string, List<OutfitPiece>> shoes in kv.Value.Shoes) removed += shoes.Value.RemoveAll(x => !valid(female, 6, x.Drawable, x.Texture));
                    foreach (string k in new List<string>(kv.Value.Under.Keys))
                        if (!valid(female, 8, kv.Value.Under[k].Drawable, kv.Value.Under[k].Texture)) { kv.Value.Under.Remove(k); removed++; }
                }
            if (data.Hair != null)
                foreach (KeyValuePair<string, List<int>> h in data.Hair) { bool female = h.Key == "f"; removed += h.Value.RemoveAll(d => !valid(female, 2, d, 0)); }
            return removed;
        }

        /// <summary>The same check for the extras: components (chains, ties, masks) with valid(), props (hats, glasses,
        /// watches) with validProp(female, propIndex, drawable, texture). A colour a piece doesn't come in is dropped;
        /// a piece left with no colour at all is dropped. Returns how many were removed.</summary>
        public static int PruneExtras(OutfitData data, Func<bool, int, int, int, bool> valid, Func<bool, int, int, int, bool> validProp)
        {
            if (data == null || data.Extras == null) return 0;
            int removed = 0;
            foreach (List<ExtraPiece> pieces in data.Extras.Values)
                foreach (ExtraPiece x in pieces)
                    foreach (bool female in new[] { false, true })
                    {
                        List<OutfitPart> list = female ? x.Female : x.Male;
                        if (list == null) continue;
                        var probe = new WornExtra { Slot = x.Slot };
                        Func<int, int, bool> ok = (d, t) => probe.IsProp ? validProp(female, probe.Index, d, t) : valid(female, probe.Index, d, t);
                        for (int i = list.Count - 1; i >= 0; i--)
                        {
                            OutfitPart p = list[i];
                            if (p.Coloured)
                            {
                                foreach (string colour in new List<string>(p.Textures.Keys))
                                    if (!ok(p.Drawable, p.Textures[colour])) { p.Textures.Remove(colour); removed++; }
                                if (p.Fallback && !ok(p.Drawable, p.FixedTexture)) p.Fallback = false;
                                if (p.Textures.Count == 0) { list.RemoveAt(i); removed++; }
                            }
                            else if (!ok(p.Drawable, p.FixedTexture)) { list.RemoveAt(i); removed++; }
                        }
                    }
            return removed;
        }

        /// <summary>The extras a person wears on top of their look: the style's own (each by its chance), with a leader's
        /// pieces replacing the style's in the same slot. A coloured piece only goes on when it comes in the colour (or has
        /// a stand-in colour, like black masks). Decided from the same number as the look, so it never changes.</summary>
        public static List<WornExtra> ChooseExtras(OutfitData data, string style, string colour, OutfitLook look, bool female, int seed, bool lead)
        {
            var worn = new List<WornExtra>();
            if (data == null || data.Extras == null) return worn;
            var pieces = new List<ExtraPiece>();
            List<ExtraPiece> list;
            if (lead && data.Extras.TryGetValue("lead", out list)) pieces.AddRange(list);
            if (data.Extras.TryGetValue(style, out list))
                foreach (ExtraPiece x in list) if (!pieces.Exists(p => p.Slot == x.Slot)) pieces.Add(x);
            int salt = 101;
            foreach (ExtraPiece x in pieces)
            {
                salt += 7;
                if (x.Only != null && (look == null || look.Under != x.Only)) continue;
                if (x.Tops != null)
                {
                    List<int> tops;
                    int top = -1;
                    if (look != null && look.Parts != null) foreach (OutfitPart lp in look.Parts) if (lp.Component == 11) top = lp.Drawable;
                    if (!x.Tops.TryGetValue(female ? "f" : "m", out tops) || !tops.Contains(top)) continue; // would clip through this top
                }
                if (Pick(seed, salt, 1000) >= (int)Math.Round(x.Chance * 1000)) continue;
                List<OutfitPart> options = female ? x.Female : x.Male;
                if (options == null || options.Count == 0) continue;
                // A HatColour look (Tactical) relies on the hat carrying the crew colour: pick only from hats that have it.
                if (x.Slot == "hat" && look != null && look.HatColour)
                {
                    var matching = new List<OutfitPart>();
                    foreach (OutfitPart cand in options) if (cand.Has(colour)) matching.Add(cand);
                    if (matching.Count == 0) continue;
                    options = matching;
                }
                OutfitPart p = options[Pick(seed, salt + 3, options.Count)];
                int tex;
                if (!p.Coloured) tex = p.FixedTexture;
                else if (p.Textures.TryGetValue(colour, out tex)) { }
                else if (p.Fallback) tex = p.FixedTexture;
                else continue; // never in someone else's colour
                worn.Add(new WornExtra { Slot = x.Slot, Drawable = p.Drawable, Texture = tex, AttackOnly = x.When == "attack" });
            }
            return worn;
        }

        /// <summary>Another look of the same gender, in the colour, that passes the check (any of the crew's
        /// styles: the same colour matters more than the style, but your crew never gets a rival's). Null if there's none.</summary>
        public static OutfitLook FindWhole(OutfitData data, bool female, string colour, OutfitLook not, Func<OutfitLook, bool> whole)
        {
            if (data == null || data.Styles == null) return null;
            string g = female ? "f" : "m";
            bool yours = false; // is the look being replaced one of your crew's?
            foreach (KeyValuePair<string, List<OutfitLook>> s in data.Styles) if (s.Key.StartsWith("player_") && s.Value.Contains(not)) yours = true;
            foreach (KeyValuePair<string, List<OutfitLook>> s in data.Styles)
                foreach (OutfitLook l in s.Value)
                    if ((!yours || s.Key.StartsWith("player_")) && l != not && l.Gender == g && l.Wears(colour) && whole(l)) return l;
            return null;
        }

        private static uint Mix(int n) { return unchecked((uint)n * 2654435761u); }
        private static int Pick(int seed, int salt, int count) { return count <= 0 ? 0 : (int)(Mix(seed * 31 + salt) % (uint)count); }

        /// <summary>A seed stirred until every bit counts. Pick's plain multiply keeps patterns in the low bits (odd and
        /// even guard ids landed on different halves of a list), which made several styles together look alike.</summary>
        public static uint Scatter(int seed)
        {
            unchecked
            {
                uint h = (uint)seed + 0x9E3779B9u;
                h ^= h >> 16; h *= 0x85EBCA6Bu; h ^= h >> 13; h *= 0xC2B2AE35u; h ^= h >> 16;
                return h;
            }
        }

        /// <summary>Can this look show the leaders' gold chain? (It only goes on an open collar.)</summary>
        private static bool TakesLeadChain(OutfitData data, OutfitLook look, bool female)
        {
            List<ExtraPiece> lead;
            if (data.Extras == null || !data.Extras.TryGetValue("lead", out lead) || lead == null || look.Parts == null) return false;
            foreach (ExtraPiece x in lead)
            {
                if (x.Slot != "neck") continue;
                List<int> tops;
                if (x.Tops == null) return true;
                if (!x.Tops.TryGetValue(female ? "f" : "m", out tops) || tops == null) continue;
                foreach (OutfitPart p in look.Parts) if (p.Component == 11 && tops.Contains(p.Drawable)) return true;
            }
            return false;
        }

        /// <summary>True if this style has a guaranteed (chance >= 1, non-attack) hat prop in the given colour.</summary>
        public static bool HasColouredHat(OutfitData data, string style, bool female, string colour)
        {
            if (data == null || data.Extras == null || string.IsNullOrEmpty(style) || string.IsNullOrEmpty(colour)) return false;
            List<ExtraPiece> list;
            if (!data.Extras.TryGetValue(style, out list) || list == null) return false;
            foreach (ExtraPiece x in list)
            {
                if (x.Slot != "hat" || x.When == "attack" || x.Chance < 1.0) continue;
                List<OutfitPart> opts = female ? x.Female : x.Male;
                if (opts == null) continue;
                foreach (OutfitPart p in opts) if (p.Has(colour)) return true;
            }
            return false;
        }

        /// <summary>True if the look wears the crew colour on a component, or carries it via a guaranteed hat (HatColour).</summary>
        public static bool FitsColour(OutfitData data, string style, OutfitLook look, string colour)
        {
            if (look == null) return false;
            if (look.Wears(colour)) return true;
            return look.HatColour && HasColouredHat(data, style, look.Gender == "f", colour);
        }

        /// <summary>The colours a crew's uniform comes in, for men and women alike.</summary>
        public static List<string> ColoursFor(OutfitData data, string style)
        {
            var l = new List<string>();
            List<OutfitLook> looks;
            if (data == null || data.Styles == null || !data.Styles.TryGetValue(style, out looks) || looks == null) return l;
            foreach (CrewColor c in CrewColors.All)
                if (looks.Exists(x => x.Gender == "m" && FitsColour(data, style, x, c.Key)) && looks.Exists(x => x.Gender == "f" && FitsColour(data, style, x, c.Key))) l.Add(c.Key);
            return l;
        }

        /// <summary>The style a group dresses in: a crew id (CK street, IR bikers, VS suits) or "player".</summary>
        public static Dressing Choose(OutfitData data, string style, string colour, int seed) { return Choose(data, style, colour, seed, null, false, false); }

        /// <param name="female">Force the gender (your guards keep the gender their name has); null picks by the style's mix.</param>
        public static Dressing Choose(OutfitData data, string style, string colour, int seed, bool? female0) { return Choose(data, style, colour, seed, female0, false, false); }

        /// <param name="lead">A boss or lieutenant: the leader's extras (gold chain, watch, shades) on top.</param>
        public static Dressing Choose(OutfitData data, string style, string colour, int seed, bool? female0, bool lead) { return Choose(data, style, colour, seed, female0, lead, false); }

        /// <param name="varied">True = skip the uniform filter so each guard picks a different look from the style.</param>
        public static Dressing Choose(OutfitData data, string style, string colour, int seed, bool? female0, bool lead, bool varied)
        {
            if (data == null || data.Styles == null) return null;
            List<OutfitLook> looks;
            if (!data.Styles.TryGetValue(style, out looks) || looks == null || looks.Count == 0) return null;
            double fc = 0.3, given;
            if (data.FemaleChance != null && data.FemaleChance.TryGetValue(style, out given)) fc = given;
            bool female = female0.HasValue ? female0.Value : (Mix(seed * 7 + 3) % 1000) / 1000.0 < fc;
            string g = female ? "f" : "m";
            var fits = new List<OutfitLook>();
            foreach (OutfitLook l in looks) if (l.Gender == g && FitsColour(data, style, l, colour)) fits.Add(l);
            if (fits.Count == 0 && !female0.HasValue) { female = !female; g = female ? "f" : "m"; foreach (OutfitLook l in looks) if (l.Gender == g && FitsColour(data, style, l, colour)) fits.Add(l); }
            if (fits.Count == 0) return null; // nothing in this colour: never dress someone out of their colour
            if (!varied)
            {
                // Matching: everyone in the same uniform. Should this game lack it in this colour, everyone wears the
                // same next-best look instead, never a mix.
                if (fits.Exists(l => l.Uniform)) fits.RemoveAll(l => !l.Uniform);
                else fits.RemoveRange(1, fits.Count - 1);
            }
            else if (lead && fits.Exists(l => TakesLeadChain(data, l, female))) fits.RemoveAll(l => !TakesLeadChain(data, l, female));
            OutfitLook look = fits[(int)(Scatter(seed) % (uint)fits.Count)];

            var d = new Dressing { Female = female, Look = look, Colour = colour };
            OutfitNeutral n = null;
            if (data.Neutral != null) data.Neutral.TryGetValue(g, out n);
            if (n != null)
            {
                List<OutfitPiece> list;
                if (look.Legs != null && n.Legs != null && n.Legs.TryGetValue(look.Legs, out list) && list.Count > 0) d.Legs = list[Pick(seed, 17, list.Count)];
                if (look.Shoes != null && n.Shoes != null && n.Shoes.TryGetValue(look.Shoes, out list) && list.Count > 0) d.Shoes = list[Pick(seed, 19, list.Count)];
                OutfitPiece u;
                if (n.Under != null && n.Under.TryGetValue(look.Under ?? "none", out u)) d.Under = u;
            }
            List<int> hair = null;
            if (data.Hair != null) data.Hair.TryGetValue(g, out hair);
            d.Hair = hair != null && hair.Count > 0 ? hair[Pick(seed, 23, hair.Count)] : 0;
            d.HairTint = data.HairTints != null && data.HairTints.Count > 0 ? data.HairTints[Pick(seed, 29, data.HairTints.Count)] : 0;
            // Faces: a mother and a father, mixed towards one side by gender.
            d.ShapeMix = female ? 0.1f + Pick(seed, 43, 30) / 100f : 0.6f + Pick(seed, 47, 30) / 100f;
            d.SkinMix = Pick(seed, 53, 101) / 100f;
            HeritageRules.Set(d, seed, null);
            d.Extras = ChooseExtras(data, style, colour, look, female, seed, lead);
            // Under a hat or helmet: a short cut, so long hair never pokes through.
            List<int> shortHair;
            if (d.Extras.Exists(x => x.Slot == "hat") && data.HatHair != null && data.HatHair.TryGetValue(g, out shortHair) && shortHair.Count > 0)
                d.Hair = shortHair[Pick(seed, 59, shortHair.Count)];
            Faces(d, female, seed, data.HairTints);
            return d;
        }

        /// <summary>A named rival: the gender and background that go with their name.</summary>
        public static Dressing ChooseFor(OutfitData data, string style, string colour, int seed, bool lead, FaceHint who)
        {
            if (who == null) return Choose(data, style, colour, seed, null, lead);
            Dressing d = Choose(data, style, colour, seed, who.Female, lead) ?? Choose(data, style, colour, seed, null, lead);
            if (d == null) return null;
            d.Who = who;
            if (who.Heritage.HasValue) HeritageRules.Set(d, seed, who.Heritage);
            return d;
        }

        /// <summary>Age, beard and eyebrows. About half are in their twenties, a third in their thirties and the rest
        /// around forty-five, Michael's age (GTA's own ageing on the face, a touch of grey for some of the older ones).
        /// Most men have some facial hair, more of them as they get older.</summary>
        public static void Faces(Dressing d, bool female, int seed, List<int> hairTints)
        {
            int age = Pick(seed, 61, 100);
            d.Age = age < 50 ? 0 : age < 85 ? 1 : 2;
            d.AgeingStyle = Pick(seed, 67, 15);
            d.Ageing = d.Age == 0 ? 0f : d.Age == 1 ? 0.15f + Pick(seed, 71, 20) / 100f : 0.4f + Pick(seed, 73, 25) / 100f;
            if (d.Age == 2 && Pick(seed, 79, 100) < 30 && hairTints != null && hairTints.Contains(28)) d.HairTint = 28; // greying
            d.Brows = Pick(seed, 83, 34);
            d.BrowsOpacity = 0.6f + Pick(seed, 89, 40) / 100f;
            d.Beard = -1;
            if (!female)
            {
                int chance = d.Age == 0 ? 50 : d.Age == 1 ? 65 : 75;
                if (Pick(seed, 97, 100) < chance)
                {
                    d.Beard = Pick(seed, 101, 29);
                    d.BeardOpacity = 0.6f + Pick(seed, 103, 40) / 100f;
                }
            }
        }
    }
}
