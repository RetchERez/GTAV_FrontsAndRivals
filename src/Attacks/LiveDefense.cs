// Fronts & Rivals: the live defense. When you're within 300 m of a front during its attack window,
// the crew's squad drives in from a road ~400 m away, gets out and pushes for the door; you fight beside your guards.
//   - One line at the top of the screen (FightHud): attackers left, front integrity (100 -> 0)
//   - Integrity drops 1/s per attacker within 20 m of the door while no guard of yours is alive within 25 m
//   - Win: every attacker dead or fled. Lose: integrity reaches 0.
//   - The leader is a real ped who flees below 30% squad strength. Kill them and they're gone for good.
//   - You die, leave beyond 500 m, or a mission starts: peds go and the rest is auto-resolved. You never lose
//     a front just because you died.
//   - Attackers who can't get there (a blocked car, a fence) are brought closer out of your sight, twice at most; then
//     they give up, so the fight never waits for somebody who isn't coming.
//   - Police (INI): 90 s in, a police incident is created on the attackers.
// A state machine stepped every 0.5 s from the Streamer job; no Wait loops.
using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using GTA.Native;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using FrontsAndRivals.Spawn;

namespace FrontsAndRivals.Attacks
{
    public sealed class LiveDefense
    {
        public sealed class Result
        {
            public bool Finished;          // fought to the end (else aborted: auto-resolve the rest)
            public bool DefendersWon;
            public int AttackersLost;
            public int AttackersLeft;
            public int AttackersFled;
            public bool Routed;          // the last of them broke and ran together (not just a wounded man or two)
            public bool LeaderKilled;
            public bool LeaderEscaped;
            public Dictionary<int, int> KillsByGuard = new Dictionary<int, int>();
        }

        private enum Stage { Loading, Driving, Fighting, Over }

        private const float DoorRadius = 20f, GuardRadius = 25f, AbortRange = 500f, ArriveRange = 30f, LeaderGoneRange = 180f, DriveByFrom = 120f, DriveByReach = 130f;
        private const int LoadTimeoutMs = 8000, StuckMs = 8000, MaxDriveMs = 90000;
        private const int FightTimeoutMs = 6 * 60000;   // a fight that runs this long is over: you still hold the front
        private const int PushEveryMs = 4000;           // re-send attackers who aren't near the door
        private const float PushRange = 45f;            // closer than this to the door: they fight on their own
        private const int LeaderFleeMaxMs = 30000;      // a fleeing leader still nearby after this long has got away

        private readonly Registry _registry;
        private readonly Streamer _streamer;
        private bool _hudVisible;
        private int _hudAttackers;

        private Stage _stage = Stage.Over;
        private AttackState _attack;
        private FrontDef _front;
        private CrewDef _crew;
        private CrewMember _leaderMember;
        private bool _police, _driveBy;
        private Vector3 _door;
        private Vector3 _spawn;
        private float _spawnHeading;

        private readonly List<Model> _models = new List<Model>();
        private int _loadStarted, _started, _lastIntegrityTick, _lastPush, _leaderFleeStart;
        private readonly Dictionary<Vehicle, int> _stuckSince = new Dictionary<Vehicle, int>();
        private readonly List<Blip> _pedBlips = new List<Blip>();
        private List<string> _convoy = new List<string>();
        private int _tier;
        private readonly List<Dressing> _dress = new List<Dressing>();

        /// <summary>Street heat now (Main supplies it): part of how hard a crew comes for you.</summary>
        public Func<int> Heat;
        private int _grudge;
        private bool _explosiveGiven;
        /// <summary>How much a crew hates you right now (Main sets it): angrier crews bring heavier guns.</summary>
        public Func<string, int> Grudge;
        private readonly List<Vehicle> _cars = new List<Vehicle>();
        private readonly List<Ped> _attackers = new List<Ped>();
        private readonly HashSet<Ped> _counted = new HashSet<Ped>();
        private Ped _leader;
        private bool _leaderFleeing;
        private readonly HashSet<Ped> _fleeing = new HashSet<Ped>(); // broke and ran: out of the fight, getting away
        private readonly HashSet<Ped> _drivingBy = new HashSet<Ped>();        // passengers shooting from the car
        private readonly Dictionary<Ped, WeaponHash> _guns = new Dictionary<Ped, WeaponHash>(); // the gun each of them was given
        private readonly Dictionary<Vehicle, int> _unloaded = new Dictionary<Vehicle, int>(); // cars told to empty, and when: no more shooting from them
        private sealed class Progress { public float Best = float.MaxValue; public int Since, Moves, Idle; }
        private readonly Dictionary<Ped, Progress> _progress = new Dictionary<Ped, Progress>(); // how far each of them has got
        private int _lastStragglers;
        private int _lastMorale;
        private bool _routed;

        private bool Fleeing(Ped p) { return _fleeing.Contains(p) || (p == _leader && _leaderFleeing); }
        private int _incident;
        private float _integrity = 100f;
        private readonly Result _result = new Result();
        private readonly List<Blip> _blips = new List<Blip>();

        public LiveDefense(Registry registry, Streamer streamer)
        {
            _registry = registry;
            _streamer = streamer;
        }

        public bool Active { get { return _stage != Stage.Over; } }
        public string FrontId { get { return _front != null ? _front.Id : null; } }

