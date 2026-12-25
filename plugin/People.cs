// Somebody in the running game: what they are called, how they stand, and who of all is drawn in the picture.
using System.Collections.Generic;
using System.Linq;
using AC;
using UnityEngine;

namespace YesYourGraceAccess
{
    internal sealed class People
    {
        private const string Between = "_";  // the name of an animation and which way somebody looks in it
        private readonly Words words;
        private readonly Talk talk;

        public People(Words words, Talk talk)
        {
            this.words = words;
            this.talk = talk;
        }

        // Who is drawn in the picture as it is at this moment, the king too, and those of these things that lie in it, in the order in which
        // the picture comes past them. In a scene somebody can be there without being drawn, and the pointer finds not everybody.
        public IEnumerable<Part> Drawn(string[] things)
        {
            Rect picture = Picture.Edges(Camera.main);
            bool goesLeft = Picture.Next().transform.position.x < picture.center.x;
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

        public string Called(Char somebody)
        {
            return talk.Called(somebody.name, () => Shows(somebody.GetComponentInChildren<Hotspot>(true)));
        }

        // How somebody is drawn: as they stand from now on, whether they walk now or not. While a script lets them do something else,
        // and of the few who were given no way to stand that their drawing has, it is the animation that runs.
        public static string Pose(Char somebody)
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
        public static string Shows(Hotspot there)
        {
            return there.GetName(there.displayLineID < 0 ? 0 : Options.GetLanguage());
        }
    }
}
