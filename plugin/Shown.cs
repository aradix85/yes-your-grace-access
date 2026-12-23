// What an object of the running game shows now, with all that lies in it: only what is switched on and can
// be seen. What is scrolled away counts as seen, since the wheel of the mouse brings it back, and so does what
// is still fading in, or a window would seem to stand still before that is there.
using UnityEngine;
using UnityEngine.UI;

namespace YesYourGraceAccess
{
    internal static class Shown
    {
        // Null when it is not there to be seen.
        public static Part? Read(Transform thing)
        {
            if (!thing.gameObject.activeSelf) return null;
            var part = new Part { Thing = thing.gameObject, Name = thing.name };
            foreach (Component component in thing.GetComponents<Component>())
            {
                if (component is Canvas { enabled: false } || (component is CanvasGroup group && group.alpha <= 0)) return null;
                if (component is Selectable control) Add(part, control);
                if (component is Graphic { enabled: true } graphic && graphic.color.a > 0) Add(part, graphic);
            }

            foreach (Transform under in thing)
            {
                if (Read(under) is Part shown) part.Parts.Add(shown);
            }

            return part;
        }

        private static void Add(Part part, Graphic graphic)
        {
            if (graphic is Text text)
            {
                part.Text = text.text;
                part.Colour = ColorUtility.ToHtmlStringRGB(text.color);
            }
            else if (graphic is Image image && image.sprite != null)
            {
                part.Picture = image.sprite.name;
                if (image.type == Image.Type.Filled) part.Share = image.fillAmount;
            }
        }

        // A bar to scroll with is no control: the list goes everywhere by itself.
        private static void Add(Part part, Selectable control)
        {
            if (control is Toggle toggle)
            {
                part.Role = toggle.group == null ? Role.Switch : Role.Choice;
                part.IsOn = toggle.isOn;
            }
            else if (control is Slider slider)
            {
                part.Role = Role.Slider;
                part.Share = slider.normalizedValue;
            }
            else if (control is not Scrollbar)
            {
                part.Role = Role.Button;
            }
        }
    }
}
