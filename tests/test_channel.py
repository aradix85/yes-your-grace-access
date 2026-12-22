"""The bridge's protocol, without a game: what a session writes, the game's side reads, and back.

The game's side is C#, so the test builds a small host around the bridge's own Channel.cs and lets
it answer what tools\\channel.py wrote. Both ends are the real ones.
"""

import os
import subprocess
from pathlib import Path
from typing import Any

import pytest

import channel

HOST = Path(__file__).parent / "channel_host"


@pytest.fixture(scope="session")
def host() -> str:
    subprocess.run(
        ["dotnet", "build", HOST, "-c", "Release", "-nologo", "-v", "quiet", "--disable-build-servers"], check=True
    )
    return str(HOST / "bin" / "Release" / "ChannelHost.exe")


def answered(host: str, folder: Path, request_id: str, now: float = 100.5) -> Any:
    """Both sides look again and again, as they do in the game: Windows may hold a new file for a moment."""
    for _ in range(50):
        subprocess.run([host, str(folder), str(now)], check=True)
        answer = channel.take_answer(folder, request_id)
        if answer is not None:
            return answer
    raise AssertionError(f"no answer to {request_id}")


def ask(host: str, folder: Path, kind: str, name: str, argument: str = "", age: float = 0.5) -> Any:
    channel.write_request(folder, "id-7", kind, name, argument, 100.0)
    return answered(host, folder, "id-7", 100 + age)


def test_the_id_and_every_kind_of_value_come_back_unchanged(host: str, tmp_path: Path) -> None:
    result: dict[str, Any] = {
        "asked": "5", "nothing": None, "yes": True, "number": -1.5,
        "list": [1, "two", [], None], "other": "Monday",
    }  # fmt: skip
    assert ask(host, tmp_path, channel.QUERY, "state", "5") == {"id": "id-7", "ok": True, "result": result}


def test_text_outside_ascii_and_over_lines_survives_both_ways(host: str, tmp_path: Path) -> None:
    said = 'Eryk — „ë“ "quoted" back\\slash\nsecond line\ttab'
    assert ask(host, tmp_path, channel.QUERY, "state", said)["result"]["asked"] == said


def test_a_request_and_its_answer_are_each_read_once(host: str, tmp_path: Path) -> None:
    ask(host, tmp_path, channel.QUERY, "state")
    assert channel.take_answer(tmp_path, "id-7") is None
    assert os.listdir(tmp_path) == []


def test_a_request_that_windows_still_holds_waits_and_takes_no_other_with_it(host: str, tmp_path: Path) -> None:
    channel.write_request(tmp_path, "id-1", channel.QUERY, "state", "free", 100.0)
    channel.write_request(tmp_path, "id-2", channel.QUERY, "state", "held", 100.0)
    with (tmp_path / "request-id-2.txt").open():
        assert answered(host, tmp_path, "id-1")["result"]["asked"] == "free"
        assert channel.take_answer(tmp_path, "id-2") is None
    assert answered(host, tmp_path, "id-2")["result"]["asked"] == "held"


def test_an_action_is_not_a_query_and_is_refused_by_name(host: str, tmp_path: Path) -> None:
    answer = ask(host, tmp_path, channel.QUERY, "quit")
    assert not answer["ok"]
    assert "quit" in answer["error"]


def test_a_stale_action_is_refused_and_a_fresh_one_runs(host: str, tmp_path: Path) -> None:
    late = ask(host, tmp_path, channel.ACTION, "quit", age=60)
    assert not late["ok"]
    assert "refused" in late["error"]
    assert ask(host, tmp_path, channel.ACTION, "quit")["result"] == "quit asked"


def test_a_query_is_never_stale(host: str, tmp_path: Path) -> None:
    assert ask(host, tmp_path, channel.QUERY, "state", age=9999)["ok"]


def test_a_handler_that_breaks_becomes_an_answer(host: str, tmp_path: Path) -> None:
    answer = ask(host, tmp_path, channel.ACTION, "break")
    assert not answer["ok"]
    assert "InvalidOperationException" in answer["error"]
