// Fronts & Rivals dev tools: "Full Test", the rest of Auto-Test. After the fights it goes through everything else the
// mod does: the files and languages, every Office page in all 14 languages, the messages, hiring, guns and vests, your
// crew's colour, the front perks, bodyguards, a called-in crew, street crews, peace while you work a job, a rival
// front's warning, and reading the save back. It takes pictures of what only an eye can judge.
// Each stage is started once, then asked twice a second whether it's done; one failing never stops the next.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;
using FrontsAndRivals.Spawn;
using FrontsAndRivals.UI;

namespace FrontsAndRivals.Dev
{
    public sealed partial class AutoTest
    {
        private sealed class Stage
        {
            public string Title;
            public int Seconds;        // longest it may take
            public Action Start;
            public Func<bool> Done;    // true once it has written its results
        }

        // Fourteen fronts for the test: enough for two bodyguards, and every kind of perk.
        private static readonly string[] TestFronts =
        {
            "carwash_handson", "autoshop_atomic", "cafe_noodleexchange", "depot_fridgit", "mall_chamberlain", "liquor_brewersdrop",
            "shop_krapea", "motel_alta", "bar_himen", "motel_bilingsgate", "factory_bagco", "factory_pisswasser", "jewelry_discountjewels", "liquor_brouge"
        };

        private const string TestJob = "Full Test";

        private bool _full, _quick; // quick: the short one, with only some of the stages (full is on too)
        private string TestName { get { return _quick ? "Quick Test" : _full ? "Full Test" : "Auto-Test"; } }
        private readonly List<Stage> _stages = new List<Stage>();
        private int _stageNo = -1, _stageStart, _mark;
        private readonly List<Action> _undo = new List<Action>();  // puts back what a stage borrowed, also when it's cut short
        private readonly List<Action> _atEnd = new List<Action>(); // put back once, after everything
        private readonly List<string> _notes = new List<string>();
        private int _pictures, _peakPeds, _peakVehicles, _errorsBefore;
        private string _before, _pictureTrouble;
        private FrontDef _rival;
        private Vehicle _car;

        private string Folder { get { return Path.GetDirectoryName(_h.SavePath()); } }
        private string PictureFolder { get { return Path.Combine(Folder, _quick ? "quick-test-pictures" : "test-pictures"); } }
        private int InStage { get { return Game.GameTime - _stageStart; } }

        private void Note(string what) { _notes.Add(what); Log.Write("AutoTest: NOTE " + what); }

        private void Undo() // newest first
        {
            for (int i = _undo.Count - 1; i >= 0; i--) { try { _undo[i](); } catch (Exception ex) { Log.Error("Full Test undo", ex); } }
            _undo.Clear();
        }

        private void Picture(string name)
        {
            if (!_full) return;
            try
            {
                string r = GamePicture.Take(Path.Combine(PictureFolder, (_pictures + 1).ToString("00") + " " + name + ".jpg"));
                if (r == "ok") { _pictures++; return; }
                _pictureTrouble = r == "black" ? "Some pictures came out black and were skipped. Set the game to Windowed Borderless to get them."
                                               : "Some pictures were skipped because the game wasn't the window in front.";
            }
            catch (Exception ex) { _pictureTrouble = "Some pictures couldn't be taken (see log)."; Log.Error("Test picture", ex); }
        }

        /// <summary>Turns you and the camera to look at a spot.</summary>
        private static void Face(Vector3 at)
        {
            Ped me = Game.Player.Character;
            me.Heading = (at - me.Position).ToHeading();
            GameplayCamera.RelativeHeading = 0f;
            GameplayCamera.RelativePitch = 0f;
        }

        private static void StandAt(FrontDef f, float metres)
        {
            Vector3 door = Door(f);
            Ped me = Game.Player.Character;
            if (metres <= 0f) { me.Position = door; return; }
            double h = f.Door.H * Math.PI / 180.0;
            Vector3 want = door + new Vector3(-(float)Math.Sin(h) * metres, (float)Math.Cos(h) * metres, 0f);
            Vector3 safe = GTA.World.GetSafeCoordForPed(want, true);
            me.Position = safe != Vector3.Zero && safe.DistanceTo(want) < metres ? safe : want;
            Face(door);
        }

        private static string Signature(EmpireState s)
        {
            return s.Day + "|" + s.CrewColor + "|" + (s.RivalColors == null ? "" : string.Join(",", s.RivalColors.OrderBy(c => c.Key).Select(c => c.Key + "=" + c.Value).ToArray())) + "|" + s.Offers.Count + "|" + s.Heat + "|"
                 + string.Join(",", s.Fronts.Select(f => f.Id + "=" + f.Owner).ToArray()) + "|"
                 + string.Join(",", s.Guards.Select(g => g.Id + ":" + g.Status + ":" + g.Front + ":" + g.Post + ":" + g.Weapon + ":" + g.Rank).ToArray());
        }

        private void StartFull()
        {
            _stages.Clear(); _notes.Clear(); EndShot();
            _stageNo = -1; _pictures = 0; _peakPeds = _peakVehicles = 0; _pictureTrouble = null;
            _errorsBefore = Log.Errors;
            _before = Signature(_h.Empire().State);
            try { if (Directory.Exists(PictureFolder)) foreach (string f in Directory.GetFiles(PictureFolder, "*.jpg")) File.Delete(f); }
            catch (Exception ex) { Log.Error("Old test pictures", ex); }
            AddStages();
        }

        /// <summary>The night's pay can go to all three characters (INI IncomeGoesTo): their cash is put back too.</summary>
        private void RememberCash()
        {
            for (int slot = 0; slot < 3; slot++)
            {
                int stat = Game.GenerateHash("SP" + slot + "_TOTAL_CASH");
                var cur = new OutputArgument();
                if (!Function.Call<bool>(Hash.STAT_GET_INT, stat, cur, -1)) continue;
                int had = cur.GetResult<int>();
                _atEnd.Add(() => Function.Call(Hash.STAT_SET_INT, stat, had, true));
            }
        }

        private void Progress()
        {
            _peakPeds = Math.Max(_peakPeds, _h.Registry.PedCount);
            _peakVehicles = Math.Max(_peakVehicles, _h.Registry.VehicleCount);
            string now = _step == Step.Extra && _stageNo >= 0 && _stageNo < _stages.Count
                ? "part 2 of 2, " + (_stageNo + 1) + "/" + _stages.Count + ": " + _stages[_stageNo].Title + (InStage > 15000 ? " (" + InStage / 1000 + " s, " + _stages[_stageNo].Seconds + " at most)" : "")
                : _full ? "part 1 of 2: the fights" : "running";
            GTA.UI.Screen.ShowSubtitle(TestName + ", " + now + "   (" + _pass + " passed, " + _fail + " failed)", 1500);
        }

