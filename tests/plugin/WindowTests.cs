using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class WindowTests
    {
        private static readonly Words words = new(new[] { "On = on", "Off = off", "Percent = {0} percent", "Abbreviations = Mr." });
        private static readonly Words silent = new(new[] { "On =", "Off =", "Percent =", "Abbreviations = Mr." });

        // What the makers left standing where the game writes something else while it is played.
        private static readonly string[] placeholders = { "Button", "New Text", "Option A", "text" };

        [Fact]
        public void A_control_gathers_the_texts_under_it_in_their_order_and_says_how_it_stands()
        {
            Part pay = Of(Control.Switch, "", Text("Pay"), Text("", Text("45"), Text(" supplies\n")), Text("45"), Text(" "));
            pay.IsOn = true;
            Assert.Equal(new[] { "Pay, 45, supplies, 45, on" }, Read(pay));
        }

        [Fact]
        public void A_switch_is_on_or_off_and_of_a_choice_only_the_chosen_one_says_so()
        {
            Assert.Equal(new[] { "Pay, off" }, Read(Of(Control.Switch, "Pay")));
            Assert.Equal(new[] { "Grevno" }, Read(Of(Control.Choice, "Grevno")));
            Part chosen = Of(Control.Choice, "Grevno");
            chosen.IsOn = true;
            Assert.Equal(new[] { "Grevno, on" }, Read(chosen));
            Assert.Equal(new[] { "Exit" }, Read(Of(Control.Button, "Exit")));
        }

        [Theory]
        [InlineData(0, "0 percent")]
        [InlineData(0.8f, "80 percent")]
        [InlineData(0.666f, "67 percent")]
        [InlineData(1, "100 percent")]
        public void A_slider_says_how_far_it_is(float share, string said)
        {
            Assert.Equal(new[] { said }, Read(new Part { Control = Control.Slider, Share = share }));
        }

        [Fact]
        public void A_control_inside_a_control_is_an_item_of_its_own_after_it()
        {
            Part place = Of(Control.Choice, "", Text("", Text("Talys"), Of(Control.Button, "Explore", Of(Control.Button, "Deeper"))), Text("Grevno"));
            Assert.Equal(new[] { "Talys, Grevno", "Explore", "Deeper" }, Read(place));
        }

        [Fact]
        public void What_lies_loose_is_an_item_per_sentence_and_what_is_empty_is_none()
        {
            Part letter = Text("", Text("Dear king,\nMr. Miller is dry. Help!"), Text("  "), Of(Control.Button, "Continue. Now."), Text("Week 5", Text("99")));
            Assert.Equal(new[] { "Dear king,", "Mr. Miller is dry.", "Help!", "Continue. Now.", "Week 5", "99" }, Read(letter));
        }

        [Fact]
        public void An_item_knows_the_part_it_came_from()
        {
            Part exit = Of(Control.Button, "Exit");
            Assert.Same(exit, Window.Read(Text("", exit), words).Single().Part);
        }

        [Fact]
        public void Every_control_of_the_game_is_one_item_and_no_text_is_lost_or_said_twice()
        {
            Assert.Equal(36, GameWindow.All.Count);
            foreach (GameWindow window in GameWindow.All)
            {
                List<Item> items = Window.Read(window.Root, silent).ToList();
                Assert.Equal(All(window.Root).Where(part => part.Control != Control.None), items.Where(item => item.Part.Control != Control.None).Select(item => item.Part));
                Assert.Equal(Letters(All(window.Root).Select(part => part.Text)), Letters(items.Select(item => item.Text)));
            }
        }

        // Of 417 controls that do something. The others have a picture (step 7 of the design), a label that lies
        // apart (the options) or no text until the game is played: saved games, answers, things carried.
        [Fact]
        public void The_game_names_180_controls_by_the_texts_under_them()
        {
            var unnamed = new Dictionary<string, int>
            {
                ["Options"] = 3, ["Game Options"] = 7, ["Save"] = 8, ["Load"] = 54, ["Profiles"] = 7, ["Conversation"] = 6, ["Resource Panel"] = 11, ["Castle Map"] = 7, ["Map"] = 119,
                ["Quest Log"] = 1, ["Lord Panel"] = 2, ["Text Prompt"] = 1, ["Main Menu"] = 1, ["Tasks Panel"] = 1, ["Weekly Income"] = 2, ["Evidence Table"] = 7,
            };
            Dictionary<string, List<Item>> controls = GameWindow.All.ToDictionary(window => window.Title, window =>
                Window.Read(window.Root, silent).Where(item => item.Part.Control != Control.None && !window.IsIdle(item.Part)).ToList());
            Assert.Equal(417, controls.Values.Sum(items => items.Count));
            Assert.Equal(180, controls.Values.Sum(items => items.Count(IsNamed)));
            Assert.Equal(unnamed, controls.Where(window => !window.Value.All(IsNamed)).ToDictionary(window => window.Key, window => window.Value.Count(item => !IsNamed(item))));
        }

        private static bool IsNamed(Item item)
        {
            return item.Text.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries).Except(placeholders).Any();
        }

        private static IEnumerable<Part> All(Part part)
        {
            return new[] { part }.Concat(part.Parts.SelectMany(All));
        }

        // In no order, since a control says its texts before those of a control inside it.
        private static string Letters(IEnumerable<string> texts)
        {
            return string.Concat(string.Concat(texts).Where(letter => !char.IsWhiteSpace(letter) && letter != ',').OrderBy(letter => letter));
        }

        private static List<string> Read(Part part)
        {
            return Window.Read(part, words).Select(item => item.Text).ToList();
        }

        private static Part Text(string text, params Part[] under)
        {
            return Of(Control.None, text, under);
        }

        private static Part Of(Control control, string text, params Part[] under)
        {
            var part = new Part { Control = control, Text = text };
            part.Parts.AddRange(under);
            return part;
        }
    }
}
