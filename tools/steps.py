"""The steps of the game's scripts that show something, as windows.py writes them out."""

from collections.abc import Iterator

import assets

SHOWS = {  # the steps of a script that show something, and the field with the name of it, as plugin\Films.cs has them
    "AC.ActionAnim": "clip2D",
    "AC.ActionCharAnim": "clip2D",
    "AC.ActionVisible": "obToAffect",
    "AC.ActionSpriteFade": "spriteFader",
    "AC.ActionCamera": "linkedCamera",
    "AC.ActionAudioSignal": "config",
    "AC.ActionFMODSound": "soundConfig",
    "AC.ActionFMODMusic": "musicConfig",
}
# Of these only with nought there: plays it once, and not from now on; comes or begins, and does not go or end.
LEFT_OUT = {
    "AC.ActionCharAnim": "method",
    "AC.ActionVisible": "visState",
    "AC.ActionSpriteFade": "fadeType",
    "AC.ActionFMODMusic": "musicAction",
}
SOUNDS = ("AC.ActionAudioSignal", "AC.ActionFMODSound", "AC.ActionFMODMusic")


def shown(files: assets.Files) -> Iterator[tuple[tuple[str, str], bool]]:
    """The scene and the name of every step that shows something, and whether something is seen then: a sound is only
    heard, and a picture that is elsewhere at once is there with whatever begins in it."""
    for scene, file in files.places():
        for kind, field in SHOWS.items():
            for place, step in files.of_class(file, kind):
                name = step[field] if field == "clip2D" else files.name_of(place, step[field])
                if name and not (kind in LEFT_OUT and step[LEFT_OUT[kind]]):
                    is_seen = step["transitionTime"] > 0 if kind == "AC.ActionCamera" else kind not in SOUNDS
                    yield ("Room" if scene == assets.SHARED else scene, name), is_seen
