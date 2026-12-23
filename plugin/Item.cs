// What one step through a list says, and the object of the window it comes from.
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

        public string Text => string.Join(", ", pieces);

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
