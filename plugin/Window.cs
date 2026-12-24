// A window as it is told: its title, and the items of its list in the order the game keeps. What gathers
// says all that is under it in one item, first the texts, then what pictures and colours tell, then how it
// stands: a control, a row, a bar, and a number, since what it counts lies under it. A control inside
// another is an item of its own, after it. Any other text is an item per sentence.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Window
    {
        private const string Between = ", ", Number = "{0}";
        private readonly Words words;
        private readonly Meanings meanings;
        private readonly List<Item> top;

        public Window(Part root, Meanings meanings, Words words)
        {
            this.words = words;
            this.meanings = meanings;
            IsCovered = meanings.Apply(root);
            Title = string.Join(Between, root.All().Where(part => part.IsTitle).SelectMany(Whole).ToArray());
            Items = Read(root).Where(item => item.Text.Length > 0 || item.Part.IsControl).ToList();
            Item.Number(Items.Where(item => item.Part.IsControl));
            AllText = string.Join("\n", new[] { Title }.Concat(Items.Select(item => item.Text)).ToArray());
            Signs = root.All().Select(part => part.Comes).OfType<string>().Select(name => words[name]).ToArray();
            IsBeside = meanings.Find(Meaning.Beside, string.Empty) != null;
            IsTypedIn = Items.Exists(item => item.Part is { Role: Role.Field, IsOn: true });
            int controls = Items.Count(item => item.Part.IsControl);
            HasControl = controls > 0;
            IsMessage = controls == 1 && !IsBeside && Items.Exists(item => item.Part.Role == Role.Loose);
            int above = Items.TakeWhile(item => item.Part.Role == Role.Loose).Count();
            top = controls == 0 || IsMessage ? Items : Items.Take(Math.Max(above, 1)).ToList();
        }

        public string Title { get; }

        public List<Item> Items { get; }

        // Two readings with the same text say the same.
        public string AllText { get; }

        // What of the list is said as the window opens: all of it when there is nothing to choose, and else the text
        // that stands on top, or without one the first item. Of a room it is who is there, and of who waits in the line only the
        // first, who says how many they are.
        public List<Item> Opening => IsRoom ? Items.FindAll(item => item.Part.Role == Role.Person && item.Part.InLine < 2) : top;

        // Lies beside the room and not over it.
        public bool IsBeside { get; }

        // Something in it lies over all the rest, which is there again when that goes.
        public bool IsCovered { get; }

        // The keys go to a field in it.
        public bool IsTypedIn { get; }

        public bool HasControl { get; }

        // One can go through what is to be pressed, and through all that lies beside the room.
        public bool HasList => HasControl || (IsBeside && Items.Count > 0);

        // Something to read and one thing to press: there is nothing to choose. What lies beside the room is none, since it
        // waits for no answer, and a line with one answer neither, or the Enter that goes on would give that.
        public bool IsMessage { get; }

        // Grows with every window that opens; one that opens again gets a new number. Of a room it is below nought.
        public int Opened { get; set; }

        public bool IsRoom => Opened < 0;

        // The room, or what lies beside it: one comes back to it whenever nothing goes before it.
        public bool Stays => IsRoom || IsBeside;

        // Of what it was read from: the same number means that nothing in it changed.
        public long Fingerprint { get; set; }

        // Whether the game lets it be clicked now.
        public bool TakesClick { get; set; }

        // Whether the king is on his way somewhere in this room.
        public bool IsWalkedIn { get; set; }

        // Where he is in it.
        public float KingAt { get; set; }

        // Who and what is in this room, but not in the picture now.
        public List<Part> Beyond { get; set; } = new();

        // What has its place in this room: people walk about in it.
        public IEnumerable<object> Fixed => Items.Select(item => item.Part).Concat(Beyond).Where(part => part.Role != Role.Person).Select(part => part.Thing);

        // What something in it is news for as long as it is there.
        public string[] Signs { get; }

        // Never takes a click, but lets it through to what lies behind: the subtitles and the name under the pointer.
        public bool PassesClick { get; set; }

        // What a key goes straight to, if that is here. The file names it, but for who is first in the line. Of more, as the
        // ways out, it is the one nearest to the king; he can also go to what lies beside the picture.
        public Part? For(Key key)
        {
            bool IsIt(Part part) => meanings.Find(Meaning.Key, part.Name)?[0] == key.ToString() || (key == Key.Petitioner && part.InLine == 1);
            return Items.Select(item => item.Part).Concat(Beyond).Where(IsIt).OrderBy(part => Math.Abs(part.Left - KingAt)).FirstOrDefault();
        }

        // What it says that it did not say at that reading: of an item that was there its name and what is new. Of a text
        // of which one sentence is another all sentences.
        public List<Item> Since(Window? before)
        {
            Dictionary<Item, Item> known = (before?.Items ?? new List<Item>()).ToDictionary(item => item);
            bool IsNew(Item item) => !known.TryGetValue(item, out Item last) || item.SaysMoreThan(last);
            var other = new HashSet<object>(Items.Where(IsNew).Select(item => item.Part.Thing));
            return Items.Where(item => other.Contains(item.Part.Thing)).Select(item => known.TryGetValue(item, out Item last) ? item.Since(last) : item).ToList();
        }

        // Who is in this room now, of those who were and with all in the picture.
        public List<Item> With(List<Item> met)
        {
            return Items.Where(item => item.Part.Role == Role.Person).Union(met.Where(IsBeyond)).ToList();
        }

        // Who of those have left the room, and not only the picture.
        public IEnumerable<string> Gone(List<Item> met)
        {
            return met.Where(item => !Items.Contains(item) && !IsBeyond(item)).Select(item => words.With(Word.Gone, item.Name));
        }

        private bool IsBeyond(Item item)
        {
            return Beyond.Exists(part => part.Thing.Equals(item.Part.Thing));
        }

        private IEnumerable<Item> Read(Part part)
        {
            if (part.IsTitle) return new Item[0];
            if (part.Role != Role.Loose || IsNumber(part.Text)) return new[] { new Item(part, Whole(part)) { State = part.Refusal is string why ? words[why] : part.Role == Role.Choice ? Stands(part) : State(part) } }.Concat(Inside(part).SelectMany(Read));
            return new[] { new Item(part, Join(Counting(part).Concat(Marks(part)))) }.Concat(Sentences.Cut(part.Text, words.Abbreviations).Select((text, at) => new Item(part, text) { Nth = at + 1 })).Concat(part.Parts.SelectMany(Read));
        }

        private string[] Whole(Part part)
        {
            string[] pieces = Join(Texts(part).Where(text => part.Role != Role.Bar || !IsNumber(text)).Concat(Loose(part).SelectMany(Marks)).Concat(new[] { State(part) }));
            return part.Whose.Length == 0 ? pieces : new[] { string.Join(" ", pieces.Take(1).Concat(new[] { part.Whose }).ToArray()) }.Concat(pieces.Skip(1)).ToArray();
        }

        private string State(Part part)
        {
            return part.Role switch
            {
                Role.Switch => Stands(part),
                Role.Choice when part.IsOn => Stands(part),
                Role.Slider => words.With(Word.Percent, Math.Round(part.Share * 100)),
                Role.Field when part.IsOn => words[Word.Typing],
                Role.Bar => Full(part.Share, part.End > 0 ? part.End : int.Parse(Texts(part).Last(IsNumber), CultureInfo.InvariantCulture)),
                _ => string.Empty,
            };
        }

        private string Stands(Part part)
        {
            return words[part.States[part.IsOn ? 0 : 1]];
        }

        private string Full(float share, int end)
        {
            return words.With(Word.Of, Math.Round(share * end, 1), end);
        }

        private IEnumerable<string> Texts(Part part)
        {
            return Loose(part).SelectMany(one => new[] { one.Text }.Concat(Counting(one)));
        }

        // The words of an object itself, and of a picture beside a number: they stand where the number does.
        private IEnumerable<string> Counting(Part part)
        {
            return part.Words.Select(name => words[name]).Concat(part.Marks.Select(name => words[name]).Where(word => word.Contains(Number)));
        }

        private IEnumerable<string> Marks(Part part)
        {
            return part.Marks.Select(name => words[name]).Where(word => !word.Contains(Number));
        }

        // A part and what lies in it, but for the controls in it.
        private static IEnumerable<Part> Loose(Part part)
        {
            return new[] { part }.Concat(part.Parts.Where(under => under.Role == Role.Loose).SelectMany(Loose));
        }

        // The controls that lie in a part, without those that lie in such a control again.
        private static IEnumerable<Part> Inside(Part part)
        {
            return part.Parts.SelectMany(under => under.Role == Role.Loose ? Inside(under) : new[] { under });
        }

        // A word that counts takes the number before it, or else the one after it; without a number it says nothing.
        private static string[] Join(IEnumerable<string> all)
        {
            List<string> pieces = all.Select(piece => piece.Trim().TrimEnd(':', '：').TrimEnd()).Where(piece => piece.Length > 0).ToList();
            for (int at = 0; at < pieces.Count; at++)
            {
                if (!pieces[at].Contains(Number)) continue;
                int number = at > 0 && IsNumber(pieces[at - 1]) ? at - 1 : at + 1;
                bool counts = number < pieces.Count && IsNumber(pieces[number]);
                pieces[at] = counts ? pieces[at].Replace(Number, pieces[number]) : string.Empty;
                if (counts) pieces[number] = string.Empty;
            }

            return pieces.Where(piece => piece.Length > 0).ToArray();
        }

        private static bool IsNumber(string text)
        {
            return text.Any(char.IsDigit) && !text.Any(char.IsLetter);
        }
    }
}
