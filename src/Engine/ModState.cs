using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ModHaacks.Engine
{
    public class Placement
    {
        public string Mod;
        public string Target; // relative path in the game folder
        public string Hash;   // of the copy we placed
    }

    // ModHaacks/state.txt: what the player switched on, which game files Mod Haacks placed (with the hash of each copy,
    // so a later change by someone else is noticed), and which original game files it keeps in ModHaacks/originals.
    // Plain text, one fact per line, tab separated, so it can be read in a bug report:
    //   want      <mod>  on|off
    //   placed    <mod>  <relative path>  <sha256>
    //   original  <relative path>  <sha256>
    // Saved after every single change (written to state.txt.mhtmp, the old one kept as state.txt.bak), so a crash or a
    // power cut never leaves Mod Haacks unsure what it did.
    public class ModState
    {
        public const string FileName = "state.txt";
        public readonly Dictionary<string, bool> Want = new Dictionary<string, bool>(GamePaths.Compare);
        public readonly List<Placement> Placed = new List<Placement>();
        public readonly Dictionary<string, string> Originals = new Dictionary<string, string>(GamePaths.Compare);
        private string _path;

        public static ModState Load(string game)
        {
            ModState s = new ModState();
            s._path = Path.Combine(GamePaths.Root(game), FileName);
            // The newest complete copy wins: state.txt, else a finished state.txt.mhtmp (cut off between the two renames
            // of a save), else state.txt.bak. Each ends with an "end" line, so a half-written file is never trusted.
            string[] lines = null;
            foreach (string candidate in new[] { s._path, s._path + SafeFiles.TempSuffix, s._path + ".bak" })
            {
                if (!File.Exists(candidate)) continue;
                string[] l = File.ReadAllLines(candidate);
                if (l.Length == 0 || l[l.Length - 1] != "end")
                {
                    EngineLog.Warn(Path.GetFileName(candidate) + " is incomplete; not using it");
                    continue;
                }
                if (candidate != s._path) EngineLog.Warn("state.txt missing or incomplete, using " + Path.GetFileName(candidate));
                lines = l;
                break;
            }
            if (lines == null) return s;
            foreach (string line in lines)
            {
                string[] p = line.Split('\t');
                if (p.Length == 3 && p[0] == "want") s.Want[p[1]] = p[2] == "on";
                else if (p.Length == 4 && p[0] == "placed") s.Placed.Add(new Placement { Mod = p[1], Target = p[2], Hash = p[3] });
                else if (p.Length == 3 && p[0] == "original") s.Originals[p[1]] = p[2];
            }
            return s;
        }

        public bool Wants(string mod)
        {
            bool on;
            return Want.TryGetValue(mod, out on) && on;
        }

        public Placement PlacedAt(string target)
        {
            foreach (Placement p in Placed)
            {
                if (GamePaths.Compare.Equals(p.Target, target)) return p;
            }
            return null;
        }

        public List<Placement> PlacedBy(string mod)
        {
            List<Placement> list = new List<Placement>();
            foreach (Placement p in Placed)
            {
                if (GamePaths.Compare.Equals(p.Mod, mod)) list.Add(p);
            }
            return list;
        }

        public void Save()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("# Mod Haacks state, written ").Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append(". Mod Haacks keeps this up to date; please don't edit it.\n");
            List<string> ids = new List<string>(Want.Keys);
            ids.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string id in ids) sb.Append("want\t").Append(id).Append('\t').Append(Want[id] ? "on" : "off").Append('\n');
            foreach (Placement p in Placed) sb.Append("placed\t").Append(p.Mod).Append('\t').Append(p.Target).Append('\t').Append(p.Hash).Append('\n');
            foreach (KeyValuePair<string, string> o in Originals) sb.Append("original\t").Append(o.Key).Append('\t').Append(o.Value).Append('\n');
            sb.Append("end\n");
            string dir = Path.GetDirectoryName(_path);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string temp = _path + SafeFiles.TempSuffix;
            File.WriteAllText(temp, sb.ToString());
            if (File.Exists(_path))
            {
                if (File.Exists(_path + ".bak")) File.Delete(_path + ".bak");
                File.Move(_path, _path + ".bak");
            }
            File.Move(temp, _path);
        }

        // ---- switching (used by the Mods screen) ----

        // Every game file a mod touches: the files it places, and the ones it says in mod.txt it edits in place.
        public static List<string> Touches(ModInfo mod)
        {
            List<string> all = new List<string>();
            foreach (ModFile f in mod.Files) all.Add(f.Target);
            foreach (string c in mod.Changes) all.Add(c);
            return all;
        }

        private static bool Shares(List<string> a, List<string> b)
        {
            foreach (string x in a)
            {
                foreach (string y in b)
                {
                    if (GamePaths.Compare.Equals(x, y)) return true;
                }
            }
            return false;
        }

        // The name of a switched-on mod that already changes one of this mod's files, or null if it can be switched on.
        // Checked against what the player switched on, so it works before the restart too.
        public string ConflictFor(ModInfo mod, List<ModInfo> all)
        {
            List<string> mine = Touches(mod);
            foreach (ModInfo other in all)
            {
                if (other == mod || !Wants(other.Id)) continue;
                if (Shares(mine, Touches(other))) return other.Name;
            }
            // A file still placed by a mod that is switched off but not yet removed (until the next start) also counts.
            foreach (string t in mine)
            {
                Placement p = PlacedAt(t);
                if (p != null && !GamePaths.Compare.Equals(p.Mod, mod.Id) && Wants(p.Mod)) return NameOf(p.Mod, all);
            }
            return null;
        }

        // Every switched-on mod that changes one of this mod's files (the conflict pop-up offers to switch them off).
        public List<ModInfo> ConflictsFor(ModInfo mod, List<ModInfo> all)
        {
            List<ModInfo> found = new List<ModInfo>();
            List<string> mine = Touches(mod);
            foreach (ModInfo other in all)
            {
                if (other == mod || !Wants(other.Id)) continue;
                bool clash = Shares(mine, Touches(other));
                foreach (string t in mine)
                {
                    Placement p = PlacedAt(t);
                    if (p != null && GamePaths.Compare.Equals(p.Mod, other.Id)) clash = true;
                }
                if (clash) found.Add(other);
            }
            return found;
        }

        private static string NameOf(string id, List<ModInfo> all)
        {
            foreach (ModInfo m in all)
            {
                if (GamePaths.Compare.Equals(m.Id, id)) return m.Name;
            }
            return id;
        }

        // What the game folder holds for this mod right now: true if all its files are placed by Mod Haacks.
        public bool IsApplied(ModInfo mod)
        {
            if (mod.Files.Count == 0) return false;
            foreach (ModFile f in mod.Files)
            {
                Placement p = PlacedAt(f.Target);
                if (p == null || !GamePaths.Compare.Equals(p.Mod, mod.Id)) return false;
            }
            return true;
        }
    }
}
