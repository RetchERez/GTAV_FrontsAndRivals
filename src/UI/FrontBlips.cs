// Fronts & Rivals: map blips. The game's own icon for each kind of business (car wash, bar, store, nightclub...):
//   yours: green, short range on the minimap        threatened (warning text sent): yellow, flashing
//   under attack: red, flashing, with a red radius ring     rival-held: the crew's colour (Map > ShowRivalFronts)
// A threatened or attacked front also gets a GPS route, unless Office > Settings > Route to attacks is off.
// States never rely on colour alone: threatened and under attack also flash, and under attack gets the ring.
using System.Collections.Generic;
using GTA;
using GTA.Math;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using FrontsAndRivals.Core;

namespace FrontsAndRivals.UI
{
    public sealed class FrontBlips
    {
        private sealed class Entry
        {
            public Blip Blip;
            public Blip Ring;
            public string Shown; // what the blip currently shows, so nothing changes when nothing changed
            public string Owner; // who held it last time, so a change of hands can flash
            public int FlashUntil;
        }

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private readonly Dictionary<int, int> _hiddenGameBlips = new Dictionary<int, int>(); // game blip handle -> its display before
        private readonly Dictionary<string, KeyValuePair<string, Blip>> _turf = new Dictionary<string, KeyValuePair<string, Blip>>();
        private readonly HashSet<int> _deleted = new HashSet<int>(); // our own icons just deleted: the game still lists them until the next frame
        private readonly HashSet<string> _hiddenLogged = new HashSet<string>(); // fronts whose double is in the log already
        public bool ShowRivalFronts = true;
        public bool ShowForSaleFronts = true;

        /// <summary>Fronts with their icon on the map right now.</summary>
        public int Icons { get { int n = 0; foreach (Entry en in _entries.Values) if (en.Blip != null && en.Blip.Exists()) n++; return n; } }

        /// <summary>Flashes one front's map icon for ten seconds (the first-front introduction).</summary>
        public void Flash(string frontId)
        {
            Entry en;
            if (!_entries.TryGetValue(frontId, out en) || en.Blip == null || !en.Blip.Exists()) return;
            en.Blip.IsFlashing = true;
            en.FlashUntil = GTA.Game.GameTime + 10000;
        }

        public void Refresh(Empire empire, ContentDb content)
        {
            if (empire == null) return;
            AttackState attack = empire.State.Attack;
            foreach (FrontDef def in content.Fronts)
            {
                Entry en;
                if (!_entries.TryGetValue(def.Id, out en)) { en = new Entry(); _entries[def.Id] = en; }
                string owner = empire.OwnerOf(def.Id);
                string want = Want(empire, def, owner, attack);

                if (en.FlashUntil > 0 && GTA.Game.GameTime > en.FlashUntil && en.Blip != null && en.Blip.Exists() && !en.Shown.StartsWith("attack"))
                {
                    en.Blip.IsFlashing = false;
                    en.FlashUntil = 0;
                }
                bool changedHands = en.Owner != null && en.Owner != owner;
                en.Owner = owner;
                if (want == en.Shown && en.Blip != null && en.Blip.Exists()) continue;
                Remove(en);
                en.Shown = want;
                if (want == null) continue;

                var pos = new Vector3(def.Door.X, def.Door.Y, def.Door.Z);
                Blip b = GTA.World.CreateBlip(pos);
                // One of the game's own icons for this kind of business, solid so the owner's colour shows.
                b.Sprite = (BlipSprite)FrontsAndRivals.Spawn.WorkerRules.MapIcon(def.Id, owner == Owners.ForSale);
                b.Name = def.Name;
                b.IsShortRange = want.StartsWith("yours:") || want.StartsWith("crew:");
                bool route = want.EndsWith("+route");
                string kind = route ? want.Substring(0, want.Length - 6) : want;
                if (kind.StartsWith("yours:")) kind = "yours";
                switch (kind)
                {
                    case "yours": b.Color = (BlipColor)CrewColors.Get(empire.State.CrewColor ?? CrewColors.DefaultPlayer).Blip; b.Name = Lang.T("ui.blips.yours", "front", def.Name); break;
                    case "threat": b.Color = BlipColor.Yellow; b.IsFlashing = true; break;
                    case "attack":
                        b.Color = BlipColor.Red; b.IsFlashing = true;
                        en.Ring = GTA.World.CreateBlip(pos, 60f);
                        en.Ring.Color = BlipColor.Red;
                        en.Ring.Alpha = 90;
                        break;
                    case "forsale": b.Color = BlipColor.White; b.Name = Lang.T("ui.blips.forSale", "front", def.Name); break;
                    default:
                        CrewDef crew = content.Crew(owner);
                        b.Color = crew != null ? (BlipColor)crew.BlipColor : BlipColor.Grey;
                        b.Name = crew != null ? Lang.T("ui.blips.rival", "front", def.Name, "crew", crew.Name) : def.Name;
                        break;
                }
                // One legend row each instead of one per front: yours under the game's own "Owned Property" heading, the
                // rest under "Property". The game names those headings in every language; hovering still names the front.
                b.CategoryType = owner == Owners.Player ? BlipCategoryType.OwnedProperty : BlipCategoryType.Property;
                if (en.Ring != null) en.Ring.IsHiddenOnLegend = true; // the attack ring is part of the front's icon
                if (route) b.ShowRoute = true;
                b.Scale = owner == Owners.Player ? 0.9f : 0.8f;
                if (changedHands && !want.StartsWith("attack") && !want.StartsWith("threat"))
                {
                    // Changed hands (a turf move overnight, a raid, a claim): flash a few seconds so you notice.
                    b.IsFlashing = true;
                    en.FlashUntil = GTA.Game.GameTime + 10000;
                }
                en.Blip = b;
            }
            try { RefreshTurf(empire, content, attack); } catch (System.Exception ex) { FrontsAndRivals.Core.Log.Error("Turf map", ex); }
            _showsIcons = !empire.State.HideBlips;
            HideDoubles(content);
        }

