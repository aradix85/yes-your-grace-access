// Keys for a game that is not in front, at the one place where the game, Adventure Creator and the
// accessibility mod all look: Unity's own Input. "Return", "LeftShift+Return", "Space:3" (held for
// three seconds), or several in a row: "DownArrow DownArrow Return". A field to type in takes its keys
// from the window and not from Input, so it is given them itself, letters as "C A T" and always small.
//
// A key is down for exactly one frame, the one after it was asked, whichever script looks first in a
// frame. Real keys do not reach a silent game: see Trial.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace YesYourGraceBridge
{
    internal static class Keys
    {
        // The names under which the game's Input Manager knows a key (globalgamemanagers).
        private static readonly Dictionary<string, KeyCode[]> buttons = new()
        {
            ["Menu"] = new[] { KeyCode.Escape }, ["Cancel"] = new[] { KeyCode.Escape },
            ["Submit"] = new[] { KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space }, ["Jump"] = new[] { KeyCode.Space },
        };

        private sealed class Chord
        {
            public KeyCode[] Keys = new KeyCode[0];
            public float Seconds;
        }

        private static readonly Queue<Chord> waiting = new();
        private static KeyCode[] keys = new KeyCode[0];
        private static int first = -1, last = -1;
        private static float until;

        public static void Listen(Harmony harmony)
        {
            Patch(harmony, nameof(Input.GetKeyDown), nameof(KeyDown), typeof(KeyCode));
            Patch(harmony, nameof(Input.GetKey), nameof(Key), typeof(KeyCode));
            Patch(harmony, nameof(Input.GetKeyUp), nameof(KeyUp), typeof(KeyCode));
            Patch(harmony, nameof(Input.GetKeyDown), nameof(NamedDown), typeof(string));
            Patch(harmony, nameof(Input.GetKey), nameof(Named), typeof(string));
            Patch(harmony, nameof(Input.GetKeyUp), nameof(NamedUp), typeof(string));
            Patch(harmony, nameof(Input.GetButtonDown), nameof(ButtonDown), typeof(string));
            Patch(harmony, nameof(Input.GetButton), nameof(Button), typeof(string));
            Patch(harmony, nameof(Input.GetButtonUp), nameof(ButtonUp), typeof(string));
            Patch(harmony, "get_anyKeyDown", nameof(AnyDown));
            Patch(harmony, "get_anyKey", nameof(Any));
            harmony.Patch(AccessTools.Method(typeof(InputField), nameof(InputField.OnUpdateSelected)), new HarmonyMethod(typeof(Keys), nameof(Typed)));
        }

        private static void Patch(Harmony harmony, string method, string answer, params Type[] takes)
        {
            harmony.Patch(AccessTools.Method(typeof(Input), method, takes), postfix: new HarmonyMethod(typeof(Keys), answer));
        }

        public static object Press(string argument)
        {
            Chord[] chords = argument.Split(' ').Select(Parse).ToArray();
            foreach (Chord chord in chords) waiting.Enqueue(chord);
            return chords.Length + " pressed";
        }

        private static Chord Parse(string words)
        {
            string[] parts = words.Split(':');
            return new Chord
            {
                Keys = parts[0].Split('+').Select(name => (KeyCode)Enum.Parse(typeof(KeyCode), name)).ToArray(),
                Seconds = parts.Length > 1 ? float.Parse(parts[1], CultureInfo.InvariantCulture) : 0,
            };
        }

        // Once per frame: let go of a key whose time is over, and after that put the next one down.
        public static void Tick()
        {
            int now = Time.frameCount;
            if (last == int.MaxValue && now > first && Time.realtimeSinceStartup >= until) last = now;
            if (now <= last + 1 || waiting.Count == 0) return;
            Chord next = waiting.Dequeue();
            keys = next.Keys;
            first = now + 1;
            last = next.Seconds > 0 ? int.MaxValue : first;
            until = Time.realtimeSinceStartup + next.Seconds;
        }

        private static bool IsDown => Time.frameCount == first;
        private static bool IsHeld => Time.frameCount >= first && Time.frameCount <= last;
        private static bool IsUp => last != int.MaxValue && Time.frameCount == last + 1;

        private static bool Chosen(KeyCode key) => keys.Contains(key);
        private static bool Chosen(string name) => keys.Any(key => string.Equals(key.ToString(), name, StringComparison.OrdinalIgnoreCase));
        private static bool Bound(string button) => buttons.TryGetValue(button, out KeyCode[] bound) && bound.Any(Chosen);
        private static bool Real(bool pressed) => pressed && !Trial.Silent;

        private static void KeyDown(KeyCode key, ref bool __result) => __result = Real(__result) || (IsDown && Chosen(key));
        private static void Key(KeyCode key, ref bool __result) => __result = Real(__result) || (IsHeld && Chosen(key));
        private static void KeyUp(KeyCode key, ref bool __result) => __result = Real(__result) || (IsUp && Chosen(key));
        private static void NamedDown(string name, ref bool __result) => __result = Real(__result) || (IsDown && Chosen(name));
        private static void Named(string name, ref bool __result) => __result = Real(__result) || (IsHeld && Chosen(name));
        private static void NamedUp(string name, ref bool __result) => __result = Real(__result) || (IsUp && Chosen(name));
        private static void ButtonDown(string buttonName, ref bool __result) => __result = Real(__result) || (IsDown && Bound(buttonName));
        private static void Button(string buttonName, ref bool __result) => __result = Real(__result) || (IsHeld && Bound(buttonName));
        private static void ButtonUp(string buttonName, ref bool __result) => __result = Real(__result) || (IsUp && Bound(buttonName));
        // As the field does it with what it takes from the window, which in a silent game it does no more. The code of a key
        // that has a character is that character.
        private static bool Typed(InputField __instance)
        {
            if (!__instance.isFocused || !IsDown) return !Trial.Silent;
            foreach (KeyCode key in keys)
            {
                var pressed = new Event { type = EventType.KeyDown, keyCode = key, character = key < KeyCode.Delete ? (char)key : '\0' };
                object goes = AccessTools.Method(typeof(InputField), "KeyPressed").Invoke(__instance, new object[] { pressed });
                __instance.ForceLabelUpdate();
                if (goes.ToString() == "Finish") __instance.DeactivateInputField();
            }

            return !Trial.Silent;
        }

        private static void AnyDown(ref bool __result) => __result = Real(__result) || IsDown;
        private static void Any(ref bool __result) => __result = Real(__result) || IsHeld;
    }
}
