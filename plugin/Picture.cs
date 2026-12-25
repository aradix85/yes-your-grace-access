// What the picture shows of a room, by its camera.
using AC;
using UnityEngine;

namespace YesYourGraceAccess
{
    internal static class Picture
    {
        // What shows the room, or will in a moment: the picture slides and shakes on its way there, and who can be seen only
        // then has not come in. Some rooms have one fixed picture and nothing to go to.
        public static Camera Next()
        {
            _Camera next = KickStarter.mainCamera.attachedCamera;
            return next == null ? Camera.main : next.Camera;
        }

        // Only the main camera knows how wide the picture is for its height.
        public static Rect Edges(Camera eye)
        {
            Vector2 middle = eye.transform.position, half = new Vector2(Camera.main.aspect, 1) * eye.orthographicSize;
            return new Rect(middle - half, half * 2);
        }
    }
}
