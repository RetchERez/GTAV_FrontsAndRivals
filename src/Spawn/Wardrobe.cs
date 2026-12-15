// Fronts & Rivals: dressing crew members and guards in their colours (the picking rules are Data.OutfitRules).
// Everyone is a GTA Online-style character (mp_m/mp_f_freemode_01): a face, hair, and clothes where a major piece is
// always in the crew's colour. Every clothing piece is checked with IS_PED_COMPONENT_VARIATION_VALID first, so a piece
// that doesn't exist in this game version is skipped instead of showing broken. If the outfit data is missing, the
// old ambient models are used instead.
using System;
using System.Collections.Generic;
using GTA;
using GTA.Native;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;

namespace FrontsAndRivals.Spawn
{
    public static class Wardrobe
    {
        public const string Male = "mp_m_freemode_01", Female = "mp_f_freemode_01";
        private static readonly Model _m = new Model(Male), _f = new Model(Female);
        private static readonly HashSet<string> _warned = new HashSet<string>();

        public static OutfitData Data;

        /// <summary>Your crew's colour now (Main supplies it).</summary>
        public static Func<string> PlayerColour = () => CrewColors.DefaultPlayer;

        /// <summary>Your crew's legacy single style (Main supplies it).</summary>
        public static Func<string> PlayerStyle = () => CrewColors.DefaultStyle;

        /// <summary>3.5: ticked crew styles, Matching/Varied, Dress by Rank, Dress for the Front (Main supplies them).</summary>
        public static Func<List<string>> PlayerStyles = () => null;
        public static Func<bool> PlayerVaried = () => false;
        public static Func<bool> PlayerDressByRank = () => false;
        public static Func<bool> PlayerDressForFront = () => false;

        /// <summary>Key that changes whenever any crew-look setting changes, for live re-dressing.</summary>
        public static string PlayerLookKey()
        {
            return CrewColors.LookSignature(PlayerColour(), PlayerStyles(), PlayerStyle(), PlayerVaried(), PlayerDressByRank(), PlayerDressForFront());
        }

        /// <summary>Per-guard key that also changes on promotions or front transfers, so Dress by Rank and
        /// Dress for the Front re-dress spawned guards immediately.</summary>
        public static string PlayerLookKey(GuardState g)
        {
            string key = PlayerLookKey();
            return g == null ? key : CrewColors.GuardLookSignature(key, PlayerDressByRank() ? g.Rank : -1, PlayerDressForFront() ? g.Front : null);
        }

        public static bool Enabled { get { return Data != null && Data.Styles != null; } }

        /// <summary>Set by Main so the one-off outfit check can track its two test characters.</summary>
        public static Registry Registry;
        private static bool _checked;

        /// <summary>Keeps both character models loaded (cheap, called with the streamer), and the first time both are
        /// ready, checks every clothing piece against this game version.</summary>
        public static void Keep()
        {
            if (!Enabled) return;
            if (!_m.IsLoaded) _m.Request();
            if (!_f.IsLoaded) _f.Request();
            if (!_checked && _m.IsLoaded && _f.IsLoaded && Registry != null)
            {
                _checked = true;
                try { SelfCheck(); } catch (Exception ex) { Log.Error("Outfit check", ex); }
            }
        }

