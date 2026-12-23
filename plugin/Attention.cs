// Which list the keys go through. In front is the window opened last of those that take a click and have
// something to press. Without one it is the room, which is read as a window too, or what lies beside the
// room once the player went there; that never comes in front by itself. When nothing takes a click, as
// between two steps of a scene, no list is in front and every place is kept.
using System;
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Attention
    {
        private readonly Dictionary<int, Place> places = new();
        private Window[] around = new Window[0];  // the room and what lies beside it, when no window goes before them
        private int entered, went;  // the room, and which of those around the player went to

        public Place? Front { get; private set; }

        // The room, if there is one, and all windows that are open, in an order that stays the same.
        public void Look(Window? room, IEnumerable<Window> open)
        {
            Window[] all = (room == null ? open : new[] { room }.Concat(open)).ToArray();
            foreach (int closed in places.Keys.Except(all.Select(window => window.Opened)).ToArray()) places.Remove(closed);
            foreach (Window window in all.Where(window => window.HasControl && places.ContainsKey(window.Opened))) places[window.Opened].Read(window);

            if (room != null && (room.Opened != entered || all.All(window => window.Opened != went))) went = entered = room.Opened;
            Window[] clicked = all.Where(window => window.TakesClick && (window.HasControl || window == room)).ToArray();
            Window? before = clicked.Where(window => window != room && !window.IsBeside).OrderBy(window => window.Opened).LastOrDefault();
            around = before == null ? clicked : new Window[0];
            Show(before ?? around.FirstOrDefault(window => window.Opened == went));
        }

        // From the room to what lies beside it, one after the other, and back to the room; not while a window
        // goes before them.
        public void Aside()
        {
            if (around.Length == 0) return;
            Window next = around[(Array.FindIndex(around, window => window.Opened == went) + 1) % around.Length];
            went = next.Opened;
            Show(next);
        }

        // A room can have nothing to press; it is no list then, but one can go aside from it.
        private void Show(Window? window)
        {
            Place? place = null;
            if (window?.HasControl == true && !places.TryGetValue(window.Opened, out place)) places[window.Opened] = place = new Place(window);
            if (place != Front) Front?.Leave();
            Front = place;
            foreach (Place other in places.Values.Where(other => place != null && other != place)) other.Settle();
        }
    }
}
