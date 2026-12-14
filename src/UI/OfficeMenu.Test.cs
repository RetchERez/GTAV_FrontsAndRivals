// Fronts & Rivals: Office menu — what the Full Test (dev tools) uses to go through the Office like you would: open a
// page, highlight a row and choose it, with the same code that runs when you press Select.
using System;
using System.Reflection;
using LemonUI.Menus;
using FrontsAndRivals.Data;

namespace FrontsAndRivals.UI
{
    public sealed partial class OfficeMenu
    {
        private static readonly MethodInfo PressRow = typeof(NativeItem).GetMethod("OnActivated", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        /// <summary>The title of the Office's first page, as shown now.</summary>
        public string TestTitle { get { return _sections.BannerText != null ? _sections.BannerText.Text : ""; } }

        /// <summary>Opens the Office on a page of the first menu: "Fronts", "Hire", "Settings".</summary>
        public void TestPage(string section)
        {
            Close();
            OpenOffice();
            _section = (Section)Enum.Parse(typeof(Section), section);
            _sections.SelectedIndex = Math.Max(0, _sectionKeys.IndexOf(_section));
            BuildList(true);
            Focus(1);
        }

        /// <summary>Opens the page of a front or a recruit in the list on screen. False when it isn't listed.</summary>
        public bool TestOpen(Func<object, bool> which)
        {
            for (int i = 0; i < _listKeys.Count; i++)
                if (_listKeys[i] != null && which(_listKeys[i])) { _list.SelectedIndex = i; return Choose(_list); }
            return false;
        }

        /// <summary>Chooses the row with this title on the page on screen. False when it isn't there or is greyed out.</summary>
        public bool TestChoose(string title)
        {
            NativeMenu m = _panels[_focus];
            for (int i = 0; i < m.Items.Count; i++)
                if (m.Items[i].Title == title) { if (!m.Items[i].Enabled) return false; m.SelectedIndex = i; return Choose(m); }
            return false;
        }

        /// <summary>Changes a setting that has a list of choices, like pressing right until it says this.</summary>
        public bool TestSet(string title, string choice)
        {
            for (int k = 0; k < _list.Items.Count; k++)
            {
                var row = _list.Items[k] as NativeListItem<string>;
                if (row == null || row.Title != title) continue;
                int i = row.Items.IndexOf(choice);
                if (i < 0) return false;
                _list.SelectedIndex = k;
                row.SelectedIndex = i;
                return true;
            }
            return false;
        }

        /// <summary>How many fronts in the list on screen don't have a bold name.</summary>
        public int TestNotBold()
        {
            int n = 0;
            for (int i = 0; i < _list.Items.Count; i++)
                if (_listKeys[i] is FrontDef && !_list.Items[i].Title.StartsWith("~h~")) n++;
            return n;
        }

        /// <summary>Is the highlighted row's text free of colours?</summary>
        public bool TestHighlightPlain()
        {
            NativeMenu m = _panels[_focus];
            NativeItem row = m.Items[m.SelectedIndex];
            return Paint.Uncoloured(row.Title) == row.Title && Paint.Uncoloured(row.AltTitle) == row.AltTitle;
        }

        /// <summary>The rows on the page on screen, as written (colour codes included), and which one is highlighted.</summary>
        public NativeMenu TestShown { get { return _panels[_focus]; } }

        private static bool Choose(NativeMenu m)
        {
            if (PressRow == null) throw new MissingMethodException("LemonUI has no OnActivated");
            PressRow.Invoke(m.Items[m.SelectedIndex], new object[] { m });
            return true;
        }
    }
}
