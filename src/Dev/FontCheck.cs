// Fronts & Rivals dev tools: "Font Check". Before any translation: shows the letters each language needs in every place
// the mod draws text (a text message, a plain notification, the help box, a subtitle, the fight line, and a menu with
// one row per alphabet), so one screenshot tells which languages GTA's fonts can show.
using System.Collections.Generic;
using GTA;
using LemonUI.Menus;

namespace FrontsAndRivals.Dev
{
    public sealed class FontCheck
    {
        public static readonly string[][] Samples =
        {
            new[] { "Turkish", "ğüşıöç ĞÜŞİÖÇ" },
            new[] { "Polish", "ąęłńóśźż ĄĘŁŃÓŚŹŻ" },
            new[] { "Russian", "ёжщыэюя ЁЖЩЫЭЮЯ" },
            new[] { "Latin", "ñáéíóú ãõç àèù äöüß" },
            new[] { "Chinese/Japanese/Korean", "漢字 汉字 かなカナ 한글" },
        };

        /// <summary>The alphabets this game has letters for.</summary>
        private static IEnumerable<string[]> Shown()
        {
            foreach (string[] s in Samples) if (s[0] != "Chinese/Japanese/Korean" || Core.Lang.NeedsGameFont(Core.Lang.CodeForGame((int)Game.Language))) yield return s;
        }

        private readonly NativeMenu _menu;
        private int _until;

        public FontCheck(DevTools dev)
        {
            _menu = new NativeMenu("Fronts & Rivals", "Font Check", "Every alphabet in a menu row and its description.");
            UI.MenuStyle.Apply(_menu, true);
            dev.Pool.Add(_menu);
            dev.Menu.AddSubMenu(_menu);
            foreach (string[] s in Shown()) _menu.Add(new NativeItem(s[0] + ": " + s[1], s[0] + " in a description: " + s[1], s[1]));
            var show = new NativeItem("Show Everywhere", "A text message, a notification, the help box, a subtitle and the fight line, all with every alphabet. Screenshot it.");
            show.Activated += (o, e) => Show();
            _menu.Add(show);
        }

        private static string All()
        {
            var parts = new List<string>();
            foreach (string[] s in Shown()) parts.Add(s[1]);
            return string.Join(" | ", parts.ToArray());
        }

        public void Show()
        {
            UI.Notifier.Post("CHAR_DEFAULT", "Font Check", "Text message", All());
            GTA.UI.Notification.Show("Notification: " + All());
            GTA.UI.Screen.ShowHelpText("Help box: " + All(), 15000, true, false);
            GTA.UI.Screen.ShowSubtitle("Subtitle: " + All(), 15000);
            _until = Game.GameTime + 15000;
        }

        /// <summary>Every frame: the fight line at the top of the screen, while the check is up.</summary>
        public void Draw()
        {
            if (Game.GameTime < _until) UI.FightHud.Draw("Fight line: " + Samples[0][1] + "  " + Samples[2][1] + "  " + Samples[4][1]);
        }
    }
}
