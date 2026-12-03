using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;
using ModHaacks.Engine;

namespace ModHaacks
{
    // Live switching of costume and model mods (experiment, John 2026-12-03: "change the hero to his DQ4 costume and
    // see it change after leaving the mod menu").
    //
    // A mod counts as live if every file it changes is a character file (DQ8MR_Data/assets/Data/chara/...). When the
    // Mods screen closes, those mods are switched at once (same verified backups as always), and the party is rebuilt
    // with the toolkit's own PartyModels.StartReload(slot): the request its Equip screen makes when you change someone's
    // look. It re-reads the character files from disk, dresses, re-attaches weapons and puts each member back where
    // they stood; the toolkit's PartyModelsDriver works through the queue behind its own field-load gate, and a reload
    // that fails is caught and logged by the toolkit.
    //
    // At the title screen there is no party yet: the files are swapped and show up when a save is loaded.
    // Everything else (mod DLLs, globalgamemanagers) still waits for the next start: a loaded DLL can't be unloaded,
    // and globalgamemanagers is read once before any mod runs.
    internal static class LiveSwitch
    {
        private const string CharaDir = "DQ8MR_Data/assets/Data/chara/";
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

        public static bool Live(ModInfo m)
        {
            if (m == null || m.Files.Count == 0) return false;
            foreach (ModFile f in m.Files)
            {
                if (!f.Target.StartsWith(CharaDir, StringComparison.OrdinalIgnoreCase)) return false;
            }
            return true;
        }

        // Called when the Mods screen closes. Returns a short note for the log.
        public static void OnClosed(List<ModInfo> mods, ModState state)
        {
            try
            {
                List<string> waiting = new List<string>();
                foreach (ModInfo m in mods)
                {
                    if (m.Status == ModStatus.Ready && Live(m) && state.Wants(m.Id) != state.IsApplied(m)) waiting.Add(m.Id);
                }
                if (waiting.Count == 0) return;
                MelonLogger.Msg("live switch: " + string.Join(", ", waiting.ToArray()));
                EngineLog.Info = delegate (string s) { MelonLogger.Msg(s); };
                EngineLog.Warn = delegate (string s) { MelonLogger.Warning(s); };
                Applier.Result r = Applier.Apply(MelonUtils.GameDirectory, "live", Live);
                if (r.Pending > 0) MelonLogger.Warning("live switch: some character files were in use; they switch at the next start");
                if (r.Placed + r.Removed == 0) return;
                if (!InField())
                {
                    MelonLogger.Msg("live switch: no party on screen (title screen?); the new look shows when a save is loaded");
                    return;
                }
                Reload();
            }
            catch (Exception e)
            {
                MelonLogger.Warning("live switch stopped (the change applies at the next start instead): " + (e.InnerException ?? e).Message);
            }
        }

        private static bool InField()
        {
            Type main = GameApi.Find("dq_main");
            MethodInfo get = main != null ? main.GetMethod("GetActiveScene", All, null, Type.EmptyTypes, null) : null;
            if (get == null) return false;
            try { return get.Invoke(null, null) != null; } catch (Exception) { return false; }
        }

        private static void Reload()
        {
            Type party = GameApi.Find("DQ8MR.Mods.Toolkit.PartyModels");
            MethodInfo start = party != null ? party.GetMethod("StartReload", All, null, new[] { typeof(int) }, null) : null;
            if (start == null)
            {
                MelonLogger.Warning("live switch: the toolkit's PartyModels.StartReload is missing; the new look shows after the next area change or start");
                return;
            }
            for (int slot = 0; slot < 4; slot++)
            {
                try
                {
                    start.Invoke(null, new object[] { slot });
                }
                catch (Exception e)
                {
                    MelonLogger.Warning("live switch: reload of party slot " + slot + " refused: " + (e.InnerException ?? e).Message);
                }
            }
            MelonLogger.Msg("live switch: asked the toolkit to rebuild party slots 0-3 (its log says \"party models: slot N rebuilt\")");
        }
    }
}