        /// <summary>Starts the fight. Returns false if it can't (no spawn road found, budget full): auto-resolve instead.</summary>
        public bool Start(AttackState attack, FrontDef front, CrewDef crew, CrewMember leader, bool police, bool driveBy = true)
        {
            _attack = attack;
            _grudge = Grudge != null ? Grudge(crew.Id) : 0;
            _explosiveGiven = false;
            _front = front;
            _crew = crew;
            _leaderMember = leader;
            _police = police;
            _driveBy = driveBy;
            _door = new Vector3(front.Door.X, front.Door.Y, front.Door.Z);
            ClearLeftovers();
            ResetResult();
            if (!FindSpawn()) { Log.Write("LiveDefense: no road spawn found near " + front.Id); return false; }

            // Request models: one car model per car, ped models for the squad.
            _models.Clear();
            // The crew's own rides: Ironside on bikes (two up), the others in their signature cars.
            _tier = CrewDef.TierFor(_grudge, Heat != null ? Heat() : 0); // weak / normal / powerful rides by revenge intensity
            _convoy = crew.ConvoyPlan(attack.Squad, _tier);
            Log.Write("LiveDefense: " + crew.Id + " convoy tier " + _tier + ": " + string.Join(", ", _convoy.ToArray()));
            foreach (string vehicle in _convoy)
            {
                var vm = new Model(vehicle);
                if (!vm.IsValid || !vm.IsVehicle) Log.Write("LiveDefense: invalid vehicle model '" + vehicle + "'");
                _models.Add(vm);
            }
            _dress.Clear();
            for (int i = 0; i < attack.Squad; i++)
            {
                // Everyone in the crew's colour, the leader too.
                Dressing dr = i == 0 && leader != null ? Wardrobe.ForMember(crew, leader) : Wardrobe.ForCrew(crew.Id, front.Number * 53 + i * 7 + attack.Squad); // the leader dressed a step up
                _dress.Add(dr);
                _models.Add(new Model(dr != null ? Wardrobe.ModelName(dr) : (i == 0 && leader != null && leader.Model != null ? leader.Model : crew.Models[i % crew.Models.Count])));
            }
            foreach (Model m in _models) if (m.IsValid) m.Request();
            _loadStarted = Game.GameTime;
            _stage = Stage.Loading;
            Factions.Truce(false); // an attack on your front is a real fight, job or not
            _streamer.LiveFrontId = front.Id;
            Log.Write("LiveDefense: " + crew.Name + " x" + attack.Squad + " heading for " + front.Id);
            return true;
        }

        /// <summary>Deletes whatever is left of the previous fight (bodies, survivors, wrecks).</summary>
        private void ClearLeftovers()
        {
            foreach (Ped p in _attackers) if (p != null && p.Exists()) _registry.Despawn(p);
            foreach (Vehicle v in _cars) if (v != null && v.Exists()) _registry.Despawn(v);
            _attackers.Clear();
            _cars.Clear();
            ReleaseModels();
        }

        private void ReleaseModels()
        {
            foreach (Model m in _models) m.MarkAsNoLongerNeeded();
            _models.Clear();
        }

        private void ResetResult()
        {
            _result.Finished = false; _result.DefendersWon = false; _result.AttackersLost = 0; _result.AttackersLeft = 0; _result.AttackersFled = 0; _result.Routed = false;
            _result.LeaderKilled = false; _result.LeaderEscaped = false; _result.KillsByGuard.Clear();
            _cars.Clear(); _attackers.Clear(); _counted.Clear(); _leader = null; _leaderFleeing = false; _incident = 0; _integrity = 100f;
            _fleeing.Clear(); _drivingBy.Clear(); _guns.Clear(); _unloaded.Clear(); _progress.Clear(); _lastStragglers = 0; _lastMorale = 0; _routed = false;
            _stuckSince.Clear(); _lastPush = 0; _leaderFleeStart = 0;
        }

