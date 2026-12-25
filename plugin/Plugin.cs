// Where the loader and the engine come in.
using System;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace YesYourGraceAccess
{
    [BepInPlugin("aradix85.yesyourgraceaccess", "Yes, Your Grace Access", "1.0.0")]
    [BepInIncompatibility("com.hasajaza.yesyourgraceaccess")]  // both answer the same keys: as long as that one is there only it loads
    public sealed class Plugin : BaseUnityPlugin
    {
        private const int Patience = 30;  // frames, of which the game makes 48 to some 220 a second; NVDA begins within a fortieth of one
        private static readonly Harmony harmony = new(nameof(YesYourGraceAccess));
        private Nvda nvda = null!;
        private Words words = null!;
        private Layer layer = null!;
        private Windows windows = null!;
        private Rooms rooms = null!;
        private Films films = null!;
        private Hand hand = null!;
        private Keys keys = null!;
        private string? fault;  // the last one that was written in the log

        // Calls nothing of NVDA's library itself: the runtime looks for that as it compiles what calls it, so before it is taken in here.
        private void Awake()
        {
            if (NativeMethods.LoadLibrary(Beside(NativeMethods.Client)) == IntPtr.Zero) throw new FileNotFoundException(null, NativeMethods.Client);
            words = new Words(File.ReadAllLines(Beside(Words.File)).Concat(Translation()), GameTexts.Get);
            nvda = new Nvda(NativeMethods.Speak, NativeMethods.Braille, NativeMethods.Cancel, IsBusy, Config.Bind(nameof(Nvda), nameof(Patience), Patience, words[Word.Patience]).Value);
            enabled = false;
            Guard(Begin);
        }

        // All that asks something of the game, which an update can change. Only when that went well there is something to do in each frame.
        private void Begin()
        {
            if (NativeMethods.IsSpeaking(out _) == NativeMethods.IsTooOld) nvda.Queue(words[Word.OldNvda]);
            KeepLogSmall();
            string[] meanings = File.ReadAllLines(Beside(Meanings.File));
            var talk = new Talk(new Meanings(meanings, nameof(Talk)), words);
            windows = new Windows(meanings, words, talk);
            var scenes = new Scenes(meanings);
            var people = new People(words, talk);
            rooms = new Rooms(scenes, words, people);
            films = new Films(scenes, words, people);
            hand = new Hand(words);
            keys = new Keys(Config, words);
            if (Config.Bind(nameof(OnScreen), nameof(OnScreen.StartInWindow), true, words[Word.StartInWindow]).Value) OnScreen.StartInWindow();
            OnScreen.Listen(harmony, options => Guard(() => OnScreen.KeepSize(options)));
            layer = new Layer(nvda, Pointer.Use, Talk.GoOn, Hand.PutBack, Pointer.Reaches, keys.List);
            AC.EventManager.OnMenuTurnOn += (menu, _) => Guard(() => windows.Opens(menu));
            AC.EventManager.OnMenuTurnOn += (menu, _) => Guard(() => OnScreen.Opens(menu));
            AC.EventManager.OnStartSpeech_Alt += speech => Guard(() => layer.Hear(talk.Line(rooms.NameOf(speech.speaker), speech.FullText, speech.isBackground)));
            AC.EventManager.OnSwitchCamera += (_, to, _) => Guard(() => layer.Show(films.Sentence(to.name)));
            Films.Listen(harmony, step => Guard(() => layer.Show(films.Sentence(step))));
            AC.EventManager.OnEnterGameState += state => Guard(() => { if (state == AC.GameState.Normal) talk.Ends(); });

            AC.EventManager.OnChangeLanguage += _ => Guard(layer.Translate);
            AC.EventManager.OnFinishLoading += () => Guard(Forget);
            AC.EventManager.OnRestartGame += () => Guard(Forget);

            // Asked right after this whether it has a time limit, and some seconds are too short to hear the answers.
            AC.EventManager.OnStartConversation += answers => Guard(() => answers.isTimed = false);
            enabled = true;
        }

        // The picture of the game has to be 1.778 wide, which none of the sizes it offers is to the last decimal, and at any other the
        // engine writes a warning in the log in every frame, some 100 KB a second. Its own switch for a finished game ends that.
        private static void KeepLogSmall()
        {
            AC.KickStarter.settingsManager.showDebugLogs = AC.ShowDebugLogs.Never;
        }

        private void Update()
        {
            Guard(Frame);
        }

        // The windows of Unity walk with the arrows and press with Enter by themselves; with ours beside it every
        // key would work twice.
        private void Frame()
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

        // With another program in front NVDA is taken too, though it may be silent: the game goes on then, and what it has to tell waits.
        private static bool IsBusy()
        {
            return !Application.isFocused || (NativeMethods.IsSpeaking(out bool speaks) == 0 && speaks);
        }

        private void Forget()
        {
            hand.Forget();
            layer.Forget();
        }

        // Beside the settings, where a new version of the mod leaves it alone.
        private string[] Translation()
        {
            string file = Path.ChangeExtension(Config.ConfigFilePath, Words.File);
            return File.Exists(file) ? File.ReadAllLines(file) : new string[0];
        }

        private string Beside(string file)
        {
            return Path.Combine(Path.GetDirectoryName(Info.Location), file);
        }

        // Around all of ours that the engine or the game calls: a fault there would stop what the game was doing. The player hears of the
        // first one, or the mod would be silent and nobody would know why. One that comes in every frame is written down once.
        private void Guard(Action call)
        {
            try
            {
                call();
            }
            catch (Exception found)
            {
                if (fault == null) nvda.Queue(words[Word.Fault]);
                if (fault != found.Message) Logger.LogError(found);
                fault = found.Message;
            }
        }
    }
}
