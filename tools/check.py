r"""Every check of this project, in one command: python tools\check.py

It checks the folder it lies in and changes nothing, in the game neither. All checks run, also after
one that fails; of a failed one the output is shown. .githooks\pre-commit runs this at every commit;
a new clone switches that on with: git config core.hooksPath .githooks
"""

import io
import subprocess
import sys
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import game

BASE = Path(__file__).parents[1]
PYTHON = [sys.executable, "-m"]
TESTS = BASE / "tests" / "plugin" / "bin" / "Release"
# A build server would go on holding files of this folder after the check.
BUILD = ["-c", "Release", "-nologo", "-v", "quiet", "--disable-build-servers", game.BUILD_PROPERTY]

# Side by side; of one check the commands follow each other.
CHECKS = {
    "layout of the Python": [[*PYTHON, "ruff", "format", "--check", "tools", "tests"]],
    "rules of the Python": [[*PYTHON, "ruff", "check", "tools", "tests"]],
    "types of the Python": [[*PYTHON, "mypy"]],
    "the bridge builds without a remark": [["dotnet", "build", "bridge", *BUILD]],
    "the plugin builds without a remark and passes its tests": [
        ["dotnet", "build", "tests/plugin", *BUILD],
        [sys.executable, "tools/windows.py", str(TESTS / "windows.xml")],
        [str(TESTS / "YesYourGraceAccess.Tests.exe")],
    ],
    **{
        f"{tests.stem} passes": [
            [*PYTHON, "coverage", "run", "-m", "pytest", "-q", "--tb=short", "-p", "no:cacheprovider", str(tests)]
        ]
        for tests in sorted((BASE / "tests").glob("test_*.py"))
    },
}
# After those: what the tests reached together.
REACHED = [[*PYTHON, "coverage", "combine", "-q"], [*PYTHON, "coverage", "report"]]


def passes(check: tuple[str, list[list[str]]]) -> bool:
    name, commands = check
    started = time.time()
    for command in commands:
        done = subprocess.run(
            command, cwd=BASE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, encoding="utf-8", errors="replace"
        )
        if done.returncode:
            print(f"FAILED {name}\n{done.stdout}", flush=True)
            return False
    print(f"ok     {name}, {time.time() - started:.0f} s", flush=True)
    return True


def main() -> int:
    if isinstance(sys.stdout, io.TextIOWrapper):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # a failed test may show any character
    subprocess.run([*PYTHON, "coverage", "erase"], cwd=BASE, check=True)  # what a check that was broken off left behind
    with ThreadPoolExecutor() as together:
        good = all(list(together.map(passes, CHECKS.items())))
    good = passes(("the tests reach every line of the Python", REACHED)) and good
    print("all good" if good else "not good")
    return 0 if good else 1


if __name__ == "__main__":
    sys.exit(main())
