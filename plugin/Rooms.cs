// The room of the running game: who and what is in the picture now, as the pointer of the mouse would find it, who waits in
// the line, and what comes into the picture when the king walks on.
using System.Collections.Generic;
using System.Linq;
using AC;
using UnityEngine;

namespace YesYourGraceAccess
{
    internal sealed class Rooms
    {
        private readonly Scenes scenes;
        private readonly Words words;
        private readonly People people;
        private Meanings? entered;  // of the scene of that room
        private Room? room;
        private int last;  // counts down, and the windows up, so that no two have the same number

        public Rooms(Scenes scenes, Words words, People people)
        {
            this.scenes = scenes;
            this.words = words;
            this.people = people;
        }

        // Null as long as the engine has not made the king yet.
        public Window? Read()
        {
            if (KickStarter.player == null) return null;
            Meanings now = scenes.Now();
            if (room == null || now != entered) room = new Room(now, words, --last);
            entered = now;
            Rect picture = Picture.Edges(Picture.Next());
            Vector2 low = picture.min, high = picture.max;
            var view = new View
            {
                King = new Part { Thing = KickStarter.player.gameObject, Name = KickStarter.player.name, Picture = KickStarter.player.idleAnimSprite, Left = KickStarter.player.transform.position.x },
                Left = low.x, Right = high.x, TakesClick = KickStarter.stateHandler.IsInGameplay(),
                CanWalk = !KickStarter.playerInput.AllDirectionsLocked(), IsWalking = KickStarter.player.GetPath() != null,
            };
            if (KickStarter.mainCamera.attachedCamera is GameCamera2D { lockHorizontal: false } follows)
            {
                low.x += follows.constrainHorizontal.x - follows.GetPerspectiveOffset().x;
                high.x += follows.constrainHorizontal.y - follows.GetPerspectiveOffset().x;
            }

            view.Found.AddRange(Found(low, high));
            return room.Read(view);
        }

        // What somebody is called who says something.
        public string NameOf(Char somebody)
        {
            return room?.NameOf(somebody.gameObject) ?? people.Called(somebody);
        }

        // Whatever has its middle between those corners; what is switched off has nothing there for the pointer to find. And
        // who waits in the line, wherever they are.
        private IEnumerable<Part> Found(Vector2 low, Vector2 high)
        {
            var reach = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
            return Physics2D.OverlapAreaAll(low, high, Physics2D.AllLayers).Where(there => reach.Contains(there.bounds.center)).Union(Line()).Select(Found).OfType<Part>();
        }

        // Somebody or something with a name under the pointer, or a place where walking leads out of the room.
        private Part? Found(Collider2D there)
        {
            Hotspot named = there.GetComponent<Hotspot>();
            if (named == null ? there.GetComponent<AC_Trigger>() == null : !named.IsOn()) return null;
            Char somebody = there.GetComponentInParent<Char>();
            if (Shown.Read(somebody == null ? there.transform : somebody.transform) is not Part part) return null;
            part.Role = named == null ? Role.Way : somebody == null ? Role.Thing : Role.Person;
            part.Left = there.bounds.center.x;
            if (somebody != null)
            {
                part.Text = people.Called(somebody);
                part.Picture = People.Pose(somebody);
            }
            else if (named != null)
            {
                part.Text = People.Shows(named);
            }

            part.InLine = InLine(part.Thing);
            return part;
        }

        // The game keeps its line in every room, but who stands in it is gone outside the Throne Room.
        private static IEnumerable<Collider2D> Line()
        {
            return QueueManager.instance.queueCharacterInstance.Where(somebody => somebody != null && InLine(somebody) > 0).Select(somebody => somebody.GetComponentInChildren<Hotspot>(true).GetComponent<Collider2D>());
        }

        // The game leaves the last one who was called in its line, but frees the place.
        private static int InLine(object somebody)
        {
            int place = System.Array.IndexOf(QueueManager.instance.queueCharacterInstance, somebody);
            return place >= 0 && QueueManager.instance.queueSlot[place] ? place + 1 : 0;
        }
    }
}
