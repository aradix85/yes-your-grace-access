r"""Start the game with the bridge, ask it questions, tell it what to do, and stop it.

    python tools\bridge.py launch                 start the game, wait until it answers
    python tools\bridge.py launch -silent         the same as a trial: no sound, no speech, no real key,
                                                  saves and options in a folder of their own
    python tools\bridge.py quit                   stop the game, wait until it is gone

    python tools\bridge.py alive                  scene, mode, frame
    python tools\bridge.py state                  mode, open windows, lines, choices, what is running
    python tools\bridge.py room                   the people, things and exits, where the king is, and the list the
                                                  layer makes of them
    python tools\bridge.py variables crown        the game's variables whose name holds crown
    python tools\bridge.py drawn                  every text, picture and control on the screen, per window, and
                                                  whether a click on it gets there
    python tools\bridge.py lists                  every open window as the layer reads it, which is in front and
                                                  where the player stands in it
    python tools\bridge.py words                  what the layer can say of its own, in the language of the game
    python tools\bridge.py events 120             the log after number 120
    python tools\bridge.py wait mode 120 60 Normal    until the log holds it after 120, or 60 s

    python tools\bridge.py play "DownArrow Return"     keys one by one, and after each what was heard
    python tools\bridge.py do press "Space:3"     keys in a row without waiting; :3 holds one three seconds
    python tools\bridge.py do mouse "960 540"     let the pointer of a trial rest there
    python tools\bridge.py do speaks 2.5          a trial goes on as if NVDA spoke that many seconds on each text
    python tools\bridge.py do eval "Time.frameCount"                C# in the game; @path reads it from a file
    python tools\bridge.py do record "AC.Menu.TurnOn|self"          log every call of a method

Keys have Unity's names: Return, UpArrow, LeftShift+Tab, Alpha1; in a field one types in, C A T gives cat.
A program that ends all it started, as the Claude app does at an update, ends a game launched inside it too.

Every answer carries a cursor, the number the game's log stood at: act, then wait from the cursor of
the call that acted, and the change is found even if it came before the wait began. The log names:
scene, mode, menus and has, which is what the king has (each when it changed), open (a window, in the
order the game opens them, also within one frame), line (the game's own dialogue), say and cancel
(the mod), call (a recorded method). Exit status 2 means no answer came, which says unknown, not no:
do not repeat an action, ask `alive` instead.
"""

import io
import json
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path
from typing import Any

import channel
import game
import snippet

WINDOWED = ("-screen-fullscreen", "0", "-screen-width", "1280", "-screen-height", "720")
SHOW_NOT_ACTIVE = 4  # the window opens without taking the keyboard from what is being read
WAIT_S = 8.0
HEARD = ("say", "line")

Entry = tuple[int, float, str, str]  # number, seconds, name, detail


def ask(kind: str, name: str, argument: str = "", wait_s: float = WAIT_S) -> channel.Answer:
    """Send one request and return the answer; TimeoutError when none came within wait_s seconds."""
    request_id = f"{time.time_ns()}-{os.getpid()}"
    channel.write_request(channel.FOLDER, request_id, kind, name, argument, time.time())
    deadline = time.time() + wait_s
    while time.time() < deadline:
        answer = channel.take_answer(channel.FOLDER, request_id)
        if answer is not None:
            if not answer["ok"]:
                raise RuntimeError(answer["error"])
            return answer
        time.sleep(0.02)
    raise TimeoutError(f"no answer to {name}: unknown")


def query(name: str, argument: str = "") -> Any:
    return ask(channel.QUERY, name, argument)["result"]


def do(name: str, argument: str = "") -> channel.Answer:
    """Carry out an action. `eval` and `record` are compiled here first."""
    if name in ("eval", "record"):
        if argument.startswith("@"):
            argument = Path(argument[1:]).read_text(encoding="utf-8")
        argument = snippet.compile_code(argument if name == "eval" else snippet.recorder(argument))
        name = "run"
    return ask(channel.ACTION, name, argument)


def cursor() -> int:
    return int(ask(channel.QUERY, "alive")["cursor"])


