// What one step through a list says, and the object of the window it comes from. Two are equal when they come
// from the same place in the game, also when that has other words by now.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Item
    {
        private readonly string[] pieces;
        private int number;  // behind its name, when others are called the same

        public Item(Part part, params string[] pieces)
        {
            Part = part;
            this.pieces = pieces;
        }

        public Part Part { get; }

        // Which of the items of that part it is: a text has one per sentence.
        public int Nth { get; set; }

        // How it stands, of what can stand in more than one way, also when its text leaves that out.
        public string State { get; set; } = string.Empty;

        // The words it begins with, without the number.
        public string Name => pieces.FirstOrDefault() ?? string.Empty;

        public string Unnumbered => Join(pieces);

        public string Text => Join(pieces.Select((piece, at) => at == 0 && number > 0 ? piece + " " + number : piece));

        public override bool Equals(object? obj)
        {
            return obj is Item other && Part.Thing.Equals(other.Part.Thing) && Nth == other.Nth;
        }

        public override int GetHashCode()
        {
            return Part.Thing.GetHashCode() ^ Nth;
        }

        // Those that begin with the same words get a number behind them, in the order of the list.
        public static void Number(IEnumerable<Item> items)
        {
            foreach (IGrouping<string, Item> same in items.Where(item => item.pieces.Length > 0).GroupBy(item => item.pieces[0]).Where(same => same.Skip(1).Any()))
            {
                int number = 0;
                foreach (Item item in same) item.number = ++number;
            }
        }

        // Whether it says something it did not say then. That it says less is no news: another took its place.
        public bool SaysMoreThan(Item before)
        {
            return pieces.Except(before.pieces).Any();
        }

        // Its name and what it did not say then.
        public Item Since(Item before)
        {
            return new Item(Part, pieces.Take(1).Union(pieces.Except(before.pieces)).ToArray()) { Nth = Nth, number = number };
        }

        // Of the one that was pressed, whose name was just heard: what it did not say then, and how it stands now.
        public string Answer(Item before)
        {
            return Join(pieces.Except(before.pieces).Union(new[] { State }).Where(piece => piece.Length > 0));
        }

        private static string Join(IEnumerable<string> pieces)
        {
            return string.Join(", ", pieces.ToArray());
        }
    }
}
