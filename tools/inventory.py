r"""What there is to hear and do in the game, counted from its files, without the game.

    python tools\inventory.py                 the counts, per room, per window and of the kinds of steps
    python tools\inventory.py rooms ThroneRoom    the people and things of the rooms, and what takes a walk
    python tools\inventory.py windows Map     the elements of the windows, each with its text or without
    python tools\inventory.py layouts Map     what a window draws, in the order the game keeps it
    python tools\inventory.py pictures Icon  the pictures, each with the windows it can appear in
    python tools\inventory.py talks Garden    the conversations with their choices and time limits
    python tools\inventory.py steps TextPrompt    every step of that kind with what it holds
    python tools\inventory.py scripts CastleMapOpen    the scripts of the game, each with its steps in order

The word after a command is optional and keeps what has it in its name. The output is full of
spoilers: it is for who builds, never for who is going to play.

Counting rule: what lies in the files counts once per place it lies in. A person who has their own
copy in two rooms counts twice; what the game makes a copy of while playing counts once.
"""

import io
import sys
from collections import Counter
from collections.abc import Iterator
from typing import Any

import assets

Fields = dict[str, Any]
TIMED, LISTED = "isTimed", "options"
STOPS, JUMPS = 1, 2  # what a step's endAction says; 0 is the next one
NOTHING: tuple[Any, ...] = (0, -1, "", [])  # what a step holds where it was not filled in
CONTROLS = {f"UnityEngine.UI.{name}" for name in ("Button", "Toggle", "Slider", "Dropdown", "InputField", "ScrollRect")}


def rooms(files: assets.Files) -> dict[str, list[str]]:
    """Per room what takes a click, with what kind it is and whether it is on from the start."""
    found = {}
    for scene, file in files.scenes():
        lines = [
            f"{thing['hotspotName'] or files.owner(place, thing)}"
            f"{', person' if files.above(place, thing, 'AC.NPC') is not None else ''}"
            f"{', use' if thing['provideUseInteraction'] else ''}{', look' if thing['provideLookInteraction'] else ''}"
            f"{', item' if thing['provideInvInteraction'] else ''}"
            for place, thing in files.of_class(file, "AC.Hotspot")
        ]
        lines += [f"walk: {files.owner(place, walk)}" for place, walk in files.of_class(file, "AC.AC_Trigger")]
        found[scene] = sorted(lines)
    return found


def windows(files: assets.Files) -> dict[str, list[str]]:
    """Per window its elements; one that shows no text of its own says so."""
    found = {}
    for place, manager in files.of_class(None, "AC.MenuManager"):
        for pointer in manager["menus"]:
            where, menu = files.follow(place, pointer)
            lines = []
            for part in menu["elements"]:
                _, element = files.follow(where, part)
                text = element.get("label") or ""
                lines.append(f"{files.kind(where, part)} {element['title']}: {text or 'NO TEXT'}")
            found[menu["title"]] = lines
    return found


def layouts(files: assets.Files) -> dict[str, list[str]]:
    """Per window what it draws, in the order the game keeps it: texts, pictures and controls. What is
    switched off in the file has a minus: the game switches it on when it is needed."""
    found = {}
    for place, manager in files.of_class(None, "AC.MenuManager"):
        for pointer in manager["menus"]:
            where, menu = files.follow(place, pointer)
            found[menu["title"]] = [
                f"{'  ' * depth}{'' if held['m_IsActive'] else '-'}{held['m_Name']}{drawn}"
                for depth, held, parts in files.tree(where, menu["canvas"])
                if (drawn := "".join(_drawn(files, part) for part in parts))
            ]
    return found


def pictures(files: assets.Files) -> dict[str, list[str]]:
    """Per picture the windows it can appear in: drawn there from the start, or held by a script of the
    window that puts it there while playing."""
    found: dict[str, set[str]] = {}
    for place, manager in files.of_class(None, "AC.MenuManager"):
        for pointer in manager["menus"]:
            where, menu = files.follow(place, pointer)
            for _, _, parts in files.tree(where, menu["canvas"]):
                for part in parts:
                    if part.type.name == "MonoBehaviour":
                        for name in files.pictures(part, files.fields(part)):
                            found.setdefault(name, set()).add(menu["title"])
    return {name: sorted(windows) for name, windows in sorted(found.items())}


