// What is said by itself of windows with nothing to press, on small ones made here and on those of the game.
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class NewsTests
    {
        private static readonly Words words = new(new[] { "Abbreviations = Mr." }, number => "");
        private readonly News news = new();

        [Fact]
        public void Each_text_is_said_once_and_two_equal_ones_both()
        {
            Assert.Equal("Gold. Gold", Heard(Of(Text("one", "Gold"), Text("two", "Gold"))));
            Assert.Equal("", Heard(Of(Text("one", "Gold"), Text("two", "Gold"))));
            Assert.Equal("Army", Heard(Of(Text("two", "Gold"), Text("three", "Army"))));
        }

        [Fact]
        public void Other_words_are_said_also_when_they_were_there_before()
        {
            foreach (string number in new[] { "1500", "1400", "1500" }) Assert.Equal(number, Heard(Of(Text("army", number), Text("name", ""))));
        }

        [Fact]
        public void A_text_of_which_one_sentence_changes_is_said_whole_and_not_what_stands_beside_it()
        {
            Assert.Equal("Winter came. They were hungry. Gold", Heard(Of(Text("one", "Winter came. They were hungry."), Text("two", "Gold"))));
            Assert.Equal("Spring came. They were hungry.", Heard(Of(Text("one", "Spring came. They were hungry."), Text("two", "Gold"))));
        }

        // As a row of the messages at the side, that gets a mark later.
        [Fact]
        public void Of_what_says_more_than_before_the_name_is_said_and_what_is_new()
        {
            Part Row(params Part[] marks)
            {
                var row = new Part { Thing = "row", Text = "New Entry", Role = Role.Row };
                row.Parts.AddRange(marks);
                return row;
            }

            Assert.Equal("New Entry, week 5", Heard(Of(Row(Text("week", "week 5")))));
            Assert.Equal("New Entry, updated", Heard(Of(Row(Text("week", "week 5"), Text("mark", "updated")))));
            Assert.Equal("", Heard(Of(Row(Text("week", "week 5")))));
        }

        // As the two armies of a battle, which lie beside the room too, but with nothing to press.
        [Fact]
        public void What_lies_beside_the_room_is_news_when_it_has_nothing_to_press_and_what_lets_the_click_through_is_none()
        {
            Window Beside(params Part[] parts)
            {
                var root = new Part();
                root.Parts.AddRange(parts);
                return new Window(root, new Meanings(new[] { "[*]", "beside" }, ""), words);
            }

            Assert.Equal("", Heard(Beside(Text("one", "Gold"), Button("Archives"))));
            Assert.Equal("1500", Heard(Beside(Text("one", "1500"))));
            Window passed = Of(Text("one", "Gold"));
            passed.PassesClick = true;
            Assert.Equal("", Heard(passed));
        }

        [Fact]
        public void What_the_game_is_still_filling_waits_until_it_stands_still()
        {
            Window half = Of(Text("one", "label")), full = Of(Text("one", "Gold"));
            Assert.Equal(new[] { "", "", "Gold", "" }, new[] { half, full, full, full }.Select(window => Look(news, window)));
        }

        [Fact]
        public void A_window_that_opens_again_is_said_again()
        {
            Assert.Equal("Gold", Heard(Of(Text("one", "Gold"))));
            Assert.Empty(news.Look(new List<Window>()));
            Assert.Equal("Gold", Heard(Of(Text("one", "Gold"))));
        }

        [Fact]
        public void A_window_with_something_to_press_is_no_news_but_it_is_known_what_was_told_of_it_before()
        {
            Window letter = Of(Text("one", "Dear king")), answered = Of(Text("one", "Dear king"), Button("Continue"));
            Assert.Equal("", Heard(answered));
            Assert.Null(news.Told(answered));
            Assert.Equal("Dear king", Heard(letter));
            Assert.Equal("", Heard(answered));
            Assert.Same(letter, news.Told(answered));
        }

        [Fact]
        public void Of_the_game_these_windows_are_news()
        {
            string[] ours = { "Battle GUI", "Captions Screen", "Notification Panel", "Splash Screens", "Tutorial Box", "Tutorial Controls" };
            IEnumerable<string> heard = GameWindow.All.Where(window =>
            {
                Part root = window.Root;
                root.Parts.AddRange(window.Rows);
                return Heard(new Window(root, window.Meanings, GameWindow.Words) { PassesClick = window.PassesClick }, new News()).Length > 0;
            }).Select(window => window.Title);
            Assert.Equal(ours, heard.OrderBy(title => title));
        }

        // The window as it stands for two frames.
        private string Heard(Window window, News? by = null)
        {
            return Look(by ?? news, window) + Look(by ?? news, window);
        }

        private static string Look(News by, Window window)
        {
            return Sentences.Join(by.Look(new List<Window> { window }).Select(item => item.Text));
        }

        private static Window Of(params Part[] parts)
        {
            var root = new Part();
            root.Parts.AddRange(parts);
            return new Window(root, new Meanings(Array.Empty<string>(), ""), words);
        }

        private static Part Text(string thing, string text)
        {
            return new Part { Thing = thing, Text = text };
        }

        private static Part Button(string text)
        {
            return new Part { Thing = text, Text = text, Role = Role.Button };
        }
    }
}
