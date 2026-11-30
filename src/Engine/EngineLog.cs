using System;

namespace ModHaacks.Engine
{
    // The engine is plain file code with no Unity or MelonLoader in it, so the same files build into the early-start
    // plugin, the menu mod and the offline tests. Whoever hosts it points these at its own logger.
    public static class EngineLog
    {
        public static Action<string> Info = delegate (string s) { Console.WriteLine(s); };
        public static Action<string> Warn = delegate (string s) { Console.WriteLine("WARNING " + s); };
    }
}
