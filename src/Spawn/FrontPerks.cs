// Fronts & Rivals: front perks in the world (pure rules in Rules.PerkRules).
// Runs on a 500 ms Scheduler job while the pause gate is open (free roam only: pauses during missions and GTA's own car wash).
//   - Car wash (carwash_handson): free wash when stopped in the bay
//   - Auto shop (autoshop_atomic): free repair + wash when stopped
//   - Shops, liquor stores, diners, cafes, markets (13 fronts): top up health on foot at the door
//   - Cold storage and factories (3 fronts): top up held firearm ammo on foot at the door
using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using FrontsAndRivals.UI;

namespace FrontsAndRivals.Spawn
{
    public sealed class FrontPerks
    {
        private readonly ContentDb _content;
        private readonly Config _config;
        private readonly Func<Empire> _empire;
        private readonly Func<string> _liveFrontId;
        private readonly Dictionary<string, int> _lastUsed = new Dictionary<string, int>(); // front id -> Game.GameTime (not saved)

        public FrontPerks(ContentDb content, Config config, Func<Empire> empire, Func<string> liveFrontId)
        {
            _content = content;
            _config = config;
            _empire = empire;
            _liveFrontId = liveFrontId;
        }

        public void Reset() { _lastUsed.Clear(); }

        /// <summary>Every 500 ms with the pause gate open.</summary>
        public void Update()
        {
            Empire e = _empire();
            if (e == null) return;
            if (!PerkRules.Enabled(_config.FrontPerks, e.State.FrontPerksOff)) return;
            Player player = Game.Player;
            Ped me = player != null ? player.Character : null;
            if (me == null || !me.Exists() || me.IsDead) return;
            int wanted = player.WantedLevel;
            if (wanted > 0) return;

            int now = Game.GameTime;
            Vector3 pos = me.Position;
            AttackState a = e.State.Attack;
            string liveId = _liveFrontId != null ? _liveFrontId() : null;

            foreach (FrontDef def in _content.Fronts)
            {
                if (!def.Door.IsSet) continue;
                float dist = def.Door.DistanceTo(pos.X, pos.Y, pos.Z);
                if (dist > PerkRules.BayRange) continue; // cheap distance gate before kind/ownership checks
                PerkKind kind = PerkRules.ForFront(def.Id);
                if (kind == PerkKind.None || dist > PerkRules.RangeFor(kind)) continue;
                if (!e.PlayerOwns(def.Id)) continue;

                bool underAttack = (a != null && a.Front == def.Id && a.Phase != AttackPhase.Warning)
                                   || liveId == def.Id;
                int last;
                bool hasUsed = _lastUsed.TryGetValue(def.Id, out last);
                bool cooling = PerkRules.OnCooldown(now, last, hasUsed);
                if (!PerkRules.CanTrigger(kind, true, true, underAttack, wanted, cooling)) continue;

                if (Apply(kind, def, me, now)) return;
            }
        }

        private bool Apply(PerkKind kind, FrontDef def, Ped me, int now)
        {
            switch (kind)
            {
                case PerkKind.Wash:
                {
                    Vehicle v = me.IsInVehicle() ? me.CurrentVehicle : null;
                    if (v == null || !v.Exists() || v.IsDead || !PerkRules.NeedsWash(true, v.IsStopped, v.DirtLevel)) return false;
                    v.Wash();
                    v.DirtLevel = 0f;
                    _lastUsed[def.Id] = now;
                    Sounds.Play(Cue.Perk);
                    FrontsAndRivals.UI.OnScreen.Feed(Lang.T("perk.wash", "front", FrontsAndRivals.Data.Paint.Front(def)));
                    Log.Write("Perks: washed vehicle at " + def.Id);
                    return true;
                }
                case PerkKind.RepairAndWash:
                {
                    Vehicle v = me.IsInVehicle() ? me.CurrentVehicle : null;
                    if (v == null || !v.Exists() || v.IsDead || !PerkRules.NeedsRepairOrWash(true, v.IsStopped, v.BodyHealth, v.EngineHealth, v.DirtLevel)) return false;
                    v.Repair();
                    v.Wash();
                    v.DirtLevel = 0f;
                    _lastUsed[def.Id] = now;
                    Sounds.Play(Cue.Perk);
                    FrontsAndRivals.UI.OnScreen.Feed(Lang.T("perk.repair", "front", FrontsAndRivals.Data.Paint.Front(def)));
                    Log.Write("Perks: repaired and washed vehicle at " + def.Id);
                    return true;
                }
                case PerkKind.Health:
                {
                    if (!PerkRules.NeedsHealth(me.IsOnFoot, me.Health, me.MaxHealth)) return false;
                    me.Health = me.MaxHealth;
                    _lastUsed[def.Id] = now;
                    Sounds.Play(Cue.Perk);
                    FrontsAndRivals.UI.OnScreen.Feed(Lang.T("perk.health", "front", FrontsAndRivals.Data.Paint.Front(def)));
                    Log.Write("Perks: topped up health at " + def.Id);
                    return true;
                }
                case PerkKind.Ammo:
                {
                    GTA.Weapon w = me.Weapons != null ? me.Weapons.Current : null;
                    bool firearm = w != null && w.IsPresent && IsFirearm(w.Group);
                    if (!PerkRules.NeedsAmmo(me.IsOnFoot, firearm, firearm ? w.Ammo : 0, firearm ? w.MaxAmmo : 0)) return false;
                    w.Ammo = w.MaxAmmo;
                    _lastUsed[def.Id] = now;
                    Sounds.Play(Cue.Perk);
                    FrontsAndRivals.UI.OnScreen.Feed(Lang.T("perk.ammo", "front", FrontsAndRivals.Data.Paint.Front(def)));
                    Log.Write("Perks: topped up ammo (" + w.Hash + ") at " + def.Id);
                    return true;
                }
                default: return false;
            }
        }

        private static bool IsFirearm(WeaponGroup g)
        {
            // Small arms and rifles only; excludes Heavy (RPG, Homing Launcher, Grenade Launcher, Minigun, Railgun).
            return g == WeaponGroup.Pistol || g == WeaponGroup.SMG || g == WeaponGroup.Shotgun
                || g == WeaponGroup.AssaultRifle || g == WeaponGroup.MG || g == WeaponGroup.Sniper;
        }
    }
}
