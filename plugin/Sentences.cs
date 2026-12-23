// A text cut into its sentences. Three dots are a hesitation and not an end, and neither is a mark with
// a small letter after it, nor an abbreviation; a new line always is one. Chinese and Japanese put no
// space after a sentence.
using System.Collections.Generic;

namespace YesYourGraceAccess
{
    internal static class Sentences
    {
        private const string Ends = ".!?", EndsWithoutSpace = "。！？", Closing = "\"'”’»)]」』）";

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
                if (sentence.Length > 0) sentences.Add(sentence);
                start = at + 1;
            }
            return sentences;
        }

        // Whether a sentence ends with the character at that place, the quotes and brackets that close it included.
        private static bool IsEnd(string text, int at)
        {
            if (text[at] == '\n') return true;
            int mark = at;
            while (mark > 0 && Closing.IndexOf(text[mark]) >= 0) mark--;
            if (EndsWithoutSpace.IndexOf(text[mark]) >= 0) return (EndsWithoutSpace + Closing).IndexOf(text[at + 1]) < 0;
            bool hesitates = text[mark] == '.' && mark > 0 && text[mark - 1] == '.';
            if (hesitates || Ends.IndexOf(text[mark]) < 0 || !char.IsWhiteSpace(text[at + 1])) return false;
            return !char.IsLower(text.Substring(at + 1).TrimStart()[0]);
        }
    }
}
