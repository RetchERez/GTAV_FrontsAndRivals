using System;
using System.Linq;
using System.Globalization;
using System.Threading;
using FrontsAndRivals.Core;
using FrontsAndRivals.Dev;
using FrontsAndRivals.Spawn;

static class CoreTests
{
    public static void Run()
    {
        FailureWindowTests();
        FreeRoamTests();
        LangTests();
        LangFileTests();
        SchedulerTests();
        RngTests();
        ConfigTests();
        MarkerTests();
        DevFormatTests();
    }

    static void LangTests()
    {
        T.Section("Languages");
        T.True("Auto follows GTA's own language; Turkish is picked by hand", Lang.Resolve("auto", 2) == "de" && Lang.Resolve("", 0) == "en" && Lang.Resolve("tr", 0) == "tr" && Lang.Resolve("TR", 7) == "tr" && Lang.Resolve("nonsense", 1) == "en");
        T.True("Korean, Japanese and Chinese only where the game has their letters", !Lang.CanShow("ja", 0) && Lang.CanShow("ja", 10) && !Lang.CanShow("ko", 10) && Lang.CanShow("ru", 0) && Lang.CanShow("tr", 0));
        T.True("All 13 of GTA's languages and Turkish", Lang.Codes.Length == 14 && Lang.Names.Length == 14 && Lang.CodeForGame(12) == "zh-Hans" && Lang.CodeForGame(5) == "pt-BR");
        var en = new System.Collections.Generic.Dictionary<string, string> { { "raid.off", "Raid on the {front} called off." }, { "only.en", "Only in English" }, { "guards.one", "{n} guard" }, { "guards.other", "{n} guards" } };
        var tr = new System.Collections.Generic.Dictionary<string, string> { { "raid.off", "{front} baskını iptal edildi." }, { "guards.other", "{n} koruma" } };
        Lang.Use(en, tr, "tr");
        T.True("A translated line fills its gaps", Lang.T("raid.off", "front", "Car Wash") == "Car Wash baskını iptal edildi.");
        T.True("A line not yet translated falls back to English, never blank", Lang.T("only.en") == "Only in English" && Lang.T("no.such.key") == "no.such.key");
        T.True("Plurals: Turkish uses one form for any count", Lang.Plural("guards", 1) == "1 koruma" && Lang.Plural("guards", 3) == "3 koruma");
        Lang.Use(en, null, "en");
        T.True("Plurals: English one and other", Lang.Plural("guards", 1) == "1 guard" && Lang.Plural("guards", 2) == "2 guards");
        T.True("Plural forms: Russian 1 / 3 / 5 / 21 / 11", Lang.PluralForm("ru", 1) == "one" && Lang.PluralForm("ru", 3) == "few" && Lang.PluralForm("ru", 5) == "many" && Lang.PluralForm("ru", 21) == "one" && Lang.PluralForm("ru", 11) == "many");
        T.True("Plural forms: Polish 1 / 2 / 5 / 22, French 0 and 1 are one, Japanese only other", Lang.PluralForm("pl", 1) == "one" && Lang.PluralForm("pl", 2) == "few" && Lang.PluralForm("pl", 5) == "many" && Lang.PluralForm("pl", 22) == "few"
            && Lang.PluralForm("fr", 0) == "one" && Lang.PluralForm("ja", 1) == "other");
        string p = Lang.Pseudo("Raid on the {front}, ~r~now~s~.");
        T.True("The pseudo-language is longer and accented, and keeps gaps and colour codes", p.Length > 30 && p.Contains("{front}") && p.Contains("~r~") && p.Contains("Ràîd"));
        T.True("Gap names can be compared across languages", string.Join(",", Lang.Gaps("{b} and {a}").ToArray()) == "a,b");
        Lang.Use(en, null, "tr");
        T.True("Lowercasing mid-sentence follows the language: Turkish dotted I, German nouns keep their capital", Lang.Lower("KIRMIZI İŞ") == "kırmızı iş");
        T.True("Turkish banner titles use letters the title font has", Lang.BannerTitle("İŞLETME KAYBEDİLDİ ığ Ğş ÖÜÇ") == "ISLETME KAYBEDILDI ig Gs ÖÜÇ");
        Lang.Use(en, null, "de");
        T.True("German keeps capitals", Lang.Lower("Kameras") == "Kameras");
        T.True("Other languages' banner titles are untouched", Lang.BannerTitle("ERZFEIND GETÖTET") == "ERZFEIND GETÖTET");
        Program.LoadEnglish();
        T.True("English lowercases as before", Lang.Lower("Reinforced Doors") == "reinforced doors");
    }

