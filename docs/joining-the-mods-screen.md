# Putting your mod's page on the Mods screen

Any MelonLoader mod for Dragon Quest VIII: Masterpiece Reborn can put its own page (a toolkit `ISubScreen`, the same kind of page the Misc menu opens) on the Mod Haacks screen. Your mod does **not** need Mod Haacks: it looks for it by name, and if it isn't installed, it keeps its own Misc row exactly as before.

Available from Mod Haacks 0.3.0 (`ModHaacks.ModsMenu.ApiVersion` = 1).

## What players see

- With Mod Haacks: your page is a row at the top of the Mods screen, with `>` on the right like the Settings sub-pages. Confirm opens it; when your page's `Tick` returns false (your Back/Done), the player is back on the Mods screen. Your mod's plain information row (name and version) is replaced by the page row.
- Without Mod Haacks: nothing changes for your mod.

## The code (about 20 lines)

```csharp
using System;
using System.Reflection;

internal static class ModHaacksLink
{
    // Mod Haacks' public class, or null if Mod Haacks isn't installed. Every mod DLL is loaded before any mod's
    // OnLateInitializeMelon runs, so the answer is final by then.
    public static Type Api()
    {
        foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type t = asm.GetType("ModHaacks.ModsMenu");
            if (t != null) return t;
        }
        return null;
    }

    // owner: your MelonInfo name (so your plain row is replaced). label: the row text. screen: your ISubScreen.
    public static bool Register(string owner, string label, object screen)
    {
        Type api = Api();
        if (api == null) return false;
        try { return (bool)api.GetMethod("Register").Invoke(null, new object[] { owner, label, screen }); }
        catch (Exception) { return false; }
    }
}
```

In your mod:

```csharp
public override void OnLateInitializeMelon()
{
    // ... your existing setup, creating your screen ...
    if (ModHaacksLink.Register("DQ8MR Save Manager", "Save manager", myScreen))
        MelonLogger.Msg("on the Mods screen (Mod Haacks found)");
}
```

And in your Misc-menu postfix (`MiscScreen.BuildOptions`), skip your own row when Mod Haacks is there:

```csharp
if (ModHaacksLink.Api() != null) return; // the page lives on the Mods screen instead
```

## Notes

- Mod Haacks calls your page through reflection (`Enter`, `Tick`, `Draw`), so neither DLL references the other at compile time.
- If your page throws, Mod Haacks logs it, closes the page and stays on the Mods screen.
- Registering again with the same owner and label replaces the earlier entry, so calling it more than once is harmless.
- Draw your page exactly as you do for the Misc menu; Mod Haacks draws nothing underneath it while it is open.
