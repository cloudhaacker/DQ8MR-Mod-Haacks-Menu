// Offline check of ModsMenu.Register (see docs/joining-the-mods-screen.md). Build FakePage.cs against out/ref/Assembly-CSharp.dll, then run:
// mono PageTest.exe MANAGED_DIR MELONLOADER_DIR out/ModHaacks-verX.dll FakePage.dll
using System; using System.IO; using System.Reflection; using System.Collections;
class T { static void Main(string[] a) {
  string managed=a[0], melon=a[1];
  AppDomain.CurrentDomain.AssemblyResolve += (s, e) => { string n=new AssemblyName(e.Name).Name+".dll"; foreach (var d in new[]{managed, melon, Path.GetDirectoryName(a[2]), Path.GetDirectoryName(a[3])}) { var p=Path.Combine(d,n); if (File.Exists(p)) return Assembly.LoadFrom(p);} return null; };
  Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));
  Assembly.LoadFrom(a[2]); // Mod Haacks
  var fake = Assembly.LoadFrom(a[3]);
  // What another mod does: find ModHaacks.ModsMenu by name, no reference to Mod Haacks
  Type api = null; foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) { api = asm.GetType("ModHaacks.ModsMenu"); if (api != null) break; }
  Console.WriteLine("found ModsMenu: " + (api != null) + ", ApiVersion " + api.GetField("ApiVersion").GetValue(null));
  Action<string> say = x => Console.WriteLine("    | " + x);
  api.GetField("Info", BindingFlags.NonPublic|BindingFlags.Static).SetValue(null, say);
  api.GetField("Warn", BindingFlags.NonPublic|BindingFlags.Static).SetValue(null, say);
  var reg = api.GetMethod("Register");
  Console.WriteLine("Register a non-page object: " + reg.Invoke(null, new object[]{"Bad","Bad",Activator.CreateInstance(fake.GetType("NotAPage"))}));
  object page = Activator.CreateInstance(fake.GetType("FakePage"));
  try { Console.WriteLine("Register page: " + reg.Invoke(null, new object[]{"DQ8MR Save Manager","Save manager",page})); } catch (Exception e) { Console.WriteLine("Register page threw (logger needs MelonLoader running): " + (e.InnerException??e).GetType().Name); }
  Console.WriteLine("Register the same page again (replaces, no duplicate): " + reg.Invoke(null, new object[]{"DQ8MR Save Manager","Save manager",page}));
  var pages = (IList)api.GetField("Pages", BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
  Console.WriteLine("pages stored: " + pages.Count);
  if (pages.Count == 1) {
    var p = pages[0]; var pt = p.GetType();
    var enter=(MethodInfo)pt.GetField("Enter").GetValue(p); var tick=(MethodInfo)pt.GetField("Tick").GetValue(p);
    enter.Invoke(page,null); bool k1=(bool)tick.Invoke(page,null), k2=(bool)tick.Invoke(page,null), k3=(bool)tick.Invoke(page,null);
    Console.WriteLine("Enter/Tick through reflection: entered " + fake.GetType("FakePage").GetField("Entered").GetValue(page) + ", ticks keep=" + k1+","+k2+","+k3 + " (page closes on the 3rd)");
  }
}}
