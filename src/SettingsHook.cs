using System;
using System.Collections;
using System.Reflection;
using MelonLoader;

namespace ModHaacks
{
    // A "Mods" row on the first page of the toolkit's Settings screen, between Controls and Done, opening the Mods
    // screen. The title menu's own Settings row opens this same screen, so players reach Mods from the title screen
    // without loading a save (John, 2026-12-01: most mod changes need a restart anyway). It shows under Misc > Settings
    // in the game too.
    //
    // Why Settings and not a fifth title-menu row: TitleMenu has its row count (4) built into its cursor code, so a new
    // row there would mean rewriting the port's title menu. Settings builds its pages from a list of rows instead.
    //
    // How (toolkit build 2026-11-20): Settings pages are lists of Entry(row, option); the root page is VideoPage,
    // AudioPage, GameplayPage, InterfacePage, ControlsPage, Done (SettingsScreen.SetPage). Mod Haacks adds an entry
    // with its own row number and answers for it where the toolkit would: Name (the label), Value (">", like the
    // other page rows), Activate (opens the Mods screen), Change (left/right do nothing). While the Mods screen is
    // open, Settings' Tick and Draw hand over to it; its Back returns to Settings.
    internal static class SettingsHook
    {
        private const int ModsRow = 900;    // not one of the toolkit's Row values (0-17)
        private const int RootPage = 0;     // SettingsScreen.Page.Root
        private const int DoneRow = 16;     // SettingsScreen.Row.Done
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private static FieldInfo rowsField, entryRow, inputField;
        private static ConstructorInfo entryCtor;
        private static MethodInfo navReset;
        private static object host;          // the Settings screen the Mods screen was opened from
        private static ModsScreen child;
        private static bool loggedAdd;
        internal static Action<string> Log = delegate (string s) { MelonLogger.Msg(s); }; // swapped by offline tests

        public static void Install(HarmonyLib.Harmony harmony)
        {
            Type settings = GameApi.Find("DQ8MR.Mods.Toolkit.SettingsScreen");
            Type entry = GameApi.Find("DQ8MR.Mods.Toolkit.SettingsScreen+Entry");
            if (settings == null || entry == null) throw new Exception("SettingsScreen or its Entry is missing");
            rowsField = settings.GetField("_rows", All);
            inputField = settings.GetField("_input", All);
            entryRow = entry.GetField("Row", All);
            entryCtor = entry.GetConstructor(All, null, new[] { typeof(int), typeof(int) }, null);
            Type nav = GameApi.Find("DQ8MR.Mods.Toolkit.NavInput");
            navReset = nav != null ? nav.GetMethod("Reset", All, null, Type.EmptyTypes, null) : null;
            if (rowsField == null || entryRow == null || entryCtor == null) throw new Exception("SettingsScreen rows changed shape");

            Patch(harmony, settings, "SetPage", null, "AfterSetPage");
            Patch(harmony, settings, "Name", "BeforeName", null);
            Patch(harmony, settings, "Value", "BeforeValue", null);
            Patch(harmony, settings, "Activate", "BeforeActivate", null);
            Patch(harmony, settings, "Change", "BeforeChange", null);
            Patch(harmony, settings, "Tick", "BeforeTick", null);
            Patch(harmony, settings, "Draw", "BeforeDraw", null);
            Log("hooked SettingsScreen (Mods row on the Settings page, also reachable from the title screen)");
        }

        private static void Patch(HarmonyLib.Harmony harmony, Type t, string method, string prefix, string postfix)
        {
            MethodInfo target = null;
            foreach (MethodInfo m in t.GetMethods(All))
            {
                if (m.Name == method && m.DeclaringType == t) target = m;
            }
            if (target == null) throw new Exception("SettingsScreen." + method + " missing");
            HarmonyLib.HarmonyMethod pre = prefix == null ? null : new HarmonyLib.HarmonyMethod(typeof(SettingsHook).GetMethod(prefix, All));
            HarmonyLib.HarmonyMethod post = postfix == null ? null : new HarmonyLib.HarmonyMethod(typeof(SettingsHook).GetMethod(postfix, All));
            harmony.Patch(target, pre, post);
        }

        private static int RowOf(object instance, int index)
        {
            IList rows = (IList)rowsField.GetValue(instance);
            if (index < 0 || index >= rows.Count) return -1;
            return (int)entryRow.GetValue(rows[index]);
        }

        // Root page built: put Mods just above Done.
        private static void AfterSetPage(object __instance, object[] __args)
        {
            try
            {
                if (Convert.ToInt32(__args[0]) != RootPage) return;
                IList rows = (IList)rowsField.GetValue(__instance);
                int at = rows.Count;
                for (int i = 0; i < rows.Count; i++)
                {
                    int r = (int)entryRow.GetValue(rows[i]);
                    if (r == ModsRow) return;
                    if (r == DoneRow) at = i;
                }
                rows.Insert(at, entryCtor.Invoke(new object[] { ModsRow, -1 }));
                if (!loggedAdd) Log("added Mods to the Settings page");
                loggedAdd = true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning("could not add Mods to the Settings page: " + e.Message);
            }
        }

        private static bool BeforeName(object[] __args, ref string __result)
        {
            if (Convert.ToInt32(__args[0]) != ModsRow) return true;
            __result = ToolkitUi.Loc(MiscHook.RowLabel);
            return false;
        }

        private static bool BeforeValue(object[] __args, ref string __result)
        {
            if (Convert.ToInt32(__args[0]) != ModsRow) return true;
            __result = ">";
            return false;
        }

        private static bool BeforeChange(object __instance, object[] __args)
        {
            return RowOf(__instance, (int)__args[0]) != ModsRow;
        }

        private static bool BeforeActivate(object __instance, object[] __args, ref bool __result)
        {
            if (RowOf(__instance, (int)__args[0]) != ModsRow) return true;
            try
            {
                if (child == null) child = new ModsScreen();
                host = __instance;
                child.Enter();
                MelonLogger.Msg("Mods screen opened from Settings");
            }
            catch (Exception e)
            {
                MelonLogger.Warning("could not open the Mods screen from Settings: " + e.Message);
                host = null;
            }
            __result = true; // Settings stays open underneath
            return false;
        }

        private static bool BeforeTick(object __instance, ref bool __result)
        {
            if (host == null || __instance != host) return true;
            bool keep;
            try
            {
                keep = child.Tick();
            }
            catch (Exception e)
            {
                MelonLogger.Warning("Mods screen failed inside Settings, closing it: " + e.Message);
                keep = false;
            }
            if (!keep)
            {
                host = null;
                // The Back that closed the Mods screen must not also close Settings.
                try { if (inputField != null && navReset != null) navReset.Invoke(inputField.GetValue(__instance), null); } catch (Exception) { }
                MelonLogger.Msg("back to Settings");
            }
            __result = true;
            return false;
        }

        private static bool BeforeDraw(object __instance, object[] __args)
        {
            if (host == null || __instance != host) return true;
            child.DrawOn(__args[0]);
            return false;
        }
    }
}
