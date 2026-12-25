// What a script of the game shows without a word. There are no films in the game but scripts, which start animations, bring
// objects into sight and move the picture; a step that means something has its sentence in our files, by the name of what it shows.
using System;
using AC;
using HarmonyLib;
using UnityEngine.SceneManagement;
using SceneManager = UnityEngine.SceneManagement.SceneManager;

namespace YesYourGraceAccess
{
    internal sealed class Films
    {
        private static readonly Harmony harmony = new(nameof(YesYourGraceAccess));
        private static Action<string> begins = null!;
        private readonly string[] lines;
        private readonly Words words;
        private Scene scene;
        private Meanings? meanings;

        public Films(string[] lines, Words words)
        {
            this.lines = lines;
            this.words = words;
        }

        // Hears of each step as it begins, by the name of what it shows, in the order of the game and between the lines of a talk. The
        // engine has no event for that, but one method it calls for every step, which does nothing itself.
        public static void Listen(Action<string> begins)
        {
            Films.begins = begins;
            harmony.Patch(AccessTools.Method(typeof(AC.Action), nameof(AC.Action.AssignParentList)), postfix: new HarmonyMethod(typeof(Films), nameof(Begins)));
        }

        // Empty for what means nothing.
        public string Sentence(string name)
        {
            Scene now = SceneManager.GetActiveScene();
            if (meanings == null || now != scene) meanings = new Meanings(lines, now.name, nameof(Room));
            scene = now;
            return meanings.Find(Meaning.Shows, name) is string[] ours ? words[ours[0]] : string.Empty;
        }

        private static void Begins(AC.Action __instance)
        {
            begins(__instance switch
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

        // A script that more rooms share is given some of its objects only as it runs, and then the step names none.
        private static string Name(UnityEngine.Object thing)
        {
            return thing == null ? string.Empty : thing.name;
        }
    }
}
