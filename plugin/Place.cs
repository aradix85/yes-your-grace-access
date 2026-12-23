// Where the player stands in one list, for as long as its window is open. The list is read anew all the
// time, so it is an item that is kept and not a number. What stands there has to be heard before a key
// does anything with it: when another item or other words have come there, or the list was away for a
// while, the next key says what is there now and presses nothing.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Place
    {
        private readonly Dictionary<Item, Stand> brought = new();
        private Stand stand;
        private string? said, told;  // of the item, and of a message as a whole
        private bool awaits;

        public Place(Window window)
        {
            Window = window;
            stand = new Stand(window.Items[0], window.Items, null);
        }

        public Window Window { get; private set; }

        private string Whole => string.Join("\n", Window.Items.Select(item => item.Text).ToArray());

        // The same window, read again. What the last key brought to choose from is more than one control, or a
        // message that covers all the rest: the list goes there, and when that is gone back to where the button
        // was pressed. What returns from under such a message was not brought. It can take some frames to come.
        public void Read(Window window)
        {
            List<Item> now = window.Items;
            Item[] came = now.Except(Window.Items).ToArray();
            Window = window;
            Item? at = stand.In(now);
            if (awaits && came.Count(item => item.Part.IsControl) > (window.IsMessage ? 0 : 1) && !came.Any(item => item.Equals(at)))
            {
                foreach (Item item in came) brought[item] = stand;
                awaits = false;
                at = window.IsMessage ? null : came.First(item => item.Part.IsControl);
            }

            if (told != null && told != Whole)
            {
                told = null;
                if (window.IsMessage) at = null;
            }

            StandAt(at == null ? 0 : now.IndexOf(at));
        }

        // The list was away: what stands in it has to be heard again.
        public void Leave()
        {
            said = told = null;
        }

        // Another list came before this one: nothing more is brought here by the last key.
        public void Settle()
        {
            awaits = false;
        }

        // What has to be heard before Enter presses anything: a message whole, and of any other list the item
        // where the player stands. Nothing when that was heard already.
        public List<Item> Here()
        {
            if (IsHeard()) return new List<Item>();
            if (!Window.IsMessage) return new List<Item> { Say() };
            told = Whole;
            return Window.Items;
        }

        // Null at the ends, which are silent.
        public Item? Move(int by)
        {
            return said == stand.Item.Text ? To(Window.Items.IndexOf(stand.Item) + by) : To(Window.Items.IndexOf(stand.Item));
        }

        public Item? To(int at)
        {
            if (at < 0 || at >= Window.Items.Count) return null;
            awaits = false;
            StandAt(at);
            return Say();
        }

        // What Enter presses, if anything. A message has one thing to press, wherever in its text the player stands.
        public Item? Press()
        {
            if (!IsHeard()) return null;
            Item at = Window.IsMessage ? Window.Items.Single(item => item.Part.IsControl) : stand.Item;
            awaits = at.Part.Role == Role.Button;
            return at.Part.IsControl ? at : null;
        }

        private bool IsHeard()
        {
            return Window.IsMessage ? told == Whole : said == stand.Item.Text;
        }

        private Item Say()
        {
            said = stand.Item.Text;
            return stand.Item;
        }

        private void StandAt(int at)
        {
            Item item = Window.Items[at];
            if (!item.Equals(stand.Item)) said = null;
            brought.TryGetValue(item, out Stand? from);
            stand = new Stand(item, Window.Items, from);
        }

        // An item with the list it was last seen in, and where the player stood when a button brought it.
        private sealed class Stand
        {
            private readonly List<Item> list;
            private readonly Stand? from;

            public Stand(Item item, List<Item> list, Stand? from)
            {
                Item = item;
                this.list = list;
                this.from = from;
            }

            public Item Item { get; }

            // Where that is in the list as it is now: the item itself, or else where it was brought from, or
            // else the nearest of what stood above it. Null when nothing of that is left.
            public Item? In(List<Item> now)
            {
                if (now.Contains(Item)) return Item;
                return from == null ? list.TakeWhile(item => !item.Equals(Item)).LastOrDefault(now.Contains) : from.In(now);
            }
        }
    }
}
