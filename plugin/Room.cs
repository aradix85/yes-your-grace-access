// A room the king is in, read as a window: first who is there, then the things, each from left to right, and at the end
// the ways out, which the file names, and those further into it. New each time he comes in. Nothing of the engine is in it.
using System.Collections.Generic;
using System.Globalization;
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

        // What is in the picture, and the king: the file says at which thing it is told how he stands. That is also what keeps
        // him from walking. Who waits in the line is there from the moment they join it, though they still have to walk in: they
        // are told as one, and not each as they come into the picture.
        public Window Read(View view)
        {
            var root = new Part { Thing = this };
            bool IsThere(Part part) => part.InLine > 0 || (part.Left >= view.Left && part.Left <= view.Right);
            Count(view.Found.Where(part => part.InLine > 0).OrderBy(part => part.InLine).ToArray());
            root.Parts.AddRange(view.Found.Where(IsThere).Concat(Further(view)).OrderBy(part => part.Role != Role.Person).ThenBy(part => part.Left));
            foreach (Part way in root.Parts.Where(part => part.Role == Role.Way && !view.CanWalk)) way.Refusal = meanings.Find(Meaning.Picture, view.King.Picture)?[0];
            root.Parts.Add(view.King);
            long fingerprint = root.Fingerprint();
            if (now?.Fingerprint != fingerprint) now = new Window(root, meanings, words) { Opened = entered, Fingerprint = fingerprint };
            now.TakesClick = view.TakesClick;
            now.IsWalkedIn = view.IsWalking;
            now.KingAt = view.King.Left;
            now.Beyond = view.Found.FindAll(part => !IsThere(part));
            if (view.TakesClick) known = now.Items;
            return now;
        }

        // What somebody in the list is called, counted when others there have the same name. As long as a talk goes on they
        // are counted as in the list the player last walked through, and who came since after them: people walk about
        // meanwhile, and are still the same. Null for who is not in the list.
        public string? NameOf(object somebody)
        {
            bool IsIt(Item item) => item.Part.Role == Role.Person && item.Part.Thing.Equals(somebody);
            if (!known.Any(IsIt) && now?.Items.Exists(IsIt) == true) known = known.Union(now.Items).ToArray();
            List<Item> names = known.Select(item => new Item(item.Part, item.Name)).ToList();
            Item.Number(names);
            return names.Find(IsIt)?.Text;
        }

        // The first of the line says how many they are. Who is left alone says that otherwise than who still had somebody before
        // them, or it would be no news that their turn has come.
        private static void Count(Part[] line)
        {
            for (int at = 0; at < line.Length; at++)
            {
                line[at].InLine = at + 1;
                if (at > 0) line[at].Words.Add(nameof(Word.Waiting));
                else if (line.Length == 1) line[at].Words.Add(nameof(Word.Alone));
                else line[at].Parts.Add(new Part { Thing = nameof(Word.First), Text = line.Length.ToString(CultureInfo.InvariantCulture), Words = { nameof(Word.First) } });
            }
        }

        // What lies beside the picture comes into it when he walks to what is farthest on that side.
        private static IEnumerable<Part> Further(View view)
        {
            Part[] row = view.Found.Where(part => part.InLine == 0).OrderBy(part => part.Left).ToArray();
            if (row.Length > 0 && row[0].Left < view.Left) yield return Way(nameof(Word.FurtherLeft), row[0].Left);
            if (row.Length > 0 && row.Last().Left > view.Right) yield return Way(nameof(Word.FurtherRight), row.Last().Left);
        }

        private static Part Way(string name, float to)
        {
            return new Part { Thing = name, Name = name, Words = { name }, Left = to, Role = Role.Way };
        }
    }
}
