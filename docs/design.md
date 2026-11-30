# Mod Haacks design notes

## The game and its loader (checked 2026-11-29)

- DQ8MR (Masterpiece Reborn PC port) 2.5.1, Unity 2017.4.8f1, Mono, x64. MelonLoader 0.5.7 Open-Beta.
- MelonLoader loads **Plugins** about 8 s before **Mods** (John's Thor log: plugins 02:01:54, mods 02:02:02). It loads only `*.dll` sitting directly in `Plugins/` or `Mods/` (`MelonHandler.LoadMelonsFromDirectory`, `Directory.GetFiles(path, "*.dll")`), not subfolders, with `Assembly.LoadFrom`. A plugin can therefore move mod DLLs in or out of `Mods/` before they are loaded; a loaded DLL is never moved.
- `DQ8MR_Data/globalgamemanagers` is read by Unity before MelonLoader runs, so a swap of that file only takes effect on the following start. Plan: apply pending changes at game exit as well as at startup.
- The port updates `Assembly-CSharp.dll` and keeps its own backups (`Assembly-CSharp.dll.v0.7.1`, `.v0.7.2`). Mod Haacks never touches `Managed/`.

## Mods on Nexus (2026-11-29)

| # | Mod | Files | Kind |
|---|---|---|---|
| 7 | Disable Unity Launcher (TimsRetroSessions) | replaces `DQ8MR_Data/globalgamemanagers` | replaced file, read before mods load |
| 6 | Title Language Pack (Kharg) | adds `Mods/TitleLanguagePack.dll` + `Mods/TitleLanguagePackAssets/` | DLL plus its own folder |
| 5 | Dragon Quest IV Hero Mod (Napstio) | replaces `DQ8MR_Data/assets/Data/chara/c001_high1.unity3d`, `c001_skin1.unity3d` | replaced files |
| 4 | Metal King Armour (mike9k1 et al.) | adds `Mods/MetalKingArmor_vX.Y.Z.dll` + 4 new `chara/c001_skin43.*` files; ships with a `DQ8MR/` root folder | DLL plus added files |
| 3 | Super High Tension Hair (Napstio) | replaces `chara/c001_high1.unity3d` | replaced file |

Mods 3 and 5 replace the same file: a real conflict.

## Agreed decisions

- **One rule for every mod:** a managed mod is a folder in `ModHaacks/` laid out like the game folder. On = put its files in place (keeping one verified backup of any original it replaces in `ModHaacks/originals/`); Off = remove the files it added and restore the originals. DLLs are just files under `Mods/`.
- **When:** the Mods screen records the wanted state; a small plugin applies it at the next start before mods load, and again at game exit. The screen says "Changes apply next time you start the game."
- **Conflicts (John, 2026-11-29):** block switching on a mod that changes a file another switched-on mod already changes, and name that mod so the player can choose. Checked against the wanted state, so it works before the restart too.
- **Not switchable:** Masterpiece Reborn (the Mods screen is built from its toolkit) and MelonLoader (Mod Haacks runs inside it). They appear as information rows only.
- **Misc row reads "Mods"; the screen title is Mod Haacks** with the second A small and raised (John judges from a screenshot).
- **All mods live here:** the Save Manager's Misc row moves into the Mods screen once the hand-off exists; DualScreenBridge settings too; the chest feature may become its own mod for Windows players.

## Proposed, to settle

- **Mods without the game's folder layout** (Nexus #3, #5 ship only the file): the screen lists them as "Needs setup". Mod Haacks searches the game folder for files with the same names and proposes the place (for `c001_high1.unity3d` there is exactly one: `DQ8MR_Data/assets/Data/chara`). If a name is not unique or not found, a game-style folder picker lets the player choose. The player confirms; Mod Haacks writes the layout into the mod's folder once.
- **Nexus browsing:** the Nexus Mods API can list a game's mods with names, authors, summaries and pictures. A public app must be registered with Nexus (send a test build to support@nexusmods.com); until then only personal API keys work. Direct downloads through the API are for Premium members; free members download from the website's "Mod Manager Download" button. Plan: build the offline manager first, then ask Nexus and the Masterpiece Reborn team.

## Screen layout (toolkit build 2026-11-20)

From `SettingsScreen.Draw`, on the toolkit's 1280x720 canvas (`OverlaySkin.CanvasW/H`):

- panel x 280, width 720, height `64 + shown*66 + 40` (+30 for a hint line), centred vertically; drawn with `OverlaySkin.Panel`
- title: `Rect(280, py+14, 720, 32)`, style `Title`; top-level titles are upper-cased by `Loc.Title`
- rows: x 320, width 640, height 56, first at `py+60`, step 66; at most 8 shown; `SettingsScreen.Scroll` keeps the cursor visible; `DrawScrollHints` draws the arrows
- row frame `Cell`, focused `CellFocus`; text `TextLeft/TextRight`, focused `TextLeftDark/TextRightDark`, via `SettingsScreen.DrawValues(rect, name, value, left, right)`; values look like `<  ON  >`, sub-pages show `>`
- Done/Back rows: centred `Label` / `LabelFocus`
- hint: `Rect(280, py+60+shown*66+4, 720, 26)`, style `Heading`
- input: up/down wraps; Confirm activates; left/right changes a value; Cancel on the root page saves and closes
- `ModOptions.Add(label, choices, get, set, order)` stores in `PlayerPrefs`; options the Settings screen does not recognise land on its Interface page

Misc menu (`MiscScreen`): 600 wide, two columns of 260x60 cells, gaps 24 x 14. The list is rebuilt by `BuildOptions` every time the menu opens.
