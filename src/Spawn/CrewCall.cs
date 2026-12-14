// Fronts & Rivals: Call in the Crew. Once a day, from the Office, up to three of your guards drive to wherever you are
// in your crew's colours, jump out, join your group and fight at your side for three minutes, then walk off and go home.
// Every ped and the car are tracked by the Registry; models load asynchronously, no Wait. ClearWorld removes them.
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
    public sealed class CrewCall
    {
        private enum Stage { Idle, Loading, Driving, WithYou, Leaving }

        private const int LoadTimeoutMs = 15000, LeaveMs = 25000, CalmBeforeLeavingMs = 15000;

        private readonly Registry _registry;
        private readonly Func<Empire> _empire;
        private readonly Action<GuardState, Ped> _onDown;
        private readonly Random _rng = new Random();
        private Stage _stage = Stage.Idle;
        private readonly List<GuardState> _team = new List<GuardState>();
        private readonly List<Ped> _peds = new List<Ped>();
        private readonly List<GuardState> _with = new List<GuardState>(); // _with[i] is the guard _peds[i] stands for
        private readonly List<Ped> _bodies = new List<Ped>();             // fallen, cleared once you're well away
        private readonly List<int> _out = new List<int>();               // guard ids marked Empire.CalledOut
        private bool _carRequested, _carFallbackUsed;
        private string _carName;
        private readonly Dictionary<Ped, string> _look = new Dictionary<Ped, string>(); // the crew settings each was dressed for
        private readonly Dictionary<Ped, int> _gear = new Dictionary<Ped, int>();      // the gun and vest each has on them
        private readonly List<Model> _models = new List<Model>();
        private Model _car;
        private Vehicle _vehicle;
        private int _stageAt, _calmSince, _movedAt, _stillSince;
        private Vector3 _goal;

        public CrewCall(Registry registry, Func<Empire> empire, Action<GuardState, Ped> onDown)
        {
            _registry = registry;
            _empire = empire;
            _onDown = onDown;
        }

        public bool Busy { get { return _stage != Stage.Idle; } }

        /// <summary>True while called-in guards are loading, on the way or fighting beside you (can be sent home).</summary>
        public bool CanDismiss { get { return _stage == Stage.Loading || _stage == Stage.Driving || _stage == Stage.WithYou; } }

        /// <summary>Tells called-in guards to head home right away. Returns true if they were out.</summary>
        public bool Dismiss()
        {
            if (!CanDismiss) return false;
            Ped me = Game.Player.Character;
            if (_stage == Stage.Loading)
            {
                Log.Write("CrewCall: dismissed before spawning");
                Finish();
                return true;
            }
            if (_stage == Stage.Driving && _vehicle != null && _vehicle.Exists()
                && (me == null || !me.Exists() || (!_vehicle.IsOnScreen && _vehicle.Position.DistanceTo(me.Position) > 40f)))
            {
                Log.Write("CrewCall: dismissed while still off-screen");
                GiveBackDay();
                Finish();
                return true;
            }
            if (_stage == Stage.Driving) GiveBackDay();
            Log.Write("CrewCall: dismissed by player");
            StartLeaving(me, Game.GameTime);
            return true;
        }

        /// <summary>They never got to you: today's call is still yours.</summary>
        private void GiveBackDay()
        {
            Empire e = _empire();
            if (e != null && e.State.LastCrewCallDay == e.State.Day) e.State.LastCrewCallDay = -1;
        }

        /// <summary>Starts a call. Returns null when the crew is on the way, or the reason they can't come (a lang key).</summary>
        public string Call()
        {
            Empire e = _empire();
            if (e == null) return "office.crewCall.notNow";
            if (_stage == Stage.Leaving) return "office.crewCall.dismiss.done"; // still walking off
            if (Busy) return "office.crewCall.already";
            Ped me = Game.Player.Character;
            List<GuardState> team = e.CrewCallTeam(front => NearFront(front, me));
            string blocked = EscortRules.CallBlocked(e.State.Day, e.State.LastCrewCallDay, e.OwnedCount(), team.Count);
            if (blocked != null) return "office.crewCall." + blocked;
            if (!EscortRules.CallFits(_registry.PedCount, Registry.MaxPeds, _registry.VehicleCount, Registry.MaxVehicles)) return "office.crewCall.busyStreets";

            _team.Clear(); _team.AddRange(team);
            foreach (GuardState g in _team) { e.CalledOut.Add(g.Id); _out.Add(g.Id); } // not at their post while they're out
            _models.Clear();
            foreach (GuardState g in _team)
            {
                Dressing d = Wardrobe.ForGuard(g);
                var m = new Model(d != null ? Wardrobe.ModelName(d) : g.Model);
                m.Request();
                _models.Add(m);
            }
            _carFallbackUsed = false;
            _carName = CrewRides.PickCallCar(Wardrobe.InUse(), null, _rng.Next());
            _car = new Model(_carName);
            if (!_car.IsValid || !_car.IsVehicle)
            {
                Log.Write("CrewCall: invalid vehicle model '" + _carName + "', falling back to " + CrewRides.FallbackCallCar);
                _carName = CrewRides.FallbackCallCar;
                _car = new Model(_carName);
                _carFallbackUsed = true;
            }
            _car.Request();
            _carRequested = true;
            _stage = Stage.Loading;
            _stageAt = Game.GameTime;
            Log.Write("CrewCall: " + _team.Count + " on the way in a " + _carName);
            return null;
        }

        private bool NearFront(string frontId, Ped me)
        {
            // A guard at a front you're close to is on screen at their post: leave them there.
            return frontId != null && me != null && me.Exists() && FrontDistance(frontId, me.Position) < StreamRules.DespawnRange;
        }

        public Func<string, Vector3?> FrontDoor; // set by Main: the door of a front, for NearFront

        private float FrontDistance(string frontId, Vector3 at)
        {
            Vector3? door = FrontDoor != null ? FrontDoor(frontId) : null;
            return door.HasValue ? door.Value.DistanceTo(at) : float.MaxValue;
        }

        /// <summary>Every 250 ms with the gate open.</summary>
        public void Update()
        {
            Ped me = Game.Player.Character;
            if (me == null || !me.Exists()) return;
            ClearBodies(me, false);
            if (_stage == Stage.Idle) return;
            int now = Game.GameTime;
            KeepUp();
            Redress();
            switch (_stage)
            {
                case Stage.Loading: UpdateLoading(me, now); break;
                case Stage.Driving: UpdateDriving(me, now); break;
                case Stage.WithYou: UpdateWithYou(me, now); break;
                case Stage.Leaving: UpdateLeaving(me, now); break;
            }
        }

        private static int Gear(GuardState g) { return g.Weapon * 2 + (g.Vest ? 1 : 0); }

        /// <summary>Changes made in the Office while they're out: a guard you fire leaves, and a new gun or vest is theirs at once.</summary>
        private void KeepUp()
        {
            Empire e = _empire();
            if (e == null || _stage == Stage.Loading) return;
            for (int i = Math.Min(_peds.Count, _with.Count) - 1; i >= 0; i--)
            {
                Ped p = _peds[i];
                GuardState g = _with[i];
                if (p == null || !p.Exists() || p.IsDead) continue;
                if (!e.State.Guards.Contains(g))
                {
                    if (p.AttachedBlip != null && p.AttachedBlip.Exists()) p.AttachedBlip.Delete();
                    _registry.Despawn(p); // like a fired bodyguard
                    _peds.RemoveAt(i); _with.RemoveAt(i);
                    continue;
                }
                int gear = Gear(g), had;
                if (!_gear.TryGetValue(p, out had) || had == gear) continue;
                _gear[p] = gear;
                if (gear / 2 != had / 2) { p.Weapons.RemoveAll(); p.Weapons.Give(Streamer.WeaponFor(EscortRules.CallWeapon(g.Weapon)), 500, true, true); }
                if (g.Vest && had % 2 == 0) p.Armor = DefenseRating.VestArmor;
            }
        }

        /// <summary>A new crew colour, style or rank while they're out: they change on the spot, like your posted guards.</summary>
        private void Redress()
        {
            if (!Wardrobe.Enabled || _stage == Stage.Loading) return;
            bool changed = false;
            for (int i = 0; i < _peds.Count && i < _with.Count; i++)
            {
                Ped p = _peds[i];
                if (p == null || !p.Exists() || p.IsDead) continue;
                string look = Wardrobe.PlayerLookKey(_with[i]), was;
                if (_look.TryGetValue(p, out was) && was == look) continue;
                _look[p] = look;
                changed = true;
                Wardrobe.Apply(p, Wardrobe.ForGuard(_with[i]));
                if (p.AttachedBlip != null && p.AttachedBlip.Exists()) p.AttachedBlip.Color = (BlipColor)CrewColors.Get(Wardrobe.PlayerColour()).Blip;
            }
            if (changed && _vehicle != null && _vehicle.Exists()) Wardrobe.PaintYours(_vehicle);
        }

        private void UpdateLoading(Ped me, int now)
        {
            bool ready = _car.IsLoaded;
            foreach (Model m in _models) ready &= m.IsLoaded;
            if (!ready)
            {
                if (now - _stageAt > LoadTimeoutMs) { CallOff("models didn't load"); }
                return;
            }
            // Still room for three more people and a car (the streets may have filled up while the models loaded)?
            if (!EscortRules.CallFits(_registry.PedCount, Registry.MaxPeds, _registry.VehicleCount, Registry.MaxVehicles))
            {
                if (now - _stageAt > LoadTimeoutMs) { CallOff("no room for them"); }
                return;
            }
            // A street nearby but out of sight, so they're seen driving up rather than appearing.
            Vector3 road;
            float heading;
            if (!FindStart(me, EscortRules.StartNear, EscortRules.StartFar, out road, out heading))
            {
                road = GTA.World.GetNextPositionOnStreet(me.Position - me.ForwardVector * 150f, true);
                if (road == Vector3.Zero || road.DistanceTo(me.Position) > 300f) { CallOff("no street nearby"); return; }
                Vector3 to = me.Position - road;
                heading = (float)(-Math.Atan2(to.X, to.Y) * 180.0 / Math.PI);
            }

            _vehicle = GTA.World.CreateVehicle(_car, road + new Vector3(0f, 0f, 0.5f), heading);
            if (_vehicle == null) { CallOff("no car"); return; }
            int seats = _vehicle.PassengerCapacity + 1;
            if (seats < _team.Count && !_carFallbackUsed)
            {
                Log.Write("CrewCall: " + _carName + " only has " + seats + " seats for " + _team.Count + ", switching to " + CrewRides.FallbackCallCar);
                _vehicle.Delete();
                _vehicle = null;
                _car.MarkAsNoLongerNeeded();
                _carName = CrewRides.FallbackCallCar;
                _car = new Model(_carName);
                _car.Request();
                _carFallbackUsed = true;
                _stageAt = now;
                return;
            }
            _registry.Track(_vehicle, Markers.MakePlate(0, Markers.OwnerPlayer));
            CrewColor paint = CrewColors.Get(Wardrobe.PlayerColour());
            Wardrobe.PaintYours(_vehicle);
            _vehicle.PlaceOnGround();

            int limit = Math.Min(_team.Count, Math.Min(_models.Count, Math.Max(1, seats)));
            for (int i = 0; i < limit; i++)
            {
                GuardState g = _team[i];
                Ped ped = GTA.World.CreatePed(_models[i], road + new Vector3(0f, 0f, 2f), heading);
                if (ped == null) continue;
                Wardrobe.Apply(ped, Wardrobe.ForGuard(g));
                ped.RelationshipGroup = Factions.Guards; // before Track
                _registry.Track(ped);
                ped.SetIntoVehicle(_vehicle, i == 0 ? VehicleSeat.Driver : (VehicleSeat)(i - 1));
                ped.Weapons.Give(Streamer.WeaponFor(EscortRules.CallWeapon(g.Weapon)), 500, true, true);
                ped.Accuracy = Math.Min(100, Stats.Accuracy(g.Shooting) + EscortRules.AimBonus(Escorts.CharacterNow()));
                ped.MaxHealth = Stats.Health(g.Strength);
                ped.Health = ped.MaxHealth;
                ped.Armor = g.Vest ? DefenseRating.VestArmor : 0;
                ped.BlockPermanentEvents = false;
                Function.Call(Hash.SET_PED_CAN_BE_TARGETTED_BY_PLAYER, ped, Game.Player, false);
                Blip b = ped.AddBlip();
                b.Color = (BlipColor)paint.Blip;
                b.Scale = 0.7f;
                b.Name = Lang.T("spawn.crewCall.blip");
                _peds.Add(ped);
                _with.Add(g);
                _look[ped] = Wardrobe.PlayerLookKey(g);
                _gear[ped] = Gear(g);
            }
            foreach (Model m in _models) m.MarkAsNoLongerNeeded();
            _car.MarkAsNoLongerNeeded();
            _carRequested = false;
            if (_peds.Count == 0) { CallOff("nobody could be placed"); return; }
            Empire e = _empire();
            if (e != null) e.State.LastCrewCallDay = e.State.Day; // today's call is used once they've actually set off
            _stage = Stage.Driving;
            _stageAt = _movedAt = now;
            _stillSince = 0;
            Drive(me);
            Log.Write("CrewCall: set off " + (int)road.DistanceTo(me.Position) + " m away");
        }

        /// <summary>A street out of sight with a short way to you by road, and the direction its traffic runs towards you.</summary>
        private static bool FindStart(Ped me, float near, float far, out Vector3 road, out float heading)
        {
            var spots = new List<Vector3>();
            var headings = new List<float>();
            var straight = new List<float>();
            var byRoad = new List<float>();
            var seen = new List<bool>();
            Vector3 at = me.Position, goal = Goal(me);
            foreach (float ring in new[] { near + (far - near) * 0.3f, near + (far - near) * 0.7f })
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4.0;
                    var pos = new OutputArgument();
                    var dir = new OutputArgument();
                    if (!Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_FAVOUR_DIRECTION, at.X + (float)Math.Cos(a) * ring, at.Y + (float)Math.Sin(a) * ring, at.Z,
                                             at.X, at.Y, at.Z, 1, pos, dir, 0, 3f, 0f)) continue;
                    Vector3 p = pos.GetResult<Vector3>();
                    if (p == Vector3.Zero) continue;
                    spots.Add(p);
                    headings.Add(dir.GetResult<float>());
                    straight.Add(p.DistanceTo(at));
                    byRoad.Add(Function.Call<float>(Hash.CALCULATE_TRAVEL_DISTANCE_BETWEEN_POINTS, p.X, p.Y, p.Z, goal.X, goal.Y, goal.Z));
                    seen.Add(Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, p.X, p.Y, p.Z, 3f) || GTA.World.GetNearbyVehicles(p, 5f).Length > 0);
                }
            int best = EscortRules.BestStart(straight, byRoad, seen, near, far);
            road = best < 0 ? Vector3.Zero : spots[best];
            heading = best < 0 ? 0f : headings[best];
            return best >= 0;
        }

        /// <summary>Where they drive to: the street beside you, or right to you when there's none close by.</summary>
        private static Vector3 Goal(Ped me)
        {
            if (me.IsInVehicle()) return me.Position;
            Vector3 street = GTA.World.GetNextPositionOnStreet(me.Position);
            return street != Vector3.Zero && street.DistanceTo(me.Position) < 40f ? street : me.Position;
        }

        private void Drive(Ped me)
        {
            _goal = Goal(me);
            Ped driver = _vehicle != null && _vehicle.Exists() ? _vehicle.Driver : null;
            if (driver != null && driver.Exists() && !driver.IsDead) driver.Task.DriveTo(_vehicle, _goal, 8f, 25f, DrivingStyle.Rushed);
        }

        private void UpdateDriving(Ped me, int now)
        {
            CheckDowned();
            if (_peds.Count == 0) { Finish(); return; }
            if (_vehicle != null && _vehicle.Exists())
            {
                float far = _vehicle.Position.DistanceTo(me.Position);
                bool slow = !me.IsInVehicle() || me.CurrentVehicle.Speed < 6f; // you're driving off: they follow until you stop
                bool there = slow && (far < 30f || _vehicle.Position.DistanceTo(_goal) < 12f);
                int driving = now - _stageAt;
                if (_vehicle.Speed > 1.5f) _stillSince = 0; else if (_stillSince == 0) _stillSince = now;
                int still = _stillSince == 0 ? 0 : now - _stillSince;
                // Held up in view of you, but close: they get out and come the rest of the way on foot.
                if (!there && far < EscortRules.OnFootRange && slow && (still >= EscortRules.StuckMs || driving >= EscortRules.DriveMaxMs)) there = true;
                if (!there)
                {
                    if (EscortRules.ShouldCatchUp(driving, now - _movedAt, still, far) && !_vehicle.IsOnScreen)
                    {
                        // Stuck in traffic, or you outran them: they catch up out of sight, on a street close to you.
                        _movedAt = now;
                        Vector3 near;
                        float heading;
                        if (FindStart(me, EscortRules.CatchUpNear, EscortRules.CatchUpFar, out near, out heading) && near.DistanceTo(me.Position) < far)
                        {
                            _vehicle.Position = near + new Vector3(0f, 0f, 0.5f);
                            _vehicle.Heading = heading;
                            _vehicle.PlaceOnGround();
                            _stillSince = 0;
                            Drive(me);
                            Log.Write("CrewCall: held up, carrying on " + (int)near.DistanceTo(me.Position) + " m away");
                            return;
                        }
                    }
                    if (driving >= EscortRules.DriveMaxMs * 2)
                    {
                        Log.Write("CrewCall: they couldn't get to you, the call is still yours");
                        FrontsAndRivals.UI.OnScreen.Feed(Lang.T("office.crewCall.notNow"));
                        GiveBackDay();
                        StartLeaving(me, now);
                        return;
                    }
                    // You moved on: follow you. Asking again for the same place would only make the driver hesitate.
                    if (Goal(me).DistanceTo(_goal) > 15f) Drive(me);
                    return;
                }
            }
            Log.Write("CrewCall: with you after " + (now - _stageAt) / 1000 + " s");
            // Out of the car and at your side, in your group like bodyguards.
            PedGroup group = me.PedGroup;
            foreach (Ped p in _peds)
            {
                if (p.IsInVehicle()) p.Task.LeaveVehicle(LeaveVehicleFlags.None);
                if (group != null && group.Exists() && !group.Contains(p)) { group.Add(p, false); p.NeverLeavesGroup = true; }
                else if (group == null || !group.Exists()) p.Task.FightAgainstHatedTargets(60f);
            }
            // The car stays where they left it, handed back to the game: drive it if you like, it's never deleted under you.
            if (_vehicle != null) { _registry.Release(_vehicle); _vehicle = null; }
            _stage = Stage.WithYou;
            _stageAt = now;
            _calmSince = 0;
        }

        private void UpdateWithYou(Ped me, int now)
        {
            CheckDowned();
            if (_peds.Count == 0) { Finish(); return; }
            bool fighting = false;
            foreach (Ped p in _peds) if (p.IsInCombat) fighting = true;
            if (fighting) _calmSince = 0; else if (_calmSince == 0) _calmSince = now;
            if (now - _stageAt < EscortRules.CallStayMs || _calmSince == 0 || now - _calmSince < CalmBeforeLeavingMs) return;
            // Time's up and it's quiet: they head home.
            StartLeaving(me, now);
        }

        private void StartLeaving(Ped me, int now)
        {
            PedGroup group = me != null && me.Exists() ? me.PedGroup : null;
            foreach (Ped p in _peds)
            {
                if (p == null || !p.Exists()) continue;
                p.NeverLeavesGroup = false;
                if (group != null && group.Exists() && group.Contains(p)) group.Remove(p);
                if (p.AttachedBlip != null && p.AttachedBlip.Exists()) p.AttachedBlip.Delete();
                if (p.IsInVehicle()) p.Task.LeaveVehicle(LeaveVehicleFlags.None); // out of your car first
                else p.Task.WanderAround();
            }
            if (_vehicle != null && _vehicle.Exists())
            {
                _registry.Release(_vehicle); // leave the car for the world/player, never delete it under them
                _vehicle = null;
            }
            _stage = Stage.Leaving;
            _stageAt = now;
        }

        private void UpdateLeaving(Ped me, int now)
        {
            CheckDowned();
            // Each one goes once they're out of sight or well away; after a while, whoever is left goes anyway.
            for (int i = _peds.Count - 1; i >= 0; i--)
            {
                Ped p = _peds[i];
                if (!p.IsInVehicle() && now - _stageAt > 2000 && p.IsIdle) p.Task.WanderAround(); // out of the car: walk off
                float far = p.Position.DistanceTo(me.Position);
                bool inYourCar = me.IsInVehicle() && p.IsInVehicle(me.CurrentVehicle);
                bool gone = !inYourCar && ((!p.IsOnScreen && far > 25f) || far > 80f || now - _stageAt > LeaveMs * 2);
                if (!gone || now - _stageAt < 3000) continue;
                _registry.Despawn(p);
                _peds.RemoveAt(i);
                if (i < _with.Count) _with.RemoveAt(i);
            }
            if (_peds.Count == 0) Finish();
        }

        /// <summary>Bodies of fallen guards: cleared once you're well away (like a bodyguard's), and at a reset.</summary>
        private void ClearBodies(Ped me, bool all)
        {
            for (int i = _bodies.Count - 1; i >= 0; i--)
            {
                Ped b = _bodies[i];
                if (b == null || !b.Exists()) { _bodies.RemoveAt(i); continue; }
                if (all || me == null || b.Position.DistanceTo(me.Position) > EscortRules.BodyRange) { _registry.Despawn(b); _bodies.RemoveAt(i); }
            }
        }

        /// <summary>A guard who went down here is hurt or killed like a bodyguard (the same rules, through Main).</summary>
        private void CheckDowned()
        {
            Empire e = _empire();
            for (int i = _peds.Count - 1; i >= 0; i--)
            {
                Ped p = _peds[i];
                if (p == null || !p.Exists()) { _peds.RemoveAt(i); if (i < _with.Count) _with.RemoveAt(i); continue; }
                if (!p.IsDead) continue;
                if (p.AttachedBlip != null && p.AttachedBlip.Exists()) p.AttachedBlip.Delete();
                GuardState g = i < _with.Count ? _with[i] : null;
                if (g != null && e != null && g.Status == GuardStatus.Active && _onDown != null) _onDown(g, p);
                _bodies.Add(p);
                _peds.RemoveAt(i);
                if (i < _with.Count) _with.RemoveAt(i);
            }
        }

        /// <summary>The call fell through before anyone set off: tell the player (the day isn't used up).</summary>
        private void CallOff(string why)
        {
            Log.Write("CrewCall: " + why + ", called off");
            FrontsAndRivals.UI.OnScreen.Feed(Lang.T("office.crewCall.notNow"));
            Finish();
        }

        private void Finish()
        {
            foreach (Ped p in _peds)
            {
                if (p == null || !p.Exists()) continue;
                if (p.AttachedBlip != null && p.AttachedBlip.Exists()) p.AttachedBlip.Delete();
                _registry.Despawn(p);
            }
            if (_vehicle != null && _vehicle.Exists())
            {
                // You took their car: it's yours to keep driving, never deleted under you.
                Ped me = Game.Player.Character;
                bool yours = me != null && me.Exists() && (me.IsInVehicle(_vehicle) || me.LastVehicle == _vehicle);
                if (yours) _registry.Release(_vehicle); else _registry.Despawn(_vehicle);
            }
            Reset();
        }

        private void Reset()
        {
            _peds.Clear(); _team.Clear(); _with.Clear(); _look.Clear(); _gear.Clear();
            Empire e = _empire();
            if (e != null) foreach (int id in _out) e.CalledOut.Remove(id); // back at their posts
            _out.Clear();
            if (_carRequested) { _car.MarkAsNoLongerNeeded(); _carRequested = false; }
            foreach (Model m in _models) m.MarkAsNoLongerNeeded();
            _models.Clear();
            _vehicle = null;
            _stage = Stage.Idle;
        }

        /// <summary>After Registry.DeleteAll (a mission, a switch): the peds are gone already.</summary>
        public void Forget()
        {
            if (_stage == Stage.Driving) GiveBackDay(); // a mission or a street event got in the way
            _bodies.Clear(); Reset();
        }
    }
}
