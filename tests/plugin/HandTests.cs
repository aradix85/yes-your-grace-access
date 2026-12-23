using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class HandTests
    {
        // Looked at in every frame; what is carried stands after the colon, and in a scene a dot before it all.
        [Theory]
        [InlineData("", ":Wool Needles", "Needles:Wool Needles", "Needles:Wool Needles")]
        [InlineData("Needles", "Needles:Wool Needles", ":Wool Needles", ":Wool Needles")]
        [InlineData("Needles", "Needles:Wool Needles", "Wool:Wool Needles", "Wool:Wool Needles")]
        [InlineData("", "Wool:Wool Needles", ":Gift Needles", ":Gift Needles")]
        [InlineData("Wool", "Wool:Wool Needles", ":Wool Needles", "Wool:Wool Needles")]
        [InlineData("", "Wool:Wool Needles", ".:Wool Needles", ":Gift Needles")]
        [InlineData("Needles", "Needles:Wool Needles", ".:Wool Needles", ".:Wool Needles", ":Wool Needles")]
        public void What_was_in_the_hand_is_told_once_when_it_is_back_and_not_when_it_was_used_up(string told, params string[] looks)
        {
            var hand = new Hand(GameWindow.Words);
            Assert.Equal(told, string.Concat(looks.Select(look => look.Split(':')).Select(sides => hand.WentBack(sides[0] != ".", sides[0].Trim('.').Length == 0 ? null : string.Intern(sides[0]), sides[1].Split(' ').Select(string.Intern).ToList()))));
        }
    }
}
