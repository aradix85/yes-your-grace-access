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

        public Window(Part root, Meanings meanings, Words words)
        {
            this.words = words;
            meanings.Apply(root);
            Title = string.Join(Between, root.All().Where(part => part.IsTitle).SelectMany(Whole).ToArray());
            Items = Read(root).Where(item => item.Text.Length > 0 || item.Part.IsControl).ToList();
            Item.Number(Items.Where(item => item.Part.IsControl));
        }

        public string Title { get; }

        public List<Item> Items { get; }

        private IEnumerable<Item> Read(Part part)
        {
            if (part.IsTitle) return new Item[0];
            if (part.Role != Role.Loose || IsNumber(part.Text)) return new[] { new Item(part, Whole(part)) }.Concat(Inside(part).SelectMany(Read));
            return new[] { new Item(part, Join(Counting(part).Concat(Marks(part)))) }.Concat(Sentences.Cut(part.Text, words.Abbreviations).Select(text => new Item(part, text))).Concat(part.Parts.SelectMany(Read));
        }

        private string[] Whole(Part part)
        {
            string[] pieces = Join(Texts(part).Where(text => part.Role != Role.Bar || !IsNumber(text)).Concat(Loose(part).SelectMany(Marks)).Concat(new[] { State(part) }));
            if (part.Whose.Length > 0) pieces[0] += " " + part.Whose;
            return pieces;
        }

        private string State(Part part)
        {
            return part.Role switch
            {
                Role.Switch => words[part.States[part.IsOn ? 0 : 1]],
                Role.Choice when part.IsOn => words[part.States[0]],
                Role.Slider => Filled(part, null),
                Role.Bar => Filled(part, Texts(part).LastOrDefault(IsNumber)),
                _ => string.Empty,
            };
        }

        // How full, out of the number at the end when there is one.
        private string Filled(Part part, string? end)
        {
            CultureInfo culture = CultureInfo.InvariantCulture;
            return end == null
                ? string.Format(culture, words[Word.Percent], Math.Round(part.Share * 100))
                : string.Format(culture, words[Word.Of], Math.Round(part.Share * int.Parse(end, culture)), end);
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
            List<string> pieces = all.Select(piece => piece.Trim().TrimEnd(':', '：', ' ')).Where(piece => piece.Length > 0).ToList();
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
