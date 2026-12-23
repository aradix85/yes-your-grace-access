// The windows of the running game that are open, each read as it stands now, in the order of the game's own
// list. What they show is looked at in every frame; only what changed is put into words again, since that
// costs many times more.
using System.Collections.Generic;
using System.Linq;
using AC;

namespace YesYourGraceAccess
{
    internal sealed class Windows
    {
        private readonly string[] lines;
        private readonly Words words;
        private readonly Talk talk;
        private readonly Dictionary<string, Meanings> meanings = new();
        private readonly Dictionary<Menu, int> opened = new();
        private List<Window> before = new();
        private int last;

        public Windows(string[] lines, Words words, Talk talk)
        {
            this.lines = lines;
            this.words = words;
            this.talk = talk;
        }

        public void Opens(Menu menu)
        {
            opened[menu] = ++last;
        }

        // Before the first one opens the engine has no list yet.
        public List<Window> Read()
        {
            if (opened.Count > 0) before = PlayerMenus.GetMenus().Where(menu => menu.IsOn() && menu.IsUnityUI()).Select(Read).OfType<Window>().ToList();
            return before;
        }

        private Window? Read(Menu menu)
        {
            if (Shown.Read(menu.RuntimeCanvas.transform) is not Part root) return null;
            if (menu.appearType == AppearType.DuringConversation) talk.StandAbove(root);
            long fingerprint = root.Fingerprint();
            if (before.Find(one => one.Opened == opened[menu] && one.Fingerprint == fingerprint) is not Window window)
            {
                if (!meanings.TryGetValue(menu.title, out Meanings known)) meanings[menu.title] = known = new Meanings(lines, menu.title);
                window = new Window(root, known, words) { Opened = opened[menu], Fingerprint = fingerprint, PassesClick = menu.ignoreMouseClicks };
            }

            window.TakesClick = menu.IsClickable();
            return window;
        }
    }
}
