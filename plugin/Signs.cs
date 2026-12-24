// What lies beside the room as a sign of something, as the flower that ends the week: open when nobody waits any more, closed
// as soon as somebody joins the line. It is news when that changes while the king is in a room. How it stands as he comes in is
// none: who waits is told then.
using System.Collections.Generic;
using System.Linq;

namespace YesYourGraceAccess
{
    internal sealed class Signs
    {
        private string[] known = new string[0], before = new string[0];  // when the room was last told, and at the frame before
        private int entered;  // the room of which that was

        // Who came or left is told first, and that is why. In some places nothing lies beside the room, and that is no change. The
        // game takes the one away and puts the other there, so it has to stand still for a frame.
        public string[] Look(int room, List<Window> open, bool isTold)
        {
            string[] now = open.SelectMany(window => window.Signs).ToArray();
            bool rests = now.Length > 0 && now.SequenceEqual(before);
            before = now;
            if (!rests || !isTold) return new string[0];
            string[] came = room == entered ? now.Except(known).ToArray() : new string[0];
            known = now;
            entered = room;
            return came;
        }
    }
}
