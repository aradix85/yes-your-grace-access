// A silent game is a test that runs beside somebody's own work, so that neither disturbs the other:
// no sound, no speech or braille (Layer.cs), no real keys, no mouse, and its saves and options in a
// folder of its own.
using System.Globalization;
using System.IO;
using System.Linq;
using AC;
using FMODUnity;
using HarmonyLib;
using UnityEngine;

namespace YesYourGraceBridge
{
    internal static class Trial
    {
        public static readonly string Saves = Path.Combine(Channel.Work, "saves");
        private static Vector3 mouse = new(-1, -1, 0);  // beside the window until it is put somewhere

        public static bool Silent { get; private set; }

        public static void Begin(Harmony harmony)
        {
            Silent = true;
            Directory.CreateDirectory(Saves);
            harmony.Patch(AccessTools.Method(typeof(SaveFileHandler_SystemFile), "GetSaveDirectory"), new HarmonyMethod(typeof(Trial), nameof(OwnFolder)));
            // Not through the property: that reads the options at once, and the game is not that far yet.
            AccessTools.Field(typeof(Options), "optionsFileHandlerOverride").SetValue(null, new TrialOptions());
            // Our layer is silent as long as another program is in front, and a trial never is.
            harmony.Patch(AccessTools.PropertyGetter(typeof(Application), nameof(Application.isFocused)), postfix: new HarmonyMethod(typeof(Trial), nameof(Yes)));
            harmony.Patch(AccessTools.PropertyGetter(typeof(Input), nameof(Input.mousePosition)), postfix: new HarmonyMethod(typeof(Trial), nameof(Pointer)));
            // The game goes full screen by itself once its options are there, and that takes the foreground.
            harmony.Patch(AccessTools.PropertySetter(typeof(Screen), nameof(Screen.fullScreen)), new HarmonyMethod(typeof(Trial), nameof(Windowed)));
            foreach (string button in new[] { "GetMouseButton", "GetMouseButtonDown", "GetMouseButtonUp" })
                harmony.Patch(AccessTools.Method(typeof(Input), button), postfix: new HarmonyMethod(typeof(Trial), nameof(No)));
        }

        // The game loads its sounds after the bridge and sets its volumes itself, so this is held.
        public static void Hold()
        {
            if (!Silent) return;
            if (RuntimeManager.IsInitialized) RuntimeManager.MuteAllEvents(true);
            AudioListener.volume = 0;
        }

        // "960 540": where the pointer rests, in points from the lower left corner of the window.
        public static object Mouse(string place)
        {
            float[] parts = place.Split(' ').Select(part => float.Parse(part, CultureInfo.InvariantCulture)).ToArray();
            mouse = new Vector3(parts[0], parts[1], 0);
            return "the pointer rests at " + place;
        }

        private static bool OwnFolder(ref string __result)
        {
            __result = Saves;
            return false;
        }

        private static void Pointer(ref Vector3 __result) => __result = mouse;
        private static void Windowed(ref bool value) => value = false;
        private static void Yes(ref bool __result) => __result = true;
        private static void No(ref bool __result) => __result = false;
    }

    // Adventure Creator keeps options in the registry and lets that be replaced: here one file per profile.
    internal sealed class TrialOptions : iOptionsFileHandler
    {
        private int active;

        private static string Path(int profile) => System.IO.Path.Combine(Trial.Saves, "options-" + profile + ".txt");

        public void SaveOptions(int profileID, string dataString, bool showLog) => File.WriteAllText(Path(profileID), dataString);
        public string LoadOptions(int profileID, bool showLog) => DoesProfileExist(profileID) ? File.ReadAllText(Path(profileID)) : "";
        public void DeleteOptions(int profileID) => File.Delete(Path(profileID));
        public int GetActiveProfile() => active;
        public void SetActiveProfile(int profileID) => active = profileID;
        public bool DoesProfileExist(int profileID) => File.Exists(Path(profileID));
    }
}
