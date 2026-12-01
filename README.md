# Blacksmith Master Mod Menu

An in-game cheat menu for **Blacksmith Master** (Steam), built as a BepInEx 5 plugin. Press **Insert** in game to open it.

## Install
1. Download `BlacksmithMasterModMenu-v1.0.zip`.
2. Extract it into the game folder (the one with `Blacksmith Master.exe`). In Steam, right-click the game, then choose Manage > Browse local files.
3. Start the game, load your smithy, and press **Insert**.

To uninstall, delete `winhttp.dll` from the game folder.

## Features
- **Coins**: add or remove coins, add or set an exact amount (`250k` and `2m` work), lock coins, and the game's own infinite-coins sandbox setting.
- **Materials**: add ores, wood, gems and crafting materials (clay, sand, skins, paint, mosaic tiles), and fill ingot storages and ducat racks.
- **Research**: add design points, toggle infinite design points, add tech unlock points, complete the tech tree, and unlock all blueprints.
- **Staff**: refill stamina, max out mood (once or kept topped up), give XP, and max every worker's level and skills.
- **Time**: pause, play at 1x to 40x (the game's top speed is 6x), skip an hour, and end the work day.
- **Steam**: blocks achievements while cheating. This is on by default and can be turned off in the menu or in `BepInEx/config/n00bprograms.blacksmithmaster.modmenu.cfg`, where the menu key can also be changed.

## Notes
- Single-player only. Back up your saves before cheating; they are in `%USERPROFILE%\AppData\LocalLow\Untitled Studio\Blacksmith Master\CustomSave`.
- Infinite coins and infinite design points are stored in your save file. Turn them off before you save if you don't want to keep them.
- Gems go into gem storage, so build one before adding gems.

## Building
Requires the .NET SDK, plus BepInEx installed in the game folder.
```
dotnet build src -c Release -o build_release
```
Add `-p:DefineConstants=DEVCMD` for the dev build, which reads commands from `BepInEx/bmcmd.txt`.
