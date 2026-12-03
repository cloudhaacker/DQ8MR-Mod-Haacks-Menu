# Mod Haacks

**One place for every mod in Dragon Quest VIII: Masterpiece Reborn (PC).**

Mod Haacks adds a **Mods** row to the game's in-game Misc menu. It opens the Mod Haacks screen, built to look and behave like the game's own Settings pages. The goal is that every mod lives here:

- mods with their own settings show them here;
- any mod can be switched on or off without backing up and overwriting game files by hand;
- mod authors don't need to change anything.

> **How this is made:** John (cloudhaacker) has the ideas, designs and tests everything. Claude, an AI by Anthropic, writes the code. Nothing here is presented as hand-written by John.

## Status

| Step | What it does | State |
|---|---|---|
| 0.1.0 | "Mods" row in the Misc menu opens the Mod Haacks screen, listing what MelonLoader loaded (read-only) | Built, awaiting first test |
| Next | List the mods kept in the `ModHaacks` folder, with On/Off | Planned |
| | Switch mods on and off at the next start, with verified backups of every game file | Planned |
| | Detect two mods that change the same file and block the second, naming the first | Planned |
| | Set up a mod that came without the game's folder layout (in-game file placement) | Planned |
| | The Save Manager and DualScreenBridge show their entries here instead of their own Misc rows | Planned |
| Ideas | Browse Nexus Mods from the game | Needs Nexus approval; see docs/design.md |

## Requirements

- Dragon Quest VIII: Masterpiece Reborn (the PC port), game version 2.5.1
- MelonLoader 0.5.7 Open-Beta

Works on Windows and under Wine (for example DroidDeck on the AYN Thor).

## Install

1. Remove older Mod Haacks DLLs from `Mods` and `Plugins`.
2. Put `ModHaacks-verX.Y.Z.dll` in the game's `Mods` folder and `ModHaacksLoader-verX.Y.Z.dll` in its `Plugins` folder (the release zip is laid out that way: extract it into the game folder).

## Adding mods

Make a folder called `ModHaacks` next to `DQ8MR.exe`, and give each mod its own folder inside it, laid out like the game folder:

```
ModHaacks/
  Super High Tension Hair/
    DQ8MR_Data/assets/Data/chara/c001_high1.unity3d
  Metal King Armour/
    DQ8MR/...            (a download that keeps everything in a DQ8MR folder works as it is)
  Title Language Pack/
    TitleLanguagePack.dll
    TitleLanguagePackAssets/...   (a DLL on its own, and folders next to it, go to Mods; a plugin DLL goes to Plugins)
```

Optional `mod.txt` in a mod's folder:

```
name = Super High Tension Hair
author = Napstio
nexus = https://www.nexusmods.com/dragonquestviii/mods/3
```

A mod that edits a game file itself while the game runs, instead of shipping a replacement (Display Haacks does this to `globalgamemanagers`), can say so, so Mod Haacks can warn about conflicts with mods that replace the same file:

```
changes = DQ8MR_Data/globalgamemanagers
```

A mod that arrives as loose files (for example just `c001_high1.unity3d`) shows **Needs setup**: choose it and Mod Haacks suggests where each file goes, or lets you pick a folder.

Switch mods in the game (Misc → Mods, or from the title screen: Settings → Mods); changes apply the next time you start the game. **If you installed a mod by hand before, put the original game files back first**, or Mod Haacks will treat the mod's file as the original.

Mod Haacks never touches `DQ8MR_Data/Managed` (the port's code) or your saves.

## Removing Mod Haacks

Mod Haacks puts the original game files back when a mod is switched off, but only while it is installed. So before deleting it:

1. In the game: Misc → Mods (or Settings → Mods) → **Switch all mods off** → Switch all off.
2. Quit the game, then start it once more and quit again (mod DLLs that were in use are taken out on that start).
3. MelonLoader's log (`MelonLoader/Latest.log`) now says *"Mod Haacks can be removed safely"*, and `ModHaacks/originals` is empty.
4. Delete `Mods/ModHaacks-ver….dll`, `Plugins/ModHaacksLoader-ver….dll` and, if you like, the `ModHaacks` folder (your mod downloads are in it).

## How it was done

- The Masterpiece Reborn port has a large menu toolkit built into its `Assembly-CSharp.dll` (`DQ8MR.Mods.Toolkit`). Mod Haacks reuses its pieces (panel, rows, fonts, controller input, the Settings screen's own row drawing and scroll arrows) so it matches the game exactly. Layout numbers are in `docs/design.md`.
- The toolkit is marked internal. Mono allows a mod to implement its `ISubScreen` interface, but blocks direct calls, so everything else is called through reflection (`src/ToolkitUi.cs`).
- The Misc row is added with a Harmony postfix on `MiscScreen.BuildOptions`, the same way the DQ8MR Save Manager adds its row.

## Building

Needs `mcs` and `mono`:

```
./build.sh path/to/DQ8MR_Data/Managed path/to/MelonLoader out
```

`tools/Explore.cs` (Mono.Cecil) lists types, members and IL in the game's DLLs: `ns <prefix>`, `members <type>`, `il <type> <method>`, `str <text>`, `calls <text>`.

## License

MIT. See `LICENSE`.
