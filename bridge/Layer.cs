// The accessibility mod as the workbench sees it: every text it sends to the screen reader, whether
// that gets there, and the list its keys walk over. Found by name, so the bridge also runs without it.
// In the log a text is `say`; `cancel` before it means it cut off what was being said.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace YesYourGraceBridge
{
    internal static class Layer
    {
        private static Type? navigator;

        public static void Listen(Harmony harmony)
        {
            navigator = AccessTools.TypeByName("YesYourGraceAccess.Nav.Navigator");
            Type nvda = AccessTools.TypeByName("YesYourGraceAccess.Nvda");
            if (nvda == null) return;
            harmony.Patch(AccessTools.Method(nvda, "Queue"), new HarmonyMethod(typeof(Layer), nameof(Said)));
            harmony.Patch(AccessTools.Method(nvda, "Stop"), new HarmonyMethod(typeof(Layer), nameof(Stopped)));
        }

        // The mod's areas, each with what it holds; the current one and the item in it are marked.
        public static object Areas(string _)
        {
            Traverse mod = Traverse.Create(navigator);
            object current = mod.Property("Current").GetValue();
            object item = mod.Property("CurrentItem").GetValue();
            return mod.Property("Regions").GetValue<IEnumerable>().Cast<object>().Select(area => new Dictionary<string, object?>
            {
                ["area"] = Traverse.Create(area).Property("Title").GetValue(),
                ["current"] = area == current,
                ["items"] = (area == current ? mod.Field("_items") : Traverse.Create(area).Method("Build")).GetValue<IEnumerable>().Cast<object>()
                    .Select(thing => (thing == item ? "> " : "") + Traverse.Create(thing).Method("Label").GetValue()).ToList(),
            }).ToList();
        }

        private static bool Said(string text)
        {
            EventLog.Note("say", text);
            return !Trial.Silent;
        }

        private static bool Stopped()
        {
            EventLog.Note("cancel", "");
            return !Trial.Silent;
        }
    }
}