        /// <summary>A road ~400 m from the door, on the side away from you, so the convoy arrives unseen.</summary>
        private bool FindSpawn()
        {
            if (_front.ConvoySpawns.Count > 0)
            {
                Spot s = _front.ConvoySpawns[new Random().Next(_front.ConvoySpawns.Count)];
                _spawn = new Vector3(s.X, s.Y, s.Z);
                _spawnHeading = s.H;
                return true;
            }
            Vector3 player = Game.Player.Character.Position;
            Vector3 away = _door - player;
            away.Z = 0;
            if (away.Length() < 1f) away = new Vector3(1f, 0f, 0f);
            away.Normalize();
            for (int attempt = 0; attempt < 6; attempt++)
            {
                double ang = attempt * Math.PI / 3.0;
                var dir = new Vector3((float)(away.X * Math.Cos(ang) - away.Y * Math.Sin(ang)), (float)(away.X * Math.Sin(ang) + away.Y * Math.Cos(ang)), 0f);
                Vector3 probe = _door + dir * 400f;
                Vector3 road = GTA.World.GetNextPositionOnStreet(probe, true);
                float d = road.DistanceTo(_door);
                if (road != Vector3.Zero && d > 300f && d < 520f && road.DistanceTo(player) > 200f)
                {
                    _spawn = road;
                    Vector3 to = _door - road;
                    _spawnHeading = (float)(-Math.Atan2(to.X, to.Y) * 180.0 / Math.PI);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Every 0.5 s while active. Returns a result when the fight is over, otherwise null.</summary>
        public Result Update()
        {
            if (_stage == Stage.Over) return null;
            Ped player = Game.Player.Character;
            if (player.IsDead || player.Position.DistanceTo(_door) > AbortRange) return Abort("player " + (player.IsDead ? "died" : "left"));

            if (_stage == Stage.Loading)
            {
                bool all = true;
                foreach (Model m in _models) if (m.IsValid && !m.IsLoaded) all = false;
                if (!all && Game.GameTime - _loadStarted < LoadTimeoutMs) return null;
                SpawnConvoy();
                if (_attackers.Count == 0) return Abort("convoy failed to spawn");
                _stage = Stage.Driving;
                _started = Game.GameTime;
                _lastIntegrityTick = Game.GameTime;
                _hudAttackers = AliveAttackers();
                _hudVisible = true;
                return null;
            }

            CountCasualties();
            UpdateBlips();
            int alive = AliveAttackers();
            _hudAttackers = alive;

            if (_stage == Stage.Driving) UpdateDriving();
            PushToDoor();
            try { UpdateStragglers(player); } catch (Exception ex) { Log.Error("Stragglers", ex); }
            UpdatePedBlips();
            if (Game.GameTime - _started > FightTimeoutMs)
            {
                // You're here and the front still stands: they've had their chance, nobody takes it behind your back.
                Log.Write("LiveDefense: ran too long, " + AliveAttackers() + " give up");
                foreach (Ped p in _attackers) if (p != null && p.Exists() && !p.IsDead) _fleeing.Add(p);
                return Finish(true);
            }
            if (_police && _incident == 0 && Game.GameTime - _started > _crew.EffectivePoliceDelayMs) CallPolice();
            UpdateLeader(alive);
            try { UpdateMorale(); } catch (Exception ex) { Log.Error("Morale", ex); }
            alive = AliveAttackers();
            UpdateIntegrity();

            if (alive == 0) return Finish(true);
            if (_integrity <= 0f) return Finish(false);
            return null;
        }

        private void SpawnConvoy()
        {
            int squad = _attack.Squad;
            int cars = _convoy.Count;
            int carModel = 0, pedModel = cars;
            int placed = 0;
            for (int c = 0; c < cars && placed < squad; c++)
            {
                if (!_registry.CanSpawnVehicle || !_registry.CanSpawnPed) break;
                Model vm = _models[carModel + c];
                if (!vm.IsValid || !vm.IsVehicle || !vm.IsLoaded) continue;
                Vector3 pos = _spawn + new Vector3(0f, 0f, 0.5f) - HeadingVector(_spawnHeading) * (_crew.EffectiveConvoySpacing * c);
                Vehicle v = GTA.World.CreateVehicle(vm, pos, _spawnHeading);
                if (v == null) continue;
                _registry.Track(v, Markers.MakePlate(_front.Number, _crew.Id));
                CrewLooks.Paint(v, _crew.Id); // exactly the crew's colour, like its clothes
                // Tougher than a street car: full health (1000 is the documented max) and no blowing up from a single explosion.
                v.MaxHealth = 2000; v.Health = 2000;
                v.BodyHealth = 1000f; v.EngineHealth = 1000f; v.PetrolTankHealth = 1000f; Function.Call(Hash.SET_VEHICLE_EXPLODES_ON_HIGH_EXPLOSION_DAMAGE, v, false);
                v.PlaceOnGround();
                _cars.Add(v);
                int seats = Math.Min(_crew.SeatsOf(_convoy[c]), v.PassengerCapacity + 1);
                for (int seat = 0; seat < seats && placed < squad; seat++)
                {
                    if (!_registry.CanSpawnPed) break;
                    Model pm = _models[pedModel + placed];
                    if (!pm.IsLoaded) pm = _models[pedModel];
                    Ped ped = GTA.World.CreatePed(pm, pos + new Vector3(0, 0, 2f), _spawnHeading);
                    if (ped == null) continue;
                    if (placed < _dress.Count && pm == _models[pedModel + placed]) CrewLooks.Dress(ped, _crew.Id, placed == 0 && _leaderMember != null ? Wardrobe.MemberSeed(_leaderMember) : _front.Number * 53 + placed * 7 + _attack.Squad, placed == 0 && _leaderMember != null, _dress[placed], placed > 0 || _leaderMember == null); // masks up, except the leader: you see who's leading
                    ped.RelationshipGroup = Factions.CrewGroup(_crew.Id);
                    _registry.Track(ped);
                    ped.SetIntoVehicle(v, seat == 0 ? VehicleSeat.Driver : (VehicleSeat)(seat - 1));
                    // Bigger fronts and angrier crews bring heavier guns; the leader carries the best and a full vest;
                    // now and then one of them brings the crew's explosive (one per squad at most).
                    string gun = placed == 0 ? _crew.LeaderWeapon() : _crew.WeaponFor(_front.Number * 31 + placed, _front.Tier, _grudge, true);
                    _guns[ped] = Streamer.CrewWeapon(gun);
                    ped.Weapons.Give(_guns[ped], 300, true, true);
                    if (placed > 0 && !_explosiveGiven)
                    {
                        string boom = _crew.ExplosiveFor(_front.Number * 131 + placed + _attack.Squad);
                        if (boom != null)
                        {
                            _explosiveGiven = true;
                            bool launcher = boom == "rpg" || boom == "grenadelauncher";
                            ped.Weapons.Give(Streamer.CrewWeapon(boom), launcher ? 3 : 2, false, true);
                            Log.Write("LiveDefense: one of the " + _crew.Name + " brought a " + boom);
                        }
                    }
                    ped.Accuracy = _crew.EffectiveLiveAccuracy;
                    ped.Armor = placed == 0 ? 100 : _crew.EffectiveLiveArmor;
                    ped.MaxHealth = FrontsAndRivals.Rules.Stats.CrewHealth; // twice an ordinary ped, like everyone else's
                    ped.Health = ped.MaxHealth;
                    ped.BlockPermanentEvents = false;
                    Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 0, true);   // CA_USE_COVER
                    Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 5, true);   // CA_ALWAYS_FIGHT (citizenfx: CA_ALWAYS_FIGHT = 5)
                    if (seat > 0 && _driveBy && _crew.DriveBy)
                        Function.Call(Hash.SET_PED_COMBAT_ATTRIBUTES, ped, 2, true); // CA_DO_DRIVEBYS (passengers only)
                    Function.Call(Hash.SET_PED_FLEE_ATTRIBUTES, ped, 0, false);
                    _attackers.Add(ped);
                    if (placed == 0) _leader = ped;
                    // Bikers hold on until they get where they're going (NativeDB: 1 = never knocked off; 0 = the default).
                    if (vm.IsBike) Function.Call(Hash.SET_PED_CAN_BE_KNOCKED_OFF_VEHICLE, ped, 1);
                    placed++;
                }
                Ped driver = v.Driver;
                if (driver != null) driver.Task.DriveTo(v, _door, ArriveRange * 0.5f, _crew.EffectiveDriveSpeed, DrivingStyle.Rushed);
            }
            ReleaseModels();
            Log.Write("LiveDefense: convoy of " + _cars.Count + " cars, " + _attackers.Count + " attackers");
        }

        private static Vector3 HeadingVector(float heading)
        {
            double r = heading * Math.PI / 180.0;
            return new Vector3((float)-Math.Sin(r), (float)Math.Cos(r), 0f);
        }

        /// <summary>Cars that arrive, stall for 8 s or take over 90 s unload; everyone fights.</summary>
        private void UpdateDriving()
        {
            bool allOut = true;
            foreach (Vehicle v in _cars)
            {
                if (v == null || !v.Exists()) continue;
                bool occupied = false;
                foreach (Ped p in _attackers) if (p.Exists() && !p.IsDead && !Fleeing(p) && p.CurrentVehicle == v) occupied = true; // somebody getting away keeps the car
                if (!occupied) continue;
                allOut = false;
                float dist = v.Position.DistanceTo(_door);
                bool arrived = dist < ArriveRange;
                if (!arrived && _driveBy && _crew.DriveBy && dist < DriveByFrom && !_unloaded.ContainsKey(v))
                    StartPassengerDriveBy(v);
                bool slow = v.Speed < 1.5f;
                int since;
                if (!slow) _stuckSince.Remove(v);
                else if (!_stuckSince.TryGetValue(v, out since)) _stuckSince[v] = Game.GameTime;
                bool stuck = _stuckSince.TryGetValue(v, out since) && Game.GameTime - since > StuckMs;
                if (stuck && dist > 100f && BringCarCloser(v, Game.Player.Character)) continue;
                if (arrived || stuck || Game.GameTime - _started > MaxDriveMs) Unload(v);
            }
            if (allOut) _stage = Stage.Fighting;
        }

        /// <summary>Dead Kings approach: passengers (never the driver, who keeps driving) open fire from the car on the way
        /// in. Unload clears the task on arrival. Off with DriveBy=false in the INI.</summary>
        private void StartPassengerDriveBy(Vehicle v)
        {
            try
            {
                Ped driver = v.Driver, target = null;
                foreach (Ped p in _attackers)
                {
                    if (p == null || !p.Exists() || p.IsDead || p == driver || p.CurrentVehicle != v || _drivingBy.Contains(p)) continue;
                    if (target == null) target = DriveByTarget(v.Position);
                    if (target == null) return; // nobody in reach yet: looked at again next time
                    _drivingBy.Add(p);
                    // Long guns can't be fired from a car seat: a machine pistol for the ride, their own gun back when they get out.
                    if (!FiresFromSeat(OwnGun(p)))
                        p.Weapons.Give(WeaponHash.MicroSMG, 120, true, true);
                    // NativeDB: TASK_DRIVE_BY(ped, targetPed, targetVehicle, x, y, z, range, frequency %, p8, firingPattern).
                    // With a target ped, x/y/z are an offset from them, not a place on the map.
                    Function.Call(Hash.TASK_DRIVE_BY, p, target, 0, 0f, 0f, 0f, DriveByReach, 100, false, (uint)FiringPattern.BurstFireDriveby);
                }
            }
            catch (Exception ex) { Log.Error("DriveBy", ex); }
        }

        private WeaponHash OwnGun(Ped p) { WeaponHash gun; return _guns.TryGetValue(p, out gun) ? gun : WeaponHash.Pistol; }

        private static bool FiresFromSeat(WeaponHash gun) { return gun == WeaponHash.MicroSMG || gun == WeaponHash.Pistol || gun == WeaponHash.CombatPistol; }

        /// <summary>You (never while you work a job) or whichever of your guards is nearest the car, within reach of it.</summary>
        private Ped DriveByTarget(Vector3 from)
        {
            Ped me = Game.Player.Character;
            Ped best = null;
            float bestD = DriveByReach;
            if (!Working.Active && me != null && me.Exists() && !me.IsDead && me.Position.DistanceTo(_door) < 80f)
            {
                float dm = me.Position.DistanceTo(from);
                if (dm < bestD) { bestD = dm; best = me; }
            }
            foreach (KeyValuePair<GuardState, Ped> kv in _streamer.GuardPedsAt(_front.Id))
            {
                Ped gp = kv.Value;
                if (gp == null || !gp.Exists() || gp.IsDead) continue;
                float dg = gp.Position.DistanceTo(from);
                if (dg < bestD) { bestD = dg; best = gp; }
            }
            return best;
        }

        private void Unload(Vehicle v)
        {
            // Told once, and again only if they're still sitting there: repeating it twice a second can restart the climb out.
            int told;
            if (_unloaded.TryGetValue(v, out told) && Game.GameTime - told < 4000) return;
            _unloaded[v] = Game.GameTime;
            int firing = 0, riding = 0;
            foreach (Ped p in _attackers)
            {
                if (!p.Exists() || p.IsDead || Fleeing(p) || p.CurrentVehicle != v) continue;
                if (_drivingBy.Remove(p))
                {
                    riding++;
                    if (p.IsDoingDriveBy) firing++;
                    p.Task.ClearAll();
                    WeaponHash own = OwnGun(p);
                    if (!FiresFromSeat(own)) p.Weapons.Remove(WeaponHash.MicroSMG); // only ever the one lent for the ride
                    p.Weapons.Select(own);
                }
                else p.Task.ClearAll();
                Function.Call(Hash.SET_PED_CAN_BE_KNOCKED_OFF_VEHICLE, p, 0);
                p.Task.LeaveVehicle(v, false);
                p.AlwaysKeepTask = true;
            }
            if (riding > 0) Log.Write("LiveDefense: drive-by, " + firing + " of " + riding + " passengers were firing on arrival");
        }

        /// <summary>Attackers on foot head for the door; once close, they fight whoever they hate (you and your guards).</summary>
        private void PushToDoor()
        {
            if (Game.GameTime - _lastPush < PushEveryMs) return;
            _lastPush = Game.GameTime;
            foreach (Ped p in _attackers)
            {
                if (p == null || !p.Exists() || p.IsDead || Fleeing(p)) continue;
                if (p.IsInVehicle()) continue;
                if (p.Position.DistanceTo(_door) > PushRange)
                {
                    if (!p.IsInCombat) p.Task.RunTo(_door, false, -1);
                }
                else if (!p.IsInCombat)
                {
                    // Nobody to fight from here: every other time they move up to the door instead of standing around.
                    if (Track(p).Idle++ % 2 == 1 && p.Position.DistanceTo(_door) > DoorRadius * 0.5f) p.Task.RunTo(_door, false, -1);
                    else p.Task.FightAgainstHatedTargets(80f);
                }
            }
        }

        private Progress Track(Ped p)
        {
            Progress t;
            if (!_progress.TryGetValue(p, out t)) _progress[p] = t = new Progress { Since = Game.GameTime };
            return t;
        }

        /// <summary>Once a second: whoever isn't getting any nearer to the door is brought closer, out of your sight. After
        /// two times they give up and are out of the fight, so it never waits for somebody who can't get there.</summary>
        private void UpdateStragglers(Ped me)
        {
            int now = Game.GameTime;
            if (now - _lastStragglers < 1000) return;
            _lastStragglers = now;
            foreach (Ped p in _attackers)
            {
                if (p == null || !p.Exists() || p.IsDead || Fleeing(p)) continue;
                float far = p.Position.DistanceTo(_door), toMe = p.Position.DistanceTo(me.Position);
                Progress t = Track(p);
                if (far < t.Best - 5f) { t.Best = far; t.Since = now; continue; }
                bool here = p.IsInCombat && (toMe < 80f || far < 80f);
                if (here || far <= DoorRadius) { t.Since = now; continue; }
                bool inCar = p.IsInVehicle();
                if (!StreamRules.Straggling(far, now - t.Since, toMe, here, inCar)) continue;
                if (p.IsOnScreen && toMe < 120f) continue; // never in front of your eyes: you can see them, so you can get them
                if (t.Moves >= StreamRules.MaxCatchUps)
                {
                    Log.Write("LiveDefense: one of them can't get here (" + (int)far + " m away) and gives up");
                    _fleeing.Add(p);
                    if (p == _leader) { _leaderFleeing = true; _leaderFleeStart = now; }
                    Retreat(new List<Ped> { p });
                    continue;
                }
                if (inCar && BringCarCloser(p.CurrentVehicle, me)) continue;
                t.Moves++;
                t.Since = now;
                Vector3 at;
                float heading;
                if (!FindNearDoor(me, 40f, far, out at, out heading)) continue;
                p.Task.ClearAllImmediately(); // out of the car too
                Function.Call(Hash.SET_PED_CAN_BE_KNOCKED_OFF_VEHICLE, p, 0);
                if (_drivingBy.Remove(p)) { if (!FiresFromSeat(OwnGun(p))) p.Weapons.Remove(WeaponHash.MicroSMG); p.Weapons.Select(OwnGun(p)); }
                p.Position = at;
                p.Heading = heading;
                t.Best = at.DistanceTo(_door);
                p.Task.RunTo(_door, false, -1);
                Log.Write("LiveDefense: one of them was stuck " + (int)far + " m away, carrying on from " + (int)t.Best + " m");
            }
        }

        /// <summary>A car that can't get through carries on from a street near the front, out of your sight. Once per car;
        /// false when it can't be done (nobody driving, in your sight, no street), and then they go on foot.</summary>
        private bool BringCarCloser(Vehicle v, Ped me)
        {
            if (v == null || !v.Exists() || !v.IsDriveable || !_cars.Contains(v)) return false;
            Ped driver = v.Driver;
            if (driver == null || !driver.Exists() || driver.IsDead || Fleeing(driver) || Track(driver).Moves > 0) return false;
            if (v.IsOnScreen && v.Position.DistanceTo(me.Position) < 120f) return false;
            float far = v.Position.DistanceTo(_door);
            Vector3 at;
            float heading;
            if (!FindNearDoor(me, 60f, far, out at, out heading)) return false;
            v.Position = at + new Vector3(0f, 0f, 0.5f);
            v.Heading = heading;
            v.PlaceOnGround();
            _stuckSince.Remove(v);
            _unloaded.Remove(v);
            foreach (Ped p in _attackers)
            {
                if (p == null || !p.Exists() || p.IsDead || p.CurrentVehicle != v) continue;
                Progress t = Track(p);
                t.Moves++; t.Since = Game.GameTime; t.Best = at.DistanceTo(_door);
            }
            driver.Task.DriveTo(v, _door, ArriveRange * 0.5f, _crew.EffectiveDriveSpeed, DrivingStyle.Rushed);
            Log.Write("LiveDefense: a car was held up " + (int)far + " m away, carrying on from " + (int)at.DistanceTo(_door) + " m");
            return true;
        }

        /// <summary>A street near the front with a short way to the door: out of your sight, not right beside you, with
        /// nothing parked on it, and nearer than they are now.</summary>
        private bool FindNearDoor(Ped me, float near, float far, out Vector3 at, out float heading)
        {
            var spots = new List<Vector3>();
            var headings = new List<float>();
            var straight = new List<float>();
            var byRoad = new List<float>();
            var seen = new List<bool>();
            foreach (float ring in new[] { near + 20f, near + 60f })
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4.0;
                    var pos = new OutputArgument();
                    var dir = new OutputArgument();
                    if (!Function.Call<bool>(Hash.GET_NTH_CLOSEST_VEHICLE_NODE_FAVOUR_DIRECTION, _door.X + (float)Math.Cos(a) * ring, _door.Y + (float)Math.Sin(a) * ring, _door.Z,
                                             _door.X, _door.Y, _door.Z, 1, pos, dir, 0, 3f, 0f)) continue;
                    Vector3 p = pos.GetResult<Vector3>();
                    if (p == Vector3.Zero) continue;
                    spots.Add(p);
                    headings.Add(dir.GetResult<float>());
                    straight.Add(p.DistanceTo(_door));
                    byRoad.Add(Function.Call<float>(Hash.CALCULATE_TRAVEL_DISTANCE_BETWEEN_POINTS, p.X, p.Y, p.Z, _door.X, _door.Y, _door.Z));
                    seen.Add(Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, p.X, p.Y, p.Z, 3f) || p.DistanceTo(me.Position) < 35f
                             || GTA.World.GetNearbyVehicles(p, 5f).Length > 0 || GTA.World.GetNearbyPeds(p, 2f).Length > 0);
                }
            int best = EscortRules.BestStart(straight, byRoad, seen, near, Math.Min(far, near + 100f));
            at = best < 0 ? Vector3.Zero : spots[best];
            heading = best < 0 ? 0f : headings[best];
            return best >= 0;
        }

