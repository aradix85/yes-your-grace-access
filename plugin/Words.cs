// What the mod says of its own, from words.txt, which whoever translates it changes.
using System;
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal enum Word
    {
        On, Off, Percent, Abbreviations,
    }

    internal sealed class Words
    {
        public const string File = "words.txt";
        private readonly Dictionary<Word, string> words;

        public Words(IEnumerable<string> lines)
        {
            words = lines.Where(line => line.Trim().Length > 0 && line[0] != '#').Select(line => line.Split(new[] { '=' }, 2))
                .ToDictionary(line => (Word)Enum.Parse(typeof(Word), line[0].Trim()), line => line[1].Trim());
        }

        public string this[Word word] => words[word];

        public string[] Abbreviations => words[Word.Abbreviations].Split(' ');
    }
}
