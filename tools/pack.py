r"""Make what goes with a release on GitHub, in dist: python tools\pack.py

    yes-your-grace-access.zip    what a player downloads, lying as it has to lie in the folder of the game: the
                                 loader, taken from the game here, where the mod was tried with it, and the plugin,
                                 compiled anew
    loadstone-release.json       the same for Loadstone, the accessible mod manager that installs it for the player:
                                 what loadstone-packages says of the mod, with its version and the download's hash

The bridge is in neither: that is for who builds. How Loadstone reads these is told in the SPEC.md of
github.com/bradjrenshaw/loadstone, in its chapters 9 and 13.
"""

import hashlib
import json
import zipfile
from pathlib import Path
from typing import Any

import build
import game

DIST = build.BASE / "dist"
PLUGIN = build.PROJECTS["plugin"]
MANIFEST = build.BASE / "loadstone-packages" / "yes-your-grace-access.json"
STARTS_LOADER = ("winhttp.dll", "doorstop_config.ini")
FROZEN = ("manifestVersion", "id", "game", "distributions", "install", "userData", "launch")


def contents(plugin: Path) -> dict[str, Path]:
    """Per place in the folder of the game the file that goes there."""
    loader = [game.FOLDER / name for name in STARTS_LOADER] + sorted(game.CORE.iterdir())
    return {
        **{path.relative_to(game.FOLDER).as_posix(): path for path in loader},
        **{f"BepInEx/plugins/{PLUGIN}/{path.name}": path for path in sorted(plugin.iterdir())},
    }


def version() -> str:
    """The one the loader reads, which the changelog begins with: a test of the plugin holds them together."""
    changelog = (build.BASE / "CHANGELOG.md").read_text(encoding="utf-8")
    return changelog.partition("\n## ")[2].partition("\n")[0]


def pack(plugin: Path, dist: Path) -> None:
    dist.mkdir(exist_ok=True)
    package = dist / f"{MANIFEST.stem}.zip"
    with zipfile.ZipFile(package, "w", zipfile.ZIP_DEFLATED) as made:
        for place, path in contents(plugin).items():
            made.write(path, place)
    says: dict[str, Any] = json.loads(MANIFEST.read_text(encoding="utf-8"))
    release = {name: says[name] for name in FROZEN} | {
        "version": version(),
        "artifacts": [{"file": package.name, "sha256": hashlib.sha256(package.read_bytes()).hexdigest()}],
    }
    (dist / "loadstone-release.json").write_text(json.dumps(release, indent=2), encoding="utf-8")


if __name__ == "__main__":
    pack(build.compiled("plugin"), DIST)
    print(f"packed version {version()} into {DIST}")
