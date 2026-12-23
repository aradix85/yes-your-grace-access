// Where the loader and the engine come in.
using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.EventSystems;

namespace YesYourGraceAccess
{
    [BepInPlugin("aradix85.yesyourgraceaccess", "Yes, Your Grace Access", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private readonly Attention attention = new();
        private readonly News news = new();
        private readonly Nvda nvda = new(NativeMethods.Speak, NativeMethods.Braille, NativeMethods.Cancel);
        private Windows windows = null!;
        private Keys keys = null!;

        private void Awake()
        {
            if (NativeMethods.LoadLibrary(Beside(NativeMethods.Client)) == IntPtr.Zero) throw new FileNotFoundException(null, NativeMethods.Client);
            windows = new Windows(File.ReadAllLines(Beside(Meanings.File)), new Words(File.ReadAllLines(Beside(Words.File)), GameTexts.Get));
            keys = new Keys(Config);
            AC.EventManager.OnMenuTurnOn += (menu, _) => Guard(() => windows.Opens(menu));
        }

        // The windows of Unity walk with the arrows and press with Enter by themselves; with ours beside it every
        // key would work twice.
        private void Update()
        {
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
            if (Input.anyKeyDown) nvda.KeyPressed();
            List<Window> open = windows.Read();
            attention.Look(null, open);
            if (attention.Front is Place { IsNew: false } place && keys.Walk(place) is Item item) nvda.Replace(item.Text);
            if (news.Look(open) is { Length: > 0 } text) nvda.Queue(text);
            if (attention.Front is Place { IsNew: true } front && front.Opening() is string opening && !news.Covers(front.Window)) nvda.Queue(opening);
        }

        private string Beside(string file)
        {
            return Path.Combine(Path.GetDirectoryName(Info.Location), file);
        }

        // Around what the game calls of ours: a fault there would stop what the game was doing. What the engine
        // calls each frame needs none: it writes the fault in its own log and goes on.
        private void Guard(Action call)
        {
            try
            {
                call();
            }
            catch (Exception fault)
            {
                Logger.LogError(fault);
            }
        }
    }
}
