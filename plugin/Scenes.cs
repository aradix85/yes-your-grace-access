// What our file says of the scene the game is in: of a room, and of the scripts in it. Another object each time he goes to
// another scene, so who keeps it sees by that when that is.
using UnityEngine.SceneManagement;
using SceneManager = UnityEngine.SceneManagement.SceneManager;

namespace YesYourGraceAccess
{
    internal sealed class Scenes
    {
        private readonly string[] lines;
        private Scene scene;
        private Meanings meanings;

        public Scenes(string[] lines)
        {
            this.lines = lines;
            meanings = new Meanings(lines);
        }

        public Meanings Now()
        {
            Scene now = SceneManager.GetActiveScene();
            if (now != scene) meanings = new Meanings(lines, now.name, nameof(Room));
            scene = now;
            return meanings;
        }
    }
}
