// From what lies in a window to the items of its list, in the order the game keeps. A control says all
// the texts under it and how it stands; a control inside it is an item of its own, after it. A text that
// belongs to no control is an item per sentence.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace YesYourGraceAccess
{
    internal static class Window
    {
        public static IEnumerable<Item> Read(Part part, Words words)
        {
            return part.Control == Control.None
                ? Sentences.Cut(part.Text, words.Abbreviations).Select(sentence => new Item(part, sentence)).Concat(part.Parts.SelectMany(under => Read(under, words)))
                : new[] { new Item(part, Whole(part, words)) }.Concat(Inside(part).SelectMany(control => Read(control, words)));
        }

        private static string Whole(Part control, Words words)
        {
            return string.Join(", ", Texts(control).Concat(new[] { State(control, words) }).Where(text => text.Length > 0).ToArray());
        }

        private static string State(Part control, Words words)
        {
            return control.Control switch
            {
                Control.Switch => words[control.IsOn ? Word.On : Word.Off],
                Control.Choice when control.IsOn => words[Word.On],
                Control.Slider => string.Format(CultureInfo.CurrentCulture, words[Word.Percent], Math.Round(control.Share * 100)),
                _ => string.Empty,
            };
        }

        private static IEnumerable<string> Texts(Part part)
        {
            return new[] { part.Text.Trim() }.Concat(part.Parts.Where(under => under.Control == Control.None).SelectMany(Texts));
        }

        // The controls that lie in a part, without those that lie in such a control again.
        private static IEnumerable<Part> Inside(Part part)
        {
            return part.Parts.SelectMany(under => under.Control == Control.None ? Inside(under) : new[] { under });
        }
    }
}
