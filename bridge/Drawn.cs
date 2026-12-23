// What is on the screen now, read from Unity and not from the accessibility mod, so that the two can
// be laid side by side: per window every text, picture and control a sighted player can see.
// Which window goes before is told from two sides: `opened` is its place in the order in which the
// game opened them and `takes_click` whether the game lets it be clicked now; `reached` is whether a
// click on that part really gets to its control, asked of Unity as the pointer does.
using System.Collections.Generic;
using System.Linq;
using AC;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YesYourGraceBridge
{
    using Facts = Dictionary<string, object?>;

    internal static class Drawn
    {
        private static readonly List<Menu> opened = new();

        public static void Opens(Menu menu)
        {
            opened.Remove(menu);
            opened.Add(menu);
            EventLog.Note("open", menu.title);
        }

        public static object Windows(string _)
        {
            Dictionary<Canvas, Menu> menus = PlayerMenus.GetMenus(true).Where(menu => menu.RuntimeCanvas != null)
                .ToDictionary(menu => menu.RuntimeCanvas, menu => menu);
            return Object.FindObjectsOfType<Canvas>().Where(canvas => canvas.isRootCanvas && canvas.enabled)
                .OrderBy(canvas => canvas.sortingOrder).Select(canvas => new Facts
                {
                    ["window"] = menus.TryGetValue(canvas, out Menu menu) ? menu.title : canvas.name,
                    ["is_menu"] = menu != null,
                    ["order"] = canvas.sortingOrder,
                    ["opened"] = opened.IndexOf(menu!),
                    ["takes_click"] = menu == null ? null : menu.IsClickable(),
                    ["parts"] = canvas.GetComponentsInChildren<Graphic>(false).Where(Visible).Select(graphic => Describe(graphic, canvas)).ToList(),
                }).ToList();
        }

        private static bool Visible(Graphic graphic)
        {
            return graphic.enabled && graphic.color.a > 0.02f
                && graphic.GetComponentsInParent<CanvasGroup>().All(group => group.alpha > 0.02f)
                && graphic.GetComponentsInParent<Canvas>().All(canvas => canvas.enabled);
        }

        private static Facts Describe(Graphic graphic, Canvas canvas)
        {
            Selectable control = graphic.GetComponentInParent<Selectable>();
            var corners = new Vector3[4];
            graphic.rectTransform.GetWorldCorners(corners);
            Camera? eye = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 place = RectTransformUtility.WorldToScreenPoint(eye, (corners[0] + corners[2]) / 2);
            return new Facts
            {
                ["path"] = Path(graphic.transform, canvas.transform),
                ["text"] = graphic is Text text ? text.text : null,
                ["picture"] = graphic is Image image && image.sprite != null ? image.sprite.name : graphic is RawImage raw && raw.texture != null ? raw.texture.name : null,
                ["control"] = control == null ? null : control.GetType().Name + " " + control.name,
                ["scrolled_away"] = graphic.canvasRenderer.cull,
                ["usable"] = control == null ? null : control.IsInteractable(),
                ["on"] = control is Toggle toggle ? toggle.isOn : null,
                ["reached"] = control == null ? null : Clicked(place) == control,
                ["x"] = (int)place.x, ["y"] = (int)place.y,
            };
        }

        // The control that gets a click at that place.
        private static Selectable? Clicked(Vector2 place)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = place }, hits);
            return hits.Count == 0 ? null : hits[0].gameObject.GetComponentInParent<Selectable>();
        }

        private static string Path(Transform part, Transform root)
        {
            return part == root || part.parent == root ? part.name : Path(part.parent, root) + "/" + part.name;
        }
    }
}
