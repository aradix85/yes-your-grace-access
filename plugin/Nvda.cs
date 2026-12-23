// The one way out: every text goes to speech and to braille. Only the answer to a key cuts off what is being
// said; what comes by itself is given once it is quiet, or the next key would take it away unheard. A message on
// the braille display replaces the one before it, so each time it gets all that came since the last key.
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
        private bool speaks, isCut, isPaused;  // at the last look; what it speaks was cut off already; until the next key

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
            isCut = speaks;
            waits = 0;
            cancel();
        }

        // Shift, with which NVDA pauses, and then says that it does not speak; a text it is given would take the place of the
        // rest. When it did not speak that Shift lets it go on, which takes a while too.
        public void Pause()
        {
            isPaused = speaks;
            waits = patience;
        }

        // Whether nothing is being said or about to be, asked once in every frame. NVDA begins a while after it was given
        // a text, some 25 milliseconds here, and never when its speech is off: only then the patience runs out. What it is
        // still saying of a text that was cut off is not that beginning.
        public bool IsQuiet()
        {
            speaks = isSpeaking();
            bool begins = !speaks && waits > 0;
            if (begins) waits--;
            else if (!isCut) waits = 0;
            isCut &= speaks;
            return !speaks && !begins && !isPaused;
        }

        // Whatever key it was, also one of NVDA itself or one that does nothing now: who presses it is done with what
        // the display shows, and what comes next begins there anew.
        public void KeyPressed()
        {
            isPaused = false;
            shown.Clear();
        }
    }
}
