// The accessibility layer as the workbench sees it: every text it sends to the screen reader, whether that
// gets there, and the lists its keys walk through. Found by name, so the bridge also runs without it. In the
// log a text is `say`; `cancel` before it means it cut off what was being said.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AC;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace YesYourGraceBridge
{
    internal static class Layer
    {
        private static Traverse? windows, rooms, attention;
        private static float seconds, until;  // how long a text takes in a trial, and when the last one is done

        public static void Listen(Harmony harmony)
        {
            if (!Chainloader.PluginInfos.TryGetValue("aradix85.yesyourgraceaccess", out PluginInfo layer)) return;
            windows = Traverse.Create(layer.Instance).Field("windows");
            rooms = Traverse.Create(layer.Instance).Field("rooms");
            attention = Traverse.Create(layer.Instance).Field("layer").Field("attention");
            Type nvda = AccessTools.TypeByName("YesYourGraceAccess.Nvda");
            harmony.Patch(AccessTools.Method(nvda, "Queue"), new HarmonyMethod(typeof(Layer), nameof(Said)));
            harmony.Patch(AccessTools.Method(nvda, "Stop"), new HarmonyMethod(typeof(Layer), nameof(Stopped)));
            if (Trial.Silent) Traverse.Create(layer.Instance).Field("nvda").Field("isSpeaking").SetValue((Func<bool>)(() => Time.realtimeSinceStartup < until));
        }

        // Every open window as the layer reads it, by the name it has in the game; `speaks` is whether it says itself as it
        // opens, and `opening` how many of its items then.
        public static object Lists(string _)
        {
            Dictionary<int, string> names = windows!.Field("opened").GetValue<Dictionary<Menu, int>>().ToDictionary(menu => menu.Value, menu => menu.Key.title);
            return windows.Method("Read").GetValue<IEnumerable>().Cast<object>().Select(window =>
            {
                Dictionary<string, object?> told = Told(window);
                Traverse one = Traverse.Create(window);
                told["window"] = names[one.Property("Opened").GetValue<int>()];
                told["speaks"] = !(one.Property("IsBeside").GetValue<bool>() && one.Property("HasControl").GetValue<bool>()) && !one.Property("PassesClick").GetValue<bool>();
                told["opening"] = one.Property("Opening").Property("Count").GetValue();
                return told;
            }).ToList();
        }

        // The room as the layer reads it, null when there is none, or no layer.
        public static object? Room()
        {
            object? room = rooms?.Method("Read").GetValue();
            return room == null ? null : Told(room);
        }

        // The title and the items of a list. The one in front is marked, and in it the item where the player stands.
        private static Dictionary<string, object?> Told(object window)
        {
            object? place = attention!.Property("Front").GetValue(), at = place == null ? null : Traverse.Create(place).Property("At").GetValue();
            Traverse list = Traverse.Create(window);
            bool isFront = place != null && Traverse.Create(place).Property("Window").Property("Opened").GetValue<int>() == list.Property("Opened").GetValue<int>();
            return new Dictionary<string, object?>
            {
                ["front"] = isFront, ["title"] = list.Property("Title").GetValue(),
                ["items"] = list.Property("Items").GetValue<IEnumerable>().Cast<object>().Select(item => (isFront && item.Equals(at) ? "> " : "") + Traverse.Create(item).Property("Text").GetValue()).ToList(),
            };
        }

        // What the layer can say of its own, in the language of the game; {0} and {1} stand for what is put in.
        public static object Words(string _)
        {
            object words = windows!.Field("words").GetValue();
            return Traverse.Create(words).Field("words").GetValue<Dictionary<string, string>>().Keys.Select(name => AccessTools.Method(words.GetType(), "get_Item", new[] { typeof(string) }).Invoke(words, new object[] { name })).ToList();
        }

        // "2.5" lets a trial go on as if NVDA spoke two and a half seconds on each text, unless it is cut off. In a trial NVDA is
        // not asked, since what it says is not about the game; without this nothing given to it begins, so what waits for
        // quiet comes once the patience runs out.
        public static object Speaks(string length)
        {
            seconds = float.Parse(length, CultureInfo.InvariantCulture);
            until = 0;
            return seconds;
        }

        private static bool Said(string text)
        {
            EventLog.Note("say", text);
            until = Time.realtimeSinceStartup + seconds;
            return !Trial.Silent;
        }

        private static bool Stopped()
        {
            EventLog.Note("cancel", "");
            until = 0;
            return !Trial.Silent;
        }
    }
}
