// The place in one list, on small windows made here; between two readings a thing is known by its name.
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class PlaceTests
    {
        private static readonly Words words = new(new[] { "On = on", "Off = off", "Abbreviations = Mr." }, number => "");

        [Fact]
        public void The_first_key_says_where_one_stands_the_next_ones_walk_and_the_ends_are_silent()
        {
            var place = new Place(Of("Audry", "Throne", "Door"));
            Assert.Equal(new[] { "Audry", "Throne", "Door", null, "Throne", "Audry", null, "Throne" }, new[] { 1, 1, 1, 1, -1, -1, -1, 1 }.Select(by => place.Move(by)?.Text));
            Assert.Equal(new[] { "Door", "Audry", "Audry" }, new[] { 2, 0, 0 }.Select(at => place.To(at)?.Text));
            Assert.Null(place.To(3));
        }

        [Fact]
        public void Enter_presses_only_what_was_heard()
        {
            var place = new Place(Of("Audry", "Throne"));
            Assert.Null(place.Press());
            Assert.Equal(new[] { "Audry" }, Texts(place.Here()));
            Assert.Empty(place.Here());
            Assert.Equal("Audry", place.Press()?.Text);
        }

        [Fact]
        public void The_place_goes_along_with_its_item_when_others_come_and_go()
        {
            var place = new Place(Of("Audry", "Throne", "Door"));
            place.To(1);
            place.Read(Of("Soldier", "Audry", "Miller", "Throne"));
            Assert.Equal("Throne", place.Press()?.Text);
            place.Read(Of("Throne", "Miller"));
            Assert.Equal("Miller", place.Move(1)?.Text);
        }

        [Fact]
        public void An_item_that_goes_just_before_Enter_is_not_pressed_nor_the_one_that_comes_in_its_place()
        {
            var place = new Place(Of("Audry", "Miller", "Throne", "Door"));
            place.To(1);
            place.Read(Of("Soldier", "Audry", "Throne", "Door"));
            Assert.Null(place.Press());
            Assert.Equal(new[] { "Throne" }, Texts(place.Here()));
            Assert.Equal("Throne", place.Press()?.Text);
            Assert.Equal("Door", place.Move(1)?.Text);

            place.Read(Of("Soldier", "Audry"));
            Assert.Equal("Audry", place.Move(1)?.Text);
            place.Read(Of("Banker", "Miller"));
            Assert.Equal("Banker", place.Move(1)?.Text);
        }

        [Fact]
        public void An_item_that_is_back_before_the_next_key_is_still_the_place()
        {
            var place = new Place(Of("Audry", "Miller", "Throne"));
            place.To(1);
            place.Read(Of("Audry", "Throne"));
            place.Read(Of("Throne"));
            place.Read(Of("Audry", "Miller", "Throne"));
            Assert.Equal("Miller", place.Press()?.Text);

            place.Read(Of("Audry", "Throne"));
            Assert.Equal("Throne", place.Move(1)?.Text);
            place.Read(Of("Audry", "Miller", "Throne"));
            Assert.Equal("Throne", place.Press()?.Text);
        }

        // The second is called as the first was, once that has gone.
        [Fact]
        public void Another_with_the_same_words_is_not_pressed_for_the_one_that_was_heard()
        {
            Window Queue(params string[] who) => Of(who.Select(name => Control(name, "Soldier")).ToArray());
            var place = new Place(Queue("first", "second", "third"));
            Assert.Equal(new[] { "Soldier 1" }, Texts(place.Here()));
            place.Read(Queue("second", "third"));
            Assert.Null(place.Press());
            Assert.Equal(new[] { "Soldier 1" }, Texts(place.Here()));
        }

        [Fact]
        public void A_button_that_goes_leaves_one_on_the_control_it_lay_in()
        {
            Window Map(params Part[] its)
            {
                Part town = Control("Totkun");
                town.Parts.AddRange(its);
                return Of(Control("Grevno"), town, Control("Sevno"));
            }

            var place = new Place(Map(Control("Explore")));
            place.To(2);
            place.Read(Map());
            Assert.Equal(new[] { "Totkun" }, Texts(place.Here()));
        }

        [Fact]
        public void An_item_that_gets_other_words_just_before_Enter_is_not_pressed()
        {
            var place = new Place(Of(Control("Slot", "Crown"), Control("Next")));
            place.Here();
            place.Read(Of(Control("Slot", "Needle"), Control("Next")));
            Assert.Null(place.Press());
            Assert.Equal("Needle", place.Move(1)?.Text);
            Assert.Equal("Needle", place.Press()?.Text);
        }

        [Fact]
        public void What_was_away_has_to_be_heard_again()
        {
            var place = new Place(Of("Audry", "Throne"));
            place.To(1);
            place.Leave();
            Assert.Null(place.Press());
            Assert.Equal("Throne", place.Move(-1)?.Text);
        }

        [Fact]
        public void A_text_is_walked_a_sentence_at_a_time_also_when_two_are_equal()
        {
            var place = new Place(Of(Text("Yes. No. Yes. Dusty is fine."), Control("Yes"), Control("No")));
            Assert.Equal(new[] { "Yes.", "No.", "Yes.", "Dusty is fine.", "Yes", "No" }, Enumerable.Repeat(1, 6).Select(by => place.Move(by)?.Text));
            place.To(2);
            place.Read(Of(Text("One. Two. Three."), Control("Yes"), Control("No")));
            Assert.Equal("Three.", place.Move(1)?.Text);
            Assert.Null(place.Press());
            Assert.Empty(place.Here());
        }

        [Fact]
        public void A_message_is_heard_whole_and_then_Enter_answers_it_from_any_sentence()
        {
            Window Letter(string text) => Of(Text(text), Control("Continue"));
            var place = new Place(Letter("Dear king. Help!"));
            Assert.Null(place.Press());
            Assert.Equal(new[] { "Dear king.", "Help!", "Continue" }, Texts(place.Here()));
            Assert.Equal("Continue", place.Press()?.Text);
            Assert.Equal("Dear king.", place.Move(1)?.Text);
            Assert.Equal("Continue", place.Press()?.Text);

            place.Read(Letter("Too late."));
            Assert.Null(place.Press());
            Assert.Equal(new[] { "Too late.", "Continue" }, Texts(place.Here()));
        }

        [Fact]
        public void A_window_that_opens_says_its_title_and_first_item_once_and_Enter_presses_that()
        {
            var place = new Place(Titled("MAP", "Grevno", "Sevno"));
            Assert.Null(place.Opening());
            place.Read(Titled("MAP", "Grevno", "Sevno"));
            Assert.True(place.IsNew);
            Assert.Equal("MAP. Grevno", place.Opening());
            Assert.Equal("Grevno", place.Press()?.Text);
            place.Read(Titled("MAP", "Sevno"));
            place.Leave();
            Assert.False(place.IsNew);
        }

        [Fact]
        public void A_message_that_opens_is_said_whole_and_Enter_answers_it()
        {
            var place = new Place(Of(Text("Dear king,\nThe well is dry. Help"), Control("Continue")));
            place.Opening();
            Assert.Equal("Dear king, The well is dry. Help. Continue", place.Opening());
            Assert.Equal("Continue", place.Press()?.Text);
        }

        // Enter does nothing on a text, so who presses it to go on answers nothing.
        [Fact]
        public void A_text_above_something_to_choose_is_said_whole_and_one_stands_at_its_top()
        {
            var place = new Place(Of(Text("Warning! All is lost. Go on?"), Control("Yes"), Control("No")));
            place.Opening();
            Assert.Equal("Warning! All is lost. Go on?", place.Opening());
            Assert.Null(place.Press());
            Assert.Equal(new[] { "Warning!", "All is lost.", "Go on?", "Yes" }, new[] { 1, 1, 1, 1 }.Select(by => place.Move(by)?.Text));
        }

        [Fact]
        public void What_comes_on_top_while_the_game_fills_the_window_is_what_is_said_and_where_one_stands()
        {
            var place = new Place(Of("Back", "Other"));
            place.Opening();
            place.Read(Of("Save 36", "Back", "Other"));
            place.Opening();
            Assert.Equal("Save 36", place.Opening());
            Assert.Equal("Save 36", place.Press()?.Text);

            place = new Place(Of("Yes", "No"));
            place.Opening();
            place.Read(Of(Text("Warning! Go on?"), Control("Yes"), Control("No")));
            place.Opening();
            Assert.Equal("Warning! Go on?", place.Opening());
            Assert.Equal("Warning!", place.Move(1)?.Text);
        }

        // The list of resolutions is filled in the frame after the options open, and the number of the week stands
        // in a title.
        [Fact]
        public void A_window_the_game_is_still_filling_is_said_when_it_stands_still()
        {
            Window[] frames = { Titled("WEEK", "Option A", "Back"), Titled("WEEK 5", "Option A", "Back"), Titled("WEEK 5", "1280 x 720", "Back"), Titled("WEEK 5", "1280 x 720", "Pay") };
            var place = new Place(frames[0]);
            foreach (Window frame in frames)
            {
                place.Read(frame);
                Assert.Null(place.Opening());
            }

            Assert.Equal("WEEK 5. 1280 x 720", place.Opening());
        }

        [Fact]
        public void One_answer_or_one_thing_in_a_room_is_no_message()
        {
            var place = new Place(Of("Throne"));
            Assert.Null(place.Press());
            Assert.Equal(new[] { "Throne" }, Texts(place.Here()));
            Assert.Null(place.Move(1));
        }

        [Fact]
        public void A_message_that_was_away_has_to_be_heard_again_and_one_with_other_words_begins_at_the_top()
        {
            Window Page(string text) => Of(Text(text), Control("Continue"));
            var place = new Place(Page("One. Two. Three."));
            place.Here();
            place.Leave();
            Assert.Null(place.Press());
            place.Here();
            place.To(2);
            place.Read(Page("Four. Five. Six."));
            Assert.Equal(4, place.Here().Count);
            Assert.Equal("Four.", place.Move(1)?.Text);
        }

        // With one more thing beside it nothing is brought to choose from, as with the arrow back beside a row.
        [Fact]
        public void One_more_control_is_nothing_to_choose_from_and_keeps_the_list_where_it_is()
        {
            var place = new Place(Of("Crown", "After"));
            place.To(1);
            place.Press();
            place.Read(Of("Crown", "Before", "After"));
            Assert.Equal("After", place.Press()?.Text);
        }

        [Fact]
        public void What_comes_later_than_the_first_of_what_was_brought_does_not_move_the_list_again()
        {
            var place = new Place(Of("Send"));
            place.Here();
            place.Press();
            place.Read(Of("Send", "General", "Witch"));
            place.Read(Of("Send", "General", "Witch", "Hunter", "Cancel"));
            Assert.Equal(new[] { "General" }, Texts(place.Here()));
        }

        [Fact]
        public void A_panel_in_the_place_of_another_is_gone_through_too()
        {
            var place = new Place(Of("Grevno", "Send"));
            place.To(1);
            place.Press();
            place.Read(Of("Grevno", "Send", "General", "Witch"));
            place.Here();
            place.Press();
            place.Read(Of("Grevno", "Send", "Confirm", "Cancel"));
            Assert.Equal(new[] { "Confirm" }, Texts(place.Here()));
            place.Press();
            place.Read(Of("Grevno", "Send"));
            Assert.Equal(new[] { "Send" }, Texts(place.Here()));
        }

        [Fact]
        public void A_button_moves_the_list_to_what_it_brings_and_back_when_that_is_gone()
        {
            Window Map(params string[] panels) => Of(new[] { "Grevno", "Send", "Close" }.Concat(panels).ToArray());
            var place = new Place(Map());
            place.To(1);
            place.Press();
            place.Read(Map());
            place.Read(Map("General", "Witch"));
            Assert.Equal(new[] { "General" }, Texts(place.Here()));
            place.Move(1);
            place.Press();
            place.Read(Map("General", "Witch", "Confirm", "Cancel"));
            Assert.Equal(new[] { "Confirm" }, Texts(place.Here()));
            place.Move(1);
            place.Press();
            place.Read(Map("General", "Witch"));
            Assert.Equal(new[] { "Witch" }, Texts(place.Here()));
            place.Read(Map());
            Assert.Equal(new[] { "Send" }, Texts(place.Here()));
        }

        [Fact]
        public void What_closes_together_leads_back_to_where_it_began()
        {
            Window Map(bool isOpen, params string[] rest)
            {
                Part town = Control("Totkun");
                if (isOpen) town.Parts.Add(Control("Explore"));
                return Of(new[] { Control("Grevno"), town, Control("Sevno") }.Concat(rest.Select(name => Control(name))).ToArray());
            }

            var place = new Place(Map(true));
            place.To(2);
            place.Press();
            place.Read(Map(false, "General", "Witch"));
            place.Here();
            place.Press();
            place.Read(Map(false, "General", "Witch", "Confirm", "Cancel"));
            place.Here();
            place.Press();
            place.Read(Map(false));
            Assert.Equal(new[] { "Totkun" }, Texts(place.Here()));
        }

        [Theory]
        [InlineData(Role.Switch)]
        [InlineData(Role.Choice)]
        public void A_switch_keeps_the_list_where_it_is(object role)
        {
            Part Section(bool isOn)
            {
                Part section = Control("Family");
                (section.Role, section.IsOn) = ((Role)role, isOn);
                return section;
            }

            var place = new Place(Of(Section(false), Control("Close")));
            place.Here();
            place.Press();
            place.Read(Of(Section(true), Control("Letter"), Control("Close")));
            Assert.Equal(new[] { "Family, on" }, Texts(place.Here()));
        }

        [Fact]
        public void What_comes_after_a_next_key_was_not_brought_by_the_button()
        {
            var place = new Place(Of("Send", "Close"));
            place.Here();
            place.Press();
            place.Move(1);
            place.Read(Of("Send", "Close", "Banker", "Miller"));
            Assert.Equal("Close", place.Press()?.Text);
        }

        [Fact]
        public void A_panel_brought_again_from_elsewhere_leads_back_to_there()
        {
            var place = new Place(Of("Grevno", "Totkun"));
            foreach (int at in new[] { 0, 1 })
            {
                string name = place.To(at)!.Text;
                place.Press();
                place.Read(Of("Grevno", "Totkun", "General", "Witch"));
                Assert.Equal(new[] { "General" }, Texts(place.Here()));
                place.Press();
                place.Read(Of("Grevno", "Totkun"));
                Assert.Equal(new[] { name }, Texts(place.Here()));
            }
        }

        private static IEnumerable<string> Texts(IEnumerable<Item> items)
        {
            return items.Select(item => item.Text);
        }

        private static Window Of(params string[] controls)
        {
            return Of(controls.Select(name => Control(name)).ToArray());
        }

        private static Window Of(params Part[] parts)
        {
            var root = new Part();
            root.Parts.AddRange(parts);
            return new Window(root, new Meanings(new[] { "[*]", "title Title" }, ""), words);
        }

        private static Window Titled(string title, params string[] controls)
        {
            return Of(new[] { new Part { Name = "Title", Text = title } }.Concat(controls.Select(name => Control(name))).ToArray());
        }

        private static Part Control(string name, string? text = null)
        {
            return new Part { Thing = name, Text = text ?? name, Role = Role.Button };
        }

        private static Part Text(string text)
        {
            return new Part { Thing = "text", Text = text };
        }
    }
}
