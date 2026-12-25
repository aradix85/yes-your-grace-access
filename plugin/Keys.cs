// What each key does. The keys themselves stand in the loader's settings file, where a player can change them, and the list of
// keys that is read out is made of that.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace YesYourGraceAccess
{
    // By the name it has in the settings file, in the order of the list. From the petitioner to the end of the week a key goes
    // straight to something, which meanings.txt names.
    internal enum Key
    {
        Up, Down, First, Last, Press, Less, More, Aside, LookOrPutBack, Petitioner, Throne, CastleMap, Archives, Map, Allies, EndWeek, Help,
    }

    internal sealed class Keys
    {
        public const KeyCode OfTheGame = KeyCode.Escape;
        private static readonly KeyCode[] ofWindows = { KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.LeftWindows, KeyCode.RightWindows };
        private static readonly Dictionary<Key, KeyCode> fromTheStart = new()
        {
            [Key.Up] = KeyCode.UpArrow, [Key.Down] = KeyCode.DownArrow, [Key.First] = KeyCode.Home, [Key.Last] = KeyCode.End, [Key.Press] = KeyCode.Return,
            [Key.Less] = KeyCode.LeftArrow, [Key.More] = KeyCode.RightArrow, [Key.Aside] = KeyCode.Tab, [Key.LookOrPutBack] = KeyCode.Backspace,
            [Key.Petitioner] = KeyCode.P, [Key.Throne] = KeyCode.T, [Key.CastleMap] = KeyCode.C, [Key.Archives] = KeyCode.A, [Key.Map] = KeyCode.M, [Key.Allies] = KeyCode.L,
            [Key.EndWeek] = KeyCode.N, [Key.Help] = KeyCode.F1,
        };

        private readonly Dictionary<Key, ConfigEntry<KeyboardShortcut>> chosen;
        private readonly Words words;

        public Keys(ConfigFile settings, Words words)
        {
            this.words = words;
            chosen = fromTheStart.ToDictionary(one => one.Key, one => settings.Bind(nameof(Keys), one.Key.ToString(), new KeyboardShortcut(one.Value), Does(one.Key)));
        }

        // The key that goes down in this frame, if any. One with Ctrl goes before the same without, which goes down too.
        public Key? Pressed()
        {
            return chosen.Keys.Where(IsDown).OrderByDescending(key => chosen[key].Value.Modifiers.Count()).Select(key => (Key?)key).FirstOrDefault();
        }

        // The item one comes to by a key, if any.
        public static Item? Walk(Place place, Key key)
        {
            return key switch
            {
                Key.Up => place.Move(-1),
                Key.Down => place.Move(1),
                Key.First => place.To(0),
                Key.Last => place.To(place.Window.Items.Count - 1),
                _ => null,
            };
        }

        // All keys with what they do, as a message of our own, with the one of the game itself at the end. No window of the game
        // has its number.
        public Window List()
        {
            Part Line(string called, Enum key) => new() { Text = words.With(Word.Line, called, Does(key)) };
            var list = new Part { Parts = { new Part { IsTitle = true, Words = { nameof(Word.Keys) } } } };
            list.Parts.AddRange(chosen.Select(one => Line(Called(one.Value.Value), one.Key)));
            list.Parts.Add(Line(words.Called(OfTheGame), OfTheGame));
            list.Parts.Add(new Part { Role = Role.Button, Words = { nameof(Word.Close) } });
            return new Window(list, new Meanings(new string[0]), words) { Opened = int.MaxValue };
        }

        private string Does(Enum key)
        {
            return words[nameof(Key) + key];
        }

        private string Called(KeyboardShortcut keys)
        {
            return string.Join(" ", keys.Modifiers.Concat(new[] { keys.MainKey }).Select(key => words.Called(key)).ToArray());
        }

        // The loader's own IsDown refuses a key as long as any other is held: Ctrl, which silences NVDA, or the
        // arrow before it. With Alt or its own key held down it is for Windows: Alt and Tab go to another program.
        private bool IsDown(Key key)
        {
            KeyboardShortcut keys = chosen[key].Value;
            return Input.GetKeyDown(keys.MainKey) && keys.Modifiers.All(held => Input.GetKey(held)) && !ofWindows.Except(keys.Modifiers).Any(held => Input.GetKey(held));
        }
    }
}
