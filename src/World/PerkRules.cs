// Fronts & Rivals: pure rules for front perks. Small, no-chore rewards for owning fronts:
// wash at the car wash, repair + wash at the auto shop, health top-up at food/liquor/shops, ammo top-up at depots/factories.
// No money perks, so balance stays untouched. Pure: no game calls, unit-tested.
using System;
using FrontsAndRivals.Spawn;

namespace FrontsAndRivals.Rules
{
    public enum PerkKind { None, Wash, RepairAndWash, Health, Ammo }

    public static class PerkRules
    {
        public const int CooldownMs = 5 * 60000; // 5 real minutes per front (not saved)
        public const float DoorRange = 10f;      // on-foot health / ammo at the front's door
        public const float BayRange = 10f;       // stopped in the bay / driveway for wash or repair
        public const float DirtyThreshold = 3f;   // of GTA's 15: properly dirty, not dusty
        public const double HurtShare = 0.15;    // of your health gone before they patch you up
        public const double LowAmmoShare = 0.75; // below this much of a full load they top it up

        /// <summary>Which perk a front grants, decided from its id prefix (WorkerRules.Kind).</summary>
        public static PerkKind ForFront(string frontId)
        {
            switch (WorkerRules.Kind(frontId))
            {
                case "carwash": return PerkKind.Wash;
                case "autoshop": return PerkKind.RepairAndWash;
                case "liquor":
                case "shop":
                case "market":
                case "mall":
                case "plaza":
                case "cafe":
                case "diner":
                case "restaurant":
                case "noodles": return PerkKind.Health;
                case "depot":
                case "factory": return PerkKind.Ammo;
                default: return PerkKind.None; // bars, lounge, clubs, motels, jewellery
            }
        }

        public static float RangeFor(PerkKind kind)
        {
            return kind == PerkKind.Wash || kind == PerkKind.RepairAndWash ? BayRange : DoorRange;
        }

        /// <summary>Are front perks on? INI must allow them and the Office switch must not have turned them off.</summary>
        public static bool Enabled(bool iniFrontPerks, bool officeFrontPerksOff)
        {
            return iniFrontPerks && !officeFrontPerksOff;
        }

        public static bool OnCooldown(int nowMs, int lastUsedMs, bool hasUsed)
        {
            return hasUsed && nowMs >= lastUsedMs && (nowMs - lastUsedMs) < CooldownMs;
        }

        public static bool CanTrigger(PerkKind kind, bool enabled, bool owned, bool underAttack, int wantedLevel, bool onCooldown)
        {
            return kind != PerkKind.None && enabled && owned && !underAttack && wantedLevel == 0 && !onCooldown;
        }

        public static bool NeedsWash(bool inVehicle, bool stopped, float dirtLevel)
        {
            return inVehicle && stopped && dirtLevel > DirtyThreshold;
        }

        public static bool NeedsRepairOrWash(bool inVehicle, bool stopped, float bodyHealth, float engineHealth, float dirtLevel)
        {
            return inVehicle && stopped && (bodyHealth < 950f || engineHealth < 950f || dirtLevel > DirtyThreshold);
        }

        public static bool NeedsHealth(bool onFoot, int health, int maxHealth)
        {
            // GTA counts health from 100 (dead) up, so your real health is what's above that.
            int full = maxHealth > 100 ? maxHealth - 100 : maxHealth;
            return onFoot && maxHealth > 0 && health > 0 && maxHealth - health >= full * HurtShare;
        }

        /// <summary>Top up the firearm in your hands; skips unarmed, melee, thrown explosives, jerry can and other non-firearms.</summary>
        public static bool NeedsAmmo(bool onFoot, bool firearm, int ammo, int maxAmmo)
        {
            return onFoot && firearm && maxAmmo > 1 && ammo >= 0 && ammo < maxAmmo * LowAmmoShare;
        }
    }
}
