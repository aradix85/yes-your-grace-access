// Who comes into a picture in which nobody speaks: each told once, by name and with how they stand. Of more with one name who stand
// alike the first is told, since nobody can count them as they come past.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Crowd
    {
        private readonly Meanings meanings;
        private readonly Words words;
        private readonly HashSet<object> met = new();
        private readonly HashSet<string> told = new();

        public Crowd(Meanings meanings, Words words)
        {
            this.meanings = meanings;
            this.words = words;
        }

        // Of all who are in the picture now those who were not there before. Each is read as a row, of which all is said at once.
        public string Tell(IEnumerable<Part> there)
        {
            var root = new Part();
            root.Parts.AddRange(there.Where(part => met.Add(part.Thing)));
            root.Parts.ForEach(part => part.Role = Role.Row);
            return root.Parts.Count == 0 ? string.Empty : Sentences.Join(new Window(root, meanings, words).Items.Select(item => item.Text).Where(told.Add));
        }
    }
}
