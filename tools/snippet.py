"""C# for the running game: compiled here, carried out there.

The game's own runtime is too old for a compiler service, so `do eval` compiles on this side with
the compiler of the .NET SDK, against the game's own libraries, and the bridge loads the result.
A mistake in the C# is therefore reported here, with the compiler's message, before the game sees it.
"""

import shutil
import subprocess
import time
from pathlib import Path

import channel
import game

FOLDER = channel.WORK / "snippets"
USING = ("System", "System.Linq", "System.Collections.Generic", "UnityEngine", "AC", "HarmonyLib")


def source(code: str) -> str:
    """An expression is returned; code with a statement in it returns what it says itself. A library that is carried
    out more than once gets each time another `argument`: "library|argument" to the bridge."""
    body = f"{code}\nreturn null;" if ";" in code else f"return {code};"
    using = "".join(f"using {name};\n" for name in USING)
    return (
        f"{using}using Object = UnityEngine.Object;\n"
        f"public static class Snippet {{ public static object Run(string argument) {{\n#line 1\n{body}\n}} }}\n"
    )


def recorder(target: str) -> str:
    """The C# that sets a measuring point: "Type.Method|expression", seeing `self` and `a`."""
    method, _, expression = target.partition("|")
    type_name, _, name = method.rpartition(".")
    detail = expression or 'string.Join(", ", a.Select(x => "" + x).ToArray())'
    return f'return YesYourGraceBridge.Record.Start(typeof({type_name}), "{name}", (self, a) => {detail});'


def _compiler() -> Path:
    listed = subprocess.run(["dotnet", "--list-sdks"], capture_output=True, text=True, check=True)
    version, folder = listed.stdout.strip().splitlines()[-1].split(" [")
    return Path(folder.rstrip("]")) / version / "Roslyn" / "bincore" / "csc.dll"


def compile_code(code: str) -> str:
    """The path of the compiled library, which is there until the next one is compiled; RuntimeError with the compiler's
    messages when it does not compile."""
    shutil.rmtree(FOLDER, ignore_errors=True)
    FOLDER.mkdir(parents=True)
    # The runtime tells libraries apart by name, so every one gets its own.
    written = FOLDER / f"snippet{time.time_ns()}.cs"
    written.write_text(source(code), encoding="utf-8")
    library = written.with_suffix(".dll")
    bridge = game.PLUGINS / "YesYourGraceBridge" / "YesYourGraceBridge.dll"
    known = [*game.MANAGED.glob("*.dll"), game.CORE / "0Harmony.dll", bridge]
    # The quotes are the compiler's own: without them a comma in a path begins the next library.
    done = subprocess.run(
        ["dotnet", _compiler(), "-nologo", "-noconfig", "-nostdlib", "-target:library", "-langversion:latest",
         "-nowarn:0162,1701,1702", f"-out:{library}", *[f'-r:"{path}"' for path in known], written],
        capture_output=True, text=True, check=False,
    )  # fmt: skip
    if done.returncode:
        raise RuntimeError(done.stdout.strip())
    return str(library)
