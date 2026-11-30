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

Put `ModHaacks-verX.Y.Z.dll` in the game's `Mods` folder. Remove older versions of it from that folder first.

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
