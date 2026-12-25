// Which list the keys go through. In front is the window opened last of those that take a click and have
// something to press. Without one it is the room, which is read as a window too, or what lies beside the
// room once the player went there, with something to press or without; that never comes in front by itself, and no more than the room as long as the king is
// not free, though the game lets it be clicked for some frames around a choice. When nothing takes a click, as between
// two steps of a scene, no list is in front and every place is kept.
using System;
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Attention
    {
        private readonly Dictionary<int, Place> places = new();
        private Window[] clicked = new Window[0];  // all of the game that take a click
        private Window[] around = new Window[0];  // the room and what lies beside it, when one can walk through them
        private int entered, went;  // the room, and which of those around the player went to

        public Place? Front { get; private set; }

        // The room, if there is one, and all windows that are open, in an order that stays the same. One of our own, which the
        // screen does not show, goes before all as long as it is there.
        public void Look(Window? room, IEnumerable<Window> open, Window? ours = null)
        {
            Window[] all = new[] { room, ours }.OfType<Window>().Concat(open).ToArray();
            foreach (int closed in places.Keys.Except(all.Select(window => window.Opened)).ToArray()) places.Remove(closed);
            foreach (Window window in all.Where(window => window.HasList && places.ContainsKey(window.Opened))) places[window.Opened].Read(window);

            if (room != null && (room.Opened != entered || all.All(window => window.Opened != went))) went = entered = room.Opened;
            clicked = all.Where(window => window != ours && window.TakesClick && window.HasList).ToArray();
            Window? before = clicked.Where(window => window != room && !window.IsBeside).OrderBy(window => window.Opened).LastOrDefault();
            around = before == null && room?.TakesClick == true ? clicked : new Window[0];
            Show(ours ?? before ?? around.FirstOrDefault(window => window.Opened == went));
        }

        public void Translate()
        {
            foreach (Place place in places.Values) place.Translate();
        }

        // From the room to what lies beside it, one after the other, and back to the room: the list one comes to. Null when
        // there is no other to go to, or when they are not in front.
        public Place? Aside()
        {
            Window? next = around.SkipWhile(window => window.Opened != went).Skip(1).Concat(around).FirstOrDefault(window => window.Opened != went);
            return next == null ? null : To(next);
        }

        // Where a key goes straight to something: in the room, or what lies beside it, when one can walk through them, and else
        // in any window, as long as the mouse could click it there.
        public Window? With(Key key, Func<Part, bool> isReached)
        {
            bool IsFree(Window window) => around.Contains(window) || !(window.IsRoom || key == Key.EndWeek);
            return clicked.FirstOrDefault(window => IsFree(window) && window.For(key) is Part there && (window.IsRoom || isReached(there)));
        }

        // The room, or what lies beside it, comes in front.
        public Place To(Window window)
        {
            went = window.Opened;
            Show(window);
            return Front!;
        }

        private void Show(Window? window)
        {
            Place? place = null;
            if (window != null && !places.TryGetValue(window.Opened, out place)) places[window.Opened] = place = new Place(window);
            if (place != Front) Front?.Leave();
            Front = place;
            foreach (Place other in places.Values.Where(other => place != null && other != place)) other.Settle();
        }
    }
}
