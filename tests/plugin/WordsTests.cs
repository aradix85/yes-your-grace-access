using System;
using System.IO;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class WordsTests
    {
        private static readonly string[] lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, Words.File));

        [Fact]
        public void The_file_has_every_word_with_something_to_say()
        {
            var words = new Words(lines);
            Assert.DoesNotContain(Enum.GetValues(typeof(Word)).Cast<Word>(), word => words[word].Length == 0);
            Assert.Equal(new[] { "Mr.", "M.", "Sr." }, words.Abbreviations);
        }

        [Fact]
        public void A_word_is_what_stands_after_the_first_equals_sign_and_a_remark_is_not_read()
        {
            var words = new Words(new[] { "# On = remark", "", "  ", "On = aan = uit ", "Off=" });
            Assert.Equal("aan = uit", words[Word.On]);
            Assert.Equal("", words[Word.Off]);
        }

        [Fact]
        public void A_line_that_names_no_word_is_refused_by_name()
        {
            Assert.Contains("Onn", Assert.Throws<ArgumentException>(() => new Words(new[] { "Onn = on" })).Message, StringComparison.Ordinal);
        }
    }
}
