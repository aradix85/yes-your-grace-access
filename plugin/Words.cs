// What the mod says besides what stands on the screen, from words.txt, which whoever translates it changes.
// Where the game has the text itself, the file gives its number.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace YesYourGraceAccess
{
    // The words the code itself asks for; the others are named in meanings.txt, or go by the name of a key.
    internal enum Word
    {
        On, Off, Percent, Of, Line, Typing, Waiting, First, Alone, InHand, PutBack, Got, Gone, FurtherLeft, FurtherRight, You, Keys, Close, OldNvda, Fault, Patience, StartInWindow, Abbreviations,
    }

    internal sealed class Words
    {
        public const string File = "words.txt";
        private readonly Dictionary<string, string> words = new();
        private readonly Func<int, string> ofTheGame;

        // The lines of a translation come after our own and take their place. What it does not have stays English, and so does a line that
        // cannot be said: without an equals sign, or with other places to put something in than ours has.
        public Words(IEnumerable<string> lines, Func<int, string> ofTheGame)
        {
            this.ofTheGame = ofTheGame;
            foreach (string[] line in DataFile.Lines(lines).Select(line => line.Split(new[] { '=' }, 2)).Where(line => line.Length > 1))
            {
                string name = line[0].Trim();
                if (!words.TryGetValue(name, out string ours) || Places(ours).SequenceEqual(Places(line[1]))) words[name] = line[1].Trim();
            }
        }

        public string this[string name] => int.TryParse(words[name], NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? ofTheGame(number) : words[name];

        public string this[Word word] => this[word.ToString()];

        public string[] Abbreviations => this[Word.Abbreviations].Split(' ');

        // A player can choose any key there is: one that has no line of its own goes by the name the settings file has for it.
        public string Called(Enum key)
        {
            return words.ContainsKey(key.ToString()) ? this[key.ToString()] : key.ToString();
        }

        private static IEnumerable<string> Places(string text)
        {
            return Regex.Matches(text, "{[0-9]}|[{}]").Cast<Match>().Select(place => place.Value).OrderBy(place => place, StringComparer.Ordinal);
        }

        // With what belongs in its places, {0} and so on.
        public string With(Word word, params object[] put)
        {
            return string.Format(CultureInfo.InvariantCulture, this[word], put);
        }
    }
}
