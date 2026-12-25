r"""Every window and room of the game as its files hold it, written out for the plugin's tests in C#:

    python tools\windows.py tests\plugin\bin\Release\windows.xml

A part is an object of the window, in the order the game keeps. Each counts as switched on, since the
game may switch it on. A text is the one the running game begins with: the engine overwrites a good
deal of them from its own list of elements, and empties what it fills while playing. It puts pictures
of its own in as well, under another name than the file has. A control that has a name only under the
pointer has that for its text. A window that never takes a click says so, and one that takes it during
a scene too. After the parts of a window stand all pictures it can show, those that a script puts there
while playing too, and the rows the game makes in it while playing, as copies of an object that some
script holds. After the windows stand the rooms in the same way: all people, things and
places where walking does something, with the king last and for pictures how anybody there can stand. Then
everybody who can speak, with the name the game shows under the mouse, the steps of the scripts that show something,
each with its scene, or Room for a script that any can run, the kinds of such steps, and the texts of the game with
their numbers.
The file holds texts of the game, so it stays where git does not look.
"""

import sys
from collections.abc import Iterator
from pathlib import Path
from typing import Any
from xml.etree import ElementTree

import assets

CONTROLS = ("Button", "Toggle", "Slider", "Dropdown", "InputField")
FILLS_FIRST = ("MenuButton", "MenuToggle", "MenuCycle")  # an element that writes in the first text under its control
FILLS_SLOTS = ("MenuDialogList", "MenuSavesList", "MenuProfilesList", "MenuInventoryBox")
COPIED = [  # in which window, which script, and what it copies
    ("Weekly Income", "WeeklyIncomePanel", "transferPrefab"),
    ("Weekly Income", "WeeklyIncomePanel", "agentPaymentPrefab"),
    ("Notification Panel", "NotificationPanel", "notificationPrefab"),
    ("Tasks Panel", "TasksPanel", "taskPrefab"),
    ("Quest Log", "QuestLogManager", "questPrefab"),
]
SHOWS = {  # the steps of a script that show something, and the field with the name of it, as plugin\Films.cs has them
    "AC.ActionAnim": "clip2D",
    "AC.ActionCharAnim": "clip2D",
    "AC.ActionVisible": "obToAffect",
    "AC.ActionSpriteFade": "spriteFader",
    "AC.ActionCamera": "linkedCamera",
    "AC.ActionAudioSignal": "config",
    "AC.ActionFMODSound": "soundConfig",
    "AC.ActionFMODMusic": "musicConfig",
}
# Of these only with nought there: plays it once, and not from now on; comes or begins, and does not go or end.
LEFT_OUT = {
    "AC.ActionCharAnim": "method",
    "AC.ActionVisible": "visState",
    "AC.ActionSpriteFade": "fadeType",
    "AC.ActionFMODMusic": "musicAction",
}
SOUNDS = ("AC.ActionAudioSignal", "AC.ActionFMODSound", "AC.ActionFMODMusic")
CLICKED = {"never": "ignoreMouseClicks", "in_scene": "canClickInCutscene"}
RUNS_SCRIPT, TELLS_CODE = 3, 4  # what a click is for: a script named beside it, or code that this game does not have
STANDS, IDLE = 3, 0  # what a step that moves somebody does: sets how they are from now on, when they do nothing
UNSEEN = 0.02  # how solid a text or a picture has to be to be seen
FILLED = 3  # the kind of picture that can be shown for a part

Tree = list[tuple[int, assets.Fields, dict[str, Any]]]


def windows(files: assets.Files) -> ElementTree.Element:
    found = ElementTree.Element("windows")
    for place, manager in files.of_class(None, "AC.MenuManager"):
        for pointer in manager["menus"]:
            where, menu = files.follow(place, pointer)
            elements = [_element(files, where, part) for part in menu["elements"]]
            window = ElementTree.SubElement(found, "window", {"title": menu["title"], **_clicked(menu)})
            _add(window, *_tree(files, where, menu["canvas"]), elements)
            for title, script, field in COPIED:
                if title == menu["title"]:
                    holder, held = next(files.of_class(None, script))
                    copy = ElementTree.SubElement(window, "copy")
                    _add(copy, *_tree(files, holder, held[field]), [])
                    copy[0].attrib["name"] += "(Clone)"  # as the running game calls it
    found.extend(ElementTree.Element("shows", kind=kind.removeprefix("AC.")) for kind in SHOWS)
    found.extend(rooms(files))
    for name, called in sorted(set(people(files))):
        ElementTree.SubElement(found, "person", name=name, called=called)
    for (scene, name), is_seen in sorted(set(steps(files))):
        ElementTree.SubElement(found, "step", {"where": scene, "name": name, **({"seen": "1"} if is_seen else {})})
    _, speech = next(files.of_class(None, "AC.SpeechManager"))
    for line in speech["lines"]:
        ElementTree.SubElement(found, "text", number=str(line["lineID"])).text = line["text"]
    return found


