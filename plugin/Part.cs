// One object of a window as far as the reading asks something of it. Nothing of the engine is in it, so
// that the reading can be tried without the game.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    // What an object is to who reads. Loose is all that is not one of the others. A row and a bar say all
    // that is in them at once and cannot be pressed, the rest are controls. A switch is on or off by itself;
    // of a choice one at a time is on, and the others say nothing. A field is on while the player types in it.
    // A person and a thing stand in a room and a way leads out of it or further into it on foot; what is carried lies beside it.
    internal enum Role
    {
        Loose, Row, Bar, Person, Thing, Way, Carried, Button, Switch, Choice, Slider, Field,
    }

    internal sealed class Part
    {
        // The object of the game it was read from: the same at every reading.
        public object Thing { get; set; } = new();

        // Where what is carried lies now, which takes the click for it: it moves up when another goes.
        public object? Slot { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Text { get; set; } = string.Empty;

        // The colour of the text, as six hexadecimal digits.
        public string Colour { get; set; } = string.Empty;

        public string Picture { get; set; } = string.Empty;

        public Role Role { get; set; }

        public bool IsControl => Role > Role.Bar;

        public bool IsOn { get; set; }

        // How far a slider is or how full a picture, from 0 to 1.
        public float Share { get; set; }

        // What a full bar stands for, where no number says it.
        public int End { get; set; }

        // Where it stands in a room, growing to the right.
        public float Left { get; set; }

        // Which one it is in the line of those who wait to speak to the king, from 1; nought for who does not wait.
        public int InLine { get; set; }

        public List<Part> Parts { get; } = new();

        // The name of the line that answers a press when nothing can come of it now.
        public string? Refusal { get; set; }

        // The names of the lines in words.txt that say something of the object itself. Meanings adds to them.
        public List<string> Words { get; } = new();

        // From here on what only Meanings gives. These are names of lines too, for the picture or the colour, and at the end
        // for how a switch stands when that is not simply on and off.
        public List<string> Marks { get; } = new();

        public bool IsTitle { get; set; }

        // What the control around this one is called, when it has to be said whose this one is.
        public string Whose { get; set; } = string.Empty;

        // The object whose text answers a press on this one, also when it stood there already.
        public string? Tells { get; set; }

        // The name of the line that is news when this comes to lie beside the room.
        public string? Comes { get; set; }

        public string[] States { get; set; } = { nameof(Word.On), nameof(Word.Off) };

        // This slot is told as what lies in it, given what lies in those before it. Of some things the engine has one object for
        // all there are, so it counts too which of those this is.
        public void Hold(object item, IEnumerable<object> before)
        {
            Slot = Thing;
            Thing = new KeyValuePair<object, int>(item, before.Count(item.Equals));
            Role = Role.Carried;
        }

        // One number for all that is read of it and of what lies in it: it is another as soon as anything is. Asked
        // in every frame, so it leaves next to nothing behind for the old runtime to clear away.
        public long Fingerprint()
        {
            long sum = Mix(Mix(Mix(Mix(Parts.Count, Thing.GetHashCode()), Name.GetHashCode()), Text.GetHashCode()), Colour.GetHashCode());
            sum = Mix(Mix(Mix(Mix(sum, Picture.GetHashCode()), (int)Role), IsOn ? 1 : 0), Share.GetHashCode());
            if (Refusal != null) sum = Mix(sum, Refusal.GetHashCode());
            foreach (string word in Words) sum = Mix(sum, word.GetHashCode());
            foreach (Part under in Parts) sum = Mix(sum, under.Fingerprint());
            return sum;
        }

        // This part and all that lies in it, in the order of the game.
        public IEnumerable<Part> All()
        {
            return new[] { this }.Concat(Parts.SelectMany(under => under.All()));
        }

        // What was read from that object of the game, if it is there. Asked in every frame too.
        public Part? Of(object thing)
        {
            if (Thing.Equals(thing)) return this;
            foreach (Part under in Parts)
            {
                if (under.Of(thing) is Part found) return found;
            }

            return null;
        }

        public Part Named(string name)
        {
            return All().First(part => part.Name == name);
        }

        private static long Mix(long sum, long one)
        {
            return unchecked((sum * 1000003) ^ one);
        }
    }
}
