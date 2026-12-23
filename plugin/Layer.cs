// What happens in one frame of the game: the windows as they stand go in with the key that went down; what is told
// goes to NVDA, and what is pressed back to the game. Free of the engine, so that whole sequences can be tried.
using System;
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Layer
    {
        private readonly Attention attention = new();
        private readonly News news = new();
        private readonly Nvda nvda;
        private readonly Action<Part> click;

        public Layer(Nvda nvda, Action<Part> click)
        {
            this.nvda = nvda;
            this.click = click;
        }

        // What the window in front tells by itself can be answered, so it waits until it is quiet; and a key that comes in
        // the same frame came before it was heard. News cannot be answered and only queues, behind the answer to a key.
        public void Frame(List<Window> open, Key? key)
        {
            attention.Look(null, open);
            bool isQuiet = nvda.IsQuiet();
            if (isQuiet && attention.Front is Place { IsTold: false } front && front.Tell(news.Told(front.Window)) is { Length: > 0 } told) nvda.Queue(told);
            else if (key is Key down && attention.Front is Place place) Answer(place, down);
            if (news.Look(open) is { Length: > 0 } text) nvda.Queue(text);
        }

        // A key that comes too early is not carried out: it cuts off what is being said, and what is told then is its
        // answer. Enter presses what was heard, and anything else it says first.
        private void Answer(Place place, Key key)
        {
            if (place.Waits) nvda.Stop();
            else if (key == Key.Press) Press(place);
            else if (Keys.Walk(place, key) is Item item) nvda.Replace(item.Text);
        }

        private void Press(Place place)
        {
            if (place.Here() is { Count: > 0 } unheard)
            {
                nvda.Replace(Sentences.Join(unheard.Select(item => item.Text)));
            }
            else if (place.Press() is Item pressed)
            {
                nvda.Stop();
                click(pressed.Part);
            }
        }
    }
}
