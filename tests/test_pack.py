"""What a player downloads: the loader and all of the plugin, and nothing of the game or of the bridge;
and that Loadstone is told the same of it."""

import hashlib
import json
import re
import zipfile
from pathlib import Path

import pytest

import build
import game
import pack

OURS = "BepInEx/plugins/YesYourGraceAccess/YesYourGraceAccess.dll"


@pytest.fixture
def dist(tmp_path: Path) -> Path:
    plugin = tmp_path / "plugin"
    plugin.mkdir()
    (plugin / "YesYourGraceAccess.dll").write_bytes(b"ours")
    pack.pack(plugin, tmp_path / "dist")
    return tmp_path / "dist"


def test_it_holds_what_goes_into_the_folder_of_the_game_and_nothing_else(dist: Path) -> None:
    with zipfile.ZipFile(dist / "yes-your-grace-access.zip") as made:
        names = set(made.namelist())
        assert made.read(OURS) == b"ours"
    core = {f"BepInEx/core/{path.name}" for path in game.CORE.iterdir()}
    assert "BepInEx/core/BepInEx.Preloader.dll" in core
    assert names - core == {"winhttp.dll", "doorstop_config.ini", OURS}


def test_no_other_library_goes_along() -> None:
    nvda = build.BASE / "plugin" / "nvda"
    assert {path.name for path in nvda.iterdir()} == {"nvdaControllerClient.dll", "nvdaControllerClient-license.txt"}


def test_loadstone_gets_the_version_and_the_hash_and_all_the_mod_says_of_itself(dist: Path) -> None:
    release = json.loads((dist / "loadstone-release.json").read_text(encoding="utf-8"))
    says = json.loads(pack.MANIFEST.read_text(encoding="utf-8"))
    package = dist / release["artifacts"][0]["file"]
    assert release["artifacts"][0]["sha256"] == hashlib.sha256(package.read_bytes()).hexdigest()
    assert re.fullmatch(r"\d+\.\d+\.\d+", release["version"])
    assert release == release | {name: says[name] for name in says.keys() & release.keys()}
    assert says.keys() - release.keys() == {"name", "description", "authors", "license"}  # not said of a release


def test_what_loadstone_looks_for_is_there() -> None:
    says = json.loads(pack.MANIFEST.read_text(encoding="utf-8"))
    target = json.loads((pack.MANIFEST.parent / f"{says['game']}.json").read_text(encoding="utf-8"))
    assert says["install"][1]["checks"][0]["fileExists"] == "${gameDir}/" + OURS
    assert target["detect"]["steam"] == {"appId": int(game.APP_ID), "dirName": game.FOLDER.name}
    assert target["detect"]["markers"] == [game.EXE.name]
