using System;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class WordsTests
    {
        [Fact]
        public void Every_word_has_something_to_say()
        {
            Assert.DoesNotContain(Enum.GetValues(typeof(Word)).Cast<Word>(), word => GameWindow.Words[word].Length == 0);
            Assert.Equal(new[] { "Mr.", "M.", "Sr." }, GameWindow.Words.Abbreviations);
        }

        [Fact]
        public void A_word_is_what_stands_after_the_first_equals_sign_and_a_remark_is_not_read()
        {
            var words = new Words(new[] { "# On = remark", "", "  ", "On = aan = uit ", " Close=" });
            Assert.Equal("aan = uit", words[Word.On]);
            Assert.Equal("", words["Close"]);
        }
    }
}
