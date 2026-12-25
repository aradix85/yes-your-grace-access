// All 36 windows of the game read with the plugin's own files. Four of them the game does not use.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class GameWindowTests
    {
        // What the makers left standing where the game writes something else while it is played.
        private static readonly string[] placeholders = { "Button", "New Text", "Option A", "text" };
        private static readonly string[] unused = { "Pause", "Options", "Profiles", "Debug Menu" };
        private static readonly string[] madeWhilePlaying = { "Blocker", "Dropdown List", nameof(Word.FurtherLeft), nameof(Word.FurtherRight), "BonfireStandingSoldier", "Pigeon_Idle" };  // those two begin in what their drawing starts with
        private static readonly string[] keyNames = { "UpArrow", "DownArrow", "LeftArrow", "RightArrow", "Home", "End", "Return", "Tab", "Backspace", "Escape", "None" };
        private static readonly Words silent = new(DataFile.Lines(GameWindow.Lines(Words.File)).Select(line => line.Split('=')[0] + "=" + (line.StartsWith(nameof(Word.Abbreviations), StringComparison.Ordinal) ? "Mr." : "")), number => "");

        [Fact]
        public void Without_our_files_every_control_is_one_item_and_no_text_is_lost_or_said_twice()
        {
            Assert.Equal(36, GameWindow.All.Count);
            foreach (GameWindow window in GameWindow.All)
            {
                Part root = window.Root;
                List<Item> items = new Window(root, new Meanings(Array.Empty<string>(), window.Title), silent).Items;
                Assert.Equal(root.All().Where(part => part.IsControl), items.Where(item => item.Part.IsControl).Select(item => item.Part));
                Assert.Equal(Letters(root.All().Select(part => part.Text)), Letters(items.Select(item => item.Text)));
            }
        }

        // Of 417 controls that do something, in all windows.
        [Fact]
        public void Without_our_files_186_controls_have_a_name()
        {
            List<Item> controls = GameWindow.All.SelectMany(window =>
                new Window(window.Root, new Meanings(Array.Empty<string>(), window.Title), silent).Items.Where(item => item.Part.IsControl && !window.Idle.Contains(item.Part.Name))).ToList();
            Assert.Equal((417, 186), (controls.Count, controls.Count(IsNamed)));
        }

        // Those without a name get it while the game is played: saved games, answers, the list of resolutions
        // and what is carried.
        [Fact]
        public void Every_control_has_a_name_or_gets_it_while_playing()
        {
            var filled = new Dictionary<string, int> { ["Game Options"] = 1, ["Save"] = 8, ["Load"] = 54, ["Conversation"] = 5, ["Resource Panel"] = 8 };
            Assert.Equal(filled, Used().ToDictionary(window => window.Title, window => Read(window).Items.Count(item => item.Part.IsControl && !IsNamed(item))).Where(window => window.Value > 0).ToDictionary(window => window.Key, window => window.Value));
        }

        // The heading of the tasks makes nine once they are unfolded.
        [Fact]
        public void Eight_windows_show_their_title_and_three_get_one_from_our_file()
        {
            var titles = new Dictionary<string, string>
            {
                ["Game Options"] = "OPTIONS", ["Save"] = "SAVE GAME", ["Load"] = "LOAD GAME", ["Map"] = "MAP", ["Quest Log"] = "ARCHIVES", ["Lord Panel"] = "ALLIES", ["Weekly Income"] = "OVERVIEW, WEEK: [var:0]",
                ["Evidence Table"] = "EVIDENCE", ["Castle Map"] = "Castle map", ["Main Menu"] = "Main Menu", ["Preferences"] = "Menu",
            };
            Assert.Equal(titles, GameWindow.All.Where(window => Read(window).Title.Length > 0).ToDictionary(window => window.Title, window => Read(window).Title));
        }

        [Theory]
        [InlineData("Confirm New Game", "Warning! Starting a new game will erase all of your previous save data. Are you sure you want to start a new game?")]
        [InlineData("Game Over Screen", "Captions")]
        [InlineData("Quest Log", "HEARINGS")]
        [InlineData("Main Menu", "Continue")]
        [InlineData("Letter", "header signature CONTINUE")]
        public void As_it_opens_a_window_says_the_text_on_top_or_its_first_item(string title, string said)
        {
            Assert.Equal(said, string.Join(" ", ReadWithRows(Of(title)).Opening.Select(item => item.Text)));
        }

        // The slider in the window of the answers is a clock that runs out.
        [Fact]
        public void The_controls_that_do_nothing_are_those_in_the_files()
        {
            IEnumerable<string> ours = GameWindow.All.SelectMany(window => window.Root.All().Where(part => part.IsControl && window.Meanings.Find(Meaning.Nothing, part.Name) != null).Select(part => window.Title + " " + part.Name));
            IEnumerable<string> idle = GameWindow.All.SelectMany(window => window.Idle.Select(name => window.Title + " " + name));
            Assert.Equal(8, idle.Count());
            Assert.Equal(idle.Concat(new[] { "Conversation Slider" }).OrderBy(name => name, StringComparer.Ordinal), ours.OrderBy(name => name, StringComparer.Ordinal));
        }

        [Fact]
        public void No_number_stands_without_a_word()
        {
            Assert.Empty(GameWindow.All.SelectMany(window => ReadWithRows(window).Items.SelectMany(item => Pieces(item)).Where(piece => piece.Any(char.IsDigit) && !piece.Any(char.IsLetter)).Select(piece => window.Title + " " + piece)));
        }

        [Fact]
        public void Every_picture_has_a_word_or_is_known_to_mean_nothing()
        {
            string[] decoration = GameWindow.Lines("decoration.txt");
            foreach (GameWindow window in GameWindow.All)
            {
                var nothing = new Meanings(decoration, window.Title);
                IEnumerable<string> said = window.Pictures.Where(name => window.Meanings.Find(Meaning.Picture, name) != null), known = window.Pictures.Where(name => nothing.Find(Meaning.Picture, name) != null);
                Assert.Equal(Array.Empty<string>(), window.Pictures.Except(said).Except(known).Select(name => window.Title + ": " + name));
                Assert.Equal(Array.Empty<string>(), said.Intersect(known).Select(name => window.Title + ": " + name));
            }
        }

        // From the start or after a step of a script, in its own scene or in what any scene shares.
        [Fact]
        public void How_everybody_can_stand_has_a_word_or_is_known_to_mean_nothing()
        {
            string[] decoration = GameWindow.Lines("decoration.txt");
            foreach (GameWindow room in GameWindow.Rooms)
            {
                var nothing = new Meanings(decoration, room.Title, nameof(Room));
                Assert.Equal(Array.Empty<string>(), room.Pictures.Where(name => room.Meanings.Find(Meaning.Picture, name) == null && nothing.Find(Meaning.Picture, name) == null).Select(name => room.Title + ": " + name));
            }
        }

        // A line for something that is not there is a slip of the pen, or a game that was changed.
        [Theory]
        [InlineData(Meanings.File)]
        [InlineData("decoration.txt")]
        public void Every_line_is_about_something_in_its_window(string file)
        {
            var absent = new List<string>();
            string section = "";
            foreach (string line in DataFile.Lines(GameWindow.Lines(file)))
            {
                if (line[0] == '[') section = line.Trim('[', ']');
                if (line[0] == '[' || section == nameof(Talk) || line.StartsWith("colour", StringComparison.Ordinal) || line.StartsWith("text", StringComparison.Ordinal)) continue; // tests\test_windows.py holds the colours to the files; a text comes while playing

                string[] sides = line.Split('='), thing = sides[0].Trim().Split(new[] { ' ' }, 2);
                List<GameWindow> windows = section == nameof(Room) ? GameWindow.Rooms : GameWindow.All.Concat(GameWindow.Rooms).Where(window => section == "*" || window.Title == section).ToList();
                HashSet<string> there = new((thing[0] == "picture" ? windows.SelectMany(window => window.Pictures) : windows.SelectMany(window => window.Rows.Concat(new[] { window.Root })).SelectMany(part => part.All()).Select(part => part.Name))
                    .Concat(thing[0] is "shows" or "people" or "picture" ? Steps(section).Select(step => step.Name) : Array.Empty<string>()));
                IEnumerable<string> names = thing.Skip(1).Concat(NamesObjects(line) ? sides.Skip(1).SelectMany(side => side.Split(',')).Select(name => name.Trim()) : Array.Empty<string>());
                if (windows.Count == 0 || names.Any(name => !there.Contains(name) && !madeWhilePlaying.Contains(name))) absent.Add(section + ": " + line);
            }

            Assert.Empty(absent);
        }

        // Every step of a script that starts an animation, shows an object or lets the picture slide.
        [Fact]
        public void Every_step_that_shows_something_has_a_sentence_or_is_known_to_mean_nothing()
        {
            string[] ours = GameWindow.Lines(Meanings.File), decoration = GameWindow.Lines("decoration.txt");
            foreach (string scene in GameWindow.Steps.Select(steps => steps.Key))
            {
                Meanings told = new(ours, scene, nameof(Room)), nothing = new(decoration, scene, nameof(Room));
                foreach (string name in GameWindow.Steps[scene].Where(step => step.IsSeen).Select(step => step.Name))
                    Assert.True(told.Find(Meaning.Shows, name) == null != (nothing.Find(Meaning.Shows, name) == null), scene + ": " + name);
            }
        }

        // Each is told by itself, in the order in which the game shows them, so none points back to another.
        [Fact]
        public void What_is_seen_is_told_in_whole_sentences()
        {
            IEnumerable<string> sentences = DataFile.Lines(GameWindow.Lines(Meanings.File)).Where(line => line.StartsWith("shows", StringComparison.Ordinal)).Select(line => GameWindow.Words[line.Split('=')[1].Trim()]);
            Assert.DoesNotContain(sentences, sentence => !Regex.IsMatch(sentence, @"^(?!(He|She|They|Then|It) )\p{Lu}.*\.$"));
        }

        // One from inside the game has a number in it, or a capital in the middle of a word.
        [Fact]
        public void Who_speaks_has_a_name_that_can_be_said()
        {
            string[] lines = GameWindow.Lines(Meanings.File);
            var talk = new Talk(new Meanings(lines, nameof(Talk)), GameWindow.Words);
            Assert.DoesNotContain(GameWindow.People.SelectMany(person => person.Select(shown => talk.Called(person.Key, () => shown))), said => Regex.IsMatch(said, @"^\W|^$|\d|\p{Ll}\p{Lu}"));
            Assert.Equal(new[] { "King Eryk", "Peasant", "Cook", "Voice outside the wall" }, new[] { "King Eryk", "Peasant2", "Cook", "OutsideTheWallCharacter" }.Select(name => talk.Called(name, () => GameWindow.People[name].Single())));

            IEnumerable<string> named = lines.SkipWhile(line => line != "[" + nameof(Talk) + "]").Skip(1).TakeWhile(line => line.Length > 0).Select(line => line.Split('=')[0].Trim().Split(new[] { ' ' }, 2)[1]);
            Assert.DoesNotContain(named, name => !GameWindow.People.Contains(name));
        }

        [Fact]
        public void Every_word_the_meanings_name_is_in_the_file_of_words_and_none_is_there_for_nothing()
        {
            IEnumerable<string> named = DataFile.Lines(GameWindow.Lines(Meanings.File)).Where(line => line[0] != '[' && line.Contains("=") && !NamesObjects(line) && !line.StartsWith("key", StringComparison.Ordinal))
                .SelectMany(line => line.Split('=')[1].Split(',')).Select(word => word.Trim()).Concat(Enum.GetNames(typeof(Word))).Concat(Enum.GetNames(typeof(Key)).Append("Escape").Select(key => nameof(Key) + key)).Concat(keyNames).Distinct();
            IEnumerable<string> there = DataFile.Lines(GameWindow.Lines(Words.File)).Select(line => line.Split('=')[0].Trim());
            Assert.Equal(named.OrderBy(name => name, StringComparer.Ordinal), there.OrderBy(name => name, StringComparer.Ordinal));
        }

        [Fact]
        public void The_button_to_close_or_to_cancel_comes_last_in_its_window_or_its_panel()
        {
            Assert.Equal("close", Read(Of("Castle Map")).Items.Last().Text);
            Assert.Equal("close", Read(Of("Lord Panel")).Items.Last().Text);
            Assert.Equal("CONTINUE", Read(Of("Letter")).Items.Last().Text);
            Assert.Equal("CANCEL", Read(Of("Confirm New Game")).Items.Last().Text);
            Assert.Equal("BACK", Read(Of("Intro Message")).Items.Last().Text);
            List<string> map = Read(Of("Map")).Items.Select(item => item.Text).ToList();
            Assert.Equal(new[] { "General", "Witch", "Hunter", "Cancel 2" }, map.GetRange(map.IndexOf("General"), 4));
        }

        // Each has the name of who is on it, and B&W when it is in grey. The one of Asalia and Maya together has only half of hers.
        [Fact]
        public void Who_is_in_a_picture_at_the_end_and_whether_in_colour_is_what_its_name_says()
        {
            List<Match> lines = GameWindow.Lines(Meanings.File).Select(line => Regex.Match(line, @"^picture (\w+)EndSlide(B&W)?_0 = (\w+), (\w+)$")).Where(line => line.Success).ToList();
            Assert.Equal(19, lines.Count);
            Assert.All(lines, line => Assert.Equal((line.Groups[1].Value, line.Groups[2].Success ? "InGrey" : "InColour"), (line.Groups[3].Value, line.Groups[4].Value)));
        }

        [Fact]
        public void The_options_are_read_as_they_look()
        {
            Assert.Equal(new[] { "Resolution, Option A", "Fullscreen, On", "V-Sync, On", "Music, 0 percent", "SFX, 0 percent", "Voices, 0 percent", "LANGUAGE", "BACK" }, AsPlayed("Game Options", root => GameWindow.Remove(root, "Template")));
        }

        // As the engine's Dropdown does it: a copy of the template with a copy of its item for each choice, and a button over
        // the rest of the window, which is gone before the list has faded out.
        [Fact]
        public void The_list_of_resolutions_is_all_there_is_as_long_as_it_is_open()
        {
            IEnumerable<string> Options(params string[] open) => AsPlayed("Game Options", root =>
            {
                GameWindow window = Of("Game Options");
                Part list = root.Named("Template"), content = list.All().First(part => part.Parts.Exists(under => under.Name == "Item"));
                list.Name = "Dropdown List";
                content.Parts.Clear();
                foreach (string size in new[] { "800 x 600", "1280 x 720" })
                {
                    Part item = window.Root.Named("Item");
                    item.Named("Item Label").Text = size;
                    item.IsOn = size == "1280 x 720";
                    content.Parts.Add(item);
                }

                root.Parts.AddRange(open.Select(name => new Part { Name = name, Role = Role.Button }));
            });
            Assert.Equal(new[] { "800 x 600", "1280 x 720, On", "close" }, Options("Blocker"));
            Assert.Equal(new[] { "Resolution, Option A", "Fullscreen, On" }, Options().Take(2));
        }

        [Fact]
        public void A_mark_on_the_castle_map_is_told_with_its_room()
        {
            string[] rooms = { "CastleWall", "Gardens", "CouncilChamber", "ThroneRoom", "ThronreRoom", "BedChamber", "Dungeon" };
            string[] marks = rooms.SelectMany(room => new[] { room + "Icon", room + "Opt", room + "Loc" }).Except(new[] { "GardensLoc", "GardensOpt", "ThroneRoomIcon" }).ToArray();
            Assert.Equal(new[] { "Castle Wall", "Gardens, a talk that is up to you, you are here", "Council Chamber", "Throne Room, you are needed here", "Bed Chamber", "Dungeon", "close" }, AsPlayed("Castle Map", root => GameWindow.Remove(root, marks)));
        }

        [Fact]
        public void A_place_on_the_map_says_whether_it_was_explored_and_equal_ones_are_counted()
        {
            IEnumerable<string> read = AsPlayed("Map", root =>
            {
                Part map = root.Named("ScrollRect").Named("MapBackground");
                map.Parts.RemoveAll(place => place.Name is not ("Grevno" or "Rue Location 1" or "Rue Location 2" or "Rue Location 3"));
                Part open = map.Named("Rue Location 2");
                map.Parts.Except(new[] { open }).ToList().ForEach(place => GameWindow.Remove(place, "LocationPanel"));
                open.IsOn = true;
                open.Picture = "LocationLabelUnExplored";
                open.Named("CharacterName").Text = "???";
                open.Named("CharacterAlliance").Text = "";
                GameWindow.Remove(root, "InviteButton", "InviteConfirmPanel", "ExploreConfirmPanel");
            });
            Assert.Equal(new[]
            {
                "GREVNO, explored, castle", "RUE LOCATION 1, explored, Rue Herb", "RUE LOCATION 2, unknown, not explored, Rue Herb, On", "Explore RUE LOCATION", "RUE LOCATION 3, explored, Rue Herb",
                "Select an agent type to explore location.", "turns to complete:", "General", "Witch", "Hunter", "Cancel", "close",
            }, read);
        }

        [Fact]
        public void A_lord_says_how_he_stands_and_his_invitation_says_whose_it_is()
        {
            IEnumerable<string> read = AsPlayed("Lord Panel", root =>
            {
                root.Named("Lords").Parts.RemoveAll(lord => lord.Name is not ("King Talys" or "Lord Etton"));
                GameWindow.Remove(root, "ResourcesText", "InfoPanel", "Special", "AwayImg", "DeadImg");
                Part talys = root.Named("King Talys"), etton = root.Named("Lord Etton");
                GameWindow.Remove(talys, "InviteImg");
                GameWindow.Remove(etton, "HasNewsIcon");
                etton.Named("Name").Colour = "46AA77";
                etton.Named("CharacterImg").Picture = "ArtLord(62x62)_8";
                etton.IsOn = true;
                root.Named("PigeonResource").Text = "0/1";
                root.Named("QuestReminder").Named("Text").Text = "He waits. It is cold.";
            });
            Assert.Equal(new[]
            {
                "KING TALYS, 100 gold, 100 supplies, 100 army, not met yet, news", "INVITE KING TALYS", "ETTON, 100 gold, 100 supplies, 100 army, ally, invited, On", "INVITE ETTON",
                "999 gold", "999 supplies", "999 army", "pigeons 0/1", "He waits.", "It is cold.", "DETAILS, close", "close",
            }, read);
        }

        [Fact]
        public void The_archives_say_which_section_is_open_and_which_entry_is_new()
        {
            IEnumerable<string> read = AsPlayed("Quest Log", (root, rows) =>
            {
                Part entry = Row(rows, "QuestEntry(Clone)"), fresh = Row(rows, "QuestEntry(Clone)");
                entry.Named("Text").Text = "The well\n";
                fresh.Named("Text").Text = "The bridge\n";
                fresh.Named("Text").Colour = "FAD567";
                root.Named("MainQuests").Parts.AddRange(new[] { fresh, entry });
                root.Named("FamilyQuestsText").IsOn = root.Named("SideQuestsText").IsOn = root.Named("CompletedQuestsText").IsOn = false;
                root.Named("QuestDescription").Text = "It is dry.\nNobody knows why.";
            });
            Assert.Equal(new[] { "HEARINGS", "MAIN ENTRIES, open", "The bridge, new", "The well", "PEOPLE NEEDS, closed", "FAMILY, closed", "COMPLETED ENTRIES, closed", "DETAILS", "It is dry.", "Nobody knows why.", "close" }, read);
        }

        [Fact]
        public void The_weekly_summary_says_a_row_at_once_and_a_bar_with_its_end()
        {
            IEnumerable<string> read = AsPlayed("Weekly Income", (root, rows) =>
            {
                Part taxes = Row(rows, "Transfer(Clone)"), away = Row(rows, "AgentPayment(Clone)");
                taxes.Named("Title").Text = "Taxes";
                taxes.Named("GoldValue").Text = "7";
                GameWindow.Remove(taxes, "ArmyValue", "ContentValue");
                away.Named("Value").Text = "3W";
                away.Named("Icon").Picture = "GeneralSend";
                root.Named("TransferParent").Parts.Add(taxes);
                root.Named("AgentParent").Parts.Add(away);
                root.Named("UpgradeParent").Parts.RemoveAll(upgrade => upgrade.Name != "Stables");
                root.Named("ArmyCurrent").Share = 0.45f;
                root.Named("SuppliesCurrent").Share = 0.13f;
                GameWindow.Remove(root, "TextBg", "RemaningTime");
                GameWindow.Remove(root.Named("ResourceSaving"), "PayToggle");
            });
            Assert.Equal(new[]
            {
                "TREASURY", "Taxes, 7 gold, -200 supplies", "UPGRADES", "Stables, -20 gold, Unlock 7 additional locations to explore on the map, Off", "AGENTS", "Stan - General, 3W, away, Off",
                "ARMY, 450 of 1000", "Army Upkeep:", "Pay, 5 supplies, On", "Resources Saved, crates, 1.3 of 10", "more", "less", "100 supplies",
                "Current Resources:", "-200 gold", "-200 supplies", "-200 army", "-200 contentment", "Save and Quit", "Save and Continue",
            }, read);
        }

        [Fact]
        public void A_battle_says_whose_each_army_is()
        {
            Assert.Equal(new[] { "against Atana", "1500 in the army of Davern", "1000 in the enemy army" }, AsPlayed("Battle GUI", root =>
            {
                GameWindow.Remove(root, "RadoviaSymbol");
                root.Named("DavernArmy").Text = "1500";
                root.Named("EnemyArmy").Text = "1000";
            }));
        }

        // The number is no page: it tells which of the ways this could have ended it is, and how many there are.
        [Fact]
        public void A_picture_at_the_end_says_who_is_in_colour_or_in_grey_and_which_ending_it_is()
        {
            IEnumerable<string> read = AsPlayed("End Slides", root =>
            {
                string[] shown = { "AudryBW", "DecisionText", "Text", "ContinueButton", "EndingNumber" };
                GameWindow.Remove(root, root.All().Select(part => part.Name).Except(shown).ToArray());
                (root.Named("DecisionText").Text, root.Named("EndingNumber").Text) = ("You lost the well:", "2/3");
                root.Parts.Find(part => part.Name == "Text").Text = "It was dry.\n\nNobody came.";
                root.Named("ContinueButton").Named("Text").Text = "Next";
            });
            Assert.Equal(new[] { "Audry, in grey", "You lost the well:", "It was dry.", "Nobody came.", "ending 2/3", "Next" }, read);
        }

        [Fact]
        public void In_the_prologue_the_covered_part_of_the_panel_is_not_told()
        {
            Assert.Equal(new[] { "ARCHIVES", "MAP", "ALLIES", "OPTIONS" }, AsPlayed("Resource Panel", root => GameWindow.Remove(root, "Inventory", "ShigtLeft", "ShigtRight", "AgentsButton")));
        }

        // The flower glows, in pictures that follow each other.
        [Theory]
        [InlineData("NextTurnActive_0")]
        [InlineData("NextTurnActive_3")]
        public void The_button_that_ends_the_week_has_its_name_whatever_picture_it_shows(string picture)
        {
            Assert.Equal("end the week", AsPlayed("Resource Panel", root =>
            {
                GameWindow.Remove(root, "ResourceCover", "NextTurnButtonInactive");
                root.Named("NextTurnButton").Picture = picture;
            }).Last());
        }

        // As the game switches them, and in the prologue a cover lies over both.
        [Theory]
        [InlineData("nobody is waiting any more", "ResourceCover", "NextTurnButtonInactive")]
        [InlineData("the week cannot end yet", "ResourceCover", "NextTurnButton")]
        [InlineData("", "NextTurnButton")]
        public void The_flower_that_opens_or_closes_is_a_sign_as_long_as_it_can_be_seen(string sign, params string[] gone)
        {
            GameWindow panel = GameWindow.All.Single(window => window.Title == "Resource Panel");
            Part root = panel.Root;
            GameWindow.Remove(root, gone);
            Assert.Equal(sign, string.Concat(new Window(root, panel.Meanings, GameWindow.Words).Signs));
        }

        // The heading hangs under the picture it belongs to.
        [Fact]
        public void The_credits_name_each_maker_with_what_they_did()
        {
            Assert.Equal(new[] { "Developed by, Brave At Night", "Published by, No More Robots", "FMOD", "Brave At Night team:" }, AsPlayed("Credits", root => { }).Take(4));
        }

        [Fact]
        public void The_answers_have_the_last_line_above_them_until_the_talk_ends()
        {
            var talk = new Talk(new Meanings(GameWindow.Lines(Meanings.File), nameof(Talk)), GameWindow.Words);
            IEnumerable<string> Answers() => AsPlayed("Conversation", root =>
            {
                GameWindow.Remove(root, "Option3", "Option4", "Option5");
                root.Named("Option1").Named("Text").Text = "Yes (5G).";
                root.Named("Option2").Named("Text").Text = "...";
                talk.StandAbove(root);
            });
            talk.Line("Peasant", "My king.", false);
            talk.Line("Cook", "Soup. Or bread?", false);
            talk.Line("Peasant", "I am hungry.", true);
            Assert.Equal(new[] { "Cook: Soup. Or bread?", "Yes (5G).", "Say nothing." }, Answers());
            talk.Ends();
            Assert.Equal(new[] { "Yes (5G).", "Say nothing." }, Answers());
        }

        [Fact]
        public void A_message_is_told_whole()
        {
            Assert.Equal(new[] { "-5 gold", "New Entry, also an entry updated" }, AsPlayed("Notification Panel", (root, rows) =>
            {
                Part gold = Row(rows, "Notification(Clone)"), entry = Row(rows, "Notification(Clone)");
                gold.Named("Icon").Picture = "GoldIcon";
                gold.Named("Text").Text = "-5";
                entry.Named("Icon").Picture = "QuestNewAndUpdate";
                entry.Named("Text").Text = "New Entry";
                root.Parts.AddRange(new[] { gold, entry });
            }));
        }

        // The game moves them off the screen and leaves them switched on.
        [Fact]
        public void The_tasks_are_told_under_their_switch_and_only_as_long_as_that_is_on()
        {
            IEnumerable<string> Tasks(bool isOpen) => AsPlayed("Tasks Panel", (root, rows) =>
            {
                Part task = Row(rows, "Task(Clone)");
                GameWindow.Remove(task, "Placeholder");
                task.Named("Text").Text = "feed the cat";
                root.Named("TasksParent").Parts.Insert(1, task);
                root.Named("TasksPanelToggle").IsOn = isOpen;
            });
            Assert.Equal(new[] { "tasks, open", "feed the cat", "delete", "Create a task" }, Tasks(true));
            Assert.Equal(new[] { "tasks, closed" }, Tasks(false));
        }

        // What a window says after the game has done its part in it.
        private static IEnumerable<string> AsPlayed(string title, Action<Part, Func<List<Part>>> play)
        {
            GameWindow window = GameWindow.All.Single(one => one.Title == title);
            Part root = window.Root;
            play(root, () => window.Rows);
            return new Window(root, window.Meanings, GameWindow.Words).Items.Select(item => item.Text);
        }

        private static IEnumerable<string> AsPlayed(string title, Action<Part> play)
        {
            return AsPlayed(title, (root, _) => play(root));
        }

        private static Part Row(Func<List<Part>> rows, string name)
        {
            return rows().Single(row => row.Name == name);
        }

        // Whether what stands after the equals sign is an object too, and no word.
        private static IEnumerable<(string Name, bool IsSeen)> Steps(string section)
        {
            return section == nameof(Room) ? GameWindow.Steps.SelectMany(steps => steps) : GameWindow.Steps[section].Concat(GameWindow.Steps[nameof(Room)]);
        }

        private static bool NamesObjects(string line)
        {
            return line.Split(' ')[0] is "label" or "bar" or "mark" or "of" or "tells" or "hides" or "folds" or "covers" or "people";
        }

        private static IEnumerable<GameWindow> Used()
        {
            return GameWindow.All.Where(window => !unused.Contains(window.Title));
        }

        private static GameWindow Of(string title)
        {
            return GameWindow.All.Single(window => window.Title == title);
        }

        private static Window Read(GameWindow window)
        {
            return ReadWithRows(window, 0);
        }

        // Without the two covers, or nothing of what lies under them would be tried.
        private static Window ReadWithRows(GameWindow window, int rows = int.MaxValue)
        {
            Part root = window.Root;
            GameWindow.Remove(root, "ResourceCover", "InfoPanel");
            root.Parts.AddRange(window.Rows.Take(rows));
            return new Window(root, window.Meanings, GameWindow.Words);
        }

        private static bool IsNamed(Item item)
        {
            return Pieces(item).Select(piece => placeholders.Aggregate(piece.TrimEnd('1', '2', ' '), (left, placeholder) => left.Replace(placeholder, ""))).Any(piece => piece is not ("" or "On" or "Off" or "open" or "closed") && !piece.EndsWith(" percent", StringComparison.Ordinal));
        }

        private static string[] Pieces(Item item)
        {
            return item.Text.Split(new[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
        }

        // In no order, since a control says its texts before those of a control inside it, and without the marks
        // between the pieces of an item and the numbers behind equal ones.
        private static string Letters(IEnumerable<string> texts)
        {
            return string.Concat(string.Concat(texts).Where(char.IsLetter).OrderBy(letter => letter));
        }
    }
}
