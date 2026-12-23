// A room the king is in, read as a window: first who is there, then the things, each from left to right, and at the end
// the ways out, which the file names. New each time he comes in. Nothing of the engine is in it.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Room
    {
        private readonly Meanings meanings;
        private readonly Words words;
        private readonly int entered;
        private Window? now;
        private IEnumerable<Item> known = new Item[0];

        // Entered is a number that no other room and no window has.
        public Room(Meanings meanings, Words words, int entered)
        {
            this.meanings = meanings;
            this.words = words;
            this.entered = entered;
        }

        // What is in the picture, in any order, and the king: the file says at which thing it is told how he stands.
        public Window Read(IEnumerable<Part> found, Part king, bool takesClick)
        {
            var root = new Part { Thing = this };
            root.Parts.AddRange(found.OrderBy(part => part.Role).ThenBy(part => part.Left));
            root.Parts.Add(king);
            long fingerprint = root.Fingerprint();
            if (now?.Fingerprint != fingerprint) now = new Window(root, meanings, words) { Opened = entered, Fingerprint = fingerprint };
            now.TakesClick = takesClick;
            if (takesClick) known = now.Items;
            return now;
        }

        // What somebody in the picture is called, counted when others there have the same name. As long as a talk goes on they
        // are counted as in the list the player last walked through, and who came since after them: people walk about
        // meanwhile, and are still the same. Null for who is not in the picture.
        public string? NameOf(object somebody)
        {
            bool IsIt(Item item) => item.Part.Role == Role.Person && item.Part.Thing.Equals(somebody);
            if (!known.Any(IsIt) && now?.Items.Exists(IsIt) == true) known = known.Union(now.Items).ToArray();
            List<Item> names = known.Select(item => new Item(item.Part, item.Name)).ToList();
            Item.Number(names);
            return names.Find(IsIt)?.Text;
        }
    }
}