        private bool _showsIcons;

        /// <summary>Four times a second: the game brings its own car wash icon back now and then (a new icon, or the hidden
        /// one shown again), so hiding it once isn't enough.</summary>
        public void HideDoubles(ContentDb content)
        {
            if (_entries.Count == 0) return; // no icons of ours on the map
            try { if (_showsIcons) HideGameDuplicates(content); else RestoreGameBlips(); } catch (System.Exception ex) { FrontsAndRivals.Core.Log.Error("Game blips", ex); }
        }

        /// <summary>Where the game has its own icon of the same kind at one of our fronts (its car wash icon at the Hands On
        /// Car Wash), that icon is hidden while the mod runs, so the map never shows the business twice. The game's
        /// service still works; its icon comes back when the mod stops (RestoreGameBlips).</summary>
        private void HideGameDuplicates(ContentDb content)
        {
            var ours = new HashSet<int>();
            foreach (Entry en in _entries.Values) if (en.Blip != null && en.Blip.Exists()) ours.Add(en.Blip.Handle);
            foreach (FrontDef def in content.Fronts)
            {
                if (!def.Door.IsSet) continue;
                int sprite = FrontsAndRivals.Spawn.WorkerRules.GameIcon(def.Id);
                int h = GTA.Native.Function.Call<int>(GTA.Native.Hash.GET_FIRST_BLIP_INFO_ID, sprite);
                int guard = 0;
                while (h != 0 && guard++ < 64)
                {
                    bool known = _hiddenGameBlips.ContainsKey(h);
                    if (!ours.Contains(h) && !_deleted.Contains(h) && (!known || GTA.Native.Function.Call<int>(GTA.Native.Hash.GET_BLIP_INFO_ID_DISPLAY, h) != 0))
                    {
                        Vector3 at = GTA.Native.Function.Call<Vector3>(GTA.Native.Hash.GET_BLIP_INFO_ID_COORD, h);
                        if (def.Door.DistanceTo(at.X, at.Y, at.Z) < DuplicateRange)
                        {
                            if (!known) _hiddenGameBlips[h] = GTA.Native.Function.Call<int>(GTA.Native.Hash.GET_BLIP_INFO_ID_DISPLAY, h);
                            GTA.Native.Function.Call(GTA.Native.Hash.SET_BLIP_DISPLAY, h, 0);
                            if (_hiddenLogged.Add(def.Id)) FrontsAndRivals.Core.Log.Write("Map: hid the game's own icon (sprite " + sprite + ") at " + def.Id + ", the front's icon shows it");
                        }
                    }
                    h = GTA.Native.Function.Call<int>(GTA.Native.Hash.GET_NEXT_BLIP_INFO_ID, sprite);
                }
            }
            _deleted.Clear();
        }

        private const float DuplicateRange = 60f;

        /// <summary>Puts back every game icon HideGameDuplicates hid.</summary>
        public void RestoreGameBlips()
        {
            foreach (KeyValuePair<int, int> kv in _hiddenGameBlips)
            {
                try { if (GTA.Native.Function.Call<bool>(GTA.Native.Hash.DOES_BLIP_EXIST, kv.Key)) GTA.Native.Function.Call(GTA.Native.Hash.SET_BLIP_DISPLAY, kv.Key, kv.Value); } catch { }
            }
            _hiddenGameBlips.Clear();
        }

