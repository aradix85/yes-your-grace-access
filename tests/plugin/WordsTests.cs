using System;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class WordsTests
    {
        [Fact]
        public void Every_word_has_something_to_say()
        {
            Assert.DoesNotContain(DataFile.Lines(GameWindow.Lines(Words.File)).Select(line => line.Split('=')[0].Trim()), word => GameWindow.Words[word].Trim().Length == 0);
            Assert.Equal(new[] { "Mr.", "M.", "Sr." }, GameWindow.Words.Abbreviations);
        }

        [Fact]
        public void A_word_is_what_stands_after_the_first_equals_sign_and_a_remark_is_not_read()
        {
            var words = new Words(new[] { "# On = remark", "", "  ", "On = aan = uit ", " Close=", "Garden = 12" }, number => "text " + number);
            Assert.Equal("aan = uit", words[Word.On]);
            Assert.Equal("", words["Close"]);
            Assert.Equal("text 12", words["Garden"]);
        }

        [Fact]
        public void A_translation_takes_the_place_of_our_words_and_what_it_lacks_or_has_wrong_stays_ours()
        {
            string[] ours = { "On = on", "Off = off", "Close = close", "Line = {0}: {1}", "Got = got {0}", "Gone = {0} gone" }, translated = { "On = aan", "Off uit", "On = weer aan", "Line = {1}, {0}", "Got = {1} gekregen", "Gone = {0 weg", "More = meer" };
            var words = new Words(ours.Concat(translated), number => "");
            Assert.Equal(new[] { "weer aan", "off", "close", "{1}, {0}", "got {0}", "{0} gone" }, new[] { Word.On, Word.Off, Word.Close, Word.Line, Word.Got, Word.Gone }.Select(word => words[word]));
        }

        // The player can change each key, so only the list of keys names them, by the settings.
        [Fact]
        public void Nothing_that_is_said_names_a_key()
        {
            Assert.DoesNotContain(DataFile.Lines(GameWindow.Lines(Words.File)).Where(line => !Enum.GetNames(typeof(KeyCode)).Contains(line.Split('=')[0].Trim())), line => Regex.IsMatch(line.Split('=')[1], "\\b(enter|return|backspace|escape|tab|(up|down|left|right) arrow|press|key [A-Z]|F1)\\b", RegexOptions.IgnoreCase));
        }
    }
}
