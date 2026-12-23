// The reading of a window, on small ones made here. The windows of the game are in GameWindowTests.
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class WindowTests
    {
        private static readonly Words words = new(new[] { "On = on", "Off = off", "Percent = {0} percent", "Of = {0} of {1}", "Typing = typing", "Gold = {0} gold", "News = news", "Open = open", "Closed = closed", "Map = Map", "Abbreviations = Mr.", "Deep = 7" }, number => "text " + number);

        [Fact]
        public void A_control_gathers_the_texts_under_it_in_their_order_and_says_how_it_stands()
        {
            Part pay = Of(Role.Switch, "", Text("Pay\u00a0:"), Text("", Text("45"), Text(" supplies\n")), Text("45"), Text(" "));
            pay.IsOn = true;
            Assert.Equal(new[] { "Pay, 45, supplies, 45, on" }, Read(pay));
        }

        [Fact]
        public void A_switch_is_on_or_off_and_of_a_choice_only_the_chosen_one_says_so()
        {
            Assert.Equal(new[] { "Pay, off" }, Read(Of(Role.Switch, "Pay")));
            Assert.Equal(new[] { "Grevno" }, Read(Of(Role.Choice, "Grevno")));
            Part chosen = Of(Role.Choice, "Grevno");
            chosen.IsOn = true;
            Assert.Equal(new[] { "Grevno, on" }, Read(chosen));
            Assert.Equal(new[] { "Exit" }, Read(Of(Role.Button, "Exit")));
        }

        [Theory]
        [InlineData(0, "0 percent")]
        [InlineData(0.8f, "80 percent")]
        [InlineData(0.666f, "67 percent")]
        [InlineData(1, "100 percent")]
        public void A_slider_says_how_far_it_is(float share, string said)
        {
            Assert.Equal(new[] { said }, Read(new Part { Role = Role.Slider, Share = share }));
        }

        [Fact]
        public void A_field_says_what_stands_in_it_and_whether_the_player_types_in_it()
        {
            Part Field(bool isOn, params Part[] under) => new() { Role = Role.Field, IsOn = isOn, Parts = { Text("", under) } };
            Window Tasks(Part field) => new(Text("", Of(Role.Button, "Create"), field), new Meanings(Array.Empty<string>(), ""), words);
            Assert.Equal(new[] { "Create", "feed the cat" }, Tasks(Field(false, Text("feed the cat"))).Items.Select(item => item.Text));
            Assert.Equal(new[] { "Create", "typing" }, Tasks(Field(true)).Items.Select(item => item.Text));
            Assert.Equal((false, true), (Tasks(Field(false)).IsTypedIn, Tasks(Field(true)).IsTypedIn));
        }

        [Fact]
        public void A_control_inside_a_control_is_an_item_of_its_own_after_it()
        {
            Part place = Of(Role.Choice, "", Text("", Text("Talys"), Of(Role.Button, "Explore", Of(Role.Button, "Deeper"))), Text("Grevno"));
            Assert.Equal(new[] { "Talys, Grevno", "Explore", "Deeper" }, Read(place));
        }

        [Fact]
        public void What_lies_loose_is_an_item_per_sentence_and_what_is_empty_is_none()
        {
            Part letter = Text("", Text("Dear king,\nMr. Miller is dry. Help!"), Text("  "), Of(Role.Button, "Continue. Now."), Text("Week 5", Text("Late")));
            Assert.Equal(new[] { "Dear king,", "Mr. Miller is dry.", "Help!", "Continue. Now.", "Week 5", "Late" }, Read(letter));
        }

        [Fact]
        public void An_item_knows_the_part_it_came_from_and_a_control_without_a_name_is_there()
        {
            Part exit = Of(Role.Button, "");
            Assert.Same(exit, new Window(Text("", exit), new Meanings(Array.Empty<string>(), ""), words).Items.Single().Part);
        }

        [Fact]
        public void A_word_that_counts_takes_the_number_beside_it_and_says_nothing_without_one()
        {
            string[] gold = { "[*]", "picture Coin = Gold", "picture Gem = News" };
            Assert.Equal(new[] { "-20 gold" }, Read(Text("-20", Shown("Coin")), gold));
            Assert.Equal(new[] { "Roof, 20 gold, Dry" }, Read(Of(Role.Button, "Roof", Shown("Coin", Text("20", Text("Dry")))), gold));
            Assert.Equal(new[] { "Talys, 100 gold, 5/5 gold, news" }, Read(Of(Role.Button, "Talys", Shown("Gem"), Text("100", Shown("Coin")), Text("5/5", Shown("Coin"))), gold));
            Assert.Empty(Read(Text("", Shown("Coin")), gold));
        }

        [Fact]
        public void A_picture_or_an_object_says_its_word_in_its_own_window_only()
        {
            string[] lines = { "[*]", "picture Gem = Open", "[Map]", "picture Gem = News, Closed", "object Row = Open", "[Other]", "object Row = Closed" };
            Part Row() => new() { Name = "Row", Text = "Two.", Picture = "Gem" };
            Assert.Equal(new[] { "open, news, closed", "Two." }, Read(Row(), lines));
            Assert.Equal(new[] { "closed, open", "Two." }, Read(Row(), lines, "Other"));
            Assert.Equal(new[] { "open", "Two." }, Read(Row(), lines, "Third"));
        }

        [Fact]
        public void A_control_says_its_texts_before_what_its_pictures_tell()
        {
            Assert.Equal(new[] { "Talys, news" }, Read(Of(Role.Button, "", Shown("Gem"), Text("Talys")), new[] { "[*]", "picture Gem = News" }));
        }

        [Fact]
        public void The_title_is_no_item_whether_the_window_shows_it_or_the_file_gives_it()
        {
            Part Allies() => Text("", new Part { Name = "Exit", Role = Role.Button, Text = "exit" }, new Part { Name = "Border", Parts = { Text("ALLIES") } });
            var shown = new Window(Allies(), new Meanings(new[] { "[Map]", "title Border" }, "Map"), words);
            Assert.Equal("ALLIES", shown.Title);
            Assert.Equal(new[] { "exit" }, shown.Items.Select(item => item.Text));
            Assert.Equal("Map", new Window(Allies(), new Meanings(new[] { "[Map]", "called = Map" }, "Map"), words).Title);
            Assert.Equal("", new Window(Allies(), new Meanings(Array.Empty<string>(), "Map"), words).Title);
        }

        [Fact]
        public void What_does_nothing_is_no_control_and_what_hangs_under_it_stands_by_itself()
        {
            var panel = new Part { Name = "Panel", Role = Role.Button, Text = "Send whom?", Parts = { Of(Role.Button, "General") } };
            Assert.Equal(new[] { "Send whom?", "General" }, Read(panel, new[] { "[Map]", "nothing Panel" }));
        }

        [Fact]
        public void What_is_last_comes_after_all_beside_it_and_not_after_what_lies_elsewhere()
        {
            Part Named(string name) => new() { Name = name, Text = name, Role = Role.Button };
            Part panel = Text("", Text("", Named("Cancel"), Named("Send")), Named("Back"));
            Assert.Equal(new[] { "Send", "Cancel", "Back" }, Read(panel, new[] { "[Map]", "last Cancel" }));
        }

        [Fact]
        public void A_label_beside_a_control_is_its_name_and_beside_a_list_its_heading()
        {
            Part Options() => Text("", new Part { Name = "Slider", Role = Role.Slider, Share = 1 }, new Part { Name = "List", Parts = { Text("Row") } }, Text("", new Part { Name = "Heading", Text = "Far" }),
                new Part { Name = "Heading", Text = "TREASURY" }, new Part { Name = "Music", Text = "Music:" });
            string[] lines = { "[Map]", "label Slider = Music", "label List = Heading", "label Absent = Heading" };
            Assert.Equal(new[] { "Music, 100 percent", "TREASURY", "Row", "Far" }, Read(Options(), lines));
        }

        [Fact]
        public void A_switch_can_stand_otherwise_than_on_and_off()
        {
            Part Section(bool isOn) => new() { Name = "Section", Text = isOn ? "FAMILY" : "PEOPLE", Role = Role.Switch, IsOn = isOn };
            string[] lines = { "[Map]", "switch Section = Open, Closed" };
            Assert.Equal(new[] { "FAMILY, open", "PEOPLE, closed" }, Read(Text("", Section(true), Section(false)), lines));
        }

        [Fact]
        public void Controls_that_begin_alike_are_counted_in_the_order_of_the_list()
        {
            Part rows = Text("", Text("Pay"), Of(Role.Switch, "Pay"), Of(Role.Button, "Exit"), Of(Role.Button, "Pay", Text("5")), Of(Role.Button, ""), Of(Role.Button, ""));
            Assert.Equal(new[] { "Pay", "Pay 1, off", "Exit", "Pay 2, 5", "", "" }, Read(rows));
        }

        [Fact]
        public void A_mark_goes_to_its_owner_and_a_colour_tells_something_in_its_own_window()
        {
            Part Rooms() => Text("", Of(Role.Button, "Garden"), new Part { Name = "Hall", Role = Role.Button, Text = "Hall", Colour = "46AA77" }, Text("", new Part { Name = "HallIcon", Picture = "Gem" }));
            string[] lines = { "[Map]", "mark HallIcon = Hall", "mark Absent = Hall", "picture Gem = News", "[Other]", "colour 46AA77 = News" };
            Assert.Equal(new[] { "Garden", "Hall, news" }, Read(Rooms(), lines));
            Assert.Equal(new[] { "Garden", "Hall, news" }, Read(Rooms(), lines, "Other"));
            Part halls = Rooms();
            halls.Parts.RemoveAt(1);
            Assert.Equal(new[] { "Garden", "news" }, Read(halls, lines));
        }

        [Fact]
        public void A_control_inside_another_can_say_whose_it_is()
        {
            Part lord = Of(Role.Choice, "", new Part { Name = "Name", Parts = { Text("Talys") } }, new Part { Name = "Invite", Text = "INVITE", Role = Role.Button });
            Assert.Equal(new[] { "Talys", "INVITE Talys" }, Read(lord, new[] { "[Map]", "of Invite = Name" }));
            Assert.Equal(new[] { "", "INVITE" }, Read(Of(Role.Choice, "", new Part { Name = "Name" }, new Part { Name = "Invite", Text = "INVITE", Role = Role.Button }), new[] { "[Map]", "of Invite = Name" }));
        }

        [Fact]
        public void What_lies_under_a_cover_is_not_told_while_the_cover_is_there()
        {
            Part Panel(string cover) => Text("", new Part { Name = "Labels", Parts = { Text("99") } }, new Part { Name = "Flower", Text = "End", Role = Role.Button }, Text("Map"), new Part { Name = cover });
            string[] lines = { "[Map]", "hides Cover = Labels, Flower" };
            Assert.Equal(new[] { "Map" }, Read(Panel("Cover"), lines));
            Assert.Equal(new[] { "99", "End", "Map" }, Read(Panel(""), lines));
        }

        [Fact]
        public void What_covers_the_window_is_all_there_is_and_what_goes_with_it_is_told_only_then()
        {
            Part Options(string cover) => Text("", new Part { Name = "Size", Text = "Size", Role = Role.Button, Parts = { new Part { Name = "Fold", Parts = { Text("800"), Text("1280") } } } }, Text("Music"), Text("", new Part { Name = cover, Text = "Close", Role = Role.Button }));
            string[] lines = { "[Map]", "covers Cover = Fold", "covers Refusal" };
            Assert.Equal(new[] { "800", "1280", "Close" }, Read(Options("Cover"), lines));
            Assert.Equal(new[] { "Close" }, Read(Options("Refusal"), lines));
            Assert.Equal(new[] { "Size", "Music", "Close" }, Read(Options(""), lines));
            Window Whole(string cover) => new(Options(cover), new Meanings(lines, "Map"), words);
            Assert.Equal((true, true, false), (Whole("Cover").IsCovered, Whole("Refusal").IsCovered, Whole("").IsCovered));
        }

        [Fact]
        public void A_text_that_cannot_be_said_gets_a_word_and_a_word_can_be_a_text_of_the_game()
        {
            Assert.Equal(new[] { "news, Hill" }, Read(Of(Role.Button, "???", Text("Hill")), new[] { "[*]", "text ??? = News" }));
            Assert.Equal(new[] { "Hill, text 7" }, Read(new Part { Name = "Place", Text = "Hill", Role = Role.Button }, new[] { "[*]", "object Place = Deep" }));
        }

        [Fact]
        public void A_row_says_all_that_is_in_it_and_is_no_control()
        {
            var row = new Part { Name = "Row", Parts = { Text("Taxes"), Text("7", Shown("Coin")) } };
            string[] lines = { "[Map]", "row Row", "picture Coin = Gold" };
            Assert.Equal(new[] { "Taxes, 7 gold" }, Read(row, lines));
            Assert.False(row.IsControl);
        }

        // What is carried lies in places that keep their order, and some of it can be there more than once.
        [Theory]
        [InlineData("Crown Pie Milk", "Pie Milk", "")]
        [InlineData("Crown Pie Milk", "Pie Milk Oil", "Oil")]
        [InlineData("Oil Crown Oil", "Crown Oil", "")]
        [InlineData("Oil Crown Oil Pie", "Crown Oil Pie Milk", "Milk")]
        [InlineData("Crown Pie", "Pie Pie", "Pie 1")]
        public void What_moves_to_another_place_is_not_new_and_what_is_there_once_more_is(string before, string after, string said)
        {
            Window Carried(string names) => new(Text("", names.Split(' ').Select((name, at) => new Part { Thing = at, Text = name, Role = Role.Button }).ToArray()), new Meanings(Array.Empty<string>(), ""), words);
            Assert.Equal(said, string.Join(", ", Carried(after).Since(Carried(before)).Select(item => item.Text)));
        }

        [Fact]
        public void A_text_that_loses_its_first_sentence_is_new()
        {
            Window Says(string text) => new(new Part { Thing = "lord", Text = text }, new Meanings(Array.Empty<string>(), ""), words);
            Assert.Equal(new[] { "He waits." }, Says("He waits.").Since(Says("He is ill. He waits.")).Select(item => item.Text));
        }

        // As in the weekly summary, where the payments stand under their heading.
        [Fact]
        public void As_a_window_opens_the_rows_under_a_heading_are_not_said()
        {
            Part summary = Text("", Text("TREASURY"), new Part { Name = "Row", Parts = { Text("Taxes"), Text("7") } }, Of(Role.Switch, "Stables"), Of(Role.Button, "Continue"));
            var window = new Window(summary, new Meanings(new[] { "[Map]", "row Row" }, "Map"), words);
            Assert.Equal(new[] { "TREASURY" }, window.Opening.Select(item => item.Text));
        }

        [Fact]
        public void A_bar_says_how_full_it_is_out_of_the_number_at_its_end_or_of_the_things_along_it()
        {
            Part Bar(params Part[] under) => new() { Name = "Bar", Parts = { new Part { Name = "Lost", Share = 1 }, new Part { Name = "Fill", Share = 0.45f }, Text("", under) } };
            Assert.Equal(new[] { "news, 450 of 1000" }, Read(Bar(Text("0"), Text("1000")), new[] { "[Map]", "bar Bar = Fill", "object Bar = News" }));
            var crates = new Part { Name = "Crates", Parts = { Text(""), Text(""), Text(""), Text("") } };
            Assert.Equal(new[] { "1.8 of 4", "More" }, Read(Bar(crates, Of(Role.Button, "More")), new[] { "[Map]", "bar Bar = Fill, Crates" }));
        }

        private static List<string> Read(Part part, string[]? lines = null, string window = "Map")
        {
            return new Window(part, new Meanings(lines ?? Array.Empty<string>(), window), words).Items.Select(item => item.Text).ToList();
        }

        private static Part Text(string text, params Part[] under)
        {
            return Of(Role.Loose, text, under);
        }

        private static Part Shown(string picture, params Part[] under)
        {
            Part part = Text("", under);
            part.Picture = picture;
            return part;
        }

        private static Part Of(Role role, string text, params Part[] under)
        {
            var part = new Part { Role = role, Text = text };
            part.Parts.AddRange(under);
            return part;
        }
    }
}
