using System;
using System.Collections.Generic;
using System.IO;

namespace ModHaacks.Engine
{
    // Makes the game folder match what the player switched on. Runs from the early-start plugin (before MelonLoader
    // loads mods, so no mod DLL is in use yet) and again when the game closes (for files Unity reads before any mod
    // runs, like DQ8MR_Data/globalgamemanagers). Running it twice in a row changes nothing the second time.
    //
    // Order of work:
    //   1. Check every file we placed is still our copy. If a game update (or anything else) replaced it, the new
    //      file becomes the original: the old kept original moves to originals/_replaced/<time>/ (never restored by
    //      mistake, never erased), and step 3 puts the mod's file back over the new one if the mod is still on.
    //   2. Switch off: remove our copies and put each original back from ModHaacks/originals.
    //   3. Switch on: keep a verified copy of every game file a mod replaces, then put the mod's files in place.
    //      A mod is all-or-nothing: if one of its files can't be placed (in use, disk full), everything placed for it
    //      in this run is undone and it is tried again next time.
    // The state file is saved after every single file, so an interruption is always picked up correctly next time.
    public static class Applier
    {
        public class Result
        {
            public int Placed, Removed, Restored, Backed, Pending, Conflicts, Problems;
            public override string ToString()
            {
                return Placed + " placed, " + Removed + " removed, " + Restored + " originals restored, " + Backed + " originals kept, "
                    + Pending + " waiting (in use), " + Conflicts + " conflicts, " + Problems + " problems";
            }
        }

        public static Result Apply(string game, string when)
        {
            return Apply(game, when, null);
        }

        // only: when given, just the mods it accepts are switched on or off (the Mods screen's live switch of
        // character files); everything else is left for the next start.
        public static Result Apply(string game, string when, Predicate<ModInfo> only)
        {
            Result r = new Result();
            if (!Directory.Exists(GamePaths.Root(game)))
            {
                EngineLog.Info("apply (" + when + "): no ModHaacks folder, nothing to do");
                return r;
            }
            List<ModInfo> mods = ModLibrary.Scan(game);
            ModState s = ModState.Load(game);
            EngineLog.Info("apply (" + when + "): " + mods.Count + " mods in " + GamePaths.Root(game));

            Recover(game, s, mods);
            CheckPlaced(game, s, r);
            Dictionary<string, ModInfo> byId = new Dictionary<string, ModInfo>(GamePaths.Compare);
            foreach (ModInfo m in mods) byId[m.Id] = m;

            // 2. switch off
            List<string> placedMods = new List<string>();
            foreach (Placement p in s.Placed)
            {
                if (!placedMods.Contains(p.Mod)) placedMods.Add(p.Mod);
            }
            foreach (string id in placedMods)
            {
                ModInfo m;
                byId.TryGetValue(id, out m);
                if (only != null && (m == null || !only(m))) continue;
                bool keep = m != null && s.Wants(id) && m.Status == ModStatus.Ready;
                foreach (Placement p in s.PlacedBy(id))
                {
                    bool stillPart = m != null && FileFor(m, p.Target) != null;
                    if (keep && stillPart) continue;
                    try
                    {
                        Remove(game, s, p, m == null || !stillPart, r);
                    }
                    catch (Exception e)
                    {
                        r.Pending++;
                        EngineLog.Warn("could not remove " + p.Target + " of " + id + " now (" + e.Message + "); will try again");
                    }
                }
            }

            // 3. switch on
            foreach (ModInfo m in mods)
            {
                if (!s.Wants(m.Id)) continue;
                if (only != null && !only(m)) continue;
                if (m.Status != ModStatus.Ready)
                {
                    EngineLog.Warn(m.Id + " is switched on but " + Describe(m) + "; leaving it off");
                    r.Problems++;
                    continue;
                }
                Place(game, s, m, r);
            }
            CleanTemps(game);
            EngineLog.Info("apply (" + when + ") done: " + r);
            // Tells a player who switched everything off when it is safe to delete Mod Haacks.
            bool anyOn = false;
            foreach (KeyValuePair<string, bool> w in s.Want) anyOn |= w.Value;
            if (!anyOn && s.Placed.Count == 0 && s.Originals.Count == 0 && s.Want.Count > 0)
                EngineLog.Info("no mods are switched on and the game folder holds no mod files: Mod Haacks can be removed safely");
            return r;
        }

        private static string Describe(ModInfo m)
        {
            if (m.Status == ModStatus.Blocked) return "it is blocked (" + m.Problem + ")";
            if (m.Status == ModStatus.NeedsSetup) return "it needs setup (" + m.Loose.Count + " files not in place)";
            return "it has no files";
        }

