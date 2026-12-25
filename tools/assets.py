"""The game's data files, read without the game.

A room is a Unity file `levelN`; N is its place in the list of scenes the game was built with. What
rooms share lies in the `.assets` files beside them. What an object is, is told by the script on it.
The files do not describe the fields of a script; that comes from the game's own libraries, with
TypeTreeGeneratorAPI. The whole game is read in some seconds.
"""

from collections.abc import Iterator
from pathlib import Path
from typing import Any

import UnityPy
from UnityPy.classes import PPtr
from UnityPy.enums import ClassIDType
from UnityPy.files import SerializedFile
from UnityPy.helpers.Tpk import get_typetree_node
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator

import game

UNITY = "2018.2.18f1"
SHARED = "shared"

Fields = dict[str, Any]
Pointer = dict[str, int]


class _Generator(TypeTreeGenerator):  # type: ignore[misc]  # the library carries no types
    """The generator, put right in one place: it calls a list of texts a text, which UnityPy then reads as
    one text. A text whose characters are not characters is a list."""

    def get_nodes(self, assembly: str, fullname: str) -> Any:
        nodes = super().get_nodes(assembly, fullname)
        for node, array, holds in zip(nodes, nodes[1:], nodes[3:], strict=False):
            if node.m_Type == "string" and array.m_Type == "Array" and holds.m_Type != "char":
                node.m_Type = "vector"
        return nodes


