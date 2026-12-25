// Whole sequences of frames and keys, with an NVDA that begins some frames after it was given a text and goes on until
// it is told that it is done, or is cut off.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class LayerTests
    {
        private static readonly Words words = new(new[] { "On = on", "Off = off", "Percent = {0} percent", "Typing = typing", "Line = {0}: {1}", "Here = Throne Room", "Sitting = sitting", "InHand = in your hand", "Waiting = waiting", "First = first of {0} waiting", "Alone = alone waiting", "Gone = {0} gone", "Closed = the week goes on", "Opened = nobody waits", "Gold = {0} gold", "FurtherLeft = further left", "FurtherRight = further right", "Keys = Keys", "Close = close", "Abbreviations = Mr." }, number => "");
        private readonly List<string> heard = new();  // what was said, "cut" where something was cut off, and what was pressed
        private readonly Layer layer;
        private bool speaks, waits, holds, isCovered;  // NVDA, a line of a talk, the hand, and what lies beside the room, by a window
        private int begins;  // in so many frames
        private readonly Room throneRoom = new(new Meanings(new[] { "[Room]", "called = Here", "mark King = Throne", "picture Sits = Sitting", "last Exit", "last FurtherLeft", "last FurtherRight", "key Throne = Throne", "key Exit = CastleMap", "key Door = CastleMap" }, nameof(Room)), words, -1);
        private Window? room;
        private bool sits, walks;  // the king
        private string[] line = Array.Empty<string>();  // who waits, the first one first
        private float left, right = 9;  // the edges of the picture

        public LayerTests()
        {
            var nvda = new Nvda(Speak, _ => 0, Cut, () => speaks, 10);
            layer = new Layer(nvda, (part, key) => heard.Add(key + " " + part.Text), GoOn, PutBack, part => part.Role is Role.Loose or Role.Button && !isCovered, () => Of(int.MaxValue, new Part { Text = "Keys", IsTitle = true }, Text("P: calls"), Text("A: archives"), Button("close")));
        }

        [Fact]
        public void A_window_tells_itself_and_Enter_presses_what_was_heard()
        {
            Frames(2, Of(1, Button("New Game"), Button("Options")));
            Frames(1, Of(1, Button("New Game"), Button("Options")), Key.Press);
            Assert.Equal(new[] { "New Game", "cut", "Press New Game" }, heard);
        }

        [Fact]
        public void A_message_that_comes_while_NVDA_speaks_waits_and_Enter_does_not_answer_it_unheard()
        {
            Window news = Of(1, Text("Gold minus 5")), letter = Of(2, Text("Dear king"), Button("Continue"));
            Frames(5, news);
            Frames(100, letter);
            Assert.Equal(new[] { "Gold minus 5" }, heard);
            Frames(1, letter, Key.Press);
            Assert.Equal(new[] { "Gold minus 5", "cut" }, heard);
            Frames(3, letter);
            Assert.Equal("Dear king. Continue", heard.Last());
            Frames(1, letter, Key.Press);
            Assert.Equal("Press Continue", heard.Last());
        }

        [Fact]
        public void A_message_waits_too_as_long_as_NVDA_has_not_begun_with_what_came_before_it()
        {
            var both = new List<Window> { Of(1, Text("Gold minus 5")), Of(2, Text("Dear king"), Button("Continue")) };
            for (int time = 0; time < 100; time++) Frame(both);
            Assert.Equal(new[] { "Gold minus 5" }, heard);
            Done();
            for (int time = 0; time < 100; time++) Frame(both);
            Assert.Equal(new[] { "Gold minus 5", "Dear king. Continue" }, heard);
        }

        [Fact]
        public void A_key_in_the_frame_in_which_a_window_would_tell_itself_presses_nothing()
        {
            Window letter = Of(1, Text("Dear king"), Button("Continue"));
            Frames(1, letter);
            Frames(1, letter, Key.Press);
            Frames(2, letter);
            Assert.Equal(new[] { "cut", "Dear king. Continue" }, heard);
        }

        [Fact]
        public void What_is_seen_keeps_its_place_between_the_lines_and_Enter_passes_over_none_of_it()
        {
            Say("Audry: Archers!");
            layer.Show("The archers draw their bows.");
            layer.Show("");
            Say("King Eryk: For Davern!");
            Frames(3);
            Assert.Equal(new[] { "Audry: Archers!" }, heard);
            Frames(1, Key.Press);
            Frames(3);
            Frames(1, Key.Press);
            Frames(3);
            Assert.Equal(new[] { "Audry: Archers!", "cut", "The archers draw their bows.", "cut", "King Eryk: For Davern!" }, heard);
            Frames(1, Key.Press);
            Assert.Equal(new[] { "on", "cut" }, heard.Skip(5));
        }

        // Each archer draws a bow, which are fifteen steps of the script; the next time they do it is another.
        [Fact]
        public void What_is_seen_again_at_once_is_told_once_until_somebody_spoke_or_the_king_was_free()
        {
            for (int archer = 0; archer < 15; archer++) layer.Show("The archers draw their bows.");
            Say("King Eryk: Again!");
            for (int archer = 0; archer < 15; archer++) layer.Show("The archers draw their bows.");
            for (int time = 0; time < 4; time++)
            {
                Frames(5);
                Done();
            }

            Assert.Equal(new[] { "The archers draw their bows.", "King Eryk: Again!", "The archers draw their bows." }, heard);
            Enter(true, "Audry");
            Frames(9);
            Done();
            Enter(false, "Audry");
            layer.Show("The archers draw their bows.");
            Frames(5);
            Assert.Equal("The archers draw their bows.", heard.Last());
            Assert.Equal(3, heard.Count(text => text == "The archers draw their bows."));
        }

        // Two that say the same are two.
        [Fact]
        public void What_waits_behind_a_line_is_not_taken_away_by_the_Enter_that_goes_on()
        {
            Window Side(int messages) => Of(1, Enumerable.Range(0, messages).Select(at => new Part { Thing = at, Text = "Gold minus 5" }).ToArray());
            Say("Audry: Your Grace.");
            Frames(3, Side(0));
            Frames(5, Side(1));
            Frames(5, Side(2));
            Assert.Equal(new[] { "Audry: Your Grace." }, heard);
            Frames(1, Side(2), Key.Press);
            Say("King Eryk: Yes?");
            Frames(5, Side(2));
            Assert.Equal(new[] { "Audry: Your Grace.", "on", "cut", "King Eryk: Yes?" }, heard);
            for (int time = 0; time < 2; time++)
            {
                Done();
                Frames(5, Side(2));
            }

            Assert.Equal(new[] { "Gold minus 5", "Gold minus 5" }, heard.Skip(4));
        }

        [Fact]
        public void What_waits_is_not_taken_away_by_an_arrow_in_a_list()
        {
            Window side = Of(2, Text("Gold minus 5")), list = Of(1, Button("Send"), Button("Close"));
            Frames(5, list);
            for (int time = 0; time < 5; time++) Frame(new List<Window> { list, side });
            foreach (Key key in new[] { Key.Down, Key.Up }) Frame(new List<Window> { list, side }, key);
            for (int time = 0; time < 5; time++) Frame(new List<Window> { list, side });
            Done();
            Frame(new List<Window> { list, side });
            Assert.Equal(new[] { "Send", "cut", "Close", "cut", "Send", "Gold minus 5" }, heard);
        }

        [Fact]
        public void What_waits_is_not_given_together_with_the_answer_to_a_key()
        {
            Window side = Of(2, Text("Gold minus 5")), list = Of(1, Button("Send"), Button("Close"));
            var both = new List<Window> { list, side };
            Frames(5, list);
            Frame(both);
            Frame(both);
            Done();
            Frame(both, Key.Down);
            Assert.Equal(new[] { "Send", "cut", "Close" }, heard);
            Told(both, "Gold minus 5");
        }

        [Fact]
        public void The_answer_to_a_key_comes_first_then_a_line_then_news_in_the_order_it_came()
        {
            Window Pay(bool isOn) => Of(1, new Part { Thing = "Pay", Text = "Pay", Role = Role.Switch, IsOn = isOn }, Button("Close"));
            Window Side(string text) => Of(2, new Part { Thing = "side", Text = text });
            Window five = Side("Gold minus 5");
            Frames(5, Pay(false));
            Frame(new List<Window> { Pay(false), five }, Key.Press);
            Frame(new List<Window> { Pay(true), five });
            Say("King Eryk: Well.");
            var all = new List<Window> { Pay(true), Side("Gold minus 6") };
            for (int time = 0; time < 10; time++) Frame(all);
            Assert.Equal(new[] { "Pay, off", "cut", "Press Pay", "on" }, heard);
            foreach (string text in new[] { "King Eryk: Well.", "Gold minus 5", "Gold minus 6" }) Told(all, text);
        }

        [Fact]
        public void Before_a_window_that_was_not_told_every_key_cuts_off_one_text_and_presses_nothing()
        {
            Window Side(int messages) => Of(1, Enumerable.Range(1, messages).Select(at => new Part { Thing = at, Text = "message " + at }).ToArray());
            Window list = Of(2, Button("Send"), Button("Close"));
            for (int messages = 1; messages < 4; messages++) Frames(5, Side(messages));
            var both = new List<Window> { Side(3), list };
            foreach (Key key in new[] { Key.Press, Key.Down, Key.Press })
            {
                for (int time = 0; time < 9; time++) Frame(both);
                Frame(both, key);
            }

            for (int time = 0; time < 9; time++) Frame(both);
            Assert.Equal(new[] { "message 1", "cut", "message 2", "cut", "message 3", "cut", "Send" }, heard);
        }

        [Fact]
        public void An_arrow_that_comes_before_a_window_was_told_is_not_carried_out()
        {
            Window list = Of(1, Button("New Game"), Button("Options"));
            Frames(1, list, Key.Down);
            Frames(2, list);
            Assert.Equal(new[] { "cut", "New Game" }, heard);
        }

        // As the credits, of which NVDA is still reading when the button comes.
        [Fact]
        public void The_button_that_comes_after_the_news_of_its_window_is_said_alone_and_never_pressed_unheard()
        {
            Window rolls = Of(1, Text("Developed by")), rolled = Of(1, Text("Developed by"), Text("Thanks"), Button("Continue"));
            Frames(5, rolls);
            Frames(50, rolled);
            Assert.Equal(new[] { "Developed by" }, heard);
            Frames(1, rolled, Key.Press);
            Frames(3, rolled);
            Assert.Equal(new[] { "Developed by", "cut", "Thanks. Continue" }, heard);
            Frames(1, rolled, Key.Press);
            Assert.Equal("Press Continue", heard.Last());
        }

        // The reading in the frame of the key is from before it was pressed.
        [Fact]
        public void What_a_key_brings_a_frame_later_is_waited_for()
        {
            Window before = Of(1, Button("Send"), Button("Close")), after = Of(1, Button("Send"), Button("Close"), Text("Whom?"), Button("General"), Button("Witch"));
            Frames(2, before);
            Done();
            Frames(1, before);
            Frames(1, before, Key.Press);
            Frames(1, before);
            Frames(2, after);
            Assert.Equal(new[] { "Send", "cut", "Press Send", "Whom? General" }, heard);
        }

        [Fact]
        public void The_answer_to_a_key_comes_before_the_news_it_brings()
        {
            Window Pay(bool isOn) => Of(1, new Part { Thing = "Pay", Text = "Pay", Role = Role.Switch, IsOn = isOn }, Button("Close"));
            Window side = Of(2, Text("Gold minus 5"));
            Frames(2, Pay(false));
            Frames(1, Pay(false), Key.Press);
            var both = new List<Window> { side, Pay(true) };
            for (int time = 0; time < 10; time++) Frame(both);
            Assert.Equal(new[] { "Pay, off", "cut", "Press Pay", "on" }, heard);
            Done();
            Frame(both);
            Assert.Equal("Gold minus 5", heard.Last());
        }

        [Fact]
        public void A_window_of_which_the_text_was_news_does_not_say_it_again_when_there_is_something_to_choose()
        {
            Frames(2, Of(1, Text("Go on?")));
            Done();
            Frames(20, Of(1, Text("Go on?"), Button("Yes"), Button("No")));
            Assert.Equal(new[] { "Go on?" }, heard);
            Frames(1, Of(1, Text("Go on?"), Button("Yes"), Button("No")), Key.Down);
            Assert.Equal("Yes", heard.Last());
        }

        [Fact]
        public void Left_and_right_change_what_was_heard_when_it_has_a_value_and_are_silent_on_the_rest()
        {
            Window Options(float share) => Of(1, new Part { Thing = "Music", Text = "Music", Role = Role.Slider, Share = share }, Button("Back"));
            Frames(1, Options(0.5f), Key.More);
            Frames(2, Options(0.5f));
            Frames(1, Options(0.5f), Key.More);
            Frames(3, Options(0.6f));
            Frames(1, Options(0.6f), Key.Less);
            Frames(3, Options(0.5f));
            Assert.Equal(new[] { "cut", "Music, 50 percent", "cut", "More Music", "60 percent", "cut", "Less Music", "50 percent" }, heard);
            Frames(1, Options(0.5f), Key.Down);
            heard.Clear();
            Frames(1, Options(0.5f), Key.More);
            Frames(1, Options(0.5f), Key.Less);
            Frames(3, Options(0.5f));
            Assert.Empty(heard);
        }

        [Theory]
        [InlineData(Key.More)]
        [InlineData(Key.Less)]
        public void Left_and_right_say_what_was_not_heard_and_change_nothing(object key)
        {
            Window Options(float share) => Of(1, new Part { Thing = "Music", Text = "Music", Role = Role.Slider, Share = share }, Button("Back"));
            Frames(2, Options(0.5f));
            Frames(1, Options(0.7f), (Key)key);
            Assert.Equal(new[] { "Music, 50 percent", "cut", "Music, 70 percent" }, heard);
        }

        // The engine lets go of the field at Enter before the layer sees that key.
        [Fact]
        public void While_one_types_no_key_does_anything_and_the_Enter_that_ends_it_does_not_press_again()
        {
            BeginToType();
            foreach (Key key in new[] { Key.Up, Key.Down, Key.First, Key.Last, Key.Less, Key.More }) Frames(1, Tasks(true), key);
            Assert.Empty(heard);
            Frames(1, Tasks(false), Key.Press);
            Frames(20, Tasks(false));
            Done();
            Frames(20, Tasks(false));
            Assert.Equal(new[] { "feed the cat" }, heard);
        }

        [Fact]
        public void A_key_that_comes_before_the_typed_text_was_said_is_answered_with_that_text_once()
        {
            BeginToType();
            speaks = true;
            Frames(1, Tasks(false), Key.Press);
            Frames(5, Tasks(false));
            Frames(1, Tasks(false), Key.Down);
            Frames(5, Tasks(false));
            Done();
            Frames(20, Tasks(false));
            Assert.Equal(new[] { "cut", "feed the cat" }, heard);
        }

        [Fact]
        public void The_Enter_that_ends_the_typing_does_not_answer_a_message_that_came_over_it()
        {
            BeginToType();
            Window letter = Of(2, Text("Dear king"), Button("Continue"));
            for (int time = 0; time < 20; time++) Frame(new List<Window> { Tasks(true), letter });
            foreach (Key key in new[] { Key.Down, Key.Press }) Frame(new List<Window> { Tasks(true), letter }, key);
            Frame(new List<Window> { Tasks(false), letter }, Key.Press);
            Assert.Equal(new[] { "Dear king. Continue" }, heard);
            Frame(new List<Window> { Tasks(false), letter }, Key.Press);
            Assert.Equal("Press Continue", heard.Last());
        }

        [Fact]
        public void What_has_gone_meanwhile_is_not_pressed()
        {
            Frames(2, Of(1, Button("Miller"), Button("Throne")));
            Frames(1, Of(1, Button("Throne")), Key.Press);
            Assert.Equal(new[] { "Miller", "cut", "Throne" }, heard);
        }

        [Fact]
        public void When_nothing_takes_a_click_no_key_does_anything()
        {
            Window scene = Of(1, Button("New Game"), Button("Options"));
            Frames(2, scene);
            scene.TakesClick = false;
            foreach (Key key in new[] { Key.Press, Key.Down, Key.First }) Frames(1, scene, key);
            Assert.Equal(new[] { "New Game" }, heard);
        }

        [Fact]
        public void A_line_of_a_talk_is_said_once_and_Enter_goes_on_from_it_at_any_moment()
        {
            Say("Audry: Your Grace.");
            Frames(3);
            Assert.Equal(new[] { "Audry: Your Grace." }, heard);
            Frames(1, Key.Press);
            Assert.Equal(new[] { "Audry: Your Grace.", "on", "cut" }, heard);
            Frames(3, Key.Press);
            Say("King Eryk: Yes?");
            Frames(3);
            Assert.Equal(new[] { "Audry: Your Grace.", "on", "cut", "King Eryk: Yes?" }, heard);
        }

        [Fact]
        public void An_Enter_in_the_frame_in_which_a_line_comes_does_not_go_on()
        {
            Say("Audry: Your Grace.");
            Frames(1, Key.Press);
            Frames(1);
            Assert.Equal(new[] { "cut", "Audry: Your Grace." }, heard);
        }

        [Fact]
        public void Other_keys_do_not_go_on()
        {
            Say("Audry: Your Grace.");
            Frames(3);
            foreach (Key key in Enum.GetValues(typeof(Key)).Cast<Key>().Where(key => key is not (Key.Press or Key.Help))) Frames(1, key);
            Assert.Equal(new[] { "Audry: Your Grace." }, heard);
        }

        [Fact]
        public void An_Enter_that_comes_before_a_line_was_said_does_not_pass_it_over()
        {
            Frames(5, Of(1, Text("Gold minus 5")));
            Say("Audry: Your Grace.");
            Frames(100);
            Assert.Equal(new[] { "Gold minus 5" }, heard);
            Frames(1, Key.Press);
            Frames(3);
            Assert.Equal(new[] { "Gold minus 5", "cut", "Audry: Your Grace." }, heard);
            Say("a peasant: Bread!");
            Frames(3);
            Frames(1, Key.Press);
            Frames(3);
            Assert.Equal(new[] { "cut", "a peasant: Bread!" }, heard.Skip(3));
            Frames(1, Key.Press);
            Assert.Equal(new[] { "on", "cut" }, heard.Skip(5));
        }

        [Fact]
        public void A_message_after_a_line_waits_for_an_Enter_of_its_own()
        {
            Window letter = Of(1, Text("Dear king"), Button("Continue"));
            Say("Audry: A letter.");
            Frames(3);
            Frames(1, Key.Press);
            Frames(1, letter, Key.Press);
            Frames(3, letter);
            Assert.Equal(new[] { "Audry: A letter.", "on", "cut", "cut", "Dear king. Continue" }, heard);
            waits = true;
            Frames(1, letter, Key.Press);
            Assert.Equal("Press Continue", heard.Last());
        }

        [Theory]
        [InlineData("Soup.", "Bread.")]
        [InlineData("Soup.")]
        public void The_Enter_that_goes_on_never_answers_and_Down_goes_to_the_first_answer(params string[] choices)
        {
            var talk = new Talk(new Meanings(Array.Empty<string>(), ""), words);
            Say(talk.Line("Cook", "Soup. Or bread?", false));
            var shown = new Part();
            shown.Parts.AddRange(choices.Select(Button));
            talk.StandAbove(shown);
            Window answers = Whole(1, shown);
            Frames(3);
            Frames(1, Key.Press);
            for (int time = 0; time < 100; time++)
            {
                Frames(1, answers, Key.Press);
                Frames(1, answers);
            }

            Assert.Equal(new[] { "Cook: Soup. Or bread?", "on" }, heard.Where(one => one != "cut").Take(2));
            Assert.Equal("Cook: Soup. Or bread?", heard.Last());
            Assert.DoesNotContain(heard, one => one.StartsWith(nameof(Key.Press), StringComparison.Ordinal));
            heard.Clear();
            Frames(1, answers, Key.Down);
            Frames(1, answers, Key.Press);
            Assert.Equal(new[] { "cut", "Soup.", "cut", "Press Soup." }, heard);
        }

        [Fact]
        public void A_line_in_front_of_which_a_list_lies_is_news_and_the_keys_are_for_the_list()
        {
            Window list = Of(1, Button("Send"), Button("Close"));
            Frames(5, list);
            Say("King Eryk: Not now.");
            Frames(1, list, Key.Down);
            Frames(5, list);
            Assert.Equal(new[] { "Send", "cut", "Close" }, heard);
            Done();
            Frames(1, list);
            Assert.Equal("King Eryk: Not now.", heard.Last());
            Frames(1, list, Key.Press);
            Assert.Equal("Press Close", heard.Last());
        }

        // Nothing takes a click in a scene, also when somebody was typing as it began.
        [Fact]
        public void The_Enter_that_ends_the_typing_does_not_go_on_with_a_talk()
        {
            Window types = Tasks(true), typed = Tasks(false);
            types.TakesClick = typed.TakesClick = false;
            Say("Audry: Your Grace.");
            Frames(3, types);
            Frames(1, typed, Key.Press);
            Assert.DoesNotContain("on", heard);
            Frames(1, typed, Key.Press);
            Assert.Contains("on", heard);
        }

        [Fact]
        public void Coming_into_a_room_tells_its_name_once_the_king_is_free_and_the_arrows_go_through_it()
        {
            Enter(false, "Audry", "Throne");
            Frames(5);
            Assert.Empty(heard);
            Enter(true, "Audry", "Throne");
            Frames(5);
            Assert.Equal(new[] { "Throne Room. Audry" }, heard);
            foreach (Key key in new[] { Key.Down, Key.Down, Key.Press }) Frames(1, key);
            Assert.Equal(new[] { "cut", "Throne", "cut", "Press Throne" }, heard.Skip(1));
        }

        // The one who was called comes forward and goes, and somebody else came in meanwhile: that was not brought by the key.
        [Fact]
        public void After_a_talk_one_stands_on_who_was_called_or_on_who_stands_there_now()
        {
            Enter(true, "Peasant", "Cook", "Throne");
            Frames(5);
            foreach (Key key in new[] { Key.Down, Key.Down, Key.Press }) Frames(1, key);
            Assert.Equal("Press Cook", heard.Last());
            Enter(false, "Peasant", "Cook", "Throne");
            Frames(3);
            Enter(false, "Miller", "Peasant", "Throne");
            Frames(3);
            Enter(true, "Miller", "Peasant", "Throne");
            heard.Clear();
            Frames(20);
            Assert.Equal(new[] { "Cook gone. Miller. Throne" }, heard);

            Frames(1, Key.Up);
            Frames(1, Key.Up);
            Assert.Equal("Miller", heard.Last());
            Enter(true, "Peasant", "Throne");
            Told(new List<Window>(), "Miller gone");
            Frames(1, Key.Down);
            Assert.Equal("Peasant", heard.Last());
        }

        // They are counted anew as one of them goes, and two countings in one sentence contradict each other.
        [Fact]
        public void Of_several_with_one_name_the_one_who_leaves_is_told_without_a_number()
        {
            Part Archer(int number) => new() { Thing = number, Text = "Archer", Left = number, Role = Role.Person };
            void Stand(params int[] numbers)
            {
                var view = new View { King = new Part { Thing = this, Name = "King" }, Left = left, Right = right, TakesClick = true, CanWalk = true };
                view.Found.AddRange(numbers.Select(Archer));
                room = throneRoom.Read(view);
            }

            Stand(1, 2, 3);
            Frames(5);
            Frames(1, Key.Down);
            Assert.Equal("Archer 1", heard.Last());
            Stand(2, 3);
            Told(new List<Window>(), "Archer gone");
            Frames(1, Key.Down);
            Assert.Equal("Archer 1", heard.Last());
        }

        // As a unit in the battle that is sent out: it passes the others on its way, while the player cannot go through the list.
        [Fact]
        public void When_who_was_used_walks_off_past_the_others_one_stands_on_who_came_after_them_in_the_list_as_it_was()
        {
            Enter(true, "Archer", "Cook", "Miller", "Throne");
            Frames(5);
            foreach (Key key in new[] { Key.Down, Key.Press }) Frames(1, key);
            Assert.Equal("Press Archer", heard.Last());
            foreach (string[] around in new[] { new[] { "Archer", "Cook", "Miller", "Throne" }, new[] { "Cook", "Archer", "Miller", "Throne" }, new[] { "Cook", "Miller", "Archer", "Throne" } })
            {
                Enter(false, around);
                Frames(3);
            }

            Enter(true, "Cook", "Miller", "Throne");
            Done();
            heard.Clear();
            Frames(20);
            Assert.Equal(new[] { "Archer gone. Cook" }, heard);
        }

        [Fact]
        public void A_window_over_the_room_goes_before_it_and_the_place_in_the_room_is_kept()
        {
            Enter(true, "Audry", "Throne");
            Frames(5);
            Frames(1, Key.Down);
            Frames(5);
            Done();
            Window map = Of(1, Button("Gardens"), Button("Close"));
            Frames(5, map);
            Assert.Equal("Gardens", heard.Last());
            Done();
            heard.Clear();
            Frames(20);
            Assert.Equal(new[] { "Throne" }, heard);
            Frames(1, Key.Press);
            Assert.Equal("Press Throne", heard.Last());
        }

        // Without that it would be silent after the last line, and nobody would know that the king is free again.
        [Theory]
        [InlineData(false, false, "Audry")]
        [InlineData(true, false, "Audry")]
        [InlineData(true, true, "cut", "Audry")]
        public void After_a_talk_with_somebody_who_stays_their_name_is_said_once_and_no_Enter_before_that_calls_them_again(bool withAnswers, bool tooEarly, params string[] said)
        {
            Enter(true, "Audry", "Throne");
            Frames(5);
            Frames(1, Key.Press);
            Enter(false, "Audry", "Throne");
            Say("Audry: Your Grace.");
            Frames(5);
            if (withAnswers) Frames(5, Of(1, new[] { Text("Your Grace.") }.Concat(new[] { "Yes.", "No." }.Select(Button)).ToArray()));
            Frames(5);
            Enter(true, "Audry", "Throne");
            heard.Clear();
            if (tooEarly) Frames(1, Key.Press);
            else Done();
            Frames(20);
            Done();
            Frames(20);
            Assert.Equal(said, heard);
            Frames(1, Key.Press);
            Assert.Equal("Press Audry", heard.Last());
        }

        [Fact]
        public void As_long_as_the_king_walks_to_what_he_was_sent_to_nothing_is_said()
        {
            Enter(true, "Dusty", "Throne");
            Frames(5);
            Frames(1, Key.Press);
            heard.Clear();
            Frames(50);
            Assert.Empty(heard);
            Enter(false, "Dusty", "Throne");
            Frames(5);
            Enter(true, "Dusty", "Throne");
            Frames(20);
            Assert.Equal(new[] { "Dusty" }, heard);
        }

        [Fact]
        public void What_a_key_changed_in_a_room_is_said_without_the_name()
        {
            Enter(true, "Throne");
            Frames(5);
            foreach (Key key in new[] { Key.Press, Key.Press }) Frames(1, key);
            Assert.Equal(new[] { "Throne Room", "cut", "Throne", "cut", "Press Throne" }, heard);
            Enter(false, "Throne");
            Frames(5);
            Enter(true, "Throne", "Audry");
            sits = true;
            Enter(true, "Throne", "Audry");
            heard.Clear();
            Frames(20);
            Assert.Equal(new[] { "sitting. Audry" }, heard);
        }

        [Fact]
        public void A_free_frame_between_two_scenes_says_nothing()
        {
            Enter(true, "Audry", "Throne");
            Frames(5);
            Enter(false, "Audry", "Throne");
            Frames(5);
            Done();
            heard.Clear();
            Enter(true, "Audry", "Throne");
            Frames(1);
            Enter(false, "Audry", "Throne");
            Frames(20);
            Assert.Empty(heard);
        }

        [Fact]
        public void Tab_goes_to_what_lies_beside_the_room_and_back_and_says_where_one_stands_there()
        {
            var beside = new List<Window> { Beside(1, Text("Week: 1"), Button("ARCHIVES")), Beside(2, Button("tasks")) };
            Enter(true, "Audry", "Throne");
            for (int time = 0; time < 5; time++) Frame(beside);
            foreach (Key key in new[] { Key.Down, Key.Aside, Key.Down, Key.Aside, Key.Aside, Key.Aside, Key.Press }) Frame(beside, key);
            Assert.Equal(new[] { "Throne", "Week: 1", "ARCHIVES", "tasks", "Throne", "ARCHIVES", "Press ARCHIVES" }, heard.Skip(1).Where(one => one != "cut"));
            Done();
            heard.Clear();
            for (int time = 0; time < 50; time++) Frame(beside);
            Assert.Empty(heard);
        }

        // As the Archives do, that open from there in a scene of their own.
        [Fact]
        public void When_a_window_that_was_opened_beside_the_room_closes_one_hears_that_one_is_back_there()
        {
            Window panel = Beside(1, Text("Week: 1"), Button("ARCHIVES")), behind = Beside(1, Text("Week: 1"), Button("ARCHIVES"));
            behind.TakesClick = false;
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            foreach (Key key in new[] { Key.Aside, Key.Down, Key.Press }) Frames(1, panel, key);
            Enter(false, "Audry", "Throne");
            Frames(5, behind);
            Enter(true, "Audry", "Throne");
            var both = new List<Window> { panel, Of(2, Button("Close")) };
            for (int time = 0; time < 5; time++) Frame(both);
            Assert.Equal("Close", heard.Last());
            heard.Clear();
            Frame(both, Key.Aside);
            Assert.Empty(heard);
            Done();
            Frames(20, panel);
            Assert.Equal(new[] { "ARCHIVES" }, heard);
        }

        // The game lets it be clicked in the frames before the answers are there and after they have gone.
        [Fact]
        public void What_lies_beside_the_room_says_nothing_and_takes_no_key_as_long_as_the_king_is_not_free()
        {
            Window panel = Beside(1, Text("Week: 1"), Button("Crown"));
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            foreach (Key key in new[] { Key.Aside, Key.Down }) Frames(1, panel, key);
            Done();
            heard.Clear();
            Enter(false, "Audry", "Throne");
            Frames(20, panel);
            foreach (Key key in new[] { Key.Press, Key.Down, Key.Aside }) Frames(1, panel, key);
            Assert.Empty(heard);
            Enter(true, "Audry", "Throne");
            Frames(20, panel);
            Assert.Equal(new[] { "Crown" }, heard);
        }

        [Fact]
        public void Tab_does_nothing_in_a_scene_or_without_anything_beside_the_room_and_only_cuts_off_before_the_room_was_told()
        {
            Window panel = Beside(1, Text("Week: 1"), Button("ARCHIVES")), behind = Beside(1, Button("ARCHIVES"));
            behind.TakesClick = false;
            Enter(false, "Audry", "Throne");
            Frames(5, behind, Key.Aside);
            Assert.Empty(heard);
            Enter(true, "Audry", "Throne");
            Frames(1, panel, Key.Aside);
            Frames(5, panel);
            Assert.Equal(new[] { "cut", "Throne Room. Audry" }, heard);
            heard.Clear();
            Frames(5, Key.Aside);
            Assert.Empty(heard);
        }

        [Fact]
        public void What_waits_comes_after_the_answer_to_Tab()
        {
            Window side = Of(2, Text("Gold minus 5")), panel = Beside(1, Text("Week: 1"), Button("ARCHIVES"));
            var both = new List<Window> { panel, side };
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            for (int time = 0; time < 5; time++) Frame(both);
            Frame(both, Key.Aside);
            Assert.Equal(new[] { "Throne Room. Audry", "cut", "Week: 1" }, heard);
            Told(both, "Gold minus 5");
        }

        // A scene that began from there can seat him.
        [Fact]
        public void What_changed_in_the_room_while_one_was_beside_it_comes_after_the_answer_to_Tab()
        {
            Window panel = Beside(1, Text("Week: 1"), Button("Crown"));
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            Frames(1, panel, Key.Aside);
            sits = true;
            Enter(true, "Audry", "Throne");
            Frames(20, panel);
            Done();
            Frames(1, panel, Key.Aside);
            Assert.Equal("Audry", heard.Last());
            Told(new List<Window> { panel }, "Throne, sitting");
        }

        // Told by Tab too, it would be heard twice.
        [Theory]
        [InlineData(Key.Aside)]
        [InlineData(Key.Aside, Key.Aside)]
        public void A_number_that_changes_beside_the_room_in_silence_is_news_wherever_one_stands_and_told_once(params object[] keys)
        {
            Window Panel(int gold) => Beside(1, Text("Week: 1"), Gold("gold", gold, Role.Loose), Button("ARCHIVES"));
            Window before = Panel(20), after = Panel(15);
            Enter(true, "Audry", "Throne");
            Frames(5, before);
            foreach (object key in keys) Frames(1, before, (Key)key);
            Told(new List<Window> { after }, "15 gold");
            Frames(1, after, Key.Aside);
            Done();
            heard.Clear();
            Frames(20, after);
            Assert.Empty(heard);
        }

        [Fact]
        public void A_change_beside_the_room_of_which_a_message_told_is_not_said_again_by_what_was_used_there()
        {
            Window Panel(int gold) => Beside(1, Carried("Medicine"), Gold("gold", gold, Role.Loose), Button("ARCHIVES"));
            Window before = Panel(20), after = Panel(15), behind = Panel(15);
            behind.TakesClick = false;
            Window side = Of(2, Gold("message", -5, Role.Row));
            Enter(true, "Audry", "Throne");
            Frames(5, before);
            foreach (Key key in new[] { Key.Aside, Key.Press }) Frames(1, before, key);
            Assert.Equal("Press Medicine", heard.Last());
            Enter(false, "Audry", "Throne");
            for (int time = 0; time < 5; time++) Frame(new List<Window> { behind, side });
            Assert.Equal("-5 gold", heard.Last());
            Enter(true, "Audry", "Throne");
            Told(new List<Window> { after, side }, "Medicine");
        }

        [Fact]
        public void What_changed_in_silence_waits_until_no_scene_and_no_window_goes_before_the_room()
        {
            Window Panel(int gold) => Beside(1, Text("Week: 1"), Gold("gold", gold, Role.Loose), Button("ARCHIVES"));
            Window before = Panel(20), after = Panel(15);
            Enter(true, "Audry", "Throne");
            Frames(5, before);
            Frames(1, before, Key.Press);
            Enter(false, "Audry", "Throne");
            heard.Clear();
            Frames(20, after);
            Assert.Empty(heard);
            var both = new List<Window> { after, Of(2, Button("Gardens"), Button("Close")) };
            Enter(true, "Audry", "Throne");
            for (int time = 0; time < 5; time++) Frame(both);
            Assert.Equal(new[] { "Gardens" }, heard);
            Told(new List<Window> { after }, "15 gold");
            Told(new List<Window> { after }, "Audry");
        }

        [Fact]
        public void What_changed_in_silence_during_a_talk_comes_after_where_one_stands()
        {
            Window Panel(int gold) => Beside(1, Text("Week: 1"), Gold("gold", gold, Role.Loose), Button("ARCHIVES"));
            Window before = Panel(20), after = Panel(15);
            Enter(true, "Audry", "Throne");
            Frames(5, before);
            Frames(1, before, Key.Press);
            Enter(false, "Audry", "Throne");
            Frames(20, after);
            Enter(true, "Audry", "Throne");
            heard.Clear();
            Frames(5, after);
            Assert.Equal(new[] { "Audry" }, heard);
            Told(new List<Window> { after }, "15 gold");
        }

        // With one button left between its numbers it is no message, which Enter would answer from any of them.
        [Fact]
        public void What_lies_beside_the_room_is_no_message()
        {
            Window panel = Beside(1, Text("Week: 1"), Button("OPTIONS"));
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            foreach (Key key in new[] { Key.Aside, Key.Press, Key.Down, Key.Press }) Frames(1, panel, key);
            Assert.Equal(new[] { "Week: 1", "OPTIONS", "Press OPTIONS" }, heard.Skip(1).Where(one => one != "cut"));
        }

        // Escape opens the menu of the game as well.
        [Fact]
        public void A_task_given_up_with_Escape_is_where_one_stands_when_the_menu_is_closed_again()
        {
            Window Task(bool types) => Beside(1, Button("tasks"), new Part { Thing = "field", Text = types ? "" : "Enter text...", Role = Role.Field, IsOn = types }, Button("delete"));
            Enter(true, "Audry", "Throne");
            Frames(5, Task(false));
            foreach (Key key in new[] { Key.Aside, Key.Down, Key.Press }) Frames(1, Task(false), key);
            Frames(3, Task(true));
            Assert.Equal("typing", heard.Last());
            Done();
            var menu = new List<Window> { Task(false), Of(2, Button("Resume"), Button("Save")) };
            for (int time = 0; time < 20; time++) Frame(menu);
            Assert.Equal("Resume", heard.Last());
            Done();
            Frames(20, Task(false));
            Assert.Equal("Enter text...", heard.Last());
            Frames(1, Task(false), Key.Press);
            Assert.Equal("Press Enter text...", heard.Last());
        }

        // The arrows go on meanwhile, and so does Tab; who came into the picture in between is not told before he is there.
        [Theory]
        [InlineData(null, "Audry. Cook")]
        [InlineData(Key.Last, "Audry. Cook")]
        [InlineData(Key.Aside, "Exit", "Audry. Cook")]
        public void Who_walks_further_into_a_room_hears_on_arrival_what_came_into_the_picture(object? meanwhile, params string[] said)
        {
            var beside = new List<Window> { Beside(1, Text("Week: 1"), Button("ARCHIVES")) };
            void Go(int times, int edge, bool isWalking, Key? key = null)
            {
                (left, walks) = (edge, isWalking);
                Enter(true, "Audry", "Cook", "Miller", "Throne", "Exit");
                for (int time = 0; time < times; time++) Frame(beside, key);
            }

            Go(5, 2, false);
            foreach (Key key in new[] { Key.First, Key.Down, Key.Down, Key.Press }) Go(1, 2, false, key);
            Assert.Equal(new[] { "Throne", "further left", "Press " }, heard.Where(one => one != "cut").Skip(2));
            Go(5, 2, true);
            Go(5, 1, true);
            if (meanwhile is Key pressed) Go(1, 1, true, pressed);
            Go(5, 0, true);
            Done();
            heard.Clear();
            Go(50, 0, true);
            Assert.Empty(heard);
            Go(50, 0, false);
            if (meanwhile is Key.Aside) Go(1, 0, false, Key.Aside);
            Done();
            Go(50, 0, false);
            Assert.Equal(said, heard.Where(one => one != "cut"));
        }

        // As the Gardens on the way back to the door.
        [Fact]
        public void That_the_room_goes_on_where_he_came_from_is_not_told_on_arrival_and_one_stands_on_what_is()
        {
            right = 2;
            Enter(true, "Audry", "Cook", "Miller", "Throne");
            Frames(5);
            foreach (Key key in new[] { Key.Last, Key.Press }) Frames(1, key);
            Assert.Equal("Press ", heard.Last());
            walks = true;
            Enter(true, "Audry", "Cook", "Miller", "Throne");
            Frames(5);
            (left, right) = (1, 3);
            Enter(true, "Audry", "Cook", "Miller", "Throne");
            Frames(5);
            walks = false;
            heard.Clear();
            Enter(true, "Audry", "Cook", "Miller", "Throne");
            Frames(20);
            Assert.Equal(new[] { "Throne" }, heard);
            Frames(1, Key.Press);
            Assert.Equal("Press Throne", heard.Last());
        }

        [Fact]
        public void Who_sends_him_elsewhere_on_the_way_still_hears_what_came_into_the_picture()
        {
            string[] all = { "Throne", "Cook", "Miller", "Audry" };
            left = 2;
            Enter(true, all);
            Frames(5);
            foreach (Key key in new[] { Key.Last, Key.Press }) Frames(1, key);
            walks = true;
            Enter(true, all);
            Frames(5);
            foreach (Key key in new[] { Key.First, Key.Down, Key.Press }) Frames(1, key);
            Assert.Equal("Press Audry", heard.Last());
            heard.Clear();
            (left, walks) = (0, false);
            Enter(true, all);
            Frames(50);
            Assert.Equal(new[] { "Cook. Throne" }, heard);
            Frames(1, Key.Press);
            Assert.Equal("Press Audry", heard.Last());
        }

        // Most of those were there all along, and only now take a click.
        [Fact]
        public void A_thing_that_comes_is_not_said_also_when_he_walked_out_of_the_room_before()
        {
            Enter(true, "Audry", "Exit");
            Frames(5);
            foreach (Key key in new[] { Key.Last, Key.Press }) Frames(1, key);
            Frames(5);
            heard.Clear();
            Enter(true, "Audry", "Throne", "Exit");
            Frames(20);
            Assert.Empty(heard);
        }

        // Neither in the window in which it was chosen, nor in the one under it.
        [Fact]
        public void Another_language_changes_nothing_but_what_was_pressed()
        {
            var menu = new List<Window> { Of(1, Called("play", "New Game"), Called("quit", "Quit")) };
            List<Window> With(params Part[] options) => menu.Concat(new[] { Of(2, options) }).ToList();
            Frames(20, menu[0]);
            Done();
            for (int time = 0; time < 20; time++) Frame(With(Called("size", "Resolution"), Called("language", "Language: English"), Called("back", "Back")));
            Frame(With(Called("size", "Resolution"), Called("language", "Language: English"), Called("back", "Back")), Key.Down);
            Done();
            heard.Clear();
            Frame(With(Called("size", "Resolution"), Called("language", "Language: English"), Called("back", "Back")), Key.Press);
            layer.Translate();
            menu = new List<Window> { Of(1, Called("play", "Neues Spiel"), Called("quit", "Spiel verlassen")) };
            for (int time = 0; time < 20; time++) Frame(With(Called("size", "Auflösung"), Called("language", "Sprache: Deutsch"), Called("back", "Zurück")));
            Assert.Equal(new[] { "cut", "Press Language: English", "Sprache: Deutsch" }, heard);
            Done();
            for (int time = 0; time < 20; time++) Frame(menu);
            Assert.Equal("Sprache: Deutsch", heard.Last());
            menu = new List<Window> { Of(1, Called("play", "Neues Spiel"), Called("quit", "Spiel verlassen"), Text("V2")) };
            for (int time = 0; time < 20; time++) Frame(menu);
            Assert.Equal("V2", heard.Last());
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void In_a_room_that_is_back_in_another_language_one_hears_only_where_one_stands(bool isOnHisWay)
        {
            void See(params string[] names)
            {
                var view = new View { Right = 9, TakesClick = true, IsWalking = walks };
                view.Found.AddRange(names.Select((name, at) => new Part { Thing = at, Text = name, Left = at, Role = Role.Person }));
                room = throneRoom.Read(view);
            }

            See("Peasant", "Cook");
            Frames(5);
            Frames(5, Of(1, Button("Language"), Button("Back")));
            Done();
            heard.Clear();
            layer.Translate();
            walks = isOnHisWay;
            See("Bauer", "Koch");
            Frames(20);
            Done();
            walks = false;
            See("Bauer", "Koch");
            Frames(20);
            Assert.Equal(new[] { "Bauer" }, heard);
            Done();
            See("Bauer", "Koch", "Audry");
            Frames(20);
            Assert.Equal(new[] { "Bauer", "Audry" }, heard);
        }

        [Fact]
        public void Of_a_window_in_which_everything_changed_by_itself_the_next_key_says_what_stands_there_now()
        {
            Frames(5, Of(1, Button("Send"), Button("Close")));
            Done();
            heard.Clear();
            Window other = Of(1, Button("Pay"), Button("Leave"));
            Frames(20, other);
            Assert.Empty(heard);
            Frames(1, other, Key.Press);
            Assert.Equal(new[] { "cut", "Pay" }, heard);
        }

        [Fact]
        public void Who_comes_in_as_he_begins_to_walk_was_not_brought_by_that()
        {
            Enter(true, "Audry", "Exit");
            Frames(5);
            foreach (Key key in new[] { Key.Last, Key.Press }) Frames(1, key);
            heard.Clear();
            Enter(true, "Miller", "Soldier", "Audry", "Exit");
            Frames(5);
            Assert.Equal(new[] { "Miller. Soldier" }, heard);
            Frames(1, Key.First);
            Assert.Equal("Miller", heard.Last());
            Enter(true, "Soldier", "Audry", "Exit");
            Told(new List<Window>(), "Miller gone");
            Frames(1, Key.Up);
            Assert.Equal("Soldier", heard.Last());
        }

        [Fact]
        public void On_coming_in_the_line_is_told_as_one_and_one_stands_on_its_first()
        {
            line = new[] { "Miller", "Cook", "Peasant" };
            Enter(true, "Peasant", "Cook", "Miller", "Audry", "Throne");
            Frames(5);
            foreach (Key key in new[] { Key.Press, Key.Down, Key.Up, Key.Up, Key.Press }) Frames(1, key);
            Assert.Equal(new[] { "Throne Room. Miller, first of 3 waiting. Audry", "Miller, first of 3 waiting", "Audry", "Miller, first of 3 waiting", "Cook, waiting", "Press Cook" }, heard.Where(one => one != "cut"));
        }

        // The one who was called came forward, past the advisor, and has left; the last one says that nobody waits behind them.
        [Theory]
        [InlineData("Miller gone. Cook, first of 2 waiting. Audry", "Miller", "Cook", "Peasant")]
        [InlineData("Miller gone. Cook, alone waiting. Audry", "Miller", "Cook")]
        [InlineData("Miller gone. Audry", "Miller")]
        public void After_a_talk_one_hears_who_left_and_who_is_the_first_now(string said, params string[] waiting)
        {
            string[] around = { "Audry", "Throne" }, left = waiting.Skip(1).Reverse().ToArray();
            line = waiting;
            Enter(true, left.Append("Miller").Concat(around).ToArray());
            Frames(5);
            foreach (Key key in new[] { Key.Down, Key.Press }) Frames(1, key);
            line = waiting.Skip(1).ToArray();
            Enter(false, left.Append("Miller").Concat(around).ToArray());
            Frames(5);
            Enter(false, left.Concat(new[] { "Audry", "Miller", "Throne" }).ToArray());
            Frames(5);
            Enter(true, left.Concat(around).ToArray());
            heard.Clear();
            Frames(20);
            Assert.Equal(new[] { said }, heard);
        }

        [Fact]
        public void Who_comes_and_who_leaves_while_the_king_is_free_is_said_and_one_stays_where_one_was()
        {
            Enter(true, "Audry", "Throne", "Exit");
            Frames(5);
            line = new[] { "Miller" };
            Enter(true, "Miller", "Audry", "Throne", "Exit");
            Told(new List<Window>(), "Miller, alone waiting");
            line = new[] { "Miller", "Cook" };
            Enter(true, "Cook", "Miller", "Audry", "Throne", "Exit");
            Told(new List<Window>(), "Cook, waiting. Miller, first of 2 waiting");
            line = Array.Empty<string>();
            Enter(true, "Audry", "Exit");
            Told(new List<Window>(), "Cook gone. Miller gone");
            Frames(1, Key.Press);
            Assert.Equal("Press Audry", heard.Last());
        }

        // As when he goes to the door of the Gardens, and Asalia walks off meanwhile.
        [Fact]
        public void As_long_as_he_walks_nobody_comes_or_leaves_and_who_only_went_out_of_the_picture_has_not_left()
        {
            (left, right) = (0, 3);
            string[] all = { "Audry", "Cook", "Miller", "Throne", "Peasant", "Door" };
            Enter(true, all);
            Frames(5);
            foreach (Key key in new[] { Key.Last, Key.Up, Key.Press }) Frames(1, key);
            Assert.Equal("Press Throne", heard.Last());
            heard.Clear();
            walks = true;
            Enter(true, all);
            Frames(5);
            (left, right) = (2, 5);
            Enter(true, "Audry", "", "Miller", "Throne", "Peasant", "Door");
            Frames(50);
            Assert.Empty(heard);
            walks = false;
            Enter(true, "Audry", "", "Miller", "Throne", "Peasant", "Door");
            Frames(50);
            Assert.Equal(new[] { "Cook gone. Peasant" }, heard);
        }

        // As in the Gardens, where somebody walks out of the picture first and then out of all it can show.
        [Fact]
        public void Who_walks_out_of_the_picture_leaves_only_once_they_are_out_of_the_room()
        {
            right = 2;
            Enter(true, "Audry", "Cook", "Throne");
            Frames(5);
            Done();
            heard.Clear();
            Enter(true, "Audry", "", "Throne", "Cook");
            Frames(20);
            Assert.Empty(heard);
            Enter(true, "Audry", "", "Throne");
            Frames(20);
            Assert.Equal(new[] { "Cook gone" }, heard);
        }

        // Then no word of the list changes as they leave the room: that it goes on there was said already.
        [Fact]
        public void Who_leaves_the_room_from_beside_the_picture_is_said_to_have_left_at_once()
        {
            right = 2;
            Enter(true, "Audry", "Cook", "Throne", "", "Door");
            Frames(5);
            Enter(true, "Audry", "", "Throne", "Cook", "Door");
            Done();
            heard.Clear();
            Frames(20);
            Assert.Empty(heard);
            Enter(true, "Audry", "", "Throne", "", "Door");
            Frames(20);
            Assert.Equal(new[] { "Cook gone" }, heard);
        }

        [Fact]
        public void Who_came_while_NVDA_spoke_and_was_reached_by_an_arrow_is_not_said_again()
        {
            Enter(true, "Audry", "Exit");
            Frames(20);
            line = new[] { "Miller" };
            Enter(true, "Miller", "Audry", "Exit");
            Frames(5);
            Frames(1, Key.Up);
            Assert.Equal("Miller, alone waiting", heard.Last());
            Frames(5);
            Done();
            heard.Clear();
            Frames(20);
            Assert.Empty(heard);
        }

        [Fact]
        public void Who_was_only_read_out_while_he_walked_and_left_before_he_stood_still_is_said_to_have_left()
        {
            Enter(true, "Audry", "Exit");
            Frames(5);
            foreach (Key key in new[] { Key.Last, Key.Press }) Frames(1, key);
            walks = true;
            Enter(true, "Audry", "Exit", "Miller", "Cook");
            Frames(5);
            foreach (Key key in new[] { Key.First, Key.Down }) Frames(1, key);
            Assert.Equal("Miller", heard.Last());
            Enter(true, "Audry", "Exit");
            Frames(5);
            walks = false;
            Enter(true, "Audry", "Exit");
            Told(new List<Window>(), "Miller gone");
        }

        [Fact]
        public void Who_left_and_is_back_is_said_also_when_one_stands_on_them()
        {
            Enter(true, "Audry", "Miller", "Exit");
            Frames(5);
            foreach (Key key in new[] { Key.Down, Key.Down }) Frames(1, key);
            Assert.Equal("Miller", heard.Last());
            Enter(true, "Audry", "", "Exit");
            Told(new List<Window>(), "Miller gone");
            Enter(true, "Audry", "Miller", "Exit");
            Told(new List<Window>(), "Miller");
        }

        // As a door on the castle wall, which leads to another picture of the same room: what is there is told as at the end of a walk.
        // On the way down the king is free just before his last step.
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void When_nothing_of_the_picture_is_left_all_that_is_there_now_is_told_once_and_nobody_has_left(bool isWalking)
        {
            Enter(true, "Audry", "Throne", "Exit");
            Frames(5);
            foreach (Key key in new[] { Key.Down, Key.Press }) Frames(1, key);
            Enter(false, "Audry", "Throne", "Exit");
            Frames(5);
            heard.Clear();
            walks = isWalking;
            Enter(true, "Miller", "Cook", "Door");
            Frames(5);
            Done();
            Frames(5);
            walks = false;
            Enter(true, "Miller", "Cook", "Door");
            Frames(20);
            Assert.Equal(new[] { "Miller. Cook. Door" }, heard);
            Frames(1, Key.Press);
            Assert.Equal("Press Door", heard.Last());
        }

        // As the night in the siege: the advisor and an archer are at the fire below too, and what stands on the wall is not.
        [Fact]
        public void He_is_in_another_part_of_the_room_too_when_only_people_came_along()
        {
            Enter(true, "Audry", "Miller", "Throne");
            Frames(5);
            Enter(false, "Audry", "Miller", "Throne");
            Frames(5);
            Done();
            heard.Clear();
            Enter(true, "Cook", "Audry", "Door");
            Frames(20);
            Assert.Equal(new[] { "Cook. Audry. Door" }, heard);
        }

        // Without a thing to tell the place by, as long as the game lets none of them be clicked.
        [Fact]
        public void With_nothing_but_people_in_the_picture_he_is_still_where_he_was()
        {
            Enter(true, "Audry", "Miller", "Throne");
            Frames(5);
            Enter(true, "Audry", "Cook");
            Told(new List<Window>(), "Miller gone. Cook");
            Done();
            Enter(true, "Audry", "Cook", "Throne");
            Frames(20);
            Assert.Equal(new[] { "Miller gone. Cook" }, heard);
        }

        // As the flower that ends the week: the game shows it open or closed, and some scenes show nothing beside the room.
        [Fact]
        public void That_nobody_waits_any_more_or_somebody_does_is_news_in_a_room_and_none_on_coming_in()
        {
            var shown = new List<Window> { Flower(1, true) };
            void Stand(bool isFree, params string[] names)
            {
                line = names.Where(name => name == "Miller").ToArray();
                Enter(isFree, names);
            }

            // The flower closes a few frames after the line was filled, and that is just before or after the king is free.
            Window letter = Of(3, Text("Dear king"), Button("Continue"));
            Stand(false, "Audry", "Throne");
            for (int time = 0; time < 5; time++) Frame(new List<Window> { Flower(1, true), letter });
            Frame(shown);
            Done();
            Stand(true, "Miller", "Audry", "Throne");
            Frame(shown);
            shown = new List<Window> { Flower(1, false) };
            for (int time = 0; time < 5; time++) Frame(shown);
            Done();
            for (int time = 0; time < 20; time++) Frame(shown);
            Assert.Equal(new[] { "Dear king. Continue", "Throne Room. Miller, alone waiting. Audry" }, heard);

            foreach (Key key in new[] { Key.First, Key.Press }) Frame(shown, key);
            Stand(false, "Miller", "Audry", "Throne");
            for (int time = 0; time < 5; time++) Frame(shown);
            Stand(false, "Audry", "Throne");
            for (int time = 0; time < 5; time++) Frame(new List<Window>());
            shown = new List<Window> { Flower(2, true) };
            for (int time = 0; time < 5; time++) Frame(shown);
            Stand(true, "Audry", "Throne");
            heard.Clear();
            for (int time = 0; time < 9; time++) Frame(shown);
            Assert.Equal(new[] { "Miller gone. Audry" }, heard);
            Told(shown, "nobody waits");

            shown = new List<Window> { Flower(2, false) };
            walks = true;
            Stand(true, "Miller", "Audry", "Throne");
            Done();
            heard.Clear();
            for (int time = 0; time < 20; time++) Frame(shown);
            Assert.Empty(heard);
            walks = false;
            Stand(true, "Miller", "Audry", "Throne");
            for (int time = 0; time < 9; time++) Frame(shown);
            Assert.Equal(new[] { "Miller, alone waiting" }, heard);
            Told(shown, "the week goes on");
        }

        // The game itself lets him walk back into the room then.
        [Fact]
        public void When_the_castle_map_is_closed_one_hears_once_that_one_is_back_at_the_way_out()
        {
            Enter(true, "Audry", "Exit");
            Frames(5);
            foreach (Key key in new[] { Key.Last, Key.Press }) Frames(1, key);
            walks = true;
            Enter(true, "Audry", "Exit");
            Frames(20);
            Frames(5, Of(1, Button("Gardens"), Button("Close")));
            Assert.Equal("Gardens", heard.Last());
            Done();
            heard.Clear();
            Frames(20);
            walks = false;
            Enter(true, "Audry", "Exit");
            Done();
            Frames(20);
            Assert.Equal(new[] { "Exit" }, heard);
        }

        [Fact]
        public void Who_wants_to_walk_while_he_sits_hears_that_he_sits()
        {
            sits = true;
            Enter(true, "Audry", "Throne", "Exit");
            Frames(5);
            foreach (Key key in new[] { Key.Last, Key.Press }) Frames(1, key);
            heard.Clear();
            Frames(20);
            Assert.Equal(new[] { "sitting" }, heard);
        }

        // As the needles: Enter takes them and Enter puts them back, and used on somebody they go back as well.
        [Fact]
        public void What_is_taken_in_the_hand_says_so_and_that_it_is_back_comes_after_the_answer()
        {
            Window Panel(bool isTaken)
            {
                Part needles = Carried("Needles");
                if (isTaken) needles.Words.Add(nameof(Word.InHand));
                return Beside(1, Text("Week: 1"), needles, Button("ARCHIVES"));
            }

            Enter(true, "Audry", "Throne");
            Frames(5, Panel(false));
            foreach (Key key in new[] { Key.Aside, Key.Down, Key.Press }) Frames(1, Panel(false), key);
            heard.Clear();
            Frames(5, Panel(true));
            Assert.Equal(new[] { "in your hand" }, heard);
            Frames(1, Panel(true), Key.Press);
            Assert.Equal("Press Needles", heard.Last());
            layer.Learn("Needles put back");
            heard.Clear();
            Frames(20, Panel(false));
            Assert.Equal(new[] { "Needles put back" }, heard);
            Frames(1, Panel(false), Key.Press);
            Assert.Equal("Press Needles", heard.Last());

            Frames(5, Panel(true));
            foreach (Key key in new[] { Key.Aside, Key.Press }) Frames(1, Panel(true), key);
            Assert.Equal("Press Audry", heard.Last());
            sits = true;
            Enter(true, "Audry", "Throne");
            layer.Learn("Needles put back");
            heard.Clear();
            Frames(5, Panel(false));
            Assert.Equal(new[] { "Throne, sitting" }, heard);
            Told(new List<Window> { Panel(false) }, "Needles put back");
        }

        // From wherever one stands; what is in the hand is not for them.
        [Fact]
        public void A_key_calls_the_first_who_waits_and_after_the_talk_the_next()
        {
            Window panel = Beside(1, Text("Week: 1"), Button("ARCHIVES"));
            line = new[] { "Miller", "Cook" };
            Enter(true, "Cook", "Miller", "Audry", "Throne");
            Frames(5, panel);
            foreach (Key key in new[] { Key.Last, Key.Aside }) Frames(1, panel, key);
            holds = true;
            Frames(1, panel, Key.Petitioner);
            Assert.Equal(new[] { "back", "cut", "Press Miller" }, heard.Skip(heard.Count - 3));
            line = new[] { "Cook" };
            Enter(false, "Cook", "Audry", "Throne");
            Frames(5);
            Enter(true, "Cook", "Audry", "Throne");
            heard.Clear();
            Frames(20, panel);
            Assert.Equal(new[] { "Miller gone. Cook, alone waiting. Audry" }, heard);
            Frames(1, panel, Key.Petitioner);
            Assert.Equal("Press Cook", heard.Last());
        }

        [Fact]
        public void What_a_key_changed_in_the_room_is_the_answer_also_from_beside_it()
        {
            Window panel = Beside(1, Text("Week: 1"), Button("ARCHIVES"));
            Enter(true, "Audry", "Throne", "Exit");
            Frames(5, panel);
            foreach (Key key in new[] { Key.Aside, Key.Throne }) Frames(1, panel, key);
            Assert.Equal("Press Throne", heard.Last());
            sits = true;
            Enter(true, "Audry", "Throne", "Exit");
            heard.Clear();
            Frames(20, panel);
            Assert.Equal(new[] { "sitting" }, heard);
            Frames(1, panel, Key.CastleMap);
            heard.Clear();
            Frames(20, panel);
            Assert.Equal(new[] { "sitting" }, heard);
            Frames(1, panel, Key.Up);
            Assert.Equal("Throne, sitting", heard.Last());
        }

        [Fact]
        public void A_door_beside_the_picture_is_used_from_where_he_is_and_one_stays_where_one_was()
        {
            right = 1;
            Enter(true, "Audry", "Bench", "", "Door");
            Frames(5);
            Frames(1, Key.CastleMap);
            Assert.Equal(new[] { "Throne Room. Audry. Bench", "cut", "Press Door" }, heard);
            Frames(1, Key.Down);
            Assert.Equal("Audry", heard.Last());
        }

        // What it opens tells itself. Beside the room one goes nowhere either.
        [Fact]
        public void A_key_that_opens_a_window_leads_back_to_where_one_was()
        {
            Window panel = Straight("Archives"), log = Of(2, Button("Bridge"), Button("Close"));
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            holds = true;
            foreach (Key key in new[] { Key.Last, Key.Archives }) Frames(1, panel, key);
            Assert.Equal(new[] { "Throne", "cut", "Press Archives" }, heard.Skip(heard.Count - 3));
            var both = new List<Window> { panel, log };
            for (int time = 0; time < 5; time++) Frame(both);
            Assert.Equal("Bridge", heard.Last());
            Frame(both, Key.Archives);
            Assert.Equal("Press Archives", heard.Last());
            heard.Clear();
            Frames(20, panel);
            Assert.Equal(new[] { "Throne" }, heard);
        }

        [Fact]
        public void The_week_ends_only_at_the_second_time_and_not_when_something_else_was_heard_since()
        {
            Window panel = Straight("Archives", "EndWeek");
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            heard.Clear();
            foreach (Key key in new[] { Key.EndWeek, Key.Up, Key.EndWeek, Key.Aside, Key.EndWeek, Key.Up, Key.Down, Key.EndWeek }) Frames(1, panel, key);
            Assert.Equal(new[] { "EndWeek", "Archives", "EndWeek", "Audry", "EndWeek", "Archives", "EndWeek", "EndWeek" }, heard.Where(one => one != "cut"));
            Frames(1, panel, Key.EndWeek);
            Assert.Equal("Press EndWeek", heard.Last());
        }

        [Fact]
        public void Enter_does_it_too_once_the_end_of_the_week_was_said()
        {
            Window panel = Straight("Archives", "EndWeek");
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            foreach (Key key in new[] { Key.EndWeek, Key.Press }) Frames(1, panel, key);
            Assert.Equal("Press EndWeek", heard.Last());
        }

        [Fact]
        public void As_long_as_the_week_cannot_end_its_key_says_that_each_time()
        {
            var root = new Part();
            root.Parts.AddRange(new[] { Button("ARCHIVES"), new Part { Thing = "flower", Name = "Closed", Words = { "Closed" } } });
            Window panel = new(root, new Meanings(new[] { "[Beside]", "beside", "key Closed = EndWeek" }, "Beside"), words) { Opened = 1, TakesClick = true };
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            heard.Clear();
            for (int time = 0; time < 2; time++) Frames(1, panel, Key.EndWeek);
            Assert.Equal(new[] { "cut", "the week goes on", "cut", "the week goes on" }, heard);
        }

        [Fact]
        public void A_key_does_nothing_where_the_mouse_cannot_click_or_what_it_goes_to_is_not_there()
        {
            Window panel = Straight("Archives", "EndWeek"), answers = Of(2, Button("Yes"), Button("No"));
            Key[] all = { Key.Petitioner, Key.Throne, Key.CastleMap, Key.Archives, Key.Map, Key.Allies, Key.EndWeek };
            Enter(true, "Audry");
            Frames(5, panel);
            heard.Clear();
            foreach (Key key in new[] { Key.Petitioner, Key.Throne, Key.CastleMap, Key.Map, Key.Allies }) Frames(1, panel, key);
            Assert.Empty(heard);

            isCovered = true;
            Done();
            line = new[] { "Audry" };
            Enter(true, "Audry", "Throne", "Exit");
            for (int time = 0; time < 5; time++) Frame(new List<Window> { panel, answers });
            Done();
            heard.Clear();
            foreach (Key key in all) Frame(new List<Window> { panel, answers }, key);
            Assert.Empty(heard);

            panel.TakesClick = false;
            Enter(false, "Audry", "Throne", "Exit");
            foreach (Key key in all) Frames(1, panel, key);
            Assert.Empty(heard);
        }

        [Fact]
        public void Before_the_room_was_told_a_key_that_goes_straight_to_something_only_cuts_off()
        {
            line = new[] { "Miller" };
            Enter(true, "Miller", "Throne");
            foreach (Key key in new[] { Key.Petitioner, Key.Throne }) Frames(1, key);
            Assert.Equal(new[] { "cut", "cut" }, heard);
            Frames(5);
            Assert.Equal("Throne Room. Miller, alone waiting", heard.Last());
        }

        [Fact]
        public void While_one_types_a_letter_is_no_key()
        {
            BeginToType();
            line = new[] { "Miller" };
            Enter(true, "Miller", "Throne");
            foreach (Key key in new[] { Key.Petitioner, Key.Throne, Key.Help }) Frames(1, Tasks(true), key);
            Assert.Empty(heard);
        }

        // Also in a scene, where the line goes on waiting for its Enter.
        [Fact]
        public void The_list_of_keys_can_be_asked_for_at_any_time_and_is_a_message()
        {
            Say("Audry: Your Grace.");
            Frames(5);
            Frames(1, Key.Help);
            Assert.Equal(new[] { "Audry: Your Grace.", "cut" }, heard);
            Frames(5);
            foreach (Key key in new[] { Key.Down, Key.Down, Key.Press }) Frames(1, key);
            Assert.Equal(new[] { "Keys. P: calls. A: archives. close", "P: calls", "A: archives" }, heard.Skip(2).Where(one => one != "cut"));
            heard.Clear();
            Frames(5);
            Frames(1, Key.Press);
            Assert.Equal(new[] { "on", "cut" }, heard);
        }

        [Theory]
        [InlineData(Key.Help)]
        [InlineData(Key.Press)]
        [InlineData(null)]
        public void When_the_list_of_keys_is_closed_one_is_back_where_one_was(object? key)
        {
            Enter(true, "Audry", "Throne");
            Frames(5);
            foreach (Key before in new[] { Key.Last, Key.Help }) Frames(1, before);
            Frames(5);
            if (key == null) layer.CloseList();
            else Frames(1, (Key)key);
            Done();
            heard.Clear();
            Frames(20);
            Assert.Equal(new[] { "Throne" }, heard);
        }

        // Who has heard what a key does tries it.
        [Theory]
        [InlineData(Key.Petitioner, "Press Audry")]
        [InlineData(Key.Throne, "Press Throne")]
        [InlineData(Key.Archives, "Press Archives")]
        [InlineData(Key.EndWeek, "EndWeek")]
        [InlineData(Key.Aside, "Archives")]
        public void A_key_that_goes_elsewhere_closes_the_list_of_keys(object key, string answer)
        {
            Window panel = Straight("Archives", "EndWeek");
            line = new[] { "Audry" };
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            Frames(1, panel, Key.Help);
            Frames(5, panel);
            Assert.StartsWith("Keys.", heard.Last(), StringComparison.Ordinal);
            Frames(1, panel, (Key)key);
            Assert.Equal(answer, heard.Last());
            Done();
            Frames(20, panel);
            heard.Clear();
            Frames(1, panel, Key.Down);
            Assert.DoesNotContain("P: calls", heard);
        }

        [Fact]
        public void A_key_that_finds_nothing_leaves_the_list_of_keys_as_it_is()
        {
            Enter(true, "Audry", "Throne");
            Frames(5);
            Frames(1, Key.Help);
            Frames(5);
            foreach (Key key in new[] { Key.Petitioner, Key.Aside, Key.Map, Key.Down }) Frames(1, key);
            Assert.Equal("P: calls", heard.Last());
        }

        // As the right button of the mouse does.
        [Fact]
        public void One_key_looks_at_what_is_carried_and_elsewhere_puts_back_what_is_in_the_hand()
        {
            Window panel = Beside(1, Text("Week: 1"), Carried("Crown"), Button("ARCHIVES"));
            Enter(true, "Audry", "Throne");
            Frames(5, panel);
            Done();
            heard.Clear();
            Frames(3, panel, Key.LookOrPutBack);
            Assert.Empty(heard);
            holds = true;
            Frames(1, panel, Key.More);
            Assert.Empty(heard);
            Frames(3, panel, Key.LookOrPutBack);
            Assert.Equal(new[] { "back", "cut" }, heard);

            foreach (Key key in new[] { Key.Aside, Key.LookOrPutBack, Key.Down, Key.LookOrPutBack }) Frames(1, panel, key);
            Assert.Equal(new[] { "Week: 1", "Crown", "LookOrPutBack Crown" }, heard.Skip(2).Where(one => one != "cut"));
            Frames(3, panel);
            Frames(1, panel, Key.Down);
            holds = true;
            Frames(1, panel, Key.LookOrPutBack);
            Assert.Equal(new[] { "ARCHIVES", "back", "cut" }, heard.Skip(heard.Count - 3));
        }

        [Fact]
        public void News_that_no_window_shows_comes_after_a_line_and_no_Enter_that_goes_on_takes_it_away()
        {
            layer.Learn("Needles put back");
            Say("Audry: Your Grace.");
            Frames(5);
            Assert.Equal(new[] { "Audry: Your Grace." }, heard);
            Frames(1, Key.Press);
            Frames(5);
            Assert.Equal(new[] { "on", "cut", "Needles put back" }, heard.Skip(1));
        }

        // That it comes as soon as NVDA is done, and nothing else with it.
        private void Told(List<Window> open, string text)
        {
            for (int time = 0; time < 9; time++) Frame(open);
            heard.Clear();
            Done();
            for (int time = 0; time < 9; time++) Frame(open);
            Assert.Equal(new[] { text }, heard);
        }

        // The Throne Room with these in it, from left to right; nobody stands where there is no name.
        private void Enter(bool isFree, params string[] names)
        {
            var view = new View { King = new Part { Thing = this, Name = "King", Picture = sits ? "Sits" : "" }, Left = left, Right = right, TakesClick = isFree, CanWalk = !sits, IsWalking = walks };
            view.Found.AddRange(names.Select((name, at) => name.Length == 0 ? null : new Part { Thing = name, Name = name, Text = name, Left = at, InLine = Array.IndexOf(line, name) + 1, Role = name is "Throne" or "Door" ? Role.Thing : name == "Exit" ? Role.Way : Role.Person }).OfType<Part>());
            room = throneRoom.Read(view);
        }

        private void Say(string line)
        {
            layer.Hear(line);
            waits = true;
        }

        private bool GoOn()
        {
            bool waited = waits;
            waits = false;
            if (waited) heard.Add("on");
            return waited;
        }

        private bool PutBack()
        {
            bool held = holds;
            holds = false;
            if (held) heard.Add("back");
            return held;
        }

        private static Window Tasks(bool types)
        {
            return Of(1, new Part { Thing = "field", Text = types ? "" : "feed the cat", Role = Role.Field, IsOn = types }, Button("Delete"));
        }

        private void BeginToType()
        {
            Frames(2, Tasks(false));
            Frames(1, Tasks(false), Key.Press);
            Frames(3, Tasks(true));
            Assert.Equal("typing", heard.Last());
            heard.Clear();
            Done();
        }

        // With no window open.
        private void Frames(int times, Key? key = null)
        {
            for (int time = 0; time < times; time++) Frame(new List<Window>(), key);
        }

        private void Frames(int times, Window window, Key? key = null)
        {
            for (int time = 0; time < times; time++) Frame(new List<Window> { window }, key);
        }

        private void Frame(List<Window> open, Key? key = null)
        {
            layer.Frame(room, open, key);
            speaks |= begins == 1;
            begins = Math.Max(begins - 1, 0);
        }

        private int Speak(string text)
        {
            heard.Add(text);
            begins = 4;
            return 0;
        }

        private int Cut()
        {
            heard.Add("cut");
            Done();
            return 0;
        }

        private void Done()
        {
            speaks = false;
            begins = 0;
        }

        private static Window Of(int opened, params Part[] parts)
        {
            var root = new Part();
            root.Parts.AddRange(parts);
            return Whole(opened, root);
        }

        private static Window Beside(int opened, params Part[] parts)
        {
            var root = new Part();
            root.Parts.AddRange(parts);
            return new Window(root, new Meanings(new[] { "[Beside]", "beside" }, "Beside"), words) { Opened = opened, TakesClick = true };
        }

        // Beside the room, with a button for each of these keys.
        private static Window Straight(params string[] keys)
        {
            var root = new Part();
            root.Parts.AddRange(keys.Select(Button));
            return new Window(root, new Meanings(new[] { "[Beside]", "beside" }.Concat(keys.Select(key => "key " + key + " = " + key)), "Beside"), words) { Opened = 1, TakesClick = true };
        }

        private static Window Flower(int opened, bool isOpen)
        {
            var root = new Part();
            root.Parts.AddRange(new[] { Text("Week: 1"), Button("ARCHIVES"), new Part { Thing = isOpen, Name = isOpen ? "Open" : "Closed", Role = isOpen ? Role.Button : Role.Loose } });
            return new Window(root, new Meanings(new[] { "[Beside]", "beside", "comes Open = Opened", "comes Closed = Closed" }, "Beside"), words) { Opened = opened, TakesClick = true };
        }

        private static Window Whole(int opened, Part root)
        {
            return new Window(root, new Meanings(Array.Empty<string>(), ""), words) { Opened = opened, TakesClick = true };
        }

        private static Part Text(string text)
        {
            return new Part { Thing = text, Text = text };
        }

        private static Part Called(string thing, string text)
        {
            return new Part { Thing = thing, Text = text, Role = Role.Button };
        }

        private static Part Gold(string thing, int amount, Role role)
        {
            return new Part { Thing = thing, Text = amount.ToString(CultureInfo.InvariantCulture), Role = role, Words = { "Gold" } };
        }

        private static Part Carried(string text)
        {
            return new Part { Thing = text, Text = text, Role = Role.Carried };
        }

        private static Part Button(string text)
        {
            return new Part { Thing = text, Name = text, Text = text, Role = Role.Button };
        }
    }
}
