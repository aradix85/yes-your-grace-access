// One object of a window as far as the reading asks something of it. Nothing of the engine is in it, so
// that the reading can be tried without the game.
using System.Collections.Generic;

namespace YesYourGraceAccess
{
    // A switch is on or off by itself; of a choice one at a time is on, and the others say nothing.
    internal enum Control
    {
        None, Button, Switch, Choice, Slider,
    }

    internal sealed class Part
    {
        public string Text { get; set; } = string.Empty;

        public Control Control { get; set; }

        public bool IsOn { get; set; }

        // How far a slider is, from 0 to 1.
        public float Share { get; set; }

        public List<Part> Parts { get; } = new();
    }
}
