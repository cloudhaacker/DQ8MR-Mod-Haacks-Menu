// Two tiny real MelonLoader DLLs for the engine tests: one plugin, one mod (built by tests/run.sh).
#if PLUGIN
public class TestPlugin : MelonLoader.MelonPlugin { }
#else
public class TestBase : MelonLoader.MelonMod { }
public class TestMod : TestBase { }
#endif
