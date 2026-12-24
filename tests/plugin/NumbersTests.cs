// What becomes of the numbers beside the room, with the messages at the side: the two windows of the game, read with the
// plugin's own files.
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class NumbersTests
    {
        private readonly Numbers numbers = new();
        private readonly News news = new();
        private readonly Dictionary<string, string> beside = new() { ["WeekLabel"] = "Week: 3", ["GoldLabel"] = "20", ["SuppliesLabel"] = "8", ["GeneralsLabel"] = "2", ["WitchesLabel"] = "2", ["HuntersLabel"] = "2", ["PigeonsLabel"] = "2" };
        private readonly List<KeyValuePair<string, string>> messages = new();  // picture and text
        private bool isOpen = true, isFree = true;
        private Window? panel, fight;  // as long as nothing in it changes the same one, as in the game; the armies of a battle

        public NumbersTests()
        {
            Assert.Empty(Heard());
        }

        [Fact]
        public void A_number_that_changes_without_a_message_is_told_once_as_it_stands()
        {
            beside["GoldLabel"] = "15";
            Assert.Equal(new[] { "15 gold" }, Heard());
            Assert.Empty(Heard());
            beside["GoldLabel"] = "20";
            Assert.Equal(new[] { "20 gold" }, Heard());
        }

        // As a week that begins, of which a caption tells the number.
        [Fact]
        public void All_that_changed_in_a_scene_is_told_when_the_king_is_free_and_then_only_as_it_is_by_then()
        {
            isFree = false;
            beside["GoldLabel"] = "33";
            Assert.Empty(Heard());
            (beside["WeekLabel"], beside["GoldLabel"], beside["GeneralsLabel"]) = ("Week: 4", "31", "3");
            Assert.Empty(Heard());
            isFree = true;
            Assert.Equal(new[] { "31 gold", "generals 3" }, Heard());
        }

        [Fact]
        public void What_a_message_tells_is_not_told_again_when_that_has_gone()
        {
            beside["GoldLabel"] = "15";
            Shows("GoldIcon", "-5");
            Assert.Equal(new[] { "-5 gold" }, Heard());
            beside["GoldLabel"] = "27";
            Shows("GoldIcon", "+12");
            Assert.Equal(new[] { "+12 gold" }, Heard());
            messages.Clear();
            Assert.Empty(Heard());
        }

        // The number and its message are not always there in the same frame.
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void It_does_not_matter_which_of_the_two_comes_a_frame_earlier(bool isNumberFirst)
        {
            void Number() => beside["GoldLabel"] = "15";
            void Message() => Shows("GoldIcon", "-5");
            (isNumberFirst ? Number : (Action)Message)();
            IEnumerable<string> heard = Heard(1);
            (isNumberFirst ? Message : (Action)Number)();
            heard = heard.Concat(Heard()).ToArray();
            messages.Clear();
            Assert.Equal(new[] { "-5 gold" }, heard.Concat(Heard()));
        }

        // The game takes the amount only as it shows the message, so of two in a row both have that of the last.
        [Fact]
        public void When_the_messages_do_not_add_up_the_number_itself_is_told_after_them()
        {
            beside["GoldLabel"] = "25";
            foreach (string amount in new[] { "-10", "+10" })
            {
                Shows("GoldIcon", amount);
                Assert.Equal(new[] { amount + " gold" }, Heard());
            }

            messages.Clear();
            Assert.Equal(new[] { "25 gold" }, Heard());
            Assert.Empty(Heard());
        }

        [Fact]
        public void When_a_message_told_of_a_change_that_is_not_there_the_number_itself_is_told_after_it()
        {
            Shows("GoldIcon", "-5");
            Assert.Equal(new[] { "-5 gold" }, Heard());
            messages.Clear();
            Assert.Equal(new[] { "20 gold" }, Heard());
            Assert.Empty(Heard());
        }

        [Theory]
        [InlineData("GoldLabel", "15", "GoldIcon", "-5", "10", "10 gold")]
        [InlineData("GeneralsLabel", "1", "GeneralSend", "General Sent", "0", "generals 0")]
        public void A_message_counts_only_for_the_change_it_told_of(string number, string first, string picture, string text, string second, string told)
        {
            beside[number] = first;
            Shows(picture, text);
            Assert.Single(Heard());
            messages.Clear();
            Assert.Empty(Heard());
            beside[number] = second;
            Assert.Equal(new[] { told }, Heard());
        }

        [Fact]
        public void As_long_as_there_is_any_message_another_can_come_that_tells_it()
        {
            (beside["GoldLabel"], beside["SuppliesLabel"]) = ("15", "9");
            Shows("QuestNew", "New Entry");
            Assert.Equal(new[] { "New Entry" }, Heard());
            Shows("GoldIcon", "-5");
            Assert.Equal(new[] { "-5 gold" }, Heard());
            messages.Clear();
            Assert.Equal(new[] { "9 supplies" }, Heard());
        }

        [Theory]
        [InlineData("GeneralHire", "GeneralsLabel")]
        [InlineData("GeneralSend", "GeneralsLabel")]
        [InlineData("GeneralReturn", "GeneralsLabel")]
        [InlineData("WitchHire", "WitchesLabel")]
        [InlineData("WitchSend", "WitchesLabel")]
        [InlineData("WitchReturn", "WitchesLabel")]
        [InlineData("HunterHire", "HuntersLabel")]
        [InlineData("HunterSend", "HuntersLabel")]
        [InlineData("HunterReturn", "HuntersLabel")]
        [InlineData("PigeonSend", "PigeonsLabel")]
        [InlineData("PigeonReturn", "PigeonsLabel")]
        public void A_message_without_an_amount_tells_of_its_own_number_and_of_no_other(string picture, string number)
        {
            Shows(picture, "General Sent (3 W)");
            Assert.Equal(new[] { "General Sent (3 W)" }, Heard());
            foreach (string kind in new[] { "GeneralsLabel", "WitchesLabel", "HuntersLabel", "PigeonsLabel" }) beside[kind] = "1";
            messages.Clear();
            Assert.Equal(new[] { "GeneralsLabel generals 1", "WitchesLabel witches 1", "HuntersLabel hunters 1", "PigeonsLabel pigeons 1" }.Select(one => one.Split(new[] { ' ' }, 2)).Where(one => one[0] != number).Select(one => one[1]), Heard());
        }

        [Fact]
        public void A_message_that_came_while_the_numbers_were_not_there_still_counts()
        {
            isOpen = false;
            Shows("GoldIcon", "-5");
            Assert.Equal(new[] { "-5 gold" }, Heard());
            messages.Clear();
            Assert.Empty(Heard());
            (isOpen, beside["GoldLabel"]) = (true, "15");
            Assert.Empty(Heard());
        }

        // It fades in for two seconds, while the king can be free already.
        [Fact]
        public void What_changed_in_silence_while_the_numbers_were_not_there_is_told_once_they_are()
        {
            (isOpen, beside["GoldLabel"]) = (false, "15");
            Assert.Empty(Heard());
            isOpen = true;
            Assert.Equal(new[] { "15 gold" }, Heard());
        }

        [Fact]
        public void In_another_game_nothing_changed()
        {
            isFree = false;
            Shows("GoldIcon", "-5");
            Assert.Equal(new[] { "-5 gold" }, Heard());
            messages.Clear();
            numbers.Forget();
            (isFree, beside["WeekLabel"], beside["GoldLabel"]) = (true, "Week: 9", "70");
            Assert.Empty(Heard());
            beside["GoldLabel"] = "65";
            Assert.Equal(new[] { "65 gold" }, Heard());
        }

        [Fact]
        public void The_armies_of_a_battle_are_news_at_once_and_are_not_told_again_when_the_king_is_free()
        {
            fight = Armies("1000");
            Assert.Equal(new[] { "against Radovia", "500 in the army of Davern", "1000 in the enemy army" }, Heard());
            (fight, isFree) = (Armies("960"), false);
            Assert.Equal(new[] { "960 in the enemy army" }, Heard());
            isFree = true;
            Assert.Empty(Heard());
        }

        [Fact]
        public void Every_number_beside_the_room_has_the_word_of_a_message()
        {
            HashSet<string> told = new(DataFile.Lines(GameWindow.Lines(Meanings.File)).SkipWhile(line => line != "[Notification Panel]").Skip(1).TakeWhile(line => line[0] != '[').Where(line => line.Contains('=')).Select(line => line.Split('=')[1].Trim()));
            Part root = Panel();
            var read = new Window(root, Of("Resource Panel").Meanings, GameWindow.Words);
            Assert.Equal(new[] { "GoldLabel", "SuppliesLabel", "ArmyLabel", "ContentLabel", "GeneralsLabel", "WitchesLabel", "HuntersLabel", "PigeonsLabel" }, read.Items.Where(item => item.Part.Words.Exists(told.Contains)).Select(item => item.Part.Name));
        }

        private void Shows(string picture, string text)
        {
            messages.Insert(0, new KeyValuePair<string, string>(picture, text));
        }

        // What is said in so many frames in which nothing changes.
        private string[] Heard(int frames = 3)
        {
            var open = new List<Window> { Side() };
            var now = new Window(Panel(), Of("Resource Panel").Meanings, GameWindow.Words);
            if (panel?.AllText != now.AllText) panel = now;
            if (isOpen) open.Add(panel);
            if (fight != null) open.Add(fight);
            var heard = new List<Item>();
            for (int frame = 0; frame < frames; frame++)
            {
                List<Item> shown = news.Look(open);
                heard.AddRange(shown);
                heard.AddRange(numbers.Look(open, shown, isFree));
            }

            return heard.Select(item => item.Text).ToArray();
        }

        private static Window Armies(string theirs)
        {
            Part root = Of("Battle GUI").Root;
            GameWindow.Remove(root, "AtanaSymbol");
            (root.Named("DavernArmy").Text, root.Named("EnemyArmy").Text) = ("500", theirs);
            return new Window(root, Of("Battle GUI").Meanings, GameWindow.Words) { Opened = 1 };
        }

        private Part Panel()
        {
            Part root = Of("Resource Panel").Root;
            GameWindow.Remove(root, "ResourceCover");
            foreach (KeyValuePair<string, string> number in beside) root.Named(number.Key).Text = number.Value;
            return root;
        }

        // The newest lies on top, and two that say the same are two.
        private Window Side()
        {
            Part root = Of("Notification Panel").Root;
            root.Parts.AddRange(messages.Select((message, at) =>
            {
                Part row = Of("Notification Panel").Rows.Single();
                row.Named("NotificationImage").Thing = messages.Count - at;
                row.Named("Icon").Picture = message.Key;
                row.Named("Text").Text = message.Value;
                return row;
            }));
            return new Window(root, Of("Notification Panel").Meanings, GameWindow.Words);
        }

        private static GameWindow Of(string title)
        {
            return GameWindow.All.Single(window => window.Title == title);
        }
    }
}
