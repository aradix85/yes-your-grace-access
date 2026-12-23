// The texts of the game by their number, in the language it is played in. The engine looks a number up by
// going through all of them, so each is looked up once.
using System.Collections.Generic;
using AC;

namespace YesYourGraceAccess
{
    internal static class GameTexts
    {
        private static readonly Dictionary<int, SpeechLine> known = new();

        public static string Get(int number)
        {
            if (!known.TryGetValue(number, out SpeechLine line)) known[number] = line = KickStarter.speechManager.GetLine(number);
            return KickStarter.runtimeLanguages.GetTranslation(line.text, number, Options.GetLanguage());
        }
    }
}
