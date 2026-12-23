// What each key does. The keys themselves stand in the loader's settings file, where a player can change them.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace YesYourGraceAccess
{
    // By the name it has in the settings file, with the key it is from the start.
    internal enum Key
    {
        Up = KeyCode.UpArrow, Down = KeyCode.DownArrow, First = KeyCode.Home, Last = KeyCode.End, Press = KeyCode.Return, Less = KeyCode.LeftArrow, More = KeyCode.RightArrow,
        Aside = KeyCode.Tab, LookOrPutBack = KeyCode.Backspace,
    }

    internal sealed class Keys
    {
        private static readonly KeyCode[] ofWindows = { KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.LeftWindows, KeyCode.RightWindows };
        private readonly Dictionary<Key, ConfigEntry<KeyboardShortcut>> chosen;

        public Keys(ConfigFile settings)
        {
            chosen = Enum.GetValues(typeof(Key)).Cast<Key>().ToDictionary(key => key, key => settings.Bind(nameof(Keys), key.ToString(), new KeyboardShortcut((KeyCode)key)));
        }

        // The key that goes down in this frame, if any.
        public Key? Pressed()
        {
            return chosen.Keys.Where(IsDown).Select(key => (Key?)key).FirstOrDefault();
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

        // The loader's own IsDown refuses a key as long as any other is held: Ctrl, which silences NVDA, or the
        // arrow before it. With Alt or its own key held down it is for Windows: Alt and Tab go to another program.
        private bool IsDown(Key key)
        {
            KeyboardShortcut keys = chosen[key].Value;
            return Input.GetKeyDown(keys.MainKey) && keys.Modifiers.All(held => Input.GetKey(held)) && !ofWindows.Except(keys.Modifiers).Any(held => Input.GetKey(held));
        }
    }
}
