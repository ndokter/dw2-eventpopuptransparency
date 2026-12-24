# Event Popup Transparency

A mod for Distant Worlds 2 that makes the event popups at the right edge of the screen easier to read. It draws a dark background behind each popup and makes the popup's own color slightly stronger.

![The same popup with and without the mod](images/comparison.png)

## Settings

Change these in the mod's settings in the DW2 Mod Launcher. They take effect the next time the game starts.

| Setting | Default | What it does |
| --- | --- | --- |
| Background opacity (%) | 90 | How much the dark background hides what is behind the popup. 0 is no background, as in the game. |
| Color strength (%) | 16 | How strong the popup's own color is. The game uses 10. |

## Requirements

- Distant Worlds 2 (made for version 1.3.8.8)
- [DW2 Mod Launcher](https://github.com/lucky-wolf/DW2-Mod-Launcher/releases), because this is a code mod

## Build

You need the .NET 8 SDK or newer and an installed copy of the game, because the mod is built against the game's own files.

Tell the build where your game is by creating the file `src/SolidEventPopups.csproj.user` with this content:

```xml
<Project>
  <PropertyGroup>
    <GameDir>YOUR GAME FOLDER</GameDir>
  </PropertyGroup>
</Project>
```

Replace `YOUR GAME FOLDER` with the full path of your `Distant Worlds 2` folder. In Steam, right-click the game and choose Manage > Browse local files to find it. Git ignores this file, so your path stays on your computer.

Then run this from the repository folder:

```
dotnet build src/SolidEventPopups.csproj -c Release
```

The result is `src/bin/Release/net8.0/SolidEventPopups.dll`.

## Install from source

1. Create the folder `mods\SolidEventPopups` in the game folder.
2. Copy everything in `mod` into it, plus the `SolidEventPopups.dll` you built.
3. Enable the mod in the DW2 Mod Launcher and start the game from there.

The mod's internal name is `SolidEventPopups`, its original name.

## How it works

The code is in `src/Entry.cs`. It uses Harmony to run just before the game draws a popup (`EmpireMessage.RenderListSummary` and `RenderListHover`) and draws the dark background first. It also raises the color strength on `MessageListView`. Nothing in saved games changes.

If something doesn't work, look at `data\Logs\SolidEventPopups.log` in the game folder.

Made by Nanno.
