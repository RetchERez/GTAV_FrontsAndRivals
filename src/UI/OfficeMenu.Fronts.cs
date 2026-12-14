// Fronts & Rivals: Office menu — Fronts list, front detail page, posts, quick actions, raids and upgrades.
using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using LemonUI.Menus;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;

namespace FrontsAndRivals.UI
{
    public sealed partial class OfficeMenu
    {
        private void ListFronts(Empire e)
        {
            SetTitles(_list, Lang.T("office.fronts.title"), Lang.T("office.fronts.subtitle", "n", e.OwnedCount(), "total", _content.Fronts.Count));
            var ordered = new List<FrontDef>(_content.Fronts);
            ordered.Sort((x, y) =>
            {
                int c = OwnerRank(e.OwnerOf(x.Id)).CompareTo(OwnerRank(e.OwnerOf(y.Id)));
                return c != 0 ? c : string.Compare(x.Area + x.Name, y.Area + y.Name, StringComparison.Ordinal);
            });
            foreach (FrontDef def in ordered)
            {
                string owner = e.OwnerOf(def.Id);
                AttackState atk = e.State.Attack;
                string badge = owner == Owners.Player
                    ? (atk != null && atk.Front == def.Id ? Lang.T("office.fronts.underAttack") : OwnerColored(owner) + "  " + GuardsAt(e, def) + "/" + def.Capacity)
                    : OwnerColored(owner);
                NativeItem row = Row(Paint.Place(def.Name), Lang.T("office.fronts.rowDesc", "area", Paint.Place(def.Area), "owner", OwnerLabel(owner), "cash", Money(e.BaseIncome(def))), badge);
                AddListRow(row, def, true);
            }
        }

        private static int OwnerRank(string owner)
        {
            switch (owner)
            {
                case Owners.Player: return 0;
                case Owners.ForSale: return 1;
                case Owners.CrownKings: return 2;
                case Owners.Ironside: return 3;
                default: return 4;
            }
        }

        private static int GuardsAt(Empire e, FrontDef def)
        {
            int n = 0;
            for (int p = 0; p < FrontDef.MaxPosts; p++) if (e.AtPost(def.Id, p) != null) n++;
            return n;
        }

        /// <param name="defense">Negative: a rival's front, where the number isn't known, so only the income bar shows.</param>
        private static NativeStatsPanel FrontBars(double defense, int income)
        {
            if (defense < 0) return new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.income"), Bar(income, 3000)));
            return new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.defense"), Bar(defense, 300)), new NativeStatsInfo(Lang.T("office.stat.income"), Bar(income, 3000)));
        }

        private static NativeItem PerkRow(PerkKind kind)
        {
            string key;
            switch (kind)
            {
                case PerkKind.Wash: key = "wash"; break;
                case PerkKind.RepairAndWash: key = "repair"; break;
                case PerkKind.Health: key = "health"; break;
                case PerkKind.Ammo: key = "ammo"; break;
                default: return null;
            }
            return Info(Lang.T("office.front.perk.title"), Lang.T("office.front.perk." + key + ".desc"), Lang.T("office.front.perk." + key + ".badge"));
        }

