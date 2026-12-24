// Where the game stands, asked of the game itself: Adventure Creator's state, its variables, the
// conversation, the room with its people, things and exits.
using System.Collections.Generic;
using System.Linq;
using AC;
using UnityEngine;

namespace YesYourGraceBridge
{
    using Facts = Dictionary<string, object?>;

    internal static class State
    {
        private static int Language => Options.GetLanguage();

        public static string Scene => UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        public static string Mode => KickStarter.stateHandler == null ? "" : KickStarter.stateHandler.gameState.ToString();

        // The windows that are open, without those that come and go with every line or pointer move.
        public static string Menus => KickStarter.playerMenus == null ? "" : string.Join(", ", PlayerMenus.GetMenus(true)
            .Where(menu => menu.IsOn() && menu.appearType != AppearType.WhenSpeechPlays && menu.appearType != AppearType.OnHotspot)
            .Select(menu => menu.title).ToArray());

        // What the king has, so that every change of it stands in the log, whether the game tells of it or not: the week,
        // the four resources, who is available of the four kinds of agents, and what is carried.
        public static string Has => KickStarter.runtimeVariables == null ? "" : string.Join(", ", new[] { 0, 1, 2, 3, 4, 95, 97, 99, 101 }
            .Select(id => GlobalVariables.GetVariable(id)).OfType<GVar>().Select(variable => variable.label + " " + variable.GetValue())
            .Concat(KickStarter.runtimeInventory.localItems.Select(item => item.GetLabel(Language))).ToArray());

        public static object Now(string _)
        {
            Conversation talk = KickStarter.playerInput.activeConversation;
            return new Facts
            {
                ["scene"] = Scene, ["mode"] = Mode, ["menus"] = Menus,
                ["clickable"] = KickStarter.stateHandler.CanInteract(),
                ["locked_in_place"] = KickStarter.playerInput.AllDirectionsLocked(),
                ["speed"] = Time.timeScale,
                ["lines"] = KickStarter.dialog.speechList.Where(speech => speech.isAlive).Select(Line).ToList(),
                ["running"] = Running(),
                ["options"] = talk == null ? null : Enumerable.Range(0, talk.GetCount()).Select(talk.GetOptionName).ToList(),
                ["timed"] = talk == null ? null : talk.isTimed,
                ["queue"] = QueueManager.instance.queueCount,
                ["carried"] = KickStarter.runtimeInventory.localItems.Select(item => item.GetLabel(Language)).ToList(),
                ["hand"] = KickStarter.runtimeInventory.SelectedItem?.GetLabel(Language),
            };
        }

        public static string Line(Speech speech)
        {
            return speech.GetSpeaker(Language) + ": " + speech.FullText + (speech.isBackground ? " (in the background)" : "");
        }

        // The scripts that hold up play, each with the steps it is at.
        private static List<string> Running()
        {
            return KickStarter.actionListManager.activeLists.Concat(KickStarter.actionListAssetManager.activeLists)
                .Where(list => list.IsRunning() && list.actionList.actionListType == ActionListType.PauseGameplay)
                .Select(list => (list.actionListAsset != null ? list.actionListAsset.name : list.actionList.name) + ": "
                    + string.Join(", ", list.actionList.actions.Where(action => action.isRunning).Select(action => action.GetType().Name).ToArray()))
                .ToList();
        }

        // The variables whose name holds that text; the game keeps nearly everything it knows in them.
        public static object Variables(string text)
        {
            return KickStarter.runtimeVariables.globalVars.Where(variable => variable.label.ToUpperInvariant().Contains(text.ToUpperInvariant()))
                .Select(variable => variable.id + " " + variable.label + " = " + variable.GetValue()).ToList();
        }

        // Everything in the room that takes a click, and the places where walking does something. The
        // room is seen from the side: x is left to right, `seen` says whether it is in the picture. `list` is what the
        // layer makes of it.
        public static object Room(string _)
        {
            Player king = KickStarter.player;
            return new Facts
            {
                ["scene"] = Scene,
                ["list"] = Layer.Room(),
                ["king_x"] = king == null ? null : king.transform.position.x, ["walking"] = king != null && king.GetPath() != null,
                ["things"] = Object.FindObjectsOfType<Hotspot>().Select(thing => new Facts
                {
                    ["name"] = thing.GetName(Language), ["object"] = thing.name, ["x"] = thing.GetIconPosition().x,
                    ["on"] = thing.IsOn(), ["use"] = thing.HasContextUse(), ["look"] = thing.HasContextLook(),
                    ["person"] = thing.GetComponentInParent<Char>() != null, ["seen"] = Seen(thing.GetIconPosition()),
                }).ToList(),
                ["triggers"] = Object.FindObjectsOfType<AC_Trigger>().Select(trigger => new Facts
                {
                    ["object"] = trigger.name, ["x"] = trigger.transform.position.x, ["seen"] = Seen(trigger.transform.position),
                }).ToList(),
            };
        }

        private static bool Seen(Vector3 place)
        {
            Vector3 view = Camera.main.WorldToViewportPoint(place);
            return view.x >= 0 && view.x <= 1 && view.y >= 0 && view.y <= 1;
        }
    }
}
