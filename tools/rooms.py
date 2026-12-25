"""The rooms of the game and who is in them, as windows.py writes them out."""

from collections.abc import Iterator
from typing import Any
from xml.etree import ElementTree

import assets

STANDS, IDLE = 3, 0  # what a step that moves somebody does: sets how they are from now on, when they do nothing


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
