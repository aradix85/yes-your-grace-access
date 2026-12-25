// The keys as a player has them who changed none, and the list of them that is read out.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class KeysTests
    {
        private readonly ConfigFile settings = new(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()), false) { SaveOnConfigSet = false };
        private readonly Keys keys;

        public KeysTests()
        {
            keys = new Keys(settings, GameWindow.Words);
        }

        // Alt with a letter is for the menus of Windows, and the numpad is for NVDA.
        [Fact]
        public void Every_key_is_one_alone_and_none_is_used_twice()
        {
            Assert.Equal(Enum.GetNames(typeof(Key)).OrderBy(name => name, StringComparer.Ordinal), settings.Keys.Select(one => one.Key).OrderBy(name => name, StringComparer.Ordinal));
            KeyCode[] all = settings.Keys.Select(Chosen).Select(one => one.MainKey).ToArray();
            Assert.Equal(all.Distinct(), all);
            Assert.DoesNotContain(settings.Keys.Select(Chosen), one => one.Modifiers.Any());
            Assert.DoesNotContain(all, key => key.ToString().Contains("Alt") || key.ToString().StartsWith("Keypad", StringComparison.Ordinal) || key is KeyCode.None or KeyCode.Escape);
        }

        [Fact]
        public void The_settings_say_what_each_key_does()
        {
            Assert.All(settings.Keys, one => Assert.Equal(GameWindow.Words["Key" + one.Key], settings[one].Description.Description));
        }

        // Said whole as it opens, gone through one by one, and closed by Enter wherever one is in it.
        [Fact]
        public void The_list_is_a_message_with_every_key_and_the_one_of_the_game()
        {
            Window list = keys.List();
            Assert.Equal("Keys", list.Title);
            Assert.True(list.IsMessage);
            Assert.Equal(new[]
            {
                "up arrow: previous item", "down arrow: next item", "home: first item", "end: last item", "enter: uses what was read out last, or goes on in a talk", "left arrow: a volume down", "right arrow: a volume up",
                "tab: to what you have and carry, to your tasks, in a battle or a siege to the two armies, and back to the room", "backspace: puts back what is in your hand, or looks at what you carry",
                "P: calls the first of those who wait, when you sit on the throne", "T: sits down on the throne or stands up", "C: walks to the castle map, or closes it",
                "A: opens or closes the archives", "M: opens or closes the map", "L: opens or closes the allies", "N: goes to the end of the week, and right after that once more ends it",
                "F1: opens or closes this list", "escape: closes a window, or opens the menu", "close",
            }, list.Items.Select(item => item.Text));
        }

        [Fact]
        public void The_front_page_has_the_same_list()
        {
            string[] page = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "README.md"));
            Assert.Equal(keys.List().Items.Select(item => item.Text).Where(text => text != "close"), page.Where(line => line.StartsWith("- ", StringComparison.Ordinal)).Select(line => line.Substring(2)));
        }

        [Fact]
        public void The_list_calls_a_key_as_the_player_has_it_now()
        {
            foreach (ConfigDefinition one in settings.Keys.Where(one => one.Key == nameof(Key.Throne))) settings[one].BoxedValue = new KeyboardShortcut(KeyCode.Return, KeyCode.LeftControl);
            foreach (ConfigDefinition one in settings.Keys.Where(one => one.Key == nameof(Key.Map))) settings[one].BoxedValue = KeyboardShortcut.Empty;
            IEnumerable<string> list = keys.List().Items.Select(item => item.Text);
            Assert.Contains("LeftControl enter: " + GameWindow.Words["KeyThrone"], list);
            Assert.Contains("no key: " + GameWindow.Words["KeyMap"], list);
        }

        // Of the places to walk into all lead to the castle map, and of the doors those that do not lead up or down.
        [Fact]
        public void One_key_knows_every_way_out_to_the_castle_map()
        {
            foreach (GameWindow room in GameWindow.Rooms)
            {
                IEnumerable<string> ways = room.Root.Parts.Where(part => part.Role == Role.Way || (part.Text == "Door" && part.Name is not ("BottomDoors" or "TopDoors"))).Select(part => part.Name);
                Assert.Equal(Array.Empty<string>(), ways.Where(name => room.Meanings.Find(Meaning.Key, name)?[0] != nameof(Key.CastleMap)).Select(name => room.Title + " " + name));
            }
        }

        private KeyboardShortcut Chosen(ConfigDefinition one)
        {
            return (KeyboardShortcut)settings[one].BoxedValue;
        }
    }
}