        private void DetailFront(Empire e, FrontDef def)
        {
            string owner = e.OwnerOf(def.Id);
            double defense = owner == Owners.Player ? e.Defense(def.Id, Hour()) : 0;
            SetTitles(_detail, def.ShortName, (def.Name + " · " + def.Area + " · " + OwnerLabel(owner)).ToUpperInvariant());

            string pays;
            int tonight = e.BaseIncome(def);
            if (owner == Owners.Player)
            {
                FrontState fsHeld = e.Find(def.Id);
                int days = Math.Max(0, e.State.Day - fsHeld.HeldSinceDay);
                tonight = e.FrontIncome(def.Id);
                int est = (int)Math.Round((Economy.EstablishedFactor(days) - 1) * 100), net = (int)Math.Round((Economy.NetworkFactor(e.OwnedCount()) - 1) * 100);
                pays = Lang.Plural("office.front.paysHeld", days, "tonight", Money(tonight), "base", Money(e.BaseIncome(def)), "est", est, "net", net);
            }
            else pays = Lang.T("office.front.paysStart", "cash", Money(e.BaseIncome(def)));
            string rating = owner == Owners.Player ? DefenseWord(e, def, defense) : "";
            NativeItem header = Info(owner == Owners.Player ? Lang.T("office.front.defense", "rating", rating) : Lang.T("office.front.pays"), (owner == Owners.Player ? Lang.T("office.front.defenseHow") + " " : "") + pays, Lang.T("office.perDay", "cash", Money(tonight)));
            header.Panel = FrontBars(owner == Owners.Player ? defense : -1, Economy.BaseIncome(def));
            _detail.Add(header);

            if (PerkRules.Enabled(_config.FrontPerks, e.State.FrontPerksOff))
            {
                NativeItem perkRow = PerkRow(PerkRules.ForFront(def.Id));
                if (perkRow != null) _detail.Add(perkRow);
            }

            if (owner == Owners.Player)
            {
                FrontState fsHist = e.Find(def.Id);
                if (fsHist != null && fsHist.LastAttackCrew != null && fsHist.LastAttackDay >= fsHist.HeldSinceDay) // older saves have no record (crew null), never a made-up attack
                {
                    CrewDef by = _content.Crew(fsHist.LastAttackCrew);
                    int ago = e.State.Day - fsHist.LastAttackDay;
                    string when = ago <= 0 ? Lang.T("office.lastAttack.today") : ago == 1 ? Lang.T("office.lastAttack.yesterday") : Lang.Plural("office.lastAttack.daysAgo", ago);
                    string crewName = by != null ? by.Tagged : Lang.T("office.lastAttack.aCrew");
                    NativeItem last = Info(Lang.T("office.lastAttack.title"), fsHist.LastAttackHeld ? Lang.T("office.lastAttack.heldDesc", "crew", crewName, "when", Lang.Lower(when))
                        : Lang.T("office.lastAttack.lostDesc", "crew", crewName, "when", Lang.Lower(when)), fsHist.LastAttackHeld ? Lang.T("office.lastAttack.heldBadge", "when", when) : when);
                    _detail.Add(last);
                }
                else _detail.Add(Info(Lang.T("office.lastAttack.title"), Lang.T("office.lastAttack.noneDesc"), Lang.T("office.lastAttack.noneBadge")));
                AddQuickActions(e, def);
                for (int post = 0; post < def.Capacity; post++) _detail.Add(PostRow(e, def, post));
            }
            else
            {
                int need = Economy.TrustNeeded(def.Tier);
                bool dug = Rules.Attacks.DugIn(e.State, e.Find(def.Id));
                NativeItem held = Row(Lang.T("office.front.heldBy", "crew", OwnerLabel(owner)), dug ? Lang.T("office.front.dugIn")
                    : e.Trusted(def) ? Lang.T("office.front.clearThem")
                    : Lang.T("office.front.tooBig", "need", need, "n", e.OwnedCount()), e.Trusted(def) ? "" : Lang.T("office.front.holdBadge", "need", need));
                held.Enabled = false;
                _detail.Add(held);
                CrewState holder = Rules.Nemesis.Crew(e.State, owner);
                if (holder != null && holder.Boss != null && Rules.Nemesis.BossFront(e.State, _content, owner) == def.Id)
                {
                    NativeItem bossRow = Row(Lang.T("office.front.boss.title"), Lang.T("office.front.boss.desc", "boss", holder.Boss.DisplayName, "crew", OwnerLabel(owner)), "");
                    bossRow.Enabled = false;
                    _detail.Add(bossRow);
                }
                if (_config.Raids) AddRaidRow(e, def);
            }

            if (owner == Owners.Player) AddUpgrades(e, def);

            NativeItem waypoint = Row(Lang.T("office.front.waypoint.title"), Lang.T("office.front.waypoint.desc"), "");
            waypoint.Activated += (s, a) => Safe("waypoint", () =>
            {
                GTA.World.WaypointPosition = new Vector3(def.Door.X, def.Door.Y, def.Door.Z);
                OnScreen.Feed(Lang.T("office.front.waypoint.set", "front", Paint.FrontFull(def)));
            });
            waypoint.Enabled = def.Door.IsSet;
            _detail.Add(waypoint);
        }

        /// <summary>One row per post. Left/right steps through: Empty, then every guard who is free or already here,
        /// in hire order, so the order never jumps around.</summary>
        private NativeItem PostRow(Empire e, FrontDef def, int post)
        {
            GuardState current = e.AtPost(def.Id, post);
            var choices = new List<GuardState> { null };
            foreach (GuardState g in e.State.Guards)
            {
                if (g.Status == GuardStatus.Dead) continue;
                if (!g.IsPosted || g == current) choices.Add(g);
            }
            string[] labels = new string[choices.Count];
            int selected = 0;
            for (int i = 0; i < choices.Count; i++)
            {
                GuardState g = choices[i];
                labels[i] = g == null ? Lang.T("office.post.empty") : g.Status == GuardStatus.Injured ? Lang.T("office.post.hurt", "name", Short(g)) : Short(g);
                if (g != null && g == current) selected = i;
            }
            var item = new NativeListItem<string>(Lang.T("office.post.title", "n", post + 1),
                Lang.T("office.post.desc"), labels);
            item.SelectedIndex = selected;
            item.ItemChanged += (s, a) => Safe("assign", () =>
            {
                GuardState pick = choices[item.SelectedIndex];
                GuardState now = e.AtPost(def.Id, post);
                if (pick == null) { if (now != null) e.SendToReserve(now); }
                else e.Assign(pick, def.Id, post);
                Changed(true);
            });
            return item;
        }

