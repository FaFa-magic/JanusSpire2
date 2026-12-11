using Godot;
using JanusSpire2.JanusSpire2Code;

namespace JanusSpire2;

public static class ModEntry
{
#if JANUS_GAME_0111
    public const string GameApi = "0.111.0";
#else
    public const string GameApi = "0.115.0";
#endif

    public static void Initialize()
    {
        RegisterResourceUids();
        MainFile.Initialize();
    }

    private static void RegisterResourceUids()
    {
        // Both native loaders mount the manifest's packs before calling the initializer.
        const string prefix = "res://" + MainFile.ModId;
        using var cache = Godot.FileAccess.Open(prefix + "/resource_uid_cache.bin", Godot.FileAccess.ModeFlags.Read);
        if (cache == null)
            return;

        uint count = cache.Get32();
        for (uint index = 0; index < count; index++)
        {
            long id = (long)cache.Get64();
            string path = cache.GetPascalString();
            if ((path.StartsWith(prefix + "/", StringComparison.Ordinal)
                    || path.StartsWith(prefix + "Code/", StringComparison.Ordinal)
                    || path.StartsWith("res://materials/transitions/janus_spire2_", StringComparison.Ordinal))
                && !ResourceUid.HasId(id) && ResourceLoader.Exists(path))
                ResourceUid.AddId(id, path);
        }
    }
}