        /// <summary>Small blips on every attacker on foot, however far away, so nobody has to hunt blind.</summary>
        private void UpdatePedBlips()
        {
            for (int i = _pedBlips.Count; i < _attackers.Count; i++) _pedBlips.Add(null);
            for (int i = 0; i < _attackers.Count; i++)
            {
                Ped p = _attackers[i];
                bool show = p != null && p.Exists() && !p.IsDead && !p.IsInVehicle() && !(Fleeing(p) && p.Position.DistanceTo(_door) > 200f);
                if (show && _pedBlips[i] == null)
                {
                    Blip b = p.AddBlip();
                    b.Color = (BlipColor)_crew.BlipColor; // the crew's own colour, like its fronts on the map
                    b.Scale = 0.7f;
                    b.Name = _crew.Name;
                    _pedBlips[i] = b;
                }
                else if (!show && _pedBlips[i] != null) { if (_pedBlips[i].Exists()) _pedBlips[i].Delete(); _pedBlips[i] = null; }
            }
        }

        private int AliveAttackers()
        {
            int n = 0;
            foreach (Ped p in _attackers) if (p != null && p.Exists() && !p.IsDead && !Fleeing(p)) n++; // still fighting
            return n;
        }

        /// <summary>Count each death once: who killed whom, and the leader.</summary>
        private void CountCasualties()
        {
            foreach (Ped p in _attackers)
            {
                if (p == null || _counted.Contains(p)) continue;
                if (!p.Exists())
                {
                    _counted.Add(p);
                    if (p == _leader && _leaderFleeing) _result.LeaderEscaped = true; // deleted while fleeing = got away
                    continue;
                }
                if (!p.IsDead) continue;
                _fleeing.Remove(p);
                _counted.Add(p);
                _result.AttackersLost++;
                if (p == _leader) _result.LeaderKilled = true;
                Ped killer = p.Killer as Ped;
                GuardState g = _streamer.GuardForPed(killer);
                if (g != null)
                {
                    int k;
                    _result.KillsByGuard.TryGetValue(g.Id, out k);
                    _result.KillsByGuard[g.Id] = k + 1;
                }
            }
        }

