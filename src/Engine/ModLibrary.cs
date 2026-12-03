using System;
using System.Collections.Generic;
using System.IO;

namespace ModHaacks.Engine
{
    public enum ModStatus { Ready, NeedsSetup, Blocked, Empty }

    // One file a mod puts into the game folder.
    public class ModFile
    {
        public string Source;  // full path inside the mod's folder
        public string Target;  // relative path in the game folder
    }

    public class ModInfo
    {
        public string Id;          // the folder name inside ModHaacks
        public string Folder;      // full path of that folder
        public string Content;     // where the game-shaped files start (the folder itself, or a "DQ8MR" folder inside it)
        public string Name, Author, Version, Description, Nexus;
        public ModStatus Status;
        public string Problem;     // why it is Blocked
        public readonly List<ModFile> Files = new List<ModFile>();
        public readonly List<string> Loose = new List<string>(); // files (relative to Content) that need setup
        // Game files the mod edits in place instead of placing (mod.txt "changes = DQ8MR_Data/globalgamemanagers"), so
        // the conflict check can see them. Display Haacks edits globalgamemanagers this way (John, 2026-12-03).
        public readonly List<string> Changes = new List<string>();
    }

    // Reads ModHaacks/<mod>/ folders. A managed mod is a folder laid out like the game folder, for example
    //   ModHaacks/Super High Tension Hair/DQ8MR_Data/assets/Data/chara/c001_high1.unity3d
    //   ModHaacks/Metal King Armour/DQ8MR/Mods/MetalKingArmor_v0.0.1.dll   (a "DQ8MR" wrapper folder is fine)
    // Friendly extras, so most downloads work as they come:
    //   - a DLL at the top of the mod folder goes into Mods/ (Plugins/ if it is a MelonLoader plugin), and so do
    //     top-level folders next to it (a DLL's assets, like Title Language Pack's TitleLanguagePackAssets);
    //   - mod.txt (name, author, version, description, nexus = link) describes the mod; "changes = path, path" lists game
    //     files it edits in place (counted as its files when looking for conflicts, never placed); readme/license/.txt/.md files
    //     and pictures at the top are never installed.
    // Anything else at the top (a lone c001_high1.unity3d) makes the mod "Needs setup": Mod Haacks suggests where it
    // goes (see Suggest) and moves it into place inside the mod's folder once the player confirms.
    public static class ModLibrary
    {
        public const string InfoFile = "mod.txt";

        public static List<ModInfo> Scan(string game)
        {
            List<ModInfo> mods = new List<ModInfo>();
            string root = GamePaths.Root(game);
            if (!Directory.Exists(root)) return mods;
            string[] dirs = Directory.GetDirectories(root);
            Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
            foreach (string dir in dirs)
            {
                string id = Path.GetFileName(dir);
                if (Reserved(id)) continue;
                mods.Add(Read(dir));
            }
            return mods;
        }

        // ModHaacks' own folders, and anything starting with "_" or "." (so a player can park a mod there).
        public static bool Reserved(string id)
        {
            return GamePaths.Compare.Equals(id, GamePaths.OriginalsName) || id.StartsWith("_") || id.StartsWith(".");
        }

        public static ModInfo Read(string dir)
        {
            ModInfo m = new ModInfo();
            m.Id = Path.GetFileName(dir);
            m.Folder = dir;
            m.Name = m.Id;
            ReadInfo(m, Path.Combine(dir, InfoFile));
            m.Content = Unwrap(dir);
            if (m.Content != dir) ReadInfo(m, Path.Combine(m.Content, InfoFile));

            // A loose DLL goes to Mods, or to Plugins if it is a MelonLoader plugin (DllKind). Folders next to loose DLLs
            // go with them (to Plugins only when every loose DLL is a plugin).
            bool looseDll = false;
            bool allPlugins = true;
            string game = Path.GetDirectoryName(Path.GetDirectoryName(dir));
            Dictionary<string, string> dllRoot = new Dictionary<string, string>(GamePaths.Compare);
            foreach (string f in Directory.GetFiles(m.Content))
            {
                if (!Path.GetExtension(f).Equals(".dll", StringComparison.OrdinalIgnoreCase)) continue;
                looseDll = true;
                bool plugin = DllKind.Of(game, f) == MelonKind.Plugin;
                if (!plugin) allPlugins = false;
                dllRoot[f] = plugin ? "Plugins/" : "Mods/";
            }
            string folderRoot = looseDll && allPlugins ? "Plugins/" : "Mods/";
            foreach (string f in Directory.GetFiles(m.Content))
            {
                string name = Path.GetFileName(f);
                if (Meta(name)) continue;
                if (dllRoot.ContainsKey(f)) Add(m, f, dllRoot[f] + name);
                else m.Loose.Add(name);
            }
            foreach (string sub in Directory.GetDirectories(m.Content))
            {
                string top = Path.GetFileName(sub);
                string known = GamePaths.KnownRoot(top);
                foreach (string f in AllFiles(sub))
                {
                    string rel = GamePaths.Rel(m.Content, f);
                    if (known != null) Add(m, f, known + rel.Substring(top.Length));
                    else if (looseDll) Add(m, f, folderRoot + rel);
                    else m.Loose.Add(rel);
                }
            }

            if (m.Problem != null) m.Status = ModStatus.Blocked;
            else if (m.Loose.Count > 0) m.Status = ModStatus.NeedsSetup;
            else if (m.Files.Count == 0) m.Status = ModStatus.Empty;
            else m.Status = ModStatus.Ready;
            return m;
        }

