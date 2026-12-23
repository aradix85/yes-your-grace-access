// The room of the running game: who and what is in the picture now, as the pointer of the mouse would find it.
using System.Collections.Generic;
using System.Linq;
using AC;
using UnityEngine;
using UnityEngine.SceneManagement;
using SceneManager = UnityEngine.SceneManagement.SceneManager;

namespace YesYourGraceAccess
{
    internal sealed class Rooms
    {
        private readonly string[] lines;
        private readonly Words words;
        private readonly Talk talk;
        private Scene scene;
        private Room? room;
        private int last;  // counts down, and the windows up, so that no two have the same number

        public Rooms(string[] lines, Words words, Talk talk)
        {
            this.lines = lines;
            this.words = words;
            this.talk = talk;
        }

        // Null as long as the engine has not made the king yet.
        public Window? Read()
        {
            if (KickStarter.player == null) return null;
            Scene now = SceneManager.GetActiveScene();
            if (room == null || now != scene) room = new Room(new Meanings(lines, now.name, nameof(Room)), words, --last);
            scene = now;
            var king = new Part { Thing = KickStarter.player.gameObject, Name = KickStarter.player.name, Picture = KickStarter.player.idleAnimSprite };
            return room.Read(Found(Camera.main), king, KickStarter.stateHandler.IsInGameplay());
        }

        // What somebody is called who says something.
        public string NameOf(Char somebody)
        {
            return room?.NameOf(somebody.gameObject) ?? Called(somebody);
        }

        // Whatever has its middle in the picture; what is switched off has nothing there for the pointer to find.
        private IEnumerable<Part> Found(Camera eye)
        {
            Vector2 low = eye.ViewportToWorldPoint(Vector3.zero), high = eye.ViewportToWorldPoint(Vector3.one);
            var picture = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
            return Physics2D.OverlapAreaAll(low, high, Physics2D.AllLayers).Where(there => picture.Contains(there.bounds.center)).Select(Found).OfType<Part>();
        }

        // Somebody or something with a name under the pointer, or a place where walking leads out of the room.
        private Part? Found(Collider2D there)
        {
            Hotspot named = there.GetComponent<Hotspot>();
            if (named == null ? there.GetComponent<AC_Trigger>() == null : !named.IsOn()) return null;
            Char somebody = there.GetComponentInParent<Char>();
            if (Shown.Read(somebody == null ? there.transform : somebody.transform) is not Part part) return null;
            part.Role = somebody == null ? Role.Thing : Role.Person;
            part.Left = there.bounds.center.x;
            if (somebody != null) part.Text = Called(somebody);
            else if (named != null) part.Text = Shows(named);
            if (Waits(part.Thing)) part.Words.Add(nameof(Word.Waiting));
            return part;
        }

        // The game leaves the last one who was called in its line, but frees the place.
        private static bool Waits(object somebody)
        {
            int place = System.Array.IndexOf(QueueManager.instance.queueCharacterInstance, somebody);
            return place >= 0 && QueueManager.instance.queueSlot[place];
        }

        private string Called(Char somebody)
        {
            return talk.Called(somebody.name, () => Shows(somebody.GetComponentInChildren<Hotspot>(true)));
        }

        // The name under the pointer. The makers left a few in English, without a number: asked for in another language, the
        // engine would complain of that in its log at every frame.
        private static string Shows(Hotspot there)
        {
            return there.GetName(there.displayLineID < 0 ? 0 : Options.GetLanguage());
        }
    }
}
