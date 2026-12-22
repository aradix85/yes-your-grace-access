// The accessibility mod as the workbench sees it: every text it sends to the screen reader, whether
// that gets there, and the list its keys walk over. Found by name, so the bridge also runs without it.
// In the log a text is `say`; `cancel` before it means it cut off what was being said; `braille` is
// a text for the display that differs from the one just spoken.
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
        private static string spoken = "";

        public static void Listen(Harmony harmony)
        {
            navigator = AccessTools.TypeByName("YesYourGraceAccess.Nav.Navigator");
            Type speech = AccessTools.TypeByName("YesYourGraceAccess.Speech.UniversalSpeechBackend");
            if (speech == null) return;
            harmony.Patch(AccessTools.Method(speech, "Speak"), new HarmonyMethod(typeof(Layer), nameof(Spoken)));
            harmony.Patch(AccessTools.Method(speech, "Braille"), new HarmonyMethod(typeof(Layer), nameof(Brailled)));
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

        private static bool Spoken(string text, bool interrupt)
        {
            if (interrupt) EventLog.Note("cancel", "");
            EventLog.Note("say", text);
            spoken = text;
            return !Trial.Silent;
        }

        private static bool Brailled(string text)
        {
            if (text != spoken) EventLog.Note("braille", text);
            return !Trial.Silent;
        }
    }
}
