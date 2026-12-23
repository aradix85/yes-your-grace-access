r"""What the screen shows beside what the layer says of it, per window, in the running game.

    python tools\compare.py              the windows that are open now
    python tools\compare.py tour         every window of the game, opened one after another and closed again
    python tools\compare.py tour Map     only the windows with Map in their name

A line begins with what is the matter:

    not said      a text on the screen that is neither in the title nor in the list of the layer; also one
                  that is scrolled away
    only a name   an item with none of the screen's words in it, nor made of words from words.txt
    no name       so many items say nothing at all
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
NUMBER = r"[-+]?\d[\d.,/]*"


def plain(text: str) -> str:
    """Spaces alike and without colons, which the layer leaves out at an end. The game has no markup:
    what it puts between angle brackets is part of what it says."""
    return " ".join(text.replace(":", " ").replace("\uff1a", " ").split()).casefold()


def holds(words: str, text: str) -> bool:
    """Whether a text stands in it as whole words: a 5 is not in 15."""
    return re.search(rf"(?<!\w){re.escape(text)}(?!\w)", words) is not None


def own(words: list[str]) -> re.Pattern[str]:
    """What an item looks like that holds nothing but words of the layer, with the numbers put in."""
    each = "|".join(
        re.escape(plain(word)).replace(r"\{0\}", NUMBER).replace(r"\{1\}", NUMBER) for word in words if word
    )
    return re.compile(rf"(?:{each})(?: \d+)?(?:, (?:{each}))*")


def differences(parts: list[Part], title: str, items: list[str], ours: re.Pattern[str]) -> list[str]:
    """The faults of one window, from what is drawn in it and what the layer has for it."""
    shown = [text for part in parts if (text := plain(part["text"] or ""))]
    said = [plain(item.removeprefix("> ")) for item in items]
    whole = " ".join([plain(title), *said])  # a long text is an item per sentence
    found = [f"not said: {text}" for text in dict.fromkeys(shown) if not holds(whole, text)]
    found += [
        f"only a name: {words}"
        for words in said
        if words and not ours.fullmatch(words) and not any(holds(words, text) or holds(text, words) for text in shown)
    ]
    found += [f"no name: {said.count('')}"] * ("" in said)
    found += [f"twice: {words}" for words, times in Counter(said).items() if words and times > 1]
    pictures = [part["picture"] for part in parts if part["picture"] and not part["control"]]
    found += [f"picture: {name}, {times}" for name, times in Counter(pictures).items()]
    return found


def report(name: str, parts: list[Part], title: str, items: list[str], ours: re.Pattern[str]) -> str:
    said = "".join(f"\n    {item}" for item in items)
    return "\n  ".join([f"{name}: {title}, {len(items)} items", *differences(parts, title, items, ours)]) + said


def open_now() -> str:
    """Every open window that both sides know."""
    ours = own(bridge.query("words"))
    drawn = {window["window"]: window["parts"] for window in bridge.query("drawn")}
    return "\n".join(
        report(read["window"], drawn[read["window"]], read["title"], read["items"], ours)
        for read in bridge.query("lists")
    )


OPEN = """
var menu = PlayerMenus.GetMenuWithName(NAME);
var toggle = PlayerMenus.GetElementWithName("Resource Panel", BUTTON) as MenuToggle;
if (toggle != null && toggle.actionListOnClick != null) AdvGame.RunActionListAsset(toggle.actionListOnClick);
else menu.TurnOn(false);
"""
BUTTONS = {"Quest Log": "Archives", "Map": "Map", "Lord Panel": "Allies", "Preferences": "Options"}
TITLES = "PlayerMenus.GetMenus(true).Where(m => m.menuSource != MenuSource.AdventureCreator).Select(m => m.title)"


def tour(name: str) -> None:
    """Open each window as its button does, or else directly, and lay both sides beside each other."""
    ours = own(bridge.query("words"))
    for title in bridge.do("eval", TITLES)["result"]:
        if name not in title:
            continue
        names = OPEN.replace("NAME", json.dumps(title)).replace("BUTTON", json.dumps(BUTTONS.get(title, "")))
        bridge.do("eval", names)
        time.sleep(1.2)
        drawn: list[Part] = next((window["parts"] for window in bridge.query("drawn") if window["window"] == title), [])
        nothing: dict[str, Any] = {"title": "", "items": []}
        read = next((window for window in bridge.query("lists") if window["window"] == title), nothing)
        print(report(title, drawn, read["title"], read["items"], ours), flush=True)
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
