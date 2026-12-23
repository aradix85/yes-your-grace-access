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

        // A window that got its one button after its texts were said, as the credits do once they have rolled by: the
        // button is news too, and nothing is left to say when the window comes in front.
        public bool Covers(Window window)
        {
            return window.IsMessage && told.ContainsKey(window.Opened);
        }

        private bool IsWatched(Window window)
        {
            return !window.IsBeside && !window.PassesClick && (!window.HasControl || Covers(window));
        }

        private IEnumerable<string> New(Window window)
        {
            told.TryGetValue(window.Opened, out Window? last);
            if (window == last) return new string[0];
            told[window.Opened] = window;
            Dictionary<Item, string> known = (last?.Items ?? new List<Item>()).ToDictionary(item => item, item => item.Text);
            var other = new HashSet<object>(window.Items.Where(item => !known.TryGetValue(item, out string text) || text != item.Text).Select(item => item.Part.Thing));
            return window.Items.Where(item => other.Contains(item.Part.Thing)).Select(item => item.Text);
        }
    }
}
