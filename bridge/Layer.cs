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
        private static Traverse? windows, attention;
        private static float seconds, until;  // how long a text takes in a trial, and when the last one is done

        public static void Listen(Harmony harmony)
        {
            if (!Chainloader.PluginInfos.TryGetValue("aradix85.yesyourgraceaccess", out PluginInfo layer)) return;
            windows = Traverse.Create(layer.Instance).Field("windows");
            attention = Traverse.Create(layer.Instance).Field("layer").Field("attention");
            Type nvda = AccessTools.TypeByName("YesYourGraceAccess.Nvda");
            harmony.Patch(AccessTools.Method(nvda, "Queue"), new HarmonyMethod(typeof(Layer), nameof(Said)));
            harmony.Patch(AccessTools.Method(nvda, "Stop"), new HarmonyMethod(typeof(Layer), nameof(Stopped)));
            if (Trial.Silent) Traverse.Create(layer.Instance).Field("nvda").Field("isSpeaking").SetValue((Func<bool>)(() => Time.realtimeSinceStartup < until));
        }

        // Every open window as the layer reads it, by the name it has in the game. The one in front is marked, and
        // in it the item where the player stands; `speaks` is whether it says itself as it opens, and `opening` how
        // many of its items then.
        public static object Lists(string _)
        {
            Dictionary<int, string> names = windows!.Field("opened").GetValue<Dictionary<Menu, int>>().ToDictionary(menu => menu.Value, menu => menu.Key.title);
            object? place = attention!.Property("Front").GetValue(), at = null;
            int front = 0;
            if (place != null)
            {
                front = Traverse.Create(place).Property("Window").Property("Opened").GetValue<int>();
                at = Traverse.Create(place).Property("At").GetValue();
            }

            return windows.Method("Read").GetValue<IEnumerable>().Cast<object>().Select(Traverse.Create).Select(window =>
            {
                int opened = window.Property("Opened").GetValue<int>();
                return new Dictionary<string, object?>
                {
                    ["window"] = names[opened], ["front"] = opened == front, ["title"] = window.Property("Title").GetValue(),
                    ["speaks"] = !window.Property("IsBeside").GetValue<bool>() && !window.Property("PassesClick").GetValue<bool>(),
                    ["opening"] = window.Property("Opening").Property("Count").GetValue(),
                    ["items"] = window.Property("Items").GetValue<IEnumerable>().Cast<object>().Select(item => (opened == front && item.Equals(at) ? "> " : "") + Traverse.Create(item).Property("Text").GetValue()).ToList(),
                };
            }).ToList();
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
