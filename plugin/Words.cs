// What the mod says of its own, from words.txt, which whoever translates it changes.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    // The words the code itself asks for; the others are named in meanings.txt.
    internal enum Word
    {
        On, Off, Percent, Of, Abbreviations,
    }

    internal sealed class Words
    {
        public const string File = "words.txt";
        private readonly Dictionary<string, string> words;

        public Words(IEnumerable<string> lines)
        {
            words = DataFile.Lines(lines).Select(line => line.Split(new[] { '=' }, 2)).ToDictionary(line => line[0].Trim(), line => line[1].Trim());
        }

        public string this[string name] => words[name];

        public string this[Word word] => words[word.ToString()];

        public string[] Abbreviations => this[Word.Abbreviations].Split(' ');
    }
}
