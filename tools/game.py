"""Where the game is and which build it is: asked of Steam, never written down."""

import re
import subprocess
import winreg
from pathlib import Path

APP_ID = "1115690"


def _steam() -> Path:
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Valve\Steam") as key:
        return Path(winreg.QueryValueEx(key, "SteamPath")[0])


def _manifest() -> Path:
    """The game's manifest in the Steam library that holds the game."""
    listed = (_steam() / "steamapps" / "libraryfolders.vdf").read_text(encoding="utf-8")
    for library in re.findall(r'"path"\s+"([^"]+)"', listed):
        path = Path(library.replace("\\\\", "\\")) / "steamapps" / f"appmanifest_{APP_ID}.acf"
        if path.is_file():
            return path
    raise FileNotFoundError(f"Steam has no library with app {APP_ID} installed")


def _value(key: str) -> str:
    found = re.search(rf'"{key}"\s+"([^"]*)"', MANIFEST.read_text(encoding="utf-8"))
    if found is None:
        raise ValueError(f"the game's Steam manifest has no {key}")
    return found.group(1)


MANIFEST = _manifest()
FOLDER = MANIFEST.parent / "common" / _value("installdir")
BUILD = _value("buildid")
EXE = FOLDER / "Yes, Your Grace.exe"
DATA = FOLDER / "Yes, Your Grace_Data"
MANAGED = DATA / "Managed"
LOADER = FOLDER / "BepInEx"
CORE = LOADER / "core"
PLUGINS = LOADER / "plugins"
LOADER_LOG = LOADER / "LogOutput.log"
BUILD_PROPERTY = "-p:GameFolder=" + str(FOLDER).replace(",", "%2C")  # a bare comma ends a property


def running() -> bool:
    """Whether the game runs, whoever started it."""
    listed = subprocess.run(
        ["tasklist", "/FI", f"IMAGENAME eq {EXE.name}", "/NH", "/FO", "CSV"], capture_output=True, text=True, check=True
    )
    return EXE.name in listed.stdout
