// Fronts & Rivals dev tools: saves a picture of the game's own window, so a test run can be looked at afterwards.
// Only while the game is the window in front, so nothing else on the desktop is ever in it.
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using FrontsAndRivals.Core;

namespace FrontsAndRivals.Dev
{
    public static class GamePicture
    {
        [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct Pt { public int X, Y; }
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref Pt point);

        private static int _ours;

        /// <summary>The game is the window in front.</summary>
        public static bool InFront()
        {
            uint process;
            GetWindowThreadProcessId(GetForegroundWindow(), out process);
            if (_ours == 0) using (Process me = Process.GetCurrentProcess()) _ours = me.Id;
            return process == (uint)_ours;
        }

        /// <summary>Takes the picture now and writes the file in the background. "ok", "black" (full screen hides the
        /// picture from Windows), or "not in front".</summary>
        public static string Take(string path)
        {
            IntPtr window = GetForegroundWindow();
            uint process;
            GetWindowThreadProcessId(window, out process);
            if (_ours == 0) using (Process me = Process.GetCurrentProcess()) _ours = me.Id;
            Rect r;
            if (process != (uint)_ours || !GetClientRect(window, out r) || r.Right < 100 || r.Bottom < 100) return "not in front";
            var at = new Pt();
            ClientToScreen(window, ref at);

            var shot = new Bitmap(r.Right, r.Bottom, PixelFormat.Format24bppRgb);
            bool lit = false;
            try
            {
                using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(at.X, at.Y, 0, 0, shot.Size);
                for (int i = 1; i < 20 && !lit; i++)
                    for (int k = 1; k < 20 && !lit; k++)
                    {
                        Color c = shot.GetPixel(shot.Width * i / 20, shot.Height * k / 20);
                        lit = c.R + c.G + c.B > 12;
                    }
            }
            catch { shot.Dispose(); throw; }
            if (!lit) { shot.Dispose(); return "black"; }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { using (shot) { Directory.CreateDirectory(Path.GetDirectoryName(path)); shot.Save(path, ImageFormat.Jpeg); } }
                catch (Exception ex) { Log.Error("Test picture", ex); }
            });
            return "ok";
        }
    }
}
