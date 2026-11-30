using System;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(ModHaacks.ModHaacksMod), "Mod Haacks", ModHaacks.ModHaacksMod.Version, "cloudhaacker (ideas, design, testing) and Claude (code)")]

namespace ModHaacks
{
    // Mod Haacks: one "Mods" place in Dragon Quest VIII: Masterpiece Reborn's Misc menu.
    // Release 0.1.0 adds the Misc row and the Mod Haacks screen in the game's Settings style. It lists what MelonLoader
    // loaded, read-only. Nothing on disk is touched yet; switching mods on and off comes in later releases.
    public class ModHaacksMod : MelonMod
    {
        public const string Version = "0.1.0";

        // Late initialize runs once Unity and the game's own code are ready (the Save Manager starts here too).
        public override void OnLateInitializeMelon()
        {
            MelonLogger.Msg("Mod Haacks " + Version + " (read-only in this version: no files are moved or changed)");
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
        }
    }
}
