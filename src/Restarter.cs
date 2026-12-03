using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using MelonLoader;
using ModHaacks.Engine;
using UnityEngine;

namespace ModHaacks
{
    // "Restart now" (John, 2026-12-03: players asked not to have to quit and start again by hand).
    //
    // Windows:
    //   1. Apply every switch that can be applied while the game runs (game files like globalgamemanagers; mod DLLs the
    //      game has loaded are in use and wait for step 3).
    //   2. Start a new copy of the game with "--modhaacks.waitpid=<this process>", then quit this one.
    //   3. The new copy's Loader waits until this process has closed, then finishes the switches before MelonLoader
    //      loads mods. Nothing is ever changed by both at once.
    // Under Wine (AYN Thor with DroidDeck and similar), a game that relaunches itself may not be picked up by the
    // launcher, so the button only quits ("Quit now to apply") and the player starts the game again.
    internal static class Restarter
    {
        public const string WaitArg = "--modhaacks.waitpid=";

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr GetModuleHandle(string name);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr module, string name);

        private static int wine = -1;

        // Wine's ntdll has wine_get_version; Windows' does not.
        public static bool UnderWine()
        {
            if (wine < 0)
            {
                try
                {
                    IntPtr ntdll = GetModuleHandle("ntdll.dll");
                    wine = ntdll != IntPtr.Zero && GetProcAddress(ntdll, "wine_get_version") != IntPtr.Zero ? 1 : 0;
                }
                catch (Exception)
                {
                    wine = 0;
                }
                MelonLogger.Msg("running under Wine: " + (wine == 1 ? "yes (restart button quits only)" : "no"));
            }
            return wine == 1;
        }

        private static void ApplyNow(string when)
        {
            EngineLog.Info = delegate (string s) { MelonLogger.Msg(s); };
            EngineLog.Warn = delegate (string s) { MelonLogger.Warning(s); };
            try
            {
                Applier.Apply(MelonUtils.GameDirectory, when);
            }
            catch (Exception e)
            {
                MelonLogger.Warning("applying before " + when + " stopped (the Loader finishes at the next start): " + e.Message);
            }
        }

        public static void RestartNow()
        {
            ApplyNow("restart");
            if (UnderWine())
            {
                MelonLogger.Msg("quitting to apply (Wine: start the game again yourself)");
                Application.Quit();
                return;
            }
            try
            {
                Process me = Process.GetCurrentProcess();
                string exe = me.MainModule.FileName;
                string args = "";
                string[] all = Environment.GetCommandLineArgs();
                for (int i = 1; i < all.Length; i++)
                {
                    if (all[i].StartsWith(WaitArg)) continue;
                    args += (args.Length > 0 ? " " : "") + Quote(all[i]);
                }
                args += (args.Length > 0 ? " " : "") + WaitArg + me.Id;
                ProcessStartInfo psi = new ProcessStartInfo(exe, args);
                psi.UseShellExecute = false;
                psi.WorkingDirectory = MelonUtils.GameDirectory;
                Process.Start(psi);
                MelonLogger.Msg("restarting: started " + exe + " " + args + "; quitting this copy");
            }
            catch (Exception e)
            {
                MelonLogger.Warning("could not start the game again (" + e.Message + "); quitting, please start it yourself");
            }
            Application.Quit();
        }

        private static string Quote(string a)
        {
            return a.IndexOf(' ') >= 0 && !a.StartsWith("\"") ? "\"" + a + "\"" : a;
        }
    }
}
