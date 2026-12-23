// What one step through a list says, and the object of the window it comes from. Two are equal when they come
// from the same place in the game, also when that has other words by now.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Item
    {
        private readonly string[] pieces;

        public Item(Part part, params string[] pieces)
        {
            Part = part;
            this.pieces = pieces;
        }

        public Part Part { get; }

        // Which of the items of that part it is: a text has one per sentence.
        public int Nth { get; set; }

        public string Text => string.Join(", ", pieces);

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
                foreach (Item item in same) item.pieces[0] += " " + ++number;
            }
        }
    }
}
