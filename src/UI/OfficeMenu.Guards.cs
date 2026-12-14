// Fronts & Rivals: Office menu — Guards (sorted by duty), Hire/Recruits, and Rivals.
using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using LemonUI.Menus;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using Weapon = FrontsAndRivals.Rules.Weapon;

namespace FrontsAndRivals.UI
{
    public sealed partial class OfficeMenu
    {
        private void ListGuards(Empire e)
        {
            SetTitles(_list, Lang.T("office.guards.title"), Lang.T("office.guards.subtitle"));
            if (CallCrew != null && e.OwnedCount() > 0)
            {
                // Call stays the first row while they're out, so pressing it twice never sends them home by mistake.
                bool used = e.State.LastCrewCallDay == e.State.Day || (CrewOut != null && CrewOut());
                NativeItem call = Row(Lang.T("office.crewCall.title"), Lang.T("office.crewCall.desc", "n", FrontsAndRivals.Spawn.EscortRules.CallSize),
                    used ? Lang.T("office.crewCall.usedBadge") : Lang.T("office.crewCall.readyBadge"));
                call.Activated += (s, a) => Safe("crew call", () =>
                {
                    string why = CallCrew();
                    OnScreen.Feed(why == null ? Lang.T("office.crewCall.onTheWay") : Lang.T(why));
                    if (why == null) { Sounds.Play(Cue.Purchase); Changed(true); }
                });
                AddListRow(call, null, false);
                if (DismissCrew != null && CrewOut != null && CrewOut())
                {
                    NativeItem dismiss = Row(Lang.T("office.crewCall.dismiss.title"), Lang.T("office.crewCall.dismiss.desc"), Lang.T("office.crewCall.dismiss.badge"));
                    dismiss.Activated += (s, a) => Safe("crew dismiss", () =>
                    {
                        if (!DismissCrew()) { _rebuild = true; return; } // gone already: the row goes too
                        OnScreen.Feed(Lang.T("office.crewCall.dismiss.done"));
                        Sounds.Play(Cue.Perk);
                        Changed(true);
                    });
                    AddListRow(dismiss, null, false);
                }
            }

            // Group living guards for quick management: Bodyguards -> Reserve (free) -> Posted (by front) -> Injured.
            var alive = new List<GuardState>();
            var dead = new List<GuardState>();
            foreach (GuardState g in e.State.Guards)
            {
                if (g.Status == GuardStatus.Dead) dead.Add(g);
                else alive.Add(g);
            }
            alive.Sort((a, b) => CompareGuards(e, a, b));

            foreach (GuardState g in alive)
            {
                NativeItem row = Row(g.FullName,
                    Lang.T("office.guards.rowDesc", "rank", Economy.RankName((Rank)g.Rank), "trait", Economy.TraitName((Trait)g.Trait), "weapon", Economy.WeaponName((Weapon)g.Weapon), "skills", Stats.Overall(g)),
                    PostLabel(g));
                AddListRow(row, g, true);
            }
            if (alive.Count == 0)
            {
                NativeItem none = Row(Lang.T("office.guards.none.title"), Lang.T("office.guards.none.desc"), "");
                none.Enabled = false;
                AddListRow(none, null, false);
            }
            // Only the latest few, so the list doesn't keep growing; the Overview has the full count.
            dead.Sort((a, b) => a.FellDay != b.FellDay ? b.FellDay.CompareTo(a.FellDay) : b.Id.CompareTo(a.Id));
            if (dead.Count > FallenShown) dead.RemoveRange(FallenShown, dead.Count - FallenShown);
            foreach (GuardState g in dead)
            {
                NativeItem row = Row(g.FullName, Lang.T("office.guards.fellAt", "place", Paint.Within(g.FellAt) ?? Lang.T("office.guards.aFront"), "rank", Economy.RankName((Rank)g.Rank)), Lang.T("office.guards.fallen"));
                row.Enabled = false;
                AddListRow(row, null, false);
            }
        }

        private const int FallenShown = 5;

        private int GuardSortGroup(Empire e, GuardState g)
        {
            if (g.Status == GuardStatus.Injured) return 3;
            if (g.Escort) return 0;
            if (!g.IsPosted && !e.Away(g)) return 1; // free reserve
            return 2; // posted or out on a raid / crew call
        }

