// Fronts & Rivals dev tools: presses real keyboard keys for the Full Test, so what's tested is the same path your own
// key press takes. Only while the game is the window in front, so nothing is ever typed anywhere else.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FrontsAndRivals.Dev
{
    public static class GameKeys
    {
        [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] private static extern uint MapVirtualKey(uint key, uint how);

        private const uint Up = 2;
        private static readonly List<Keys> Held = new List<Keys>();

        /// <summary>Holds a key down until Release. False when the game isn't in front: nothing is pressed then.</summary>
        public static bool Press(Keys key)
        {
            if (!GamePicture.InFront()) return false;
            Held.Add(key);
            keybd_event((byte)key, (byte)MapVirtualKey((uint)key, 0), 0, UIntPtr.Zero);
            return true;
        }

        public static void Release()
        {
            foreach (Keys key in Held) keybd_event((byte)key, (byte)MapVirtualKey((uint)key, 0), Up, UIntPtr.Zero);
            Held.Clear();
        }
    }
}
