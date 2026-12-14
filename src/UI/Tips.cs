// Fronts & Rivals: first-time tips, in GTA's own help box (top left), each shown once per save.
// Office > Settings > "Show tips again" brings them back.
using System;
using System.Collections.Generic;
using FrontsAndRivals.Data;
using FrontsAndRivals.Core;

namespace FrontsAndRivals.UI
{
    public enum Tip { Office = 1, Posting = 2, Attack = 4, BuyAtDoor = 8, Bodyguard = 16, Warned = 32, StreetEvent = 64 }

    public static class Tips
    {
        private const int ShowMs = 9000;

        /// <summary>Set by Main: the keyboard key that opens the Office (null if there isn't one).</summary>
        public static Func<string> OfficeKey;

        /// <summary>How to open the Office, for the device you're using: the game's own RB and D-pad icons on a controller,
        /// your key on keyboard. plain = words only, for text that's kept in Messages.</summary>
        public static string OfficeKeys(bool plain)
        {
            string key = OfficeKey != null ? OfficeKey() : null;
            if (plain) return key != null ? Lang.T("ui.tips.officeKeysPlusKey", "key", key) : Lang.T("ui.tips.officeKeys");
            bool pad = false;
            try { pad = GTA.Game.LastInputMethod == GTA.InputMethod.GamePad; } catch { }
            if (pad || key == null) return "~INPUT_FRONTEND_RB~ + ~INPUT_FRONTEND_LEFT~";
            return key;
        }

        /// <summary>The save the "seen" flags live in. Set by Main.</summary>
        public static Func<EmpireState> State;

        private static readonly Queue<string> _queue = new Queue<string>();
        private static int _busyUntil;

        public static string Text(Tip t)
        {
            switch (t)
            {
                case Tip.Office: return Lang.T("ui.tips.office");
                case Tip.Posting: return Lang.T("ui.tips.posting");
                case Tip.Attack: return Lang.T("ui.tips.attack");
                case Tip.BuyAtDoor: return Lang.T("ui.tips.buyAtDoor");
                case Tip.Warned: return Lang.T("ui.tips.warned");
                case Tip.Bodyguard: return Lang.T("ui.tips.bodyguard");
                case Tip.StreetEvent: return Lang.T("ui.tips.streetEvent");
                default: return "";
            }
        }

        /// <summary>Queues a tip the first time it comes up in this save.</summary>
        public static void Show(Tip t)
        {
            EmpireState s = State != null ? State() : null;
            if (s == null || (s.TipsSeen & (int)t) != 0) return;
            s.TipsSeen |= (int)t;
            _queue.Enqueue(Text(t));
        }

        /// <summary>Every tick: one tip at a time, never over a prompt that's already showing.</summary>
        public static void Update()
        {
            if (_queue.Count == 0 || GTA.Game.GameTime < _busyUntil || GTA.UI.Screen.IsHelpTextDisplayed) return;
            FrontsAndRivals.UI.OnScreen.Help(_queue.Dequeue(), ShowMs);
            _busyUntil = GTA.Game.GameTime + ShowMs + 500;
        }

        public static void Reset()
        {
            EmpireState s = State != null ? State() : null;
            if (s != null) s.TipsSeen = 0;
        }

        public static void Clear() { _queue.Clear(); }
    }
}