        private static void Add(ModInfo m, string source, string target)
        {
            string reason;
            if (!GamePaths.Allowed(target, out reason))
            {
                if (m.Problem == null) m.Problem = target + ": " + reason;
                return;
            }
            foreach (ModFile f in m.Files)
            {
                if (GamePaths.Compare.Equals(f.Target, target))
                {
                    if (m.Problem == null) m.Problem = target + ": the mod has two files for it";
                    return;
                }
            }
            m.Files.Add(new ModFile { Source = source, Target = target });
        }

        // A download that keeps everything inside one "DQ8MR" folder (Metal King Armour does) starts there.
        private static string Unwrap(string dir)
        {
            string[] subs = Directory.GetDirectories(dir);
            if (subs.Length != 1 || !GamePaths.Compare.Equals(Path.GetFileName(subs[0]), "DQ8MR")) return dir;
            foreach (string f in Directory.GetFiles(dir))
            {
                if (!Meta(Path.GetFileName(f))) return dir;
            }
            return subs[0];
        }

        // Files at the top of a mod folder that describe it and are never installed.
        public static bool Meta(string name)
        {
            string lower = name.ToLowerInvariant();
            string ext = Path.GetExtension(lower);
            return lower == InfoFile || lower.StartsWith("readme") || lower.StartsWith("license") || lower.StartsWith("licence")
                || ext == ".txt" || ext == ".md" || ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".gif" || ext == ".webp"
                || ext == ".url" || lower.EndsWith(SafeFiles.TempSuffix);
        }

        // "changes = DQ8MR_Data/globalgamemanagers, ..." (commas or semicolons; either slash). Unsafe paths are skipped.
        private static void AddChanges(ModInfo m, string value)
        {
            foreach (string part in value.Split(',', ';'))
            {
                string rel = part.Trim().Replace('\\', '/').Trim('/');
                if (rel.Length == 0 || rel.Contains(":") || ("/" + rel + "/").Contains("/../")) continue;
                bool known = false;
                foreach (string c in m.Changes) if (GamePaths.Compare.Equals(c, rel)) known = true;
                if (!known) m.Changes.Add(rel);
            }
        }

        private static void ReadInfo(ModInfo m, string path)
        {
            if (!File.Exists(path)) return;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (line.StartsWith("#") || eq <= 0) continue;
                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string value = line.Substring(eq + 1).Trim();
                if (value.Length == 0) continue;
                if (key == "name") m.Name = value;
                else if (key == "author") m.Author = value;
                else if (key == "version") m.Version = value;
                else if (key == "description") m.Description = value;
                else if (key == "nexus") m.Nexus = value;
                else if (key == "changes") AddChanges(m, value);
            }
        }

        public static List<string> AllFiles(string dir)
        {
            List<string> all = new List<string>();
            Stack<string> todo = new Stack<string>();
            todo.Push(dir);
            while (todo.Count > 0)
            {
                string d = todo.Pop();
                foreach (string f in Directory.GetFiles(d))
                {
                    if (!f.EndsWith(SafeFiles.TempSuffix, StringComparison.OrdinalIgnoreCase)) all.Add(f);
                }
                foreach (string s in Directory.GetDirectories(d)) todo.Push(s);
            }
            all.Sort(StringComparer.OrdinalIgnoreCase);
            return all;
        }

        // ---- Needs setup ----

        // Folders (relative to the game folder) that already hold a file with this name, so a lone
        // "c001_high1.unity3d" can be offered "DQ8MR_Data/assets/Data/chara". Only allowed places are searched.
        public static List<string> Suggest(string game, string fileName)
        {
            List<string> found = new List<string>();
            foreach (string top in new[] { "DQ8MR_Data", "Mods", "Plugins", "UserData", "UserLibs" })
            {
                string dir = Path.Combine(game, top);
                if (!Directory.Exists(dir)) continue;
                foreach (string f in AllFiles(dir))
                {
                    if (!GamePaths.Compare.Equals(Path.GetFileName(f), fileName)) continue;
                    string rel = GamePaths.Rel(game, f);
                    string reason;
                    if (!GamePaths.Allowed(rel, out reason)) continue;
                    found.Add(rel.Substring(0, rel.Length - fileName.Length).TrimEnd('/'));
                }
            }
            return found;
        }

        // Moves one loose file (relative to the mod's content folder) to targetDir (relative to the game folder) inside
        // the mod's own folder, so from then on the mod is laid out like the game. Only the mod's folder changes.
        public static string PlaceLoose(ModInfo m, string loose, string targetDir)
        {
            string name = Path.GetFileName(loose.Replace('/', Path.DirectorySeparatorChar));
            string target = targetDir.TrimEnd('/') + "/" + name;
            string reason;
            if (!GamePaths.Allowed(target, out reason)) return target + ": " + reason;
            string src = GamePaths.Full(m.Content, loose);
            string dst = GamePaths.Full(m.Content, target);
            if (File.Exists(dst)) return "the mod already has " + target;
            string h = SafeFiles.Hash(src);
            SafeFiles.MoveChecked(src, dst, h);
            SafeFiles.PruneEmpty(Path.GetDirectoryName(src), m.Content);
            EngineLog.Info("setup: " + m.Id + ": moved " + loose + " to " + target + " inside the mod's folder");
            return null;
        }
    }
}
