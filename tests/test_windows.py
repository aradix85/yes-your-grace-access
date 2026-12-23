"""The windows written out for the plugin's tests, against what was seen in the running game."""

from xml.etree import ElementTree

import pytest

import assets
import windows


@pytest.fixture(scope="module")
def found(files: assets.Files) -> dict[str, ElementTree.Element]:
    return {window.attrib["title"]: window for window in windows.windows(files)}


def part(window: ElementTree.Element, name: str) -> ElementTree.Element:
    return next(part for part in window.iter("part") if part.attrib["name"] == name)


def test_what_belongs_to_a_control_lies_under_it_in_the_order_of_the_game(
    found: dict[str, ElementTree.Element],
) -> None:
    pay = part(found["Weekly Income"], "PayToggle")
    assert pay.attrib == {"name": "PayToggle", "control": "Toggle", "on": "1", "grouped": "0"}
    assert [under.attrib.get("text") for under in pay.iter("part")] == [None, None, None, "Pay", "5", None]
    assert part(found["Lord Panel"], "King Talys").attrib["grouped"] == "1"


def test_the_engine_writes_over_what_the_makers_left(found: dict[str, ElementTree.Element]) -> None:
    assert part(found["Preferences"], "Resume")[0].attrib["text"] == "RESUME"  # in the file BUTTON
    assert part(found["Castle Map"], "Gardens")[0].attrib["text"] == ""  # in the file Gardens
    assert part(found["Load"], "Load0")[0].attrib["text"] == ""  # in the file Button
    assert part(found["Quest Log"], "PanelTitle").attrib["text"] == "ARCHIVES"


def test_a_text_nobody_can_see_is_none(found: dict[str, ElementTree.Element]) -> None:
    assert "text" not in part(found["Map"], "FakeTextForAC").attrib


def test_the_buttons_that_do_nothing_are_those_a_click_did_nothing_on(found: dict[str, ElementTree.Element]) -> None:
    idle = {part.attrib["name"] for window in found.values() for part in window.iter("part") if "idle" in part.attrib}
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