        /// <summary>Send a crew: your strongest guards try to take this rival front without you.</summary>
        private void AddRaidRow(Empire e, FrontDef def)
        {
            RaidState current = e.State.Raid;
            if (current != null && current.Front == def.Id)
            {
                _detail.Add(Info(Lang.T("office.raid.underWay.title"), Lang.T("office.raid.underWay.desc", "front", Paint.Front(def), "odds", (int)Math.Round(current.Odds * 100)), Lang.T("office.raid.underWay.badge")));
                NativeItem back = Row(Lang.T("office.raid.callBack.title"), Lang.T("office.raid.callBack.desc"), "");
                back.Activated += (s, a) => Safe("call back", () =>
                {
                    e.CancelRaid();
                    OnScreen.Feed(Lang.T("office.raid.calledOff", "front", Paint.Front(def)));
                    Changed(true);
                });
                _detail.Add(back);
                return;
            }
            string blocked = e.RaidBlocked(def);
            List<GuardState> team = e.RaidTeam();
            var names = new List<string>();
            foreach (GuardState g in team) names.Add(Paint.Guard(g.ShortName));
            int odds = blocked == null ? (int)Math.Round(e.RaidOdds(def, Hour()) * 100) : 0;
            CrewDef holder = _content.Crew(e.OwnerOf(def.Id));
            string shortNote = blocked == null && e.ShortHanded(def) ? " " + Lang.T("office.raid.shortHanded", "crew", holder != null ? holder.Tagged : Lang.T("office.raid.theCrew")) : "";
            string advice = odds < (int)(Rules.Raids.LongShot * 100) ? " " + Lang.T("office.raid.longShot") : "";
            NativeItem raid = Row(Lang.T("office.raid.send.title"), blocked ?? Lang.T("office.raid.send.desc", "names", string.Join(Lang.T("list.sep"), names.ToArray()), "odds", odds, "advice", advice, "short", shortNote),
                blocked == null ? Lang.T("office.raid.oddsBadge", "odds", odds) : "");
            raid.Enabled = blocked == null;
            raid.Activated += (s, a) => Safe("raid", () =>
            {
                if (StartRaid == null || !StartRaid(def)) return;
                Sounds.Play(Cue.Purchase);
                OnScreen.Feed(Lang.T("office.raid.sent", "front", Paint.Front(def)));
                Changed(true);
            });
            _detail.Add(raid);
        }

        /// <summary>One click instead of four: fill every empty post, or give everyone here their next gun.</summary>
        private void AddQuickActions(Empire e, FrontDef def)
        {
            int empty = e.EmptyPosts(def.Id), free = e.FreeGuards().Count;
            NativeItem fill = Row(Lang.T("office.fill.title"), empty == 0 ? Lang.T("office.fill.covered")
                : free == 0 ? Lang.T("office.fill.nobody")
                : Lang.Plural("office.fill.desc", empty, "free", free),
                empty > 0 ? Lang.T("office.fill.emptyBadge", "n", empty) : Lang.T("office.fill.full"));
            fill.Enabled = empty > 0 && free > 0;
            fill.Activated += (s, a) => Safe("fill", () =>
            {
                int n = e.FillPosts(def.Id);
                if (n > 0) { Sounds.Play(Cue.Purchase); OnScreen.Feed(Lang.Plural("office.fill.done", n, "front", Paint.Front(def))); }
                Changed(true);
            });
            _detail.Add(fill);

            int cost = e.ArmFrontPrice(def.Id);
            NativeItem arm = Row(Lang.T("office.arm.title"), cost > 0 ? Lang.T("office.arm.desc")
                : Lang.T("office.arm.none"),
                cost > 0 ? Money(cost) : "");
            arm.Enabled = cost > 0;
            arm.Activated += (s, a) => Safe("arm", () =>
            {
                int total = e.ArmFrontPrice(def.Id);
                if (total <= 0) return;
                if (Game.Player.Money < total) { OnScreen.Feed(Lang.T("office.arm.needCash", "cash", Paint.Cash(Money(total)), "front", Paint.Front(def))); return; }
                Game.Player.Money -= total;
                int n = e.ArmFront(def.Id);
                Sounds.Play(Cue.Purchase);
                OnScreen.Feed(Lang.Plural("office.arm.done", n, "front", Paint.Front(def), "cash", Paint.Cash(Money(total))));
                Changed(true);
            });
            _detail.Add(arm);

            int vests = e.VestFrontPrice(def.Id);
            NativeItem vest = Row(Lang.T("office.vest.title"), vests > 0 ? Lang.T("office.vest.desc", "cash", Money(Economy.VestPrice))
                : Lang.T("office.vest.none"), vests > 0 ? Money(vests) : "");
            vest.Enabled = vests > 0;
            vest.Activated += (s, a) => Safe("vests", () =>
            {
                int total = e.VestFrontPrice(def.Id);
                if (total <= 0) return;
                if (Game.Player.Money < total) { OnScreen.Feed(Lang.T("office.vest.needCash", "cash", Paint.Cash(Money(total)), "front", Paint.Front(def))); return; }
                Game.Player.Money -= total;
                int n = e.VestFront(def.Id);
                Sounds.Play(Cue.Purchase);
                OnScreen.Feed(Lang.Plural("office.vest.done", n, "front", Paint.Front(def)));
                Changed(true);
            });
            _detail.Add(vest);
        }