        /// <summary>Below 30% strength the leader runs. Out of range while fleeing = escaped.</summary>
        private void UpdateLeader(int alive)
        {
            if (_leader == null || !_leader.Exists() || _leader.IsDead) return;
            if (!_leaderFleeing && alive <= Math.Max(1, (int)Math.Floor(_attack.Squad * 0.3)) && _attack.Squad > 1)
            {
                _leaderFleeing = true;
                _leaderFleeStart = Game.GameTime;
                try { Retreat(new List<Ped> { _leader }); } catch (Exception ex) { Log.Error("Leader retreat", ex); _leader.Task.FleeFrom(Game.Player.Character, -1); } // a car if there's one close, on foot if not
                Log.Write("LiveDefense: leader is running");
            }
            if (_leaderFleeing && (_leader.Position.DistanceTo(_door) > LeaderGoneRange || (Game.GameTime - _leaderFleeStart > LeaderFleeMaxMs && !_leader.IsOnScreen))) // got away: far off, or out of sight after a while
            {
                _result.LeaderEscaped = true;
                _counted.Add(_leader);
                _registry.Despawn(_leader);
            }
        }

        /// <summary>Once a second: a badly hurt attacker makes a run for it, and when you and your people outnumber the
        /// last few two to one they all break and run. Anyone who runs gets away by car (theirs or any nearby) or on foot,
        /// and is out of the fight: when nobody's left fighting, the front has held.</summary>
        private void UpdateMorale()
        {
            if (Game.GameTime - _lastMorale < 1000) return;
            _lastMorale = Game.GameTime;
            var runners = new List<Ped>();
            foreach (Ped p in _attackers)
            {
                if (p == null || !p.Exists() || p.IsDead || Fleeing(p) || p == _leader) continue; // the leader has his own rule
                if (p.IsInVehicle()) continue; // still arriving
                if (StreamRules.Hurt(p.Health, p.MaxHealth)) runners.Add(p);
            }
            int fighting = AliveAttackers() - runners.Count;
            if (!_routed && StreamRules.Rout(Defenders(), fighting, _stage == Stage.Fighting))
            {
                _routed = true;
                foreach (Ped p in _attackers)
                    if (p != null && p.Exists() && !p.IsDead && !Fleeing(p) && !runners.Contains(p)) runners.Add(p);
                if (_leader != null && runners.Contains(_leader)) { _leaderFleeing = true; _leaderFleeStart = Game.GameTime; }
                FrontsAndRivals.UI.OnScreen.Subtitle(Lang.T("attack.live.breaking", "crew", _crew.Tagged), 4000);
                Log.Write("LiveDefense: outnumbered, the rest broke and ran");
            }
            if (runners.Count == 0) return;
            foreach (Ped p in runners) _fleeing.Add(p);
            Retreat(runners);
            Log.Write("LiveDefense: " + runners.Count + " running");
        }

