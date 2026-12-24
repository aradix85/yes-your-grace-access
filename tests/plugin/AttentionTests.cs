// Which list goes before, on the windows as the game's files hold them. What is open together, in which
// order and what goes before then is as it was in the running game, beside what a click of the mouse
// reached (22 December 2026).
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class AttentionTests
    {
        private const string Beside = "Resource Panel, Tasks Panel, Notification Panel, ";
        private readonly Attention attention = new();
        private readonly List<string> opened = new() { "", "Throne Room" };  // by the number of its opening
        private readonly Dictionary<string, Action<Part>> played = new();
        private bool isExplored;
        private string[] room = { "Audry", "Soldier", "Throne" };

        // The title of the list in front.
        private string? Front => attention.Front == null ? null : opened[attention.Front.Window.Opened];

        [Theory]
        [InlineData(true, Beside + "Castle Map, Text Prompt", "Text Prompt")]
        [InlineData(false, Beside + "Castle Map", "Castle Map")]
        [InlineData(false, Beside + "Map, Text Prompt", "Text Prompt")]
        [InlineData(false, Beside + "Map", "Map")]
        [InlineData(false, Beside + "Lord Panel, Text Prompt", "Text Prompt")]
        [InlineData(true, "Notification Panel, Weekly Income, Text Prompt", "Text Prompt")]
        [InlineData(false, "Notification Panel, Weekly Income", "Weekly Income")]
        [InlineData(false, "Notification Panel, Main Menu, Game Options", "Game Options")]
        [InlineData(false, "Notification Panel, Main Menu, Load", "Load")]
        [InlineData(false, "Notification Panel, Main Menu, Confirm New Game", "Confirm New Game")]
        [InlineData(false, Beside + "Load", "Load")]
        [InlineData(false, Beside + "Conversation", "Conversation")]
        [InlineData(false, Beside + "Quest Log", "Quest Log")]
        public void The_window_opened_last_that_takes_a_click_and_has_a_control_goes_before(bool scene, string open, string front)
        {
            Open(open);
            Look(scene);
            Assert.Equal(front, Front);
        }

        [Fact]
        public void A_window_without_a_control_or_that_lets_the_click_through_never_goes_before()
        {
            string[] none = { "Hotspot", "Captions Screen", "Cinematic Mode", "Battle GUI", "Splash Screens", "Tutorial Box", "Tutorial Controls", "Subtitles", "Notification Panel" };
            foreach (GameWindow window in GameWindow.All)
            {
                var one = new Attention();
                one.Look(null, new[] { Read(window, 1, false) });
                Assert.Equal(none.Contains(window.Title) || window.Title is "Resource Panel" or "Tasks Panel", one.Front == null);
            }
        }

        [Fact]
        public void Without_a_window_it_is_the_room_and_never_by_itself_what_lies_beside_it()
        {
            Look();
            Assert.Equal("Throne Room", Front);
            Open("Tasks Panel, Resource Panel");
            Look();
            Assert.Equal("Throne Room", Front);
            attention.Look(null, Windows(false));
            Assert.Null(attention.Front);
        }

        [Fact]
        public void One_goes_from_the_room_to_what_lies_beside_it_and_back_in_one_order()
        {
            Open("Tasks Panel, Resource Panel");
            Look();
            attention.Front!.To(1);
            foreach (string title in new[] { "Resource Panel", "Tasks Panel", "Throne Room", "Resource Panel" })
            {
                attention.Aside();
                Assert.Equal(title, Front);
                Look();
                Assert.Equal(title, Front);
            }

            Open("Quest Log");
            Look();
            attention.Aside();
            Assert.Equal("Quest Log", Front);
            Close("Quest Log");
            Look();
            Assert.Equal("Resource Panel", Front);
        }

        // A change of them is news of its own.
        [Fact]
        public void In_a_battle_one_goes_from_the_room_to_the_two_armies_and_back()
        {
            void Fight(string ours, string theirs) => played["Battle GUI"] = root =>
            {
                GameWindow.Remove(root, "AtanaSymbol");
                (root.Named("DavernArmy").Text, root.Named("EnemyArmy").Text) = (ours, theirs);
            };
            Fight("500", "1000");
            Open("Battle GUI, Notification Panel");
            Look();
            Assert.Equal("Throne Room", Front);
            Assert.Equal("against Radovia", attention.Aside()!.Arrive().Text);
            Look();
            Assert.Equal(new[] { "500 in the army of Davern", "1000 in the enemy army", null }, new[] { 1, 1, 1 }.Select(by => attention.Front!.Move(by)?.Text));
            Assert.Null(attention.Front!.Press());
            Fight("490", "960");
            Look();
            Assert.Equal("", Told());
            Assert.Equal(new[] { "960 in the enemy army" }, Here());
            attention.Aside();
            Assert.Equal("Throne Room", Front);
            attention.Aside();
            Close("Battle GUI");
            Look();
            Assert.Equal("Throne Room", Front);
        }

        [Fact]
        public void What_lies_beside_the_room_is_left_when_it_goes_away_or_another_room_comes()
        {
            Open("Resource Panel");
            Look();
            attention.Aside();
            Close("Resource Panel");
            Open("Resource Panel");
            Look();
            Assert.Equal("Throne Room", Front);

            attention.Aside();
            Look();
            Assert.Equal("Resource Panel", Front);
            opened[opened.IndexOf("Throne Room")] = "";
            opened.Add("Gardens");
            Look();
            Assert.Equal("Gardens", Front);
        }

        // As it is in the running game: what the mouse reaches of the resources with another window open. The answers cover it all.
        [Theory]
        [InlineData("Archives", "Resource Panel, Tasks Panel", true, "Resource Panel: ArchivesButton")]
        [InlineData("Archives", "Resource Panel, Quest Log", true, "Resource Panel: ArchivesButton")]
        [InlineData("Map", "Resource Panel, Quest Log", true, "Resource Panel: MapButton")]
        [InlineData("Map", "Resource Panel, Conversation", false, null)]
        [InlineData("Allies", "Resource Panel, Lord Panel", true, "Resource Panel: AlliesButton")]
        [InlineData("CastleMap", "Resource Panel, Castle Map", true, "Castle Map: CloseCastleMap")]
        [InlineData("EndWeek", "Resource Panel", true, "Resource Panel: NextTurnButton")]
        [InlineData("EndWeek", "Resource Panel", true, "Resource Panel: NextTurnButtonInactive", "NextTurnButtonInactive")]
        [InlineData("EndWeek", "Resource Panel", true, null, "ResourceCover, NextTurnButton")]
        [InlineData("EndWeek", "Resource Panel, Quest Log", true, null)]
        [InlineData("Throne", "Resource Panel", false, "Throne Room: ThroneHotspot")]
        [InlineData("Throne", "Resource Panel, Quest Log", true, null)]
        [InlineData("Archives", "Tasks Panel", true, null)]
        public void A_key_goes_straight_to_what_a_click_would_reach(string name, string open, bool isReached, string? there, string flower = "NextTurnButton")
        {
            var key = (Key)Enum.Parse(typeof(Key), name);
            GameWindow throneRoom = GameWindow.Rooms.Single(one => one.Title == "ThroneRoom");
            Window? With(bool scene)
            {
                var view = new View { Left = float.MinValue, Right = float.MaxValue, TakesClick = !scene };
                view.Found.AddRange(throneRoom.Root.Parts.Where(part => part.IsControl));
                attention.Look(new Room(throneRoom.Meanings, GameWindow.Words, -1).Read(view), Windows(scene));
                return attention.With(key, _ => isReached);
            }

            // One flower at a time, and in the prologue a cover over it.
            played["Resource Panel"] = root => GameWindow.Remove(root, new[] { "ResourceCover", "NextTurnButton", "NextTurnButtonInactive" }.Except(flower.Split(new[] { ", " }, StringSplitOptions.None)).ToArray());
            Open(open);
            Window? window = With(false);
            Assert.Equal(there, window == null ? null : (window.IsRoom ? "Throne Room" : opened[window.Opened]) + ": " + window.For(key)?.Name);
            Assert.Null(With(true));
        }

        // The game goes on under it, and its windows are there again when it goes.
        [Fact]
        public void The_list_of_keys_goes_before_every_window_as_long_as_it_is_open()
        {
            Window ours = Read(GameWindow.All.Single(window => window.Title == "Letter"), int.MaxValue, false);
            foreach (string open in new[] { "Resource Panel, Quest Log", "Castle Map" })
            {
                Open(open);
                attention.Look(null, Windows(false), ours);
                Assert.Same(ours, attention.Front!.Window);
            }

            Look();
            Assert.Equal("Castle Map", Front);
        }

        [Fact]
        public void When_nothing_takes_a_click_no_key_does_anything_and_the_place_is_kept_but_has_to_be_heard_again()
        {
            Look();
            attention.Front!.To(1);
            Look(true);
            Assert.Null(attention.Front);
            attention.Aside();
            Assert.Null(attention.Front);
            Look();
            Assert.Null(attention.Front!.Press());
            Assert.Equal(new[] { "Soldier" }, Here());
            Assert.Equal("Soldier", attention.Front.Press()?.Text);
        }

        [Fact]
        public void A_window_that_opens_again_begins_at_the_top_and_one_that_was_covered_where_it_was()
        {
            Open("Main Menu");
            Look();
            attention.Front!.To(3);
            string there = Here(3);
            Open("Game Options");
            Look();
            attention.Front.To(4);
            Close("Game Options");
            Look();
            Assert.Equal(new[] { there }, Here());
            Open("Game Options");
            Look();
            Assert.Equal(attention.Front.Window.Items[0].Text, Here().Single());
        }

        [Fact]
        public void A_message_during_a_scene_can_be_answered_and_the_next_one_is_heard_first()
        {
            Open(Beside + "Castle Map, Text Prompt");
            foreach (string text in new[] { "Choose a room.", "Choose a room." })
            {
                played["Text Prompt"] = root => root.Named("PromptText").Text = text;
                Look(true);
                Assert.Null(attention.Front!.Press());
                Assert.Equal(new[] { text, "Continue" }, Here());
                Look(true);
                Assert.Equal("PromptButton", attention.Front.Press()?.Part.Name);
                Close("Text Prompt");
                Look(true);
                Assert.Null(attention.Front);
                Open("Text Prompt");
            }

            Close("Text Prompt");
            Look();
            Assert.Equal(new[] { "Castle Wall, you are needed here, a talk that is up to you, you are here" }, Here());
        }

        [Fact]
        public void News_just_before_Enter_does_not_keep_it_from_pressing()
        {
            Look();
            Here();
            Open("Notification Panel, Captions Screen");
            Look();
            Assert.Equal("Audry", attention.Front!.Press()?.Text);
        }

        [Fact]
        public void A_window_that_opens_just_before_Enter_takes_no_press_unheard()
        {
            Look();
            Here();
            Open("Text Prompt");
            Look();
            Assert.Null(attention.Front!.Press());
        }

        // As the game does it: each panel opens in a scene of its own, the place stays open, and at the end both panels go
        // at once.
        [Fact]
        public void Sending_somebody_from_the_map_goes_through_the_panels_and_back_to_the_button_of_the_place()
        {
            Open(Beside + "Map");
            MapWith();
            Look();
            Told();
            Item place = attention.Front!.Window.Items.Single(item => item.Part.Name == "Beltoise");
            attention.Front.To(attention.Front.Window.Items.IndexOf(place));
            Assert.Equal("Beltoise", attention.Front.Press()?.Part.Name);

            MapWith("LocationPanel");
            Look();
            Told();
            Assert.Empty(Here());
            Assert.Equal("ExploreButton", attention.Front.Move(1)?.Part.Name);
            attention.Front.Press();

            Look(true);
            MapWith("LocationPanel", "ExplorePanel");
            Look(true);
            Look();
            Assert.Equal("Select an agent type to explore location. turns to complete: General", Told());
            attention.Front.Press();

            Look(true);
            MapWith("LocationPanel", "ExplorePanel", "ExploreConfirmPanel");
            Look();
            Assert.EndsWith("Confirm", Told(), StringComparison.Ordinal);
            attention.Front.Press();

            Open("Text Prompt");
            Look(true);
            Told();
            attention.Front.Press();
            Close("Text Prompt");
            Look(true);
            MapWith("LocationPanel");
            isExplored = true;
            Look();
            Assert.Equal("BELTOISE, explored. Explore BELTOISE", Told());
            Assert.Equal("ExploreButton", attention.Front.Press()?.Part.Name);
        }

        [Fact]
        public void A_refused_invitation_is_the_whole_list_and_leads_back_to_that_lord()
        {
            void Refused(bool isRefused) => played["Lord Panel"] = root => GameWindow.Remove(root, "QuestReminder", isRefused ? "Text" : "InfoPanel");
            Open(Beside + "Lord Panel");
            Refused(false);
            Look();
            Told();
            Item invite = attention.Front!.Window.Items.Where(item => item.Part.Name == "Invite").ElementAt(2);
            for (int time = 0; time < 2; time++)
            {
                attention.Front.To(attention.Front.Window.Items.IndexOf(invite));
                attention.Front.Press();
                Refused(true);
                Look();
                Assert.Null(attention.Front.Press());
                Assert.Equal("New Text. Confirm", Told());
                for (int down = 0; down < time; down++) Assert.Equal("New Text", attention.Front.Move(1)?.Text);
                Assert.Equal("ConfirmButton", attention.Front.Press()?.Part.Name);
                Refused(false);
                Look();
                Assert.Equal(invite.Text, Told());
            }
        }

        [Fact]
        public void An_entry_of_the_archives_says_its_text_also_when_that_stood_there_already()
        {
            Open("Quest Log");
            Part entry = GameWindow.All.Single(window => window.Title == "Quest Log").Rows.Single(row => row.Name == "QuestEntry(Clone)");
            played["Quest Log"] = root =>
            {
                root.Named("MainQuests").Parts.Add(entry);
                root.Named("QuestDescription").Text = "It is dry.";
            };
            Look();
            Told();
            attention.Front!.To(attention.Front.Window.Items.FindIndex(item => item.Part.Name == entry.Name));
            attention.Front.Press();
            Look();
            Assert.Equal("It is dry.", Told());
        }

        [Fact]
        public void Paging_through_what_is_carried_says_what_comes_and_stays_on_the_arrow()
        {
            void Carried(int first, params string[] gone) => played["Resource Panel"] = root =>
            {
                GameWindow.Remove(root, gone.Concat(new[] { "ResourceCover" }).ToArray());
                for (int slot = 0; slot < 8; slot++) Carry(root.Named("Slot " + (slot + 1)), "item " + (char)('a' + first + slot));
            };
            Open("Resource Panel");
            Carried(0, "ShigtLeft");
            Look();
            attention.Aside();
            Told();
            attention.Front!.To(attention.Front.Window.Items.FindIndex(item => item.Part.Name == "ShigtRight"));
            attention.Front.Press();
            Carried(1);
            Look();
            Assert.Equal("item i", Told());
            Assert.Equal("ShigtRight", attention.Front.Press()?.Part.Name);

            // The arrow back goes at the first page, and a thing that was used meanwhile is not where that leads.
            Told();
            attention.Front.To(attention.Front.Window.Items.FindIndex(item => item.Text == "item c"));
            attention.Front.Press();
            Told();
            attention.Front.To(attention.Front.Window.Items.FindIndex(item => item.Part.Name == "ShigtLeft"));
            attention.Front.Press();
            Carried(0, "ShigtLeft");
            Look();
            Assert.Equal("item a. items after these", Told());
        }

        [Fact]
        public void After_the_only_thing_that_was_carried_one_does_not_stand_on_the_end_of_the_week()
        {
            void Carried(params string[] gone) => played["Resource Panel"] = root =>
            {
                GameWindow.Remove(root, gone.Concat(new[] { "ResourceCover", "NextTurnButtonInactive", "ShigtLeft", "ShigtRight", "Slot 2", "Slot 3", "Slot 4", "Slot 5", "Slot 6", "Slot 7", "Slot 8" }).ToArray());
                root.Named("Inventory").Parts.ForEach(slot => Carry(slot, "Crown"));
            };
            Open("Resource Panel");
            Carried();
            Look();
            attention.Aside()!.Arrive();
            List<Item> items = attention.Front!.Window.Items;
            Assert.Equal("end the week", items.Last().Text);
            attention.Front.To(items.FindIndex(item => item.Text == "Crown"));
            attention.Front.Press();
            Look(true);
            Carried("Slot 1");
            Look();
            Assert.Equal("ARCHIVES", Told());
        }

        [Fact]
        public void What_comes_after_another_list_was_in_front_was_not_brought_by_the_button()
        {
            Look();
            Told();
            attention.Front!.Press();
            Look(true);
            Open("Conversation");
            Look();
            Close("Conversation");
            Look(true);
            room = new[] { "Audry", "Soldier", "Miller", "Banker", "Throne" };
            Look();
            Told();
            Assert.Equal(new[] { "Audry" }, Here());
        }

        [Fact]
        public void From_a_room_with_nothing_to_press_one_goes_aside_and_not_back_to_it_and_a_room_that_is_empty_for_a_while_keeps_its_place()
        {
            Open("Resource Panel, Tasks Panel");
            Look();
            attention.Front!.To(2);
            string[] full = room;
            room = Array.Empty<string>();
            Look();
            Assert.Null(attention.Front);
            foreach (string title in new[] { "Resource Panel", "Tasks Panel", "Resource Panel" })
            {
                attention.Aside();
                Look();
                Assert.Equal(title, Front);
            }

            room = full;
            Look();
            attention.Aside();
            attention.Aside();
            Assert.Equal(new[] { "Throne" }, Here());
        }

        private static Window Read(GameWindow window, int opened, bool scene, Action<Part>? play = null)
        {
            Part root = window.Root;
            play?.Invoke(root);
            return new Window(root, window.Meanings, GameWindow.Words) { Opened = opened, TakesClick = window.TakesClick(scene) };
        }

        // As the running game has it, with the name that the pointer shows.
        private static void Carry(Part slot, string name)
        {
            slot.Role = Role.Carried;
            slot.Thing = slot.Text = name;
        }

        // The map with these of its panels, the one of a place at Beltoise.
        private void MapWith(params string[] panels)
        {
            played["Map"] = root =>
            {
                Part place = root.Named("Beltoise"), its = place.Named("LocationPanel");
                GameWindow.Remove(root, new[] { "InviteConfirmPanel", "InviteButton", "ExplorePanel", "ExploreConfirmPanel" }.Except(panels).Concat(new[] { "LocationPanel" }).ToArray());
                if (panels.Contains("LocationPanel")) place.Parts.Add(its);
                place.Picture = isExplored ? "LocationLabelExplored" : "LocationLabelUnExplored";
            };
        }

        private void Open(string titles)
        {
            opened.AddRange(titles.Split(new[] { ", " }, StringSplitOptions.None));
        }

        private void Close(string title)
        {
            opened[opened.IndexOf(title)] = "";
        }

        private void Look(bool scene = false)
        {
            var root = new Part();
            root.Parts.AddRange(room.Select(name => new Part { Thing = name, Text = name, Role = Role.Thing }));
            int number = Math.Max(opened.IndexOf("Throne Room"), opened.IndexOf("Gardens"));
            attention.Look(new Window(root, new Meanings(Array.Empty<string>(), ""), GameWindow.Words) { Opened = number, TakesClick = !scene }, Windows(scene));
        }

        // Those that are open, in the order of the game's own list.
        private IEnumerable<Window> Windows(bool scene)
        {
            return GameWindow.All.Where(window => opened.Contains(window.Title)).Select(window => Read(window, opened.IndexOf(window.Title), scene, played.TryGetValue(window.Title, out Action<Part> play) ? play : null));
        }

        // What is said by itself once the list in front stands still.
        private string Told()
        {
            attention.Front!.Tell(null);
            return attention.Front.Tell(null);
        }

        private string[] Here()
        {
            return attention.Front!.Here().Select(item => item.Text).ToArray();
        }

        private string Here(int at)
        {
            return attention.Front!.Window.Items[at].Text;
        }
    }
}
