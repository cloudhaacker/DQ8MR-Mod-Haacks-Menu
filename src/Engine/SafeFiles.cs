using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ModHaacks.Engine
{
    // Every change Mod Haacks makes to the game folder goes through here. Same rules as the DQ8MR Save Manager:
    // - copies are written to a temporary ".mhtmp" file, read back and compared with the source, and only then renamed;
    //   an interrupted copy leaves at most a ".mhtmp" file, never a half-written game file;
    // - a game file is only replaced after a verified backup of it exists;
    // - nothing is erased unless an identical copy is known to exist elsewhere.
    public static class SafeFiles
    {
        public const string TempSuffix = ".mhtmp";
        public const string HoldSuffix = ".mhold";

        public static string Hash(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                byte[] h = sha.ComputeHash(fs);
                StringBuilder sb = new StringBuilder(h.Length * 2);
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // Copies src to a new file dst (which must not exist), verified. Returns the hash.
        public static string CopyNew(string src, string dst)
        {
            if (File.Exists(dst)) throw new IOException("will not overwrite " + dst);
            string dir = Path.GetDirectoryName(dst);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string temp = dst + TempSuffix;
            if (File.Exists(temp)) File.Delete(temp); // only ever our own leftover from an interrupted copy
            string want = Hash(src);
            File.Copy(src, temp);
            string got = Hash(temp);
            if (got != want)
            {
                File.Delete(temp);
                throw new IOException("copy of " + src + " did not match (disk problem?)");
            }
            File.Move(temp, dst);
            return want;
        }

        // Replaces an existing file target with a verified copy of src. The caller must already have a verified backup
        // of target if it matters. The old file is first renamed to ".mhold" and only erased once the new one is in
        // place; if anything fails, it is put back. Throws if target is in use (a loaded DLL, an open asset).
        public static string Replace(string src, string target)
        {
            string temp = target + TempSuffix;
            string hold = target + HoldSuffix;
            if (File.Exists(temp)) File.Delete(temp);
            if (File.Exists(hold)) throw new IOException("a leftover " + hold + " exists; not touching " + target);
            string want = Hash(src);
            File.Copy(src, temp);
            if (Hash(temp) != want)
            {
                File.Delete(temp);
                throw new IOException("copy of " + src + " did not match (disk problem?)");
            }
            try
            {
                File.Move(target, hold);
            }
            catch (Exception)
            {
                File.Delete(temp);
                throw;
            }
            try
            {
                File.Move(temp, target);
            }
            catch (Exception)
            {
                File.Move(hold, target);
                if (File.Exists(temp)) File.Delete(temp);
                throw;
            }
            File.Delete(hold);
            return want;
        }

        // Moves src to dst (dst must not exist) and checks the moved file still has the expected hash.
        public static void MoveChecked(string src, string dst, string expectHash)
        {
            if (File.Exists(dst)) throw new IOException("will not overwrite " + dst);
            string dir = Path.GetDirectoryName(dst);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.Move(src, dst);
            if (expectHash != null && Hash(dst) != expectHash) throw new IOException(dst + " changed while moving");
        }

        // Removes empty folders from dir upwards, stopping at stop (never removed).
        public static void PruneEmpty(string dir, string stop)
        {
            string s = Path.GetFullPath(stop).TrimEnd(Path.DirectorySeparatorChar);
            string d = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar);
            while (d.Length > s.Length && d.StartsWith(s, StringComparison.OrdinalIgnoreCase) && Directory.Exists(d)
                && Directory.GetFileSystemEntries(d).Length == 0)
            {
                Directory.Delete(d);
                d = Path.GetDirectoryName(d);
            }
        }

        public static string Stamp() { return DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"); }
    }
}
