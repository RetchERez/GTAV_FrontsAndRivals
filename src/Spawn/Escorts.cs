// Fronts & Rivals: bodyguards in the world. Each guard marked as a bodyguard in the Office gets a ped that joins
// your own ped group, so GTA's own AI has them follow you on foot, get in your car and fight whoever attacks you.
// Every ped is FR_GUARDS and tracked by the Registry. Models load asynchronously, one at a time, no Wait.
// During missions the Scheduler pauses this and ClearWorld removes them; they come back when free roam does.
using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;

namespace FrontsAndRivals.Spawn
{
    public sealed class Escorts
    {
        private sealed class Entry
        {
            public int GuardId;
            public Ped Ped;
            public int CalmSince;
            public string Look;          // colour/style they're dressed in
            public int Weapon = -1;      // the gun they carry
        }

        private readonly Registry _registry;
        private readonly Func<Empire> _empire;
        private readonly Action<GuardState, Ped> _onDown; // a bodyguard was killed
        private readonly Func<bool> _stayWithCharacter;   // INI BodyguardsStayWithCharacter
        private readonly List<Entry> _out = new List<Entry>();
        private readonly List<Ped> _bodies = new List<Ped>();

        private Model _pending;
        private readonly Dictionary<int, int> _badModelUntil = new Dictionary<int, int>(); // guard id -> retry time
        private int _pendingFor;
        private int _requestedAt;
        private int _waitingSince;   // somebody is missing and the streets are too full for them
        private int _saidWaitingAt = -60000;

        /// <summary>Is a live defense going on (Main supplies it)?</summary>
        public Func<bool> LiveFight;

        public Escorts(Registry registry, Func<Empire> empire, Action<GuardState, Ped> onDown, Func<bool> stayWithCharacter)
        {
            _stayWithCharacter = stayWithCharacter ?? (() => true);
            _registry = registry;
            _empire = empire;
            _onDown = onDown;
        }

        /// <summary>Who you're playing: "michael", "franklin" or "trevor"; null for anyone else.</summary>
        public static string CharacterNow()
        {
            Ped me = Game.Player.Character;
            if (me == null || !me.Exists()) return null;
            int m = me.Model.Hash;
            if (m == new Model(PedHash.Michael).Hash) return "michael";
            if (m == new Model(PedHash.Franklin).Hash) return "franklin";
            if (m == new Model(PedHash.Trevor).Hash) return "trevor";
            return null;
        }

        /// <summary>How the Office names who a bodyguard is with: Michael, Franklin or Trevor (names stay English).</summary>
        public static string CharacterName(string key)
        {
            switch (key) { case "michael": return "Michael"; case "franklin": return "Franklin"; case "trevor": return "Trevor"; default: return null; }
        }

        /// <summary>Is this bodyguard with the character you're playing now?</summary>
        public bool WithMe(GuardState g, string playing)
        {
            return EscortRules.WithCharacter(g.EscortWith, playing, _stayWithCharacter());
        }

        /// <summary>How many bodyguards are with you right now.</summary>
        public int Count { get { return _out.Count; } }

