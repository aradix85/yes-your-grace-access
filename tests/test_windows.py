"""The windows written out for the plugin's tests, against what was seen in the running game."""

from pathlib import Path
from xml.etree import ElementTree

import pytest

import assets
import rooms
import steps
import windows

ANSWER = 2  # the kind of text an answer is


@pytest.fixture(scope="module")
def found(files: assets.Files) -> dict[str, ElementTree.Element]:
    return {window.attrib["title"]: window for window in windows.windows(files).findall("window")}


def part(window: ElementTree.Element, name: str) -> ElementTree.Element:
    return next(part for part in window.iter("part") if part.attrib["name"] == name)


def pictures(window: ElementTree.Element) -> set[str]:
    return {picture.attrib["name"] for picture in window.findall("picture")}


def test_what_belongs_to_a_control_lies_under_it_in_the_order_of_the_game(
    found: dict[str, ElementTree.Element],
) -> None:
    pay = part(found["Weekly Income"], "PayToggle")
    assert pay.attrib == {"name": "PayToggle", "control": "Toggle", "on": "1", "grouped": "0"}
    assert [under.attrib.get("picture") for under in pay.iter("part")][-1] == "IconSmallSupplies"
    assert [under.attrib.get("text") for under in pay.iter("part")] == [None, None, None, "Pay", "5", None]
    assert part(found["Lord Panel"], "King Talys").attrib["grouped"] == "1"


def test_the_engine_writes_over_what_the_makers_left(found: dict[str, ElementTree.Element]) -> None:
    assert part(found["Preferences"], "Resume")[0].attrib["text"] == "RESUME"  # in the file BUTTON
    assert part(found["Castle Map"], "Gardens")[0].attrib["text"] == ""  # in the file Gardens
    assert part(found["Castle Map"], "BedChamber").attrib["text"] == "Bed Chamber"  # under the pointer
    assert part(found["Load"], "Load0")[0].attrib["text"] == ""  # in the file Button
    assert part(found["Castle Map"], "DungeonIcon").attrib["picture"] == "MapIconBlue_0"  # AC.CursorIconBase names it
    assert {"MapIconGreen"} == {name for name in pictures(found["Lord Panel"]) if name.startswith("MapIcon")}
    assert part(found["Quest Log"], "PanelTitle").attrib["text"] == "ARCHIVES"


def test_what_nobody_can_see_is_none(found: dict[str, ElementTree.Element]) -> None:
    assert "text" not in part(found["Map"], "FakeTextForAC").attrib
    assert "picture" not in part(found["Text Prompt"], "PromptButton").attrib


def test_a_window_tells_every_picture_it_can_show_and_how_full_a_bar_is(found: dict[str, ElementTree.Element]) -> None:
    assert {"LockedClue", "UnlockedClue"} <= pictures(found["Evidence Table"])  # the second one a script puts there
    assert part(found["Weekly Income"], "ArmyCurrent").attrib["share"] == "1.0"


def test_which_windows_never_take_a_click_and_which_do_during_a_scene(found: dict[str, ElementTree.Element]) -> None:
    assert {title for title, window in found.items() if "never" in window.attrib} == {"Subtitles", "Hotspot"}
    assert {title for title, window in found.items() if "in_scene" in window.attrib} == {"Text Prompt"}


def test_the_rows_the_game_copies_are_there(found: dict[str, ElementTree.Element]) -> None:
    transfer = part(found["Weekly Income"], "Transfer(Clone)")
    assert [under.attrib["name"] for under in transfer] == [
        "Title",
        "GoldValue",
        "SuppliesValue",
        "ArmyValue",
        "ContentValue",
    ]
    assert part(found["Tasks Panel"], "InputField").attrib["control"] == "InputField"


def test_a_room_holds_its_people_with_what_hangs_under_them_its_things_and_its_ways_out(files: assets.Files) -> None:
    throne_room = next(room for room in rooms.rooms(files) if room.attrib["title"] == "ThroneRoom")
    assert len(throne_room[0]) == 38 + 2 + 1  # and the king; the 38 were counted in the running game
    assert part(throne_room, "Audry").attrib == {"name": "Audry", "control": "Person", "text": "Audry"}
    assert "AdvisorTip" in {under.attrib["name"] for under in part(throne_room, "Audry")}
    assert part(throne_room, "ThroneHotspot").attrib["control"] == "Thing"
    assert part(throne_room, "Trigger2D Left").attrib["text"] == ""
    assert throne_room[0][-1].attrib == {"name": "King Eryk"}
    assert {"ErykIdle", "ErykIdleNoCrown", "ThroneIdle", "ThroneIdleNoCrown", "WomanTorchIdle"} <= pictures(throne_room)
    assert "AureleaPregnantIdle" in pictures(throne_room)  # a script does that which any room can run


def test_nearly_everybody_who_speaks_has_a_name_under_the_mouse(files: assets.Files) -> None:
    called = dict(rooms.people(files))
    assert called["Cook"] == "Cook"
    assert {name for name, shown in called.items() if not shown} == {"King Eryk", "SoldierLeft", "SoldierRight"}


def test_a_step_that_shows_something_goes_by_the_name_of_what_it_shows(files: assets.Files) -> None:
    shown = dict(steps.shown(files))
    assert shown["CastleWallSiege", "GateRammed"]  # an animation
    assert shown["Mountains", "BattleSnowedIn"]  # an object that comes; one that goes is left out
    assert ("CastleWallSiege", "ReinforcedGateNight") in shown
    assert ("TheRitual", "AureleaRitualIdle") not in shown  # how she lies from then on
    assert shown["BedChamber", "ZoomLeft"]
    assert not shown["BedChamber", "ZoomRight"]  # the picture is there at once
    assert not shown["Room", "Flashback_Begin"]  # a sound, in a script that any scene can run


def test_the_colours_that_mean_something_are_those_the_scripts_hold(files: assets.Files) -> None:
    held = {
        ("QuestLogManager", "newQuestColor"),
        ("LordButtonIcons", "alliedColour"),
        ("LordButtonIcons", "notAvailableColour"),
    }
    there = {windows.hexadecimal(fields[field]) for script, field in held for _, fields in files.of_class(None, script)}
    lines = (Path(__file__).parents[1] / "plugin" / "meanings.txt").read_text(encoding="utf-8").splitlines()
    assert {line.split()[1] for line in lines if line.startswith("colour ")} == there


def test_an_answer_that_is_only_dots_has_a_word_in_every_language(files: assets.Files) -> None:
    _, speech = next(files.of_class(None, "AC.SpeechManager"))
    answers = {text for line in speech["lines"] if line["textType"] == ANSWER for text in _in_all_languages(line)}
    lines = (Path(__file__).parents[1] / "plugin" / "meanings.txt").read_text(encoding="utf-8").splitlines()
    said = {line.split()[1] for line in lines if line.startswith("text ")}
    dots = {text for text in answers if not any(map(str.isalnum, text))}
    assert "..." in dots
    assert dots <= said


def _in_all_languages(line: assets.Fields) -> list[str]:
    return [line["text"], *line["translationText"]]


def test_the_buttons_that_do_nothing_are_those_a_click_did_nothing_on(found: dict[str, ElementTree.Element]) -> None:
    idle = {part.attrib["name"] for window in found.values() for part in window[0].iter() if "idle" in part.attrib}
    assert idle == {
        "ButtonContainer",
        "NextTurnButtonInactive",
        "WitchImage",
        "HunterImage",
        "ResourceCover",
        "InviteConfirmPanel",
        "ExplorePanel",
        "ExploreConfirmPanel",
    }