        /// <summary>You (if you're in it) and your living guards and bodyguards near the front.</summary>
        private int Defenders()
        {
            Ped me = Game.Player.Character;
            int n = me.IsAlive && me.Position.DistanceTo(_door) < 90f ? 1 : 0;
            foreach (Ped p in GTA.World.GetNearbyPeds(_door, 90f))
                if (p != null && p.Exists() && !p.IsDead && p.RelationshipGroup == Factions.Guards && _registry.Owns(p)) n++;
            return n;
        }

        private void UpdateIntegrity()
        {
            int now = Game.GameTime;
            if (now - _lastIntegrityTick < 1000) return;
            float seconds = (now - _lastIntegrityTick) / 1000f;
            _lastIntegrityTick = now;
            int near = 0;
            foreach (Ped p in _attackers) if (p.Exists() && !p.IsDead && !Fleeing(p) && p.Position.DistanceTo(_door) < DoorRadius) near++;
            if (near == 0) return;
            foreach (KeyValuePair<GuardState, Ped> kv in _streamer.GuardPedsAt(_front.Id))
                if (kv.Value.Position.DistanceTo(_door) < GuardRadius) return; // a guard is holding the door
            _integrity = Math.Max(0f, _integrity - near * seconds);
        }

        private void CallPolice()
        {
            foreach (Ped p in _attackers)
            {
                if (!p.Exists() || p.IsDead) continue;
                var outId = new OutputArgument();
                // dispatch service 1 = police (community notes in NativeDB; confirm in game)
                if (Function.Call<bool>(Hash.CREATE_INCIDENT_WITH_ENTITY, 1, p, 3, 0f, outId, 0, 0)) _incident = outId.GetResult<int>();
                Log.Write("LiveDefense: police incident " + _incident);
                return;
            }
        }

