// What was said, sentence by sentence, and the place somebody has gone back to in it. Whatever is said
// next puts that place at the end again.
using System.Collections.Generic;

namespace YesYourGraceAccess
{
    internal sealed class Said
    {
        private readonly ICollection<string> abbreviations;
        private readonly List<string> sentences = new();
        private int place;

        public Said(ICollection<string> abbreviations)
        {
            this.abbreviations = abbreviations;
        }

        public void Add(string text)
        {
            sentences.AddRange(Sentences.Cut(text, abbreviations));
            place = sentences.Count;
        }

        // Null where there is nothing further, on both sides.
        public string? Back()
        {
            return place > 0 ? sentences[--place] : null;
        }

        public string? Forth()
        {
            return place < sentences.Count - 1 ? sentences[++place] : null;
        }
    }
}
