// The list of a room: on small ones made here, and on all rooms as the game's files hold them.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class RoomTests
    {
        private readonly Room room = Of("ThroneRoom");
        private string stands = "ErykIdle";

        [Fact]
        public void People_come_first_then_things_then_the_ways_out_each_from_left_to_right()
        {
            Part[] found = { Way("Trigger2D Right", 2.7f), Thing("Window", -1), Way("Trigger2D Left", -2.4f), Person("Audry", 2), Thing("Crown", 0.9f), Person("Aurelea", -2) };
            Assert.Equal(new[] { "Aurelea", "Audry", "Window", "Crown", "way out on the left", "way out on the right" }, Read(found).Where(text => text != "you are standing"));
        }

        // As the Gardens, from the door and from the other end.
        [Fact]
        public void What_lies_beside_the_picture_is_not_told_but_that_the_room_goes_on_there_is()
        {
            string[] Seen(float left, float right)
            {
                View view = See(new[] { Person("Cedani", -2.8f), Person("Asalia", -1), Thing("Bench", 1), Thing("DoorsHotspot", 3.4f, "Door") }, new Part(), true);
                (view.Left, view.Right) = (left, right);
                return Of("Gardens").Read(view).Items.Select(item => item.Text + (item.Part.Role == Role.Way ? " to " + item.Part.Left.ToString(CultureInfo.InvariantCulture) : "")).ToArray();
            }

            Assert.Equal(new[] { "Asalia", "Bench", "further left to -2.8", "Door" }, Seen(-2.5f, 3.9f));
            Assert.Equal(new[] { "Cedani", "Asalia", "Bench", "further right to 3.4" }, Seen(-3.9f, 2.5f));
            Assert.Equal(new[] { "Asalia", "Bench", "further left to -2.8", "further right to 3.4" }, Seen(-2.7f, 2.7f));
            Assert.Equal(new[] { "Cedani", "Asalia", "Bench", "Door" }, Seen(-3.9f, 3.9f));
        }

        // Only from there; the throne is what sets him on his feet.
        [Fact]
        public void As_long_as_the_king_sits_a_way_answers_that_he_does()
        {
            string[] States(bool canWalk, string picture)
            {
                View view = See(new[] { Thing("ThroneHotspot", 0, "Throne"), Way("Trigger2D Left", -2) }, new Part { Name = "King Eryk", Picture = picture }, true);
                view.CanWalk = canWalk;
                List<Item> items = room.Read(view).Items;
                Assert.Equal("way out on the left", items[1].Text);
                return items.Select(item => item.Answer(item)).ToArray();
            }

            Assert.Equal(new[] { "", "you are sitting" }, States(false, "ThroneIdle"));
            Assert.Equal(new[] { "", "" }, States(true, "ErykIdle"));
        }

        [Fact]
        public void Several_of_one_name_are_counted_from_the_left()
        {
            Part[] found = { Thing("Swords", 2.3f), Person("Peasant", -1), Thing("Swords", -2.2f), Person("Peasant", 1), Thing("Crown", 0.9f), Person("Peasant", -2) };
            List<Item> items = Read(true, found).Items;
            Assert.Equal(new[] { "Peasant 1", "Peasant 2", "Peasant 3", "Swords 1", "Crown", "Swords 2" }, items.Take(6).Select(item => item.Text));
            Assert.Equal(new[] { found[5], found[1], found[3], found[2], found[4], found[0] }.Select(part => part.Thing), items.Take(6).Select(item => item.Part.Thing));
        }

        [Fact]
        public void The_throne_says_whether_the_king_sits_and_the_advisor_that_there_is_advice()
        {
            Part throne = Thing("ThroneHotspot", 0, "Throne"), audry = Person("Audry", 1);
            Assert.Equal(new[] { "Audry", "Throne, you are standing" }, Read(audry, throne));
            stands = "ThroneIdleNoCrown";
            audry.Parts.Add(new Part { Name = "AdvisorTip" });
            Assert.Equal(new[] { "Audry, has advice", "Throne, you are sitting" }, Read(audry, throne));
        }

        [Fact]
        public void Who_does_not_just_stand_there_says_how_and_that_is_not_their_name()
        {
            Part Peasant(float left, string picture) => new() { Name = "Peasant", Text = "Peasant", Left = left, Role = Role.Person, Picture = picture };
            Part first = Peasant(-1, "ManTorch1Idle"), second = Peasant(1, "WomanAxeIdle"), aurelea = Person("Aurelea", 2);
            aurelea.Picture = "AureleaPregnantIdle";
            first.InLine = 1;
            Assert.Equal(new[] { "Peasant 1, the only one waiting, with a torch", "Peasant 2, with an axe", "Aurelea, with child", "you are standing" }, Read(first, second, aurelea));
            Assert.Equal("Peasant 2", room.NameOf(second.Thing));
        }

        [Fact]
        public void Who_waits_in_the_line_says_so_until_the_king_has_called_them()
        {
            Part peasant = Person("Peasant", -1);
            peasant.InLine = 1;
            Assert.Equal("Peasant, the only one waiting", Read(peasant)[0]);
            peasant.InLine = 0;
            Assert.Equal("Peasant", Read(peasant)[0]);
        }

        // They walk in from the left, and seven of them fill the picture.
        [Fact]
        public void The_line_is_there_as_soon_as_somebody_joins_it_and_only_its_first_is_told_on_coming_in_with_how_many_they_are()
        {
            Part cook = Person("Cook", -4.4f), miller = Person("Miller", -4), general = Person("General", -1), soldier = Person("Soldier", -4.2f);
            (general.InLine, miller.InLine, cook.InLine) = (1, 2, 3);
            View view = See(new[] { cook, miller, general, soldier, Person("Audry", 1), Thing("Crown", 0.9f) }, new Part(), true);
            (view.Left, view.Right) = (-3.2f, 3.2f);
            Window read = room.Read(view);
            Assert.Equal(new[] { "Cook, waiting", "Miller, waiting", "General, first of 3 waiting", "Audry", "Crown", "further left" }, read.Items.Select(item => item.Text));
            Assert.Equal(new[] { "General, first of 3 waiting", "Audry" }, read.Opening.Select(item => item.Text));
            Assert.Equal(new[] { soldier }, read.Beyond);
            Assert.Equal(soldier.Left, read.Items.Last().Part.Left);
            view.Found.Remove(soldier);
            Assert.DoesNotContain("further left", room.Read(view).Items.Select(item => item.Text));
        }

        // As in the Throne Room by the game's own numbers: the one who was called leaves an empty place for a moment.
        [Fact]
        public void The_first_of_the_line_is_who_stands_foremost_in_it_whatever_their_place_is()
        {
            Part cook = Person("Cook", -2), miller = Person("Miller", -1);
            (miller.InLine, cook.InLine) = (2, 3);
            Assert.Equal(new[] { "Cook, waiting", "Miller, first of 2 waiting" }, Read(cook, miller).Take(2));
        }

        // The Gardens have one door, which can lie beside the picture; he walks to it all the same.
        [Fact]
        public void A_key_goes_to_the_way_out_that_is_nearest_to_the_king_and_to_a_door_beside_the_picture()
        {
            string? Goes(Room room, float king, params Part[] found)
            {
                View view = See(found, new Part { Left = king }, true);
                (view.Left, view.Right) = (-3, 3);
                return room.Read(view).For(Key.CastleMap)?.Name;
            }

            Part[] both = { Way("Trigger2D Left", -2.4f), Way("Trigger2D Right", 2.7f), Thing("ThroneHotspot", 0) };
            Assert.Equal(new[] { "Trigger2D Left", "Trigger2D Right" }, new[] { -1f, 1f }.Select(king => Goes(room, king, both)));
            Assert.Equal("DoorsHotspot", Goes(Of("Gardens"), -3, Thing("Bench", 1), Thing("DoorsHotspot", 3.4f, "Door")));
            Assert.Null(Goes(Of("CastleWallDay"), 0, Thing("BottomDoors", 1, "Door")));
        }

        // Who walks about is nearer or farther without another word in the list.
        [Fact]
        public void Which_way_out_is_nearest_goes_by_where_the_king_is_now()
        {
            View At(float king) => See(new[] { Way("Trigger2D Left", -2.4f), Way("Trigger2D Right", 2.7f) }, new Part { Thing = room, Left = king }, true);
            Window left = room.Read(At(-1));
            Assert.Equal(-2.4f, left.For(Key.CastleMap)?.Left);
            Assert.Equal(2.7f, room.Read(At(1)).For(Key.CastleMap)?.Left);
        }

        [Fact]
        public void As_long_as_nothing_changes_it_is_not_put_into_words_again()
        {
            Part audry = Person("Audry", 1);
            Window before = Read(true, audry);
            audry.Left = 2;
            Assert.Same(before, Read(false, audry));
            Assert.False(before.TakesClick);
            audry.Parts.Add(new Part { Name = "AdvisorTip" });
            Assert.NotSame(before, Read(false, audry));
        }

        // The one who was called stands to the right of the others then, and another one walks in on the left.
        [Fact]
        public void Who_speaks_keeps_the_number_of_the_list_as_long_as_the_talk_goes_on_and_no_two_have_the_same()
        {
            Part first = Person("Peasant", -1), second = Person("Peasant", -2), third = Person("Peasant", -2.5f);
            Read(true, first, second);
            Assert.Equal("Peasant 1", room.NameOf(second.Thing));
            second.Left = 1;
            Read(false, first, second, third);
            Assert.Equal(new[] { "Peasant 1", "Peasant 2", "Peasant 3" }, new[] { second, first, third }.Select(peasant => room.NameOf(peasant.Thing)));
            Read(true, first, second, third);
            Assert.Equal("Peasant 3", room.NameOf(second.Thing));
        }

        [Fact]
        public void Who_comes_in_one_after_another_during_a_talk_is_counted_on()
        {
            Part first = Person("Peasant", 1), second = Person("Peasant", -1);
            Read(true, first);
            Assert.Equal("Peasant", room.NameOf(first.Thing));
            Read(false, first, second);
            Assert.Equal("Peasant 2", room.NameOf(second.Thing));
            Assert.Equal("Peasant 1", room.NameOf(first.Thing));
        }

        // As in the script AngryPeasants: all of them come with the scene, and nobody walked through a list with them in it.
        [Fact]
        public void Who_comes_with_a_scene_is_counted_as_they_stand_when_the_first_of_them_speaks()
        {
            Part[] angry = new[] { -2, -1, 1, 2, 2.5f }.Select(left => Person("Peasant", left)).ToArray();
            Read(true, Person("Audry", 0));
            Read(false, angry);
            Assert.Equal("Peasant 4", room.NameOf(angry[3].Thing));
            angry[0].Left = 3;
            Read(false, angry);
            Assert.Equal(new[] { "Peasant 1", "Peasant 2", "Peasant 3", "Peasant 4", "Peasant 5" }, angry.Select(peasant => room.NameOf(peasant.Thing)));
        }

        // Without a throne the list says by itself how the king stands, and that is not what he is called.
        [Fact]
        public void Who_is_not_in_the_picture_has_no_name_from_the_list_and_neither_has_the_king()
        {
            Assert.Null(room.NameOf(new object()));
            Assert.Equal(new[] { "Audry", "you are standing" }, Read(Person("Audry", 0)));
            Assert.Null(room.NameOf(new object()));
            Assert.Null(room.NameOf(room));
        }

        // One from inside the game has a number in it, or a capital in the middle of a word.
        [Fact]
        public void Everybody_and_everything_in_every_room_has_a_name_that_can_be_said()
        {
            Assert.DoesNotContain(GameWindow.Rooms.SelectMany(room => Whole(room).Items.Select(item => room.Title + ": " + item.Text)), said => Regex.IsMatch(said, @": (\W|$|.*([^ \d]\d|\p{Ll}\p{Lu}))"));
        }

        [Fact]
        public void The_ways_out_are_the_doors_and_the_places_without_a_name_and_come_last()
        {
            foreach (GameWindow room in GameWindow.Rooms)
            {
                bool[] isWay = Whole(room).Items.Where(item => item.Part.IsControl).Select(item => item.Part.Text is "" or "Door").ToArray();
                Assert.Equal(isWay.OrderBy(way => way), isWay);
            }

            Assert.Equal(15 + 8, GameWindow.Rooms.Sum(room => Whole(room).Items.Count(item => item.Text.StartsWith("way out", StringComparison.Ordinal) || item.Part.Text == "Door")));
        }

        // The one below is called BottomDoors in the game's files, and he goes up through it.
        [Theory]
        [InlineData("CastleWallIntro")]
        [InlineData("CastleWallDay")]
        [InlineData("CastleWallSiege")]
        public void The_doors_on_the_castle_wall_say_where_they_lead(string scene)
        {
            IEnumerable<Item> doors = Whole(GameWindow.Rooms.Single(room => room.Title == scene)).Items.Where(item => item.Part.Text == "Door");
            Assert.Equal(new[] { "BottomDoors, leads up", "TopDoors, leads down" }, doors.Select(item => item.Part.Name + item.Text.Substring(item.Text.IndexOf(','))).OrderBy(text => text));
        }

        // Each has its own use, and only what is painted on it tells which it is.
        [Fact]
        public void The_three_pots_of_the_ritual_are_told_apart()
        {
            IEnumerable<Item> pots = Whole(GameWindow.Rooms.Single(room => room.Title == "TheRitual")).Items.Where(item => item.Part.Text == "Pot");
            Assert.Equal(new[] { "PotGrown, young woman", "PotOld, elderly woman", "PotYoung, little girl" }, pots.Select(item => item.Part.Name + item.Text.Substring(item.Text.IndexOf(','))).OrderBy(text => text));
        }

        [Fact]
        public void The_rooms_he_walks_in_have_a_name_of_the_game()
        {
            Assert.Equal(new[] { "ThroneRoom Throne Room", "Mountains Mountains", "CastleWallSiege Castle Wall", "TheRitual The Ritual", "Gardens Gardens", "Dungeon Dungeon", "BedChamber Bed Chamber", "CastleWallDay Castle Wall", "CouncilChamber Council Chamber", "CastleWallIntro Castle Wall" },
                GameWindow.Rooms.Where(room => Whole(room).Title.Length > 0).Select(room => room.Title + " " + Whole(room).Title));
        }

        private string[] Read(params Part[] found)
        {
            return Read(true, found).Items.Select(item => item.Text).ToArray();
        }

        // As the game does it, with new parts each time: who reads them changes them.
        private Window Read(bool isFree, params Part[] found)
        {
            return room.Read(See(found.Select(Copy), new Part { Thing = room, Name = "King Eryk", Picture = stands }, isFree));
        }

        private static Part Copy(Part part)
        {
            var copy = new Part { Thing = part.Thing, Name = part.Name, Text = part.Text, Left = part.Left, Role = part.Role, InLine = part.InLine, Picture = part.Picture };
            copy.Words.AddRange(part.Words);
            copy.Parts.AddRange(part.Parts.Select(Copy));
            return copy;
        }

        // Everything at once, as it never is in play, and turned about: the ways out come last in the file.
        private static Window Whole(GameWindow scene)
        {
            Part root = scene.Root;
            root.Parts.ForEach(part => part.Left = -root.Parts.IndexOf(part));
            var talk = new Talk(new Meanings(GameWindow.Lines(Meanings.File), nameof(Talk)), GameWindow.Words);
            foreach (Part person in root.Parts.Where(part => part.Role == Role.Person)) person.Text = talk.Called(person.Name, () => person.Text);
            return Of(scene.Title).Read(See(root.Parts.Where(part => part.IsControl), root.Parts.Last(), true));
        }

        // A picture that shows all of the room.
        private static View See(IEnumerable<Part> found, Part king, bool isFree)
        {
            var view = new View { King = king, Left = float.MinValue, Right = float.MaxValue, TakesClick = isFree, CanWalk = true };
            view.Found.AddRange(found);
            return view;
        }

        private static Room Of(string scene)
        {
            return new Room(GameWindow.Rooms.Single(room => room.Title == scene).Meanings, GameWindow.Words, -1);
        }

        private static Part Person(string name, float left)
        {
            return new Part { Name = name, Text = name, Left = left, Role = Role.Person };
        }

        private static Part Way(string name, float left)
        {
            return new Part { Name = name, Left = left, Role = Role.Way };
        }

        private static Part Thing(string name, float left, string? shown = null)
        {
            return new Part { Name = name, Text = shown ?? name, Left = left, Role = Role.Thing };
        }
    }
}
