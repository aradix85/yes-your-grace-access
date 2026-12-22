"""The bridge's protocol on the session's side: a request is a file, the answer is a file with
the same id.

Pure: no game. The game's side is bridge\\Channel.cs, which explains the protocol.
"""

import json
import tempfile
from pathlib import Path
from typing import Any

WORK = Path(tempfile.gettempdir()) / "YesYourGraceBridge"
FOLDER = WORK / "bridge"
QUERY, ACTION = "query", "action"

Answer = dict[str, Any]


def write_request(folder: Path, request_id: str, kind: str, name: str, argument: str, now: float) -> None:
    part = folder / f"request-{request_id}.part"
    part.write_text("\n".join((request_id, kind, name, repr(now), argument)), encoding="utf-8", newline="\n")
    part.replace(part.with_suffix(".txt"))  # a reader never sees half a file


def take_answer(folder: Path, request_id: str) -> Answer | None:
    """The answer to that request, or None while there is none."""
    path = folder / f"answer-{request_id}.json"
    try:
        answer: Answer = json.loads(path.read_text(encoding="utf-8"))
        path.unlink()
    except (FileNotFoundError, PermissionError):  # not there yet, or Windows is still putting it in place
        return None
    return answer
