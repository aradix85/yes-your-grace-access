using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class HandTests
    {
        // Looked at each time the king is free; what is carried stands after the colon, each kind by a digit.
        [Theory]
        [InlineData("", ":12", "2:12", "2:12")]
        [InlineData("PutBack 2", "2:12", ":12", ":12")]
        [InlineData("PutBack 2", "2:12", "1:12", "1:12")]
        [InlineData("PutBack 1", "1:12", ":12", "1:12")]
        [InlineData("Gone 1, Got 3", "1:12", ":32", ":32")]
        [InlineData("Gone 1, PutBack 2", "2:12", ":2", ":2")]
        [InlineData("Got 1", ":1", ":11", ":11")]
        [InlineData("Gone 1", ":11", ":1", ":1")]
        [InlineData("Gone 1, Gone 1", ":1122", ":22")]
        [InlineData("Got 1", ":", ":1")]
        [InlineData("", ":123", ":321")]
        public void What_went_and_came_is_told_once_and_what_was_in_the_hand_when_it_is_back(string told, params string[] looks)
        {
            var hand = new Hand(GameWindow.Words);
            Assert.Equal(told, string.Join(", ", looks.SelectMany(look => Look(hand, look))));
        }

        [Fact]
        public void In_another_game_nothing_came_or_went()
        {
            var hand = new Hand(GameWindow.Words);
            Assert.Empty(Look(hand, "1:12"));
            hand.Forget();
            Assert.Empty(Look(hand, ":345"));
            Assert.Equal(new[] { "Gone 3" }, Look(hand, ":45"));
        }

        private static string[] Look(Hand hand, string look)
        {
            string[] sides = look.Split(':');
            return hand.Since(sides[0].Length == 0 ? null : sides[0][0] - '0', sides[1].Select(kind => kind - '0').ToArray()).Select(one => one.Key + " " + one.Value).ToArray();
        }
    }
}
