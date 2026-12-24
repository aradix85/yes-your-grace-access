// What a player does with the mouse, done without one to a control of a window or to who or what is in a room.
using System.Collections.Generic;
using AC;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YesYourGraceAccess
{
    internal static class Pointer
    {
        // The click as Unity itself sends it to what lies under the mouse, so everything that waits for one gets it: the
        // control, the script behind it and the sound. A slider, which the mouse drags, goes a tenth to one side, as
        // Unity lets it go by key, and tells twice where it is: a mouse tells it all along the way, and the slider of the
        // voices leaves out the first time. The right button looks at what is carried, or puts back what is in the hand.
        public static void Use(Part control, Key key)
        {
            if (control.Role == Role.Way)
            {
                Walk(control);
                return;
            }

            var thing = (GameObject)(control.Slot ?? control.Thing);
            if (control.Role is Role.Person or Role.Thing)
            {
                Use(thing.GetComponentInChildren<Hotspot>());
            }
            else if (key is Key.Press or Key.LookOrPutBack)
            {
                PointerEventData.InputButton button = key == Key.Press ? PointerEventData.InputButton.Left : PointerEventData.InputButton.Right;
                ExecuteEvents.Execute(thing, new PointerEventData(EventSystem.current) { button = button }, ExecuteEvents.pointerClickHandler);
            }
            else
            {
                ExecuteEvents.Execute(thing, new AxisEventData(EventSystem.current) { moveDir = key == Key.Less ? MoveDirection.Left : MoveDirection.Right }, ExecuteEvents.moveHandler);
                Slider slider = thing.GetComponent<Slider>();
                slider.onValueChanged.Invoke(slider.value);
            }
        }

        // Whether a click in the middle of it would get there, or something lies over it.
        public static bool Reaches(Part control)
        {
            RectTransform there = ((GameObject)control.Thing).GetComponent<RectTransform>();
            Vector2 middle = RectTransformUtility.WorldToScreenPoint(there.GetComponentInParent<GraphicRaycaster>().eventCamera, there.TransformPoint(there.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = middle }, hits);
            return hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(there);
        }

        // As the engine does at a click: what is in the hand is used on it and goes back, whatever comes of that; with an
        // empty hand who or what has no use for a click is left alone.
        private static void Use(Hotspot there)
        {
            if (KickStarter.runtimeInventory.SelectedItem is InvItem held)
            {
                KickStarter.playerInteraction.UseInventoryOnHotspot(there, held.id);
                KickStarter.runtimeInventory.SetNull();
            }
            else if (there.HasContextUse())
            {
                KickStarter.playerInteraction.UseHotspot(there);
            }
        }

        // As the engine does at a click on the floor: whom he was on his way to is let go, and what is in the hand goes back.
        // A way out acts when he comes into it. When the castle map closes he still stands there for a while, and then no
        // walking would bring him in.
        private static void Walk(Part way)
        {
            if (KickStarter.playerInput.AllDirectionsLocked()) return;
            KickStarter.playerInteraction.StopMovingToHotspot();
            KickStarter.runtimeInventory.SetNull();
            Player king = KickStarter.player;
            Vector3 stands = king.transform.position;
            if (way.Thing is GameObject there && there.GetComponent<Collider2D>().IsTouching(king.GetComponent<Collider2D>())) there.GetComponent<AC_Trigger>().Interact();
            else king.MoveToPoint(new Vector3(way.Left, stands.y, stands.z), usePathfinding: true);
        }
    }
}
