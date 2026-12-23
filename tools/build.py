r"""Compile the plugin and the bridge and put them in the game: python tools\build.py

The loader, BepInEx 5 for 32 bits, has to be there already.
To undo: delete YesYourGraceAccess.dll and YesYourGraceBridge.dll from BepInEx\plugins.
"""

import shutil
import subprocess
import sys
from pathlib import Path

import game

BASE = Path(__file__).parents[1]
LIBRARIES = {"plugin": "YesYourGraceAccess.dll", "bridge": "YesYourGraceBridge.dll"}  # per project what it makes


def main() -> None:
    if game.running():
        sys.exit("the game is running and holds the plugins: quit it first")
    for project, library in LIBRARIES.items():
        subprocess.run(
            ["dotnet", "build", BASE / project, "-c", "Release", "-nologo", "-v", "quiet", game.BUILD_PROPERTY],
            check=True,
        )
        shutil.copy(BASE / project / "bin" / "Release" / library, game.PLUGINS)
    print(f"built into {game.PLUGINS}")


if __name__ == "__main__":
    main()
