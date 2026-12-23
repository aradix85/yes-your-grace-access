// The one way out: every text goes to speech and to braille. What comes by itself waits its turn; only
// the answer to a key cuts off what is being said. A message on the braille display replaces the one
// before it, so each time it gets all that came since the last key.
using System;
using System.Collections.Generic;

namespace YesYourGraceAccess
{
    internal sealed class Nvda
    {
        private readonly Func<string, int> speak, braille;
        private readonly Func<int> cancel;
        private readonly List<string> shown = new();

        public Nvda(Func<string, int> speak, Func<string, int> braille, Func<int> cancel)
        {
            this.speak = speak;
            this.braille = braille;
            this.cancel = cancel;
        }

        public void Replace(string text)
        {
            Stop();
            Queue(text);
        }

        public void Queue(string text)
        {
            shown.Add(text);
            speak(text);
            braille(string.Join("  ", shown.ToArray()));
        }

        public void Stop()
        {
            KeyPressed();
            cancel();
        }

        // Whatever key it was, also one of NVDA itself or one that does nothing now: who presses it is done with what
        // the display shows, and what comes next begins there anew.
        public void KeyPressed()
        {
            shown.Clear();
        }
    }
}