        /// <summary>Runs the stages one after another. True when the last one is over.</summary>
        private bool ExtraTick()
        {
            if (_stageNo >= 0)
            {
                Stage st = _stages[_stageNo];
                bool over;
                try { over = st.Done(); }
                catch (Exception ex) { Log.Error("Full Test " + st.Title, ex); Result(false, st.Title + ": " + ex.GetType().Name + " (see log)"); over = true; }
                if (!over && InStage > st.Seconds * 1000) { Result(false, st.Title + ": didn't happen within " + st.Seconds + " seconds"); over = true; }
                if (!over) return false;
                if (_nextPicture != null) { st.Done = () => true; return false; } // the picture first
                Undo();
            }
            _stageNo++;
            if (_stageNo >= _stages.Count) return true;
            Stage next = _stages[_stageNo];
            _stageStart = Game.GameTime;
            _mark = 0;
            try { if (next.Start != null) next.Start(); }
            catch (Exception ex)
            {
                Log.Error("Full Test " + next.Title, ex);
                Result(false, next.Title + ": couldn't start (" + ex.Message + ")");
                next.Done = () => true;
            }
            return false;
        }

        private void Add(string title, int seconds, Action start, Func<bool> done)
        {
            _stages.Add(new Stage { Title = title, Seconds = seconds, Start = start, Done = done });
        }

        /// <summary>Is everyone dressed as one of your guards should be now: your colour, your style?</summary>
        private void InUniform(List<Ped> people, string who)
        {
            if (!Wardrobe.Enabled) return;
            int wrong = people.Count(p => !_h.Empire().State.Guards.Any(g => Wears(p, Wardrobe.ForGuard(g))));
            Result(people.Count > 0 && wrong == 0, who + (wrong == 0 ? ": all in your crew's " + Wardrobe.PlayerColour() + " clothes" : ": " + wrong + " of " + people.Count + " not in your crew's " + Wardrobe.PlayerColour() + " clothes"));
        }

        private static bool Wears(Ped p, Dressing d)
        {
            if (d == null || p.Model.Hash != Wardrobe.ModelOf(d).Hash) return false;
            foreach (OutfitPart part in d.Look.Parts)
                if (Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, p, part.Component) != part.Drawable
                    || Function.Call<int>(Hash.GET_PED_TEXTURE_VARIATION, p, part.Component) != part.TextureFor(d.Colour)) return false;
            return true;
        }

        /// <summary>The mod's people in your own group: bodyguards and a called-in crew.</summary>
        private List<Ped> WithYou()
        {
            Ped me = Game.Player.Character;
            PedGroup group = me.PedGroup;
            if (group == null || !group.Exists()) return new List<Ped>();
            return GTA.World.GetNearbyPeds(me, 80f).Where(p => !p.IsDead && _h.Registry.Owns(p) && group.Contains(p)).ToList();
        }

        private int Beside() { return WithYou().Count; }

        private void AddStages()
        {
            if (_quick)
            {
                Add("An empire to test with", 20, SetUpEmpire, () => true);
                AddOfficeYourWay();
                AddOfficeChoices();
                AddFaces();
                AddStuck();
                AddMission();
                AddSwitch();
                return;
            }
            Add("Files and map", 10, null, () => { CheckFiles(); return true; });
            Add("An empire to test with", 20, SetUpEmpire, () => true);
            Add("Hiring", 10, null, () => { CheckHiring(); return true; });

            int code = 0, pages = 0;
            var bad = new List<string>();
            Add("Every Office page in 14 languages", 120, () => _undo.Add(_h.RestoreLanguage), () =>
            {
                if (code < Lang.Codes.Length)
                {
                    string c = Lang.Codes[code++];
                    _h.TryLanguage(c);
                    pages += _h.Office.TestPages(w => bad.Add(c + " " + w));
                    return false;
                }
                foreach (string b in bad.Take(20)) Log.Write("AutoTest: Office page: " + b);
                Result(bad.Count == 0 && pages > 0, "Office: " + pages + " pages built in " + Lang.Codes.Length + " languages" + (bad.Count > 0 ? ", " + bad.Count + " with a problem, first: " + bad[0] : ""));
                return true;
            });

            Add("The Office on screen", 15, () => { _h.Office.OpenOffice(); _undo.Add(_h.Office.Close); }, () =>
            {
                if (_mark == 0 && InStage > 2500)
                {
                    Result(_h.Office.IsOpen, "Office: it opens");
                    Picture("the Office");
                    _h.Office.Close();
                    _h.Office.OpenOn("carwash_handson");
                    _h.Office.OpenOffice();
                    _mark = 1;
                }
                if (_mark == 0 || InStage < 5500) return false;
                Picture("a front's page");
                _h.Office.Close();
                Result(!_h.Office.IsOpen, "Office: it closes");
                return true;
            });

            AddOfficeYourWay();
            AddOfficeChoices();
            AddMessages();
            AddGuards();
            AddPerks();
            AddOutfits();
            AddFaces();
            AddPeople();
            AddStuck();
            AddMission();
            AddRivals();
            AddSwitch();

            Add("Reading the save back", 10, null, () =>
            {
                _h.SaveNow();
                SaveService.LoadResult r = new SaveService(Folder, Log.Write).Load();
                EmpireState s = _h.Empire().State;
                Result(r.Source == "empire.json" && Signature(r.State) == Signature(s) && (r.State.Messages == null ? 0 : r.State.Messages.Count) == (s.Messages == null ? 0 : s.Messages.Count),
                       "Save: it reads back exactly as it was written (" + s.Fronts.Count + " fronts, " + s.Guards.Count + " guards)");
                return true;
            });
        }

        // ---------------------------------------------------------------- files, map, hiring

