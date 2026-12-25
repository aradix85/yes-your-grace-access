// What a script of the game shows without a word. There are no films in the game but scripts, which start animations, bring
// objects into sight and move the picture; a step that means something has its sentence in our files, by the name of what it shows.
// And in a scene in which the picture goes along people who say nothing, from the step on that our file names, who comes into it.
using System;
using AC;
using HarmonyLib;
using UnityEngine.SceneManagement;
using SceneManager = UnityEngine.SceneManagement.SceneManager;

namespace YesYourGraceAccess
{
    internal sealed class Films
    {
        private static Action<AC.Action> begins = null!;
        private readonly string[] lines;
        private readonly Words words;
        private readonly Rooms rooms;
        private Scene scene;
        private Meanings meanings;
        private Crowd? crowd;  // as long as who comes into the picture is told
        private string[] things = new string[0];  // which are told with them
        private _Camera? shown;  // the picture that was gone to then

        public Films(string[] lines, Words words, Rooms rooms)
        {
            this.lines = lines;
            this.words = words;
            this.rooms = rooms;
            meanings = new Meanings(lines);
        }

        // Hears of each step as it begins, in the order of the game and between the lines of a talk. The
        // engine has no event for that, but one method it calls for every step, which does nothing itself.
        public static void Listen(Harmony harmony, Action<AC.Action> begins)
        {
            Films.begins = begins;
            harmony.Patch(AccessTools.Method(typeof(AC.Action), nameof(AC.Action.AssignParentList)), postfix: new HarmonyMethod(typeof(Films), nameof(Begins)));
        }

        // Of a step, by the name of what it shows.
        public string Sentence(AC.Action step)
        {
            return Sentence(step switch
            {
                ActionAnim thing => thing.clip2D,
                ActionCharAnim { method: ActionCharAnim.AnimMethodChar.PlayCustom } somebody => somebody.clip2D,
                ActionVisible { visState: VisState.Visible } seen => Name(seen.obToAffect),
                ActionSpriteFade { fadeType: FadeType.fadeIn } picture => Name(picture.spriteFader),
                ActionAudioSignal signal => Name(signal.config),
                ActionFMODSound sound => Name(sound.soundConfig),
                ActionFMODMusic { musicAction: FMODMusicAction.Play } music => Name(music.musicConfig),
                _ => string.Empty,
            });
        }

        // Empty for what means nothing.
        public string Sentence(string name)
        {
            Scene now = SceneManager.GetActiveScene();
            if (now != scene)
            {
                scene = now;
                meanings = new Meanings(lines, now.name, nameof(Room));
                crowd = null;
            }

            if (meanings.Find(Meaning.People, name) is string[] with)
            {
                crowd = new Crowd(meanings, words);
                things = with;
                shown = null;
            }

            return meanings.Find(Meaning.Shows, name) is string[] ours ? words[ours[0]] : string.Empty;
        }

        // Who came into the picture since the frame before, until it goes elsewhere or the king is free.
        public string Look()
        {
            if (crowd == null) return string.Empty;
            _Camera now = KickStarter.mainCamera.attachedCamera;
            if (shown == null) shown = now;
            if (now == shown && SceneManager.GetActiveScene() == scene && !KickStarter.stateHandler.IsInGameplay()) return crowd.Tell(rooms.Drawn(things));
            crowd = null;
            return string.Empty;
        }

        private static void Begins(AC.Action __instance)
        {
            begins(__instance);
        }

        // A script that more rooms share is given some of its objects only as it runs, and then the step names none.
        private static string Name(UnityEngine.Object thing)
        {
            return thing == null ? string.Empty : thing.name;
        }
    }
}
