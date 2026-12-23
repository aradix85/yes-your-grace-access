// The one way out: every text goes to speech and to braille. What comes by itself waits its turn; only
// the answer to a key cuts off what is being said. A message on the braille display replaces the one
// before it, so each time it gets all that came since the last key. What a key can answer waits until it is
// quiet, so that it is not answered before it is heard.
using System;
using System.Collections.Generic;

namespace YesYourGraceAccess
{
    internal sealed class Nvda
    {
        private readonly Func<string, int> speak, braille;
        private readonly Func<int> cancel;
        private readonly Func<bool> isSpeaking;
        private readonly List<string> shown = new();
        private readonly int patience;
        private int waits;  // for so many frames more what was given may still begin

        public Nvda(Func<string, int> speak, Func<string, int> braille, Func<int> cancel, Func<bool> isSpeaking, int patience)
        {
            this.speak = speak;
            this.braille = braille;
            this.cancel = cancel;
            this.isSpeaking = isSpeaking;
            this.patience = patience;
        }

        public void Replace(string text)
        {
            Stop();
            Queue(text);
        }

        public void Queue(string text)
        {
            waits = patience;
            shown.Add(text);
            speak(text);
            braille(string.Join("  ", shown.ToArray()));
        }

        public void Stop()
        {
            KeyPressed();
            waits = 0;
            cancel();
        }

        // Whether nothing is being said or about to be, asked once in every frame. NVDA begins a while after it was given
        // a text, some 25 milliseconds here, and never when its speech is off: only then the patience runs out.
        public bool IsQuiet()
        {
            bool speaks = isSpeaking(), begins = !speaks && waits > 0;
            waits = begins ? waits - 1 : 0;
            return !speaks && !begins;
        }

        // Whatever key it was, also one of NVDA itself or one that does nothing now: who presses it is done with what
        // the display shows, and what comes next begins there anew.
        public void KeyPressed()
        {
            shown.Clear();
        }
    }
}
