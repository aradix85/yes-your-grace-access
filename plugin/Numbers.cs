// The numbers that lie beside the room, such as the gold. When one changes, the game mostly shows that by a
// message at the side of the screen, which is news already. A number that is not what its messages add up to, or that
// changed without one, is told itself, as soon as the king is free and no message is still to come. Those of a battle lie in
// a window with nothing to press, and each change of that is news at once.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Numbers
    {
        private readonly List<Item> messages = new();  // told since the numbers were last compared
        private Window[] known = new Window[0], before = new Window[0];  // what lay beside the room then, and at the frame before

        // Another game was loaded or begun, in which nothing changed.
        public void Forget()
        {
            known = new Window[0];
        }

        // Those that nothing told of. The game shows its messages one by one, and each stays longer than the next takes to
        // come: as long as one is there another can follow. A number changes a frame before or after its message comes, so
        // it is not looked at before it stands still.
        public List<Item> Look(List<Window> open, IEnumerable<Item> news, bool isFree)
        {
            messages.AddRange(news);
            Window[] beside = open.Where(window => window is { IsBeside: true, HasControl: true }).ToArray();
            bool rests = beside.SequenceEqual(before), isSame = messages.Count == 0 && beside.SequenceEqual(known);
            before = beside;
            if (!isFree || !rests || isSame || open.Exists(window => window.Items.Exists(item => item.Part.Role == Role.Row))) return new List<Item>();
            List<Item> last = In(known), now = In(beside);
            if (now.Count == 0) return now;
            known = beside;
            List<Item> changed = now.FindAll(item => last.Find(item.Equals) is Item one && !IsTold(one, item));
            messages.Clear();
            return changed;
        }

        // A message has the word of the number it tells of. Of the generals and the like it does not say how many.
        private bool IsTold(Item last, Item now)
        {
            int? sum = messages.Where(message => Counts(message).Intersect(Counts(now)).Any()).Aggregate(Amount(last), (all, message) => all + Amount(message));
            return (sum ?? Amount(now)) == Amount(now);
        }

        private static List<Item> In(Window[] beside)
        {
            return beside.SelectMany(window => window.Items).Where(item => item.Part.Role == Role.Loose && Amount(item) != null).ToList();
        }

        private static IEnumerable<string> Counts(Item item)
        {
            return item.Part.All().SelectMany(part => part.Words.Concat(part.Marks));
        }

        private static int? Amount(Item item)
        {
            return item.Part.All().Select(part => int.TryParse(part.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int amount) ? amount : (int?)null).FirstOrDefault(amount => amount != null);
        }
    }
}