def _drawn(files: assets.Files, part: Any) -> str:
    kind = files.script(part)
    if kind == "UnityEngine.UI.Text":
        return f" | text {files.fields(part)['m_Text']!r}"
    if kind == "UnityEngine.UI.Image":
        return f" | picture {files.name_of(part, files.fields(part)['m_Sprite'])}"
    return f" | {kind.rpartition('.')[2].upper()}" if kind in CONTROLS else ""


def talks(files: assets.Files) -> dict[str, list[str]]:
    """Per conversation its choices, first how long the game waits when it has a limit."""
    found = {}
    for scene, file in files.places():
        for place, talk in files.of_class(file, "AC.Conversation"):
            lines = [f"TIMED {talk['timer']:g} s, then choice {talk['defaultOption'] + 1}"] if talk[TIMED] else []
            lines += [option["label"] for option in talk[LISTED]]
            found[f"{scene}/{files.owner(place, talk)} {place.path_id}"] = lines
    return found


def steps(files: assets.Files, kind: str) -> dict[str, list[str]]:
    """Every step of a script of that kind, with the fields that are its own."""
    found: dict[str, list[str]] = {}
    for scene, file in files.places():
        for place, step in files.of_class(file, f"AC.{kind}"):
            found.setdefault(scene, []).append(_own(files, place, step))
    return found


def scripts(files: assets.Files) -> dict[str, list[str]]:
    """Per script its steps in order, each with the step it goes on to. A choice tells that itself, per
    outcome: resultAction 1 stops, 2 goes to its skipAction, and none goes to the next step."""
    found = {}
    for scene, file in files.places():
        for kind in ("ActionListAsset", "Cutscene", "Interaction"):
            for place, script in files.of_class(file, f"AC.{kind}"):
                lines = []
                for number, pointer in enumerate(script["actions"]):
                    at, step = files.follow(place, pointer)
                    chooses = "resultActionTrue" in step or "endings" in step
                    end = 0 if chooses else step["endAction"]
                    goes = {STOPS: ", then stops", JUMPS: f", then {step['skipAction']}"}.get(end, "")
                    lines.append(f"{number} {files.script(at).removeprefix('AC.')}{goes}: {_own(files, at, step)}")
                name = script["m_Name"] or files.owner(place, script)
                found[f"{scene}/{name} {place.path_id}"] = lines
    return found


def _own(files: assets.Files, place: Any, step: Fields) -> str:
    """The fields that are a step's own, a pointer by the name of what it points at; one that is not shown is
    nought, minus one, no or nothing."""

    def plain(value: Any) -> Any:
        if isinstance(value, dict):
            return files.name_of(place, value) if "m_PathID" in value else {k: plain(v) for k, v in value.items()}
        return [plain(held) for held in value] if isinstance(value, list) else value

    names = list(step)[list(step).index("nodeHeight") + 1 :]
    return "; ".join(f"{name}={shown}" for name in names if (shown := plain(step[name])) not in NOTHING)


def counts(files: assets.Files) -> Iterator[str]:
    for scene, lines in rooms(files).items():
        walks = sum(line.startswith("walk: ") for line in lines)
        people = sum(", person" in line for line in lines)
        yield f"room {scene}: {len(lines) - walks} to click, of which {people} people; {walks} to walk into"
    for title, lines in windows(files).items():
        yield f"window {title}: {len(lines)} elements, {sum(line.endswith('NO TEXT') for line in lines)} without text"
    held = talks(files)
    timed = [lines[0] for lines in held.values() if lines and lines[0].startswith("TIMED")]
    yield f"talks: {len(held)}, with {sum(len(x) for x in held.values()) - len(timed)} choices; {len(timed)} timed"
    kinds = Counter(name for _, file in files.places() for name in files.classes(file))
    for name, count in sorted(kinds.items()):
        yield f"script {name}: {count}"


def main(words: list[str]) -> None:
    if isinstance(sys.stdout, io.TextIOWrapper):  # pragma: no branch, a test may catch the output otherwise
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    files = assets.Files()
    if not words:
        print("\n".join(counts(files)))
        return
    command, name = words[0], words[1] if len(words) > 1 else ""
    found = steps(files, name) if command == "steps" else COMMANDS[command](files)
    for title, lines in found.items():
        if command == "steps" or name in title:
            print("\n  ".join([title, *lines]))


COMMANDS = {
    "rooms": rooms,
    "windows": windows,
    "layouts": layouts,
    "pictures": pictures,
    "talks": talks,
    "scripts": scripts,
}

if __name__ == "__main__":
    main(sys.argv[1:])
