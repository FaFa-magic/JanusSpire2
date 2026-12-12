using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Godot;
using JanusSpire2.JanusSpire2Code;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.TestSupport;
using GodotFileAccess = Godot.FileAccess;
using IOFile = System.IO.File;

namespace JanusSpire2;

public static class ModEntry
{
#if JANUS_GAME_0111
    public const string GameApi = "0.111.0";
#else
    public const string GameApi = "0.115.0";
#endif

    private const string CanonicalPrefix = MainFile.ModId + ".Canonical/";
    private const uint PckMagic = 0x43504447; // "GDPC"
    private const uint PckFormatV3 = 3;
    private const uint PckFlagRelFileBase = 2;

    internal static IReadOnlyList<string> SelfHealedTextResources { get; private set; } = Array.Empty<string>();

    public static void Initialize()
    {
        EnsureCanonicalTextResourcesMounted();
        RegisterResourceUids();
        MainFile.Initialize();
    }

    /// <summary>
    /// Compares every embedded canonical .tscn/.tres resource against Godot's mounted virtual
    /// filesystem before UID registration or PreloadManager runs. If any file is missing,
    /// truncated, corrupted, or stale (e.g. from an interrupted Steam Workshop delta update),
    /// builds a tiny verified Godot PCK v3 overlay from the assembly's canonical copies and
    /// mounts it with <c>replaceFiles: true</c> so Godot parses the intact resources directly.
    /// </summary>
    private static void EnsureCanonicalTextResourcesMounted()
    {
        if (TestMode.IsOn || Engine.IsEditorHint())
            return;

        try
        {
            Assembly assembly = typeof(ModEntry).Assembly;
            string[] resourceNames = assembly.GetManifestResourceNames();
            var canonicalEntries = new List<(string PackPath, byte[] Bytes)>();
            var mismatched = new List<string>();

            foreach (string resName in resourceNames)
            {
                if (!resName.StartsWith(CanonicalPrefix, StringComparison.Ordinal))
                    continue;

                string relative = resName[CanonicalPrefix.Length..].Replace('\\', '/').TrimStart('/');
                if (string.IsNullOrEmpty(relative))
                    continue;

                byte[]? canonicalBytes = ReadEmbeddedNormalizedLf(assembly, resName);
                if (canonicalBytes == null || canonicalBytes.Length == 0)
                    continue;

                string packPath = MainFile.ModId + "/" + relative;
                canonicalEntries.Add((packPath, canonicalBytes));

                string resPath = "res://" + packPath;
                if (!VirtualFileMatchesCanonical(resPath, canonicalBytes))
                    mismatched.Add(resPath);
            }

            if (mismatched.Count == 0 || canonicalEntries.Count == 0)
                return;

            canonicalEntries.Sort(static (a, b) => StringComparer.Ordinal.Compare(a.PackPath, b.PackPath));
            byte[] overlayPckBytes = BuildGodotPckV3(canonicalEntries);
            string hash8 = Convert.ToHexString(SHA256.HashData(overlayPckBytes))[..8].ToLowerInvariant();

            string? mountedPath = TryWriteAndMountOverlay(overlayPckBytes, hash8);
            if (mountedPath == null)
            {
                Log.Error(
                    $"[{MainFile.ModId}] Detected {mismatched.Count} corrupted/mismatched .tscn/.tres resource(s) " +
                    $"({FormatSample(mismatched)}), but failed to mount the embedded self-heal overlay PCK.");
                return;
            }

            SelfHealedTextResources = mismatched.ToArray();
            Log.Warn(
                $"[{MainFile.ModId}] Detected {mismatched.Count} corrupted/mismatched .tscn/.tres resource(s) in local PCK " +
                $"({FormatSample(mismatched)}). Automatically mounted embedded canonical overlay ({canonicalEntries.Count} resources, " +
                $"{overlayPckBytes.Length} bytes) at '{mountedPath}' before scene loading.");
        }
        catch (Exception ex)
        {
            Log.Warn($"[{MainFile.ModId}] Canonical scene self-heal check skipped due to error: {ex.Message}");
        }
    }

    private static byte[]? ReadEmbeddedNormalizedLf(Assembly assembly, string resourceName)
    {
        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
            return null;

        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return NormalizeLf(ms.ToArray());
    }

    private static bool VirtualFileMatchesCanonical(string resPath, byte[] canonicalLfBytes)
    {
        if (!GodotFileAccess.FileExists(resPath))
            return false;

        using GodotFileAccess? file = GodotFileAccess.Open(resPath, GodotFileAccess.ModeFlags.Read);
        if (file == null)
            return false;

        ulong length = file.GetLength();
        if (length == 0 || length > 4 * 1024 * 1024)
            return false;

        byte[] actual = file.GetBuffer((long)length);
        if (Array.IndexOf(actual, (byte)0) >= 0)
            return false;

        byte[] normalizedActual = NormalizeLf(actual);
        return normalizedActual.AsSpan().SequenceEqual(canonicalLfBytes);
    }