        // Every piece is asked about on a real character of each model (IS_PED_COMPONENT_VARIATION_VALID), so a piece
        // this version of the game doesn't have (the clothing numbers come from the Legacy edition's data) is dropped
        // before anyone wears it. The two test characters are hidden, frozen and removed straight away.
        private static void SelfCheck()
        {
            Ped me = Game.Player.Character;
            if (me == null || !me.Exists()) { _checked = false; return; }
            var at = me.Position + new GTA.Math.Vector3(0f, 0f, -3f);
            Ped man = GTA.World.CreatePed(_m, at), woman = GTA.World.CreatePed(_f, at);
            try
            {
                if (man == null || woman == null) { _checked = false; return; }
                foreach (Ped p in new[] { man, woman })
                {
                    p.RelationshipGroup = Factions.Staff;
                    Registry.Track(p);
                    p.IsVisible = false; p.IsPositionFrozen = true; p.IsInvincible = true; p.IsCollisionEnabled = false;
                }
                int asked = 0;
                int removed = OutfitRules.Prune(Data, (female, c, d, t) =>
                {
                    asked++;
                    return Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, female ? woman : man, c, d, t);
                });
                removed += OutfitRules.PruneExtras(Data, (female, c, d, t) =>
                {
                    asked++;
                    return Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, female ? woman : man, c, d, t);
                }, (female, prop, d, t) =>
                {
                    asked++;
                    return PropValid(female ? woman : man, prop, d, t);
                });
                Log.Write("Outfit check: " + asked + " clothing pieces checked against this game, " + removed + " dropped"
                          + (removed > 0 ? " (those looks or colours simply aren't used)" : ""));
            }
            finally
            {
                if (man != null && man.Exists()) Registry.Despawn(man);
                if (woman != null && woman.Exists()) Registry.Despawn(woman);
            }
        }

        /// <summary>The colours a rival crew can wear in this game version (all of them when the old ambient models stand in).</summary>
        public static List<string> ColoursOf(string crewId)
        {
            return Enabled ? OutfitRules.ColoursFor(Data, crewId) : new List<string>(Array.ConvertAll(CrewColors.All, c => c.Key));
        }

        /// <summary>A rival crew member: their crew's style and colour.</summary>
        public static Dressing ForCrew(string crewId, int seed) { return ForCrew(crewId, seed, false); }

        /// <param name="lead">A boss or lieutenant: dressed a step up (gold chain, watch, shades).</param>
        public static Dressing ForCrew(string crewId, int seed, bool lead) { return Enabled ? OutfitRules.Choose(Data, crewId, CrewColors.ForCrew(crewId), seed, null, lead) : null; }

        public static Dressing ForCrew(string crewId, int seed, bool lead, FaceHint who) { return Enabled ? OutfitRules.ChooseFor(Data, crewId, CrewColors.ForCrew(crewId), seed, lead, who) : null; }

        /// <summary>A boss or lieutenant by name: the same person wherever you meet them.</summary>
        public static Dressing ForMember(CrewDef crew, CrewMember m) { return ForCrew(crew.Id, MemberSeed(m), true, FrontsAndRivals.Rules.Nemesis.LookOf(crew, m)); }

        public static int MemberSeed(CrewMember m) { return 7000 + m.Id; }

        /// <summary>One of your guards: your colour, the guard's own gender, the same look every time.
        /// Respects Matching/Varied, multi-style, Dress by Rank and Dress for the Front.</summary>
        public static Dressing ForGuard(GuardState g)
        {
            if (!Enabled || g == null) return null;
            bool female = g.Model != null && g.Model.StartsWith("a_f_", StringComparison.OrdinalIgnoreCase);
            bool lead;
            string style = CrewColors.PickStyleForGuard(g.Id, g.Rank, g.Front, InUse(), null, PlayerDressByRank(), PlayerDressForFront(), out lead);
            return ChooseWithFallback(style, g.Id * 977 + 13, female, lead);
        }

        /// <summary>The styles being worn now (Matching: just the first ticked one).</summary>
        public static List<string> InUse() { return CrewColors.StylesInUse(PlayerStyles(), PlayerStyle(), PlayerVaried()); }

        /// <summary>One of your street-crew hangout members: picks from your ticked styles by seed.</summary>
        public static Dressing ForPlayerSeed(int seed) { return ForPlayerSeed(seed, null); }

        /// <param name="female">Someone already out there keeps their gender (the clothes only fit their own model); null picks one.</param>
        public static Dressing ForPlayerSeed(int seed, bool? female)
        {
            if (!Enabled) return null;
            string style = CrewColors.PickStyleForSeed(seed, InUse(), null);
            return ChooseWithFallback(style, seed, female, false);
        }

        private static Dressing ChooseWithFallback(string style, int seed, bool? female, bool lead)
        {
            string colour = PlayerColour();
            bool varied = PlayerVaried();
            Dressing d = OutfitRules.Choose(Data, CrewColors.StyleKey(style), colour, seed, female, lead, varied);
            if (d != null) return d;
            // If every piece of the chosen style was pruned (e.g. Tactical hats on a different game build), try another ticked style or Street.
            foreach (string alt in CrewColors.EffectiveStyles(PlayerStyles(), PlayerStyle()))
            {
                if (alt == style) continue;
                d = OutfitRules.Choose(Data, CrewColors.StyleKey(alt), colour, seed, female, lead, varied);
                if (d != null) return d;
            }
            return style != CrewColors.DefaultStyle ? OutfitRules.Choose(Data, CrewColors.StyleKey(CrewColors.DefaultStyle), colour, seed, female, lead, varied) : null;
        }

        /// <summary>Paints a car in your crew's colour, with a darker shade of it as the second colour.</summary>
        public static void PaintYours(Vehicle v) { PaintCar(v, PlayerColour()); }

        public static void PaintCar(Vehicle v, string colour)
        {
            CrewColor paint = CrewColors.Get(colour);
            v.Mods.CustomPrimaryColor = System.Drawing.Color.FromArgb(paint.R, paint.G, paint.B);
            v.Mods.CustomSecondaryColor = System.Drawing.Color.FromArgb(paint.R / 3, paint.G / 3, paint.B / 3);
        }

        public static string ModelName(Dressing d) { return d.Female ? Female : Male; }

        public static Model ModelOf(Dressing d) { return d.Female ? _f : _m; }

        private static List<KeyValuePair<int, HairShade>> _palette;

        /// <summary>Every hair colour in the outfit data, sorted by the colour the game reports for it (measured once).
        /// NativeDB: GET_PED_HAIR_TINT_COLOR(hairColour, int* r, int* g, int* b). Empty if the game reports nothing.</summary>
        public static List<KeyValuePair<int, HairShade>> Palette()
        {
            if (_palette != null) return _palette;
            var list = new List<KeyValuePair<int, HairShade>>();
            var seen = new System.Text.StringBuilder();
            try
            {
                if (Data != null && Data.HairTints != null)
                    foreach (int t in Data.HairTints)
                    {
                        var r = new OutputArgument(); var g = new OutputArgument(); var b = new OutputArgument();
                        Function.Call(Hash.GET_PED_HAIR_TINT_COLOR, t, r, g, b);
                        int ri = r.GetResult<int>(), gi = g.GetResult<int>(), bi = b.GetResult<int>();
                        HairShade s = HairShades.Of(ri, gi, bi);
                        list.Add(new KeyValuePair<int, HairShade>(t, s));
                        seen.Append(' ').Append(t).Append('=').Append(s).Append('(').Append(ri).Append(',').Append(gi).Append(',').Append(bi).Append(')');
                    }
                if (list.TrueForAll(p => p.Value == HairShade.Black)) { Log.Write("Wardrobe: the game reported no hair colours; hair is left as picked"); list.Clear(); }
                else Log.Write("Wardrobe: hair colours measured:" + seen);
            }
            catch (Exception ex) { Log.Error("Wardrobe hair", ex); list.Clear(); }
            _palette = list;
            return _palette;
        }

        public static void Apply(Ped ped, Dressing d) { Apply(ped, d, false); }

        /// <param name="attack">They're hitting one of your fronts: masks go on.</param>
        public static void Apply(Ped ped, Dressing d, bool attack)
        {
            if (ped == null || d == null || !ped.Exists()) return;
            if (ped.Model.Hash != ModelOf(d).Hash) return; // these clothes only fit their own character model
            try
            {
                if (!Whole(ped, d.Look, d.Colour))
                {
                    // A top without its matching arms (or the other way round) shows as floating hands. Swap in a look
                    // that's whole on this ped, or keep the model's own default clothes.
                    OutfitLook other = OutfitRules.FindWhole(Data, d.Female, d.Colour, d.Look, l => Whole(ped, l, d.Colour));
                    string was = PartsKey(d.Look);
                    if (_warned.Add("look " + was)) Log.Write("Wardrobe: look " + was + " isn't whole in this game version, " + (other != null ? "using " + PartsKey(other) : "using default clothes"));
                    if (other == null) { Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, ped); return; }
                    d.Look = other;
                    OutfitNeutral n; // and what goes under that one
                    OutfitPiece u;
                    if (Data.Neutral != null && Data.Neutral.TryGetValue(other.Gender, out n) && n.Under != null && n.Under.TryGetValue(other.Under ?? "none", out u)) d.Under = u;
                }
                Function.Call(Hash.SET_PED_DEFAULT_COMPONENT_VARIATION, ped);
                Function.Call(Hash.SET_PED_HEAD_BLEND_DATA, ped, d.Mother, d.Father, 0, d.Mother, d.Father, 0, d.ShapeMix, d.SkinMix, 0f, false);
                Set(ped, 2, d.Hair, 0);
                d.HairTint = HairShades.Choose(Palette(), d.Heritage, d.Age, d.HairTint, unchecked(d.Father * 131 + d.Mother * 17 + d.Hair));
                Function.Call(Hash.SET_PED_HAIR_TINT, ped, d.HairTint, d.HairTint);
                Faces(ped, d);
                if (d.Under != null) Set(ped, 8, d.Under.Drawable, d.Under.Texture);
                if (d.Legs != null) Set(ped, 4, d.Legs.Drawable, d.Legs.Texture);
                if (d.Shoes != null) Set(ped, 6, d.Shoes.Drawable, d.Shoes.Texture);
                foreach (OutfitPart p in d.Look.Parts) Set(ped, p.Component, p.Drawable, p.TextureFor(d.Colour));
                Function.Call(Hash.CLEAR_ALL_PED_PROPS, ped);
                if (d.Extras != null)
                    foreach (WornExtra x in d.Extras)
                    {
                        if (x.AttackOnly && !attack) continue;
                        if (!x.IsProp) { Set(ped, x.Index, x.Drawable, x.Texture); continue; }
                        if (PropValid(ped, x.Index, x.Drawable, x.Texture))
                            Function.Call(Hash.SET_PED_PROP_INDEX, ped, x.Index, x.Drawable, x.Texture, true);
                    }
                // Neutral gear carries your colour on the hat alone: it stays on when they're hit.
                // NativeDB: SET_PED_CAN_LOSE_PROPS_ON_DAMAGE(ped, toggle, p2).
                Function.Call(Hash.SET_PED_CAN_LOSE_PROPS_ON_DAMAGE, ped, !d.Look.HatColour, 0);
            }
            catch (Exception ex) { Log.Error("Wardrobe", ex); }
        }

        /// <summary>Every piece of the look is valid on this ped in this colour.</summary>
        private static bool Whole(Ped ped, OutfitLook look, string colour)
        {
            if (look == null || look.Parts == null) return false;
            foreach (OutfitPart p in look.Parts)
                if (!Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, ped, p.Component, p.Drawable, p.TextureFor(colour))) return false;
            return true;
        }

        private static string PartsKey(OutfitLook l)
        {
            var sb = new System.Text.StringBuilder(l.Gender);
            foreach (OutfitPart p in l.Parts) sb.Append(' ').Append(p.Component).Append('/').Append(p.Drawable);
            return sb.ToString();
        }

        /// <summary>Beard, eyebrows and age on the face (GTA Online's head overlays: 1 facial hair, 2 eyebrows, 3 ageing),
        /// hair-coloured. NativeDB: SET_PED_HEAD_OVERLAY(ped, overlay, index, opacity); 255 = none.
        /// SET_PED_HEAD_OVERLAY_TINT(ped, overlay, colourType 1 = hair, colour, second colour).</summary>
        private static void Faces(Ped ped, Dressing d)
        {
            Overlay(ped, 1, d.Beard, d.BeardOpacity, d.HairTint);
            Overlay(ped, 2, d.Brows, d.BrowsOpacity, d.HairTint);
            Overlay(ped, 3, d.Ageing > 0f ? d.AgeingStyle : -1, d.Ageing, -1);
        }

        private static void Overlay(Ped ped, int overlay, int index, float opacity, int tint)
        {
            int count = Function.Call<int>(Hash.GET_PED_HEAD_OVERLAY_NUM, overlay);
            if (index < 0 || index >= count) { Function.Call(Hash.SET_PED_HEAD_OVERLAY, ped, overlay, 255, 0f); return; }
            Function.Call(Hash.SET_PED_HEAD_OVERLAY, ped, overlay, index, opacity);
            if (tint >= 0) Function.Call(Hash.SET_PED_HEAD_OVERLAY_TINT, ped, overlay, 1, tint, tint);
        }

        /// <summary>A prop (hat, glasses, watch) this ped's model really has: the drawable and texture are within the
        /// game's own counts for it.</summary>
        private static bool PropValid(Ped ped, int prop, int drawable, int texture)
        {
            int drawables = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_DRAWABLE_VARIATIONS, ped, prop);
            if (drawable < 0 || drawable >= drawables) return false;
            int textures = Function.Call<int>(Hash.GET_NUMBER_OF_PED_PROP_TEXTURE_VARIATIONS, ped, prop, drawable);
            return texture >= 0 && texture < textures;
        }

        private static void Set(Ped ped, int component, int drawable, int texture)
        {
            if (Function.Call<bool>(Hash.IS_PED_COMPONENT_VARIATION_VALID, ped, component, drawable, texture))
            {
                Function.Call(Hash.SET_PED_COMPONENT_VARIATION, ped, component, drawable, texture, 0);
                return;
            }
            string key = component + "/" + drawable + "/" + texture;
            if (_warned.Add(key)) Log.Write("Wardrobe: clothing " + key + " isn't valid in this game version, skipped");
        }
    }
}
