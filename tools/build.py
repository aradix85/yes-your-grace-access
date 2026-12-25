r"""Compile the plugin and the bridge and put them in the game: python tools\build.py

The loader, BepInEx 5 for 32 bits, has to be there already.
Each gets a folder of its own there; to undo, delete YesYourGraceAccess and YesYourGraceBridge from
BepInEx\plugins.
"""

import shutil
import subprocess
import sys
from pathlib import Path

import game

BASE = Path(__file__).parents[1]
PROJECTS = {"plugin": "YesYourGraceAccess", "bridge": "YesYourGraceBridge"}  # and the name of its folder in the game


def compiled(project: str) -> Path:
    """Where the plugin or the bridge lies, compiled anew, without what an earlier one left there."""
    made = BASE / project / "bin" / "Release"
    shutil.rmtree(made, ignore_errors=True)
    subprocess.run(
        ["dotnet", "build", BASE / project, "-c", "Release", "-nologo", "-v", "quiet", game.BUILD_PROPERTY], check=True
    )
    return made


def main() -> None:
    if game.running():
        sys.exit("the game is running and holds the plugins: quit it first")
    for project, name in PROJECTS.items():
        made = compiled(project)
        shutil.rmtree(game.PLUGINS / name, ignore_errors=True)
        shutil.copytree(made, game.PLUGINS / name)
    print(f"built into {game.PLUGINS}")


if __name__ == "__main__":
    main()
