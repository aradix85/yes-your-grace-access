using System.Linq;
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
    }
}
