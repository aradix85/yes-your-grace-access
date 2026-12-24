r"""What the screen shows beside what the layer says of it, per window, in the running game.

    python tools\compare.py              the windows that are open now
    python tools\compare.py tour         every window of the game, one after another, with the others closed
    python tools\compare.py tour Map     only the windows with Map in their name

A line begins with what is the matter:

    not said      a text on the screen that is neither in the title nor in the list of the layer; also one
                  that is scrolled away, or folded beside the screen as the tasks are
    only a name   an item with none of the screen's words in it, nor made of words from words.txt; also what is
                  carried, since only the pointer shows that name
    no name       so many items say nothing at all
    twice         an item that is there more than once with the same words
    picture       a picture that belongs to no control, so nothing says it; most are decoration, and
                  which mean something is for the reader to judge
    told          on a tour: so many times it was said by itself as it opened, its title with as much of its list as
                  the layer means to say then, where that should be once; or not at all, when it is empty,
                  lies beside the room with something to press, or lets the click through
    cut off       on a tour: so many times something was cut off, though no key was pressed

On a tour what was said by itself stands under the list, whichever window it came from. The game explains some
windows in a message when they open for the first time, and that can come over them before they are said.

Clean is not proof: a text can be said in the wrong place or at the wrong moment.
"""

import io
import re
import sys
from collections import Counter
from typing import Any

import bridge
import snippet

Part = dict[str, Any]
Read = dict[str, Any]  # a window as the layer reads it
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


def told(read: Read, log: list[bridge.Entry]) -> list[str]:
    """What went wrong in saying a window as it opened."""

    def letters(text: str) -> str:
        return re.sub(r"\W", "", text)

    opening = letters(read["title"] + "".join(read["items"][: read["opening"]]))
    times = sum(letters(text) == opening for _, _, kind, text in log if kind == "say" and opening)
    cut = sum(kind == "cancel" for _, _, kind, _ in log)
    return [f"told: {times}"] * (times != int(read["speaks"] and opening != "")) + [f"cut off: {cut}"] * (cut > 0)


def report(parts: list[Part], read: Read, ours: re.Pattern[str]) -> str:
    items = read["items"]
    faults = [f"  {fault}" for fault in differences(parts, read["title"], items, ours)]
    return "\n".join(
        [f"{read['window']}: {read['title']}, {len(items)} items", *faults, *(f"    {item}" for item in items)]
    )


def open_now() -> str:
    """Every open window that both sides know."""
    ours = own(bridge.query("words"))
    drawn = {window["window"]: window["parts"] for window in bridge.query("drawn")}
    return "\n".join(report(drawn[read["window"]], read, ours) for read in bridge.query("lists"))


# One library for all windows, since compiling takes longer than all the rest. It ends the scripts that run and closes
# what is open, and opens the next window as its button does, or else directly.
TURN = """
string[] names = argument.Split('|');
KickStarter.actionListManager.KillAllLists();
foreach (Menu open in PlayerMenus.GetMenus(true).Where(menu => menu.IsEnabled()).ToList()) open.TurnOff(false);
GlobalVariables.SetIntegerValue(48, 0);  // textPromptCheck: a message closed in this way would answer the next one too
KickStarter.actionListManager.SetCorrectGameState();
MenuToggle toggle = PlayerMenus.GetElementWithName("Resource Panel", names[1]) as MenuToggle;
if (toggle != null && toggle.actionListOnClick != null) AdvGame.RunActionListAsset(toggle.actionListOnClick);
else PlayerMenus.GetMenuWithName(names[0]).TurnOn(false);
"""
BUTTONS = {"Quest Log": "Archives", "Map": "Map", "Lord Panel": "Allies", "Preferences": "Options"}
TITLES = "PlayerMenus.GetMenus(true).Where(m => m.menuSource != MenuSource.AdventureCreator).Select(m => m.title)"


def tour(name: str) -> None:
    """Every window by itself, with both sides beside each other. The last one stays open."""
    ours = own(bridge.query("words"))
    titles = [title for title in bridge.do("eval", TITLES)["result"] if name in title]
    turn = snippet.compile_code(TURN)
    for title in titles:
        log = bridge.follow(bridge.do("run", f"{turn}|{title}|{BUTTONS.get(title, '')}")["cursor"])
        drawn: list[Part] = next((window["parts"] for window in bridge.query("drawn") if window["window"] == title), [])
        read: Read | None = next((window for window in bridge.query("lists") if window["window"] == title), None)
        if read is None:
            print(f"{title}: closed itself again", flush=True)
            continue
        said = [f"    said: {text}" for _, _, kind, text in log if kind == "say"]
        print("\n".join([report(drawn, read, ours), *(f"  {fault}" for fault in told(read, log)), *said]), flush=True)


def main(words: list[str]) -> None:
    if isinstance(sys.stdout, io.TextIOWrapper):  # pragma: no branch, a test may catch the output otherwise
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if words:
        tour(words[1] if len(words) > 1 else "")
    else:
        print(open_now())


if __name__ == "__main__":
    main(sys.argv[1:])
