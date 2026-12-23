r"""Every window of the game as its files hold it, written out for the plugin's tests in C#:

    python tools\windows.py tests\plugin\bin\Release\windows.xml

A part is an object of the window, in the order the game keeps. Each counts as switched on, since the
game may switch it on. A text is the one the running game begins with: the engine overwrites a good
deal of them from its own list of elements, and empties what it fills while playing.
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
RUNS_SCRIPT, TELLS_CODE = 3, 4  # what a click is for: a script named beside it, or code that this game does not have
UNSEEN = 0.02  # how solid a text has to be to be seen

Tree = list[tuple[int, assets.Fields, dict[str, Any]]]


def windows(files: assets.Files) -> ElementTree.Element:
    found = ElementTree.Element("windows")
    for place, manager in files.of_class(None, "AC.MenuManager"):
        for pointer in manager["menus"]:
            where, menu = files.follow(place, pointer)
            found.append(_window(files, where, menu))
    return found


def _window(files: assets.Files, where: Any, menu: assets.Fields) -> ElementTree.Element:
    tree: Tree = [
        (depth, held, {files.script(part).rpartition(".")[2]: files.fields(part) for part in parts if _is_script(part)})
        for depth, held, parts in files.tree(where, menu["canvas"])
    ]
    elements = [(files.kind(where, part), files.follow(where, part)[1]) for part in menu["elements"]]
    filled = dict(_filled(tree, elements))
    pressed = set(_pressed(elements))
    window = ElementTree.Element("window", title=menu["title"])
    above = [window]
    for at, (depth, held, scripts) in enumerate(tree):
        part = ElementTree.SubElement(above[depth], "part", {"name": held["m_Name"], **_shown(scripts, filled.get(at))})
        if "Button" in scripts and not _calls(scripts["Button"]) and not _numbers(scripts) & pressed:
            part.set("idle", "1")
        above[depth + 1 :] = [part]
    return window


def _is_script(part: Any) -> bool:
    return bool(part.type.name == "MonoBehaviour")


def _shown(scripts: dict[str, assets.Fields], filled: str | None) -> dict[str, str]:
    """What a part shows and what kind of control it is, as the attributes of its element."""
    shown = {}
    if "Text" in scripts and scripts["Text"]["m_Color"]["a"] > UNSEEN:
        shown["text"] = scripts["Text"]["m_Text"] if filled is None else filled
    for kind in CONTROLS:
        if kind in scripts:
            shown["control"] = kind
    if "Toggle" in scripts:
        shown["on"] = str(scripts["Toggle"]["m_IsOn"])
        shown["grouped"] = str(int(scripts["Toggle"]["m_Group"]["m_PathID"] != 0))
    return shown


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
