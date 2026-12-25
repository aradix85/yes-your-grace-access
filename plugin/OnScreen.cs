// How the game stands on the screen: it starts in a window, beside NVDA and other programs, and after that it is as the player has
// it in the options. The game's own options, as they first open, do not show how it stands but go to full screen and to the size of the desktop.
using System;
using System.Linq;
using System.Reflection;
using AC;
using HarmonyLib;
using UnityEngine;

namespace YesYourGraceAccess
{
    internal static class OnScreen
    {
        private static Action<GameOptions> open = null!;
        private const int Width = 1280, Height = 720;  // a size every screen has room for, and mostly one of the options

        // Has no name that can be asked for here, since it is the only one the game keeps to itself.
        public static MethodInfo OptionsOpen => AccessTools.GetDeclaredMethods(typeof(GameOptions)).Single(method => method.IsPrivate);

        // Unity remembers how the game stood when it ended: a window keeps the size the player chose.
        public static void StartInWindow()
        {
            if (Screen.fullScreen) Screen.SetResolution(Width, Height, false);
        }

        // Hears of the options as they first open, when the game has filled them.
        public static void Listen(Harmony harmony, Action<GameOptions> open)
        {
            OnScreen.open = open;
            harmony.Patch(OptionsOpen, postfix: new HarmonyMethod(typeof(OnScreen), nameof(Open)));
        }

        // The picture of the game has to be 1.778 wide, which none of the sizes it offers is to the last decimal, and at any other the
        // engine writes a warning in the log in every frame, some 100 KB a second. Its own switch for a finished game ends that.
        public static void KeepLogSmall()
        {
            KickStarter.settingsManager.showDebugLogs = ShowDebugLogs.Never;
        }

        // At every opening, since Alt with Enter changes it too, and before the game carries out what the box says.
        public static void Opens(Menu menu)
        {
            foreach (GameOptions options in menu.RuntimeCanvas.GetComponentsInChildren<GameOptions>()) options.fullscreenToggle.isOn = Screen.fullScreen;
        }

        // Choosing a line of the list sets the size, also when it is done here, and a size that is not in the list chooses the first. Of
        // more in one frame the last counts, so the picture stays as it is.
        public static void KeepSize(GameOptions options)
        {
            options.resolutionDropdown.value = Array.FindLastIndex(Screen.resolutions, size => size.width == Screen.width && size.height == Screen.height);
            Screen.SetResolution(Screen.width, Screen.height, Screen.fullScreen);
        }

        private static void Open(GameOptions __instance)
        {
            open(__instance);
        }
    }
}
