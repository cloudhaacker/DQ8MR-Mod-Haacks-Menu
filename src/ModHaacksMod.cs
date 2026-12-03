using System;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(ModHaacks.ModHaacksMod), "Mod Haacks", ModHaacks.ModHaacksMod.Version, "cloudhaacker (ideas, design, testing) and Claude (code)")]

namespace ModHaacks
{
    // Mod Haacks: one "Mods" place in Dragon Quest VIII: Masterpiece Reborn's Misc menu.
    // 0.1.0 added the Misc row and the Mod Haacks screen in the game's Settings style. 0.2.0 lists the mods kept in the
    // ModHaacks folder with On/Off; the Mod Haacks Loader plugin (loader/) applies the switches at the next start.
    public class ModHaacksMod : MelonMod
    {
        public const string Version = "0.10.0";

        // Late initialize runs once Unity and the game's own code are ready (the Save Manager starts here too).
        public override void OnLateInitializeMelon()
        {
            MelonLogger.Msg("Mod Haacks " + Version + " (the screen only records switches; the Mod Haacks Loader plugin applies them)");
            MelonLogger.Msg("platform " + Application.platform + ", OS " + SystemInfo.operatingSystem);
            MelonLogger.Msg("MelonLoader " + BuildInfo.Version + ", game folder " + MelonUtils.GameDirectory);
            try
            {
                MiscHook.Install(HarmonyInstance);
            }
            catch (Exception e)
            {
                Exception inner = e.InnerException ?? e;
                MelonLogger.Warning("Mods screen unavailable: " + inner.GetType().Name + ": " + inner.Message);
            }
            // Separate, so the Misc row still works if a toolkit update changes the Settings screen.
            try
            {
                if (ToolkitUi.Ready) SettingsHook.Install(HarmonyInstance);
            }
            catch (Exception e)
            {
                Exception inner = e.InnerException ?? e;
                MelonLogger.Warning("Mods row in Settings unavailable (the Misc row still works): " + inner.GetType().Name + ": " + inner.Message);
            }
        }
    }
}
