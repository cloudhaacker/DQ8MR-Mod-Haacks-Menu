using System;
using System.IO;

namespace ModHaacks.Engine
{
    // Paths inside the game folder are kept as "relative paths" with forward slashes, for example
    // "DQ8MR_Data/assets/Data/chara/c001_high1.unity3d", and compared without regard to letter case (Windows and Wine
    // both ignore case). They are only turned into real paths, with the system's separator, at the last moment.
    public static class GamePaths
    {
        public const string FolderName = "ModHaacks";      // next to DQ8MR.exe
        public const string OriginalsName = "originals";   // ModHaacks/originals/<relative path>
        public const string ReplacedName = "_replaced";    // originals made stale by a game update, kept just in case
        public const string RemovedName = "_removed";      // our copies of a mod whose folder disappeared while it was on
        public static readonly StringComparer Compare = StringComparer.OrdinalIgnoreCase;

        // Where a managed mod may put files. Everything else in the game folder is off limits.
        private static readonly string[] AllowedRoots = { "Mods/", "Plugins/", "UserData/", "UserLibs/", "DQ8MR_Data/" };
        // Never touched, even inside an allowed root: the game's code (the port updates it and keeps its own
        // backups), and Mod Haacks itself.
        private static readonly string[] Protected = { "DQ8MR_Data/Managed/", "DQ8MR_Data/Plugins/", "Mods/ModHaacks", "Plugins/ModHaacks" };

        public static string Root(string game) { return Path.Combine(game, FolderName); }
        public static string Originals(string game) { return Path.Combine(Root(game), OriginalsName); }

        public static string Full(string baseDir, string rel)
        {
            string p = baseDir;
            foreach (string part in rel.Split('/')) p = Path.Combine(p, part);
            return p;
        }

        public static string Rel(string baseDir, string full)
        {
            string b = Path.GetFullPath(baseDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string f = Path.GetFullPath(full);
            if (!f.StartsWith(b + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException(full + " is not inside " + baseDir);
            return f.Substring(b.Length + 1).Replace('\\', '/');
        }

        // True if a mod may place a file at this relative path. reason says why not.
        public static bool Allowed(string rel, out string reason)
        {
            reason = null;
            if (rel.Length == 0 || rel.StartsWith("/") || rel.Contains(":") || ("/" + rel + "/").Contains("/../") || ("/" + rel + "/").Contains("/./"))
            {
                reason = "unsafe path";
                return false;
            }
            foreach (string p in Protected)
            {
                if (rel.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                {
                    reason = "protected (" + p.TrimEnd('/') + ")";
                    return false;
                }
            }
            foreach (string a in AllowedRoots)
            {
                if (rel.StartsWith(a, StringComparison.OrdinalIgnoreCase)) return true;
            }
            reason = "outside Mods, Plugins, UserData, UserLibs and DQ8MR_Data";
            return false;
        }

        // A known top-level folder of the game ("Mods", "DQ8MR_Data", ...), matched without case. Returns the game's
        // own spelling, or null.
        public static string KnownRoot(string folder)
        {
            foreach (string a in AllowedRoots)
            {
                string name = a.TrimEnd('/');
                if (Compare.Equals(name, folder)) return name;
            }
            return null;
        }
    }
}
