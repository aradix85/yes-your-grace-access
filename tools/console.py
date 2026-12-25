"""The output of every tool: whatever the game has for text can be printed."""

import io
import sys


def speak_utf8() -> None:
    if isinstance(sys.stdout, io.TextIOWrapper):  # pragma: no branch, a test may catch the output otherwise
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
