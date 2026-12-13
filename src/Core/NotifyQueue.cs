// Fronts & Rivals: keeps the feed from getting spammy. Every message the world sends you (not replies to your
// own menu actions) goes through this queue:
//   - a minimum gap between messages (INI MinSecondsBetween, default 20 s); important ones jump the line
//   - the notification level drops whole classes (All / Important / Minimal) and switches drop kinds
//   - low-priority gossip that waited too long is dropped instead of arriving stale
// Pure: no game calls, unit-tested.
using System;
using System.Collections.Generic;

namespace FrontsAndRivals.Core
{
    public enum NoteKind
    {
        AttackWarning,  // a crew is coming for your front
        AttackResult,   // held, lost, damaged
        FrontChange,    // you bought or took a front
        GuardDeath,
        Taunt,          // Showboat leaders
        Nemesis,        // a leader is back, promoted, died, crew collapsed or rebuilt
        StreetWord,     // turf moves between crews, counter-strike openings
        Midnight,       // the nightly take
        Staff,          // a guard quit over wages
        Broker          // the Broker's messages
    }

    public enum NoteLevel { All, Important, Minimal }

    public sealed class NoteSettings
    {
        public NoteLevel Level = NoteLevel.All;
        public int MinSecondsBetween = 20;
        public bool Taunts = true;
        public bool StreetWord = true;
        public bool MidnightReport = true;
    }

    public sealed class Note
    {
        public NoteKind Kind;
        public string Picture, Sender, Subject, Message;
        public long QueuedAt;
    }

    public sealed class NotifyQueue
    {
        public const int MaxQueued = 12;
        public const long StaleLowMs = 5 * 60000;
        public const int WarningGapSeconds = 3;

        private readonly List<Note> _queue = new List<Note>();
        private long _lastSent = long.MinValue / 2;

        public int Count { get { return _queue.Count; } }

        /// <summary>0 = must arrive (attack warnings and results, fronts changing hands, the Broker),
        /// 1 = story (deaths, nemesis, taunts, midnight, quitting), 2 = gossip (street word).</summary>
        public static int Priority(NoteKind k)
        {
            switch (k)
            {
                case NoteKind.AttackWarning:
                case NoteKind.AttackResult:
                case NoteKind.FrontChange:
                case NoteKind.Broker: return 0;
                case NoteKind.StreetWord: return 2;
                default: return 1;
            }
        }

        /// <summary>The most pop-ups of a kind in one game day: street gossip and crew taunts are flavour, so after two a
        /// day the rest only go to the Office's Messages page. Everything that matters has no cap.</summary>
        public static int DailyCap(NoteKind k)
        {
            return k == NoteKind.StreetWord || k == NoteKind.Taunt ? 2 : int.MaxValue;
        }

        /// <summary>Does this kind get through at all with these settings?</summary>
        public static bool Allowed(NoteKind k, NoteSettings s)
        {
            if (k == NoteKind.Taunt && !s.Taunts) return false;
            if (k == NoteKind.StreetWord && !s.StreetWord) return false;
            if (k == NoteKind.Midnight && !s.MidnightReport) return false;
            int p = Priority(k);
            if (s.Level == NoteLevel.Minimal) return p == 0;
            if (s.Level == NoteLevel.Important) return p <= 1 && k != NoteKind.Taunt;
            return true;
        }

        /// <summary>Queues a message. Returns false if the settings filtered it out.</summary>
        public bool Enqueue(Note n, NoteSettings s, long nowMs)
        {
            if (n == null || string.IsNullOrEmpty(n.Message) || !Allowed(n.Kind, s)) return false;
            n.QueuedAt = nowMs;
            _queue.Add(n);
            // Too many waiting: drop the least important, oldest first.
            while (_queue.Count > MaxQueued)
            {
                int worst = 0;
                for (int i = 1; i < _queue.Count; i++)
                    if (Priority(_queue[i].Kind) > Priority(_queue[worst].Kind)) worst = i;
                _queue.RemoveAt(worst);
            }
            return true;
        }

        /// <summary>The next message to show now, or null while the gap hasn't passed or nothing is waiting.</summary>
        public Note Next(NoteSettings s, long nowMs)
        {
            // Stale gossip goes.
            for (int i = _queue.Count - 1; i >= 0; i--)
                if (Priority(_queue[i].Kind) == 2 && nowMs - _queue[i].QueuedAt > StaleLowMs) _queue.RemoveAt(i);
            if (_queue.Count == 0) return null;
            // An attack's clock is already running: its warning only waits a moment, whatever came just before it.
            int gap = _queue.Exists(n0 => n0.Kind == NoteKind.AttackWarning) ? Math.Min(WarningGapSeconds, s.MinSecondsBetween) : s.MinSecondsBetween;
            if (nowMs - _lastSent < Math.Max(0, gap) * 1000L) return null;

            int best = 0;
            for (int i = 1; i < _queue.Count; i++)
            {
                int pi = Priority(_queue[i].Kind), pb = Priority(_queue[best].Kind);
                if (pi < pb || (pi == pb && _queue[i].QueuedAt < _queue[best].QueuedAt)) best = i;
            }
            Note n = _queue[best];
            _queue.RemoveAt(best);
            _lastSent = nowMs;
            return n;
        }

