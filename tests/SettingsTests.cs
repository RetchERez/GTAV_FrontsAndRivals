using System;
using System.IO;
using FrontsAndRivals.Core;
using FrontsAndRivals.Data;
using FrontsAndRivals.Rules;

static class SettingsTests
{
    public static void Run()
    {
        T.Section("Settings (FrontsAndRivals.ini)");
        string repoIni = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "src", "FrontsAndRivals.ini"));
        int warnings = 0;
        Config shipped = Config.Load(repoIni, w => warnings++);
        T.Check("Shipped INI parses with no warnings", warnings, 0, 0);
        T.True("Shipped INI: dev tools off, sounds on, controller combo on, O hotkey", shipped.OfficeHotkey == "O" && !shipped.DevTools && shipped.SoundEffects && shipped.OfficeButton && shipped.EmpirePressure && shipped.FrontStaff && shipped.Raids && shipped.Bodyguards && shipped.PurchaseShot && shipped.Tips && shipped.Hangouts && shipped.Difficulty == "Normal");
        T.True("Shipped INI: defaults match the code", shipped.MinSecondsBetweenTexts == 30 && shipped.IncomeGoesTo == "playing" && shipped.BodyguardsStayWithCharacter && shipped.RivalAlertRange == 25
            && shipped.LiveDefense && shipped.TurfFrequency == AttackFrequency.Normal && shipped.NotifyLevel == NoteLevel.All && shipped.FrontPerks && shipped.DriveBy);

        var c = Config.FromIni(IniFile.Parse("[General]\nOfficeButton=false\n[Sound]\nEffects=false\n[Attacks]\nCooldownMinutes=90\nLiveDefense=false\nFirstAttackDelayMinutes=0\n"
            + "[Turf]\nFrequency=Off\n[Notifications]\nLevel=Minimal\nMinSecondsBetween=45\nTaunts=false\n[Rivals]\nAlertRange=500\n"), null);
        T.True("Controller button and sound settings read", !c.OfficeButton && !c.SoundEffects);
        T.True("Attack settings read", c.CooldownMinutes == 90 && !c.LiveDefense && c.FirstAttackDelayMinutes == 0);
        T.True("Turf and notification settings read", c.TurfFrequency == AttackFrequency.Off && c.NotifyLevel == NoteLevel.Minimal && c.MinSecondsBetweenTexts == 45 && !c.Taunts);
        T.Check("Out-of-range alert range falls back to 25", c.RivalAlertRange, 25, 0);

        var s = SaveService.NewEmpire();
        s.Fronts.Add(new FrontState { Id = "x", Owner = Owners.Player });
        s.Heat = Heat.Neutral; // steady streets: the plain frequency
        long now = 200 * 60000L;
        s.LastAttackMs = now - 60 * 60000L;
        T.True("Cooldown 90 min: no attack after 60 min", !Attacks.CanPlan(s, now, now, "Normal", 90, 10));
        T.True("Cooldown 0 uses Frequency (60 min): attack allowed after 61 min", Attacks.CanPlan(s, now + 60000, now, "Normal", 0, 10));
        T.True("Frequency Off still blocks a custom cooldown", !Attacks.CanPlan(s, now, now, "Off", 5, 10));
        T.True("First attack delay 0: attacks right after loading", Attacks.CanPlan(s, now, 1000, "Normal", 0, 0));
        T.Check("Turf Off: no moves", Turf.ChanceFor("Off"), 0, 0);
        T.Check("Turf High: 40% a night per crew", Turf.ChanceFor("High"), 0.4, 0.0001);

        T.Section("Notification queue (no spam)");
        var set = new NoteSettings { MinSecondsBetween = 20 };
        var q = new NotifyQueue();
        q.Enqueue(N(NoteKind.StreetWord, "gossip"), set, 0);
        q.Enqueue(N(NoteKind.Taunt, "taunt"), set, 0);
        q.Enqueue(N(NoteKind.AttackWarning, "warning"), set, 0);
        T.Equal("Important messages jump the queue", q.Next(set, 0).Message, "warning");
        T.True("Nothing else for 20 seconds", q.Next(set, 19999) == null);
        T.Equal("Then story before gossip", q.Next(set, 20000).Message, "taunt");
        T.Equal("Then the gossip", q.Next(set, 40000).Message, "gossip");

        q.Enqueue(N(NoteKind.StreetWord, "stale"), set, 50000);
        T.True("Gossip waiting over 5 minutes is dropped", q.Next(set, 50000 + 6 * 60000) == null);

        var minimal = new NoteSettings { Level = NoteLevel.Minimal };
        T.True("Minimal: attack warnings get through", NotifyQueue.Allowed(NoteKind.AttackWarning, minimal));
        T.True("Minimal: no midnight report", !NotifyQueue.Allowed(NoteKind.Midnight, minimal));
        var important = new NoteSettings { Level = NoteLevel.Important };
        T.True("Important: guard deaths get through", NotifyQueue.Allowed(NoteKind.GuardDeath, important));
        T.True("Important: no taunts or gossip", !NotifyQueue.Allowed(NoteKind.Taunt, important) && !NotifyQueue.Allowed(NoteKind.StreetWord, important));
        T.True("Switches: taunts off blocks taunts", !NotifyQueue.Allowed(NoteKind.Taunt, new NoteSettings { Taunts = false }));
        T.True("Switches: midnight report off", !NotifyQueue.Allowed(NoteKind.Midnight, new NoteSettings { MidnightReport = false }));

        var flood = new NotifyQueue();
        for (int i = 0; i < 30; i++) flood.Enqueue(N(i == 29 ? NoteKind.AttackResult : NoteKind.StreetWord, "m" + i), set, i);
        T.Check("A flood is capped at 12 queued", flood.Count, NotifyQueue.MaxQueued, 0);
        string longText = "~h~Car Wash under attack~h~~n~The ~r~Dead Kings~s~ are hitting the Car Wash right now. Your people can hold about 4 minutes. Get there and fight beside them, or leave it to them. Route's on your GPS.";
        var pieces = NotifyQueue.Pieces(longText, 99, 10);
        T.True("Long alerts are sent whole, in pieces of 99 characters or less", string.Concat(pieces) == longText && pieces.TrueForAll(x => x.Length <= 99) && pieces.Count >= 2);
        T.True("...never split inside a colour code", pieces.TrueForAll(x => (x.Length - x.Replace("~", "").Length) % 2 == 0));
        var night = new[] { "Fronts brought in ~g~$12,500~s~, wages ~g~$2,500~s~, net ~g~$10,000~s~.", new string('a', 70), new string('b', 60), "Short one." };
        string fit = NotifyQueue.Fit(night, 1, NotifyQueue.ReportWidth, "More.");
        T.True("The midnight report stays short and says where the rest is", fit.StartsWith(night[0] + " " + night[1]) && !fit.Contains("bbb") && fit.EndsWith("Short one. More.") && NotifyQueue.Width(fit) <= NotifyQueue.ReportWidth);
        var late = new NotifyQueue();
        var ns = new NoteSettings { MinSecondsBetween = 30 };
        late.MarkSent(0);
        late.Enqueue(new Note { Kind = NoteKind.AttackResult, Message = "held" }, ns, 1000);
        late.Enqueue(new Note { Kind = NoteKind.AttackWarning, Message = "attack" }, ns, 1000);
        late.Enqueue(new Note { Kind = NoteKind.Taunt, Message = "I'm coming" }, ns, 1000);
        T.True("An attack warning doesn't wait out the gap between messages", late.Next(ns, 2000) == null && late.Next(ns, 3000) != null);
        late.AttackOver();
        T.True("Once the attack is over its warning and threats are dropped", late.Count <= 1);
        T.Equal("A quiet night is sent whole", NotifyQueue.Fit(new[] { "One.", "Two." }, 1, 160, "More."), "One. Two.");
        T.Equal("Long lists of names end in a number", NotifyQueue.Names(new[] { "A", "B", "C", "D", "E" }, ", ") + "|" + NotifyQueue.Names(new[] { "A", "B", "C" }, ", "), "A, B +3|A, B, C");
        T.True("A short alert is one piece", NotifyQueue.Pieces("Waypoint set.", 99, 10).Count == 1);
        string ru = "~r~Dead Kings~s~ держат точку ~r~Car Wash~s~, а ваши люди продержатся ещё минуты четыре. Нажми ~INPUT_FRONTEND_ACCEPT~, чтобы открыть Офис и нанять новых бойцов за ~g~$1,500~s~ каждого.";
        string ja = string.Concat(System.Linq.Enumerable.Repeat("フロントを守るガードが~g~$1,500~s~で雇える。", 12));
        foreach (string line in new[] { ru, ja })
        {
            var cut = NotifyQueue.Pieces(line, NotifyQueue.PieceBytes, 100);
            T.True("Other alphabets too: whole, 99 bytes a piece, codes unbroken (" + cut.Count + " pieces)", string.Concat(cut) == line
                && cut.TrueForAll(x => System.Text.Encoding.UTF8.GetByteCount(x) <= 99 && (x.Length - x.Replace("~", "").Length) % 2 == 0));
        }
        string very = string.Concat(System.Linq.Enumerable.Repeat("~r~Dead Kings~s~ удерживают точку и ждут подкрепления. ", 25));
        var parts = NotifyQueue.Parts(very, NotifyQueue.PieceBytes, NotifyQueue.MostPieces);
        T.True("A text too long for one message goes on in the next (" + parts.Count + ")", parts.Count > 1 && Paint.Plain(string.Concat(parts)) == Paint.Plain(very)
            && parts.TrueForAll(x => NotifyQueue.Pieces(x, NotifyQueue.PieceBytes, 100).Count <= NotifyQueue.MostPieces));

        Paint.OwnerOf = id => id == "a" ? Owners.Velvet : id == "b" ? Owners.Player : Owners.CrownKings;
        Paint.PlayerColor = () => "purple";
        string vs = CrewColors.Get(CrewColors.ForCrew(Owners.Velvet)).Text;
        T.Equal("A front wears its owner's colour", Paint.Front(new FrontDef { Id = "a", Name = "Bank" }), vs + "~h~Bank~h~~s~");
        T.Equal("...and so do a crew's people", Paint.Of(Owners.Velvet, "Celeste Marchand"), vs + "Celeste Marchand~s~");
        T.Equal("Your fronts and guards wear yours", Paint.Front(new FrontDef { Id = "b", Name = "Bar" }) + Paint.Guard("Mateo"), "~p~~h~Bar~h~~s~~p~~h~Mateo~h~~s~");
        Paint.Fronts = () => new[] { new FrontDef { Id = "a", Name = "Bank" }, new FrontDef { Id = "b", Name = "Bank Bar", Short = "Bar" } };
        T.Equal("A front inside a saved sentence is painted too, the longest name first", Paint.Within("Took the Bank Bar from the Bank"), "Took the ~p~~h~Bank Bar~h~~s~ from the " + vs + "~h~Bank~h~~s~");
        T.True("...text without one, or already painted, stays as it is", Paint.Within("No moves yet") == "No moves yet" && Paint.Within("~r~Bar~s~") == "~r~Bar~s~" && Paint.Within(null) == null);
        Paint.Fronts = null;
        T.Equal("Other places are only bold", Paint.Place("Strawberry"), "~h~Strawberry~h~");
        var doors = new[] { new FrontDef { Id = "a", Name = "Bank", Door = Spot.At(25.2f, -1391.98f, 1, 0) }, new FrontDef { Id = "b", Name = "Bar", Door = Spot.At(98.9f, -1309.5f, 1, 0) }, new FrontDef { Id = "c", Name = "Sale", Door = Spot.At(5, 5, 1, 0) } };
        var before = Paint.OwnerOf;
        Paint.OwnerOf = id => id == "c" ? Owners.ForSale : before(id);
        var culture = System.Threading.Thread.CurrentThread.CurrentCulture;
        System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE");
        Working.SharePlaces(Paint.Places(doors));
        System.Threading.Thread.CurrentThread.CurrentCulture = culture;
        T.Equal("Other mods get each owned front's door and colour", (string)AppDomain.CurrentDomain.GetData("FrontsAndRivals.PlaceColors"), "25.20,-1391.98," + vs + ";98.90,-1309.50,~p~");
        Working.Withdraw();
        T.True("...and nothing once the mod stops", AppDomain.CurrentDomain.GetData("FrontsAndRivals.PlaceColors") == null);
        T.Equal("A front for sale is only bold", Paint.Front(doors[2]), "~h~Sale~h~");
        var boldCut = NotifyQueue.Parts(string.Concat(System.Linq.Enumerable.Repeat("~o~~h~Hands On Car Wash~h~~s~ удерживают ", 30)), NotifyQueue.PieceBytes, NotifyQueue.MostPieces);
        T.True("Bold never runs on into the next message", boldCut.Count > 1 && boldCut.TrueForAll(x => (x.Length - x.Replace("~h~", "").Length) / 3 % 2 == 0));
        T.Equal("Money is green", Paint.Cash("$500"), "~g~$500~s~");
        T.Equal("Menu titles drop the codes", Paint.Plain("~r~Car Wash~s~ held"), "Car Wash held");
        foreach (LeaderTrait lt in Enum.GetValues(typeof(LeaderTrait))) T.True("A leader's character has a name: " + lt, Lang.Has("world.nemesis.trait." + lt.ToString().ToLowerInvariant()));
        foreach (string id in new[] { Owners.CrownKings, Owners.Ironside, Owners.Velvet }) T.True("A crew's type has a name: " + id, Lang.Has("data.crewStyle." + id));
        Paint.OwnerOf = null; Paint.PlayerColor = null;
        T.Equal("...and the important one survived the cap", flood.Next(set, 100).Message, "m29");

        var nogap = new NoteSettings { MinSecondsBetween = 0 };
        var q2 = new NotifyQueue();
        q2.Enqueue(N(NoteKind.Midnight, "a"), nogap, 0);
        q2.Enqueue(N(NoteKind.Midnight, "b"), nogap, 0);
        T.True("Gap 0: back to back", q2.Next(nogap, 0) != null && q2.Next(nogap, 0) != null);

    }

    static Note N(NoteKind k, string msg) { return new Note { Kind = k, Message = msg, Sender = "s", Subject = "t" }; }
}
