"""The inventory, against the game's own files: counts that were established in another way.

Thirty-eight things in the Throne Room were counted in the running game (22 December 2026), the timed
conversations by hasajaza, who made the first access mod for the game, and the windows by the game's own log.
"""

from collections.abc import Iterator

import pytest

import assets
import inventory


@pytest.fixture(scope="session")
def files() -> Iterator[assets.Files]:
    yield assets.Files()


def test_the_rooms_hold_what_the_running_game_shows(files: assets.Files) -> None:
    found = inventory.rooms(files)
    assert len(found) == 20
    assert len(found["ThroneRoom"]) == 38 + 2
    assert "Audry, person, use" in found["ThroneRoom"]
    assert "Crown, use" in found["ThroneRoom"]
    assert "walk: Trigger2D Left" in found["ThroneRoom"]


def test_the_windows_say_which_element_has_no_text(files: assets.Files) -> None:
    found = inventory.windows(files)
    assert len(found) == 36
    assert "MenuButton Gardens: NO TEXT" in found["Castle Map"]
    assert "MenuButton Continue: Save and Continue" in found["Weekly Income"]


def test_a_layout_keeps_what_belongs_to_a_control_under_it(files: assets.Files) -> None:
    weekly = inventory.layouts(files)["Weekly Income"]
    at = next(place for place, line in enumerate(weekly) if line.strip() == "PayToggle | TOGGLE")
    assert [line.strip() for line in weekly[at + 3 : at + 6]] == [
        "Label | text 'Pay'",
        "Cost | text '5'",
        "CostIcon | picture IconSmallSupplies",
    ]
    assert not any("Agents" in title for title in inventory.layouts(files))


def test_a_picture_that_is_put_there_while_playing_counts_too(files: assets.Files) -> None:
    found = inventory.pictures(files)
    assert found["MapIconBlue"] == ["Castle Map"]
    assert "Evidence Table" in found["LockedClue"]
    assert len(found) > 167  # the pictures that are drawn from the start


def test_every_conversation_with_a_time_limit_is_found(files: assets.Files) -> None:
    held = inventory.talks(files)
    timed = [lines for lines in held.values() if lines and lines[0].startswith("TIMED")]
    assert len(timed) == 23
    assert all(line.split()[1] in {"5", "8", "10"} for line, *_ in timed)


def test_a_script_is_told_in_the_order_the_game_carries_it_out(files: assets.Files) -> None:
    """The first message over the castle map, which the running game showed three frames after the map."""
    found = inventory.scripts(files)
    opening = next(lines for name, lines in found.items() if name.startswith("shared/CastleMapOpen "))
    assert opening[4].startswith("4 ActionVarCheck: resultActionTrue=2; skipActionTrue=6; ")
    assert opening[5].startswith("5 ActionRunActionList, then stops: ")
    assert "invActionList=CastleMapIntro" in opening[5]
    assert opening[6].startswith("6 ActionVarSet, then 5: ")
    assert any(
        "obToMove=Cedani; " in line and "teleporter=OffScreenLeft" in line for lines in found.values() for line in lines
    )


def test_the_command_line_counts_and_shows(
    files: assets.Files, monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str]
) -> None:
    monkeypatch.setattr(assets, "Files", lambda: files)
    inventory.main([])
    assert "room Dungeon: 5 to click, of which 1 people; 2 to walk into" in capsys.readouterr().out
    inventory.main(["windows", "Text Prompt"])
    assert capsys.readouterr().out.startswith("Text Prompt\n  Menu")
    inventory.main(["steps", "AdvisorTip"])
    assert "tipNumber=" in capsys.readouterr().out
