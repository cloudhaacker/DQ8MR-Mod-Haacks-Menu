// Offline check of the Settings "Mods" row (SettingsHook) against the real Assembly-CSharp:
// mcs -out:SetTest.exe SettingsHookTest.cs && mono SetTest.exe MANAGED_DIR MELONLOADER_DIR out/ModHaacks-verX.dll
using System; using System.IO; using System.Reflection; using System.Collections; using System.Runtime.Serialization;
class T { const BindingFlags All = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static void Main(string[] a) {
  string managed=a[0], melon=a[1];
  AppDomain.CurrentDomain.AssemblyResolve += (snd, e) => { string n=new AssemblyName(e.Name).Name+".dll"; foreach (var d in new[]{managed, melon, Path.GetDirectoryName(a[2])}) { var p=Path.Combine(d,n); if (File.Exists(p)) return Assembly.LoadFrom(p);} return null; };
  var game = Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));
  var mod = Assembly.LoadFrom(a[2]);
  var hook = mod.GetType("ModHaacks.SettingsHook");
  Action<string> say = x => Console.WriteLine("    | " + x);
  hook.GetField("Log", All).SetValue(null, say);
  var harmonyAsm = Assembly.LoadFrom(Path.Combine(melon, "0Harmony.dll"));
  var harmony = Activator.CreateInstance(harmonyAsm.GetType("HarmonyLib.Harmony"), "test");
  hook.GetMethod("Install", All).Invoke(null, new[]{ harmony });
  var settings = game.GetType("DQ8MR.Mods.Toolkit.SettingsScreen");
  var rowT = game.GetType("DQ8MR.Mods.Toolkit.SettingsScreen+Row");
  var entryT = game.GetType("DQ8MR.Mods.Toolkit.SettingsScreen+Entry");
  // A Settings screen with just its root page rows, as SetPage(Root) builds them.
  object s = FormatterServices.GetUninitializedObject(settings);
  var listT = typeof(System.Collections.Generic.List<>).MakeGenericType(entryT);
  IList rows = (IList)Activator.CreateInstance(listT);
  var ctor = entryT.GetConstructor(All, null, new[]{typeof(int), typeof(int)}, null);
  foreach (int r in new[]{10,11,13,12,14,16}) rows.Add(ctor.Invoke(new object[]{r,-1}));
  settings.GetField("_rows", All).SetValue(s, rows);
  var after = hook.GetMethod("AfterSetPage", All);
  var pageRoot = Enum.ToObject(game.GetType("DQ8MR.Mods.Toolkit.SettingsScreen+Page"), 0);
  after.Invoke(null, new object[]{ s, new object[]{ pageRoot } });
  after.Invoke(null, new object[]{ s, new object[]{ pageRoot } }); // twice: must not add a second row
  var rowF = entryT.GetField("Row", All); string order = "";
  foreach (var e in rows) order += rowF.GetValue(e) + " ";
  Console.WriteLine("root rows: " + order + "(900 = Mods, just above Done = 16)");
  var name = settings.GetMethod("Name", All); var value = settings.GetMethod("Value", All);
  Console.WriteLine("patched Name(900) = \"" + name.Invoke(null, new object[]{ Enum.ToObject(rowT, 900) }) + "\", Name(VideoPage) = \"" + name.Invoke(null, new object[]{ Enum.ToObject(rowT, 10) }) + "\"");
  Console.WriteLine("patched Value(900) = \"" + value.Invoke(s, new object[]{ Enum.ToObject(rowT, 900), null }) + "\"");
  var info = harmonyAsm.GetType("HarmonyLib.Harmony").GetMethod("GetPatchInfo").Invoke(null, new object[]{ settings.GetMethod("Tick", All) });
  Console.WriteLine("Tick has Mod Haacks prefix: " + (info != null));
 }}