        private void CheckFiles()
        {
            Result(_h.Content.Fronts.Count == 29 && _h.Content.Fronts.All(f => f.IsScouted), "Content: " + _h.Content.Fronts.Count + " fronts, each with a door and guard posts");
            string[] missing = Lang.Codes.Where(c => !File.Exists(Path.Combine(_h.LangDir, c + ".json"))).ToArray();
            Result(missing.Length == 0, "Content: the language files are installed" + (missing.Length > 0 ? " (missing: " + string.Join(", ", missing) + ")" : ""));
            Result(Wardrobe.Enabled, "Content: the outfits are loaded");
            int icons = _h.Icons();
            Result(icons >= 1, "Map: " + icons + " of 29 fronts have their icon (fewer when the INI hides some)");
            string places = AppDomain.CurrentDomain.GetData(Working.PlacesKey) as string;
            int shared = places == null ? 0 : places.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Length;
            Result(shared == 29, "Other mods: the owners of " + shared + " fronts are shared for place names");
            Result(_h.PhoneContact(), "Phone: The Office is in your contacts");
        }

        private void SetUpEmpire()
        {
            Empire e = _h.Empire();
            EmpireState s = e.State;
            s.Attack = null; s.Raid = null;
            foreach (CrewState c in s.Crews) { c.QuietUntilDay = s.Day + 30; if (c.Manpower < 10) c.Manpower = 10; } // no attack in the middle of the other checks
            foreach (string id in TestFronts) e.SetOwner(id, Owners.Player);
            s.FrontPerksOff = false;
            foreach (GuardState g in s.Guards) { e.SetEscort(g, false); if (g.Status == GuardStatus.Injured) g.Status = GuardStatus.Active; }
            foreach (GuardState g in e.FreeGuards()) e.LetGo(g);
            var rng = new Random(3);
            for (int i = 0; i < 6; i++) e.Recruit(rng);
            e.FillPosts("carwash_handson");
            for (int i = 0; i < 6; i++) e.Recruit(rng);
            foreach (GuardState g in s.Guards) if (g.Rank < 1) g.Rank = 1; // bodyguards must be Soldiers
            FrontDef west = _h.Content.Front("cafe_tacolibre");
            _rival = PickRivalFront(e, s, Door(west));
            if (_rival == null) { _rival = west; e.SetOwner(west.Id, Owners.Ironside); }
            _h.Changed();
            Result(e.OwnedCount() >= 14 && e.FreeGuards().Count >= 5, "Empire: " + e.OwnedCount() + " fronts and " + e.LivingCount() + " guards for the rest of the test");
        }

        private void CheckHiring()
        {
            Empire e = _h.Empire();
            EmpireState s = e.State;
            GuardState leaving = e.FreeGuards().FirstOrDefault();
            if (leaving != null) e.LetGo(leaving); // room in the reserve
            e.RefreshOffers(new Random(5), s.Day);
            int price;
            GuardState offer = s.Offers.FirstOrDefault();
            Empire.HireResult poor = e.Hire(offer, 0, out price);
            Empire.HireResult r = e.Hire(offer, long.MaxValue, out price);
            Result(poor == Empire.HireResult.NotEnoughCash && r == Empire.HireResult.Ok && price > 0 && s.Guards.Contains(offer),
                   "Hiring: a recruit joins for $" + price + ", and not without the cash");
            if (offer != null && offer.Rank < 1) offer.Rank = 1;
            Result(e.DailyIncome() > 0 && e.DailyWages() > 0, "Money: $" + e.DailyIncome() + " a day in, $" + e.DailyWages() + " in wages");
        }

        // ---------------------------------------------------------------- messages

        private void AddMessages()
        {
            string own = Lang.Current;
            foreach (string c in new[] { own, "de", "ru", "ja" }.Where(l => Lang.CanShow(l, (int)Game.Language)).Distinct())
            {
                string code = c;
                Add("Messages in " + Lang.Names[Math.Max(0, Array.IndexOf(Lang.Codes, code))], 25, () =>
                {
                    _undo.Add(_h.RestoreLanguage);
                    _undo.Add(_h.Banners.Hide);
                    _h.TryLanguage(code);
                    FrontDef mine = _h.Content.Front("carwash_handson");
                    CrewDef crew = _h.Content.Crew(Owners.Velvet);
                    string boss = Paint.Of(crew.Id, "Marcus \"Two-Step\" Delgado");
                    Notifier.Post("CHAR_DEFAULT", Lang.T("attack.office"), Lang.T("attack.alert.subject", "front", Paint.Front(mine)),
                                  Lang.Plural("attack.alert.led", 4, "crew", crew.Tagged, "front", Paint.Front(mine), "leader", boss));
                    Notifier.Post("CHAR_DEFAULT", boss, crew.Tagged, Lang.T("attack.bossThreat.line1", "front", Paint.Front(mine), "crew", crew.Tagged));
                    var night = new List<string>
                    {
                        Lang.T("main.midnight.pay", "income", Paint.Cash("$12,500"), "wages", Paint.Cash("$2,500"), "net", Paint.Cash("$10,000")),
                        Lang.T("main.midnight.quit", "list", Paint.Guard("Mateo \"Smoke\"")),
                        Lang.T("main.tipOff.line1", "crew", crew.Tagged, "front", Paint.Front(_rival), "area", Paint.Place(_rival.Area)),
                        Lang.T("main.midnight.goodNight", "front", Paint.Front(mine), "cash", Paint.Cash("$1,200"))
                    };
                    Notifier.Post("CHAR_DEFAULT", Lang.T("main.office"), Lang.T("main.subject.midnight"), NotifyQueue.Fit(night, 2, NotifyQueue.ReportWidth, Lang.T("main.midnight.more")));
                    OnScreen.Help(Lang.T("ui.tips.attack"), 7000);
                }, () =>
                {
                    if (_mark == 0 && InStage > 3000)
                    {
                        Picture("messages " + code);
                        _mark = 1;
                        string theirs = Paint.Front(_rival), crewName = _h.Content.Crew(_h.Empire().OwnerOf(_rival.Id)).Tagged;
                        if (code == own) _h.Banners.Show(Lang.T("attack.banner.frontTaken"), Paint.FrontFull(_h.Content.Front("carwash_handson")), true);
                        else if (code == "de") _h.Banners.Show(Lang.T("attack.banner.frontLost"), Lang.T("attack.banner.frontLostText", "crew", crewName, "front", theirs));
                        else _h.Banners.Show(Lang.T("attack.banner.frontTaken"), Lang.T("attack.raid.wonBanner", "front", Paint.FrontFull(_h.Content.Front("carwash_handson")), "crew", crewName), true);
                    }
                    if (InStage < 6000) return false;
                    Picture("the big banner " + code);
                    if (_pictures == 0) Note("The messages were shown in " + code + ". Judge their size by eye.");
                    return true;
                });
            }
        }

        // ---------------------------------------------------------------- your guards

