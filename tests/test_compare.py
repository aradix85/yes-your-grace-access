"""The comparison of a window with what the mod says of it, on faults planted on purpose."""

import time
from typing import Any

import pytest

import bridge
import compare


def part(text: str | None = None, picture: str | None = None, control: str | None = None) -> compare.Part:
    return {"text": text, "picture": picture, "control": control}


def test_a_window_that_is_said_whole_gives_nothing() -> None:
    parts = [part("ALLIES"), part("Etton", control="Toggle Etton"), part("  ")]
    assert compare.differences(parts, ["> ALLIES", "Etton, not met yet, checked, check box"]) == []


def test_each_planted_fault_is_found_once() -> None:
    parts = [
        part("<Sobbing>"),
        part("Army"),
        part("1500"),
        part("INVITE"),
        part(picture="AtanaSymbol"),
        part(picture="Frame", control="Button x"),
    ]
    found = compare.differences(parts, ["Army", "INVITE, button", "INVITE, button", "Music Slider, 100%, slider"])
    assert found == [
        "not said: <sobbing>",
        "not said: 1500",
        "only a name: music slider, 100%",
        "twice: invite",
        "picture: AtanaSymbol, 1",
    ]


def test_the_open_windows_are_laid_beside_the_areas(
    monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str]
) -> None:
    answers: dict[str, Any] = {
        "areas": [{"area": "Text Prompt", "items": ["Continue, button"]}, {"area": "Room", "items": []}],
        "drawn": [{"window": "Text Prompt", "parts": [part("Welcome")]}, {"window": "Loose", "parts": []}],
    }
    monkeypatch.setattr(bridge, "query", answers.__getitem__)
    compare.main([])
    assert capsys.readouterr().out == (
        "Text Prompt: 1 items\n  not said: welcome\n  only a name: continue\n    Continue, button\n"
    )


def test_a_tour_opens_and_closes_only_the_windows_asked_for(
    monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str]
) -> None:
    done: list[str] = []

    def do(name: str, code: str) -> dict[str, Any]:
        done.append(code)
        return {"result": ["Map", "Castle Map", "Letter"]}

    monkeypatch.setattr(bridge, "do", do)
    monkeypatch.setattr(bridge, "query", lambda name: [{"window": "Map", "area": "MAP", "parts": [], "items": ["x"]}])
    monkeypatch.setattr(time, "sleep", lambda seconds: None)
    compare.main(["tour", "Map"])
    assert capsys.readouterr().out.startswith("Map: 1 items\n  only a name: x\n    x\nCastle Map: 0 items")
    assert [code for code in done if "TurnOff" in code] == [
        'PlayerMenus.GetMenuWithName("Map").TurnOff();',
        'PlayerMenus.GetMenuWithName("Castle Map").TurnOff();',
    ]
    assert 'GetElementWithName("Resource Panel", "Map")' in done[1]
