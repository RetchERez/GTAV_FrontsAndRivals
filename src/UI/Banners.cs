// Fronts & Rivals: the big centre-screen shard (the game's MP_BIG_MESSAGE_FREEMODE, via LemonUI's BigMessage).
// Design doc: used for three moments only - front taken, front lost, nemesis killed - plus "front defended" when you were there.
using GTA;
using GTA.Native;
using LemonUI;
using LemonUI.Scaleform;

namespace FrontsAndRivals.UI
{
    public sealed class Banners
    {
        private const int ShowMs = 6000;

        private readonly ObjectPool _pool = new ObjectPool();
        private readonly BigMessage _message = new BigMessage("", "", MessageType.Customizable);
        private int _hideAt;

        public Banners()
        {
            _pool.Add(_message);
        }

        public void Show(string title, string message) { Show(title, message, false); }

        /// <param name="message">Crews, people and fronts in their gang's colour, like in the messages (Paint).</param>
        /// <param name="passed">true: Story Mode's own "mission passed" shard (gold title, message under it), for the
        /// moments that feel like finishing a job yourself, like taking a front.</param>
        public void Show(string title, string message, bool passed)
        {
            // Sent here instead of through LemonUI's Title and Message, which cut the text at 99 bytes (short in Russian,
            // Korean or Japanese, and the names' colours count too). Same text commands as LemonUI uses.
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, _message.Handle, passed ? "SHOW_MISSION_PASSED_MESSAGE" : "SHOW_SHARD_CENTERED_MP_MESSAGE");
            Text(FrontsAndRivals.Core.Lang.BannerTitle(title));
            Text(message);
            if (!passed)
            {
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0); // text and background colour: the game's own
                Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
            }
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
            _message.Visible = true;
            _hideAt = Game.GameTime + ShowMs;
        }

        private static void Text(string text)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "CELL_EMAIL_BCON");
            OnScreen.Add(text);
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);
        }

        /// <summary>Every tick, also while paused.</summary>
        public void Process()
        {
            if (_message.Visible && Game.GameTime > _hideAt) _message.Visible = false;
            _pool.Process();
        }

        public void Hide() { _message.Visible = false; }
    }
}