        private void AddUpgrades(Empire e, FrontDef def)
        {
            FrontState fs = e.Find(def.Id);
            if (fs == null) return;
            var owned = new List<string>();
            if (fs.Cameras) owned.Add(UpgradeLabel("Cameras"));
            if (fs.Doors) owned.Add(UpgradeLabel("Reinforced Doors"));
            if (fs.Floodlights) owned.Add(UpgradeLabel("Floodlights"));
            if (fs.Armory) owned.Add(UpgradeLabel("Armory"));
            if (owned.Count > 0)
            {
                NativeItem have = Info(Lang.T("office.upgrades.title"), Lang.T("office.upgrades.installed", "list", string.Join(Lang.T("list.sep"), owned.ToArray())),
                    Lang.T("office.ofTotal", "n", owned.Count, "total", Math.Max(owned.Count, Economy.UpgradeSlots(def.Tier))));
                have.Enabled = false;
                _detail.Add(have);
            }
            int t = def.Tier;
            AddUpgrade(fs, t, "Cameras", Economy.UpgradePrice(15000, t), Lang.T("office.upgrade.cameras.effect"), fs.Cameras, () => fs.Cameras = true);
            AddUpgrade(fs, t, "Reinforced Doors", Economy.UpgradePrice(20000, t), Lang.T("office.upgrade.doors.effect"), fs.Doors, () => fs.Doors = true);
            AddUpgrade(fs, t, "Floodlights", Economy.UpgradePrice(10000, t), Lang.T("office.upgrade.floodlights.effect"), fs.Floodlights, () => fs.Floodlights = true);
            AddUpgrade(fs, t, "Armory", Economy.UpgradePrice(30000, t), Lang.T("office.upgrade.armory.effect"), fs.Armory, () => fs.Armory = true);
        }

        /// <summary>The shown name of an upgrade; the English name stays its id (Economy.CanInstall, the log).</summary>
        private static string UpgradeLabel(string name)
        {
            switch (name)
            {
                case "Cameras": return Lang.T("office.upgrade.cameras");
                case "Reinforced Doors": return Lang.T("office.upgrade.doors");
                case "Floodlights": return Lang.T("office.upgrade.floodlights");
                case "Armory": return Lang.T("office.upgrade.armory");
                default: return name;
            }
        }

        private void AddUpgrade(FrontState fs, int tier, string name, int price, string effect, bool owned, Action install)
        {
            if (owned) return; // listed together on the Upgrades line
            if (!Economy.CanInstall(name, tier)) return; // too small a place for it
            NativeItem row = Row(UpgradeLabel(name), Lang.T("office.upgrade.permanent", "effect", effect), Money(price));
            row.Activated += (s, a) => Safe("upgrade", () =>
            {
                if (Game.Player.Money < price) { OnScreen.Feed(Lang.T("office.upgrade.needCash", "cash", Paint.Cash(Money(price)), "upgrade", Lang.Lower(UpgradeLabel(name)))); return; }
                Game.Player.Money -= price;
                Sounds.Play(Cue.Purchase);
                install();
                Log.Write("Office: bought " + name + " at " + fs.Id);
                Changed(true);
            });
            _detail.Add(row);
        }
    }
}
