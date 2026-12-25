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
        Picture, Text, Colour, Object, Comes, Called, Title, Nothing, Hides, Folds, Covers, Last, Label, Mark, Of, Row, Switch, Bar, Tells, Beside, Key, Shows, People,
    }

    internal sealed class Meanings
    {
        public const string File = "meanings.txt";
        private const string Everywhere = "*";
        private readonly Dictionary<string, string[]>[] found = Enum.GetValues(typeof(Meaning)).Cast<Meaning>().Select(_ => new Dictionary<string, string[]>()).ToArray();

        public Meanings(IEnumerable<string> lines, params string[] windows)
        {
            string section = string.Empty;
            foreach (string line in DataFile.Lines(lines))
            {
                if (line[0] == '[') section = line.Trim('[', ']');
                else if (windows.Contains(section) || section == Everywhere) Add(line);
            }
        }

        // Whether something covers the whole window.
        public bool Apply(Part window)
        {
            bool isCovered = false;
            if (Find(Meaning.Called, string.Empty) is string[] name) window.Parts.Insert(0, new Part { IsTitle = true, Words = { name[0] } });
            string[] hidden = window.All().SelectMany(part => Find(Meaning.Hides, part.Name) ?? (part.IsOn ? null : Find(Meaning.Folds, part.Name)) ?? new string[0]).ToArray();
            foreach (Part part in window.All().ToArray()) part.Parts.RemoveAll(under => hidden.Contains(under.Name));
            foreach (KeyValuePair<string, string[]> cover in found[(int)Meaning.Covers]) isCovered |= Cover(window, cover.Key, cover.Value);
            foreach (Part part in window.All().ToArray()) GiveToOwner(part, window);
            Add(window, window);
            return isCovered;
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

        // Whether the cover is there. What goes with it goes at once, though the game lets it fade out.
        private static bool Cover(Part window, string name, string[] with)
        {
            Part[] over = window.All().Where(part => with.Contains(part.Name)).Concat(window.All().Where(part => part.Name == name)).ToArray();
            foreach (Part part in window.All().ToArray()) part.Parts.RemoveAll(over.Contains);
            if (!over.Any(part => part.Name == name)) return false;
            window.Parts.Clear();
            window.Parts.AddRange(over);
            return true;
        }

        // A mark whose owner is switched off stays where it lies, as the screen shows it.
        private void GiveToOwner(Part mark, Part window)
        {
            string[]? name = Find(Meaning.Mark, mark.Name);
            if (name == null || window.All().FirstOrDefault(part => part.Name == name[0]) is not Part owner) return;
            window.All().First(part => part.Parts.Contains(mark)).Parts.Remove(mark);
            owner.Parts.Add(mark);
        }

        // The control is the one the part lies in, if any.
        private void Add(Part part, Part control)
        {
            part.IsTitle |= Find(Meaning.Title, part.Name) != null;
            part.Words.AddRange(Find(Meaning.Object, part.Name) ?? new string[0]);

            // The picture of a thing mostly has its name, and what the file says of that is said once.
            part.Parts.FindAll(under => under.Name == part.Name).ForEach(picture => picture.Name = string.Empty);
            if (Find(Meaning.Text, part.Text) is string[] meant)
            {
                part.Text = string.Empty;
                part.Words.AddRange(meant);
            }

            part.Tells = Find(Meaning.Tells, part.Name)?[0];
            part.Comes = Find(Meaning.Comes, part.Name)?[0];
            part.States = Find(Meaning.Switch, part.Name) ?? part.States;
            if (Find(Meaning.Of, part.Name) is string[] whose) part.Whose = control.Named(whose[0]).All().Select(one => one.Text).FirstOrDefault(text => text.Length > 0) ?? string.Empty;
            if (Find(Meaning.Row, part.Name) != null) part.Role = Role.Row;
            if (Find(Meaning.Nothing, part.Name) != null) part.Role = Role.Loose;
            else part.Marks.AddRange((Find(Meaning.Picture, part.Picture) ?? new string[0]).Concat(Find(Meaning.Colour, part.Colour) ?? new string[0]));
            if (Find(Meaning.Bar, part.Name) is string[] full)
            {
                part.Role = Role.Bar;
                part.Share = part.Named(full[0]).Share;
                if (full.Length > 1) part.End = part.Named(full[1]).Parts.Count;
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
