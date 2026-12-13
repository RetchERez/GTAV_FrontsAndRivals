// Fronts & Rivals: languages. Every player-facing line lives in scripts/FrontsAndRivals/lang/<code>.json as
// "key": "text with {named} gaps". English (en.json) is complete and always loaded; the chosen language is laid over it,
// so anything not yet translated falls back to English, never to a blank or a key name.
// Language: "auto" follows GTA's own setting (its 13 languages); Turkish, which GTA doesn't have, is picked by hand.
// "qps" is a test pseudo-language: English with accents and 30% longer, to spot text left in the code or running out
// of a menu row. Pure: no game calls, unit-tested.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace FrontsAndRivals.Core
{
    public static class Lang
    {
        /// <summary>Language codes in GTA's own order (Game.Language 0-12), then Turkish.</summary>
        public static readonly string[] Codes = { "en", "fr", "de", "it", "es", "pt-BR", "pl", "ru", "ko", "zh-Hant", "ja", "es-MX", "zh-Hans", "tr" };

        /// <summary>Each language's own name, as the Office's Language setting shows it.</summary>
        public static readonly string[] Names = { "English", "Français", "Deutsch", "Italiano", "Español", "Português (Brasil)", "Polski",
                                                  "Русский", "한국어", "繁體中文", "日本語", "Español (México)", "简体中文", "Türkçe" };

        /// <summary>Languages whose letters GTA's fonts only carry when the game itself runs in that language.</summary>
        public static bool NeedsGameFont(string code) { return code == "ko" || code == "ja" || code == "zh-Hant" || code == "zh-Hans"; }

        /// <summary>Can this game show that language's letters? The wrong one would be a row of empty squares.</summary>
        public static bool CanShow(string code, int gameLanguage) { return !NeedsGameFont(code) || CodeForGame(gameLanguage) == code; }

        public static string CodeForGame(int gameLanguage) { return gameLanguage >= 0 && gameLanguage <= 12 ? Codes[gameLanguage] : "en"; }

        /// <summary>The language to use: a fixed choice from the INI or Office, or "auto" = GTA's own.</summary>
        public static string Resolve(string setting, int gameLanguage)
        {
            if (string.IsNullOrEmpty(setting) || setting.Equals("auto", StringComparison.OrdinalIgnoreCase)) return CodeForGame(gameLanguage);
            foreach (string c in Codes) if (c.Equals(setting, StringComparison.OrdinalIgnoreCase)) return c;
            if (setting.Equals("qps", StringComparison.OrdinalIgnoreCase)) return "qps";
            return "en";
        }

        private static Dictionary<string, string> _en = new Dictionary<string, string>();
        private static Dictionary<string, string> _cur = new Dictionary<string, string>();
        private static readonly HashSet<string> _missing = new HashSet<string>();
        private static Action<string> _log = s => { };

        public static string Current { get; private set; } = "en";

        /// <summary>Loads English and the chosen language from a lang folder. Safe to call again to switch.</summary>
        public static void Load(string dir, string code, Action<string> log)
        {
            _log = log ?? (s => { });
            _en = Read(Path.Combine(dir, "en.json"));
            if (_en.Count == 0)
            {
                // lang\ wasn't copied with the DLL: use the English built into it, so the mod still reads right.
                _en = ReadBuiltIn();
                _log("Language: lang\\en.json not found, using the built-in English (" + _en.Count + " lines)");
            }
            _cur = code == "en" || code == "qps" ? new Dictionary<string, string>() : Read(Path.Combine(dir, code + ".json"));
            Current = code;
            _missing.Clear();
            _log("Language: " + code + " (" + _cur.Count + " lines" + (code == "en" ? "" : ", the rest in English") + ")");
        }

        /// <summary>For tests and tools: load from dictionaries directly.</summary>
        public static void Use(Dictionary<string, string> en, Dictionary<string, string> current, string code)
        {
            _en = en ?? new Dictionary<string, string>();
            _cur = current ?? new Dictionary<string, string>();
            Current = code;
            _missing.Clear();
        }

        public static Dictionary<string, string> Read(string path)
        {
            if (!File.Exists(path)) return new Dictionary<string, string>();
            var ser = new DataContractJsonSerializer(typeof(Dictionary<string, string>), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
            using (var s = new MemoryStream(Encoding.UTF8.GetBytes(File.ReadAllText(path, Encoding.UTF8))))
                return (Dictionary<string, string>)ser.ReadObject(s);
        }

        /// <summary>en.json embedded in the DLL (FrontsAndRivals.en.json); empty when not there, as in the tests.</summary>
        public static Dictionary<string, string> ReadBuiltIn()
        {
            try
            {
                using (var s = typeof(Lang).Assembly.GetManifestResourceStream("FrontsAndRivals.en.json"))
                {
                    if (s == null) return new Dictionary<string, string>();
                    var ser = new DataContractJsonSerializer(typeof(Dictionary<string, string>), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
                    return (Dictionary<string, string>)ser.ReadObject(s);
                }
            }
            catch (Exception) { return new Dictionary<string, string>(); }
        }

        /// <summary>The line for a key, gaps filled: T("raid.calledOff", "front", "Car Wash").</summary>
        public static string T(string key, params object[] pairs)
        {
            string text;
            if (!_cur.TryGetValue(key, out text) && !_en.TryGetValue(key, out text))
            {
                if (_missing.Add(key)) _log("Language: no line for '" + key + "'");
                text = key;
            }
            if (Current == "qps") text = Pseudo(text);
            return Fill(text, pairs);
        }

        /// <summary>A line with a count, in the right plural form for the language: key.one / key.few / key.many / key.other.</summary>
        public static string Plural(string key, int n, params object[] pairs)
        {
            string form = PluralForm(Current, n);
            string full = key + "." + form;
            // The language's own forms first (Turkish has only "other"), then English's.
            if (!_cur.ContainsKey(full) && _cur.ContainsKey(key + ".other")) full = key + ".other";
            else if (!Has(full)) full = key + ".other";
            var all = new List<object>(pairs ?? new object[0]) { "n", n };
            return T(full, all.ToArray());
        }

        /// <summary>A word lowercased for the middle of a sentence, the language's own way: Turkish I/İ, and German
        /// left alone (its nouns keep their capital).</summary>
        public static string Lower(string text)
        {
            if (string.IsNullOrEmpty(text) || Current == "de") return text;
            System.Globalization.CultureInfo c;
            try { c = Current == "en" || Current == "qps" ? System.Globalization.CultureInfo.InvariantCulture : new System.Globalization.CultureInfo(Current); }
            catch (System.Globalization.CultureNotFoundException) { c = System.Globalization.CultureInfo.InvariantCulture; }
            return text.ToLower(c);
        }

        /// <summary>A title for the big centre-screen banner. Its title fonts have no Ş Ğ İ ı, and GTA never runs in
        /// Turkish to swap them in, so Turkish titles use the plain letters there. Everything else is unchanged.</summary>
        public static string BannerTitle(string text)
        {
            if (Current != "tr" || string.IsNullOrEmpty(text)) return text;
            var sb = new StringBuilder(text);
            sb.Replace('Ş', 'S').Replace('ş', 's').Replace('Ğ', 'G').Replace('ğ', 'g').Replace('İ', 'I').Replace('ı', 'i');
            return sb.ToString();
        }

        public static bool Has(string key) { return _cur.ContainsKey(key) || _en.ContainsKey(key); }

        /// <summary>CLDR plural categories, the few the 14 languages need.</summary>
        public static string PluralForm(string code, int n)
        {
            n = Math.Abs(n);
            switch (code)
            {
                case "ru":
                    if (n % 10 == 1 && n % 100 != 11) return "one";
                    if (n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 12 || n % 100 > 14)) return "few";
                    return "many";
                case "pl":
                    if (n == 1) return "one";
                    if (n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 12 || n % 100 > 14)) return "few";
                    return "many";
                case "fr": case "pt-BR": return n <= 1 ? "one" : "other";
                case "ko": case "ja": case "zh-Hant": case "zh-Hans": return "other";
                default: return n == 1 ? "one" : "other";
            }
        }

        /// <summary>Fills {name} gaps from name/value pairs. A gap with no value is left visible, never blanked.</summary>
        public static string Fill(string text, object[] pairs)
        {
            if (pairs == null || pairs.Length < 2 || text.IndexOf('{') < 0) return text;
            var sb = new StringBuilder(text);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
                sb.Replace("{" + pairs[i] + "}", pairs[i + 1] == null ? "" : Convert.ToString(pairs[i + 1], System.Globalization.CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        /// <summary>The gap names in a line ("{front}" -> "front"), to check translations keep them.</summary>
        public static List<string> Gaps(string text)
        {
            var list = new List<string>();
            int i = 0;
            while ((i = text.IndexOf('{', i)) >= 0)
            {
                int j = text.IndexOf('}', i);
                if (j < 0) break;
                list.Add(text.Substring(i + 1, j - i - 1));
                i = j + 1;
            }
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        private static readonly Dictionary<char, char> Accents = new Dictionary<char, char>
        {
            { 'a', 'à' }, { 'e', 'é' }, { 'i', 'î' }, { 'o', 'ö' }, { 'u', 'ü' }, { 'c', 'ç' }, { 'n', 'ñ' }, { 's', 'š' },
            { 'A', 'À' }, { 'E', 'É' }, { 'I', 'Î' }, { 'O', 'Ö' }, { 'U', 'Ü' }, { 'C', 'Ç' }, { 'N', 'Ñ' }, { 'S', 'Š' }
        };

        /// <summary>English, accented and about 30% longer, gaps and GTA's ~codes~ untouched: "[Ràîd öñ thé {front}~~~]".</summary>
        public static string Pseudo(string text)
        {
            var sb = new StringBuilder("[");
            bool inGap = false, inCode = false;
            foreach (char ch in text)
            {
                if (ch == '{') inGap = true;
                if (ch == '~') inCode = !inCode;
                char o;
                sb.Append(!inGap && !inCode && Accents.TryGetValue(ch, out o) ? o : ch);
                if (ch == '}') inGap = false;
            }
            int pad = Math.Max(1, text.Length * 3 / 10);
            sb.Append(' ').Append(new string('·', pad)).Append(']');
            return sb.ToString();
        }
    }
}
