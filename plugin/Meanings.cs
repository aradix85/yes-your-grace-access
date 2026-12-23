// What one window shows without words, from meanings.txt: it adds to the objects of the window what the
// file says of them, and puts them in the order in which they are told.
using System;
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    // The first word of a line; what each does stands at the top of the file.
    internal enum Meaning
    {
        Picture, Colour, Object, Called, Title, Nothing, Last, Label, Mark, Of, Row, Switch, Bar,
    }

    internal sealed class Meanings
    {
        public const string File = "meanings.txt";
        private const string Everywhere = "*";
        private readonly Dictionary<string, string[]>[] found = Enum.GetValues(typeof(Meaning)).Cast<Meaning>().Select(_ => new Dictionary<string, string[]>()).ToArray();

        public Meanings(IEnumerable<string> lines, string window)
        {
            string section = string.Empty;
            foreach (string line in DataFile.Lines(lines))
            {
                if (line[0] == '[') section = line.Trim('[', ']');
                else if (section == window || section == Everywhere) Add(line);
            }
        }

        public void Apply(Part window)
        {
            if (Find(Meaning.Called, string.Empty) is string[] name) window.Parts.Insert(0, new Part { IsTitle = true, Words = { name[0] } });
            foreach (Part part in window.All().ToArray())
            {
                if (Find(Meaning.Mark, part.Name) is not string[] owner) continue;
                window.All().First(around => around.Parts.Contains(part)).Parts.Remove(part);
                window.Named(owner[0]).Parts.Add(part);
            }

            Add(window, window);
        }

        public string[]? Find(Meaning meaning, string name)
        {
            return found[(int)meaning].TryGetValue(name, out string[] said) ? said : null;
        }

        private void Add(string line)
        {
            string[] sides = line.Split(new[] { '=' }, 2);
            string[] thing = sides[0].Trim().Split(new[] { ' ' }, 2);
            found[(int)Enum.Parse(typeof(Meaning), thing[0], true)][thing.Length > 1 ? thing[1] : string.Empty] = sides.Skip(1).SelectMany(side => side.Split(',')).Select(word => word.Trim()).ToArray();
        }

        // The control is the one the part lies in, if any.
        private void Add(Part part, Part control)
        {
            part.IsTitle |= Find(Meaning.Title, part.Name) != null;
            part.Words.AddRange(Find(Meaning.Object, part.Name) ?? new string[0]);
            part.States = Find(Meaning.Switch, part.Name) ?? part.States;
            if (Find(Meaning.Of, part.Name) is string[] whose) part.Whose = control.Named(whose[0]).All().First(one => one.Text.Length > 0).Text;
            if (Find(Meaning.Row, part.Name) != null) part.Role = Role.Row;
            if (Find(Meaning.Nothing, part.Name) != null) part.Role = Role.Loose;
            else part.Marks.AddRange((Find(Meaning.Picture, part.Picture) ?? new string[0]).Concat(Find(Meaning.Colour, part.Colour) ?? new string[0]));
            if (Find(Meaning.Bar, part.Name) is string[] full)
            {
                part.Role = Role.Bar;
                part.Share = part.Named(full[0]).Share;
            }

            foreach (Part under in part.Parts.ToArray())
            {
                if (Find(Meaning.Label, under.Name) is string[] label) Move(part.Parts.FindAll(beside => beside.Name == label[0]), part, under);
            }

            List<Part> last = part.Parts.FindAll(under => Find(Meaning.Last, under.Name) != null);
            part.Parts.RemoveAll(last.Contains);
            part.Parts.AddRange(last);
            part.Parts.ForEach(under => Add(under, part.IsControl ? part : control));
        }

        private static void Move(List<Part> labels, Part from, Part to)
        {
            from.Parts.RemoveAll(labels.Contains);
            to.Parts.InsertRange(0, labels);
        }
    }
}