        private void AddGuards()
        {
            FrontDef wash = _h.Content.Front("carwash_handson");
            Add("Guards at your front", 40, () => StandAt(wash, 10f), () =>
            {
                int n = _h.Streamer.GuardPedsAt(wash.Id).Count;
                if (n < 2 || InStage < 4000) return false;
                Result(true, "Guards: " + n + " of yours stand at the " + wash.ShortName);
                PictureOf(_h.Streamer.GuardPedsAt(wash.Id)[0].Value, "your guards");
                return true;
            });
            Add("Guns and vests", 20, () =>
            {
                Empire e = _h.Empire();
                foreach (GuardState g in e.State.Guards) if (g.Front == wash.Id) { g.Weapon = 0; g.Vest = false; }
                e.ArmFront(wash.Id);
                e.VestFront(wash.Id);
                _h.Changed();
            }, () =>
            {
                List<KeyValuePair<GuardState, Ped>> there = _h.Streamer.GuardPedsAt(wash.Id);
                if (there.Count == 0 || there.Any(kv => kv.Key.Weapon < 1 || !kv.Value.Weapons.HasWeapon(Streamer.WeaponFor(kv.Key.Weapon)) || kv.Value.Armor < DefenseRating.VestArmor)) return false;
                Result(true, "Guards: the guns and vests bought for a front are on the guards standing there");
                return true;
            });
            Add("Your crew's colour and style", 30, () =>
            {
                EmpireState s = _h.Empire().State;
                string colour = s.CrewColor, style = s.CrewStyle; var styles = s.CrewStyles; bool varied = s.CrewVaried;
                _undo.Add(() => // back to your own right after this stage, so the rest of the test shows your real crew
                {
                    EmpireState now = _h.Empire().State;
                    now.CrewColor = colour; now.CrewStyle = style; now.CrewStyles = styles; now.CrewVaried = varied;
                    _h.Changed();
                });
                s.CrewColor = Wardrobe.PlayerColour() == "purple" ? "pink" : "purple"; // easy to see, and no rival's
                s.CrewStyle = "Biker"; s.CrewStyles = null; s.CrewVaried = false;
                _h.Changed();
            }, () =>
            {
                if (InStage < 9000) return false;
                List<Ped> there = _h.Streamer.GuardPedsAt(wash.Id).Select(g => g.Value).ToList();
                Result(there.Count > 0, "Guards: still at their posts after a new crew colour and style");
                InUniform(there, "Guards");
                PictureOf(_h.Streamer.GuardPedsAt(wash.Id).Select(g => g.Value).FirstOrDefault(), "your guards in a new colour and style");
                return true;
            });
        }

        // ---------------------------------------------------------------- outfits

        /// <summary>Every outfit, four to a picture in daylight, then the ones worn open with another shirt that could go under
        /// them. Clothes poking through each other can only be seen, not tested.</summary>
        private void AddOutfits()
        {
            if (!Wardrobe.Enabled) return;
            var people = new List<KeyValuePair<string, Dressing>>();
            foreach (var style in Wardrobe.Data.Styles)
                foreach (OutfitLook look in style.Value)
                {
                    Dressing d = null;
                    foreach (string colour in new[] { "blue", "red", "black", "white", "green", "forest", "orange" })
                        for (int seed = 0; seed < 120 && d == null; seed++)
                        {
                            Dressing t = OutfitRules.Choose(Wardrobe.Data, style.Key, colour, 9000 + seed * 7, look.Gender == "f", false, true);
                            if (t == null) break;
                            if (t.Look == look) d = t;
                        }
                    if (d != null) people.Add(new KeyValuePair<string, Dressing>(style.Key.Replace("player_", "") + " " + look.Gender + Top(look), d));
                }
            // Then every colour a rival crew can be given, so a wrong-looking one shows up here.
            foreach (string crew in new[] { Owners.CrownKings, Owners.Ironside, Owners.Velvet })
                foreach (string colour in Wardrobe.ColoursOf(crew))
                    foreach (bool female in new[] { false, true })
                    {
                        Dressing d = OutfitRules.Choose(Wardrobe.Data, crew, colour, 9000, female);
                        if (d != null) people.Add(new KeyValuePair<string, Dressing>(crew + " " + colour + (female ? " f" : " m"), d));
                    }
            foreach (string open in new string[0]) // tops to try another shirt under: e.g. "m508"
            {
                Dressing d = people.Where(p => p.Key.EndsWith(" " + open)).Select(p => p.Value).FirstOrDefault();
                if (d == null) continue;
                var other = new Dressing { Female = d.Female, Look = d.Look, Colour = d.Colour, Hair = d.Hair, HairTint = d.HairTint, Mother = d.Mother, Father = d.Father,
                    ShapeMix = d.ShapeMix, SkinMix = d.SkinMix, Legs = d.Legs, Shoes = d.Shoes, Under = new OutfitPiece { Drawable = d.Female ? 216 : 10, Texture = 0 } };
                people.Add(new KeyValuePair<string, Dressing>("try " + open + " with " + other.Under.Drawable, other));
            }

            Lineup("Every outfit", "outfits", 240, people, false, seen => Result(true, "Outfits: " + people.Count + " looks put on (look at the pictures)"));
        }

