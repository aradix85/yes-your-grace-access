# Yes, Your Grace Access

Yes, Your Grace for blind players, with the screen reader NVDA. Everything is done by key: conversations, rooms and windows are read out in speech and braille, and choices with a time limit wait for you.

hasajaza was the first to make this game playable for blind players, and worked out how it is put together. This fork builds on [that work](https://github.com/hasajaza/yes-your-grace-access), with thanks. The code here is written anew.

Made with the help of an AI assistant. Not made or endorsed by Brave At Night or No More Robots: please do not report problems with it to them.

## Install

You need Windows, NVDA 2026.3 or later, and the game. The mod was made with the game from Steam.

If you have hasajaza's version, first remove it with its own uninstaller. As long as it is there, this one does not start.

Download [the installer](https://github.com/aradix85/yes-your-grace-access/releases/latest/download/YesYourGraceAccessInstaller.exe) and start it. Windows can say that it does not know the program: then choose More info, and Run anyway. It finds the game, and the button Install puts the mod in it. Launch game starts it, and later you can start it from Steam as always. You hear the names of the makers, and then the main menu.

Start the installer again for a new version, which keeps the keys you changed, or to remove the mod. Your saved games always stay. The installer is [Loadstone](https://github.com/bradjrenshaw/loadstone), a mod manager made for screen readers.

Without the installer: extract [this file](https://github.com/aradix85/yes-your-grace-access/releases/latest/download/yes-your-grace-access.zip) and copy all that is in it into the folder of the game, so that winhttp.dll lies beside Yes, Your Grace.exe. To remove the mod, delete the folder BepInEx and the files winhttp.dll and doorstop_config.ini there.

## Keys

In a conversation Enter goes on to the next line. When there is something to answer you stand on the last line, where Enter does nothing: Down goes to the first answer, and Enter gives the one you heard. What else there is to hear and do stands in the [changelog](CHANGELOG.md).

F1 reads out this list in the game:

- up arrow: previous item
- down arrow: next item
- home: first item
- end: last item
- enter: uses what was read out last, or goes on in a talk
- left arrow: a volume down
- right arrow: a volume up
- tab: to what you have and carry, to your tasks, in a battle or a siege to the two armies, and back to the room
- backspace: puts back what is in your hand, or looks at what you carry
- P: calls the first of those who wait, when you sit on the throne
- T: sits down on the throne or stands up
- C: walks to the castle map, or closes it
- A: opens or closes the archives
- M: opens or closes the map
- L: opens or closes the allies
- N: goes to the end of the week, and right after that once more ends it
- F1: opens or closes this list
- escape: closes a window, or opens the menu

You can change every key but Escape, while the game is closed, in `BepInEx\config\aradix85.yesyourgraceaccess.cfg`. That file is made the first time you start the game. The names of keys there are those of Unity, such as Return for enter and Alpha1 for 1.

## If something is wrong

Tell it [here](https://github.com/aradix85/yes-your-grace-access/issues): what you did, what you heard and what you expected. Before you start the game again, copy two files to add to it: `LogOutput.log` from the folder BepInEx, and `output_log.txt` from `%USERPROFILE%\AppData\LocalLow\Brave At Night\Yes, Your Grace`. The next start writes them anew.

## Translate

You hear the game in the language you play it in. The words of the mod itself stand in `BepInEx\plugins\YesYourGraceAccess\words.txt`, with at the top how to translate them. Your translation stays when a new version comes, and what it does not have yet is said in English.

## Build

You need the .NET SDK, Python 3.12 or later, and the game from Steam with this mod installed, since that brings the loader. `python tools\build.py` compiles the mod and puts it in the game, and `python tools\pack.py` makes what goes with a release. GitHub builds the installer. `python tools\check.py` runs every check, after `pip install --group dev`.

The source also has a bridge, which is not in the download: a plugin by which a program can ask the running game questions and press its keys. `tools\bridge.py` tells how.

## Licences

The mod is under the [MIT License](LICENSE). The download also holds NVDA's controller client, by NV Access, under the GNU Lesser General Public License 2.1, and BepInEx, which loads the mod. The installer is Loadstone, by Bradley Renshaw, under the MIT License. What is whose in the download stands in [third-party.txt](plugin/third-party.txt).