def events(since: int) -> list[Entry]:
    return [(entry[0], entry[1], entry[2], entry[3]) for entry in query("events", str(since))]


def wait_for(name: str, since: int, timeout_s: float = 30, detail: str = "") -> Entry | None:
    """The first log entry after `since` with that name and a detail that holds `detail`."""
    deadline = time.time() + timeout_s
    while time.time() < deadline:
        for entry in events(since):
            if entry[2] == name and detail in entry[3]:
                return entry
        time.sleep(0.1)
    return None


def play(key: str, quiet_s: float = 0.8) -> list[Entry]:
    """Press one key and return everything that followed."""
    since = cursor()
    do("press", key)
    return follow(since, quiet_s)


def follow(since: int, quiet_s: float = 0.8, timeout_s: float = 20) -> list[Entry]:
    """Everything the log gained after `since`, once it has been quiet for quiet_s seconds."""
    deadline, seen, changed = time.time() + timeout_s, since, time.time()
    while time.time() < deadline and time.time() - changed < quiet_s:
        time.sleep(0.05)
        now = cursor()
        if now != seen:
            seen, changed = now, time.time()
    return events(since)


def heard(entries: list[Entry]) -> list[str]:
    """What reached the ears and the fingers, and the game's own lines to lay beside it."""
    return [f"{name}: {detail}" for _, _, name, detail in entries if name in HEARD]


def launch(*words: str, timeout_s: float = 180) -> Any:
    """Start the game with the bridge and return its first `alive` answer. One game at a time."""
    if game.running():
        sys.exit("the game is already running: quit it first")
    # What a game that stopped has left. Not by the game itself: requests come in there already while it starts.
    shutil.rmtree(channel.FOLDER, ignore_errors=True)
    channel.FOLDER.mkdir(parents=True, exist_ok=True)
    show = subprocess.STARTUPINFO(dwFlags=subprocess.STARTF_USESHOWWINDOW, wShowWindow=SHOW_NOT_ACTIVE)
    # With its app id in the environment a Steam game takes this process as started by Steam,
    # instead of quitting and having Steam start it again as a process that is not ours.
    subprocess.Popen(
        [game.EXE, "-bridge", *WINDOWED, *words], cwd=game.FOLDER, startupinfo=show,
        env={**os.environ, "SteamAppId": game.APP_ID, "SteamGameId": game.APP_ID},
        creationflags=subprocess.CREATE_NEW_PROCESS_GROUP | subprocess.DETACHED_PROCESS,
    )  # fmt: skip
    deadline = time.time() + timeout_s
    while time.time() < deadline:
        try:
            return ask(channel.QUERY, "alive", wait_s=1)["result"]
        except TimeoutError:
            time.sleep(0.2)
    sys.exit(f"the game did not answer within {timeout_s} seconds; the loader writes to {game.LOADER_LOG}")


def quit_game(timeout_s: float = 60) -> str:
    """Ask the game to stop and wait until its process is gone."""
    do("quit")
    deadline = time.time() + timeout_s
    while time.time() < deadline:
        if not game.running():
            return "the game is gone"
        time.sleep(0.5)
    return "the game is still there"


def carry_out(words: list[str]) -> Any:
    command, rest = words[0], words[1:]
    if command == "launch":
        return launch(*rest)
    if command == "quit":
        return quit_game()
    if command == "do":
        return do(rest[0], rest[1] if len(rest) > 1 else "")
    if command == "play":
        return [{key: heard(play(key))} for key in rest[0].split(" ")]
    if command == "wait":
        found = wait_for(rest[0], int(rest[1]), float(rest[2]), rest[3] if len(rest) > 3 else "")
        return found or f"not seen: {rest[0]}"
    return query(command, rest[0] if rest else "")


def main(words: list[str]) -> int:
    if isinstance(sys.stdout, io.TextIOWrapper):  # pragma: no branch, a test may catch the output otherwise
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if not words:
        sys.exit(__doc__)
    try:
        result = carry_out(words)
    except TimeoutError as unknown:
        print(unknown)
        return 2
    except RuntimeError as refused:
        print(refused)
        return 1
    print(result if isinstance(result, str) else json.dumps(result, indent=1, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
