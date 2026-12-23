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
        private readonly List<Panel> panels = new();
        private Stand[] path;  // where one stands, and where one is when that has gone: the place where it was brought from, and so on
        private Item? said;
        private string? heard;  // a message as a whole
        private Item? pressed;  // until what that brought about was told
        private List<Item> offered = new();  // the list in which that was pressed
        private Window? known;  // as it was last told, but for a message that covered it for a while
        private string? told, shown;  // all its words when it was last told, and at the frame before

        public Place(Window window)
        {
            Window = window;
            path = new[] { new Stand(window.Items[0], window.Items) };
        }

        public Window Window { get; private set; }

        // Whether there is nothing to tell by itself.
        public bool IsTold => pressed == null && told == Window.AllText;

        // Nothing of it was told yet, or not what the last key brought about: there is nothing yet a key can do with it.
        public bool Waits => known == null || pressed != null;

        private Item At => path.Select(stand => Window.Items.Find(stand.Item.Equals)).OfType<Item>().FirstOrDefault() ?? path.Last().Near(Window.Items) ?? Window.Items[0];

        // The same window, read again. A message that shows something else has to be heard again when it is back. An item
        // that has gone stays the place until the next key, since it may be back by then.
        public void Read(Window window)
        {
            if (window == Window) return;
            Window = window;
            if (heard != window.AllText) heard = null;
            if (window.Items.Find(path[0].Item.Equals) is Item still) StandAt(still);
        }

        // What is said by itself, once: as the window opens its title and what stands on top, and after that what
        // has changed. The game fills a window and carries out a key over some frames, so not before it shows the
        // same twice in a row. Empty when there is nothing to say. As long as it had nothing to press it was news, and what
        // was told of it then is not said again.
        public string Tell(Window? news)
        {
            bool rests = Window.AllText == shown;
            shown = Window.AllText;
            if (!rests) return string.Empty;
            told = shown;
            string text = Sentences.Join(known == null ? Opening(news) : Changes(known));
            if (known == null || !Window.IsMessage) known = Window;
            pressed = null;
            return text;
        }

        // The list was away: what stands in it has to be heard again.
        public void Leave()
        {
            said = null;
            heard = null;
        }

        // Another list came before this one: nothing more is brought here by the last key.
        public void Settle()
        {
            pressed = null;
        }

        // What has to be heard before Enter presses anything: a message whole, and of any other list the item
        // where the player stands. Nothing when that was heard already.
        public List<Item> Here()
        {
            if (IsHeard()) return new List<Item>();
            if (!Window.IsMessage) return new List<Item> { Say(At) };
            heard = Window.AllText;
            return Window.Items;
        }

        // Null at the ends, which are silent.
        public Item? Move(int by)
        {
            return To(Window.Items.IndexOf(At) + (IsSaid() ? by : 0));
        }

        public Item? To(int at)
        {
            return at < 0 || at >= Window.Items.Count ? null : Say(Window.Items[at]);
        }

        // What Enter presses, if anything. A message has one thing to press, wherever in its text the player stands.
        public Item? Press()
        {
            if (!IsHeard()) return null;
            Item at = Window.IsMessage ? Window.Items.Single(item => item.Part.IsControl) : At;
            if (!at.Part.IsControl) return null;
            pressed = at;
            offered = Window.Items;
            shown = null;
            return at;
        }

        // A message can be answered then and a first item pressed; a text of more sentences is gone through from its first.
        private IEnumerable<string> Opening(Window? news)
        {
            StandAt(Window.Items[0]);
            if (Window.IsMessage || Window.Opening.Count == 1) Here();
            return news == null ? new[] { Window.Title }.Concat(Window.Opening.Select(item => item.Text)) : Window.Since(news).Where(Window.Opening.Contains).Select(item => item.Text);
        }

        // What can be pressed anew is in the list and not said, but for the one where one stands; the other items by
        // their name and what is new of them. The one that was pressed answers first, and when one stands elsewhere
        // that comes last.
        private IEnumerable<string> Changes(Window before)
        {
            List<Item> since = Window.Since(before), came = since.FindAll(item => !before.Items.Contains(item));
            if (pressed != null) Bring(pressed.Part, came.FindAll(item => !offered.Contains(item)), since);
            if (Window.IsMessage)
            {
                if (!IsHeard()) StandAt(Window.Items[0]);
                return Here().Select(item => item.Text);
            }

            Item? at = pressed != null ? Say(At) : IsSaid() ? At : null;
            IEnumerable<string> others = since.Where(item => !item.Equals(at) && !(item.Part.IsControl && came.Contains(item))).Select(item => item.Text);
            if (at == null || pressed == null) return others;
            if (!at.Equals(pressed)) return others.Concat(new[] { at.Text });
            return new[] { at.Answer(pressed) }.Concat(others).Concat(Window.Items.Where(item => item.Part.Name == at.Part.Tells && !since.Contains(item)).Select(item => item.Text));
        }

        // What came was brought by the key, and when that goes one is back where the last key outside it was pressed. A
        // button moves the list to the panel it brings, which has more than one control or is a message; it brings one that
        // was open already when something in it is new, or when a button of the same name brought it before, as that of
        // another place on the map. Under a message what was pressed is only covered.
        private void Bring(Part button, List<Item> came, List<Item> since)
        {
            if (!Window.IsMessage) StandAt(At);
            Item? to = null;
            if (came.Count > 0) panels.Add(new Panel(came, button.Name, path));
            foreach (Panel open in panels.FindAll(open => !path.Any(stand => open.Items.Contains(stand.Item))))
            {
                open.Back = path;
                List<Item> controls = Window.Items.FindAll(item => item.Part.IsControl && open.Items.Contains(item));
                if (controls.Count <= (Window.IsMessage ? 0 : 1) || (open.By != button.Name && !open.Items.Exists(since.Contains))) continue;
                open.By = button.Name;
                to = controls[0];
            }

            if (to != null && button.Role == Role.Button) StandAt(to);
        }

        // Without words there is nothing to be heard.
        private bool IsHeard()
        {
            return Window.IsMessage ? heard == Window.AllText : IsSaid() && At.Text.Length > 0;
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
            if (!item.Equals(path[0].Item)) said = null;
            path = new[] { new Stand(item, Window.Items) }.Concat(panels.FindLast(panel => panel.Items.Contains(item))?.Back ?? new Stand[0]).ToArray();
        }

        // What one key brought: by which control it was brought last, and the path back from it.
        private sealed class Panel
        {
            public Panel(List<Item> items, string by, Stand[] back)
            {
                Items = items;
                By = by;
                Back = back;
            }

            public List<Item> Items { get; }

            public string By { get; set; }

            public Stand[] Back { get; set; }
        }

        // An item with the list it was last seen in.
        private sealed class Stand
        {
            private readonly List<Item> list;

            public Stand(Item item, List<Item> list)
            {
                Item = item;
                this.list = list;
            }

            public Item Item { get; }

            // When it has gone: the control it lay in, or else what comes after it, and at the end what was before it.
            // Null when nothing of that is left.
            public Item? Near(List<Item> now)
            {
                Item[] around = list.FindAll(item => item.Part.IsControl && item.Part != Item.Part && item.Part.All().Contains(Item.Part)).ToArray();
                int at = list.IndexOf(Item);
                return around.Reverse().Concat(list.Skip(at)).Concat(list.Take(at).Reverse()).Select(item => now.Find(item.Equals)).OfType<Item>().FirstOrDefault();
            }
        }
    }
}
