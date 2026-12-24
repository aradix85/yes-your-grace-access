// What there is to see of a room at one moment, free of the engine. A room can be wider than the picture, which then
// goes along with the king.
using System.Collections.Generic;

namespace YesYourGraceAccess
{
    internal sealed class View
    {
        // Who, what and which ways out lie in the picture or in what it can still show, and who waits in the line, in any order.
        public List<Part> Found { get; } = new();

        // He stands somewhere too, also when he is not told himself.
        public Part King { get; set; } = new();

        // The edges of the picture.
        public float Left { get; set; }

        public float Right { get; set; }

        // Whether the player may do something now.
        public bool TakesClick { get; set; }

        // Whether the king can be sent somewhere on foot, and whether he is on his way.
        public bool CanWalk { get; set; }

        public bool IsWalking { get; set; }
    }
}