        private int CompareGuards(Empire e, GuardState a, GuardState b)
        {
            int ga = GuardSortGroup(e, a), gb = GuardSortGroup(e, b);
            if (ga != gb) return ga.CompareTo(gb);
            if (ga == 2)
            {
                FrontDef fa = a.Front != null ? _content.Front(a.Front) : null;
                FrontDef fb = b.Front != null ? _content.Front(b.Front) : null;
                string na = fa != null ? fa.ShortName : (a.Front ?? "");
                string nb = fb != null ? fb.ShortName : (b.Front ?? "");
                int fc = string.Compare(na, nb, StringComparison.Ordinal);
                if (fc != 0) return fc;
                if (a.Post != b.Post) return a.Post.CompareTo(b.Post);
            }
            if (a.Rank != b.Rank) return b.Rank.CompareTo(a.Rank);
            return a.Id.CompareTo(b.Id);
        }

        private void ListRecruits(Empire e)
        {
            SetTitles(_list, Lang.T("office.hire.title"), Lang.T("office.hire.subtitle"));
            if (e.State.Offers.Count == 0)
            {
                NativeItem none = Row(Lang.T("office.hire.none.title"), Lang.T("office.hire.none.desc"), "");
                none.Enabled = false;
                AddListRow(none, null, false);
                return;
            }
            foreach (GuardState offer in e.State.Offers)
            {
                Trait t = (Trait)offer.Trait;
                string desc = Lang.T("office.hire.rowDesc", "trait", Economy.TraitName(t), "effect", Economy.TraitEffect(t));
                if (!string.IsNullOrEmpty(offer.FromCrew))
                {
                    CrewDef from = _content.Crew(offer.FromCrew);
                    desc = Lang.T("office.turncoat.from", "crew", from != null ? from.Tagged : offer.FromCrew) + " " + desc;
                }
                NativeItem row = Row(offer.FullName, desc, Money(e.OfferPrice(offer)));
                AddListRow(row, offer, true);
            }
        }

        /// <summary>Shooting, Strength, Stamina and Stealth as bars, like the player's Skills screen.</summary>
        private static NativeItem SkillsRow(GuardState g, string note)
        {
            NativeItem row = Info(Lang.T("office.skills.title"), Lang.T("office.skills.desc", "shooting", g.Shooting, "strength", g.Strength, "stamina", g.Stamina,
                "stealth", g.Stealth, "note", note), Lang.T("office.skills.overall", "n", Stats.Overall(g)));
            row.Panel = new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.shooting"), g.Shooting), new NativeStatsInfo(Lang.T("office.stat.strength"), g.Strength),
                                             new NativeStatsInfo(Lang.T("office.stat.stamina"), g.Stamina), new NativeStatsInfo(Lang.T("office.stat.stealth"), g.Stealth));
            return row;
        }

        private void DetailGuard(Empire e, GuardState g)
        {
            Rank rank = (Rank)g.Rank;
            int next = Economy.NextRankXp(rank);
            SetTitles(_detail, g.First + " " + g.Last, ((string.IsNullOrEmpty(g.Nick) ? "" : "\"" + g.Nick + "\" · ") + Economy.RankName(rank)).ToUpperInvariant());

            NativeItem header = Info(Economy.TraitName((Trait)g.Trait), Lang.T("office.guard.record", "effect", Economy.TraitEffect((Trait)g.Trait), "kills", g.Kills, "defenses", g.Defenses,
                "progress", next > 0 ? Lang.T("office.guard.xp", "xp", g.Xp, "next", next) : Lang.T("office.guard.topRank")), Economy.RankName(rank));
            header.Panel = new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.rank"), Bar((int)rank + 1, 4)), new NativeStatsInfo(Lang.T("office.stat.experience"), next > 0 ? Bar(g.Xp, next) : 100));
            _detail.Add(header);
            if (!string.IsNullOrEmpty(g.FromCrew))
            {
                CrewDef from = _content.Crew(g.FromCrew);
                _detail.Add(Info(Lang.T("office.turncoat.title"), Lang.T("office.turncoat.from", "crew", from != null ? from.Tagged : g.FromCrew), ""));
            }
            _detail.Add(SkillsRow(g, Lang.T("office.guard.skillsNote")));

            // Post: the reserve, or any post at a front you own (taking an occupied one swaps the two).
            var targets = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(null, -1) };
            var labels = new List<string> { Lang.T("office.guard.reserve") };
            int selected = 0;
            foreach (FrontDef def in _content.Fronts)
            {
                if (!e.PlayerOwns(def.Id)) continue;
                for (int post = 0; post < def.Capacity; post++)
                {
                    GuardState there = e.AtPost(def.Id, post);
                    if (g.Front == def.Id && g.Post == post) selected = labels.Count;
                    targets.Add(new KeyValuePair<string, int>(def.Id, post));
                    labels.Add(there != null && there != g ? Lang.T("office.post.swap", "front", Paint.Place(def.ShortName), "n", post + 1, "name", there.First) : Lang.T("office.post.at", "front", Paint.Place(def.ShortName), "n", post + 1));
                }
            }
            var postItem = new NativeListItem<string>(Lang.T("office.guard.post.title"), Lang.T("office.guard.post.desc"), labels.ToArray());
            postItem.SelectedIndex = selected;
            postItem.ItemChanged += (s, a) => Safe("reassign", () =>
            {
                KeyValuePair<string, int> t = targets[postItem.SelectedIndex];
                if (t.Key == null) e.SendToReserve(g); else e.Assign(g, t.Key, t.Value);
                Changed(true);
            });
            _detail.Add(postItem);

