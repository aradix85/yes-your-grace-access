// The place in one list, on small windows made here; between two readings a thing is known by its name.
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class PlaceTests
    {
        private static readonly Words words = new(new[] { "On = on", "Off = off", "New = new", "Percent = {0} percent", "Typing = typing", "Abbreviations = Mr." }, number => "");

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
        public void Of_two_controls_it_lay_in_one_stands_on_the_inner_one()
        {
            Part Town(params Part[] its)
            {
                Part town = Control("Totkun"), house = Control("House");
                house.Parts.AddRange(its);
                town.Parts.Add(house);
                return town;
            }

            var place = new Place(Of(Town(Control("Explore"))));
            place.To(2);
            place.Read(Of(Town()));
            Assert.Equal(new[] { "House" }, Texts(place.Here()));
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
        public void A_control_without_words_cannot_be_heard_and_is_not_pressed()
        {
            var place = new Place(Of(Control("Slot", ""), Control("Next")));
            place.Here();
            Assert.Null(place.Press());
            Assert.Equal("Next", place.Move(1)?.Text);
            Assert.Equal("Next", place.Press()?.Text);
        }

        [Fact]
        public void A_window_that_opens_says_its_title_and_first_item_once_and_Enter_presses_that()
        {
            var place = new Place(Titled("MAP", "Grevno", "Sevno"));
            Assert.Equal("", place.Tell(null));
            Assert.Equal((false, true), (place.IsTold, place.Waits));
            Assert.Equal("MAP. Grevno", place.Tell(null));
            Assert.Equal((true, false), (place.IsTold, place.Waits));
            Assert.Equal("Grevno", place.Press()?.Text);
            Assert.Equal((false, true), (place.IsTold, place.Waits));
            place.Leave();
            place.Settle();
            Assert.Equal((true, false), (place.IsTold, place.Waits));
        }

        [Fact]
        public void A_message_that_opens_is_said_whole_and_Enter_answers_it()
        {
            var place = new Place(Of(Text("Dear king,\nThe well is dry. Help"), Control("Continue")));
            Assert.Equal("Dear king, The well is dry. Help. Continue", Told(place));
            Assert.Equal("Continue", place.Press()?.Text);
            Assert.Equal("", Told(place));
        }

        // Enter does nothing on a text, so who presses it to go on answers nothing.
        [Fact]
        public void A_text_above_something_to_choose_is_said_whole_and_one_stands_at_its_top()
        {
            var place = new Place(Of(Text("Warning! All is lost. Go on?"), Control("Yes"), Control("No")));
            Assert.Equal("Warning! All is lost. Go on?", Told(place));
            Assert.Null(place.Press());
            Assert.Equal(new[] { "Warning!", "All is lost.", "Go on?", "Yes" }, new[] { 1, 1, 1, 1 }.Select(by => place.Move(by)?.Text));
        }

        [Fact]
        public void What_comes_on_top_while_the_game_fills_the_window_is_what_is_said_and_where_one_stands()
        {
            var place = new Place(Of("Back", "Other"));
            place.Tell(null);
            Assert.Equal("Save 36", Told(place, Of("Save 36", "Back", "Other")));
            Assert.Equal("Save 36", place.Press()?.Text);

            place = new Place(Of("Yes", "No"));
            place.Tell(null);
            Assert.Equal("Warning! Go on?", Told(place, Of(Text("Warning! Go on?"), Control("Yes"), Control("No"))));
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
                Assert.Equal("", place.Tell(null));
            }

            Assert.Equal("WEEK 5. 1280 x 720", place.Tell(null));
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
        public void A_message_that_was_away_has_to_be_heard_again_and_one_with_other_words_is_said_and_begins_at_the_top()
        {
            Window Page(string text) => Of(Text(text), Control("Continue"));
            var place = new Place(Page("One. Two. Three."));
            Told(place);
            place.Leave();
            Assert.Null(place.Press());
            place.Here();
            place.To(2);
            place.Press();
            Assert.Equal("Four. Five. Six. Continue", Told(place, Page("Four. Five. Six.")));
            Assert.Equal("Four.", place.Move(1)?.Text);
            place.Press();
            Assert.Equal("One. Two. Three. Continue", Told(place, Page("One. Two. Three.")));
        }

        // As an entry of the Archives, that is new until it is read and can be read again; and a page of what is carried.
        [Fact]
        public void What_a_button_changes_is_said_and_the_list_stays_on_the_button()
        {
            Window Archives(string text, params Part[] entry) => Of(Entry("The well", entry), Entry("The bridge"), Text(text));
            var place = new Place(Archives("", New()));
            Told(place);
            place.Press();
            Assert.Equal("It is dry. Nobody knows why.", Told(place, Archives("It is dry.\nNobody knows why.")));
            place.Press();
            Assert.Equal("It is dry. Nobody knows why.", Told(place));

            place = new Place(Of(Control("one", "Crown"), Control("two", "Ring"), Control("After")));
            Told(place);
            place.To(2);
            place.Press();
            Assert.Equal("Needle. Letter", Told(place, Of(Control("one", "Needle"), Control("two", "Letter"), Control("Before"), Control("After"))));
            Assert.Equal("After", place.Press()?.Text);
        }

        [Fact]
        public void Of_what_changes_beside_the_button_the_name_is_said_and_what_is_new()
        {
            Window Allies(params Part[] marks) => Of(Entry("Etton", marks.Concat(new[] { new Part { Text = "100" } }).ToArray()), Control("Invite"));
            var place = new Place(Allies());
            Told(place);
            place.To(1);
            place.Press();
            Assert.Equal("Etton, new", Told(place, Allies(New())));
            place.Press();
            Assert.Equal("", Told(place, Allies()));
        }

        // The other place on the map goes off by itself, and its panel with it.
        [Fact]
        public void A_switch_says_how_it_stands_and_what_came_with_it_and_keeps_the_list_where_it_is()
        {
            Window Map(string open)
            {
                Part Town(string name)
                {
                    Part town = Switch(name, Role.Choice, name == open);
                    if (name == open) town.Parts.AddRange(new[] { new Part { Thing = name + "text", Text = "Unknown" }, Control("Explore"), Control("Close") });
                    return town;
                }

                return Of(Town("Totkun"), Town("Sevno"));
            }

            var place = new Place(Map(""));
            Told(place);
            foreach ((int at, string open, string said) in new[] { (0, "Totkun", "Unknown, on"), (3, "Sevno", "Unknown, on"), (1, "", "off") })
            {
                place.To(at);
                place.Press();
                Assert.Equal(said, Told(place, Map(open)));
            }

            Assert.Equal("Sevno", place.Press()?.Text);
        }

        // As a section of the Archives.
        [Theory]
        [InlineData(Role.Switch)]
        [InlineData(Role.Choice)]
        public void A_switch_that_brings_several_things_to_press_does_not_move_the_list(object role)
        {
            var place = new Place(Of(Switch("Family", (Role)role, false), Control("Close")));
            Told(place);
            place.Press();
            Assert.Equal("on", Told(place, Of(Switch("Family", (Role)role, true), Control("Letter"), Control("Wedding"), Control("Close"))));
            Assert.Equal("Family, on", place.Press()?.Text);
        }

        // Bought in an earlier week, or an agent who is away: it looks like any other and does not move.
        [Fact]
        public void A_switch_that_does_not_move_says_how_it_stands_and_one_that_does_what_it_changes()
        {
            Window Summary(bool pays, string gold) => Of(Switch("Stables", Role.Switch, true), Switch("Pay", Role.Switch, pays), new Part { Thing = "gold", Text = gold });
            var place = new Place(Summary(true, "20 gold"));
            Told(place);
            place.Press();
            Assert.Equal("on", Told(place));
            place.To(1);
            place.Press();
            Assert.Equal("off. 25 gold", Told(place, Summary(false, "25 gold")));
            Assert.Equal("Pay, off", place.Press()?.Text);
            Assert.Equal("on. 20 gold", Told(place, Summary(true, "20 gold")));
        }

        // With one more thing beside it nothing is brought to choose from, as with the arrow back beside a row.
        [Fact]
        public void One_more_control_is_nothing_to_choose_from_and_keeps_the_list_where_it_is()
        {
            var place = new Place(Of("Crown", "After"));
            Told(place);
            place.To(1);
            place.Press();
            Assert.Equal("", Told(place, Of("Crown", "Before", "After")));
            Assert.Equal("After", place.Press()?.Text);
        }

        [Fact]
        public void What_is_still_coming_is_waited_for_and_what_comes_later_does_not_move_the_list_again()
        {
            var place = new Place(Of("Send"));
            Told(place);
            place.Press();
            place.Read(Of("Send", "General", "Witch"));
            Assert.Equal("", place.Tell(null));
            Assert.True(place.Waits);
            Assert.Equal("General", Told(place, Of("Send", "General", "Witch", "Hunter")));
            Assert.Equal("", Told(place, Of("Send", "Banker", "Miller", "General", "Witch", "Hunter")));
            Assert.Equal("General", place.Press()?.Text);
        }

        [Fact]
        public void A_panel_in_the_place_of_another_is_gone_through_too()
        {
            var place = new Place(Of("Grevno", "Send"));
            Told(place);
            place.To(1);
            place.Press();
            Assert.Equal("General", Told(place, Of("Grevno", "Send", "General", "Witch")));
            place.Press();
            Assert.Equal("Confirm", Told(place, Of("Grevno", "Send", "Confirm", "Cancel")));
            place.Press();
            Assert.Equal("Send", Told(place, Of("Grevno", "Send")));
        }

        [Fact]
        public void A_button_moves_the_list_to_what_it_brings_with_the_question_above_it_and_back_when_that_is_gone()
        {
            Window Map(params Part[] panels) => Of(new[] { Control("Grevno"), Control("Send"), Control("Close") }.Concat(panels).ToArray());
            Part[] whom = { new() { Thing = "whom", Text = "Whom?" }, Control("General"), Control("Witch") }, sure = { new() { Thing = "sure", Text = "Are you sure?" }, Control("Confirm"), Control("Cancel") };
            var place = new Place(Map());
            Told(place);
            for (int time = 0; time < 2; time++)
            {
                place.To(1);
                place.Press();
                place.Read(Map());
                Assert.Equal("Whom? General", Told(place, Map(whom)));
                place.Move(1);
                place.Press();
                Assert.Equal("Are you sure? Confirm", Told(place, Map(whom.Concat(sure).ToArray())));
                place.Move(1);
                place.Press();
                Assert.Equal("Witch", Told(place, Map(whom)));
                place.Press();
                Assert.Equal("Send", Told(place, Map()));
            }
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
            Told(place);
            place.To(2);
            place.Press();
            Told(place, Map(false, "General", "Witch"));
            place.Press();
            Told(place, Map(false, "General", "Witch", "Confirm", "Cancel"));
            place.Press();
            Assert.Equal("Totkun", Told(place, Map(false)));
        }

        // As the text about a lord, that has a button of its own to close it.
        [Fact]
        public void When_what_came_with_a_switch_is_closed_one_is_back_at_the_switch()
        {
            Window Allies(string open) => Of(new[] { Switch("Ada", Role.Choice, open == "Ada"), Switch("Etton", Role.Choice, open == "Etton"), Control("Invite") }.Concat(open.Length > 0 ? new[] { Text("He waits."), Control("Details") } : Array.Empty<Part>()).Concat(new[] { Control("Close") }).ToArray());
            var place = new Place(Allies(""));
            Told(place);
            foreach (string lord in new[] { "Ada", "Etton" })
            {
                place.To(lord == "Ada" ? 0 : 1);
                place.Press();
                Assert.Equal("on. He waits.", Told(place, Allies(lord)));
                place.To(4);
                place.Press();
                Assert.Equal(lord, Told(place, Allies("")));
            }
        }

        // The text about a lord stays open when one goes on to the next, and is another then.
        [Fact]
        public void A_panel_that_another_switch_fills_anew_leads_back_to_that_one()
        {
            Window Allies(string open) => Of(new[] { Switch("Ada", Role.Choice, open == "Ada"), Switch("Etton", Role.Choice, open == "Etton") }.Concat(open.Length > 0 ? new[] { Text(open + " waits."), Control("Details") } : Array.Empty<Part>()).Concat(new[] { Control("Close") }).ToArray());
            var place = new Place(Allies(""));
            Told(place);
            place.Press();
            Assert.Equal("on. Ada waits.", Told(place, Allies("Ada")));
            place.To(1);
            place.Press();
            Assert.Equal("on. Etton waits.", Told(place, Allies("Etton")));
            place.To(3);
            place.Press();
            Assert.Equal("Etton", Told(place, Allies("")));
        }

        // Another one to send while the question about the first is still open.
        [Fact]
        public void A_button_goes_to_the_panel_it_fills_anew_and_that_leads_back_to_it()
        {
            Window Map(string? whom) => Of(new[] { Control("Send"), Control("General"), Control("Witch") }.Concat(whom == null ? Array.Empty<Part>() : new[] { Text("Send the " + whom + "?"), Control("Confirm"), Control("Cancel") }).ToArray());
            var place = new Place(Of("Send"));
            Told(place);
            place.Press();
            Assert.Equal("General", Told(place, Map(null)));
            place.Press();
            Assert.Equal("Send the General? Confirm", Told(place, Map("General")));
            place.To(2);
            place.Press();
            Assert.Equal("Send the Witch? Confirm", Told(place, Map("Witch")));
            place.To(5);
            place.Press();
            Assert.Equal("Witch", Told(place, Map(null)));
            place.Read(Of("Send"));
            Assert.Equal("Send", place.Move(1)?.Text);
        }

        // The panel to choose whom stays open, as it was or with another number of weeks, when one asks to send somebody
        // to another place.
        [Theory]
        [InlineData("1 week")]
        [InlineData("2 weeks")]
        public void The_same_button_of_another_place_goes_to_the_panel_that_is_open_already(string weeks)
        {
            Window Map(string open, params Part[] asks)
            {
                Part Town(string name)
                {
                    Part town = Switch(name, Role.Choice, name == open);
                    if (name == open) town.Parts.Add(new Part { Thing = name + "explore", Name = "Explore", Text = "Explore " + name, Role = Role.Button });
                    return town;
                }

                return Of(new[] { Town("Totkun"), Town("Sevno") }.Concat(asks).ToArray());
            }

            Part[] first = { Text("1 week"), Control("General"), Control("Witch") }, second = { Text(weeks), Control("General"), Control("Witch") };
            var place = new Place(Map("Totkun"));
            Told(place);
            place.To(1);
            place.Press();
            Assert.Equal("1 week. General", Told(place, Map("Totkun", first)));
            place.To(2);
            place.Press();
            Assert.Equal(weeks == "1 week" ? "on" : "on. 2 weeks", Told(place, Map("Sevno", second)));
            place.Move(1);
            place.Press();
            Assert.Equal("General", Told(place, Map("Sevno", second)));
            place.Press();
            Assert.Equal("Explore Sevno", Told(place, Map("Sevno")));
        }

        // As the tasks: the button that makes one and the one that deletes it have the same name in the game.
        [Fact]
        public void A_button_that_goes_with_its_own_panel_goes_to_no_other_that_is_open()
        {
            Window Tasks(params string[] tasks) => Of(tasks.SelectMany(task => new[] { Control(task), new Part { Thing = task + "delete", Name = "Button", Text = "delete", Role = Role.Button } }).Concat(new[] { new Part { Thing = "create", Name = "Button", Text = "Create", Role = Role.Button } }).ToArray());
            var place = new Place(Of(Tasks().Items[0].Part, Control("Close")));
            Told(place);
            place.Press();
            Assert.Equal("cat", Told(place, Tasks("cat")));
            place.To(2);
            place.Press();
            Assert.Equal("dog", Told(place, Tasks("cat", "dog")));
            place.Move(1);
            place.Press();
            Assert.Equal("Create", Told(place, Tasks("cat")));
        }

        // As the panels of the map, that go only once the message in another window was answered.
        [Fact]
        public void When_a_panel_goes_later_it_is_still_said_where_one_stands_then()
        {
            var place = new Place(Of("Send"));
            Told(place);
            place.Press();
            Told(place, Of("Send", "General", "Witch"));
            place.Press();
            place.Leave();
            place.Settle();
            Assert.Equal("Send", Told(place, Of("Send", "Close")));
            Assert.Equal("Send", place.Press()?.Text);
        }

        [Fact]
        public void What_a_key_in_a_panel_changes_in_the_one_it_was_brought_from_does_not_move_the_list()
        {
            Window Map(string left) => Of(Control("Send"), Text(left), Control("General"), Control("Witch"), Control("More"), Control("Cancel"));
            var place = new Place(Of("Send"));
            Told(place);
            place.Press();
            Told(place, Of(Control("Send"), Text("3 left"), Control("General"), Control("Witch")));
            place.Press();
            Assert.Equal("More", Told(place, Map("3 left")));
            place.Press();
            Assert.Equal("2 left", Told(place, Map("2 left")));
            Assert.Equal("More", place.Press()?.Text);
        }

        [Fact]
        public void What_went_and_was_brought_again_by_a_key_in_its_panel_leads_back_to_that_key()
        {
            var place = new Place(Of("Send", "Less"));
            Told(place);
            place.Press();
            Told(place, Of("Send", "Less", "General", "Witch"));
            place.To(1);
            place.Press();
            Assert.Equal("", Told(place, Of("Send", "Less", "General")));
            place.To(2);
            place.Press();
            Assert.Equal("", Told(place, Of("Send", "Less", "General", "Witch")));
            place.To(3);
            Assert.Equal("General", Told(place, Of("Send", "Less", "General")));
        }

        [Fact]
        public void When_a_panel_goes_with_the_button_that_brought_it_one_is_on_what_came_after_that()
        {
            var place = new Place(Of("Send", "Grevno", "Sevno"));
            Told(place);
            place.Press();
            Assert.Equal("General", Told(place, Of("Send", "Grevno", "Sevno", "General", "Witch")));
            Assert.Equal("Grevno", Told(place, Of("Grevno", "Sevno")));
        }

        [Fact]
        public void What_comes_after_an_item_is_as_the_list_was_when_it_was_last_there()
        {
            var place = new Place(Of("Audry", "Miller", "Door"));
            place.To(1);
            place.Read(Of("Audry", "Miller", "Throne", "Door"));
            place.Read(Of("Audry", "Throne", "Door"));
            Assert.Equal("Throne", place.Move(1)?.Text);
        }

        [Fact]
        public void A_panel_that_comes_back_after_another_is_gone_through_again_time_after_time()
        {
            var place = new Place(Of("Send"));
            Told(place);
            place.Press();
            for (int time = 0; time < 3; time++)
            {
                Assert.Equal("General", Told(place, Of("Send", "General", "Witch")));
                place.Move(1);
                place.Press();
                Assert.Equal("Confirm", Told(place, Of("Send", "Confirm", "Back")));
                place.Move(1);
                place.Press();
            }

            Assert.Equal("Send", Told(place, Of("Send")));
        }

        // The question is still open when one looks at another place and then goes back from it.
        [Fact]
        public void A_key_outside_two_panels_leads_both_back_to_there_and_each_is_gone_to_again()
        {
            Window Map(params string[] panels) => Of(new[] { "Send", "Sevno" }.Concat(panels).ToArray());
            var place = new Place(Map());
            Told(place);
            place.Press();
            Told(place, Map("General", "Witch"));
            place.Press();
            Assert.Equal("Confirm", Told(place, Map("General", "Witch", "Confirm", "Back")));
            place.To(1);
            place.Press();
            Assert.Equal("", Told(place));
            place.To(5);
            place.Press();
            Assert.Equal("Sevno", Told(place, Map("General", "Witch")));
            place.To(2);
            place.Press();
            Assert.Equal("Confirm", Told(place, Map("General", "Witch", "Confirm", "Back")));
            place.Press();
            Assert.Equal("Sevno", Told(place, Map()));
        }

        [Fact]
        public void The_list_goes_to_the_panel_that_came_last_and_there_again_when_the_same_button_is_pressed_again()
        {
            Window Map(string whom, params string[] question) => Of(new[] { Control("Send"), new Part { Thing = "whom", Text = whom }, Control("General"), Control("Witch") }.Concat(question.Select(name => Control(name))).ToArray());
            var place = new Place(Of("Send"));
            Told(place);
            place.Press();
            Assert.Equal("Whom? General", Told(place, Map("Whom?")));
            place.To(0);
            place.Press();
            Assert.Equal("Not him. Sure", Told(place, Map("Not him.", "Sure", "No")));
            foreach (int at in new[] { 0, 0 })
            {
                place.To(at);
                place.Press();
                Assert.Equal("Sure", Told(place));
            }
        }

        [Fact]
        public void A_panel_that_another_button_filled_anew_is_gone_to_when_that_one_is_pressed_again()
        {
            Window Asks(string whom) => Of(new[] { Control("General"), Control("Witch"), Text("Send the " + whom + "?"), Control("Confirm"), Control("Cancel") });
            var place = new Place(Of("General", "Witch"));
            Told(place);
            foreach ((int at, string whom, string said) in new[] { (1, "Witch", "Send the Witch? Confirm"), (0, "General", "Send the General? Confirm"), (0, "General", "Confirm") })
            {
                place.To(at);
                place.Press();
                Assert.Equal(said, Told(place, Asks(whom)));
            }
        }

        [Fact]
        public void What_came_by_itself_was_not_brought_by_the_next_key_and_its_new_words_are_not_said_twice()
        {
            var place = new Place(Of("Send", "Close"));
            Told(place);
            place.Read(Of("Send", "Close", "Banker", "Miller", "Soldier"));
            place.To(2);
            place.Press();
            Assert.Equal("Not now.", Told(place, Of(Control("Send"), Control("Close"), Control("Banker"), Control("Miller"), Control("Soldier"), Text("Not now."))));
            Assert.Equal("Banker", place.Press()?.Text);

            place = new Place(Of("Send", "Close"));
            Told(place);
            place.Read(Of("Send", "Close", "Banker"));
            place.To(2);
            place.Press();
            Assert.Equal("Whom? Yes", Told(place, Of(Control("Send"), Control("Close"), Control("Banker"), Text("Whom?"), Control("Yes"), Control("No"))));

            Window Slot(string item, string gold) => Of(Control("Slot", item), Text(gold), Control("Next"));
            place = new Place(Slot("Crown", "20 gold"));
            Told(place);
            place.Read(Slot("Needle", "20 gold"));
            Assert.Equal("Needle", place.Move(1)?.Text);
            Assert.Equal("", Told(place));
            place.To(1);
            place.Read(Slot("Needle", "30 gold"));
            Assert.Equal("30 gold", place.Move(1)?.Text);
            Assert.Equal("", Told(place));
        }

        // What comes in front pushes the others up, and in a full row another comes into sight then: that is not what was got.
        [Fact]
        public void What_comes_of_using_what_is_carried_is_not_said_here_and_one_stays_where_one_was_or_goes_to_what_came_after_it()
        {
            Window Bag(params string[] names) => Of(names.Select(name => new Part { Thing = name, Text = name, Role = Role.Carried }).Concat(new[] { Control("ARCHIVES") }).ToArray());
            var place = new Place(Bag("Casket", "Crown"));
            Told(place);
            place.Press();
            Assert.Equal("", Told(place, Bag("Ring", "Casket", "Crown", "Letter")));
            Assert.Equal("Casket", place.Press()?.Text);
            Assert.Equal("Crown", Told(place, Bag("Ring", "Crown", "Letter")));
            Assert.Equal("Crown", place.Press()?.Text);
            Assert.Equal("Letter", Told(place, Bag("Ring", "Letter")));
        }

        // What lay under it was there all the time.
        [Fact]
        public void A_refusal_over_the_window_is_said_whole_and_what_comes_back_from_under_it_is_not_said()
        {
            Window lords = Of(Control("Etton"), Control("Invite"), Text("20 gold")), refused = Of(new Part { Name = "Cover", Parts = { new Part { Thing = "refusal", Text = "He is away." }, Control("Confirm") } });
            var place = new Place(lords);
            Told(place);
            for (int time = 0; time < 2; time++)
            {
                place.To(1);
                place.Press();
                Assert.Equal("He is away. Confirm", Told(place, refused));
                Assert.Equal("Confirm", place.Press()?.Text);
                Assert.Equal("Invite", Told(place, lords));
                Assert.Equal("Invite", place.Press()?.Text);
            }
        }

        // As the resolutions: closed without a choice, with one, and with the one that was on already.
        [Fact]
        public void A_list_that_folds_out_over_the_window_is_entered_at_the_choice_that_is_on_and_leads_back_to_its_button()
        {
            Window Closed(string size) => Of(new Part { Thing = "Size", Text = "Size", Role = Role.Button, Parts = { new Part { Thing = "label", Text = size } } }, Text("Version 1"), Control("Back"));
            Window Open(string size) => Of(new Part { Name = "Cover", Parts = { Switch("800", Role.Choice, size == "800"), Switch("1280", Role.Choice, size == "1280"), Switch("1920", Role.Choice, size == "1920"), Control("Close") } });
            var place = new Place(Closed("1280"));
            Assert.Equal("Size, 1280", Told(place));
            string size = "1280";
            foreach ((int by, string pressed, string next) in new[] { (2, "Close", "1280"), (1, "1920", "1920"), (0, "1920, on", "1920"), (-2, "800", "800") })
            {
                place.Press();
                Assert.Equal(size + ", on", Told(place, Open(size)));
                for (int step = 0; step != by; step += Math.Sign(by)) place.Move(Math.Sign(by));
                Assert.Equal(pressed, place.Press()?.Text);
                Assert.Equal("Size, " + next, Told(place, Closed(next)));
                size = next;
            }

            Assert.Equal("Version 1", place.Move(1)?.Text);
        }

        [Fact]
        public void A_switch_that_is_on_in_a_panel_is_not_where_one_begins()
        {
            var place = new Place(Of("Send"));
            Told(place);
            place.Press();
            Assert.Equal("General", Told(place, Of(Control("Send"), Control("General"), Switch("Pay", Role.Switch, true))));
        }

        [Fact]
        public void A_slider_says_how_far_it_is_after_every_key_also_when_it_can_go_no_further()
        {
            Window Options(float share) => Of(new Part { Thing = "music", Text = "Music", Role = Role.Slider, Share = share }, Control("Back"));
            var place = new Place(Options(0.9f));
            Told(place);
            Assert.Equal("Music, 90 percent", place.Press(Role.Slider)?.Text);
            Assert.Equal("100 percent", Told(place, Options(1)));
            Assert.Equal("Music, 100 percent", place.Press(Role.Slider)?.Text);
            Assert.Equal("100 percent", Told(place));
            place.Move(1);
            Assert.Null(place.Press(Role.Slider));
            Assert.Equal("Back", place.Press()?.Text);
        }

        [Fact]
        public void What_was_typed_in_a_field_is_said_when_that_is_done_and_one_is_still_there()
        {
            Window Tasks(bool types, string text, string week = "Week 1") => Of(new Part { Thing = "field", Text = types ? "" : text, Role = Role.Field, IsOn = types }, Control("Delete"), Text(week));
            var place = new Place(Tasks(false, "Enter text..."));
            Told(place);
            place.Press();
            Assert.Equal("typing", Told(place, Tasks(true, "")));
            Assert.Equal("Week 2", Told(place, Tasks(true, "", "Week 2")));
            Assert.Equal("feed the cat", Told(place, Tasks(false, "feed the cat", "Week 2")));
            Assert.Equal("Delete", place.Move(1)?.Text);
        }

        [Fact]
        public void What_changes_without_a_key_is_said_and_leaves_one_where_one_was()
        {
            var place = new Place(Of("Send", "Close"));
            Told(place);
            place.Press();
            Told(place);
            place.Read(Of(Control("Send"), Control("Close"), Control("Banker"), Control("Miller"), Text("Three weeks.")));
            Assert.Equal((false, false), (place.IsTold, place.Waits));
            Assert.Equal("Three weeks.", Told(place));
            Assert.Equal("Send", place.Press()?.Text);
        }

        [Fact]
        public void A_panel_brought_again_from_elsewhere_leads_back_to_there()
        {
            var place = new Place(Of("Grevno", "Totkun"));
            Told(place);
            foreach (int at in new[] { 0, 1 })
            {
                string name = place.To(at)!.Text;
                place.Press();
                Assert.Equal("General", Told(place, Of("Grevno", "Totkun", "General", "Witch")));
                place.Press();
                Assert.Equal(name, Told(place, Of("Grevno", "Totkun")));
            }
        }

        // What is said by itself once the window stands still.
        private static string Told(Place place, Window? now = null)
        {
            place.Read(now ?? place.Window);
            place.Tell(null);
            return place.Tell(null);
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
            return new Window(root, new Meanings(new[] { "[*]", "title Title", "object New = New", "tells Entry = Description", "covers Cover" }, ""), words) { TakesClick = true };
        }

        private static Window Titled(string title, params string[] controls)
        {
            return Of(new[] { new Part { Name = "Title", Text = title } }.Concat(controls.Select(name => Control(name))).ToArray());
        }

        private static Part Control(string name, string? text = null)
        {
            return new Part { Thing = name, Name = name, Text = text ?? name, Role = Role.Button };
        }

        private static Part Switch(string name, Role role, bool isOn)
        {
            return new Part { Thing = name, Text = name, Role = role, IsOn = isOn };
        }

        private static Part Entry(string name, params Part[] marks)
        {
            Part entry = Control(name);
            entry.Name = "Entry";
            entry.Parts.AddRange(marks);
            return entry;
        }

        private static Part New()
        {
            return new Part { Name = "New" };
        }

        private static Part Text(string text)
        {
            return new Part { Thing = "text", Name = "Description", Text = text };
        }
    }
}