        /// <summary>Something was shown outside the queue (a mugshot message): the gap starts now.</summary>
        public void MarkSent(long nowMs) { _lastSent = nowMs; }

        public void Clear() { _queue.Clear(); }

        /// <summary>An attack is over: its warning and the leader's threats still waiting would come too late.</summary>
        public void AttackOver() { _queue.RemoveAll(n => n.Kind == NoteKind.AttackWarning || n.Kind == NoteKind.Taunt); }

        /// <summary>How long a pop-up may get, as it looks on screen: about one of the game's 99-character text slots for a
        /// normal message. The box itself shows six lines of about 27 letters and cuts the rest off with "...", so the midnight
        /// report stays under that with its last line counted in.</summary>
        public const int NormalWidth = 99, ReportWidth = 145;

        /// <summary>How wide a text looks: no colour codes, a controller icon as two letters, Asian letters double.</summary>
        public static int Width(string text)
        {
            text = System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(text ?? "", "~[A-Z_]{2,}~", "##"), "~[a-z]~", "");
            int n = 0;
            foreach (char ch in text) n += ch >= 0x2E80 ? 2 : 1;
            return n;
        }

        /// <summary>A report that stays short: the first sentences always, then as many as fit. If any had to go, it ends with
        /// the line that says where the rest is.</summary>
        public static string Fit(System.Collections.Generic.IList<string> sentences, int always, int width, string more)
        {
            var kept = new System.Collections.Generic.List<string>();
            int used = 0, all = 0;
            foreach (string s in sentences) all += Width(s) + 1;
            if (all > width) width -= Width(more) + 1; // room for the last line
            bool cut = false;
            for (int i = 0; i < sentences.Count; i++)
            {
                int w = Width(sentences[i]) + 1;
                if (i < always || used + w <= width) { kept.Add(sentences[i]); used += w; } else cut = true;
            }
            if (cut) kept.Add(more);
            return string.Join(" ", kept.ToArray());
        }

        /// <summary>Two names, then "+3" for the rest.</summary>
        public static string Names(System.Collections.Generic.IList<string> names, string separator)
        {
            if (names.Count <= 3) return string.Join(separator, System.Linq.Enumerable.ToArray(names));
            return string.Join(separator, new[] { names[0], names[1] }) + " +" + (names.Count - 2);
        }

        /// <summary>The most the game takes in one piece, in UTF-8 bytes (a Russian letter is 2, a Chinese or Japanese one 3),
        /// and the most pieces in one text.</summary>
        public const int PieceBytes = 99, MostPieces = 10;

        /// <summary>Splits text into pieces of at most max bytes, breaking at spaces when it can and never inside a letter or
        /// a ~x~ code.</summary>
        public static System.Collections.Generic.List<string> Pieces(string text, int max, int most)
        {
            var list = new System.Collections.Generic.List<string>();
            int at = 0;
            while (at < text.Length && list.Count < most)
            {
                int end = at, bytes = 0, safe = at, space = at; // safe: the last place to cut; space: the last one after a space
                while (end < text.Length)
                {
                    int step = text[end] == '~' ? CodeLength(text, end) : char.IsSurrogatePair(text, end) ? 2 : 1;
                    int size = System.Text.Encoding.UTF8.GetByteCount(text.Substring(end, step));
                    if (bytes + size > max) break;
                    bytes += size; end += step; safe = end;
                    if (text[end - 1] == ' ') space = end;
                }
                int cut = end >= text.Length ? text.Length : space > at + (safe - at) / 2 ? space : safe;
                if (cut <= at) cut = at + 1;
                list.Add(text.Substring(at, cut - at));
                at = cut;
            }
            return list;
        }

        /// <summary>The length of the ~code~ starting here, or 1 for a lone tilde.</summary>
        private static int CodeLength(string text, int at)
        {
            int close = text.IndexOf('~', at + 1);
            return close < 0 || close - at > 40 || text.IndexOf(' ', at, close - at) >= 0 ? 1 : close - at + 1;
        }

        /// <summary>A text too long for one message, as several: cut between words, the colour carried over.</summary>
        public static System.Collections.Generic.List<string> Parts(string text, int max, int most)
        {
            var parts = new System.Collections.Generic.List<string>();
            var pieces = Pieces(text, max, int.MaxValue);
            if (pieces.Count <= most) { parts.Add(text); return parts; }
            int each = most - 2; // room for the carried colour and for the pieces falling differently
            string carry = "";
            for (int i = 0; i < pieces.Count; i += each)
            {
                string part = carry + string.Concat(pieces.GetRange(i, Math.Min(each, pieces.Count - i)));
                carry = "";
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(part, "~[a-z]~")) if (m.Value != "~n~" && m.Value != "~h~") carry = m.Value == "~s~" ? "" : m.Value;
                if (System.Text.RegularExpressions.Regex.Matches(part, "~h~").Count % 2 == 1) { part += "~h~"; carry += "~h~"; } // bold goes on too
                parts.Add(part);
            }
            return parts;
        }

    }
}
