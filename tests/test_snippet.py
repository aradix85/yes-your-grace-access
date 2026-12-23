"""C# for the running game: what is wrapped around it, and that a mistake is told before the game sees it."""

from pathlib import Path

import pytest

import compare
import snippet


def test_an_expression_is_returned_and_statements_return_themselves() -> None:
    assert "return Time.frameCount;" in snippet.source("Time.frameCount")
    assert "return Time.frameCount;;" not in snippet.source("return Time.frameCount;")


def test_a_measuring_point_shows_the_arguments_unless_told_otherwise() -> None:
    assert 'typeof(AC.Menu), "TurnOn", (self, a) => self' in snippet.recorder("AC.Menu.TurnOn|self")
    assert "a.Select" in snippet.recorder("AC.Menu.TurnOn")


def test_it_compiles_against_the_game_and_reports_a_mistake() -> None:
    assert Path(snippet.compile_code("KickStarter.player.name + argument")).is_file()
    assert Path(snippet.compile_code(compare.TURN)).is_file()
    with pytest.raises(RuntimeError, match="CS0103"):
        snippet.compile_code("NoSuchThing")
