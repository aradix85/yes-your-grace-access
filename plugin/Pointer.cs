// What a player does with the mouse, done to a control of a window without one.
using UnityEngine;
using UnityEngine.EventSystems;

namespace YesYourGraceAccess
{
    internal static class Pointer
    {
        // The click as Unity itself sends it to what lies under the mouse, so everything that waits for one gets it: the
        // control, the script behind it and the sound.
        public static void Click(Part control)
        {
            ExecuteEvents.Execute((GameObject)control.Thing, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }
    }
}
