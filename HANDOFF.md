# Mod Haacks: project state and handoff

Read this first when picking the project up in a new session. Design notes, the Nexus mod survey and the toolkit's layout numbers are in `docs/design.md`.

## Current state (2026-11-29)
- Latest: **0.2.0** = ModHaacks-ver0.2.0.dll (Mods) + ModHaacksLoader-ver0.2.0.dll (Plugins). Lists ModHaacks mods with On/Off; the loader applies switches at start (OnPreModsLoaded) and exit; conflicts refused naming the other mod; Needs setup / Can't use rows. Engine: 44 offline checks pass (tests/run.sh); both DLLs load against the real game files. Awaiting John's Windows test.
- 0.1.0 tested on Windows by John (2026-11-29): Mods row appears above Return to Title Screen (after the Save manager row), screen opens, Back and Done close it, title "MOD HAACKS" with the small A drawn (font 20, small A 12, MiddleCenter). Fixed in 0.2.0: the hint line sat on the panel's left border (Heading style is left-aligned, no padding), now centred within the rows' width.
- 0.2.0 first Windows test (John, fresh game install, 2026-11-29): Super High Tension Hair switched on in the menu; at game exit the loader backed up c001_high1.unity3d to ModHaacks/originals and placed the mod file; next start found nothing to do and the screen showed ON; hint line centred and switching between "Left and right..." and "Changes apply next time...". Still to confirm: hair visible in game, switching OFF restores the original, conflict refusal (DQ4 Hero), Disable Unity Launcher at exit (globalgamemanagers may be held open by Unity on Windows), a DLL mod (Metal King Armour / Title Language Pack), then the Thor.
- Decided 2026-11-29 (on branch `next`, ships with the next release): title is plain "MOD HAACKS". John looked at four options (small raised A, plain, gold second A, overlapping faded A). He loves the overlapping A's but felt only he would read them, so they may suit a large logo for GitHub/Nexus instead; the gold A looked like a mistake.
- Noticed in John's log, not ours: long "present" stalls whenever he took screenshots or left the game in the background (DualScreenBridge reported 0 ms of its own); DualScreenBridge logs "bridge not connected" every 5 s on Windows without DroidDeck (worth quietening in that project).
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
- 0.2.0 (2026-11-29): On/Off for ModHaacks mods, Mod Haacks Loader plugin, conflict refusal, centred hint.
