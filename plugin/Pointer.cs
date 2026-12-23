// What a player does with the mouse, done without one to a control of a window or to who or what is in a room.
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

        // As the engine does at a click: what is in the hand is used on it and goes back, whatever comes of that; with an
        // empty hand who or what has no use for a click is left alone. A place to walk into has nothing here.
        private static void Use(Hotspot there)
        {
            if (there == null) return;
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
    }
}
