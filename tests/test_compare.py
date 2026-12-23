"""The comparison of a window with what the layer has for it, on faults planted on purpose."""

import time
from typing import Any

import pytest

import bridge
import compare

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


def test_a_tour_opens_and_closes_only_the_windows_asked_for(
    monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str]
) -> None:
    done: list[str] = []

    def do(name: str, code: str) -> dict[str, Any]:
        done.append(code)
        return {"result": ["Map", "Castle Map", "Letter"]}

    answers: dict[str, Any] = {
        "words": ["Continue"],
        "lists": [{"window": "Map", "title": "MAP", "items": ["x"]}],
        "drawn": [{"window": "Map", "parts": []}],
    }
    monkeypatch.setattr(bridge, "do", do)
    monkeypatch.setattr(bridge, "query", answers.__getitem__)
    monkeypatch.setattr(time, "sleep", lambda seconds: None)
    compare.main(["tour", "Map"])
    assert capsys.readouterr().out.startswith("Map: MAP, 1 items\n  only a name: x\n    x\nCastle Map: , 0 items")
    assert [code for code in done if "TurnOff" in code] == [
        'PlayerMenus.GetMenuWithName("Map").TurnOff();',
        'PlayerMenus.GetMenuWithName("Castle Map").TurnOff();',
    ]
    assert 'GetElementWithName("Resource Panel", "Map")' in done[1]
