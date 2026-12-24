// A text cut into its sentences, and texts joined to one. Three dots are a hesitation and not an end, and neither is a mark with
// a small letter after it, nor an abbreviation; a new line always is one. Chinese and Japanese put no
// space after a sentence. Marks alone, as the dashes under a letter without a name, go with the sentence before them, since
// nobody would hear them.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal static class Sentences
    {
        private const string Ends = ".!?", EndsWithoutSpace = "。！？", Pauses = ",;:…-–—，、；：", Closing = "\"'”’»)]」』）";

        public static List<string> Cut(string text, ICollection<string> abbreviations)
        {
            text = text.Trim();
            var sentences = new List<string>();
            int start = 0;
            for (int at = 0; at < text.Length; at++)
            {
                if (at < text.Length - 1 && !IsEnd(text, at)) continue;
                string sentence = text.Substring(start, at + 1 - start).Trim();
                if (at < text.Length - 1 && text[at] != '\n' && abbreviations.Contains(sentence.Substring(sentence.LastIndexOf(' ') + 1))) continue;
                if (sentence.Length > 0 && (sentences.Count == 0 || sentence.Any(char.IsLetterOrDigit))) sentences.Add(sentence);
                else if (sentence.Length > 0) sentences[sentences.Count - 1] += " " + sentence;
                start = at + 1;
            }
            return sentences;
        }

        // To be said as one text: where one ends without a mark that pauses, a full stop comes before the next. Empty
        // ones are left out.
        public static string Join(IEnumerable<string> texts)
        {
            string[] all = texts.Where(text => text.Length > 0).ToArray();
            return string.Join(" ", all.Select((text, at) => at == all.Length - 1 || IsPaused(text) ? text : text + ".").ToArray());
        }

        private static bool IsPaused(string text)
        {
            return (Ends + EndsWithoutSpace + Pauses).IndexOf(text[Mark(text, text.Length - 1)]) >= 0;
        }

        // The place of the mark that stands before the quotes and brackets that close it.
        private static int Mark(string text, int at)
        {
            while (at > 0 && Closing.IndexOf(text[at]) >= 0) at--;
            return at;
        }

        // Whether a sentence ends with the character at that place, the quotes and brackets that close it included.
        private static bool IsEnd(string text, int at)
        {
            if (text[at] == '\n') return true;
            int mark = Mark(text, at);
            if (EndsWithoutSpace.IndexOf(text[mark]) >= 0) return (EndsWithoutSpace + Closing).IndexOf(text[at + 1]) < 0;
            bool hesitates = text[mark] == '.' && mark > 0 && text[mark - 1] == '.';
            if (hesitates || Ends.IndexOf(text[mark]) < 0 || !char.IsWhiteSpace(text[at + 1])) return false;
            return !char.IsLower(text.Substring(at + 1).TrimStart()[0]);
        }
    }
}
