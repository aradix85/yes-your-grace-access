// What is said by itself of the windows in which there is nothing to press: each text once, when it is new there
// or has got other words. Two equal ones are both said, since each lies in an object of its own.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class News
    {
        private readonly Dictionary<int, Window> told = new();  // each window as it last stood still
        private Window[] before = new Window[0];  // the readings of the frame before

        // Empty when there is none. A window is not looked at before it stands still for a frame, since the game may
        // still be filling it.
        public string Look(List<Window> open)
        {
            foreach (int closed in told.Keys.Except(open.Select(window => window.Opened)).ToArray()) told.Remove(closed);
            Window[] still = open.Where(window => IsWatched(window) && before.Contains(window)).ToArray();
            before = open.ToArray();
            return Sentences.Join(still.SelectMany(New).ToArray());
        }

        // How a window last stood as news, if it did: one can get its button later, as the credits do once they have rolled
        // by. What was new then is told before that button is.
        public Window? Told(Window window)
        {
            return told.TryGetValue(window.Opened, out Window last) ? last : null;
        }

        private static bool IsWatched(Window window)
        {
            return !window.IsBeside && !window.PassesClick && !window.HasControl;
        }

        private IEnumerable<string> New(Window window)
        {
            Window? last = Told(window);
            told[window.Opened] = window;
            return window == last ? new string[0] : window.Since(last).Select(item => item.Text);
        }
    }
}