        private void UpdateBlips()
        {
            // Red car blips once the convoy is within sight of your guards (120 m).
            for (int i = _blips.Count; i < _cars.Count; i++) _blips.Add(null);
            for (int i = 0; i < _cars.Count; i++)
            {
                Vehicle v = _cars[i];
                bool show = v != null && v.Exists() && v.Position.DistanceTo(_door) < 120f && v.IsDriveable;
                if (show && _blips[i] == null)
                {
                    Blip b = v.AddBlip();
                    b.Sprite = BlipSprite.PersonalVehicleCar;
                    b.Color = (BlipColor)_crew.BlipColor;
                    b.Name = _crew.Name;
                    _blips[i] = b;
                }
                else if (!show && _blips[i] != null) { if (_blips[i].Exists()) _blips[i].Delete(); _blips[i] = null; }
            }
        }

        private Result Finish(bool won)
        {
            _result.Finished = true;
            _result.DefendersWon = won;
            _result.AttackersLeft = AliveAttackers();
            int fled = 0;
            foreach (Ped p in _fleeing) if (p != null && p != _leader && (!p.Exists() || !p.IsDead)) fled++;
            _result.AttackersFled = fled;
            _result.Routed = _routed;
            if (!_result.LeaderKilled && won && _leaderMember != null) _result.LeaderEscaped = true;
            Log.Write("LiveDefense: over, " + (won ? "held" : "lost") + ", attackers lost " + _result.AttackersLost + (fled > 0 ? ", fled " + fled : ""));
            End(won);
            return _result;
        }

        /// <summary>Stops early: the remaining squad is auto-resolved by the Director.</summary>
        public Result Abort(string why)
        {
            if (_stage == Stage.Over) return null;
            CountCasualties();
            _result.Finished = false;
            // Nobody spawned yet (still loading, or the convoy failed): the whole squad is still out there.
            _result.AttackersLeft = _attackers.Count == 0 ? _attack.Squad : AliveAttackers();
            Log.Write("LiveDefense: aborted (" + why + "), " + _result.AttackersLeft + " attackers left to auto-resolve");
            End(false);
            return _result;
        }

        private void End(bool won)
        {
            _stage = Stage.Over;
            _hudVisible = false;
            ReleaseModels();
            foreach (Blip b in _blips) if (b != null && b.Exists()) b.Delete();
            _blips.Clear();
            foreach (Blip b in _pedBlips) if (b != null && b.Exists()) b.Delete();
            _pedBlips.Clear();
            if (_incident != 0) { Function.Call(Hash.DELETE_INCIDENT, _incident); _incident = 0; }
            // Survivors get away: into the nearest car they can (their own, or anyone's), or on foot. Bodies and wrecks
            // are cleaned up as the front streams out (registry owns them all).
            var survivors = new List<Ped>();
            foreach (Ped p in _attackers) if (p != null && p.Exists() && !p.IsDead) survivors.Add(p);
            try { Retreat(survivors); } catch (Exception ex) { Log.Error("Retreat", ex); } // the fight always ends cleanly
            _streamer.SetFighting(_front.Id, false);
            _streamer.LiveFrontId = null;
            _cleanupAfter = Game.GameTime + 90000;
        }

        private int _cleanupAfter;

