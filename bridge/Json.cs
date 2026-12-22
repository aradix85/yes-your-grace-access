// Answers as JSON. The game's runtime has no writer for dictionaries, and this is all we need of one:
// null, true and false, numbers, text, a dictionary and a list. Anything else is written as its text.
using System;
using System.Collections;
using System.Globalization;
using System.Text;

namespace YesYourGraceBridge
{
    internal static class Json
    {
        public static string Write(object? value)
        {
            var text = new StringBuilder();
            Append(text, value);
            return text.ToString();
        }

        private static void Append(StringBuilder text, object? value)
        {
            switch (value)
            {
                case null: text.Append("null"); break;
                case bool truth: text.Append(truth ? "true" : "false"); break;
                case int or long or float or double: text.Append(((IFormattable)value).ToString(null, CultureInfo.InvariantCulture)); break;
                case string words: Quote(text, words); break;
                case IDictionary facts:
                    text.Append('{');
                    foreach (DictionaryEntry fact in facts)
                    {
                        Quote(text, (string)fact.Key);
                        text.Append(':');
                        Append(text, fact.Value);
                        text.Append(',');
                    }
                    Close(text, '}');
                    break;
                case IEnumerable list:
                    text.Append('[');
                    foreach (object item in list)
                    {
                        Append(text, item);
                        text.Append(',');
                    }
                    Close(text, ']');
                    break;
                default: Quote(text, "" + value); break;
            }
        }

        private static void Close(StringBuilder text, char bracket)
        {
            if (text[text.Length - 1] == ',') text.Length--;
            text.Append(bracket);
        }

        private static void Quote(StringBuilder text, string words)
        {
            text.Append('"');
            foreach (char c in words)
            {
                if (c is '"' or '\\') text.Append('\\').Append(c);
                else if (c < ' ') text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else text.Append(c);
            }
            text.Append('"');
        }
    }
}
