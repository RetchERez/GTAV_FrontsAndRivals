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

        private const string CarModel = "granger"; // a four-seat SUV, common in the city
        private const int LoadTimeoutMs = 15000, DriveTimeoutMs = 90000, LeaveMs = 25000, CalmBeforeLeavingMs = 15000;

        private readonly Registry _registry;
        private readonly Func<Empire> _empire;
        private readonly Action<GuardState, Ped> _onDown;
        private Stage _stage = Stage.Idle;
        private readonly List<GuardState> _team = new List<GuardState>();
        private readonly List<Ped> _peds = new List<Ped>();
        private readonly List<GuardState> _with = new List<GuardState>(); // _with[i] is the guard _peds[i] stands for
        private readonly List<Model> _models = new List<Model>();
        private Model _car;
        private Vehicle _vehicle;
        private int _stageAt, _lastDrive, _calmSince;

        public CrewCall(Registry registry, Func<Empire> empire, Action<GuardState, Ped> onDown)
        {
            _registry = registry;
            _empire = empire;
            _onDown = onDown;
        }

        public bool Busy { get { return _stage != Stage.Idle; } }

        /// <summary>Starts a call. Returns null when the crew is on the way, or the reason they can't come (a lang key).</summary>
        public string Call()
        {
            Empire e = _empire();
            if (e == null) return "office.crewCall.notNow";
            if (Busy) return "office.crewCall.already";
            Ped me = Game.Player.Character;
            List<GuardState> team = e.CrewCallTeam(front => NearFront(front, me));
            string blocked = EscortRules.CallBlocked(e.State.Day, e.State.LastCrewCallDay, e.OwnedCount(), team.Count);
            if (blocked != null) return "office.crewCall." + blocked;
            if (!EscortRules.CallFits(_registry.PedCount, Registry.MaxPeds, _registry.VehicleCount, Registry.MaxVehicles)) return "office.crewCall.busyStreets";

            _team.Clear(); _team.AddRange(team);
            _models.Clear();
            foreach (GuardState g in _team)
            {
                Dressing d = Wardrobe.ForGuard(g);
                var m = new Model(d != null ? Wardrobe.ModelName(d) : g.Model);
                m.Request();
                _models.Add(m);
            }
            _car = new Model(CarModel);
            _car.Request();
            _stage = Stage.Loading;
            _stageAt = Game.GameTime;
            Log.Write("CrewCall: " + _team.Count + " on the way");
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
            if (_stage == Stage.Idle) return;
            Ped me = Game.Player.Character;
            if (me == null || !me.Exists()) return;
            int now = Game.GameTime;
            switch (_stage)
            {
                case Stage.Loading: UpdateLoading(me, now); break;
                case Stage.Driving: UpdateDriving(me, now); break;
                case Stage.WithYou: UpdateWithYou(me, now); break;
                case Stage.Leaving: UpdateLeaving(me, now); break;
            }
        }

        private void UpdateLoading(Ped me, int now)
        {
            bool ready = _car.IsLoaded;
            foreach (Model m in _models) ready &= m.IsLoaded;
            if (!ready)
            {
                if (now - _stageAt > LoadTimeoutMs) { Log.Write("CrewCall: models didn't load, called off"); Finish(); }
                return;
            }
            // A street about 150 m away, so they're seen driving up rather than appearing.
            Vector3 probe = me.Position - me.ForwardVector * 150f;
            Vector3 road = GTA.World.GetNextPositionOnStreet(probe, true);
            if (road == Vector3.Zero || road.DistanceTo(me.Position) > 300f) road = GTA.World.GetNextPositionOnStreet(me.Position + me.RightVector * 120f, true);
            if (road == Vector3.Zero) { Log.Write("CrewCall: no street nearby, called off"); Finish(); return; }
            Vector3 to = me.Position - road;
            float heading = (float)(-Math.Atan2(to.X, to.Y) * 180.0 / Math.PI);

            _vehicle = GTA.World.CreateVehicle(_car, road + new Vector3(0f, 0f, 0.5f), heading);
            if (_vehicle == null) { Finish(); return; }
            _registry.Track(_vehicle, Markers.MakePlate(0, Markers.OwnerPlayer));
            CrewColor paint = CrewColors.Get(Wardrobe.PlayerColour());
            _vehicle.Mods.CustomPrimaryColor = System.Drawing.Color.FromArgb(paint.R, paint.G, paint.B);
            _vehicle.Mods.CustomSecondaryColor = System.Drawing.Color.FromArgb(paint.R / 3, paint.G / 3, paint.B / 3);
            _vehicle.PlaceOnGround();

            for (int i = 0; i < _team.Count && i < _models.Count; i++)
            {
                GuardState g = _team[i];
                Ped ped = GTA.World.CreatePed(_models[i], road + new Vector3(0f, 0f, 2f), heading);
                if (ped == null) continue;
                Wardrobe.Apply(ped, Wardrobe.ForGuard(g));
                ped.RelationshipGroup = Factions.Guards; // before Track
                _registry.Track(ped);
                ped.SetIntoVehicle(_vehicle, i == 0 ? VehicleSeat.Driver : (VehicleSeat)(i - 1));
                ped.Weapons.Give(Streamer.WeaponFor(g.Weapon), 500, true, true);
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
            }
            foreach (Model m in _models) m.MarkAsNoLongerNeeded();
            _car.MarkAsNoLongerNeeded();
            if (_peds.Count == 0) { Finish(); return; }
            Empire e = _empire();
            if (e != null) e.State.LastCrewCallDay = e.State.Day; // today's call is used once they've actually set off
            Drive(me);
            _stage = Stage.Driving;
            _stageAt = now;
        }

        private void Drive(Ped me)
        {
            Ped driver = _vehicle != null && _vehicle.Exists() ? _vehicle.Driver : null;
            if (driver != null && driver.Exists() && !driver.IsDead) driver.Task.DriveTo(_vehicle, me.Position, 15f, 25f, DrivingStyle.Rushed);
            _lastDrive = Game.GameTime;
        }

        private void UpdateDriving(Ped me, int now)
        {
            CheckDowned();
            if (_peds.Count == 0) { Finish(); return; }
            bool there = _vehicle == null || !_vehicle.Exists() || _vehicle.Position.DistanceTo(me.Position) < 30f;
            if (!there && now - _stageAt < DriveTimeoutMs)
            {
                if (now - _lastDrive > 5000) Drive(me); // you keep moving: follow you
                return;
            }
            // Out of the car and at your side, in your group like bodyguards.
            PedGroup group = me.PedGroup;
            foreach (Ped p in _peds)
            {
                if (p.IsInVehicle()) p.Task.LeaveVehicle(LeaveVehicleFlags.None);
                if (group != null && group.Exists() && !group.Contains(p)) { group.Add(p, false); p.NeverLeavesGroup = true; }
                else if (group == null || !group.Exists()) p.Task.FightAgainstHatedTargets(60f);
            }
            if (_vehicle != null && _vehicle.Exists()) _vehicle.IsPersistent = false; // the car stays where they left it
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
            PedGroup group = me.PedGroup;
            foreach (Ped p in _peds)
            {
                p.NeverLeavesGroup = false;
                if (group != null && group.Exists() && group.Contains(p)) group.Remove(p);
                if (p.AttachedBlip != null && p.AttachedBlip.Exists()) p.AttachedBlip.Delete();
                p.Task.WanderAround();
            }
            _stage = Stage.Leaving;
            _stageAt = now;
        }

        private void UpdateLeaving(Ped me, int now)
        {
            bool allGone = true;
            foreach (Ped p in _peds) if (p != null && p.Exists() && p.Position.DistanceTo(me.Position) < 80f && !(now - _stageAt > LeaveMs)) allGone = false;
            if (allGone) Finish();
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
                _peds.RemoveAt(i);
                if (i < _with.Count) _with.RemoveAt(i);
            }
        }

        private void Finish()
        {
            foreach (Ped p in _peds)
            {
                if (p == null || !p.Exists()) continue;
                if (p.AttachedBlip != null && p.AttachedBlip.Exists()) p.AttachedBlip.Delete();
                _registry.Despawn(p);
            }
            if (_vehicle != null && _vehicle.Exists()) _registry.Despawn(_vehicle);
            Reset();
        }

        private void Reset()
        {
            _peds.Clear(); _team.Clear(); _with.Clear();
            foreach (Model m in _models) m.MarkAsNoLongerNeeded();
            _models.Clear();
            _vehicle = null;
            _stage = Stage.Idle;
        }

        /// <summary>After Registry.DeleteAll (a mission, a switch): the peds are gone already.</summary>
        public void Forget() { Reset(); }
    }
}
