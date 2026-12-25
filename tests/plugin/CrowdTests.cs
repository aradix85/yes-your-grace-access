using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class CrowdTests
    {
        private readonly Crowd crowd = new(GameWindow.Rooms.Single(room => room.Title == "BedChamber").Meanings, GameWindow.Words);

        [Fact]
        public void Who_comes_into_the_picture_is_told_once_with_how_they_stand()
        {
            Assert.Equal("", crowd.Tell(Enumerable.Empty<Part>()));
            Assert.Equal("Aurelea, holds up a jug, ready to strike. Bear", crowd.Tell(new[] { Somebody("Aurelea", "AureleaEnd"), Somebody("Bear", "BearIdle") }));
            Assert.Equal("Newborn", crowd.Tell(new[] { Somebody("Bear", "BearIdle"), Somebody("Newborn", "") }));
            Assert.Equal("", crowd.Tell(new[] { Somebody("Aurelea", "AureleaIdle"), Somebody("Newborn", "") }));
        }

        // Nobody could count them as they come past.
        [Fact]
        public void Of_more_who_are_called_the_same_and_stand_alike_one_is_told()
        {
            Assert.Equal("Soldier. Peasant, with a torch. Peasant, with an axe", crowd.Tell(new[] { ("1", "Soldier", "DavernSoldierIdle"), ("2", "Peasant", "ManTorch1Idle"), ("3", "Soldier", "DavernSoldierIdle"), ("4", "Peasant", "WomanAxeIdle"), ("5", "Peasant", "WomanTorchIdle") }
                .Select(one => new Part { Thing = one.Item1, Text = one.Item2, Picture = one.Item3 })));
            Assert.Equal("", crowd.Tell(new[] { new Part { Thing = "6", Text = "Soldier", Picture = "DavernSoldierIdle" } }));
        }

        private static Part Somebody(string name, string picture)
        {
            return new Part { Thing = name, Text = name, Picture = picture };
        }
    }
}
