// What a player does with the mouse, done to a control of a window without one.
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
        // voices leaves out the first time.
        public static void Use(Part control, Key key)
        {
            var thing = (GameObject)control.Thing;
            if (key == Key.Press)
            {
                ExecuteEvents.Execute(thing, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
                return;
            }

            ExecuteEvents.Execute(thing, new AxisEventData(EventSystem.current) { moveDir = key == Key.Less ? MoveDirection.Left : MoveDirection.Right }, ExecuteEvents.moveHandler);
            Slider slider = thing.GetComponent<Slider>();
            slider.onValueChanged.Invoke(slider.value);
        }
    }
}
