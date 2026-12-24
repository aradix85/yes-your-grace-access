// What is carried, and what of it is in the hand, taken to use it on something else. The screen says nothing when
// something was got or is gone, and shows by the pointer alone what is in the hand. That it was taken is said where it lies, in
// the list of what is carried. That it is back is news: whatever it is used on it goes back by itself, also when nothing
// came of that.
using System.Collections.Generic;
using System.Linq;
using AC;

namespace YesYourGraceAccess
{
    internal sealed class Hand
    {
        private readonly Words words;
        private int[]? carried;  // by their kinds, when the king was last free in this game
        private int? held;

        public Hand(Words words)
        {
            this.words = words;
        }

        // Another game was loaded or begun, in which nothing was got.
        public void Forget()
        {
            carried = null;
        }

        // What there is to tell of it, if anything. In a scene it is not known yet what comes of a use.
        public string Look()
        {
            if (KickStarter.player == null || !KickStarter.stateHandler.IsInGameplay()) return string.Empty;
            RuntimeInventory all = KickStarter.runtimeInventory;
            return Sentences.Join(Since(all.SelectedItem?.id, all.localItems.Select(item => item.id).ToArray()).Select(one => words.With(one.Key, KickStarter.inventoryManager.GetItem(one.Value).GetLabel(Options.GetLanguage()))));
        }

        // Which kinds have gone, were got and went back since the king was last free. What was used up did not go back.
        public List<KeyValuePair<Word, int>> Since(int? holds, int[] has)
        {
            var news = new List<KeyValuePair<Word, int>>();
            if (carried != null)
            {
                news.AddRange(Without(carried, has).Select(kind => new KeyValuePair<Word, int>(Word.Gone, kind)));
                news.AddRange(Without(has, carried).Select(kind => new KeyValuePair<Word, int>(Word.Got, kind)));
                if (held is int back && back != holds && has.Contains(back)) news.Add(new KeyValuePair<Word, int>(Word.PutBack, back));
            }

            carried = has;
            held = holds;
            return news;
        }

        // As the right button of the mouse does beside every window; ours does it with a window in front too. Whether there was
        // something in it.
        public static bool PutBack()
        {
            bool holds = KickStarter.runtimeInventory.SelectedItem != null;
            KickStarter.runtimeInventory.SetNull();
            return holds;
        }

        // Of some kinds one can carry more than one.
        private static List<int> Without(IEnumerable<int> these, IEnumerable<int> those)
        {
            List<int> left = these.ToList();
            foreach (int kind in those) left.Remove(kind);
            return left;
        }
    }
}