def rooms(files: assets.Files) -> Iterator[ElementTree.Element]:
    place, player = next(files.of_class(None, "AC.Player"))
    shared = {name for scene, file in files.places() if scene == assets.SHARED for name in _poses(files, file)}
    for scene, file in files.scenes():
        room = ElementTree.Element("room", title=scene)
        root = ElementTree.SubElement(room, "part", name=scene)
        for at, thing in files.of_class(file, "AC.Hotspot"):
            somebody = files.above(at, thing, "AC.NPC")
            named = thing["hotspotName"] or files.owner(at, thing)
            _stand(files, root, "Thing" if somebody is None else "Person", at if somebody is None else somebody, named)
        for at, _ in files.of_class(file, "AC.AC_Trigger"):
            _stand(files, root, "Way", at, "")
        ElementTree.SubElement(root, "part", name=files.owner(place, player))
        room.extend(ElementTree.Element("picture", name=name) for name in sorted(shared | set(_poses(files, file))))
        yield room


def _poses(files: assets.Files, file: Any) -> Iterator[str]:
    """How everybody in a file can stand: from the start, and from a step of a script on."""
    yield from (person["idleAnimSprite"] for _, person in files.of_class(file, "AC.NPC") if person["idleAnimSprite"])
    for _, step in files.of_class(file, "AC.ActionCharAnim"):
        if (step["method"], step["standard"]) == (STANDS, IDLE):
            yield step["clip2D"]


def _stand(files: assets.Files, room: ElementTree.Element, control: str, place: Any, named: str) -> None:
    """Puts somebody or something in a room, with all that hangs under them."""
    name, *under = (held["m_Name"] for _, held, _ in files.tree(place, files.fields(place)["m_GameObject"]))
    part = ElementTree.SubElement(room, "part", name=name, control=control, text=named)
    part.extend(ElementTree.Element("part", name=one) for one in under)


def people(files: assets.Files) -> Iterator[tuple[str, str]]:
    """The object of everybody who can speak, and the name the game shows under the mouse, empty without one."""
    for kind in ("AC.NPC", "AC.Player"):
        for place, person in files.of_class(None, kind):
            parts = [part for _, _, parts in files.tree(place, person["m_GameObject"]) for part in parts]
            named = [files.fields(part)["hotspotName"] for part in parts if files.script(part) == "AC.Hotspot"]
            yield files.owner(place, person), named[0] if named else ""


def steps(files: assets.Files) -> Iterator[tuple[tuple[str, str], bool]]:
    """The scene and the name of every step that shows something, and whether something is seen then: a sound is only
    heard, and a picture that is elsewhere at once is there with whatever begins in it."""
    for scene, file in files.places():
        for kind, field in SHOWS.items():
            for place, step in files.of_class(file, kind):
                name = step[field] if field == "clip2D" else files.name_of(place, step[field])
                if name and not (kind in LEFT_OUT and step[LEFT_OUT[kind]]):
                    is_seen = step["transitionTime"] > 0 if kind == "AC.ActionCamera" else kind not in SOUNDS
                    yield ("Room" if scene == assets.SHARED else scene, name), is_seen


def _clicked(menu: assets.Fields) -> dict[str, str]:
    """When a window takes no click, and that one takes it during a scene too (AC.Menu.IsClickable)."""
    return {name: "1" for name, field in CLICKED.items() if menu[field]}


def _element(files: assets.Files, where: Any, pointer: assets.Pointer) -> tuple[str, assets.Fields]:
    """The kind of an element of the engine and its fields, with the name its picture has in the running game."""
    at, element = files.follow(where, pointer)
    kind = files.kind(where, pointer)
    if kind == "MenuGraphic":
        element["drawn"] = files.name_of(at, element["graphic"]["texture"]) + "_0"
    return kind, element


def _tree(files: assets.Files, where: Any, pointer: assets.Pointer) -> tuple[Tree, set[str]]:
    """What hangs under an object, and the pictures it can show."""
    tree: Tree = []
    pictures: set[str] = set()
    for depth, held, parts in files.tree(where, pointer):
        scripts = {}
        for part in parts:
            if part.type.name == "MonoBehaviour":
                fields = files.fields(part)
                scripts[files.script(part).rpartition(".")[2]] = fields
                pictures.update(files.pictures(part, fields))
                if "m_Sprite" in fields:
                    fields["m_Sprite"] = files.name_of(part, fields["m_Sprite"])
        tree.append((depth, held, scripts))
    return tree, pictures


