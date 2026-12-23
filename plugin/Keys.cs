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
        Up = KeyCode.UpArrow, Down = KeyCode.DownArrow, First = KeyCode.Home, Last = KeyCode.End,
    }

    internal sealed class Keys
    {
        private readonly Dictionary<Key, ConfigEntry<KeyboardShortcut>> chosen;

        public Keys(ConfigFile settings)
        {
            chosen = Enum.GetValues(typeof(Key)).Cast<Key>().ToDictionary(key => key, key => settings.Bind(nameof(Keys), key.ToString(), new KeyboardShortcut((KeyCode)key)));
        }

        // The item one comes to by the key that goes down in this frame, if any.
        public Item? Walk(Place place)
        {
            if (IsDown(Key.Up)) return place.Move(-1);
            if (IsDown(Key.Down)) return place.Move(1);
            if (IsDown(Key.First)) return place.To(0);
            return IsDown(Key.Last) ? place.To(place.Window.Items.Count - 1) : null;
        }

        // The loader's own IsDown refuses a key as long as any other is held: Ctrl, which silences NVDA, or the
        // arrow before it.
        private bool IsDown(Key key)
        {
            KeyboardShortcut keys = chosen[key].Value;
            return Input.GetKeyDown(keys.MainKey) && keys.Modifiers.All(held => Input.GetKey(held));
        }
    }
}