        /// <summary>The turf map: each front's block shaded in its owner's colour on GTA's own map (a translucent radius
        /// blip, like the game's search areas), so fronts close together merge into one patch of territory. Bigger fronts
        /// hold more ground. A front under attack pulses. Office > Settings > Turf Map: pause map only (default), map and
        /// radar, or off. Redrawn only when something about a front changed.</summary>
        private void RefreshTurf(Empire empire, ContentDb content, AttackState attack)
        {
            string mode = empire.State.TurfMap ?? "map";
            foreach (FrontDef def in content.Fronts)
            {
                string owner = empire.OwnerOf(def.Id);
                bool show = def.Door.IsSet && mode != "off" && !empire.State.HideBlips && (owner == Owners.Player || Owners.IsCrew(owner));
                bool contested = attack != null && attack.Front == def.Id && attack.Phase != AttackPhase.Warning;
                string colourKey = owner == Owners.Player ? (empire.State.CrewColor ?? CrewColors.DefaultPlayer) : CrewColors.ForCrew(owner);
                string want = show ? owner + "|" + colourKey + "|" + mode + "|" + contested : null;
                KeyValuePair<string, Blip> cur;
                bool has = _turf.TryGetValue(def.Id, out cur);
                if (has && cur.Key == want && (want == null || (cur.Value != null && cur.Value.Exists()))) continue;
                if (has && cur.Value != null && cur.Value.Exists()) cur.Value.Delete();
                if (want == null) { _turf[def.Id] = new KeyValuePair<string, Blip>(null, null); continue; }
                float radius = def.Tier >= 2 ? 130f : def.Tier == 1 ? 110f : 90f;
                Blip turf = GTA.World.CreateBlip(new Vector3(def.Door.X, def.Door.Y, def.Door.Z), radius);
                CrewDef crew = owner == Owners.Player ? null : content.Crew(owner);
                turf.Color = owner == Owners.Player ? (BlipColor)CrewColors.Get(colourKey).Blip : (crew != null ? (BlipColor)crew.BlipColor : BlipColor.Grey);
                turf.Alpha = 80;
                turf.DisplayType = mode == "radar" ? BlipDisplayType.BothMapNoSelectable : BlipDisplayType.MainMapSelectable;
                turf.IsHiddenOnLegend = true;
                turf.Name = (owner == Owners.Player ? Lang.T("ui.blips.turfYours") : (crew != null ? Lang.T("ui.blips.turfCrew", "crew", crew.Name) : Lang.T("ui.blips.turf")));
                turf.Priority = 0; // under the front icons
                if (contested) turf.IsFlashing = true;
                _turf[def.Id] = new KeyValuePair<string, Blip>(want, turf);
            }
        }

        /// <summary>For the Full Test: what's wrong with a crew's icons and turf on the map, or null.</summary>
        public string ColourTrouble(Empire empire, string crewId, int blip)
        {
            int icons = 0;
            foreach (KeyValuePair<string, Entry> kv in _entries)
            {
                if (empire.OwnerOf(kv.Key) != crewId || kv.Value.Blip == null || !kv.Value.Blip.Exists()) continue;
                icons++;
                if ((int)kv.Value.Blip.Color != blip) return "the icon of " + kv.Key + " has colour " + (int)kv.Value.Blip.Color + ", not " + blip;
            }
            foreach (KeyValuePair<string, KeyValuePair<string, Blip>> kv in _turf)
                if (empire.OwnerOf(kv.Key) == crewId && kv.Value.Value != null && kv.Value.Value.Exists() && (int)kv.Value.Value.Color != blip) return "the turf of " + kv.Key + " has colour " + (int)kv.Value.Value.Color + ", not " + blip;
            return icons > 0 || empire.State.HideBlips ? null : "no icons on the map";
        }

        private string Want(Empire empire, FrontDef def, string owner, AttackState attack)
        {
            if (!def.Door.IsSet) return null;
            if (owner == Owners.Player)
            {
                if (empire.State.HideBlips) return null;
                if (attack != null && attack.Front == def.Id && (attack.Warned || attack.Phase != AttackPhase.Warning))
                    return (attack.Phase == AttackPhase.Warning ? "threat" : "attack") + (empire.State.RouteOff ? "" : "+route");
                return "yours:" + (empire.State.CrewColor ?? CrewColors.DefaultPlayer);
            }
            if (empire.State.HideBlips) return null;
            if (owner == Owners.ForSale) return ShowForSaleFronts ? "forsale" : null;
            if (!ShowRivalFronts) return null;
            return "crew:" + owner + ":" + CrewColors.ForCrew(owner);
        }

        private void Remove(Entry en)
        {
            if (en.Blip != null) _deleted.Add(en.Blip.Handle);
            if (en.Blip != null && en.Blip.Exists()) en.Blip.Delete();
            if (en.Ring != null && en.Ring.Exists()) en.Ring.Delete();
            en.Blip = null;
            en.Ring = null;
            en.Shown = null;
        }

        public void DeleteAll()
        {
            foreach (Entry en in _entries.Values)
            {
                try { Remove(en); } catch { }
            }
            _entries.Clear();
            foreach (KeyValuePair<string, Blip> t in _turf.Values)
            {
                try { if (t.Value != null && t.Value.Exists()) t.Value.Delete(); } catch { }
            }
            _turf.Clear();
        }
    }
}
