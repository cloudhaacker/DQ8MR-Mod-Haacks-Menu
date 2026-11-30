using System;
using System.Collections.Generic;
using System.Reflection;
using MelonLoader;

namespace ModHaacks
{
    // The public door for other mods (the DQ8MR Save Manager, DualScreenBridge, anyone's) to put their own page on the
    // Mods screen. A mod never needs Mod Haacks to load: it looks for this class by name and, if it isn't there, keeps
    // its own Misc row as before. See docs/joining-the-mods-screen.md for the snippet.
    //
    //   Type api = <find "ModHaacks.ModsMenu" in AppDomain.CurrentDomain.GetAssemblies()>;
    //   if (api != null) api.GetMethod("Register").Invoke(null, new object[] { "DQ8MR Save Manager", "Save manager", myScreen });
    //
    // owner  = the mod's MelonInfo name, so its plain information row is replaced by its page row
    // label  = the row's text
    // screen = an object implementing the toolkit's ISubScreen (Enter, Tick, Draw), like a Misc-menu page
    //
    // Mod Haacks calls the page through reflection, so neither side needs a compile-time reference to the other, and
    // a page that throws is closed and logged without disturbing the Mods screen.
    public static class ModsMenu
    {
        // Raised only if Register's meaning ever changes; mods can check it.
        public const int ApiVersion = 1;

        internal class Page
        {
            public string Owner;
            public string Label;
            public object Screen;
            public MethodInfo Enter, Tick, Draw;
        }

        internal static readonly List<Page> Pages = new List<Page>();

        // Where Register writes its log lines (MelonLoader's log in the game; swapped by the offline tests, which run
        // without MelonLoader's native logger).
        internal static Action<string> Info = delegate (string s) { MelonLogger.Msg(s); };
        internal static Action<string> Warn = delegate (string s) { MelonLogger.Warning(s); };

        // Adds (or replaces, for the same owner and label) a page row. Returns false, with a log line, if the screen
        // object isn't an ISubScreen. Safe to call at any time, also before Mod Haacks itself has started.
        public static bool Register(string owner, string label, object screen)
        {
            try
            {
                if (string.IsNullOrEmpty(label) || screen == null)
                {
                    Warn("ModsMenu.Register from " + owner + ": label and screen are needed");
                    return false;
                }
                Type iface = null;
                foreach (Type t in screen.GetType().GetInterfaces())
                {
                    if (t.FullName == "DQ8MR.Mods.Toolkit.ISubScreen") iface = t;
                }
                if (iface == null)
                {
                    Warn("ModsMenu.Register from " + owner + ": " + screen.GetType().FullName + " is not a toolkit ISubScreen");
                    return false;
                }
                Page p = new Page { Owner = owner ?? "", Label = label, Screen = screen };
                p.Enter = iface.GetMethod("Enter");
                p.Tick = iface.GetMethod("Tick");
                p.Draw = iface.GetMethod("Draw");
                if (p.Enter == null || p.Tick == null || p.Draw == null)
                {
                    Warn("ModsMenu.Register from " + owner + ": ISubScreen has changed shape");
                    return false;
                }
                lock (Pages)
                {
                    Pages.RemoveAll(x => x.Owner == p.Owner && x.Label == p.Label);
                    Pages.Add(p);
                }
                Info("page registered by " + owner + ": \"" + label + "\" (" + screen.GetType().FullName + ")");
                return true;
            }
            catch (Exception e)
            {
                Warn("ModsMenu.Register from " + owner + " failed: " + e.Message);
                return false;
            }
        }

        // True if this owner has a page, so it can be left out of the information rows.
        internal static bool HasPage(string owner)
        {
            lock (Pages)
            {
                foreach (Page p in Pages)
                {
                    if (p.Owner == owner) return true;
                }
            }
            return false;
        }

        internal static List<Page> Snapshot()
        {
            lock (Pages) return new List<Page>(Pages);
        }
    }
}