            int escorts = e.EscortCount(), held = e.OwnedCount();
            int slots = FrontsAndRivals.Spawn.EscortRules.Slots(held), nextAt = FrontsAndRivals.Spawn.EscortRules.NextAt(held);
            bool trusted = FrontsAndRivals.Spawn.EscortRules.Trusted(g.Rank);
            string why = slots == 0 ? Lang.T("office.escort.notYet", "first", FrontsAndRivals.Spawn.EscortRules.FirstAt, "held", held)
                : !trusted ? Lang.T("office.escort.notTrusted", "name", Paint.Guard(g.ShortName))
                : !g.Escort && escorts >= slots ? (nextAt > 0 ? Lang.Plural("office.escort.fullNext", slots, "at", nextAt) : Lang.Plural("office.escort.full", slots))
                : nextAt > 0 ? Lang.T("office.escort.howNext", "n", slots, "at", nextAt) : Lang.T("office.escort.how", "n", slots);
            string elsewhere = EscortElsewhere(g);
            if (elsewhere != null) why = Lang.T("office.escort.withOther", "who", elsewhere);
            else if (_config.BodyguardsStayWithCharacter && slots > 0 && trusted)
                why += " " + Lang.T(!g.Escort && escorts >= slots ? "office.escort.shared" : "office.escort.staysWith");
            var guard = new NativeCheckboxItem(Lang.T("office.guard.bodyguard"), why, g.Escort);
            guard.Enabled = g.Escort || (g.Status == GuardStatus.Active && trusted && escorts < slots);
            guard.CheckboxChanged += (s, a) => Safe("bodyguard", () =>
            {
                if (!e.SetEscort(g, guard.Checked, FrontsAndRivals.Spawn.Escorts.CharacterNow())) { OnScreen.Feed(why); }
                else
                {
                    OnScreen.Feed(guard.Checked ? Lang.T("office.escort.coming", "name", Paint.Guard(g.ShortName)) : Lang.T("office.escort.goingBack", "name", Paint.Guard(g.ShortName)));
                    if (guard.Checked) Tips.Show(Tip.Bodyguard);
                }
                Changed(true);
            });
            if (_config.Bodyguards) _detail.Add(guard);

            int price = e.WeaponUpgradePrice(g);
            Weapon w = (Weapon)g.Weapon;
            NativeItem weapon;
            if (price > 0 && Empire.WeaponLocked(g))
            {
                Weapon locked = w + 1;
                weapon = Row(Lang.T("office.weapon.next", "gun", Economy.WeaponName(locked)), Lang.T("office.weapon.locked", "current", Economy.WithArticle(w),
                    "rank", Economy.RankName(Economy.RankFor(locked)), "next", Economy.WithArticle(locked)), Economy.RankName(Economy.RankFor(locked)));
                weapon.Enabled = false;
            }
            else if (price > 0)
            {
                Weapon nextGun = w + 1;
                weapon = Row(Lang.T("office.weapon.buy", "gun", Economy.WeaponName(nextGun)),
                    Lang.T("office.weapon.buyDesc", "current", Economy.WithArticle(w), "power", DefenseRating.WeaponPower(w).ToString("0.0#"),
                    "gun", Economy.WeaponName(nextGun), "nextPower", DefenseRating.WeaponPower(nextGun).ToString("0.0#"),
                    "step", (int)nextGun, "top", (int)DefenseRating.TopWeapon), Money(price));
            }
            else weapon = Row(Lang.T("office.weapon.best.title"), Lang.T("office.weapon.best.desc"), Lang.T("office.weapon.best.badge"));
            weapon.Activated += (s, a) => Safe("weapon", () =>
            {
                int cost = e.WeaponUpgradePrice(g);
                if (cost <= 0) return;
                if (Game.Player.Money < cost) { OnScreen.Feed(Lang.T("office.weapon.needCash", "cash", Paint.Cash(Money(cost)))); return; }
                Game.Player.Money -= cost;
                Sounds.Play(Cue.Purchase);
                e.UpgradeWeapon(g);
                Changed(true);
            });
            weapon.Enabled = price > 0 && !Empire.WeaponLocked(g);
            _detail.Add(weapon);