def _add(
    window: ElementTree.Element, tree: Tree, pictures: set[str], elements: list[tuple[str, assets.Fields]]
) -> None:
    for number, name in ((element["linkedUiID"], element["drawn"]) for _, element in elements if "drawn" in element):
        image = next(scripts["Image"] for _, _, scripts in tree if number in _numbers(scripts))
        pictures.discard(image["m_Sprite"])
        pictures.add(name)
        image["m_Sprite"] = name
    filled = dict(_filled(tree, elements))
    pressed = set(_pressed(elements))
    named = {element["linkedUiID"]: element["hotspotLabel"] for _, element in elements if element.get("hotspotLabel")}
    above = [window]
    for at, (depth, held, scripts) in enumerate(tree):
        part = ElementTree.SubElement(above[depth], "part", {"name": held["m_Name"], **_shown(scripts, filled.get(at))})
        if "Button" in scripts and not _calls(scripts["Button"]) and not _numbers(scripts) & pressed:
            part.set("idle", "1")
        for number in _numbers(scripts) & named.keys():
            part.set("text", named[number])
        above[depth + 1 :] = [part]
    window.extend(ElementTree.Element("picture", name=name) for name in sorted(pictures))


def _shown(scripts: dict[str, assets.Fields], filled: str | None) -> dict[str, str]:
    """What a part shows and what kind of control it is, as the attributes of its element."""
    shown = {}
    if "Text" in scripts and _is_seen(scripts["Text"]):
        shown["text"] = scripts["Text"]["m_Text"] if filled is None else filled
        shown["colour"] = hexadecimal(scripts["Text"]["m_Color"])
    if "Image" in scripts and _is_seen(scripts["Image"]):
        shown["picture"] = scripts["Image"]["m_Sprite"]
        if scripts["Image"]["m_Type"] == FILLED:
            shown["share"] = str(scripts["Image"]["m_FillAmount"])
    for kind in CONTROLS:
        if kind in scripts:
            shown["control"] = kind
    if "Toggle" in scripts:
        shown["on"] = str(scripts["Toggle"]["m_IsOn"])
        shown["grouped"] = str(int(scripts["Toggle"]["m_Group"]["m_PathID"] != 0))
    return shown


def hexadecimal(colour: assets.Fields) -> str:
    return "".join(f"{round(colour[part] * 255):02X}" for part in "rgb")


def _is_seen(drawn: assets.Fields) -> bool:
    return bool(drawn["m_Color"]["a"] > UNSEEN)


def _filled(tree: Tree, elements: list[tuple[str, assets.Fields]]) -> Iterator[tuple[int, str]]:
    """The place in the tree of every text the engine writes in as a window opens, and what it writes."""
    for kind, element in elements:
        for number in _linked(element):
            at = next((at for at, (_, _, scripts) in enumerate(tree) if number in _numbers(scripts)), None)
            if at is None:
                continue  # one element of the Archives points at nothing
            if kind == "MenuLabel" and element["labelType"] == 0:
                yield at, element["label"]
            elif kind in FILLS_FIRST + FILLS_SLOTS and (first := _first_text(tree, at)) is not None:
                yield first, element["label"] if kind in FILLS_FIRST else ""


def _first_text(tree: Tree, at: int) -> int | None:
    """The first text that is switched on at that place or under it."""
    off = None
    for place in range(at, len(tree)):
        depth, held, scripts = tree[place]
        if place > at and depth <= tree[at][0]:
            return None
        if off is not None and depth > off:
            continue
        off = None if held["m_IsActive"] else depth
        if off is None and "Text" in scripts:
            return place
    return None


def _pressed(elements: list[tuple[str, assets.Fields]]) -> Iterator[int]:
    """The numbers of the controls whose element does something at a click."""
    for kind, element in elements:
        click = element["buttonClickType"] if kind == "MenuButton" else None
        if click != TELLS_CODE and (click != RUNS_SCRIPT or element["actionList"]["m_PathID"]):
            yield from _linked(element)


def _linked(element: assets.Fields) -> list[int]:
    """The numbers by which an element of the engine finds its objects in the window."""
    return [slot["uiButtonID"] for slot in element["uiSlots"]] if "uiSlots" in element else [element["linkedUiID"]]


def _numbers(scripts: dict[str, assets.Fields]) -> set[int]:
    return {scripts["ConstantID"]["constantID"]} if "ConstantID" in scripts else set()


def _calls(button: assets.Fields) -> bool:
    return bool(button["m_OnClick"]["m_PersistentCalls"]["m_Calls"])


if __name__ == "__main__":
    Path(sys.argv[1]).write_bytes(ElementTree.tostring(windows(assets.Files()), encoding="utf-8"))