    static string Root()
    {
        string dir = System.AppDomain.CurrentDomain.BaseDirectory;
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir, "src", "Content", "lang"))) dir = System.IO.Path.GetDirectoryName(dir);
        return dir;
    }

    static void LangFileTests()
    {
        T.Section("Language files");
        string root = Root();
        string langDir = System.IO.Path.Combine(root, "src", "Content", "lang");
        var en = Lang.Read(System.IO.Path.Combine(langDir, "en.json"));
        T.True("English has every line (over 500)", en.Count > 500);

        // Every language file: only keys English has, the same {gaps}, and GTA's ~codes~ in the same order.
        var codeRx = new System.Text.RegularExpressions.Regex("~[a-zA-Z_]+~");
        foreach (string f in System.IO.Directory.GetFiles(langDir, "*.json"))
        {
            string code = System.IO.Path.GetFileNameWithoutExtension(f);
            if (code == "en" || code.StartsWith("lines.")) continue; // crew lines: tools/check_lang.py
            var tr = Lang.Read(f);
            var bad = new System.Collections.Generic.List<string>();
            foreach (var kv in tr)
            {
                string baseKey = kv.Key;
                foreach (string form in new[] { ".one", ".few", ".many", ".other" })
                    if (kv.Key.EndsWith(form)) { baseKey = kv.Key.Substring(0, kv.Key.Length - form.Length) + ".other"; break; }
                string enText;
                if (!en.TryGetValue(kv.Key, out enText) && !en.TryGetValue(baseKey, out enText)) { bad.Add(kv.Key + " (not in English)"); continue; }
                var g1 = Lang.Gaps(enText); var g2 = Lang.Gaps(kv.Value);
                g1.Remove("n"); g2.Remove("n"); // a one-form may write the number out
                if (string.Join(",", new System.Collections.Generic.HashSet<string>(g1).OrderBy(x => x)) != string.Join(",", new System.Collections.Generic.HashSet<string>(g2).OrderBy(x => x))) bad.Add(kv.Key + " (gaps)");
                if (string.Join("", codeRx.Matches(enText).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).Where(c => c != "~n~"))
                    != string.Join("", codeRx.Matches(kv.Value).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).Where(c => c != "~n~"))) bad.Add(kv.Key + " (~codes~)");
            }
            T.True(code + ".json: every line has English's gaps and colour codes" + (bad.Count > 0 ? ": " + string.Join("; ", bad.Take(8)) : ""), bad.Count == 0);
            T.True(code + ".json is one of the 14 languages", Lang.Codes.Contains(code));
        }

        // Pop-ups and help boxes stay short in every language, with ordinary long names filled in. Save and install errors may run longer.
        var fills = new object[] { "front", "Cold Storage", "crew", "Vinewood Elite", "rival", "Vinewood Elite", "area", "Mirror Park", "leader", "Marcus \"Two-Step\" Delgado", "guard", "Mateo \"Smoke\"",
            "guard_new", "Marcus \"Two-Step\" Delgado", "name", "Mateo \"Smoke\"", "cash", "$12,500", "income", "$12,500", "wages", "$2,500", "net", "$10,000", "n", "4", "list", "Mateo \"Smoke\", Nadia \"Brick\"",
            "lostPeople", "3 of their people", "cost", "", "keys", "F7", "officeKeys", "F7", "scar", "put me down at the Cold Storage" };
        var popup = new System.Text.RegularExpressions.Regex(@"^(attack|main|perk|spawn|ui\.tips|world\.heat|world\.nemesis\.(calmed|furious|vendetta))\b(?!.*(banner|\.job\.|\.log\.|\.save\.|startOver|noLemon|installedTwice))");
        foreach (string code in Lang.Codes)
        {
            int most = code == "en" ? 100 : 120;
            var tooLong = new System.Collections.Generic.List<string>();
            foreach (var kv in Lang.Read(System.IO.Path.Combine(langDir, code + ".json")))
                if (popup.IsMatch(kv.Key) && NotifyQueue.Width(Lang.Fill(kv.Value, fills)) > most) tooLong.Add(kv.Key + " " + NotifyQueue.Width(Lang.Fill(kv.Value, fills)));
            string linesPath = code == "en" ? System.IO.Path.Combine(root, "src", "Content", "lines.json") : System.IO.Path.Combine(langDir, "lines." + code + ".json");
            foreach (System.Text.RegularExpressions.Match m in new System.Text.RegularExpressions.Regex("\"((?:[^\"\\\\]|\\\\.)*)\"").Matches(System.IO.File.ReadAllText(linesPath)))
                if (NotifyQueue.Width(Lang.Fill(m.Groups[1].Value.Replace("\\\"", "\""), fills)) > most) tooLong.Add(m.Groups[1].Value);
            T.True(code + ": every pop-up fits in " + most + " characters" + (tooLong.Count > 0 ? ": " + string.Join("; ", tooLong) : ""), tooLong.Count == 0);
        }

        // The code: every Lang.T / Lang.Plural with a written key must find it in English.
        var keyRx = new System.Text.RegularExpressions.Regex(@"Lang\.(T|Plural)\(""([a-zA-Z0-9_.]+)""");
        var missing = new System.Collections.Generic.List<string>();
        var leftovers = new System.Collections.Generic.List<string>();
        // Display calls that must never get a sentence written in the code.
        var shown = new System.Text.RegularExpressions.Regex(@"(OnScreen\.\w+|Notification\.Show|ShowHelpText|ShowSubtitle|Notifier\.Post|new NativeItem|new NativeListItem<[^>]+>|new NativeCheckboxItem|new NativeSubmenuItem|FightHud\.Draw|Banners\.\w+)\(\s*""[^""]*[A-Za-z]{2}");
        foreach (string f in System.IO.Directory.GetFiles(System.IO.Path.Combine(root, "src"), "*.cs", System.IO.SearchOption.AllDirectories))
        {
            string rel = f.Substring(root.Length + 1).Replace('\\', '/');
            if (rel.Contains("/Dev/") || rel.Contains("/obj/") || rel.Contains("/bin/")) continue;
            string text = System.IO.File.ReadAllText(f);
            foreach (System.Text.RegularExpressions.Match m in keyRx.Matches(text))
            {
                string k = m.Groups[2].Value;
                if (k.EndsWith(".")) continue; // built from parts
                bool ok = m.Groups[1].Value == "T" ? en.ContainsKey(k) : en.ContainsKey(k + ".other") && en.ContainsKey(k + ".one");
                if (!ok) missing.Add(rel + ": " + k);
            }
            int ln = 0;
            foreach (string line in text.Split('\n'))
            {
                ln++;
                string t = line.Trim();
                if (t.StartsWith("//") || line.Contains("Log.") || line.Contains("DevNotice")) continue;
                if (shown.IsMatch(line)) leftovers.Add(rel + ":" + ln);
            }
        }
        T.True("Every key the code asks for is in English" + (missing.Count > 0 ? ": " + string.Join("; ", missing.Take(8)) : ""), missing.Count == 0);
        T.True("No menu row, notification, help text or subtitle has its text written in the code" + (leftovers.Count > 0 ? ": " + string.Join("; ", leftovers.Take(10)) : ""), leftovers.Count == 0);
    }

    static void FreeRoamTests()
    {
        T.Section("Free roam only");
        var block = new System.Collections.Generic.HashSet<string>(FreeRoamRules.Blocking);
        T.True("Story missions, heists and Strangers and Freaks pause the mod", block.Contains("franklin1") && block.Contains("jewelry_heist") && block.Contains("rural_bank_prep1") && block.Contains("nigel1") && block.Contains("bailbond1") && block.Contains("assassin_valet"));
        T.True("Side jobs and minigames pause it", block.Contains("taxiservice") && block.Contains("towing") && block.Contains("golf") && block.Contains("darts") && block.Contains("triathlonsp") && block.Contains("rampage3") && block.Contains("friendactivity") && block.Contains("director_mode"));
        T.True("Always-on controllers, launchers and ambient watchers never do (or the mod would never run)",
            FreeRoamRules.Blocking.All(n => !n.StartsWith("launcher_") && !n.StartsWith("controller_") && !n.EndsWith("_controller") && !n.EndsWith("amb") && !n.EndsWith("_ambient") && n != "main" && n != "blip_controller"));
        T.True("No name twice", block.Count == FreeRoamRules.Blocking.Length);
        T.True("Scripts that run just from being nearby never pause it (the strip club next to Brewer's Drop, tennis at Michael's, golfers on the course)", !block.Contains("golf_ai_foursome") && !block.Contains("stripclub") && !block.Contains("tennis_family"));
        T.True("Only Michael, Franklin and Trevor count as you", FreeRoamRules.Protagonists.Length == 3 && FreeRoamRules.Protagonists.Contains("player_one"));
        T.True("Franklin's mission letters and Strangers and Freaks mark mission starts; a safehouse doesn't", FreeRoamRules.IsMissionStartSprite(212) && FreeRoamRules.IsMissionStartSprite(66) && !FreeRoamRules.IsMissionStartSprite(40));
    }

    static void FailureWindowTests()
    {
        T.Section("FailureWindow (3 failures in 60 s)");
        var w = new FailureWindow();
        T.True("1st failure doesn't trip", !w.Record(0));
        T.True("2nd failure doesn't trip", !w.Record(10000));
        T.True("3rd failure within 60 s trips", w.Record(59000));

        var spread = new FailureWindow();
        spread.Record(0); spread.Record(40000);
        T.True("3 failures over 61 s don't trip", !spread.Record(61000));
        T.True("...but the next one 20 s later does (40, 61, 61+20 within 60 s)", spread.Record(81000));
    }

    static void SchedulerTests()
    {
        T.Section("Scheduler");
        int runs = 0, uiRuns = 0, failures = 0, disabled = 0;
        var s = new Scheduler((job, display, ex, off) => { failures++; if (off) disabled++; });
        s.Add("Every500", "x", 500, () => runs++);
        s.Add("UI", "ui", 0, () => uiRuns++, runWhilePaused: true);

        // 10 s of open gate at 60 fps -> 1 run at t=0, then every 500 ms.
        int now = 1000;
        for (int i = 0; i < 600; i++) { s.Update(now, true); now += 16; }
        T.Check("500 ms job runs ~20 times in ~9.6 s", runs, 20, 1);
        T.Check("UI job runs every tick", uiRuns, 600, 0);

        // 10 s paused: gated job stops, clock freezes, UI keeps going.
        int runsBefore = runs; long activeBefore = s.ActiveMs;
        for (int i = 0; i < 600; i++) { s.Update(now, false); now += 16; }
        T.Check("Gated job doesn't run while paused", runs - runsBefore, 0, 0);
        T.Check("Free-roam clock frozen while paused", s.ActiveMs - activeBefore, 0, 0);
        T.Check("UI job still runs while paused", uiRuns, 1200, 0);

        // Resume: no catch-up burst after the pause.
        s.Update(now, true); now += 16;
        s.Update(now, true);
        T.True("No burst of runs right after resuming", runs - runsBefore <= 1);

        // Big real-time jump (e.g. pause menu) advances the free-roam clock by at most 1 s.
        long a0 = s.ActiveMs;
        s.Update(now + 300000, true);
        T.Check("Clock step capped at 1 s", s.ActiveMs - a0, Scheduler.MaxStepMs, 0);

        // A throwing job: 3 throws in 60 s disables it; others keep running.
        int good = 0, bad = 0;
        var s2 = new Scheduler((job, display, ex, off) => { failures++; if (off) disabled++; });
        s2.Add("Bad", "bad", 0, () => { bad++; throw new InvalidOperationException("boom"); });
        s2.Add("Good", "good", 0, () => good++);
        int t = 0;
        for (int i = 0; i < 10; i++) { s2.Update(t, true); t += 16; }
        T.Check("Throwing job ran exactly 3 times before switching off", bad, 3, 0);
        T.True("Throwing job is off, but not for good", !s2.IsDisabled("Bad") && s2.Off() == "Bad");
        T.Check("Other job kept running every tick", good, 10, 0);
        T.Check("Failure handler saw one disable", disabled, 1, 0);
        s2.Update(Scheduler.RestMs - 1000, true);
        T.Check("It's left alone for three minutes", bad, 3, 0);
        for (int i = 0; i < 10; i++) s2.Update(Scheduler.RestMs + 100 + i * 16, true);
        T.Check("...then gets another three tries", bad, 6, 0);
        for (int round = 2; round < 6; round++) for (int i = 0; i < 10; i++) s2.Update((Scheduler.RestMs + 1000) * round + i * 16, true);
        T.True("Failing every time, it's off for the session after the third round", bad == 9 && disabled == 3 && s2.IsDisabled("Bad"));
        bool broken = true; int ok = 0;
        var s3 = new Scheduler((job, display, ex, off) => { });
        s3.Add("Hiccup", "hiccup", 0, () => { if (broken) throw new InvalidOperationException("once"); ok++; });
        for (int i = 0; i < 5; i++) s3.Update(i * 16, true);
        broken = false;
        for (int i = 0; i < 5; i++) s3.Update(Scheduler.RestMs + 1000 + i * 16, true);
        T.True("A job that only had a bad moment is back by itself", ok == 5 && !s3.IsDisabled("Hiccup"));
    }

    static void RngTests()
    {
        T.Section("Rng (one seeded generator per save)");
        var a = new Rng(12345UL);
        var b = new Rng(12345UL);
        bool same = true;
        for (int i = 0; i < 1000; i++) if (a.NextDouble() != b.NextDouble()) same = false;
        T.True("Same state gives the same sequence", same);

        // Save mid-sequence, restore, continue identically.
        ulong saved = a.State;
        double next1 = a.NextDouble(), next2 = a.NextDouble();
        var restored = new Rng(saved);
        T.True("Restored state continues the exact sequence", restored.NextDouble() == next1 && restored.NextDouble() == next2);

        var r = new Rng(99UL);
        bool inRange = true; double sum = 0;
        for (int i = 0; i < 100000; i++)
        {
            double d = r.NextDouble(); sum += d;
            if (d < 0 || d >= 1) inRange = false;
            int n = r.Next(5, 10);
            if (n < 5 || n >= 10) inRange = false;
        }
        T.True("NextDouble in [0,1) and Next(5,10) in [5,10)", inRange);
        T.Check("NextDouble mean ~0.5", sum / 100000, 0.5, 0.01);
        T.True("Different seeds differ", new Rng(1).NextDouble() != new Rng(2).NextDouble());
    }

    static void ConfigTests()
    {
        T.Section("Config (FrontsAndRivals.ini)");
        var defaults = Config.FromIni(IniFile.Parse(""), null);
        T.True("Empty INI: Enabled defaults true", defaults.Enabled);
        T.True("Empty INI: DevTools defaults false", !defaults.DevTools);
        T.True("Empty INI: Frequency defaults Normal", defaults.Frequency == AttackFrequency.Normal);
        T.Check("Empty INI: HoldMinutes defaults 5", defaults.HoldMinutes, 5, 0);

        string ini = "; comment\r\n[General]\r\nEnabled = false\r\n[attacks]\r\nfrequency=high ; inline comment\r\nHoldMinutes=99\r\n"
                   + "[Economy]\r\nIncomeMultiplier=1.5\r\nWageMultiplier=abc\r\n[Debug]\r\nDevTools=TRUE\r\n";
        int warnings = 0;
        var c = Config.FromIni(IniFile.Parse(ini), w => warnings++);
        T.True("Enabled=false read", !c.Enabled);
        T.True("Section and key names are case-insensitive", c.Frequency == AttackFrequency.High);
        T.True("DevTools=TRUE read", c.DevTools);
        T.Check("Out-of-range HoldMinutes falls back to 5", c.HoldMinutes, 5, 0);
        T.Check("IncomeMultiplier 1.5", c.IncomeMultiplier, 1.5, 0);
        T.Check("Bad WageMultiplier falls back to 1.0", c.WageMultiplier, 1.0, 0);
        T.Check("Two warnings logged", warnings, 2, 0);

        // A comma-decimal locale must not change how the INI is read.
        CultureInfo old = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
        var de = Config.FromIni(IniFile.Parse("[Economy]\nIncomeMultiplier=2.5\n"), null);
        Thread.CurrentThread.CurrentCulture = old;
        T.Check("INI decimals read the same on a German locale", de.IncomeMultiplier, 2.5, 0);
    }

    static void MarkerTests()
    {
        T.Section("Cleanup markers");
        // Known game hashes (SHVDN RelationshipGroupHash source) prove Markers.Hash is the game's hash.
        T.True("Hash(\"PLAYER\") = 0x6F0783F5", (uint)Markers.Hash("PLAYER") == 0x6F0783F5u);
        T.True("Hash(\"COP\") = 0xA49E591C", (uint)Markers.Hash("COP") == 0xA49E591Cu);
        T.True("Hash(\"AMBIENT_GANG_FAMILY\") = 0x45897C40", (uint)Markers.Hash("AMBIENT_GANG_FAMILY") == 0x45897C40u);
        T.True("Hash is case-insensitive like the game's", Markers.Hash("fr_guards") == Markers.Hash("FR_GUARDS"));
        T.True("FR_GUARDS is a mod group", Markers.IsModGroup(Markers.Hash("FR_GUARDS")));
        T.True("FR_PEACE is a mod group too, so a leftover is always swept", Markers.IsModGroup(Markers.Hash(Markers.PeaceGroup)) && Array.IndexOf(Markers.AllGroups, Markers.PeaceGroup) >= 0);
        T.True("PLAYER is not a mod group", !Markers.IsModGroup(Markers.Hash("PLAYER")));

        T.Equal("Pawn shop held by Dead Kings plate", Markers.MakePlate(3, Markers.OwnerCrownKings), "FR03CK");
        T.Equal("Front 12 held by you", Markers.MakePlate(12, Markers.OwnerPlayer), "FR12YU");
        T.True("FR03CK is a mod plate", Markers.IsModPlate("FR03CK"));
        T.True("Padded plate ' FR03CK ' still matches", Markers.IsModPlate(" FR03CK "));
        T.True("FRANKLIN is not a mod plate", !Markers.IsModPlate("FRANKLIN"));
        T.True("FR1 is not a mod plate", !Markers.IsModPlate("FR1"));
        T.True("FR03ck (lowercase) is not a mod plate", !Markers.IsModPlate("FR03ck"));
        T.True("46EEK572 (random plate) is not a mod plate", !Markers.IsModPlate("46EEK572"));
        T.True("null plate is not a mod plate", !Markers.IsModPlate(null));
    }

    static void DevFormatTests()
    {
        T.Section("F9 position snippet");
        T.Equal("Snippet format", DevFormat.PositionJson(123.456f, -45.6f, 30.04f, 90f),
            "{ \"x\": 123.46, \"y\": -45.60, \"z\": 30.04, \"h\": 90.0 }");
        T.Equal("Negative heading wraps to 0-360", DevFormat.PositionJson(0, 0, 0, -90f),
            "{ \"x\": 0.00, \"y\": 0.00, \"z\": 0.00, \"h\": 270.0 }");
        CultureInfo old = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR");
        string fr = DevFormat.PositionJson(1.5f, 2.5f, 3.5f, 4.5f);
        Thread.CurrentThread.CurrentCulture = old;
        T.Equal("Dot decimals on a French locale", fr, "{ \"x\": 1.50, \"y\": 2.50, \"z\": 3.50, \"h\": 4.5 }");
    }
}