        /// <summary>Survivors trying to get away: each car they can reach (their own first, then the nearest drivable car
        /// anyone has left on the street, pulling the driver out if they must) takes as many as it seats, the first in
        /// drives off; whoever is left runs. Never your car.</summary>
        private void Retreat(List<Ped> people)
        {
            Ped me = Game.Player.Character;
            Vehicle mine = me.CurrentVehicle ?? me.LastVehicle;
            var cars = new List<Vehicle>();
            foreach (Vehicle v in _cars) if (v != null && v.Exists() && v.IsDriveable && !v.IsDead) cars.Add(v);
            var seats = new Dictionary<int, int>();
            foreach (Ped p in people)
            {
                if (p == null || !p.Exists() || p.IsDead) continue;
                p.Task.ClearAll();
                p.BlockPermanentEvents = true; // getting away, not fighting
                if (p.IsInVehicle() && p.CurrentVehicle.IsDriveable && p.CurrentVehicle.Driver == p)
                {
                    p.Task.CruiseWithVehicle(p.CurrentVehicle, 35f, DrivingStyle.Rushed);
                    continue;
                }
                Vehicle car = NearestFreeCar(p, cars, seats, mine);
                if (car == null) { p.Task.FleeFrom(me, -1); continue; }
                int taken;
                seats.TryGetValue(car.Handle, out taken);
                seats[car.Handle] = taken + 1;
                var flags = EnterVehicleFlags.ResumeIfInterupted | EnterVehicleFlags.JackAnyone;
                if (taken == 0)
                {
                    using (var seq = new TaskSequence())
                    {
                        seq.AddTask.EnterVehicle(car, VehicleSeat.Driver, 15000, 2f, flags);
                        seq.AddTask.CruiseWithVehicle(car, 35f, DrivingStyle.Rushed);
                        seq.Close();
                        p.Task.PerformSequence(seq);
                    }
                }
                else p.Task.EnterVehicle(car, VehicleSeat.Any, 15000, 2f, flags);
                if (!cars.Contains(car)) cars.Add(car);
            }
        }

        /// <summary>Their own convoy cars first, then any drivable car within 40 m; one with a seat left; never yours, a
        /// police car, a wreck, or a car a mission or another mod is using.</summary>
        private Vehicle NearestFreeCar(Ped p, List<Vehicle> own, Dictionary<int, int> seats, Vehicle mine)
        {
            Vehicle best = null;
            float bestD = float.MaxValue;
            var pool = new List<Vehicle>(own);
            foreach (Vehicle v in GTA.World.GetNearbyVehicles(p.Position, 40f)) if (!pool.Contains(v)) pool.Add(v);
            foreach (Vehicle v in pool)
            {
                if (v == null || !v.Exists() || v.IsDead || !v.IsDriveable || v == mine) continue;
                if (Function.Call<bool>(Hash.IS_VEHICLE_SIREN_ON, v) || v.ClassType == VehicleClass.Emergency) continue;
                if (!own.Contains(v) && Function.Call<bool>(Hash.IS_ENTITY_A_MISSION_ENTITY, v)) continue;
                int taken;
                seats.TryGetValue(v.Handle, out taken);
                if (taken >= v.PassengerCapacity + 1) continue;
                float d = v.Position.DistanceTo(p.Position) - (own.Contains(v) ? 15f : 0f); // their own car counts as closer
                if (d < bestD && v.Position.DistanceTo(p.Position) < 60f) { bestD = d; best = v; }
            }
            return best;
        }

        /// <summary>Every 0.5 s: removes the fight's leftovers once they're off screen or a minute has passed.</summary>
        public void Cleanup()
        {
            if (_stage != Stage.Over) return;
            if (_attackers.Count == 0 && _cars.Count == 0) return;
            bool late = Game.GameTime > _cleanupAfter;
            for (int i = _attackers.Count - 1; i >= 0; i--)
            {
                Ped p = _attackers[i];
                if (p == null || !p.Exists()) { _attackers.RemoveAt(i); continue; }
                float far = p.Position.DistanceTo(Game.Player.Character.Position);
                // Gone once they've got away: well clear of you, or out of sight at a distance (never right beside you).
                if (late || far > 150f || (!p.IsOnScreen && far > 60f) || p.IsDead && !p.IsOnScreen) { _registry.Despawn(p); _attackers.RemoveAt(i); }
            }
            for (int i = _cars.Count - 1; i >= 0; i--)
            {
                Vehicle v = _cars[i];
                if (v == null || !v.Exists()) { _cars.RemoveAt(i); continue; }
                float vfar = v.Position.DistanceTo(Game.Player.Character.Position);
                if (late || vfar > 150f || (!v.IsOnScreen && vfar > 60f)) { _registry.Despawn(v); _cars.RemoveAt(i); }
            }
        }

        /// <summary>What the fight's line at the top of the screen says now, or null.</summary>
        public string HudText { get; private set; }

        /// <summary>Every tick: the fight's line, with the front's name in its owner's colour like the attack timer.</summary>
        public void Draw()
        {
            HudText = _hudVisible && _front != null ? Lang.T("attack.live.hud", "count", _hudAttackers,
                "front", Paint.Of(Paint.OwnerOf != null ? Paint.OwnerOf(_front.Id) : null, Paint.Place(_front.ShortName.ToUpperInvariant())), "pct", (int)System.Math.Round(_integrity)) : null;
            UI.FightHud.Draw(HudText);
        }

        /// <summary>A mission started or the script stopped: drop everything (the registry deletes the entities).</summary>
        public void ForceClear()
        {
            _hudVisible = false;
            ReleaseModels();
            foreach (Blip b in _pedBlips) if (b != null && b.Exists()) b.Delete();
            _pedBlips.Clear();
            foreach (Blip b in _blips) if (b != null && b.Exists()) b.Delete();
            _blips.Clear();
            if (_incident != 0) { Function.Call(Hash.DELETE_INCIDENT, _incident); _incident = 0; }
            _attackers.Clear();
            _cars.Clear();
            _drivingBy.Clear(); _guns.Clear(); _unloaded.Clear();
            _streamer.LiveFrontId = null;
            _stage = Stage.Over;
        }
    }
}