            NativeItem armour = g.Vest ? Info(Lang.T("office.armour.title"), Lang.T("office.armour.wornDesc"), Lang.T("office.armour.worn"))
                : Row(Lang.T("office.armour.buy"), Lang.T("office.armour.buyDesc"), Money(Economy.VestPrice));
            if (!g.Vest)
                armour.Activated += (s, a) => Safe("vest", () =>
                {
                    if (Game.Player.Money < Economy.VestPrice) { OnScreen.Feed(Lang.T("office.armour.needCash", "cash", Paint.Cash(Money(Economy.VestPrice)))); return; }
                    Game.Player.Money -= Economy.VestPrice;
                    g.Vest = true;
                    Sounds.Play(Cue.Purchase);
                    Changed(true);
                });
            else armour.Enabled = false;
            _detail.Add(armour);

            NativeItem letGo = Row(_letGoArmed == g.Id ? Lang.T("office.fire.confirm", "name", g.First) : Lang.T("office.fire.title"),
                Lang.T("office.fire.desc"), "");
            letGo.Activated += (s, a) => Safe("fire", () =>
            {
                if (_letGoArmed != g.Id) { _letGoArmed = g.Id; _rebuild = true; return; }
                e.LetGo(g);
                Sounds.Play(Cue.Purchase);
                OnScreen.Feed(Lang.T("office.fire.done", "name", Paint.Guard(g.ShortName)));
                Log.Write("Office: fired guard " + g.Id + " " + g.FullName);
                _letGoArmed = 0;
                Focus(1);
                Changed(true);
            });
            _detail.Add(letGo);
        }

        private void DetailRecruit(Empire e, GuardState offer)
        {
            Trait t = (Trait)offer.Trait;
            SetTitles(_detail, offer.First + " " + offer.Last, (string.IsNullOrEmpty(offer.Nick) ? "" : "\"" + offer.Nick + "\" · ") + Lang.T("office.recruit.subtitle"));
            if (!string.IsNullOrEmpty(offer.FromCrew))
            {
                CrewDef from = _content.Crew(offer.FromCrew);
                _detail.Add(Info(Lang.T("office.turncoat.title"), Lang.T("office.turncoat.from", "crew", from != null ? from.Tagged : offer.FromCrew), from != null ? from.Name : offer.FromCrew));
            }
            _detail.Add(Info(Economy.TraitName(t), Economy.TraitEffect(t), ""));
            _detail.Add(SkillsRow(offer, Lang.T("office.recruit.skillsNote")));
            _detail.Add(Info(Lang.T("office.recruit.wage.title"), Lang.T("office.recruit.wage.desc", "n", Economy.FreePayroll),
                Lang.T("office.perDay", "cash", Money(Economy.WageFor(Rank.Recruit, e.LivingCount() + 1, e.WageMult)))));
            _detail.Add(Info(Lang.T("office.recruit.startsWith.title"), Lang.T("office.recruit.startsWith.desc"), Lang.T("office.recruit.startsWith.badge")));
            int price = e.OfferPrice(offer);
            NativeItem hire = Row(Lang.T("office.recruit.hire.title", "cash", Money(price)), Lang.T("office.recruit.hire.desc"), Money(price));
            hire.Activated += (s, a) => Safe("hire", () => Hire(e, offer));
            _detail.Add(hire);
        }

        private void Hire(Empire e, GuardState offer)
        {
            int price;
            Empire.HireResult r = e.Hire(offer, Game.Player.Money, out price);
            switch (r)
            {
                case Empire.HireResult.Ok:
                    Game.Player.Money -= price;
                    Sounds.Play(Cue.Purchase);
                    Log.Write("Office: hired " + offer.FullName + " for " + price);
                    OnScreen.Feed(Lang.T("office.recruit.hired", "name", Paint.Guard(Short(offer))));
                    Tips.Show(Tip.Posting);
                    Focus(1);
                    Changed(false);
                    break;
                case Empire.HireResult.NotEnoughCash: OnScreen.Feed(Lang.T("office.recruit.needCash", "cash", Paint.Cash(Money(price)), "name", Paint.Guard(offer.First))); break;
                case Empire.HireResult.ReserveFull: OnScreen.Feed(Lang.T("office.recruit.reserveFull")); break;
                case Empire.HireResult.RosterFull: OnScreen.Feed(Lang.T("office.recruit.rosterFull", "n", Empire.MaxRoster)); break;
            }
        }

        // ---------- rivals ----------

        private void ListRivals(Empire e)
        {
            SetTitles(_list, Lang.T("office.rivals.title"), Lang.T("office.rivals.subtitle"));
            foreach (CrewState c in e.State.Crews)
            {
                CrewDef def = _content.Crew(c.Id);
                if (def == null) continue;
                int held = 0;
                foreach (FrontState f in e.State.Fronts) if (f.Owner == c.Id) held++;
                bool quiet = Nemesis.IsQuiet(c, e.State.Day);
                string desc = Lang.Plural("office.rivals.rowDesc", held, "style", def.StyleLabel, "status", quiet ? Lang.T("office.rivals.quietDesc") : Lang.T("office.rivals.selectDesc"));
                NativeItem row = Row(def.Name, desc, quiet ? Lang.T("office.rivals.quiet") : Nemesis.AngerLabel(c.Grudge));
                AddListRow(row, c, true);
            }
        }

        private void DetailCrew(Empire e, CrewState c)
        {
            CrewDef def = _content.Crew(c.Id);
            SetTitles(_detail, def.Name, def.StyleLabel.ToUpperInvariant());
            NativeItem header = Info(Lang.T("office.crew.lastMove"), string.IsNullOrEmpty(c.LastMove) ? Lang.T("office.crew.noMove") : Paint.Within(c.LastMove) + ".", Nemesis.AngerLabel(c.Grudge));
            header.Panel = new NativeStatsPanel(new NativeStatsInfo(Lang.T("office.stat.anger"), c.Grudge), new NativeStatsInfo(Lang.T("office.stat.manpower"), Bar(c.Manpower, Nemesis.MaxManpower)));
            _detail.Add(header);

            if (!string.IsNullOrEmpty(c.FeudWith))
            {
                CrewDef enemy = _content.Crew(c.FeudWith);
                NativeItem feud = Info(Lang.T("office.crew.atWar.title"), Lang.T("office.crew.atWar.desc", "crew", enemy != null ? enemy.Tagged : c.FeudWith),
                    enemy != null ? enemy.Name : c.FeudWith);
                feud.Enabled = false;
                _detail.Add(feud);
            }

            CrewMember boss = c.Boss;
            if (boss != null) _detail.Add(MemberRow(boss, Lang.T("office.crew.boss")));
            foreach (CrewMember m in c.Lieutenants()) _detail.Add(MemberRow(m, Lang.T("office.crew.lieutenant")));
            foreach (CrewMember m in c.Members)
            {
                if (m.Alive) continue;
                NativeItem dead = Row(m.DisplayName, m.Log.Count > 0 ? Paint.Within(m.Log[m.Log.Count - 1]) : Lang.T("office.crew.deadDesc"), Lang.T("office.crew.dead"));
                dead.Enabled = false;
                _detail.Add(dead);
            }

            FrontDef theirs = null;
            foreach (FrontState f in e.State.Fronts) if (f.Owner == c.Id) { theirs = _content.Front(f.Id); break; }
            NativeItem waypoint = Row(Lang.T("office.crew.waypoint.title"),
                theirs != null ? Lang.T("office.crew.waypoint.desc", "front", Paint.FrontFull(theirs)) : Lang.T("office.crew.waypoint.none"), "");
            waypoint.Enabled = theirs != null && theirs.Door.IsSet;
            waypoint.Activated += (s, a) => Safe("crew waypoint", () =>
            {
                GTA.World.WaypointPosition = new Vector3(theirs.Door.X, theirs.Door.Y, theirs.Door.Z);
                OnScreen.Feed(Lang.T("office.crew.waypoint.set", "front", Paint.FrontFull(theirs), "crew", def.Tagged));
            });
            _detail.Add(waypoint);
        }

        private static NativeItem MemberRow(CrewMember m, string role)
        {
            string last = m.Log.Count > 0 ? " " + Paint.Within(m.Log[m.Log.Count - 1]) : "";
            string scars = m.Scars.Count > 0 ? Lang.T("list.sep") + Lang.Plural("office.member.scars", m.Scars.Count) : "";
            return Info(m.DisplayName, Lang.T("office.member.desc", "role", role, "trait", Nemesis.TraitLabel(m.LeaderTrait), "rep", m.Rep, "scars", scars, "last", last), Lang.T("office.member.badge", "role", role, "rep", m.Rep));
        }
    }
}