        /// <summary>The faces, four to a picture and close up: every rival boss and lieutenant in your save, then a man and
        /// a woman from each of the game's six groups.</summary>
        private void AddFaces()
        {
            if (!Wardrobe.Enabled) return;
            var people = new List<KeyValuePair<string, Dressing>>();
            var wrong = new List<string>();
            foreach (CrewState c in _h.Empire().State.Crews)
            {
                CrewDef crew = _h.Content.Crew(c.Id);
                if (crew == null || c.Members == null) continue;
                foreach (CrewMember m in c.Members.Where(x => x.Alive))
                {
                    Dressing d = Wardrobe.ForMember(crew, m);
                    FaceHint who = Nemesis.LookOf(crew, m);
                    if (d == null || who.Female == null || d.Female != who.Female.Value || (who.Heritage.HasValue && d.Heritage != who.Heritage.Value)) wrong.Add(m.First + " " + m.Last);
                    if (d != null) people.Add(new KeyValuePair<string, Dressing>(m.First + " " + m.Last, d));
                }
            }
            int named = people.Count;
            foreach (Heritage h in Enum.GetValues(typeof(Heritage)))
                foreach (bool female in new[] { false, true })
                    for (int seed = 0; seed < 400; seed++)
                    {
                        Dressing d = HeritageRules.Of(seed) == h ? OutfitRules.Choose(Wardrobe.Data, "player_street", Wardrobe.PlayerColour(), seed, female) : null;
                        // Both parents from the group, and no hat in the way.
                        if (d == null || !HeritageRules.Fathers(h).Contains(d.Father) || !HeritageRules.Mothers(h).Contains(d.Mother) || d.Extras.Exists(x => x.Slot == "hat")) continue;
                        people.Add(new KeyValuePair<string, Dressing>(h + (female ? " woman" : " man"), d));
                        break;
                    }
            Lineup("Faces", "faces", 60, people, true, seen =>
            {
                Result(named > 0 && wrong.Count == 0, "Named rivals: " + (wrong.Count == 0 ? "all " + named + " have the gender and background that go with their name" : "wrong for " + string.Join(", ", wrong.ToArray())));
                Result(seen == people.Count && people.Count == named + 12, "Faces: " + seen + " of " + (named + 12) + " shown (look at the pictures)");
                var shades = Wardrobe.Palette();
                var odd = people.Where(p => !shades.Exists(s => s.Key == p.Value.HairTint && HairShades.Fits(p.Value.Heritage, s.Value, p.Value.Age))).Select(p => p.Key).ToList();
                Result(shades.Count > 0 && odd.Count == 0, "Hair: " + (shades.Count == 0 ? "the game reported no hair colours" : odd.Count == 0 ? "every face has a hair colour that suits them (" + shades.Count + " colours measured)" : "wrong for " + string.Join(", ", odd.ToArray())));
            });
        }

        /// <summary>People side by side in daylight, four to a picture.</summary>
        /// <param name="close">Faces only; false = head to toe.</param>
        /// <param name="over">Writes the results; gets how many really stood there.</param>
        private void Lineup(string title, string picture, int seconds, List<KeyValuePair<string, Dressing>> people, bool close, Action<int> over)
        {
            const int Row = 4;
            int at = 0, seen = 0, tries = 0;
            var row = new List<Ped>();
            Camera cam = null;
            Action clear = () => { foreach (Ped p in row) _h.Registry.Despawn(p); row.Clear(); };
            Add(title, seconds, () =>
            {
                Ped me = Game.Player.Character;
                Function.Call(Hash.SET_CLOCK_TIME, 12, 0, 0);
                me.Position = new Vector3(-1336f, -3044f, 13.9f); // the airport: flat, open and empty
                me.Heading = 60f;
                _undo.Add(() =>
                {
                    clear();
                    GTA.World.RenderingCamera = null;
                    if (cam != null) cam.Delete();
                    cam = null;
                });
            }, () =>
            {
                Game.Player.WantedLevel = 0; // the runway is off limits: no stars for standing on it
                if (InStage < 4000) return false;
                Ped me = Game.Player.Character;
                if (row.Count > 0)
                {
                    if (Game.GameTime - _mark < 1400) return false; // clothes take a moment to stream in
                    Picture(picture + " " + string.Join(", ", people.Skip(at).Take(Row).Select(p => p.Key).ToArray()));
                    clear();
                    at += Row;
                }
                if (at >= people.Count) { over(seen); return true; }
                Vector3 mid = me.Position + me.ForwardVector * 8f;
                if (cam == null)
                {
                    Vector3 up = new Vector3(0f, 0f, close ? 0.6f : 0f);
                    cam = GTA.World.CreateCamera(mid - me.ForwardVector * 3.3f + up + new Vector3(0f, 0f, close ? 0.05f : 0.15f), Vector3.Zero, close ? 32f : 40f);
                    cam.PointAt(mid + up);
                    GTA.World.RenderingCamera = cam;
                }
                int k = 0;
                foreach (var p in people.Skip(at).Take(Row))
                {
                    Ped ped = GTA.World.CreatePed(Wardrobe.ModelOf(p.Value), mid + me.RightVector * ((k++ - 1.5f) * 0.95f) - new Vector3(0f, 0f, 1f), me.Heading + 180f);
                    if (ped == null) continue;
                    ped.RelationshipGroup = Factions.Staff;
                    _h.Registry.Track(ped);
                    Wardrobe.Apply(ped, p.Value);
                    ped.IsInvincible = true;
                    ped.BlockPermanentEvents = true;
                    ped.Task.StandStill(-1);
                    row.Add(ped);
                }
                seen += row.Count;
                if (row.Count > 0) tries = 0;
                else if (++tries > 5) { at += Row; tries = 0; } // the models weren't ready: on to the next four
                _mark = Game.GameTime;
                return false;
            });
        }

        private static string Top(OutfitLook look)
        {
            foreach (OutfitPart p in look.Parts) if (p.Component == 11) return p.Drawable.ToString();
            return "";
        }

        private string _nextPicture;
        private Camera _shot;
        private int _shotAt;

        /// <summary>A picture of someone from the front, taken a second later so the camera is there. The test waits for it.</summary>
        private void PictureOf(Ped who, string name)
        {
            if (!_full) return;
            PictureOf(who != null ? new List<Ped> { who } : new List<Ped>(), name);
        }

        /// <summary>One of these people, whoever there's a clear view of.</summary>
        private void PictureOf(List<Ped> people, string name)
        {
            if (!_full) return;
            Ped who = null;
            Vector3 from = Vector3.Zero;
            foreach (Ped p in people.Where(x => x != null && x.Exists()).OrderBy(x => x.Position.DistanceTo(Game.Player.Character.Position)))
            {
                Vector3 at;
                bool clear = ClearView(p, out at);
                if (who == null || clear) { who = p; from = at; }
                if (clear) break;
            }
            if (who == null) { Picture(name); return; }
            EndShot();
            _shot = GTA.World.CreateCamera(from, Vector3.Zero, 45f);
            if (_shot != null) { _shot.PointAt(who); GTA.World.RenderingCamera = _shot; }
            _shotAt = Game.GameTime + 1000;
            _nextPicture = name;
        }

