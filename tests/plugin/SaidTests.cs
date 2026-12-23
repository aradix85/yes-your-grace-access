using System;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class SaidTests
    {
        private readonly Said said = new(Array.Empty<string>());

        [Fact]
        public void One_goes_back_sentence_by_sentence_and_forth_again_and_the_ends_are_silent()
        {
            said.Add("The well is dry. We need water.");
            said.Add("Gold 8");
            Assert.Equal(new[] { "Gold 8", "We need water.", "The well is dry.", null, null }, new[] { said.Back(), said.Back(), said.Back(), said.Back(), said.Back() });
            Assert.Equal(new[] { "We need water.", "Gold 8", null, null }, new[] { said.Forth(), said.Forth(), said.Forth(), said.Forth() });
            Assert.Equal("We need water.", said.Back());
        }

        [Fact]
        public void What_is_said_next_puts_the_place_at_the_end_again()
        {
            said.Add("One. Two. Three.");
            said.Back();
            said.Back();
            said.Add("Three.");
            Assert.Null(said.Forth());
            Assert.Equal(new[] { "Three.", "Three.", "Two." }, new[] { said.Back(), said.Back(), said.Back() });
        }
    }
}
