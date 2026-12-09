// Fronts & Rivals dev tools: "Wardrobe Lineup". Shows every rival crew (CK, IR, VS) and every player style
// (Street, Smart, Biker, Club, Tactical, Mixed) inside the 28-ped budget so every look can be checked in one screenshot.
// They stand still, can't be hurt and leave with "Clear Lineup" (or any world clear).
using System.Collections.Generic;
using GTA;
using GTA.Math;
using FrontsAndRivals.Data;
using FrontsAndRivals.Spawn;

namespace FrontsAndRivals.Dev
{
    public sealed class WardrobeLineup
    {
        private readonly Registry _registry;
        private readonly List<Ped> _peds = new List<Ped>();

        public WardrobeLineup(Registry registry) { _registry = registry; }

        /// <summary>All 3 rival crews (2 each: masked attacker + leader) and all 6 player styles (3 each: uniform,
        /// varied male, varied female/leader) = 24 peds total, fitting inside Registry.MaxPeds (28).</summary>
        public void Show()
        {
            Clear();
            if (!Wardrobe.Enabled) { DevTools.Notify("Outfits aren't loaded."); return; }
            Ped me = Game.Player.Character;
            Vector3 fwd = me.ForwardVector, side = me.RightVector;
            int made = 0;
            string colour = Wardrobe.PlayerColour();

            // Front 3 rows: rival crews (attacker with mask + leader)
            string[] rivals = { "CK", "IR", "VS" };
            for (int r = 0; r < rivals.Length; r++)
            {
                for (int k = 0; k < 2; k++)
                {
                    if (!_registry.CanSpawnPed) break;
                    bool masked = k == 0, lead = k == 1;
                    Dressing d = Wardrobe.ForCrew(rivals[r], 9100 + r * 37 + k * 11, lead);
                    if (SpawnOne(d, me, fwd, side, r, k - 0.5f, masked)) made++;
                }
            }

            // Next 6 rows: every player style (Matching uniform, Varied male, Varied female + leader on Club)
            for (int s = 0; s < CrewColors.Styles.Length; s++)
            {
                string style = CrewColors.Styles[s];
                string key = CrewColors.StyleKey(style);
                for (int k = 0; k < 3; k++)
                {
                    if (!_registry.CanSpawnPed) break;
                    bool varied = k > 0;
                    bool female = k == 2;
                    bool lead = k == 2 && style == "Club";
                    int seed = 9300 + s * 41 + k * 17;
                    Dressing d = OutfitRules.Choose(Wardrobe.Data, key, colour, seed, female, lead, varied);
                    if (SpawnOne(d, me, fwd, side, rivals.Length + s, k - 1f, false)) made++;
                }
            }
            DevTools.Notify(made + " in the lineup (" + colour + "). Front 3 rows: CK, IR, VS. Next 6 rows: " + string.Join(", ", CrewColors.Styles) + " (uniform, varied man, varied woman).");
        }

        /// <summary>All 6 player styles in Varied mode (4 each: 2 men + 2 women = 24 peds) to inspect every look.</summary>
        public void ShowPlayerStyles()
        {
            Clear();
            if (!Wardrobe.Enabled) { DevTools.Notify("Outfits aren't loaded."); return; }
            Ped me = Game.Player.Character;
            Vector3 fwd = me.ForwardVector, side = me.RightVector;
            int made = 0;
            string colour = Wardrobe.PlayerColour();
            for (int s = 0; s < CrewColors.Styles.Length; s++)
            {
                string style = CrewColors.Styles[s];
                string key = CrewColors.StyleKey(style);
                for (int k = 0; k < 4; k++)
                {
                    if (!_registry.CanSpawnPed) break;
                    bool female = k >= 2;
                    bool lead = k == 3 && style == "Club";
                    Dressing d = OutfitRules.Choose(Wardrobe.Data, key, colour, 9500 + s * 53 + k * 19, female, lead, true);
                    if (SpawnOne(d, me, fwd, side, s, k - 1.5f, false)) made++;
                }
            }
            DevTools.Notify(made + " player styles (" + colour + ", varied): " + string.Join(", ", CrewColors.Styles) + ".");
        }

        private bool SpawnOne(Dressing d, Ped me, Vector3 fwd, Vector3 side, int row, float colOffset, bool masked)
        {
            if (d == null) return false;
            Model m = Wardrobe.ModelOf(d);
            if (!m.IsLoaded) { m.Request(); return false; }
            Vector3 at = me.Position + fwd * (4f + row * 2.0f) + side * (colOffset * 1.4f);
            Ped p = GTA.World.CreatePed(m, at, me.Heading + 180f);
            if (p == null) return false;
            p.RelationshipGroup = Factions.Staff;
            _registry.Track(p);
            Wardrobe.Apply(p, d, masked);
            p.IsInvincible = true;
            p.BlockPermanentEvents = true;
            p.Task.StandStill(-1);
            _peds.Add(p);
            return true;
        }

        public void Clear()
        {
            foreach (Ped p in _peds) _registry.Despawn(p);
            _peds.Clear();
        }
    }
}
