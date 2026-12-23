// What is in the hand: something that is carried and was taken to use it on something else. The screen shows it by the
// pointer alone. That it was taken is said where it lies, in the list of what is carried. That it is back is news:
// whatever it is used on it goes back by itself, also when nothing came of that.
using System.Collections;
using AC;

namespace YesYourGraceAccess
{
    internal sealed class Hand
    {
        private readonly Words words;
        private object? held;  // when the king was last free

        public Hand(Words words)
        {
            this.words = words;
        }

        // What there is to tell of it, if anything.
        public string Look()
        {
            if (KickStarter.player == null) return string.Empty;
            RuntimeInventory carried = KickStarter.runtimeInventory;
            return WentBack(KickStarter.stateHandler.IsInGameplay(), carried.SelectedItem, carried.localItems) is InvItem back ? words.With(Word.PutBack, back.GetLabel(Options.GetLanguage())) : string.Empty;
        }

        // What was in it when the king was last free and is carried still: what was used up did not go back, and in a scene
        // that is not known yet.
        public object? WentBack(bool isFree, object? now, IList carried)
        {
            if (!isFree) return null;
            object? before = held;
            held = now;
            return before != now && carried.Contains(before) ? before : null;
        }

        // As the right button of the mouse does beside every window; ours does it with a window in front too. Whether there was
        // something in it.
        public static bool PutBack()
        {
            bool holds = KickStarter.runtimeInventory.SelectedItem != null;
            KickStarter.runtimeInventory.SetNull();
            return holds;
        }
    }
}
