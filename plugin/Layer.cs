// What happens in one frame of the game: the room and the windows as they stand go in with the key that went down, and what was
// said in a talk; what is told goes to NVDA, and what is pressed back to the game. Free of the engine, so that whole sequences can be tried.
using System;
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Layer
    {
        private readonly Attention attention = new();
        private readonly News news = new();
        private readonly Numbers numbers = new();
        private readonly Signs signs = new();
        private readonly Nvda nvda;
        private readonly Action<Part, Key> use;
        private readonly Func<bool> goOn, putBack;
        private readonly Func<Part, bool> isReached;
        private readonly Func<Window> listKeys;
        private readonly Queue<string> lines = new(), messages = new();  // of a talk with what is seen meanwhile, and news; not given to NVDA yet
        private string seen = string.Empty;  // what was seen last, until somebody speaks or the king is free
        private bool isTyping;  // somebody, in a field, at the frame before
        private Window? list;  // of keys, as long as it is open
        private Key? last;  // of the keys that went down

        // How a control is used, how a talk goes on, which tells whether a line was waiting for that, how the hand is
        // emptied, which tells whether something was in it, whether the mouse could click a control, and the list of keys.
        public Layer(Nvda nvda, Action<Part, Key> use, Func<bool> goOn, Func<bool> putBack, Func<Part, bool> isReached, Func<Window> listKeys)
        {
            this.nvda = nvda;
            this.use = use;
            this.goOn = goOn;
            this.putBack = putBack;
            this.isReached = isReached;
            this.listKeys = listKeys;
        }

        public void Hear(string line)
        {
            lines.Enqueue(line);
            seen = string.Empty;
        }

        // What the game shows and nobody says, if anything. It keeps its place between the lines. What is seen again at once, as fifteen
        // archers who draw their bows, is told once.
        public void Show(string sentence)
        {
            if (sentence.Length == 0) return;
            if (sentence != seen) lines.Enqueue(sentence);
            seen = sentence;
        }

        // News, if there is any.
        public void Learn(string text)
        {
            if (text.Length > 0) messages.Enqueue(text);
        }

        // Another game was loaded or begun.
        public void Forget()
        {
            numbers.Forget();
        }

        public void Translate()
        {
            attention.Translate();
        }

        public void CloseList()
        {
            list = null;
        }

        // A key goes before what is told in the same frame: it came before that was heard. While somebody types all keys are for
        // the field. It takes them before this looks, so with the Enter that ends the typing it has let go already: how it
        // stood at the frame before tells whose the key is.
        public void Frame(Window? room, List<Window> open, Key? key)
        {
            if (room?.TakesClick == true) seen = string.Empty;
            attention.Look(room, open, list);
            List<Item> shown = news.Look(open);
            Learn(TextOf(shown));
            Learn(TextOf(numbers.Look(open, shown, attention.Front?.Window.Stays == true)));
            if (room != null) Learn(Sentences.Join(signs.Look(room.Opened, open, attention.Front is { IsTold: true, Window: { Stays: true, IsWalkedIn: false } })));
            bool isQuiet = nvda.IsQuiet(), acts = key is Key down && !isTyping && Act(down);
            if (isQuiet && !acts) Tell();
            last = key ?? last;
            isTyping = open.Exists(window => window.IsTypedIn);
        }

        // A key that comes before the list was told is not carried out: it only cuts off what is being said. Without a list
        // Enter goes on from the line that was told, and before that it does no more than that either.
        private bool Act(Key key)
        {
            if (attention.Front?.Waits == true) nvda.Stop();
            else if (key == Key.Aside) return GoAside();
            else if (key == Key.Help) TurnList();
            else if (key >= Key.Petitioner) return GoStraight(key);
            else if (attention.Front is Place front) Answer(front, key);
            else if (key == Key.Press && (lines.Count > 0 || goOn())) nvda.Stop();
            else return false;
            return true;
        }

        // Whether there was somewhere to go. As any key that leads elsewhere it closes the list of keys.
        private bool GoAside()
        {
            if (attention.Aside() is not Place there) return false;
            CloseList();
            nvda.Replace(there.Arrive().Text);
            return true;
        }

        private void TurnList()
        {
            nvda.Stop();
            list = list == null ? listKeys() : null;
        }

        // Whether there is something that key goes straight to. In the room one stands on it from then on, and what is in the hand
        // goes back instead of being used on it. What opens or closes a window is only pressed, and after that one is back where
        // one was. A week that has ended cannot be taken back: one goes to where that is done and hears it, and only the same
        // key right after that does it. As long as the week cannot end that is what is said.
        private bool GoStraight(Key key)
        {
            if (attention.With(key, isReached) is not Window window) return false;
            Part there = window.For(key)!;
            Item? item = window.Items.Find(one => one.Part == there);
            CloseList();
            if (window.IsRoom) putBack();
            if (item != null && (window.IsRoom || key == Key.EndWeek))
            {
                Place place = attention.To(window);
                bool isSaidFirst = key == Key.EndWeek && !(last == key && place.IsAt(item) && there.IsControl);
                place.Arrive(item);
                if (isSaidFirst) nvda.Replace(item.Text);
                else Use(place, Key.Press);
            }
            else
            {
                nvda.Stop();
                use(there, Key.Press);
            }

            return true;
        }

        // All that comes by itself is held here until it is quiet, and then told one at a time: given to NVDA together, the next
        // key would take away what was not heard yet. The answer to a key goes first, unless that key began a scene; then the
        // line Enter waits for, news, and at last what a window tells by itself.
        private void Tell()
        {
            Place? front = attention.Front;
            if (front?.IsAnswering != true && (lines.Count > 0 ? lines : messages) is { Count: > 0 } waiting) nvda.Queue(waiting.Dequeue());
            else if (front?.IsTold == false && front.Tell(news.Told(front.Window)) is { Length: > 0 } told) nvda.Queue(told);
        }

        // What uses an item does that with one that was heard, and anything else it says first.
        private void Answer(Place place, Key key)
        {
            if (key is Key.Press or Key.Less or Key.More or Key.LookOrPutBack) Use(place, key);
            else if (Keys.Walk(place, key) is Item item) nvda.Replace(item.Text);
        }

        private void Use(Place place, Key key)
        {
            Role? only = key switch { Key.Press => null, Key.LookOrPutBack => Role.Carried, _ => Role.Slider };
            if (place.Here() is { Count: > 0 } unheard)
            {
                nvda.Replace(TextOf(unheard));
            }
            else if (place.Press(only) is Item used)
            {
                nvda.Stop();
                if (place.Window == list) CloseList();
                else use(used.Part, key);
            }
            else if (key == Key.LookOrPutBack && putBack())
            {
                nvda.Stop();
            }
        }

        private static string TextOf(List<Item> items)
        {
            return Sentences.Join(items.Select(item => item.Text));
        }
    }
}
