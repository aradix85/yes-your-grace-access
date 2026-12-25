"""What the bridge's Python side does with the answers of the game, without a game."""

import json
import re
from pathlib import Path

import pytest

import bridge
import build
import channel
import snippet
from fake_game import FakeGame


def test_play_returns_all_that_followed_the_key_and_nothing_from_before(monkeypatch: pytest.MonkeyPatch) -> None:
    fake = FakeGame([("cancel", ""), ("say", "Continue, button"), ("mode", "Normal"), ("line", "King: Yes?")])
    monkeypatch.setattr(bridge, "ask", fake.ask)
    entries = bridge.play("DownArrow", quiet_s=0.2)
    assert fake.pressed == ["DownArrow"]
    assert [entry[2] for entry in entries] == ["cancel", "say", "mode", "line"]
    assert bridge.heard(entries) == ["say: Continue, button", "line: King: Yes?"]


def test_wait_for_finds_the_name_and_the_detail(monkeypatch: pytest.MonkeyPatch) -> None:
    fake = FakeGame([("mode", "Cutscene"), ("line", "Normal"), ("mode", "Normal")])
    monkeypatch.setattr(bridge, "ask", fake.ask)
    bridge.do("press", "Return")
    found = bridge.wait_for("mode", 1, 5, "Normal")
    assert found is not None
    assert found[2:] == ("mode", "Normal")
    assert bridge.wait_for("mode", found[0], 0.2) is None


def test_the_command_line_plays_keys_and_waits(
    monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str]
) -> None:
    fake = FakeGame([("say", "Top")])
    monkeypatch.setattr(bridge, "ask", fake.ask)
    assert bridge.main(["play", "Home End"]) == 0
    assert json.loads(capsys.readouterr().out) == [{"Home": ["say: Top"]}, {"End": []}]
    assert bridge.main(["wait", "say", "0", "1"]) == 0
    assert bridge.main(["wait", "say", "9", "0.1", "x"]) == 0
    assert "not seen: say" in capsys.readouterr().out
    assert bridge.main(["do", "press", "R"]) == 0
    assert bridge.main(["do", "quit"]) == 0
    assert bridge.main(["alive"]) == 0
    assert fake.pressed == ["Home", "End", "R"]


def test_code_is_compiled_here_and_only_its_library_goes_to_the_game(
    monkeypatch: pytest.MonkeyPatch, tmp_path: Path
) -> None:
    sent: list[tuple[str, ...]] = []

    def ask(*request: str) -> channel.Answer:
        sent.append(request)
        return {}

    monkeypatch.setattr(bridge, "ask", ask)
    monkeypatch.setattr(snippet, "compile_code", lambda code: f"library of {code}")
    (tmp_path / "code.cs").write_text("Time.frameCount", encoding="utf-8")
    bridge.do("eval", f"@{tmp_path / 'code.cs'}")
    bridge.do("record", "AC.Menu.TurnOn|self")
    assert sent[0] == (channel.ACTION, "run", "library of Time.frameCount")
    assert "Record.Start(typeof(AC.Menu)" in sent[1][2]


def test_starting_and_stopping_are_commands_of_their_own(monkeypatch: pytest.MonkeyPatch) -> None:
    monkeypatch.setattr(bridge, "launch", lambda *words: list(words))
    monkeypatch.setattr(bridge, "quit_game", lambda: "gone")
    assert bridge.carry_out(["launch", "-silent"]) == ["-silent"]
    assert bridge.carry_out(["quit"]) == "gone"


def test_no_answer_is_unknown_and_a_refusal_is_no(
    monkeypatch: pytest.MonkeyPatch, tmp_path: Path, capsys: pytest.CaptureFixture[str]
) -> None:
    monkeypatch.setattr(channel, "FOLDER", tmp_path)
    monkeypatch.setattr(bridge, "WAIT_S", 0.1)
    with pytest.raises(TimeoutError, match="unknown"):
        bridge.ask(channel.QUERY, "alive", wait_s=0.1)

    answers = [None, {"ok": False, "error": "no query is called x"}]
    monkeypatch.setattr(channel, "take_answer", lambda folder, request_id: answers.pop(0))
    assert bridge.main(["x"]) == 1
    assert "no query is called x" in capsys.readouterr().out

    monkeypatch.setattr(channel, "take_answer", lambda folder, request_id: {"ok": True, "result": 7})
    assert bridge.query("alive") == 7

    monkeypatch.setattr(bridge, "ask", lambda *request: (_ for _ in ()).throw(TimeoutError("unknown")))
    assert bridge.main(["alive"]) == 2


def test_without_a_command_the_explanation_is_given() -> None:
    with pytest.raises(SystemExit, match="Start the game with the bridge"):
        bridge.main([])


def test_what_the_bridge_asks_of_the_plugin_by_name_is_there() -> None:
    asks = (build.BASE / "bridge" / "Layer.cs").read_text(encoding="utf-8")
    plugin = "\n".join(path.read_text(encoding="utf-8") for path in (build.BASE / "plugin").glob("*.cs"))
    names = set(re.findall(r'(?:Field|Property|Method)\((?:\w+, )?"(\w+)"', asks))
    assert {"windows", "isSpeaking", "Queue", "Front"} <= names
    assert not [
        name for name in names if not re.search(rf"^ {{8}}(?:private|public) .*\b{name}\b", plugin, re.MULTILINE)
    ]
