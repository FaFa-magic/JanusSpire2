using System.Reflection;
using System.Runtime.Loader;
using MegaCrit.Sts2.Core.Debug;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace JanusSpire2.Launcher;

[ModInitializer(nameof(Initialize))]
public static class Bootstrap
{
    private const string ModId = "JanusSpire2";
    private const string Implementation = ModId + ".Impl";

    public static void Initialize()
    {
        var version = ReleaseInfoManager.Instance.SemVer;
        var launcher = typeof(Bootstrap).Assembly;
        Assembly implementation;
        string api;
        switch (version)
        {
            case { Major: 0, Minor: 111 }:
                api = "0.111.0";
                // This loader predates extra_dlls and only opens the root mod DLL.
                string file = Path.Combine(Path.GetDirectoryName(launcher.Location)!, ModId + ".111.dll");
                implementation = AssemblyLoadContext.GetLoadContext(launcher)!.LoadFromAssemblyPath(file);
                break;
            case { Major: 0, Minor: 115 }:
                api = "0.115.0";
                implementation = ModManager.Mods
                    .Where(mod => mod.manifest?.id == ModId)
                    .SelectMany(mod => mod.assemblies)
                    .SingleOrDefault(a => a.GetName().Name == Implementation)
                    ?? throw new InvalidOperationException($"[{ModId}] The game did not load {Implementation}.dll from extra_dlls.");
                break;
            default:
                throw new NotSupportedException($"[{ModId}] Unsupported game version {version?.ToString() ?? "(unknown)"}. Expected 0.111.x or 0.115.x.");
        }

        var name = implementation.GetName();
        var entry = implementation.GetType(ModId + ".ModEntry", throwOnError: true)!;
        if (name.Name != Implementation || name.Version != launcher.GetName().Version ||
            !Equals(entry.GetField("GameApi")?.GetRawConstantValue(), api))
            throw new InvalidOperationException($"[{ModId}] The implementation for game {api} does not match this package.");
        var initialize = entry.GetMethod("Initialize", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes)
            ?? throw new MissingMethodException(entry.FullName, "Initialize");
        if (version.Minor == 111)
            ModManager.AssociateAssemblyWithMod(ModId, implementation);
        Log.Info($"[{ModId}] Game {version}, using implementation {api}.");
        initialize.CreateDelegate<Action>()();
    }
}
