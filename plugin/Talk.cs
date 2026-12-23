// What people say to each other. The screen shows who speaks only by where the line stands, so each line is told with
// a name: the one the game shows under the mouse, but for who has none there, or one from inside the game. Those have
// theirs in our file.
using System;
using AC;

namespace YesYourGraceAccess
{
    internal sealed class Talk
    {
        private readonly Meanings names;
        private readonly Words words;

        public Talk(Meanings names, Words words)
        {
            this.names = names;
            this.words = words;
        }

        public string Line(Speech speech)
        {
            return Line(speech.speaker.name, () => speech.speaker.GetComponentInChildren<Hotspot>(true).GetName(Options.GetLanguage()), speech.FullText);
        }

        public string Line(string person, Func<string> underTheMouse, string text)
        {
            return words.With(Word.Line, names.Find(Meaning.Object, person) is string[] ours ? words[ours[0]] : underTheMouse(), text);
        }

        // As a click of the mouse does: the line that stands there until the player has read it makes way for the next.
        // One in the background goes by itself. Whether there was one to go on from.
        public static bool GoOn()
        {
            Speech waiting = KickStarter.dialog.speechList.Find(speech => !speech.isBackground);
            if (waiting != null) KickStarter.dialog.KillDialog(waiting);
            return waiting != null;
        }
    }
}
