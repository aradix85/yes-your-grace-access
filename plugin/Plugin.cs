// Where the loader and the engine come in.
using System;
using System.IO;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace YesYourGraceAccess
{
    [BepInPlugin("aradix85.yesyourgraceaccess", "Yes, Your Grace Access", "0.1.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        private const int Patience = 30;  // frames: half a second as the game usually runs
        private static readonly Harmony harmony = new(nameof(YesYourGraceAccess));
        private Nvda nvda = null!;
        private Layer layer = null!;
        private Windows windows = null!;
        private Rooms rooms = null!;
        private Films films = null!;
        private Hand hand = null!;
        private Keys keys = null!;

        private void Awake()
        {
            if (NativeMethods.LoadLibrary(Beside(NativeMethods.Client)) == IntPtr.Zero) throw new FileNotFoundException(null, NativeMethods.Client);
            string[] meanings = File.ReadAllLines(Beside(Meanings.File));
            var words = new Words(File.ReadAllLines(Beside(Words.File)), GameTexts.Get);
            var talk = new Talk(new Meanings(meanings, nameof(Talk)), words);
            windows = new Windows(meanings, words, talk);
            rooms = new Rooms(meanings, words, talk);
            films = new Films(meanings, words, rooms);
            hand = new Hand(words);
            keys = new Keys(Config, words);
            nvda = new Nvda(NativeMethods.Speak, NativeMethods.Braille, NativeMethods.Cancel, () => NativeMethods.IsSpeaking(out bool speaks) == 0 && speaks, Config.Bind(nameof(Nvda), nameof(Patience), Patience, words[Word.Patience]).Value);
            if (Config.Bind(nameof(OnScreen), nameof(OnScreen.StartInWindow), true, words[Word.StartInWindow]).Value) OnScreen.StartInWindow();
            OnScreen.Mend(harmony);
            layer = new Layer(nvda, Pointer.Use, Talk.GoOn, Hand.PutBack, Pointer.Reaches, keys.List);
            AC.EventManager.OnMenuTurnOn += (menu, _) => Guard(() => windows.Opens(menu));
            AC.EventManager.OnMenuTurnOn += (menu, _) => Guard(() => OnScreen.Opens(menu));
            AC.EventManager.OnStartSpeech_Alt += speech => Guard(() => layer.Hear(talk.Line(rooms.NameOf(speech.speaker), speech.FullText, speech.isBackground)));
            AC.EventManager.OnSwitchCamera += (_, to, _) => Guard(() => layer.Show(films.Sentence(to.name)));
            Films.Listen(harmony, name => Guard(() => layer.Show(films.Sentence(name))));
            AC.EventManager.OnEnterGameState += state => Guard(() => { if (state == AC.GameState.Normal) talk.Ends(); });

            AC.EventManager.OnChangeLanguage += _ => Guard(layer.Translate);
            AC.EventManager.OnFinishLoading += () => Guard(Forget);
            AC.EventManager.OnRestartGame += () => Guard(Forget);

            // Asked right after this whether it has a time limit, and some seconds are too short to hear the answers.
            AC.EventManager.OnStartConversation += answers => answers.isTimed = false;
        }

        // The windows of Unity walk with the arrows and press with Enter by themselves; with ours beside it every
        // key would work twice.
        private void Update()
        {
            if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = false;
            if (Input.anyKeyDown) nvda.KeyPressed();
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) nvda.Pause();

            // The game does not know the list of keys, so it opens its menu then, or closes what lies under the list.
            if (Input.GetKeyDown(Keys.OfTheGame)) layer.CloseList();
            layer.Learn(hand.Look());
            layer.Show(films.Look());
            layer.Frame(rooms.Read(), windows.Read(), keys.Pressed());
        }

        private void Forget()
        {
            hand.Forget();
            layer.Forget();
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
