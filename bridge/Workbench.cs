// What the bridge can be asked, and what it can be told to do. Queries read and are always answered;
// actions change the game and are refused when stale, see Channel.cs. Everything here runs on the
// game's main thread, between two frames.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AC;
using HarmonyLib;
using UnityEngine;

namespace YesYourGraceBridge
{
    using Handlers = Dictionary<string, Func<string, object?>>;

    internal static class Workbench
    {
        public static readonly Handlers Queries = new()
        {
            ["alive"] = Alive, ["state"] = State.Now, ["room"] = State.Room, ["variables"] = State.Variables,
            ["drawn"] = Drawn.Windows, ["lists"] = Layer.Lists, ["words"] = Layer.Words, ["events"] = EventLog.After,
        };

        public static readonly Handlers Actions = new()
        {
            ["press"] = Keys.Press, ["mouse"] = Trial.Mouse, ["speaks"] = Layer.Speaks, ["run"] = Run, ["quit"] = Quit,
        };

        // What gets a line in the log whenever it changes.
        private static readonly Dictionary<string, Func<string>> watched = new()
        {
            ["scene"] = () => State.Scene, ["mode"] = () => State.Mode, ["menus"] = () => State.Menus, ["has"] = () => State.Has,
        };

        private static readonly Dictionary<string, string> seen = new();

        public static void Listen(Harmony harmony)
        {
            Keys.Listen(harmony);
            Layer.Listen(harmony);
            EventManager.OnStartSpeech_Alt += speech => EventLog.Note("line", State.Line(speech));
            EventManager.OnMenuTurnOn += (menu, instant) => Drawn.Opens(menu);
        }

        public static void Watch()
        {
            Keys.Tick();
            Trial.Hold();
            foreach (KeyValuePair<string, Func<string>> watch in watched)
            {
                string now = watch.Value();
                if (seen.TryGetValue(watch.Key, out string before) && now == before) continue;
                seen[watch.Key] = now;
                EventLog.Note(watch.Key, now);
            }
        }

        private static object Alive(string _) => new Dictionary<string, object?>
        {
            ["scene"] = State.Scene, ["mode"] = State.Mode, ["frame"] = Time.frameCount,
            ["seconds"] = Math.Round(Time.realtimeSinceStartup), ["silent"] = Trial.Silent,
        };

        // A library compiled on the session's side, tools\snippet.py; what stands after the first | is for its code.
        private static object? Run(string words)
        {
            string[] parts = words.Split(new[] { '|' }, 2);
            return Assembly.Load(File.ReadAllBytes(parts[0])).GetType("Snippet").GetMethod("Run").Invoke(null, new object[] { parts.Last() });
        }

        private static object Quit(string _)
        {
            Application.Quit();
            return "asked to stop";
        }
    }
}
