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
        private Item? said;
        private string? told;  // a message as a whole
        private bool awaits;
        private string? shown;  // the title and all the words at the frame before, as long as it is new

        public Place(Window window)
        {
            Window = window;
            stand = new Stand(window.Items[0], window.Items, null);
        }

        public Window Window { get; private set; }

        // Nothing of it was said yet, so there is nothing a key can do with it.
        public bool IsNew { get; private set; } = true;

        private string Whole => string.Join("\n", Window.Items.Select(item => item.Text).ToArray());

        private Item At => stand.In(Window.Items) ?? Window.Items[0];

        // The same window, read again. What the last key brought to choose from is more than one control, or a
        // message that covers all the rest: the list goes there, and when that is gone back to where the button
        // was pressed. What returns from under such a message was not brought. It can take some frames to come.
        // An item that has gone stays the place until the next key, since it may be back by then.
        public void Read(Window window)
        {
            if (window == Window) return;
            Item[] came = window.Items.Except(Window.Items).ToArray();
            Item? there = stand.In(window.Items), to = window.Items.Find(stand.Item.Equals);
            Window = window;
            if (awaits && came.Count(item => item.Part.IsControl) > (window.IsMessage ? 0 : 1) && !came.Any(item => item.Equals(there)))
            {
                foreach (Item item in came) brought[item] = stand;
                awaits = false;
                to = window.IsMessage ? window.Items[0] : came.First(item => item.Part.IsControl);
            }

            if (told != null && told != Whole)
            {
                told = null;
                if (window.IsMessage) to = window.Items[0];
            }

            if (to != null) StandAt(to);
        }

        // What is said by itself as the window opens, once. The game goes on filling a window in the frame after it
        // opens, so not before it shows the same twice in a row, and what is on top by then is where one stands. A
        // message can be answered then and a first item pressed; a text of more sentences is gone through from its first.
        public string? Opening()
        {
            string now = Window.Title + Whole;
            IsNew = now != shown;
            shown = now;
            if (IsNew) return null;
            StandAt(Window.Items[0]);
            if (Window.IsMessage || Window.Opening.Count == 1) Here();
            return Sentences.Join(new[] { Window.Title }.Concat(Window.Opening.Select(item => item.Text)));
        }

        // The list was away: what stands in it has to be heard again.
        public void Leave()
        {
            said = null;
            told = null;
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
            if (!Window.IsMessage) return new List<Item> { Say(At) };
            told = Whole;
            return Window.Items;
        }

        // Null at the ends, which are silent.
        public Item? Move(int by)
        {
            return To(Window.Items.IndexOf(At) + (IsSaid() ? by : 0));
        }

        public Item? To(int at)
        {
            if (at < 0 || at >= Window.Items.Count) return null;
            awaits = false;
            return Say(Window.Items[at]);
        }

        // What Enter presses, if anything. A message has one thing to press, wherever in its text the player stands.
        public Item? Press()
        {
            if (!IsHeard()) return null;
            Item at = Window.IsMessage ? Window.Items.Single(item => item.Part.IsControl) : At;
            awaits = at.Part.Role == Role.Button;
            return at.Part.IsControl ? at : null;
        }

        private bool IsHeard()
        {
            return Window.IsMessage ? told == Whole : IsSaid();
        }

        private bool IsSaid()
        {
            return At.Equals(said) && At.Text == said?.Text;
        }

        private Item Say(Item item)
        {
            StandAt(item);
            said = item;
            return item;
        }

        private void StandAt(Item item)
        {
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

            // What stands there in the list as it is now: the item itself; or else, when a button brought it, what
            // stands where that was pressed; or else the control it lay in; or else what comes after it, and at the
            // end what was before it. Null when nothing of that is left.
            public Item? In(List<Item> now)
            {
                if (now.Find(Item.Equals) is Item still) return still;
                if (from != null) return from.In(now);
                if (list.FindLast(item => item.Part.IsControl && item.Part != Item.Part && item.Part.All().Contains(Item.Part)) is Item around) return new Stand(around, list, null).In(now);
                int at = list.IndexOf(Item);
                return list.Skip(at).Concat(list.Take(at).Reverse()).Select(item => now.Find(item.Equals)).OfType<Item>().FirstOrDefault();
            }
        }
    }
}
