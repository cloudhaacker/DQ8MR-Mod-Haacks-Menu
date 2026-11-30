# Changelog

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
