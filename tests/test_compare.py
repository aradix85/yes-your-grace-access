"""The comparison of a window with what the layer has for it, on faults planted on purpose."""

from typing import Any

import pytest

import bridge
import compare
import snippet

OURS = compare.own(["close", "{0} gold", "{0} of {1}", "Castle map", ""])


def part(text: str | None = None, picture: str | None = None, control: str | None = None) -> compare.Part:
    return {"text": text, "picture": picture, "control": control}


def test_a_window_that_is_said_whole_gives_nothing() -> None:
    parts = [
        part("ALLIES"),
        part("Etton", control="Toggle Etton"),
        part("  "),
        part("It is cold.\nHe waits."),
        part("Pay:"),
    ]
    items = ["> Etton, not met yet", "It is cold.", "He waits.", "Pay, on", "close", "close 2", "-7 gold, 1.3 of 10"]
    assert compare.differences(parts, "ALLIES", items, OURS) == []


def test_each_planted_fault_is_found_once() -> None:
    parts = [
        part("<Sobbing>"),
        part("Army"),
        part("5"),
        part("INVITE"),
        part("Pay the army"),
        part(picture="AtanaSymbol"),
        part(picture="Frame", control="Button x"),
    ]
    found = compare.differences(
        parts, "", ["Army, 15 gold", "INVITE", "INVITE", "Music Slider, close", "a", "", "> "], OURS
    )
    assert found == [
        "not said: <sobbing>",
        "not said: 5",
        "not said: pay the army",
        "only a name: music slider, close",
        "only a name: a",
        "no name: 2",
        "twice: invite",
        "picture: AtanaSymbol, 1",
    ]


def test_the_open_windows_are_laid_beside_the_lists(
    monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str]
) -> None:
    answers: dict[str, Any] = {
        "words": ["Continue"],
        "lists": [{"window": "Text Prompt", "title": "", "items": ["Continue"]}],
        "drawn": [{"window": "Text Prompt", "parts": [part("Welcome")]}, {"window": "Loose", "parts": []}],
    }
    monkeypatch.setattr(bridge, "query", answers.__getitem__)
    compare.main([])
    assert capsys.readouterr().out == "Text Prompt: , 1 items\n  not said: welcome\n    Continue\n"


def test_a_tour_opens_only_the_windows_asked_for(
    monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str]
) -> None:
    done: list[str] = []

    def do(name: str, code: str) -> dict[str, Any]:
        done.append(code)
        return {"cursor": len(done), "result": ["Map", "Castle Map", "Letter"]}

    def follow(since: int) -> list[bridge.Entry]:
        return [(9, 0.0, "open", "Map"), (10, 0.0, "say", "MAP. x")] if since == 2 else []

    answers: dict[str, Any] = {
        "words": ["Continue"],
        "lists": [{"window": "Map", "title": "MAP", "items": ["> x"], "speaks": True, "opening": 1}],
        "drawn": [{"window": "Map", "parts": []}],
    }
    monkeypatch.setattr(bridge, "do", do)
    monkeypatch.setattr(bridge, "query", answers.__getitem__)
    monkeypatch.setattr(bridge, "follow", follow)
    monkeypatch.setattr(snippet, "compile_code", lambda code: "turn.dll")
    compare.main(["tour", "Map"])
    assert capsys.readouterr().out == (
        "Map: MAP, 1 items\n  only a name: x\n    > x\n    said: MAP. x\nCastle Map: closed itself again\n"
    )
    assert done[1:] == ["turn.dll|Map|Map", "turn.dll|Castle Map|"]


def test_a_window_is_said_once_as_it_opens_and_nothing_is_cut_off() -> None:
    def log(*said: str) -> list[bridge.Entry]:
        return [(1, 0.0, "open", "Map"), *((2, 0.0, "say", text) for text in said)]

    window = {"title": "MAP", "items": ["> Grevno, castle", "Sevno"], "speaks": True, "opening": 1}
    assert compare.told(window, log("MAP. Grevno, castle", "Another. MAP. Grevno, castle")) == []
    assert compare.told(window, log()) == ["told: 0"]
    assert compare.told(window, log("MAP. Grevno, castle. Sevno")) == ["told: 0"]
    assert compare.told(window, log("MAP. Grevno, castle", "MAP. Grevno, castle")) == ["told: 2"]
    message = {**window, "title": "", "items": ["Dear king,", "Help!", "Continue"], "opening": 3}
    assert compare.told(message, log("Dear king, Help! Continue")) == []
    assert compare.told(message, log("Dear king, New Text. Continue")) == ["told: 0"]
    empty = {**window, "title": "", "items": []}
    assert compare.told(empty, log()) == []
    beside = {**window, "speaks": False}
    assert compare.told(beside, log()) == []
    assert compare.told(beside, [(1, 0.0, "cancel", ""), *log("MAP. Grevno, castle")]) == ["told: 1", "cut off: 1"]