        /// <summary>Where a camera sees this person with nothing in between, and never from under the ground.</summary>
        private static bool ClearView(Ped who, out Vector3 from)
        {
            const IntersectFlags Solid = IntersectFlags.Map | IntersectFlags.Objects | IntersectFlags.Vehicles;
            // From the front, or from the first side nothing stands in the way of.
            Vector3 head = who.Position + new Vector3(0f, 0f, 0.4f);
            from = head + who.ForwardVector * 3.2f;
            foreach (int turn in new[] { 0, 45, -45, 90, -90, 135, -135, 180 })
            {
                double a = turn * Math.PI / 180.0;
                Vector3 f = who.ForwardVector, dir = new Vector3((float)(f.X * Math.Cos(a) - f.Y * Math.Sin(a)), (float)(f.X * Math.Sin(a) + f.Y * Math.Cos(a)), 0f);
                Vector3 spot = head + dir * 3.2f;
                var under = new OutputArgument();
                if (Function.Call<bool>(Hash.GET_GROUND_Z_FOR_3D_COORD, spot.X, spot.Y, spot.Z + 2f, under, false, false)) spot.Z = Math.Max(spot.Z, under.GetResult<float>() + 0.8f);
                // Both ways: a wall seen from behind doesn't stop a ray.
                if (GTA.World.Raycast(head, spot + dir * 0.4f, Solid, who).DidHit || GTA.World.Raycast(spot, head, Solid, who).DidHit) continue;
                from = spot;
                return true;
            }
            return false;
        }

        private void EndShot()
        {
            _nextPicture = null;
            if (_shot == null) return;
            GTA.World.RenderingCamera = null;
            _shot.Delete();
            _shot = null;
        }

        // ---------------------------------------------------------------- front perks

        private void AddPerks()
        {
            if (!_h.Config.FrontPerks) { Note("Front perks are off in the INI, so they weren't tested."); return; }
            FrontDef cafe = _h.Content.Front("cafe_noodleexchange"), depot = _h.Content.Front("depot_fridgit");
            Add("Perk: health", 20, () =>
            {
                _h.ResetPerks();
                StandAt(cafe, 0f);
                Ped me = Game.Player.Character;
                me.Health = 100 + (me.MaxHealth - 100) / 4;
            }, () =>
            {
                Ped me = Game.Player.Character;
                if (me.Health < me.MaxHealth) return false; // the game's own healing stops at half
                Result(true, "Perk: your health was filled up at the " + cafe.ShortName);
                return true;
            });

            int full = 0;
            Add("Perk: ammo", 20, () =>
            {
                full = 0;
                _h.ResetPerks();
                StandAt(depot, 0f);
                Ped me = Game.Player.Character;
                bool had = me.Weapons.HasWeapon(WeaponHash.Pistol);
                int ammo = had ? me.Weapons[WeaponHash.Pistol].Ammo : 0;
                WeaponHash inHand = me.Weapons.Current.Hash;
                _undo.Add(() =>
                {
                    Ped p = Game.Player.Character;
                    if (had) p.Weapons[WeaponHash.Pistol].Ammo = ammo; else p.Weapons.Remove(WeaponHash.Pistol);
                    if (p.Weapons.HasWeapon(inHand)) p.Weapons.Select(inHand, true);
                });
                if (!had) me.Weapons.Give(WeaponHash.Pistol, 12, true, true);
                me.Weapons.Select(WeaponHash.Pistol, true);
                me.Weapons[WeaponHash.Pistol].Ammo = 12;
                full = me.Weapons[WeaponHash.Pistol].MaxAmmo;
            }, () =>
            {
                GTA.Weapon w = Game.Player.Character.Weapons[WeaponHash.Pistol];
                if (w == null || full <= 12 || w.Ammo < full) return false;
                Result(true, "Perk: your ammo was filled up at the " + depot.ShortName);
                return true;
            });

            AddCarPerk("wash", "carwash_handson", false);
            AddCarPerk("repair", "autoshop_atomic", true);
        }

        private void AddCarPerk(string what, string frontId, bool damaged)
        {
            FrontDef front = _h.Content.Front(frontId);
            var model = new Model("sultan");
            Add("Perk: " + what, 30, () =>
            {
                _h.ResetPerks();
                _car = null;
                StandAt(front, 4f);
                model.Request();
                _undo.Add(() =>
                {
                    model.MarkAsNoLongerNeeded();
                    if (_car == null) return;
                    Ped me = Game.Player.Character;
                    if (_car.Exists() && me.IsInVehicle(_car)) me.Task.ClearAllImmediately(); // out of the car at once
                    _h.Registry.Despawn(_car);
                    _car = null;
                });
            }, () =>
            {
                Ped me = Game.Player.Character;
                if (_car == null)
                {
                    if (InStage < 3000 || !model.IsLoaded) return false;
                    Vector3 door = Door(front);
                    _car = GTA.World.CreateVehicle(model, me.Position.DistanceTo(door) < 8f ? me.Position : door, me.Heading + 90f);
                    if (_car == null) return false;
                    _h.Registry.Track(_car, Markers.MakePlate(99, Markers.OwnerDev));
                    _car.PlaceOnGround();
                    _car.DirtLevel = 14f;
                    if (damaged) { _car.BodyHealth = 500f; _car.EngineHealth = 600f; }
                    me.SetIntoVehicle(_car, VehicleSeat.Driver);
                    return false;
                }
                if (!_car.Exists()) { Result(false, "Perk: " + what + ": the test car vanished"); return true; }
                if (_car.DirtLevel > 1f || (damaged && (_car.BodyHealth < 950f || _car.EngineHealth < 950f))) return false;
                Result(true, "Perk: " + (damaged ? "a damaged, dirty car was repaired and washed at the " : "a dirty car was washed at the ") + front.ShortName);
                return true;
            });
        }

        // ---------------------------------------------------------------- people with you

