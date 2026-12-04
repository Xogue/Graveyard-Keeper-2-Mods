# Graveyard Keeper 2: Mods

Xogue's source collection for Graveyard Keeper 2 Workshop mods.

| Mod | Purpose | Version |
| --- | --- | --- |
| [Folio Planner](My%20Mods/FolioPlanner) | Plan alchemy combinations from discovered ingredients and pin recipes while collecting supplies. | 1.3.1 |
| [Skip Sermon](My%20Mods/SkipSermon) | Press Esc to shorten sermon presentation while keeping the game's completion and reward path. | 1.0.2 |

## Repository scope

This repository contains the C# source compiled into the Workshop plugins, their project files, manifests, and the description/changelog inputs required by the packaging targets. An explicit allowlist keeps compiled packages, game assemblies, decompiled references, local tests and tooling, screenshots, artwork, and Patreon publishing material outside Git.

## Build

Install the .NET SDK and Graveyard Keeper 2. The projects target .NET Framework 4.7.2 and reference the game's installed assemblies and bundled BepInEx/Harmony; those dependencies are not redistributed here.

From this repository's root, build each mod with your own Steam installation path:

```powershell
dotnet build './My Mods/FolioPlanner/FolioPlanner.csproj' `
    -c Release `
    '-p:GameDirectory=D:/Gaming/Steam/steamapps/common/Graveyard Keeper 2'

dotnet build './My Mods/SkipSermon/SkipSermon.csproj' `
    -c Release `
    '-p:GameDirectory=D:/Gaming/Steam/steamapps/common/Graveyard Keeper 2'
```

Each project generates its local `Package` directory with the plugin DLL, manifest, and Workshop text metadata. Workshop thumbnail art is maintained separately; add a `Thumbnail.jpg` to the upload folder before creating a Workshop item. Generated packages remain ignored by Git.

## Support

[Support Xogue on Patreon](https://www.patreon.com/cw/Xogue). Support is optional; membership is not required to use the mods.
