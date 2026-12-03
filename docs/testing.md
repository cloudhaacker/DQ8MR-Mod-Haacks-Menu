# Mod Haacks test checklist

Run on Windows first, then on the AYN Thor (DroidDeck). Send `MelonLoader/Latest.log` after each start/quit, named by what was tested.

## Install
- [ ] Old ModHaacks DLL removed from `Mods`, old ModHaacksLoader DLL removed from `Plugins`, new zip extracted.
- [ ] Log shows "Mod Haacks Loader" (plugin) and "Mod Haacks" (mod) with the new versions.

## Reaching the Mods screen
- [ ] Title screen → Settings → **Mods** (row above Done). Back returns to Settings.
- [ ] In game: Misc → **Mods**. Back returns to Misc.
- [ ] In game: Misc → Settings → **Mods** also there.
- [ ] Title reads "MOD HAACKS"; one "Mod Haacks" row at the bottom (not two).
- [ ] List is A–Z by name.

## Switching
- [ ] Switch a mod ON → hint says "Changes apply next time you start the game" → quit → log "placed …" → start → it is in the game.
- [ ] Switch it OFF → quit → log "removed …, original restored".
- [ ] Conflict: switch on two mods that change the same file → pop-up names both; try **Keep** and **Switch to**.
- [ ] Mouse: with a pop-up open, rows behind it do not light up.
- [ ] Controller: pop-ups and the list work with the pad (up/down, Confirm, Back).

## Restart and live switching (0.8.0 / 0.9.0)
- [ ] Switch a DLL mod (e.g. Metal King Armour) → a **Restart now to apply** row appears → Restart now → the game closes and starts again by itself → log: "restarted by Mod Haacks: waited … ms" and the mod loaded.
- [ ] On the Thor the row reads **Quit now to apply** and only quits.
- [ ] In game, on the field: switch DQ4 Hero on → hint "Costume changes apply when you leave this screen" → Back out of Mods → does the hero change without restarting? Log lines "live switch: …" and the toolkit's "party models: slot N rebuilt".
- [ ] Same with DQ4 Hero off (original hero back), and with the conflict "Switch to Super High Tension Hair".
- [ ] At the title screen: switch DQ4 Hero → load a save → he wears it.

## Setup of loose files
- [ ] A mod folder with only loose files shows **Needs setup**.
- [ ] Choose it → "Where does … go?" → **Put it there** → "… is set up".
- [ ] **Choose a folder**: browse with `>`, **Put it here**, Back goes up a folder; Back at the top returns to the question.
- [ ] **Stop setup** leaves the mod as Needs setup, nothing in the game folder changed.

## DLL mods
- [ ] A mod DLL dropped loose in a ModHaacks folder goes to `Mods`; a plugin DLL goes to `Plugins` (log "placed Plugins/…").

## Switch all off / removal
- [ ] **Switch all mods off** appears only when something is on; pop-up starts on Cancel; Back = Cancel.
- [ ] Switch all off → quit → log "Mod Haacks can be removed safely"; `ModHaacks/originals` empty.

## Other mods' pages (when the Save Manager uses the hand-off)
- [ ] Its page row shows at the top with `>`; Confirm opens it; its Back returns to the Mods list; its plain row is gone.

## Thor only
- [ ] All of the above under DroidDeck; paths in the log look right; switching and restoring work the same.