        private void AddPeople()
        {
            FrontDef wash = _h.Content.Front("carwash_handson");
            if (!_h.Config.Bodyguards) Note("Bodyguards are off in the INI, so they weren't tested.");
            else
                Add("Bodyguards", 60, () =>
                {
                    Empire e = _h.Empire();
                    StandAt(wash, 12f);
                    foreach (GuardState g in e.State.Guards) e.SetEscort(g, false);
                    foreach (GuardState g in e.FreeGuards().Take(2)) e.SetEscort(g, true, Escorts.CharacterNow());
                    if (e.EscortCount() != 2) throw new InvalidOperationException(e.EscortCount() + " of 2 bodyguards could be called");
                    _h.Changed();
                }, () =>
                {
                    Empire e = _h.Empire();
                    if (_mark == 0)
                    {
                        if (Beside() < 2 || InStage < 5000) return false;
                        Result(true, "Bodyguards: both came and are with you");
                        InUniform(WithYou(), "Bodyguards");
                        Picture("bodyguards");
                        foreach (GuardState g in e.State.Guards) e.SetEscort(g, false);
                        _mark = 1;
                        return false;
                    }
                    if (Beside() > 0) return false;
                    Result(true, "Bodyguards: sent back, they leave");
                    return true;
                });

            string said = null;
            int called = 0;
            Add("Call in the Crew", 200, () =>
            {
                _h.Empire().State.LastCrewCallDay = -1;
                StandAt(wash, 25f);
                _undo.Add(() => { if (_h.CrewCall.CanDismiss) _h.CrewCall.Dismiss(); });
            }, () =>
            {
                if (_mark == 0) // not called yet
                {
                    if (InStage < 3000) return false;
                    string no = _h.CrewCall.Call();
                    if (no == null) { _mark = 1; called = Game.GameTime; return false; }
                    if (no != said) { said = no; Log.Write("AutoTest: the crew can't come yet: " + no); } // busy streets: try again
                    return false;
                }
                if (_mark == 1)
                {
                    if (Beside() == 0)
                    {
                        if (_h.CrewCall.Busy) return false;
                        Result(false, "Call in the Crew: they gave up before reaching you (see log)");
                        return true;
                    }
                    int took = (Game.GameTime - called) / 1000;
                    Result(took <= 60, "Call in the Crew: they drove up and joined you in " + took + " seconds" + (took <= 60 ? "" : ", which is too long"));
                    _stageStart = Game.GameTime - 120000; // 80 seconds for the rest, however long the drive took
                    called = Game.GameTime;
                    _mark = 2;
                    return false;
                }
                if (_mark == 2 && Game.GameTime - called < 8000) return false; // time to see them walk up to you
                if (_mark == 2)
                {
                    List<Ped> crew = WithYou();
                    int guns = crew.Count(p => new[] { 1, 2, 3, 4 }.Any(w => p.Weapons.HasWeapon(Streamer.WeaponFor(w))));
                    Result(crew.Count > 0 && guns == crew.Count, "Call in the Crew: " + guns + " of " + crew.Count + " brought a gun");
                    InUniform(crew, "Call in the Crew"); PictureOf(crew.FirstOrDefault(), "the crew you called in");
                    _h.CrewCall.Dismiss();
                    _mark = 3;
                    return false;
                }
                if (_h.CrewCall.Busy) return false;
                Result(true, "Call in the Crew: sent home, they leave");
                return true;
            });
        }

        // ---------------------------------------------------------------- rivals

        private static bool AnyoneFightingYou(List<Ped> crew)
        {
            Ped me = Game.Player.Character;
            foreach (Ped p in crew) if (p.IsInCombatAgainst(me)) return true;
            return false;
        }

        private void AddRivals()
        {
            if (!_h.Config.Hangouts) Note("Street crews are off in the INI, so they weren't tested.");
            else
                Add("Crews on the street", 120, () => { _h.Empire().State.Heat = 100; StandAt(_rival, 110f); }, () =>
                {
                    int out1 = _h.Hangouts.GroupsOut;
                    if (out1 > 0 && InStage > 5000) { Result(true, "Street crews: " + out1 + (out1 == 1 ? " group" : " groups") + " out on the block"); return true; }
                    if (InStage < 110000 || Game.FPS > 32) return false;
                    Note("No street crews came out: the mod keeps them in while the game runs under 30 fps (now " + (int)Game.FPS + ").");
                    return true;
                });

            Add("Peace while you work a job", 60, () =>
            {
                _h.Empire().State.Heat = 30;
                if (!Working.Active)
                {
                    AppDomain.CurrentDomain.SetData(Working.Key, TestJob);
                    _undo.Add(() => { if (AppDomain.CurrentDomain.GetData(Working.Key) as string == TestJob) AppDomain.CurrentDomain.SetData(Working.Key, null); });
                }
                StandAt(_rival, 14f);
            }, () =>
            {
                if (AppDomain.CurrentDomain.GetData(Working.Key) as string != TestJob) { Note("Peace while you work wasn't tested: another mod is using the job flag."); return true; }
                List<Ped> crew = CrewPeds(Door(_rival), 60f, null);
                foreach (Ped p in GTA.World.GetNearbyPeds(Door(_rival), 60f)) if (!p.IsDead && _h.Registry.Owns(p) && p.RelationshipGroup == Factions.Peace) crew.Add(p);
                if (crew.Count == 0) return false;
                if (_mark == 0) _mark = Game.GameTime;
                if (AnyoneFightingYou(crew)) { Result(false, "Peace while you work: a rival attacked you during a job"); return true; }
                if (Game.GameTime - _mark < 15000) return false;
                Result(true, "Peace while you work: " + crew.Count + " rivals at the " + _rival.ShortName + " left you alone for 15 seconds");
                Picture("rivals leaving you alone during a job");
                return true;
            });

            AddRivalColours();

            bool warned = false;
            Add("A rival front warns you, then fights", 90, () => { warned = false; StandAt(_rival, 9f); }, () =>
            {
                List<Ped> crew = CrewPeds(Door(_rival), 60f, null);
                if (crew.Count == 0) return false;
                if (_mark == 0) { _mark = Game.GameTime; Face(crew[0].Position); return false; }
                int t = Game.GameTime - _mark;
                if (t >= 2000 && !warned) { warned = true; Picture("a rival front's warning"); }
                if (!AnyoneFightingYou(crew)) return false;
                Result(t > 1500, t > 1500 ? "Rival guards: they fought once you'd ignored them for " + t / 1000 + " seconds" : "Rival guards: they attacked at once, without a warning");
                Picture("a rival front fighting back");
                return true;
            });
        }

        private static bool Painted(Vehicle v, string colour)
        {
            CrewColor c = CrewColors.Get(colour);
            System.Drawing.Color is1 = v.Mods.CustomPrimaryColor;
            return is1.R == c.R && is1.G == c.G && is1.B == c.B;
        }