class Files:
    """Every data file of the game, open at once, so that one can point into another."""

    def __init__(self) -> None:
        paths = [path for path in game.DATA.iterdir() if path.name.startswith("level") or path.suffix == ".assets"]
        managers = UnityPy.load(str(game.DATA / "globalgamemanagers"))
        built = next(found for found in managers.objects if found.type.name == "BuildSettings").read_typetree()
        self._scenes = [Path(scene).stem for scene in built["scenes"]]
        self._environment = UnityPy.load(*map(str, sorted(paths)))
        self._generator = _Generator(UNITY)
        self._generator.load_local_dll_folder(str(game.MANAGED))
        self._scripts: dict[tuple[str, int, int], tuple[str, str]] = {}
        self._behaviours: dict[str, list[tuple[Any, str]]] = {}

    def places(self) -> Iterator[tuple[str, SerializedFile]]:
        """(name of the room, its file), and the files rooms share under the name `shared`."""
        for path, file in list(self._environment.files.items()):
            name = Path(path).name
            yield self._scenes[int(name.removeprefix("level"))] if name.startswith("level") else SHARED, file

    def scenes(self) -> Iterator[tuple[str, SerializedFile]]:
        return ((name, file) for name, file in self.places() if name != SHARED)

    def _script(self, found: Any) -> tuple[str, str]:
        """(library, class) of the script on an object, from the head every script has."""
        head = found.read_typetree(get_typetree_node(ClassIDType.MonoBehaviour, found.version), check_read=False)
        pointer = head["m_Script"]
        key = (found.assets_file.name, pointer["m_FileID"], pointer["m_PathID"])
        if key not in self._scripts:
            script = PPtr(assetsfile=found.assets_file, **pointer).deref().read()
            name = f"{script.m_Namespace}.{script.m_ClassName}".removeprefix(".")
            self._scripts[key] = (script.m_AssemblyName, name)
        return self._scripts[key]

    def _in(self, file: SerializedFile) -> list[tuple[Any, str]]:
        """(object, class) of every script in the file: asked for each class anew, so read once."""
        if file.name not in self._behaviours:
            scripts = [found for found in list(file.objects.values()) if found.type.name == "MonoBehaviour"]
            self._behaviours[file.name] = [(found, self._script(found)[1]) for found in scripts]
        return self._behaviours[file.name]

    def classes(self, file: SerializedFile) -> Iterator[str]:
        return (kind for _, kind in self._in(file))

    def of_class(self, file: SerializedFile | None, name: str) -> Iterator[tuple[Any, Fields]]:
        """(object, fields) of every script of that class in the file, or in all files."""
        for held in [file] if file else [held for _, held in self.places()]:
            for found, kind in self._in(held):
                if kind == name:
                    yield found, self.fields(found)

    def menus(self) -> Iterator[tuple[Any, Fields]]:
        """(object, fields) of every window, in the order of the game's own list."""
        for place, manager in self.of_class(None, "AC.MenuManager"):
            for pointer in manager["menus"]:
                yield self.follow(place, pointer)

    def fields(self, found: Any) -> Fields:
        fields: Fields = found.read_typetree(self._generator.get_nodes_up(*self._script(found)))
        return fields

    def _deref(self, place: Any, pointer: Pointer) -> Any:
        return PPtr(assetsfile=place.assets_file, **pointer).deref()

    def follow(self, place: Any, pointer: Pointer) -> tuple[Any, Fields]:
        """(object, fields) of the script a pointer read from `place` points at."""
        found = self._deref(place, pointer)
        return found, self.fields(found)

    def kind(self, place: Any, pointer: Pointer) -> str:
        return self._script(self._deref(place, pointer))[1].removeprefix("AC.")

    def owner(self, place: Any, script: Fields) -> str:
        """The name of the object a script sits on."""
        name: str = self._deref(place, script["m_GameObject"]).read_typetree()["m_Name"]
        return name

    def tree(self, place: Any, pointer: Pointer, depth: int = 0) -> Iterator[tuple[int, Fields, list[Any]]]:
        """(depth, object, its parts) for the object a pointer points at, or that of the part it points at, and
        all that hangs under it, in the order the game keeps."""
        part = self._deref(place, pointer)
        held = part if part.type.name == "GameObject" else self._deref(part, part.read_typetree()["m_GameObject"])
        fields = held.read_typetree()
        parts = [self._deref(held, part["component"]) for part in fields["m_Component"]]
        yield depth, fields, parts
        placed = next(part for part in parts if part.type.name.endswith("Transform"))
        for child in placed.read_typetree()["m_Children"]:
            yield from self.tree(placed, child, depth + 1)

    def name_of(self, place: Any, pointer: Pointer) -> str:
        """The name of what a pointer points at, for a part that of its object; empty when there is none."""
        if not pointer["m_PathID"]:
            return ""
        found = self._deref(place, pointer)
        fields = self.fields(found) if found.type.name == "MonoBehaviour" else found.read_typetree()
        loose = fields.get("m_Name") or not fields["m_GameObject"]["m_PathID"]
        return str(fields["m_Name"] if loose else self.owner(found, fields))

    def pictures(self, place: Any, fields: Any) -> Iterator[str]:
        """The names of the pictures a script holds, to put on the screen while playing."""
        if isinstance(fields, list):
            for held in fields:
                yield from self.pictures(place, held)
        elif isinstance(fields, dict) and "m_PathID" in fields:
            if fields["m_PathID"] and self._deref(place, fields).type.name == "Sprite":
                yield self.name_of(place, fields)
        elif isinstance(fields, dict):
            for name, held in fields.items():
                if name != "m_Script":  # the layout from the libraries reads this one askew; see _script
                    yield from self.pictures(place, held)

    def script(self, found: Any) -> str:
        """The class of the script when the part is one, or else the kind of part."""
        return self._script(found)[1] if found.type.name == "MonoBehaviour" else str(found.type.name)

    def above(self, place: Any, script: Fields, name: str) -> Any:
        """The script of that class on the object another one sits on, or else on the nearest it hangs under, if any."""
        held = self._deref(place, script["m_GameObject"])
        while True:
            parts = [part["component"] for part in held.read_typetree()["m_Component"]]
            loose = [self._deref(held, part) for part in parts]
            found = next((part for part in loose if self.script(part) == name), None)
            if found is not None:
                return found
            above = next(part for part in loose if part.type.name.endswith("Transform")).read_typetree()["m_Father"]
            if not above["m_PathID"]:
                return None
            held = self._deref(held, self._deref(held, above).read_typetree()["m_GameObject"])