        /// <summary>Every 0.5 s with the gate open.</summary>
        public void Update()
        {
            Empire e = _empire();
            if (e == null) { Clear(); return; }
            Ped me = Game.Player.Character;
            if (me == null || !me.Exists() || me.IsDead) return; // wasted: wait for the respawn
            string playing = CharacterNow();
            // Bodyguards from before 3.3 belong to nobody yet: they stay with whoever they're with now.
            if (playing != null)
                foreach (GuardState g0 in e.State.Guards) if (g0.Escort && string.IsNullOrEmpty(g0.EscortWith)) g0.EscortWith = playing;

            // Below a bodyguard threshold after losing fronts: the extra ones head back to their posts.
            foreach (GuardState back in e.TrimEscorts())
                FrontsAndRivals.UI.OnScreen.Feed(Lang.Plural("spawn.escorts.sentBack", EscortRules.Slots(e.OwnedCount()) == 0 ? EscortRules.FirstAt : EscortRules.SecondAt, "guard", FrontsAndRivals.Data.Paint.Guard(back.ShortName)));

            // Bodyguards who were sent back, fired or hurt elsewhere leave.
            bool moving = me.IsInVehicle() && me.CurrentVehicle.Speed > 2f;
            for (int i = _out.Count - 1; i >= 0; i--)
            {
                Entry en = _out[i];
                try { if (Keep(e, en, me, playing, moving)) continue; }
                catch (Exception ex)
                {
                    // One bad moment with one of them can't cost you your bodyguards for the session: that one comes back fresh.
                    Log.Error("Escorts: guard " + en.GuardId, ex);
                    try { Despawn(en.Ped); } catch (Exception ex2) { Log.Error("Escorts: despawn", ex2); }
                }
                _out.Remove(en);
            }
            for (int i = _bodies.Count - 1; i >= 0; i--)
            {
                Ped b = _bodies[i];
                if (b == null || !b.Exists()) { _bodies.RemoveAt(i); continue; }
                if (b.Position.DistanceTo(me.Position) > EscortRules.BodyRange) { _registry.Despawn(b); _bodies.RemoveAt(i); }
            }

            // Bring in whoever is missing, one at a time, once you're on foot or stopped.
            GuardState next = null;
            foreach (GuardState g in e.State.Guards)
            {
                int until;
                if (_badModelUntil.TryGetValue(g.Id, out until) && Game.GameTime < until) continue;
                if (g.Escort && g.Status == GuardStatus.Active && WithMe(g, playing) && Find(g.Id) == null) { next = g; break; }
            }
            if (next == null) { CancelPending(); _waitingSince = 0; return; }
            if (moving) return;
            int now = Game.GameTime;
            if (_waitingSince == 0) _waitingSince = now;
            if (!EscortRules.Fits(_registry.PedCount, Registry.MaxPeds, now - _waitingSince, LiveFight != null && LiveFight()))
            {
                if (now - _saidWaitingAt > 30000) { _saidWaitingAt = now; Log.Write("Escorts: " + next.FullName + " is waiting for room, " + _registry.PedCount + " of the mod's people are out"); }
                return;
            }

            if (_pendingFor != next.Id)
            {
                CancelPending();
                Dressing nd = Wardrobe.ForGuard(next);
                _pending = new Model(nd != null ? Wardrobe.ModelName(nd) : next.Model);
                if (!_pending.IsValid || !_pending.IsPed)
                {
                    Log.Write("Escorts: bad model " + next.Model + " for guard " + next.Id + ", retrying in a minute");
                    _badModelUntil[next.Id] = Game.GameTime + 60000;
                    return;
                }
                _pending.Request();
                _pendingFor = next.Id;
                _requestedAt = Game.GameTime;
                return;
            }
            if (!_pending.IsLoaded)
            {
                if (Game.GameTime - _requestedAt > StreamRules.ModelTimeoutMs) CancelPending();
                return;
            }
            try { Spawn(next, me); }
            catch (Exception ex) { Log.Error("Escorts: " + next.FullName + " couldn't come, trying again in 10 s", ex); _badModelUntil[next.Id] = now + 10000; }
            finally { CancelPending(); }
        }

        /// <summary>Looks after one bodyguard who's out. False when they're gone (sent back, fallen, left behind): off the list.</summary>
        private bool Keep(Empire e, Entry en, Ped me, string playing, bool moving)
        {
            GuardState g = e.Guard(en.GuardId);
            bool wanted = g != null && g.Escort && g.Status == GuardStatus.Active && WithMe(g, playing);
            if (en.Ped == null || !en.Ped.Exists()) { Log.Write("Escorts: guard " + en.GuardId + " was removed by the game, bringing them back"); return false; }
            if (en.Ped.IsDead)
            {
                if (en.Ped.AttachedBlip != null && en.Ped.AttachedBlip.Exists()) en.Ped.AttachedBlip.Delete();
                _bodies.Add(en.Ped);
                if (g != null && g.Status == GuardStatus.Active && _onDown != null) _onDown(g, en.Ped);
                return false;
            }
            if (!wanted) { Despawn(en.Ped); return false; }
            // Ten seconds out of a fight: patched up and the vest topped up, like the player between missions.
            if (en.Ped.IsInCombat) en.CalmSince = 0;
            else if (en.CalmSince == 0) en.CalmSince = Game.GameTime;
            else if (Game.GameTime - en.CalmSince > 10000 && g != null) Streamer.Restore(en.Ped, g);
            // New crew colour, style or outfit setting, or a gun bought in the Office: changes on the spot, like posted guards.
            string look = Wardrobe.PlayerLookKey(g);
            if (g != null && en.Look != look && Wardrobe.Enabled)
            {
                Wardrobe.Apply(en.Ped, Wardrobe.ForGuard(g));
                en.Look = look;
                if (en.Ped.AttachedBlip != null && en.Ped.AttachedBlip.Exists()) en.Ped.AttachedBlip.Color = (BlipColor)CrewColors.Get(Wardrobe.PlayerColour()).Blip;
            }
            if (g != null && en.Weapon != g.Weapon)
            {
                en.Ped.Weapons.RemoveAll();
                en.Ped.Weapons.Give(Streamer.WeaponFor(g.Weapon), 500, true, true);
                en.Weapon = g.Weapon;
            }
            // Left behind (a fast car, a flight, stuck somewhere): they catch up instead of running across the map.
            if (!moving && !(me.IsInVehicle() && en.Ped.IsInVehicle(me.CurrentVehicle))
                && EscortRules.LeftBehind(en.Ped.Position.DistanceTo(me.Position), en.Ped.IsOnScreen || en.Ped.IsInCombat)) // still fighting: let them finish
            {
                Despawn(en.Ped);
                return false;
            }
            // Out of your group (the game took them out, or yours was made anew): back in, or they'd just stand there.
            PedGroup group = me.PedGroup;
            if (group != null && group.Exists() && !group.Contains(en.Ped)) { group.Add(en.Ped, false); en.Ped.NeverLeavesGroup = true; }
            return true;
        }

