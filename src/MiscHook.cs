using System;
using System.Reflection;
using MelonLoader;

namespace ModHaacks
{
    // Adds a "Mods" row to the toolkit's in-game Misc menu, just above "Return to Title Screen".
    // The toolkit rebuilds that list each time the Misc menu opens (MiscScreen.Enter -> BuildOptions), so the row is
    // inserted again after every rebuild. Same pattern as the DQ8MR Save Manager's row.
    internal static class MiscHook
    {
        public const string RowLabel = "Mods";
        private static ModsScreen screen;
        private static bool loggedAdd;

        // Kept apart from the main mod class: if a toolkit update ever breaks the screen type, only this fails.
        public static void Install(HarmonyLib.Harmony harmony)
        {
            string problem;
            if (!ToolkitUi.Init(out problem))
            {
                MelonLogger.Warning("Mods screen unavailable: the Masterpiece Reborn toolkit changed (" + problem + ")");
                return;
            }
            screen = new ModsScreen();
            Type misc = GameApi.Find("DQ8MR.Mods.Toolkit.MiscScreen");
            MethodInfo build = misc.GetMethod("BuildOptions", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            harmony.Patch(build, null, new HarmonyLib.HarmonyMethod(typeof(MiscHook).GetMethod("AfterBuildOptions", BindingFlags.Static | BindingFlags.NonPublic)));
            MelonLogger.Msg("hooked MiscScreen.BuildOptions (Mods row in the Misc menu)");
        }

        private static void AfterBuildOptions(object __instance)
        {
            try
            {
                bool added = ToolkitUi.AddMiscRow(__instance, ToolkitUi.Loc(RowLabel), screen);
                if (!loggedAdd) MelonLogger.Msg(added ? "added Mods to the Misc menu" : "the Misc menu already has a Mods row; left it alone");
                loggedAdd = true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning("could not add Mods to the Misc menu: " + e.Message);
            }
        }
    }
}