        private static ModFile FileFor(ModInfo m, string target)
        {
            foreach (ModFile f in m.Files)
            {
                if (GamePaths.Compare.Equals(f.Target, target)) return f;
            }
            return null;
        }

        // 0. Safety net: an original in ModHaacks/originals that state.txt does not mention means the record was lost
        // (state.txt deleted or damaged). If the game file there is exactly one of a mod's files, the record is rebuilt,
        // so switching that mod off later still puts the original back.
        private static void Recover(string game, ModState s, List<ModInfo> mods)
        {
            string originals = GamePaths.Originals(game);
            if (!Directory.Exists(originals)) return;
            foreach (string kept in ModLibrary.AllFiles(originals))
            {
                string rel = GamePaths.Rel(originals, kept);
                if (s.Originals.ContainsKey(rel)) continue;
                string full = GamePaths.Full(game, rel);
                string h = File.Exists(full) ? SafeFiles.Hash(full) : null;
                ModInfo owner = null;
                foreach (ModInfo m in mods)
                {
                    ModFile f = FileFor(m, rel);
                    if (f != null && h != null && SafeFiles.Hash(f.Source) == h) owner = m;
                }
                if (owner == null || s.PlacedAt(rel) != null)
                {
                    EngineLog.Warn("ModHaacks/originals has " + rel + " but no record of it, and the game file is not a mod's copy; left alone");
                    continue;
                }
                s.Originals[rel] = SafeFiles.Hash(kept);
                s.Placed.Add(new Placement { Mod = owner.Id, Target = rel, Hash = h });
                s.Save();
                EngineLog.Warn("rebuilt the lost record of " + rel + ": placed for " + owner.Id + ", original kept");
            }
        }

        // 1. Anything we placed that is gone or was replaced by someone else.
        private static void CheckPlaced(string game, ModState s, Result r)
        {
            foreach (Placement p in new List<Placement>(s.Placed))
            {
                string full = GamePaths.Full(game, p.Target);
                if (!File.Exists(full))
                {
                    EngineLog.Warn(p.Target + " (placed for " + p.Mod + ") is missing; forgetting it");
                    s.Placed.Remove(p);
                    s.Save();
                    continue;
                }
                string h = SafeFiles.Hash(full);
                if (h == p.Hash) continue;
                EngineLog.Warn(p.Target + " was changed outside Mod Haacks (a game update?); the new file becomes the original");
                string orig;
                if (s.Originals.TryGetValue(p.Target, out orig))
                {
                    string kept = GamePaths.Full(GamePaths.Originals(game), p.Target);
                    string stale = GamePaths.Full(Path.Combine(Path.Combine(GamePaths.Root(game), GamePaths.ReplacedName), SafeFiles.Stamp()), p.Target);
                    if (File.Exists(kept))
                    {
                        SafeFiles.MoveChecked(kept, stale, orig);
                        SafeFiles.PruneEmpty(Path.GetDirectoryName(kept), GamePaths.Originals(game));
                        EngineLog.Info("  old original kept as " + stale);
                    }
                    s.Originals.Remove(p.Target);
                }
                s.Placed.Remove(p);
                s.Save();
            }
        }

        // 2. Takes one of our copies out and puts the original back. If the mod's folder no longer has the file (mod
        // deleted or changed while on), our copy is the only one left, so it is moved to ModHaacks/_removed instead of
        // erased.
        private static void Remove(string game, ModState s, Placement p, bool orphan, Result r)
        {
            string full = GamePaths.Full(game, p.Target);
            string hold = full + SafeFiles.HoldSuffix;
            SafeFiles.MoveChecked(full, hold, p.Hash); // fails here if the file is in use, before anything changed
            string orig;
            bool hasOrig = s.Originals.TryGetValue(p.Target, out orig);
            if (hasOrig)
            {
                string kept = GamePaths.Full(GamePaths.Originals(game), p.Target);
                try
                {
                    SafeFiles.MoveChecked(kept, full, orig);
                }
                catch (Exception)
                {
                    if (File.Exists(full) && !File.Exists(kept)) File.Move(full, kept);
                    File.Move(hold, full);
                    throw;
                }
                SafeFiles.PruneEmpty(Path.GetDirectoryName(kept), GamePaths.Originals(game));
                s.Originals.Remove(p.Target);
                r.Restored++;
            }
            if (orphan)
            {
                string save = GamePaths.Full(Path.Combine(Path.Combine(GamePaths.Root(game), GamePaths.RemovedName), p.Mod), p.Target);
                if (File.Exists(save)) save = save + "." + SafeFiles.Stamp();
                SafeFiles.MoveChecked(hold, save, p.Hash);
                EngineLog.Info("  " + p.Mod + "'s folder no longer has " + p.Target + "; our copy is kept in " + save);
            }
            else
            {
                File.Delete(hold); // the mod's folder still has this file
            }
            if (!hasOrig) SafeFiles.PruneEmpty(Path.GetDirectoryName(full), Path.Combine(game, p.Target.Split('/')[0])); // never the game's own top folders
            s.Placed.Remove(p);
            s.Save();
            r.Removed++;
            EngineLog.Info("removed " + p.Target + " (" + p.Mod + ")" + (hasOrig ? ", original restored" : ""));
        }

