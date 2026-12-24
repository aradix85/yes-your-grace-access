// When the flower that ends the week is news, by the number of the room, what lies beside it, and whether the room was told.
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class SignsTests
    {
        private const string Open = "nobody waits", Closed = "the week cannot end yet";
        private readonly Signs signs = new();

        [Fact]
        public void A_change_is_news_once_and_how_it_stands_in_a_room_he_comes_into_is_none()
        {
            Assert.Empty(Look(-1, true, Closed));
            Assert.Equal(new[] { Open }, Look(-1, true, Open));
            Assert.Equal(new[] { Closed }, Look(-1, true, Closed));
            Assert.Empty(Look(-2, true, Open));
            Assert.Equal(new[] { Closed }, Look(-2, true, Closed));
        }

        [Fact]
        public void What_changes_before_the_room_was_told_is_no_news_and_what_changes_in_a_scene_waits_for_its_end()
        {
            Look(-2, true, Open);
            Assert.Empty(Look(-1, false, Open));
            Assert.Empty(Look(-1, false, Closed));
            Assert.Empty(Look(-1, true, Closed));
            Assert.Empty(Look(-1, false, Open));
            Assert.Equal(new[] { Open }, Look(-1, true, Open));
        }

        // As above on the castle wall.
        [Fact]
        public void That_nothing_lies_beside_the_room_for_a_while_is_no_change()
        {
            Look(-1, true, Open);
            Assert.Empty(Look(-1, true));
            Assert.Empty(Look(-1, true, Open));
            Look(-1, true);
            Assert.Equal(new[] { Closed }, Look(-1, true, Closed));
        }

        // The game switches the one off and the other on, and for a frame both or none can be there.
        [Fact]
        public void What_stands_there_for_one_frame_is_no_news()
        {
            Look(-1, true, Closed);
            Assert.Empty(signs.Look(-1, Beside(Closed, Open), true));
            Assert.Empty(Look(-1, true, Closed));
        }

        // Some frames in which it stays the same: all that is news in them.
        private string[] Look(int room, bool isTold, params string[] there)
        {
            return Enumerable.Range(0, 5).SelectMany(_ => signs.Look(room, Beside(there), isTold)).ToArray();
        }

        private static List<Window> Beside(params string[] there)
        {
            var root = new Part();
            root.Parts.AddRange(there.Select(name => new Part { Name = name == Open ? "Open" : "Closed" }));
            return new List<Window> { new(root, new Meanings(new[] { "[Beside]", "beside", "comes Open = Open", "comes Closed = Closed" }, "Beside"), new Words(new[] { "Open = " + Open, "Closed = " + Closed, "Abbreviations = Mr." }, _ => "")) };
        }
    }
}
