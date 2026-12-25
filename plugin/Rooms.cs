// The room of the running game: who and what is in the picture now, as the pointer of the mouse would find it, who waits in
// the line, and what comes into the picture when the king walks on.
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
        private const string Between = "_";  // the name of an animation and which way somebody looks in it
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
            Camera eye = Eye();
            Vector2 middle = eye.transform.position, half = new Vector2(Camera.main.aspect, 1) * eye.orthographicSize, low = middle - half, high = middle + half;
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
            return room?.NameOf(somebody.gameObject) ?? Called(somebody);
        }

        // Who is drawn in the picture as it is at this moment, the king too, and those of these things that lie in it, in the order in which
        // the picture comes past them. In a scene somebody can be there without being drawn, and the pointer finds not everybody.
        public IEnumerable<Part> Drawn(string[] things)
        {
            Vector2 middle = Camera.main.transform.position, half = new Vector2(Camera.main.aspect, 1) * Camera.main.orthographicSize;
            var picture = new Rect(middle - half, half * 2);
            bool goesLeft = Eye().transform.position.x < middle.x;
            IEnumerable<Part> people = KickStarter.stateHandler.Characters.Select(somebody => Drawn(somebody, picture)).OfType<Part>();
            return people.Concat(things.Select(GameObject.Find).Where(thing => thing != null).Select(thing => thing.GetComponent<Hotspot>()).Where(there => picture.Contains(there.GetIconPosition()))
                .Select(there => new Part { Thing = there.gameObject, Name = there.name, Text = Shows(there), Left = there.GetIconPosition().x })).OrderBy(part => goesLeft ? -part.Left : part.Left);
        }

        // Null for who is not, or stands elsewhere.
        private Part? Drawn(Char somebody, Rect picture)
        {
            SpriteRenderer drawing = somebody.GetComponentInChildren<SpriteRenderer>();
            if (drawing == null || !drawing.enabled || drawing.color.a <= 0 || !picture.Contains(drawing.bounds.center)) return null;
            return new Part { Thing = somebody.gameObject, Name = somebody.name, Text = somebody.IsPlayer ? words[Word.You] : Called(somebody), Picture = Pose(somebody), Left = drawing.bounds.center.x };
        }

        // What shows the room, or will in a moment: the picture slides and shakes on its way there, and who can be seen only
        // then has not come in. Some rooms have one fixed picture and nothing to go to.
        private static Camera Eye()
        {
            _Camera next = KickStarter.mainCamera.attachedCamera;
            return next == null ? Camera.main : next.Camera;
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
                part.Text = Called(somebody);
                part.Picture = Pose(somebody);
            }
            else if (named != null)
            {
                part.Text = Shows(named);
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

        private string Called(Char somebody)
        {
            return talk.Called(somebody.name, () => Shows(somebody.GetComponentInChildren<Hotspot>(true)));
        }

        // How somebody is drawn: as they stand from now on, whether they walk now or not. While a script lets them do something else,
        // and of the few who were given no way to stand that their drawing has, it is the animation that runs.
        private static string Pose(Char somebody)
        {
            Animator drawing = somebody.GetAnimator();
            if (drawing == null || drawing.runtimeAnimatorController == null) return string.Empty;
            string stands = somebody.idleAnimSprite;
            bool Has(string name) => drawing.HasState(0, Animator.StringToHash(name));
            bool isNamed = Has(stands) || somebody.spriteDirectionData.SpriteDirections.Any(looks => Has(stands + Between + looks.suffix));
            return isNamed && somebody.charState != CharState.Custom ? stands : drawing.GetCurrentAnimatorClipInfo(0).Select(now => now.clip.name).FirstOrDefault() ?? string.Empty;
        }

        // The name under the pointer. The makers left a few in English, without a number: asked for in another language, the
        // engine would complain of that in its log at every frame.
        private static string Shows(Hotspot there)
        {
            return there.GetName(there.displayLineID < 0 ? 0 : Options.GetLanguage());
        }
    }
}
