using System;
using MelonLoader;
using ModHaacks.Engine;

[assembly: MelonInfo(typeof(ModHaacks.Loader.ModHaacksLoader), "Mod Haacks Loader", ModHaacks.Loader.ModHaacksLoader.Version, "cloudhaacker (ideas, design, testing) and Claude (code)")]

namespace ModHaacks.Loader
{
    // The early part of Mod Haacks. It lives in the game's Plugins folder, so MelonLoader starts it before any mod.
    // It never touches the game's code or Unity: it only makes the game folder match what the player switched on in
    // the Mods screen, using the engine in src/Engine.
    //   - OnPreModsLoaded: MelonLoader fires this right before it loads the Mods folder (MelonLoader.Core.Start), so
    //     mod DLLs can be added or removed before they are in use, and game files before the game reads them.
    //   - OnApplicationQuit: once more as the game closes, for files Unity reads before any mod can run (the Disable
    //     Unity Launcher mod's globalgamemanagers), so they take effect on the very next start. Files still in use then
    //     (loaded mod DLLs) simply wait for the next start.
    public class ModHaacksLoader : MelonPlugin
    {
        public const string Version = "0.2.0";

        public override void OnPreModsLoaded()
        {
            Run("start");
        }

        public override void OnApplicationQuit()
        {
            Run("exit");
        }

        private static void Run(string when)
        {
            EngineLog.Info = delegate (string s) { MelonLogger.Msg(s); };
            EngineLog.Warn = delegate (string s) { MelonLogger.Warning(s); };
            try
            {
                if (when == "start") MelonLogger.Msg("Mod Haacks Loader " + Version + ", game folder " + MelonUtils.GameDirectory);
                Applier.Apply(MelonUtils.GameDirectory, when);
            }
            catch (Exception e)
            {
                // Every file step is safe on its own (state saved after each), so stopping here leaves nothing half done.
                MelonLogger.Error("Mod Haacks could not finish switching mods (" + when + "): " + e);
            }
        }
    }
}
