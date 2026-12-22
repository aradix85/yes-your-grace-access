"""A game that is not there: answers what the bridge's Python side asks, from a script of the test."""

from typing import Any

import bridge


class FakeGame:
    """Its log grows by `after_key` when a key is pressed, one entry at each look."""

    def __init__(self, after_key: list[tuple[str, str]]) -> None:
        self.waiting = after_key
        self.log: list[bridge.Entry] = [(1, 0.0, "scene", "ThroneRoom")]
        self.pressed: list[str] = []

    def ask(self, kind: str, name: str, argument: str = "", wait_s: float = 0) -> dict[str, Any]:
        result: Any = None
        if name == "press":
            self.pressed.append(argument)
        elif self.pressed and self.waiting:
            self.log.append((len(self.log) + 1, 1.0, *self.waiting.pop(0)))
        if name == "events":
            result = [list(entry) for entry in self.log if entry[0] > int(argument)]
        return {"ok": True, "cursor": len(self.log), "result": result}