    private static byte[] NormalizeLf(byte[] raw)
    {
        int start = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF ? 3 : 0;
        bool hasCr = false;
        for (int i = start; i < raw.Length; i++)
        {
            if (raw[i] == (byte)'\r')
            {
                hasCr = true;
                break;
            }
        }

        if (start == 0 && !hasCr)
            return raw;

        using var ms = new MemoryStream(raw.Length - start);
        for (int i = start; i < raw.Length; i++)
        {
            if (raw[i] == (byte)'\r' && i + 1 < raw.Length && raw[i + 1] == (byte)'\n')
                continue;
            ms.WriteByte(raw[i]);
        }

        return ms.ToArray();
    }

    private static byte[] BuildGodotPckV3(List<(string PackPath, byte[] Bytes)> entries)
    {
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true);
        using var md5 = MD5.Create();

        const ulong fileBase = 112;
        bw.Write(PckMagic);
        bw.Write(PckFormatV3);
        bw.Write(4u); // Godot 4.5.1
        bw.Write(5u);
        bw.Write(1u);
        bw.Write(PckFlagRelFileBase);
        bw.Write(fileBase);
        long dirOffsetPos = ms.Position;
        bw.Write(0UL); // placeholder dirOffset
        bw.Write(new byte[112 - ms.Position]);

        var directory = new List<(string PackPath, ulong RelOffset, ulong Size, byte[] Md5)>(entries.Count);
        foreach ((string packPath, byte[] data) in entries)
        {
            while ((ms.Position % 16) != 0)
                bw.Write((byte)0);

            ulong relOffset = (ulong)ms.Position - fileBase;
            bw.Write(data);
            directory.Add((packPath, relOffset, (ulong)data.Length, md5.ComputeHash(data)));
        }

        while ((ms.Position % 16) != 0)
            bw.Write((byte)0);

        ulong dirOffset = (ulong)ms.Position;
        bw.Write((uint)directory.Count);
        foreach ((string packPath, ulong relOffset, ulong size, byte[] hash) in directory)
        {
            byte[] pathBytes = Encoding.UTF8.GetBytes(packPath);
            int padLen = (pathBytes.Length + 3) & ~3;
            byte[] padded = new byte[padLen];
            Buffer.BlockCopy(pathBytes, 0, padded, 0, pathBytes.Length);
            bw.Write((uint)padLen);
            bw.Write(padded);
            bw.Write(relOffset);
            bw.Write(size);
            bw.Write(hash);
            bw.Write(0u); // flags
        }

        ms.Position = dirOffsetPos;
        bw.Write(dirOffset);
        bw.Flush();
        return ms.ToArray();
    }

    private static string? TryWriteAndMountOverlay(byte[] pckBytes, string hash8)
    {
        string fileName = $"janus_scene_repair_{hash8}.pck";
        string[] candidateDirs =
        [
            OS.GetUserDataDir(),
            Path.Combine(Path.GetTempPath(), MainFile.ModId)
        ];

        foreach (string dir in candidateDirs)
        {
            if (string.IsNullOrWhiteSpace(dir))
                continue;

            try
            {
                Directory.CreateDirectory(dir);
                string targetPath = Path.Combine(dir, fileName);
                bool needsWrite = true;
                if (IOFile.Exists(targetPath))
                {
                    byte[] existing = IOFile.ReadAllBytes(targetPath);
                    if (existing.AsSpan().SequenceEqual(pckBytes))
                        needsWrite = false;
                }

                if (needsWrite)
                {
                    string tmpPath = Path.Combine(dir, $".{fileName}.{Guid.NewGuid():N}.tmp");
                    try
                    {
                        IOFile.WriteAllBytes(tmpPath, pckBytes);
                        IOFile.Move(tmpPath, targetPath, overwrite: true);
                    }
                    finally
                    {
                        if (IOFile.Exists(tmpPath))
                            try { IOFile.Delete(tmpPath); } catch { }
                    }
                }

                CleanupOldRepairPacks(dir, fileName);

                if (ProjectSettings.LoadResourcePack(targetPath, replaceFiles: true))
                    return targetPath;
            }
            catch (Exception ex)
            {
                Log.Warn($"[{MainFile.ModId}] Could not write/mount repair PCK in '{dir}': {ex.Message}");
            }
        }

        return null;
    }

    private static void CleanupOldRepairPacks(string directory, string keepFileName)
    {
        try
        {
            foreach (string file in Directory.EnumerateFiles(directory, "janus_scene_repair_*.pck"))
            {
                if (!string.Equals(Path.GetFileName(file), keepFileName, StringComparison.OrdinalIgnoreCase))
                {
                    try { IOFile.Delete(file); } catch { }
                }
            }
        }
        catch
        {
            // Non-critical housekeeping only.
        }
    }

    private static string FormatSample(List<string> paths)
    {
        const int maxSample = 5;
        if (paths.Count <= maxSample)
            return string.Join(", ", paths);
        return $"{string.Join(", ", paths.Take(maxSample))} (+{paths.Count - maxSample} more)";
    }

    private static void RegisterResourceUids()
    {
        // Both native loaders mount the manifest's packs before calling the initializer.
        const string prefix = "res://" + MainFile.ModId;
        using var cache = GodotFileAccess.Open(prefix + "/resource_uid_cache.bin", GodotFileAccess.ModeFlags.Read);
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
