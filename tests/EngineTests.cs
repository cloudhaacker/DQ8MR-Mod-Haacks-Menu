using System;
using System.Collections.Generic;
using System.IO;
using ModHaacks.Engine;

// Offline tests of the switching engine on a fake game folder with stand-ins for the five Nexus mods.
// Build and run: tests/run.sh
class EngineTests
{
    static string game;
    static int failures;
    static readonly List<string> log = new List<string>();

    static string melonDir, testDlls;

    static void Main(string[] args)
    {
        if (args.Length >= 2) { melonDir = args[0]; testDlls = args[1]; }
        game = Path.Combine(Path.GetTempPath(), "mh-test-" + Guid.NewGuid().ToString("N").Substring(0, 8), "DQ8MR");
        EngineLog.Info = s => { log.Add(s); Console.WriteLine("    | " + s); };
        EngineLog.Warn = s => { log.Add("WARNING " + s); Console.WriteLine("    | WARNING " + s); };
        try
        {
            MakeGame();
            MakeMods();
            Run();
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(game), true);
        }
        Console.WriteLine(failures == 0 ? "ALL TESTS PASSED" : failures + " FAILURE(S)");
        Environment.Exit(failures == 0 ? 0 : 1);
    }

    static void Write(string rel, string text)
    {
        string p = GamePaths.Full(game, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(p));
        File.WriteAllText(p, text);
    }

    static string Read(string rel) { string p = GamePaths.Full(game, rel); return File.Exists(p) ? File.ReadAllText(p) : null; }

    static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "  ok   " : "  FAIL ") + what);
        if (!ok) failures++;
    }

    static void Want(string id, bool on)
    {
        ModState s = ModState.Load(game);
        s.Want[id] = on;
        s.Save();
    }

    static void MakeGame()
    {
        if (melonDir != null)
        {
            Directory.CreateDirectory(Path.Combine(game, "MelonLoader"));
            File.Copy(Path.Combine(melonDir, "Mono.Cecil.dll"), Path.Combine(Path.Combine(game, "MelonLoader"), "Mono.Cecil.dll"));
        }
        Write("DQ8MR.exe", "exe");
        Write("DQ8MR_Data/globalgamemanagers", "original ggm");
        Write("DQ8MR_Data/Managed/Assembly-CSharp.dll", "port code");
        Write("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d", "original hair");
        Write("DQ8MR_Data/assets/Data/chara/c001_skin1.unity3d", "original skin");
        Write("DQ8MR_Data/assets/Data/chara/c002_high1.unity3d", "yangus");
        Write("Mods/DQ8MRSaveManager-ver0.7.0.dll", "save manager");
        Directory.CreateDirectory(Path.Combine(game, "Plugins"));
    }

    static void MakeMods()
    {
        // #3 hair: laid out like the game
        Write("ModHaacks/Super High Tension Hair/DQ8MR_Data/assets/Data/chara/c001_high1.unity3d", "SHT hair");
        Write("ModHaacks/Super High Tension Hair/mod.txt", "name = Super High Tension Hair\nauthor = Napstio\nnexus = https://www.nexusmods.com/dragonquestviii/mods/3\n");
        // #5 DQ4 hero: dropped loose, needs setup
        Write("ModHaacks/DQ4 Hero/c001_high1.unity3d", "DQ4 hair");
        Write("ModHaacks/DQ4 Hero/c001_skin1.unity3d", "DQ4 skin");
        Write("ModHaacks/DQ4 Hero/readme.txt", "put in chara");
        // #4 Metal King Armour: ships inside a DQ8MR folder, DLL plus new files
        Write("ModHaacks/Metal King Armour/DQ8MR/Mods/MetalKingArmor_v0.0.1.dll", "mka dll");
        foreach (string ext in new[] { "chr", "chr.setting", "img.texcfg", "unity3d" })
            Write("ModHaacks/Metal King Armour/DQ8MR/DQ8MR_Data/assets/Data/chara/c001_skin43." + ext, "mka " + ext);
        // #6 Title Language Pack: loose DLL plus its assets folder
        Write("ModHaacks/Title Language Pack/TitleLanguagePack.dll", "tlp dll");
        Write("ModHaacks/Title Language Pack/TitleLanguagePackAssets/English/title_w.png", "en logo");
        // #7 Disable Unity Launcher: laid out like the game
        Write("ModHaacks/Disable Unity Launcher/DQ8MR_Data/globalgamemanagers", "no launcher ggm");
        // a mod that tries to touch the port's code: must be blocked
        Write("ModHaacks/Bad Mod/DQ8MR_Data/Managed/Assembly-CSharp.dll", "evil");
        // a loose plugin DLL (must go to Plugins) and a loose mod DLL built on its own base class (Mods)
        if (testDlls != null)
        {
            Directory.CreateDirectory(Path.Combine(GamePaths.Root(game), "Loose Plugin"));
            File.Copy(Path.Combine(testDlls, "TestPlugin.dll"), Path.Combine(Path.Combine(GamePaths.Root(game), "Loose Plugin"), "TestPlugin.dll"));
            Write("ModHaacks/Loose Plugin/PluginData/settings.cfg", "cfg");
            Directory.CreateDirectory(Path.Combine(GamePaths.Root(game), "Loose Mod"));
            File.Copy(Path.Combine(testDlls, "TestMod.dll"), Path.Combine(Path.Combine(GamePaths.Root(game), "Loose Mod"), "TestMod.dll"));
        }
        // something the player parked
        Write("ModHaacks/_parked/Mods/x.dll", "parked");
    }

    static ModInfo Mod(string id)
    {
        foreach (ModInfo m in ModLibrary.Scan(game)) if (m.Id == id) return m;
        return null;
    }

    static void Run()
    {
        Console.WriteLine("Scanning");
        List<ModInfo> mods = ModLibrary.Scan(game);
        Check(mods.Count == (testDlls != null ? 8 : 6), "all mods found, _parked and originals ignored (" + mods.Count + ")");
        if (testDlls != null)
        {
            ModInfo lp = Mod("Loose Plugin"), lm = Mod("Loose Mod");
            Check(lp.Status == ModStatus.Ready && lp.Files.Exists(f => f.Target == "Plugins/TestPlugin.dll") && lp.Files.Exists(f => f.Target == "Plugins/PluginData/settings.cfg"), "a loose plugin DLL goes to Plugins, with its folder");
            Check(lm.Status == ModStatus.Ready && lm.Files.Exists(f => f.Target == "Mods/TestMod.dll"), "a loose mod DLL (on its own base class) goes to Mods");
        }
        Check(Mod("Super High Tension Hair").Status == ModStatus.Ready && Mod("Super High Tension Hair").Name == "Super High Tension Hair" && Mod("Super High Tension Hair").Nexus.EndsWith("/3"), "hair: Ready, mod.txt read");
        Check(Mod("DQ4 Hero").Status == ModStatus.NeedsSetup && Mod("DQ4 Hero").Loose.Count == 2, "DQ4 hero: Needs setup, 2 loose files, readme ignored");
        ModInfo mka = Mod("Metal King Armour");
        Check(mka.Status == ModStatus.Ready && mka.Files.Count == 5 && mka.Files.Exists(f => f.Target == "Mods/MetalKingArmor_v0.0.1.dll"), "Metal King: DQ8MR wrapper unwrapped, 5 files");
        ModInfo tlp = Mod("Title Language Pack");
        Check(tlp.Status == ModStatus.Ready && tlp.Files.Exists(f => f.Target == "Mods/TitleLanguagePack.dll") && tlp.Files.Exists(f => f.Target == "Mods/TitleLanguagePackAssets/English/title_w.png"), "Title pack: loose DLL and its assets go to Mods/");
        Check(Mod("Bad Mod").Status == ModStatus.Blocked, "a mod touching DQ8MR_Data/Managed is blocked (" + Mod("Bad Mod").Problem + ")");

        Console.WriteLine("Needs setup: suggesting and placing");
        List<string> where = ModLibrary.Suggest(game, "c001_high1.unity3d");
        Check(where.Count == 1 && where[0] == "DQ8MR_Data/assets/Data/chara", "c001_high1.unity3d belongs in DQ8MR_Data/assets/Data/chara");
        ModInfo dq4 = Mod("DQ4 Hero");
        foreach (string loose in dq4.Loose) Check(ModLibrary.PlaceLoose(dq4, loose, ModLibrary.Suggest(game, loose)[0]) == null, "placed " + loose + " inside the mod's folder");
        Check(Mod("DQ4 Hero").Status == ModStatus.Ready, "DQ4 hero now Ready");
        Check(Read("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "original hair", "game folder untouched by setup");

        Console.WriteLine("Switching the hair on");
        Want("Super High Tension Hair", true);
        Applier.Result r = Applier.Apply(game, "test");
        Check(Read("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "SHT hair", "hair file in place");
        Check(Read("ModHaacks/originals/DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "original hair", "original kept in ModHaacks/originals");
        Check(Applier.Apply(game, "again").Placed == 0, "running again changes nothing");

        Console.WriteLine("Conflict: DQ4 hero uses the same file");
        ModState s = ModState.Load(game);
        Check(s.ConflictFor(Mod("DQ4 Hero"), ModLibrary.Scan(game)) == "Super High Tension Hair", "screen would block DQ4 hero, naming Super High Tension Hair");
        List<ModInfo> clash = s.ConflictsFor(Mod("DQ4 Hero"), ModLibrary.Scan(game));
        Check(clash.Count == 1 && clash[0].Id == "Super High Tension Hair", "the pop-up gets the hair mod to offer switching off");
        Check(s.ConflictsFor(Mod("Metal King Armour"), ModLibrary.Scan(game)).Count == 0, "no conflict for a mod with its own new files");
        Want("DQ4 Hero", true); // as if state.txt were edited by hand
        r = Applier.Apply(game, "conflict");
        Check(r.Conflicts == 1 && Read("DQ8MR_Data/assets/Data/chara/c001_skin1.unity3d") == "original skin", "engine refuses too, and places none of DQ4's files");
        Want("DQ4 Hero", false);

        Console.WriteLine("Switching the hair off");
        Want("Super High Tension Hair", false);
        Applier.Apply(game, "test");
        Check(Read("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "original hair", "original restored");
        Check(!Directory.Exists(Path.Combine(GamePaths.Root(game), "originals")) || Directory.GetFiles(GamePaths.Originals(game), "*", SearchOption.AllDirectories).Length == 0, "originals folder empty again");
        Check(ModState.Load(game).ConflictFor(Mod("DQ4 Hero"), ModLibrary.Scan(game)) == null, "DQ4 hero can now be switched on");

        Console.WriteLine("Metal King Armour and Title Language Pack (DLL mods with files)");
        Want("Metal King Armour", true);
        Want("Title Language Pack", true);
        Applier.Apply(game, "test");
        Check(Read("Mods/MetalKingArmor_v0.0.1.dll") == "mka dll" && Read("DQ8MR_Data/assets/Data/chara/c001_skin43.unity3d") == "mka unity3d", "Metal King DLL and new files placed");
        Check(Read("Mods/TitleLanguagePackAssets/English/title_w.png") == "en logo", "Title pack assets placed");
        Want("Title Language Pack", false);
        Applier.Apply(game, "test");
        Check(Read("Mods/TitleLanguagePack.dll") == null && !Directory.Exists(Path.Combine(game, "Mods/TitleLanguagePackAssets")), "Title pack removed, its empty folders tidied");
        Check(Directory.Exists(Path.Combine(game, "Mods")) && Read("Mods/DQ8MRSaveManager-ver0.7.0.dll") == "save manager", "Mods folder and the Save Manager untouched");

        Console.WriteLine("A game update replaces a file while a mod is on");
        Want("Super High Tension Hair", true);
        Applier.Apply(game, "test");
        Write("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d", "UPDATED original hair");
        Applier.Apply(game, "after update");
        Check(Read("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "SHT hair", "mod file put back over the update");
        Check(Read("ModHaacks/originals/DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "UPDATED original hair", "the updated file is now the kept original");
        string[] stale = Directory.GetFiles(Path.Combine(GamePaths.Root(game), "_replaced"), "c001_high1.unity3d", SearchOption.AllDirectories);
        Check(stale.Length == 1 && File.ReadAllText(stale[0]) == "original hair", "the stale original is kept in _replaced, not restored");
        Want("Super High Tension Hair", false);
        Applier.Apply(game, "test");
        Check(Read("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "UPDATED original hair", "switching off restores the updated original");

        Console.WriteLine("The player updates a mod's file while it is on");
        Write("ModHaacks/Metal King Armour/DQ8MR/Mods/MetalKingArmor_v0.0.1.dll", "mka dll v2");
        Applier.Apply(game, "test");
        Check(Read("Mods/MetalKingArmor_v0.0.1.dll") == "mka dll v2", "new version swapped in");

        Console.WriteLine("The player deletes a mod's folder while it is on");
        Directory.Delete(Path.Combine(GamePaths.Root(game), "Metal King Armour"), true);
        Applier.Apply(game, "test");
        Check(Read("Mods/MetalKingArmor_v0.0.1.dll") == null, "its files leave the game folder");
        Check(File.Exists(GamePaths.Full(game, "ModHaacks/_removed/Metal King Armour/Mods/MetalKingArmor_v0.0.1.dll")), "but our copies are kept in ModHaacks/_removed, not erased");
        Check(Read("DQ8MR_Data/assets/Data/chara/c002_high1.unity3d") == "yangus", "unrelated game files untouched");

        Console.WriteLine("A file can't be written (in use): all-or-nothing");
        Want("DQ4 Hero", true);
        string chara = Path.Combine(game, "DQ8MR_Data/assets/Data/chara");
        string skinPath = Path.Combine(chara, "c001_skin1.unity3d");
        // stand in for a locked file: a folder where the ".mhold" rename would go makes the swap of the 2nd file fail
        Directory.CreateDirectory(skinPath + SafeFiles.HoldSuffix);
        r = Applier.Apply(game, "locked");
        Check(r.Pending > 0, "the mod waits for next time");
        Check(Read("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "UPDATED original hair" && Read("DQ8MR_Data/assets/Data/chara/c001_skin1.unity3d") == "original skin", "its first file was undone: game files as before");
        Check(ModState.Load(game).PlacedBy("DQ4 Hero").Count == 0 && ModState.Load(game).Originals.Count == 0, "nothing left recorded or kept");
        Directory.Delete(skinPath + SafeFiles.HoldSuffix);
        Applier.Apply(game, "unlocked");
        Check(Read("DQ8MR_Data/assets/Data/chara/c001_skin1.unity3d") == "DQ4 skin" && Read("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "DQ4 hair", "next time it goes in whole");

        Console.WriteLine("Applying only some mods (the live switch of character files)");
        Want("Title Language Pack", true);
        Applier.Apply(game, "live", m => m.Files.TrueForAll(f => f.Target.StartsWith("DQ8MR_Data/assets/Data/chara/")));
        Check(Read("Mods/TitleLanguagePack.dll") == null, "a DLL mod is left for the next start");
        Applier.Apply(game, "start");
        Check(Read("Mods/TitleLanguagePack.dll") == "tlp dll", "and placed at the next start");
        Want("Title Language Pack", false);
        Applier.Apply(game, "start");

        Console.WriteLine("Disable Unity Launcher, and the state file surviving a crash");
        Want("Disable Unity Launcher", true);
        Applier.Apply(game, "exit");
        Check(Read("DQ8MR_Data/globalgamemanagers") == "no launcher ggm", "globalgamemanagers replaced");
        string st = Path.Combine(GamePaths.Root(game), ModState.FileName);
        // cut off between the two renames of a save: the new copy is complete in .mhtmp, the old one is .bak
        File.Copy(st, st + SafeFiles.TempSuffix);
        File.Delete(st + ".bak");
        File.Move(st, st + ".bak");
        File.WriteAllText(st + ".bak", "want\tDisable Unity Launcher\toff\n"); // an old, incomplete .bak must not be trusted
        Check(ModState.Load(game).Wants("Disable Unity Launcher") && ModState.Load(game).PlacedAt("DQ8MR_Data/globalgamemanagers") != null, "the finished .mhtmp copy is used, not the old .bak");
        ModState.Load(game).Save();
        // worse: state.txt lost entirely with no copies; the originals folder rebuilds the records
        File.Delete(st); File.Delete(st + ".bak");
        ModState fresh = ModState.Load(game);
        fresh.Want["Disable Unity Launcher"] = false;
        fresh.Want["DQ4 Hero"] = true;
        fresh.Save();
        Applier.Apply(game, "lost state");
        Check(Read("DQ8MR_Data/globalgamemanagers") == "original ggm", "lost record rebuilt from ModHaacks/originals, original put back when switched off");
        Check(Read("DQ8MR_Data/Managed/Assembly-CSharp.dll") == "port code", "the port's code never touched");

        Console.WriteLine("A mod that edits a game file in place declares it (mod.txt changes =): Display Haacks");
        Write("ModHaacks/Display Haacks/DisplayHaacks.dll", "dh dll");
        Write("ModHaacks/Display Haacks/mod.txt", "name = Display Haacks\nchanges = \\dq8mr_data\\GlobalGameManagers ; DQ8MR_Data/../evil, DQ8MR_Data/globalgamemanagers\n");
        ModInfo dh = Mod("Display Haacks");
        Check(dh.Status == ModStatus.Ready && dh.Files.Count == 1 && dh.Files[0].Target == "Mods/DisplayHaacks.dll", "only its DLL is placed");
        Check(dh.Changes.Count == 1 && GamePaths.Compare.Equals(dh.Changes[0], "DQ8MR_Data/globalgamemanagers"), "declared file read (either slash, any case, once; unsafe path skipped)");
        Want("Disable Unity Launcher", false);
        Want("Display Haacks", true);
        List<ModInfo> dhClash = ModState.Load(game).ConflictsFor(Mod("Disable Unity Launcher"), ModLibrary.Scan(game));
        Check(dhClash.Count == 1 && dhClash[0].Id == "Display Haacks", "switching on Disable Unity Launcher names Display Haacks in the pop-up");
        Check(ModState.Load(game).ConflictFor(Mod("Disable Unity Launcher"), ModLibrary.Scan(game)) == "Display Haacks", "and the engine names it too");
        Applier.Apply(game, "display haacks");
        Check(Read("Mods/DisplayHaacks.dll") == "dh dll" && Read("DQ8MR_Data/globalgamemanagers") == "original ggm", "its DLL placed; the declared file is never placed or backed up");
        Want("Display Haacks", false);
        Want("Disable Unity Launcher", true);
        List<ModInfo> dulClash = ModState.Load(game).ConflictsFor(Mod("Display Haacks"), ModLibrary.Scan(game));
        Check(dulClash.Count == 1 && dulClash[0].Id == "Disable Unity Launcher", "the other way round: switching on Display Haacks names Disable Unity Launcher");
        Want("Disable Unity Launcher", false);
        Check(ModState.Load(game).ConflictsFor(Mod("Display Haacks"), ModLibrary.Scan(game)).Count == 0, "no conflict once the other is off");

        Console.WriteLine("Everything off returns the game folder to how it started");
        ModState all = ModState.Load(game);
        foreach (string id in new List<string>(all.Want.Keys)) all.Want[id] = false;
        all.Save();
        Applier.Apply(game, "all off");
        Check(Read("DQ8MR_Data/globalgamemanagers") == "original ggm" && Read("DQ8MR_Data/assets/Data/chara/c001_skin1.unity3d") == "original skin"
            && Read("DQ8MR_Data/assets/Data/chara/c001_high1.unity3d") == "UPDATED original hair", "originals back");
        Check(ModState.Load(game).Placed.Count == 0 && ModState.Load(game).Originals.Count == 0, "nothing placed, nothing kept");
        Check(log.Exists(l => l.Contains("Mod Haacks can be removed safely")), "the log says Mod Haacks can be removed safely");
        Check(ModLibrary.AllFiles(Path.Combine(game, "DQ8MR_Data")).TrueForAll(f => !f.EndsWith(SafeFiles.HoldSuffix)), "no leftover temporary files");
    }
}