        // 3. Puts every file of one mod in place, or none.
        private static void Place(string game, ModState s, ModInfo m, Result r)
        {
            // Check first, change nothing until the whole mod is known to fit.
            foreach (ModFile f in m.Files)
            {
                Placement owner = s.PlacedAt(f.Target);
                if (owner != null && !GamePaths.Compare.Equals(owner.Mod, m.Id))
                {
                    EngineLog.Warn(m.Id + " is not switched on: " + f.Target + " belongs to " + owner.Mod + " (conflict)");
                    r.Conflicts++;
                    return;
                }
                if (owner == null && s.Originals.ContainsKey(f.Target))
                {
                    EngineLog.Warn(m.Id + " is not switched on: an original of " + f.Target + " is already kept without a mod using it (left alone; please report)");
                    r.Problems++;
                    return;
                }
            }

            List<Placement> done = new List<Placement>();
            int before = r.Placed;
            foreach (ModFile f in m.Files)
            {
                Placement mine = s.PlacedAt(f.Target);
                string full = GamePaths.Full(game, f.Target);
                try
                {
                    if (mine != null)
                    {
                        // Already ours. If the mod's folder has a newer file (the player updated the mod), swap it in.
                        string src = SafeFiles.Hash(f.Source);
                        if (src == mine.Hash) continue;
                        mine.Hash = SafeFiles.Replace(f.Source, full);
                        s.Save();
                        r.Placed++;
                        EngineLog.Info("updated " + f.Target + " (" + m.Id + ")");
                        continue;
                    }
                    Placement p = new Placement { Mod = m.Id, Target = f.Target };
                    if (File.Exists(full))
                    {
                        string kept = GamePaths.Full(GamePaths.Originals(game), f.Target);
                        if (File.Exists(kept)) throw new IOException("ModHaacks/originals already has " + f.Target + " (left alone)");
                        string orig = SafeFiles.CopyNew(full, kept);
                        s.Originals[f.Target] = orig;
                        s.Save();
                        r.Backed++;
                        try
                        {
                            p.Hash = SafeFiles.Replace(f.Source, full);
                        }
                        catch (Exception)
                        {
                            File.Delete(kept); // the game file was not touched; the identical copy is not needed
                            SafeFiles.PruneEmpty(Path.GetDirectoryName(kept), GamePaths.Originals(game));
                            s.Originals.Remove(f.Target);
                            s.Save();
                            r.Backed--;
                            throw;
                        }
                        EngineLog.Info("placed " + f.Target + " (" + m.Id + "), original kept in ModHaacks/originals");
                    }
                    else
                    {
                        p.Hash = SafeFiles.CopyNew(f.Source, full);
                        EngineLog.Info("placed " + f.Target + " (" + m.Id + "), new file");
                    }
                    s.Placed.Add(p);
                    s.Save();
                    done.Add(p);
                    r.Placed++;
                }
                catch (Exception e)
                {
                    EngineLog.Warn("could not place " + f.Target + " for " + m.Id + " now (" + e.Message + "); undoing this mod and trying again next time");
                    r.Pending++;
                    for (int i = done.Count - 1; i >= 0; i--)
                    {
                        try
                        {
                            Remove(game, s, done[i], false, r);
                        }
                        catch (Exception e2)
                        {
                            EngineLog.Warn("  could not undo " + done[i].Target + " (" + e2.Message + "); it stays recorded and is handled next time");
                        }
                    }
                    r.Placed = before;
                    return;
                }
            }
        }

        // Leftover ".mhtmp" files from an interrupted copy are only ever ours.
        private static void CleanTemps(string game)
        {
            string root = GamePaths.Root(game);
            string st = Path.Combine(root, ModState.FileName + SafeFiles.TempSuffix);
            if (File.Exists(st)) File.Delete(st);
        }
    }
}
