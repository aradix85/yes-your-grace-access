r"""What the screen shows beside what the mod says of it, per window, in the running game.

    python tools\compare.py              the windows that are open now
    python tools\compare.py tour         every window of the game, opened one after another and closed again
    python tools\compare.py tour Map     only the windows with Map in their name

A line begins with what is the matter:

    not said      a text on the screen that is in no item of the mod's list
    only a name   an item with none of the screen's words in it: the mod made its words, or took the
                  name an object has inside the game
    twice         an item that is there more than once with the same words
    picture       a picture that belongs to no control, so nothing says it; most are decoration, and
                  which mean something is for the reader to judge

Clean is not proof: a text can be said in the wrong place or at the wrong moment.
"""

import io
import json
import re
import sys
import time
from collections import Counter
from typing import Any

import bridge

Part = dict[str, Any]
ROLES = re.compile(r", (button|check box|slider|list|edit|inventory item|checked|not checked|selected|unavailable)\b")


def plain(text: str) -> str:
    """Without roles, spaces alike: what is left is what both sides should share. The game has no markup:
    what it puts between angle brackets is part of what it says."""
    return " ".join(ROLES.sub("", text).split()).casefold()


def differences(parts: list[Part], items: list[str]) -> list[str]:
    """The faults of one window, from what is drawn in it and what the mod lists for it."""
    shown = [plain(part["text"]) for part in parts if part["text"] and part["text"].strip()]
    said = [plain(item.removeprefix("> ")) for item in items]
    found = [f"not said: {text}" for text in dict.fromkeys(shown) if not any(text in words for words in said)]
    found += [f"only a name: {words}" for words in said if not any(text in words for text in shown)]
    found += [f"twice: {words}" for words, times in Counter(said).items() if times > 1]
    pictures = [part["picture"] for part in parts if part["picture"] and not part["control"]]
    found += [f"picture: {name}, {times}" for name, times in Counter(pictures).items()]
    return found


def report(title: str, parts: list[Part], items: list[str]) -> str:
    said = "\n".join(f"    {item}" for item in items)
    return "\n  ".join([f"{title}: {len(items)} items", *differences(parts, items)]) + "\n" + said


def open_now() -> str:
    """Every open window that both sides know."""
    listed = {area["area"].casefold(): area["items"] for area in bridge.query("areas")}
    windows = [window for window in bridge.query("drawn") if window["window"].casefold() in listed]
    return "\n".join(report(w["window"], w["parts"], listed[w["window"].casefold()]) for w in windows)


OPEN = """
var menu = PlayerMenus.GetMenuWithName(NAME);
var toggle = PlayerMenus.GetElementWithName("Resource Panel", BUTTON) as MenuToggle;
if (toggle != null && toggle.actionListOnClick != null) AdvGame.RunActionListAsset(toggle.actionListOnClick);
else menu.TurnOn();
"""
BUTTONS = {"Quest Log": "Archives", "Map": "Map", "Lord Panel": "Allies", "Preferences": "Options"}
TITLES = "PlayerMenus.GetMenus(true).Where(m => m.menuSource != MenuSource.AdventureCreator).Select(m => m.title)"


def tour(name: str) -> None:
    """Open each window as its button does, or else directly, and lay both sides beside each other."""
    for title in bridge.do("eval", TITLES)["result"]:
        if name not in title:
            continue
        names = OPEN.replace("NAME", json.dumps(title)).replace("BUTTON", json.dumps(BUTTONS.get(title, "")))
        bridge.do("eval", names)
        time.sleep(1.2)
        window = next((w for w in bridge.query("drawn") if w["window"] == title), None)
        area = next((a for a in bridge.query("areas") if a["area"].casefold() == title.casefold()), None)
        print(report(title, window["parts"] if window else [], area["items"] if area else []), flush=True)
        bridge.do("eval", f"PlayerMenus.GetMenuWithName({json.dumps(title)}).TurnOff();")


def main(words: list[str]) -> None:
    if isinstance(sys.stdout, io.TextIOWrapper):  # pragma: no branch, a test may catch the output otherwise
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if words:
        tour(words[1] if len(words) > 1 else "")
    else:
        print(open_now())


if __name__ == "__main__":
    main(sys.argv[1:])