        /// <summary>Each crew in another colour while its people and a car are standing there: clothes, paint, the map, the dots
        /// and the names all have to follow.</summary>
        private void AddRivalColours()
        {
            foreach (CrewDef c in _h.Content.Crews)
            {
                CrewDef crew = c;
                FrontDef front = null;
                string want = null;
                Model ride = new Model(crew.RidesFor(0)[0]);
                Add("A new colour for " + crew.Name, 60, () =>
                {
                    Empire e = _h.Empire();
                    front = _h.Content.Fronts.FirstOrDefault(f => e.OwnerOf(f.Id) == crew.Id);
                    if (front == null) // the test empire took all of theirs: hand them another rival's
                    {
                        front = _h.Content.Fronts.First(f => f.Id != _rival.Id && Owners.IsCrew(e.OwnerOf(f.Id)) && _h.Content.Fronts.Count(o => e.OwnerOf(o.Id) == e.OwnerOf(f.Id)) > 1);
                        e.SetOwner(front.Id, crew.Id);
                        _h.Changed();
                    }
                    _car = null;
                    ride.Request();
                    AppDomain.CurrentDomain.SetData(Working.Key, TestJob); // nobody shoots while we look
                    StandAt(front, 55f); // near enough for its people, too far for them to mind you
                    _undo.Add(() =>
                    {
                        if (AppDomain.CurrentDomain.GetData(Working.Key) as string == TestJob) AppDomain.CurrentDomain.SetData(Working.Key, null);
                        ride.MarkAsNoLongerNeeded();
                        if (_car != null && _car.Exists()) _h.Registry.Despawn(_car);
                        _car = null;
                    });
                }, () =>
                {
                    List<KeyValuePair<Ped, Dressing>> people = CrewLooks.PeopleOf(crew.Id);
                    if (_mark == 0)
                    {
                        if (InStage < 5000 || people.Count == 0 || !ride.IsLoaded) return false;
                        _car = GTA.World.CreateVehicle(ride, GTA.World.GetNextPositionOnStreet(Door(front), true), 0f);
                        if (_car == null) return false;
                        _h.Registry.Track(_car, Markers.MakePlate(99, Markers.OwnerDev));
                        CrewLooks.Paint(_car, crew.Id);
                        WatchFx.Blip(_h.Content, people[0].Key, crew.Id); // a dot that's already on the map
                        EmpireState s = _h.Empire().State;
                        string usual = CrewColors.ForCrew(crew.Id);
                        List<CrewColor> free = CrewColors.Choices(crew.Id, s.CrewColor, Wardrobe.ColoursOf(crew.Id));
                        want = free.Where(x => x.Key != usual).OrderByDescending(x => Math.Abs(x.R - CrewColors.Get(usual).R) + Math.Abs(x.G - CrewColors.Get(usual).G) + Math.Abs(x.B - CrewColors.Get(usual).B)).First().Key;
                        Result(free.Count >= 3, crew.Name + ": " + free.Count + " colours to pick from in the Office");
                        if (s.RivalColors == null) s.RivalColors = new Dictionary<string, string>();
                        s.RivalColors[crew.Id] = want;
                        _h.Changed();
                        _mark = Game.GameTime;
                        return false;
                    }
                    if (Game.GameTime - _mark < 4000) return false;
                    int blip = CrewColors.Get(want).Blip;
                    int wrong = people.Count(p => !Wears(p.Key, p.Value) || p.Value.Colour != want);
                    Result(people.Count > 0 && wrong == 0, crew.Name + ": " + (wrong == 0 ? "all " + people.Count + " changed into " + want : wrong + " of " + people.Count + " not in " + want));
                    Result(_car != null && _car.Exists() && Painted(_car, want), crew.Name + ": their car is painted " + want);
                    int dots = people.Count(p => p.Key.AttachedBlip != null && p.Key.AttachedBlip.Exists());
                    Result(dots > 0 && people.All(p => p.Key.AttachedBlip == null || !p.Key.AttachedBlip.Exists() || (int)p.Key.AttachedBlip.Color == blip), crew.Name + ": the dots on their people are " + want);
                    string map = _h.Blips.ColourTrouble(_h.Empire(), crew.Id, blip);
                    Result(map == null, crew.Name + ": " + (map ?? "every front icon and turf block on the map is " + want));
                    Result(crew.Tagged.StartsWith(CrewColors.Get(want).Text), crew.Name + ": their name is written in " + want);
                    PictureOf(people.Select(p => p.Key).ToList(), crew.Name + " in " + want);
                    return true;
                });
                Add(crew.Name + "'s car", 20, () =>
                {
                    ride.Request();
                    _car = null;
                    _undo.Add(() => { ride.MarkAsNoLongerNeeded(); if (_car != null && _car.Exists()) _h.Registry.Despawn(_car); _car = null; });
                }, () =>
                {
                    if (!ride.IsLoaded) return false;
                    if (_car == null)
                    {
                        Ped me = Game.Player.Character;
                        _car = GTA.World.CreateVehicle(ride, GTA.World.GetNextPositionOnStreet(me.Position, true), 0f);
                        if (_car == null) return false;
                        _h.Registry.Track(_car, Markers.MakePlate(99, Markers.OwnerDev));
                        _car.PlaceOnGround();
                        CrewLooks.Paint(_car, crew.Id);
                        _mark = Game.GameTime;
                        EndShot();
                        _shot = GTA.World.CreateCamera(_car.Position + _car.ForwardVector * 5f + _car.RightVector * 3f + new Vector3(0f, 0f, 1.8f), Vector3.Zero, 50f);
                        if (_shot != null) { _shot.PointAt(_car); GTA.World.RenderingCamera = _shot; }
                        return false;
                    }
                    if (Game.GameTime - _mark < 1500) return false;
                    Picture(crew.Name + " car in " + want);
                    EndShot();
                    return true;
                });
            }
        }

        // ---------------------------------------------------------------- the end

        private void AfterRestore()
        {
            int left = Registry.SweepOrphans();
            Result(_h.Registry.PedCount == 0 && left == 0, "Clean-up: nothing from the test was left in the world" + (left > 0 ? " (" + left + " had to be removed)" : ""));
            Result(Signature(_h.Empire().State) == _before, "Clean-up: your empire is exactly as it was before the test");
            Result(_peakPeds <= Registry.MaxPeds && _peakVehicles <= Registry.MaxVehicles, "Limits: at most " + _peakPeds + " of " + Registry.MaxPeds + " people and " + _peakVehicles + " of " + Registry.MaxVehicles + " cars at once");
            string off = _h.JobsOff();
            Result(off.Length == 0, "Health: every part of the mod is still running" + (off.Length > 0 ? " (switched off: " + off + ")" : ""));
            int errors = Log.Errors - _errorsBefore;
            Result(errors == 0, "Health: " + (errors == 0 ? "no errors in the log" : errors + (errors == 1 ? " error" : " errors") + " in the log, last: " + Log.LastError));
        }

        /// <summary>What a script can't judge, for the report.</summary>
        private IEnumerable<string> ByEye()
        {
            yield return "";
            foreach (string n in _notes) yield return "NOTE " + n;
            if (_pictureTrouble != null) yield return "NOTE " + _pictureTrouble;
            yield return _pictures + " pictures in " + PictureFolder;
            yield return "";
            yield return "What only you can tell: whether the pictures look right, and whether the fights are fun.";
        }
    }
}