        private void Spawn(GuardState g, Ped me)
        {
            // A walkable spot a few metres behind you, so they walk up rather than appear in your face.
            Vector3 probe = me.Position - me.ForwardVector * 6f;
            var outPos = new OutputArgument();
            Vector3 at = Function.Call<bool>(Hash.GET_SAFE_COORD_FOR_PED, probe.X, probe.Y, probe.Z, true, outPos, 4 | 8)
                ? outPos.GetResult<Vector3>() : probe;
            // Nothing safe nearby (a roof, indoors), or only on another level: right beside you, where there is ground for sure.
            if (at.DistanceTo(me.Position) > 25f || Math.Abs(at.Z - me.Position.Z) > 6f || at == probe)
                at = me.IsInVehicle() ? me.Position + me.RightVector * 3f : me.Position - me.ForwardVector * 1.5f;

            Ped ped = GTA.World.CreatePed(_pending, at, me.Heading);
            if (ped == null) { Log.Write("Escorts: the game had no room for " + g.FullName + ", trying again"); return; }
            Wardrobe.Apply(ped, Wardrobe.ForGuard(g)); // in your crew's colour
            ped.RelationshipGroup = Factions.Guards; // before Track
            _registry.Track(ped);
            _out.Add(new Entry { GuardId = g.Id, Ped = ped, Look = Wardrobe.PlayerLookKey(g), Weapon = g.Weapon });

            ped.Weapons.Give(Streamer.WeaponFor(g.Weapon), 500, true, true);
            ped.Accuracy = Math.Min(100, Stats.Accuracy(g.Shooting) + EscortRules.AimBonus(CharacterNow()));
            ped.MaxHealth = Stats.Health(g.Strength);
            ped.Health = ped.MaxHealth;
            ped.Armor = g.Vest ? DefenseRating.VestArmor : 0; // body armour bought in the Office
            ped.BlockPermanentEvents = false;
            Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, ped, Game.Player, false);

            PedGroup group = me.PedGroup;
            if (group != null && group.Exists())
            {
                group.Add(ped, false);
                ped.NeverLeavesGroup = true;
            }
            else
            {
                Log.Write("Escorts: no player group, " + g.Id + " will only fight nearby");
                ped.Task.FightAgainstHatedTargets(60f);
            }

            Blip b = ped.AddBlip();
            b.Color = (BlipColor)CrewColors.Get(_empire() != null ? _empire().State.CrewColor ?? CrewColors.DefaultPlayer : CrewColors.DefaultPlayer).Blip; // your crew's colour
            b.Scale = 0.7f;
            b.Name = Lang.T("spawn.escorts.blip");
            Log.Write("Escorts: " + g.FullName + " is with you");
        }

        private Ped Find(int guardId)
        {
            foreach (Entry en in _out) if (en.GuardId == guardId) return en.Ped;
            return null;
        }

        private void Despawn(Ped ped)
        {
            if (ped == null) return;
            if (ped.Exists() && ped.AttachedBlip != null && ped.AttachedBlip.Exists()) ped.AttachedBlip.Delete();
            _registry.Despawn(ped);
        }

        private void CancelPending()
        {
            if (_pendingFor != 0) _pending.MarkAsNoLongerNeeded();
            _pendingFor = 0;
        }

        public void Clear()
        {
            CancelPending();
            foreach (Entry en in _out) Despawn(en.Ped);
            _out.Clear();
            foreach (Ped b in _bodies) _registry.Despawn(b);
            _bodies.Clear();
        }

        /// <summary>After Registry.DeleteAll: the peds are gone already.</summary>
        public void Forget()
        {
            CancelPending();
            _out.Clear();
            _bodies.Clear();
        }
    }
}
