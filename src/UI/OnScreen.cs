// Fronts & Rivals: the game's own ticker, help box and subtitle, with long texts cut into pieces that never break a
// word, a letter or a ~colour~ code.
using GTA.Native;
using FrontsAndRivals.Core;

namespace FrontsAndRivals.UI
{
    public static class OnScreen
    {
        public static void Add(string text)
        {
            foreach (string piece in NotifyQueue.Pieces(text ?? "", NotifyQueue.PieceBytes, NotifyQueue.MostPieces))
                Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, piece);
        }

        /// <summary>A plain line in the feed above the map.</summary>
        public static void Feed(string text)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_THEFEED_POST, "CELL_EMAIL_BCON");
            Add(text);
            Function.Call<int>(Hash.END_TEXT_COMMAND_THEFEED_POST_TICKER, false, true);
        }

        /// <summary>The help box, top left, with its usual beep.</summary>
        public static void Help(string text, int ms)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "CELL_EMAIL_BCON");
            Add(text);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, true, ms);
        }

        public static void Subtitle(string text, int ms)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_PRINT, "CELL_EMAIL_BCON");
            Add(text);
            Function.Call(Hash.END_TEXT_COMMAND_PRINT, ms, true);
        }
    }
}
