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
        private Item? onward;  // the way on which he was last sent, until he stands still and that was told
        private Window? known;  // as it was last told, but for what covered it for a while or changed while he walks
        private string? told, shown;  // all its words when it was last told, and at the frame before
        private bool isBack;  // the room, or what lies beside it, was away, and nothing was told of it since
        private bool isTranslated;  // it got another language since it was last told, so other words of it are no change
        private bool isBehind;  // he walks, and what changes in the picture meanwhile is told when he stands still
        private List<Item> met = new();  // who is in the room as far as the player was told, in the picture or beside it

        public Place(Window window)
        {
            Window = window;
            path = new[] { new Stand(window.Items[0], window.Items) };
        }

        public Window Window { get; private set; }

        // Whether there is nothing to tell by itself. Who leaves the room from beside the picture changes no word of the list.
        public bool IsTold => pressed == null && !isBack && !isTranslated && told == Window.AllText && (Window.IsWalkedIn || !(isBehind || Window.Gone(met).Any()));

        // What the last key brought about was not told yet.
        public bool IsAnswering => pressed != null;

        // Nothing of it was told yet, or not since it is back, or not what the last key brought about, or not what was typed:
        // there is nothing yet a key can do with it.
        public bool Waits => known == null || pressed != null || isBack || known.IsTypedIn;

        // Of what has its place in the room as it was last told nothing is here, in the picture or beside it, as behind a door on
        // the castle wall: he is in another part of it, also when some people came along.
        private bool IsElsewhere => known != null && Window.IsRoom && known.Fixed.Any() && Window.Fixed.Any() && !Window.Fixed.Intersect(known.Fixed).Any();

        // As long as he walks the picture can move, and what changes in it is told when he stands still.
        private bool Holds => Window.IsWalkedIn && !IsElsewhere;

        private Item At => path.Select(stand => Window.Items.Find(stand.Item.Equals)).OfType<Item>().FirstOrDefault() ?? path.Last().Near(Window.Items) ?? Window.Items[0];

        // The same window, read again. A message that shows something else has to be heard again when it is back. An item
        // that has gone stays the place until the next key, since it may be back by then. As long as the player can do nothing
        // with the list it also stays between those it stood between: who is sent out passes the others on the way.
        public void Read(Window window)
        {
            Window = window;
            if (heard != window.AllText) heard = null;
            if (window.TakesClick && !path[0].IsIn(window.Items) && window.Items.Find(path[0].Item.Equals) is Item still) StandAt(still);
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
            string text = Sentences.Join(known == null ? Opening(news) : Changes(isTranslated ? Window : known));
            SetKnown();
            return text;
        }

        // The player comes here by a key, one that goes straight to something or else to where one stood, and that is the answer.
        // What changed in the room meanwhile is told after it; beside the room that are numbers and what is carried, of which the
        // change is news of its own.
        public Item Arrive(Item? at = null)
        {
            if (Window.IsBeside) SetKnown();
            isBack = false;
            return Say(at ?? At);
        }

        // Whether one stands there and heard that.
        public bool IsAt(Item item)
        {
            return IsSaid() && At.Equals(item);
        }

        // The list was away: what stands in it has to be heard again. The room and what lies beside it say by themselves where
        // one stands when they are back, or it would be silent after the last line of a talk, and nobody would know that the
        // king is free.
        public void Leave()
        {
            said = null;
            heard = null;
            shown = null;
            isBack = Window.Stays;
        }

        // The game is played in another language from here on.
        public void Translate()
        {
            isTranslated = true;
        }

        // Another list came before this one: nothing more is brought here by the last key.
        public void Settle()
        {
            pressed = null;
        }

        // What has to be heard before a key does anything with it: a message whole, and of any other list the item
        // where the player stands. Nothing when that was heard already.
        public List<Item> Here()
        {
            if (IsHeard()) return new List<Item>();
            if (!Window.IsMessage) return new List<Item> { Say(At) };
            heard = Window.AllText;
            return Window.Items;
        }

        // The item one comes to by a key, if any.
        public Item? Go(Key key)
        {
            return key switch
            {
                Key.Up => Move(-1),
                Key.Down => Move(1),
                Key.First => To(0),
                Key.Last => To(Window.Items.Count - 1),
                _ => null,
            };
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

        // What a key does something with, if anything; it may be for one kind of control only. A message has one thing to
        // press, wherever in its text the player stands.
        public Item? Press(Role? only = null)
        {
            if (!IsHeard()) return null;
            Item at = Window.IsMessage ? Window.Items.Single(item => item.Part.IsControl) : At;
            if (!at.Part.IsControl || (only != null && at.Part.Role != only)) return null;
            pressed = at;
            if (at.Part.Role == Role.Way) onward = at;
            offered = Window.Items;
            shown = null;
            return at;
        }

        private void SetKnown()
        {
            told = Window.AllText;
            isBehind = Holds;
            if (!isBehind)
            {
                onward = null;
                met = Window.With(met);
            }

            if (known == null || !(Window.IsCovered || isBehind))
            {
                known = Window;
                isTranslated = false;
            }

            pressed = null;
            isBack = false;
        }

        // A message can be answered then and a first item pressed; a text of more sentences is gone through from its first, and
        // so are more people in a room.
        private IEnumerable<string> Opening(Window? news)
        {
            StandAt(Window.Opening.FirstOrDefault() ?? Window.Items[0]);
            if (Window.IsMessage || Window.Opening.Count == 1) Here();
            return news == null ? new[] { Window.Title }.Concat(Window.Opening.Select(item => item.Text)) : Window.Since(news).Where(Window.Opening.Contains).Select(item => item.Text);
        }

        // What can be pressed anew is in the list and not said, but for the one where one stands and for the next page of
        // what is carried, which a button brings; the other items by their name and what is new of them. The one that was
        // pressed answers first. When one stands elsewhere, or the panel one stood in has gone, or a room is back, or the
        // typing is done, that comes last. In a room who left and who came is said, and as long as he walks no change at all. When he
        // walked further into it, or is in another part of it, as behind a door on the wall, all that came into the picture there is
        // said, and who still stood on the way there stands on the last of it. What lies beside the room and cannot be
        // pressed is not said here: its numbers and the flower are news of their own.
        private IEnumerable<string> Changes(Window before)
        {
            List<Item> since = Window.Since(IsElsewhere ? null : before), came = since.FindAll(item => !before.Items.Contains(item));
            bool leaves = path.Length > 1 && !Window.Items.Contains(path[0].Item);
            if (pressed?.Part.Role > Role.Way) Bring(pressed, came.FindAll(item => item.Part.Role != Role.Carried && !offered.Contains(item)), since);
            if (Window.IsMessage)
            {
                if (!IsHeard()) StandAt(Window.Items[0]);
                return Here().Select(item => item.Text);
            }

            bool arrives = IsElsewhere || (!Holds && path[0].Item.Equals(onward) && !Window.Items.Contains(path[0].Item));
            List<Item> sight = came.FindAll(item => item.Part.Role == Role.Person || (item.Part.Role == Role.Thing && (IsElsewhere || onward != null)));
            bool answers = pressed != null || isBack || leaves || arrives || (before.IsTypedIn && !Window.IsTypedIn);
            Item? at = answers ? Say((arrives ? sight.LastOrDefault() : null) ?? At) : IsSaid() && (!came.Contains(At) || met.Contains(At)) ? At : null;
            bool IsNews(Item item) => item.Part.IsControl ? !came.Contains(item) || sight.Contains(item) || (item.Part.Role == Role.Carried && pressed?.Part.Role == Role.Button) : !Window.IsBeside;
            IEnumerable<string> gone = IsElsewhere ? new string[0] : Window.Gone(met), others = Holds ? new string[0] : gone.Concat(since.Where(IsNews).Where(item => !item.Equals(at)).Select(item => item.Text));
            if (at == null || !answers) return others;
            if (pressed == null || !at.Equals(pressed) || (isBack && at.Answer(pressed).Length == 0)) return others.Concat(new[] { at.Text });
            return new[] { at.Answer(pressed) }.Concat(others).Concat(Window.Items.Where(item => item.Part.Name == at.Part.Tells && !since.Contains(item)).Select(item => item.Text));
        }

        // What came was brought by the key, and when that goes one is back where the last key outside it was pressed; from
        // one thing alone, as the arrow back beside a row, where that was brought. A
        // button moves the list to the panel it brings, which has more than one control: to the choice that is on there, or
        // else to the first. A button that did not go itself brings one that was open already too: when something in it is
        // new, or when a button of the same name brought it before, as that of another place on the map. Under a cover
        // what was pressed is still there. In a room nothing is brought: who comes in walks there by themselves.
        // And what is carried is never something to choose from.
        private void Bring(Item button, List<Item> came, List<Item> since)
        {
            if (!Window.IsCovered)
            {
                StandAt(At);
                panels.RemoveAll(open => !open.Items.Exists(Window.Items.Contains));
            }

            if (came.Count > 0) panels.Add(new Panel(came, button.Part.Name, path));
            List<Panel> outside = panels.FindAll(open => !path.Any(stand => open.Items.Contains(stand.Item)));
            outside.FindAll(open => open.Items.Count > 1).ForEach(open => open.Back = path);
            bool stands = path[0].Item.Equals(button);
            Panel? to = outside.FindLast(open => Controls(open).Count > 1 && (open.Items == came || (stands && (open.By == button.Part.Name || open.Items.Exists(since.Contains)))));
            if (to == null || button.Part.Role != Role.Button) return;
            to.By = button.Part.Name;
            StandAt(Controls(to).Find(item => item.Part is { Role: Role.Choice, IsOn: true }) ?? Controls(to)[0]);
        }

        private List<Item> Controls(Panel panel)
        {
            return Window.Items.FindAll(item => item.Part.IsControl && panel.Items.Contains(item));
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
            if (item.Part.Role == Role.Person && !met.Contains(item)) met.Add(item);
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

            public bool IsIn(List<Item> now)
            {
                return now == list;
            }

            // When it has gone: what it lay in, or else what comes after it, and at the end what was before it.
            // Null when nothing of that is left.
            public Item? Near(List<Item> now)
            {
                Item[] around = list.FindAll(item => item.Part != Item.Part && item.Part.All().Contains(Item.Part)).ToArray();
                int at = list.IndexOf(Item);
                return around.Reverse().Concat(list.Skip(at)).Concat(list.Take(at).Reverse()).Select(item => now.Find(item.Equals)).OfType<Item>().FirstOrDefault();
            }
        }
    }
}
