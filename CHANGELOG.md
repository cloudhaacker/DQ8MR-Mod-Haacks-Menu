# Changelog

## 0.10.0 (prepared 2026-12-03, on branch next)
- **Mods that edit a game file in place can now be part of conflict checks.** A mod's `mod.txt` can list such files with `changes = DQ8MR_Data/globalgamemanagers` (several paths separated by commas). Mod Haacks counts them as that mod's files when it looks for conflicts, but never places or backs them up. This is for Display Haacks, which edits `globalgamemanagers` itself to hide the Unity Launcher: switching on Disable Unity Launcher while Display Haacks is on (or the other way round) now brings up the conflict pop-up naming the other mod. Before, Mod Haacks could not see the clash (found by John, 2026-12-03).
- Loader unchanged (0.4.0).

## 0.9.0 (prepared 2026-12-03, on branch next) - experiment
- **Live costume switching.** Mods that only change character files (`DQ8MR_Data/assets/Data/chara/`, like DQ4 Hero or Super High Tension Hair) are switched as soon as you leave the Mods screen, and the party is rebuilt with the toolkit's own `PartyModels.StartReload` (what its Equip screen uses when you change someone's look). At the title screen the files are swapped and show when a save is loaded. The hint says "Costume changes apply when you leave this screen."
- Other mods (DLLs, globalgamemanagers) still need a restart: use "Restart now to apply".

## 0.8.0 + Loader 0.4.0 (prepared 2026-12-03, on branch next)
- **Restart now to apply**: a row that appears when switches are waiting. It asks first ("Restart now" / "Not now", anything unsaved is lost), applies what it can at once, starts a new copy of the game and quits; the new copy's Loader waits for the old one to close (`--modhaacks.waitpid=`) before finishing the switches. Under Wine (AYN Thor) it reads **Quit now to apply** and only quits.
- Why some mods can never switch live: mod DLLs can't be unloaded once the game has loaded them, and files like globalgamemanagers are read once before any mod runs.

## 0.7.1 (prepared 2026-12-02, on branch next)
- With a mouse, the rows behind a pop-up no longer light up: while a pop-up is open only its buttons are clickable (the toolkit highlights any registered click area under the mouse).

## 0.7.0 + Loader 0.3.1 (prepared 2026-12-01, on branch next)
- **Switch all mods off**: a row under the mods (shown when any is on) that asks first ("Switch all off" / "Cancel"; Back = Cancel), then switches every mod off; originals come back when the game closes.
- The Loader logs "Mod Haacks can be removed safely" once nothing is switched on and the game folder holds no mod files.
- README: "Removing Mod Haacks" steps.

## 0.6.0 + Loader 0.3.0 (prepared 2026-12-01, on branch next)
- A loose DLL that is a MelonLoader **plugin** now goes to `Plugins` (with folders next to it); a mod DLL still goes to `Mods`. Mod Haacks reads the DLL's base class with Mono.Cecil (shipped in MelonLoader's folder) from a copy in memory, without running it; if it can't tell, the DLL goes to `Mods` as before. Answers are remembered until the DLL changes.
- One **Mod Haacks** row instead of two (the menu DLL and its Loader). If the Loader is missing, the row says "Loader missing".
- The list is sorted A–Z by the name shown (`mod.txt` name, else folder name): pages from other mods first, then the ModHaacks mods, then information rows (Masterpiece Reborn, MelonLoader, Mod Haacks, any other loaded mod A–Z).

## 0.5.0 (prepared 2026-12-01, on branch next)
- Setting up a mod inside the game. Choosing a "Needs setup" mod goes through its loose files one at a time:
  - if the game has one file with the same name, a pop-up offers that folder ("Put it there"), or "Choose a folder", or "Stop setup";
  - if it has several, up to three are offered as buttons;
  - "Choose a folder" browses the game's folders in the Mods panel (folders with ">", "Put it here", "Back" goes up). Folders Mod Haacks never touches (the port's code, Mod Haacks itself) aren't listed.
  - Files are only moved inside the mod's own folder; the game folder changes only when the mod is switched on. When all files are placed: "<mod> is set up. Switch it on with left or right."

## 0.4.0 (prepared 2026-12-01, on branch next)
- A **Mods** row on the Settings page (between Controls and Done). The title menu's Settings opens this same page, so the Mods screen is reachable from the title screen without loading a save (John: most mod changes need a restart anyway). It is also under Misc > Settings in the game; the Misc "Mods" row stays.
- Why not a fifth title-menu row: the port's title menu has its row count built into its cursor code; Settings builds its rows from a list, so adding one there is safe.

## 0.3.1 (2026-12-01)
- Conflicts now open a pop-up in the middle of the screen (John: the line at the bottom was easy to miss, and players could blame Mod Haacks rather than the two mods). It names both mods and offers "Switch to <this mod>" (switches the other one off) or "Keep <other mod>". Back = Keep.
- A mod that needs setup, would touch protected files, or has an empty folder explains why in the same kind of pop-up, with OK.
- Drawn like the DQ8MR Save Manager's pop-ups: dimmed game behind, the game's panel, big buttons; controller, keyboard and mouse.

## 0.3.0 (2026-11-30)
- Other mods can put their own page on the Mods screen (`ModHaacks.ModsMenu.Register`), found by name so they never depend on Mod Haacks. Pages are rows at the top with `>`; Confirm opens them and their Back returns to the Mods screen. How-to for mod authors: `docs/joining-the-mods-screen.md`.
- Title is plain "MOD HAACKS" (John's choice after seeing the raised A in game).
- Mod Haacks Loader is unchanged (still 0.2.0).

## 0.2.0 (2026-11-29)
- Switching mods on and off. Each folder in `ModHaacks` (next to `DQ8MR.exe`) is a mod, laid out like the game folder. The Mods screen lists them with `<  ON  >` / `<  OFF  >` (left/right or Confirm).
- New second DLL, **Mod Haacks Loader**, for the `Plugins` folder. It applies the switches when the game starts (before MelonLoader loads mods) and when the game closes. Every game file a mod replaces gets a verified backup in `ModHaacks/originals` first; switching off puts it back.
- Two mods that change the same file can't both be on: the screen refuses and names the other mod.
- Mods whose files aren't laid out like the game show "Needs setup" (setup inside the game comes later); mods that would touch the game's code show "Can't use".
- Hint line centred inside the panel (in 0.1.0 it started on the gold border).

## 0.1.0 (2026-11-29)
- First release. Adds a **Mods** row to the in-game Misc menu, above "Return to Title Screen".
- The row opens the Mod Haacks screen in the style of the game's Settings pages. Its title is "MOD HAACKS" with the second A smaller and raised.
- The screen lists Masterpiece Reborn, MelonLoader, and every plugin and mod MelonLoader loaded with its version. Read-only: no files are moved or changed.
- Logs each step under `[Mod_Haacks]` in MelonLoader's log.
