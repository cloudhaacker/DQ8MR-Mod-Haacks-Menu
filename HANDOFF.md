# Mod Haacks: project state and handoff

Read this first when picking the project up in a new session. Design notes, the Nexus mod survey and the toolkit's layout numbers are in `docs/design.md`.

## Current state (2026-11-29)
- Latest DLL: **0.1.0**. The "Mods" row in the Misc menu opens the Mod Haacks screen (Settings style, title "MOD HAACKS" with a small raised A), listing Masterpiece Reborn, MelonLoader and every loaded plugin and mod with its version. Read-only.
- Checked before release: builds with `build.sh`; loads against the real `Assembly-CSharp.dll` (toolkit build 2026-11-20) in a Mono harness; `ModsScreen` implements the internal `ISubScreen`; all toolkit lookups in `ToolkitUi.Init` resolve; the Harmony postfix attaches to `MiscScreen.BuildOptions`. Drawing can't be checked outside Unity.
- Waiting for: John's Windows test with screenshots (row placement, title with the raised A, rows, scrolling if more than 8 entries, Back and Done), then the Thor.
- Prepared on branch `next` (not released, waiting for John's 0.1.0 result): the switching engine (`src/Engine`, 44 offline checks pass, see docs/design.md), the Mod Haacks Loader plugin (`loader/`), and the screen listing ModHaacks mods with On/Off, conflict refusal naming the other mod, and Needs setup / Can't use rows. Builds as ModHaacks-ver0.2.0.dll (Mods) + ModHaacksLoader-ver0.2.0.dll (Plugins). Proposed as one release because switches without the loader do nothing. In-game setup of loose files (engine ready) and the details view with the Nexus link come after.
- Next (one at a time): list mods in `ModHaacks/` with On/Off; the startup plugin that applies switches with verified backups; conflict blocking; "Needs setup" with automatic placement and a folder picker; the hand-off so the Save Manager and DualScreenBridge appear here.

## Working agreements
- John has the ideas, designs and tests; Claude writes the code and explains in plain language. Say so plainly in READMEs, release notes and posts.
- One fix per release (small bundles only if John agrees). Each release: bump `Version` in `src/ModHaacksMod.cs`, update this file and `CHANGELOG.md`, commit as cloudhaacker with the session's attribution trailer, push with `git -c push.negotiate=true push`, send John `ModHaacks-verX.Y.Z.dll`. Windows programs go out zipped.
- Read John's logs in full before diagnosing. Start each reply with one sentence saying what comes next. Explain any GitHub steps.
- Must work wherever the game runs: Windows and Wine (AYN Thor via DroidDeck Dual Screen). Use `Path.Combine`; never hard-coded drive letters or slashes.
- Design goal (John): "everything to look like it fits together, like it was always meant to be." Use the toolkit's skin and helpers, never our own colours.

## Safety rules
- Never disturb the live game: add UI only through the toolkit's own patterns (`ISubScreen`, the Misc option list).
- Never lose a user's files: keep one verified (byte-for-byte) backup of every original before replacing it; never overwrite without a backup; notice when a port update replaced an original we kept, so a stale original is never restored.
- Never touch `DQ8MR_Data/Managed` or save files.
- Log every step with full paths.

## Setup
- Game: DQ8MR 2.5.1, Unity 2017.4.8f1, Mono x64. MelonLoader 0.5.7 Open-Beta with HarmonyX.
- Build: `./build.sh MANAGED_DIR MELONLOADER_DIR out` (needs `mcs` and `mono`). It publicizes `Assembly-CSharp.dll` into `out/ref/` (build-only) so `ModsScreen` can implement `ISubScreen`; everything else goes through reflection because Mono blocks direct calls to internal members.
- Related repos: `cloudhaacker/DQ8MR-SaveManager` (same build pattern; its `ToolkitUi.cs`, `MiscHook.cs`, `FileOps.cs` are the models).

## Release history
- 0.1.0 (2026-11-29): Mods row and read-only Mod Haacks screen.
