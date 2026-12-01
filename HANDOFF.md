# Mod Haacks: project state and handoff

Read this first when picking the project up in a new session. Design notes, the Nexus mod survey and the toolkit's layout numbers are in `docs/design.md`.

## Current state (2026-11-29)
- Latest: **0.3.0** menu (ModHaacks-ver0.3.0.dll) + Loader 0.2.0 (unchanged). 0.3.0 adds the public hand-off `ModHaacks.ModsMenu.Register(owner, label, screen)` (docs/joining-the-mods-screen.md): page rows at the top with ">", opened via reflection (Enter/Tick/Draw of ISubScreen), Back returns to the list, a throwing page is closed and logged, the owner's plain info row is hidden. Tested offline with a fake ISubScreen (found by name, non-page refused, re-register replaces, Enter/Tick through reflection). Title plain "MOD HAACKS". Needs an in-game test once the Save Manager registers (John's Save Manager chat).
- 0.1.0 tested on Windows by John (2026-11-29): Mods row appears above Return to Title Screen (after the Save manager row), screen opens, Back and Done close it, title "MOD HAACKS" with the small A drawn (font 20, small A 12, MiddleCenter). Fixed in 0.2.0: the hint line sat on the panel's left border (Heading style is left-aligned, no padding), now centred within the rows' width.
- Prepared on `next`: **0.5.0** in-game setup of Needs setup mods (ModsScreen: StartSetup/NextLoose/Place/OpenPicker/PickUp; uses ModLibrary.Suggest and PlaceLoose, both covered by the engine tests). Pop-up per loose file (one suggestion: Put it there / Choose a folder / Stop setup; several: up to 3 folder buttons; none: Choose a folder / Stop setup). Picker reuses the rows: "Put it here" (only where GamePaths.Allowed), folders with ">", "Back"; hint shows "<file> goes in: <folder>". UI not testable offline; John to try with the DQ4 Hero files dropped loose.
- Prepared on `next`: **0.4.0** Settings "Mods" row (src/SettingsHook.cs): Entry(900,-1) inserted above Done when SetPage(Root) runs; prefixes on Name/Value/Activate/Change answer for row 900; Tick/Draw prefixes hand over to a ModsScreen while open; NavInput reset on return so Back doesn't also close Settings. Reachable Title > Settings > Mods. Offline: patches attach, row order 10 11 13 12 14 900 16, Name "Mods", Value ">" (tests/SettingsHookTest.cs). TitleMenu itself has ItemCount=4 inlined in its cursor code, so no fifth title row.
- Released **0.3.1** (John tested on Windows 2026-11-30: conflicts "addressed and handled nicely"; also handles his own custom mods): conflict pop-up ("X and Y change the same game file, so only one of them can be on." / "Switch to X" / "Keep Y"; Back = Keep), and pop-ups explaining Needs setup, Can't use and empty folders. Pop-up size and styles copied from the Save Manager (560 wide, text 19 px, buttons 22 px, 60 high, 68 apart, Dim behind). ModState.ConflictsFor returns the clashing mods. Engine tests 47/47; loads against the real game files. John to look at it in game.
- 0.2.0 Windows tests (John, 2026-11-29, all passed): hair on/off with original restored; Disable Unity Launcher on and off at exit (globalgamemanagers was NOT locked at exit on Windows, so it takes effect on the very next start); DQ4 Hero on (visible in field and battle) and off (original hero back); conflict refused ("not switching on Super High Tension Hair: conflicts with Dragon Quest 4 Hero"), switching DQ4 off then hair on swapped both correctly at exit; Metal King Armour placed 4 new chara files + its DLL, which MelonLoader then loaded (in-game look not checked: needs the late-game armour and helm). Thor test still to do.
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
- 0.3.0 (2026-11-30): ModsMenu.Register hand-off for other mods' pages; plain title.
- 0.3.1 (2026-12-01): conflict pop-up with Switch to / Keep; pop-ups for Needs setup, Can't use, empty folder.
