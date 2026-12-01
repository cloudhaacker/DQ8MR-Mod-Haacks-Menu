using System;
using System.IO;
using System.Reflection;

namespace ModHaacks.Engine
{
    public enum MelonKind { Unknown, Mod, Plugin }

    // Tells a MelonLoader plugin from a mod without running it, so a loose plugin DLL goes to Plugins and not Mods
    // (John, 2026-12-01). It reads the DLL's types with Mono.Cecil, the library MelonLoader itself uses to read DLLs
    // and ships in its own folder, from a copy in memory (no file lock). A type whose base class is
    // MelonLoader.MelonPlugin makes it a plugin; MelonLoader.MelonMod a mod. If Cecil isn't there or the DLL can't be
    // read, the answer is Unknown and the DLL goes to Mods, as before.
    //
    // Cecil is reached through reflection, so the engine still builds and runs without it.
    public static class DllKind
    {
        private static Type assemblyDef;
        private static MethodInfo readAssembly;
        private static bool looked;
        // Answers per DLL, kept until the file's size or date changes (the list is read every time the screen opens).
        private static readonly System.Collections.Generic.Dictionary<string, string> cache = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static MelonKind Of(string game, string dllPath)
        {
            string key;
            try
            {
                FileInfo fi = new FileInfo(dllPath);
                key = fi.Length + "|" + fi.LastWriteTimeUtc.Ticks;
            }
            catch (Exception)
            {
                return MelonKind.Unknown;
            }
            string seen;
            if (cache.TryGetValue(dllPath, out seen) && seen.StartsWith(key + "|")) return (MelonKind)Enum.Parse(typeof(MelonKind), seen.Substring(key.Length + 1));
            MelonKind kind = Read(game, dllPath);
            cache[dllPath] = key + "|" + kind;
            return kind;
        }

        private static MelonKind Read(string game, string dllPath)
        {
            try
            {
                if (!FindCecil(game)) return MelonKind.Unknown;
                object asm;
                using (MemoryStream ms = new MemoryStream(File.ReadAllBytes(dllPath)))
                {
                    asm = readAssembly.Invoke(null, new object[] { ms });
                }
                object module = Get(asm, "MainModule");
                MelonKind found = MelonKind.Unknown;
                // Every type is checked, so a plugin built on its own base class (MyBase : MelonPlugin) is found through
                // that base class.
                foreach (object type in (System.Collections.IEnumerable)Get(module, "Types"))
                {
                    object baseType = Get(type, "BaseType");
                    if (baseType == null) continue;
                    string name = (string)Get(baseType, "FullName");
                    if (name == "MelonLoader.MelonPlugin") return MelonKind.Plugin;
                    if (name == "MelonLoader.MelonMod") found = MelonKind.Mod;
                }
                return found;
            }
            catch (Exception e)
            {
                EngineLog.Warn("could not read " + Path.GetFileName(dllPath) + " to tell plugin from mod (" + (e.InnerException ?? e).Message + "); treating it as a mod");
                return MelonKind.Unknown;
            }
        }

        private static object Get(object o, string property)
        {
            return o.GetType().GetProperty(property).GetValue(o, null);
        }

        private static bool FindCecil(string game)
        {
            if (looked) return readAssembly != null;
            looked = true;
            Assembly cecil = null;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name == "Mono.Cecil") cecil = a;
            }
            if (cecil == null)
            {
                string path = Path.Combine(Path.Combine(game, "MelonLoader"), "Mono.Cecil.dll");
                if (File.Exists(path))
                {
                    try { cecil = Assembly.LoadFrom(path); } catch (Exception) { cecil = null; }
                }
            }
            if (cecil == null)
            {
                EngineLog.Warn("Mono.Cecil not found; loose DLLs all go to Mods");
                return false;
            }
            assemblyDef = cecil.GetType("Mono.Cecil.AssemblyDefinition");
            readAssembly = assemblyDef != null ? assemblyDef.GetMethod("ReadAssembly", new[] { typeof(Stream) }) : null;
            return readAssembly != null;
        }
    }
}
