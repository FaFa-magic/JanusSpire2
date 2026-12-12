using System.Security.Cryptography;
using System.Text;
using Godot;
using HarmonyLib;
using JanusSpire2.JanusSpire2Code.Ancients;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.TestSupport;
using STS2RitsuLib.Patching.Models;
using GodotFileAccess = Godot.FileAccess;
using IOFile = System.IO.File;
using IOFileAccess = System.IO.FileAccess;

namespace JanusSpire2.JanusSpire2Code.Patches;

internal static class JanusPackIntegrity
{
    private const uint PckMagic = 0x43504447; // "GDPC"
    private const uint PckFormatV3 = 3;
    private const uint PckFlagDirEncrypted = 1;
    private const uint PckFlagRelFileBase = 2;
    private const uint PckEntryDeletedFlag = 2;
    private const int MaxVerifiedTextBytes = 2 * 1024 * 1024;
    private const int MaxReportedIssues = 8;

    private static readonly (string ResPath, string ExpectedPrefix)[] CriticalVirtualResources =
    [
        ("res://JanusSpire2/scenes/ancients/QueenElizabeth.tscn", "[gd_scene"),
        ("res://JanusSpire2/scenes/characters/Janus.tscn", "[gd_scene"),
        ("res://JanusSpire2/scenes/characters/char_select_bg_Janus.tscn", "[gd_scene"),
        ("res://JanusSpire2/scenes/vfx/janus_energy_counter.tscn", "[gd_scene"),
        ("res://JanusSpire2/scenes/ui/janus_battle_rewards.tscn", "[gd_scene"),
        ("res://JanusSpire2/scenes/story/janus_story_reader.tscn", "[gd_scene"),
        ("res://JanusSpire2/images/ancients/QueenElizabeth.png.import", "[remap]"),
        ("res://JanusSpire2/images/ancients/QueenElizabeth_MapIcon.png.import", "[remap]"),
        ("res://JanusSpire2/images/ancients/QueenElizabeth_MapIconOutline.png.import", "[remap]"),
        ("res://JanusSpire2/images/ancients/QueenElizabeth_RunHistoryIconPath.png.import", "[remap]"),
        ("res://JanusSpire2/images/ancients/QueenElizabeth_RunHistoryIconPathOutline.png.import", "[remap]")
    ];

    internal static void VerifyAtStartup()
    {
        if (TestMode.IsOn || Engine.IsEditorHint())
        {
            return;
        }

        try
        {
            var diskIssues = new List<string>();
            int totalDiskIssues = 0;
            var virtualIssues = new List<string>();
            int totalVirtualIssues = 0;
            int packsChecked = 0;
            int textEntriesVerified = 0;

            string? modDir = Path.GetDirectoryName(typeof(MainFile).Assembly.Location);
            if (!string.IsNullOrEmpty(modDir))
            {
                var packFiles = new List<string> { "JanusSpire2.pck", "JanusSpire2.115.pck" };
                try
                {
                    foreach (string metaPath in Directory.EnumerateFiles(modDir, "JanusSpire2.meta.*.pck"))
                    {
                        packFiles.Add(Path.GetFileName(metaPath));
                    }
                }
                catch
                {
                    // Ignore directory enumeration failures on restricted paths.
                }

                foreach (string packName in packFiles)
                {
                    string packPath = Path.Combine(modDir, packName);
                    if (!IOFile.Exists(packPath))
                    {
                        continue;
                    }

                    packsChecked++;
                    VerifyDiskPack(packPath, packName, diskIssues, ref totalDiskIssues, ref textEntriesVerified);
                }
            }

            foreach ((string resPath, string expectedPrefix) in CriticalVirtualResources)
            {
                if (!TryValidateVirtualTextResource(resPath, expectedPrefix, out string? reason))
                {
                    AddIssue(virtualIssues, ref totalVirtualIssues, $"{resPath} ({reason})");
                }
            }

            int selfHealed = ModEntry.SelfHealedTextResources.Count;
            if (totalVirtualIssues > 0)
            {
                string sample = string.Join("; ", virtualIssues);
                string overflow = totalVirtualIssues > virtualIssues.Count ? $" (+{totalVirtualIssues - virtualIssues.Count} more)" : string.Empty;
                MainFile.Logger.Error(
                    $"[{MainFile.ModId}] Pack integrity self-check detected {totalVirtualIssues} unresolved virtual resource issue(s) under '{modDir ?? "(unknown)"}': {sample}{overflow}. " +
                    "This is usually caused by an interrupted Steam Workshop incremental update or a stale local mod copy. " +
                    "Please unsubscribe JanusSpire2, delete residual folders under steamapps/workshop/content/2868840/3807028911 and Slay the Spire 2/mods/JanusSpire2, then resubscribe.");
            }
            else if (totalDiskIssues > 0)
            {
                string sample = string.Join("; ", diskIssues);
                string overflow = totalDiskIssues > diskIssues.Count ? $" (+{totalDiskIssues - diskIssues.Count} more)" : string.Empty;
                MainFile.Logger.Warn(
                    $"[{MainFile.ModId}] Underlying disk PCK has {totalDiskIssues} damaged entry/entries under '{modDir ?? "(unknown)"}' ({sample}{overflow}), " +
                    $"but all {CriticalVirtualResources.Length} critical virtual paths are healthy after overlay/self-heal (embedded self-heal count={selfHealed}). " +
                    "If missing textures or audio occur, unsubscribe JanusSpire2, clean workshop/content/2868840/3807028911, and resubscribe.");
            }
            else
            {
                MainFile.Logger.Info(
                    $"[{MainFile.ModId}] Pack integrity self-check passed ({packsChecked} disk pack(s), {textEntriesVerified} text/import entries, " +
                    $"{CriticalVirtualResources.Length} critical virtual paths, embedded self-heal count={selfHealed}).");
            }
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[{MainFile.ModId}] Pack integrity self-check skipped due to unexpected error: {ex.Message}");
        }
    }

    internal static bool HasValidTextHeader(string resPath, string expectedPrefix)
    {
        try
        {
            return TryValidateVirtualTextResource(resPath, expectedPrefix, out _);
        }
        catch
        {
            return false;
        }
    }

    private static bool TryValidateVirtualTextResource(string resPath, string expectedPrefix, out string? reason)
    {
        if (!GodotFileAccess.FileExists(resPath))
        {
            reason = "missing in mounted packs";
            return false;
        }

        using GodotFileAccess? file = GodotFileAccess.Open(resPath, GodotFileAccess.ModeFlags.Read);
        if (file == null)
        {
            reason = $"open failed ({GodotFileAccess.GetOpenError()})";
            return false;
        }

        ulong length = file.GetLength();
        if (length == 0)
        {
            reason = "empty file";
            return false;
        }

        int probeLen = (int)Math.Min(length, 512UL);
        byte[] bytes = file.GetBuffer(probeLen);
        bool allowTrailingNull = resPath.EndsWith(".import", StringComparison.OrdinalIgnoreCase);
        return TryValidateTextPrefix(bytes, expectedPrefix, allowTrailingNull, out reason);
    }

    private static void VerifyDiskPack(
        string packPath,
        string packLabel,
        List<string> issues,
        ref int totalIssues,
        ref int textEntriesVerified)
    {
        try
        {
            using var stream = new FileStream(packPath, FileMode.Open, IOFileAccess.Read, FileShare.ReadWrite);
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);

            long fileLength = stream.Length;
            if (fileLength < 44)
            {
                AddIssue(issues, ref totalIssues, $"{packLabel}: truncated header ({fileLength} bytes)");
                return;
            }

            uint magic = reader.ReadUInt32();
            uint format = reader.ReadUInt32();
            if (magic != PckMagic || format != PckFormatV3)
            {
                AddIssue(issues, ref totalIssues, $"{packLabel}: invalid PCK magic/version (0x{magic:X8}, v{format})");
                return;
            }

            stream.Position = 20;
            uint packFlags = reader.ReadUInt32();
            if ((packFlags & PckFlagDirEncrypted) != 0)
            {
                AddIssue(issues, ref totalIssues, $"{packLabel}: unexpected encrypted directory flag");
                return;
            }

            ulong fileBase = reader.ReadUInt64();
            ulong dirOffset = reader.ReadUInt64();
            if ((packFlags & PckFlagRelFileBase) != 0)
            {
                if (dirOffset + 4 > (ulong)fileLength)
                {
                    AddIssue(issues, ref totalIssues, $"{packLabel}: directory offset {dirOffset} exceeds file size {fileLength}");
                    return;
                }

                stream.Position = (long)dirOffset;
            }
            else
            {
                if (96 + 4 > fileLength)
                {
                    AddIssue(issues, ref totalIssues, $"{packLabel}: truncated v3 header");
                    return;
                }

                stream.Position = 96;
            }

            uint entryCount = reader.ReadUInt32();
            if (entryCount > 200_000)
            {
                AddIssue(issues, ref totalIssues, $"{packLabel}: implausible entry count ({entryCount})");
                return;
            }

            ulong dataLimit = (packFlags & PckFlagRelFileBase) != 0 ? dirOffset : (ulong)fileLength;
            var textEntries = new List<(string Path, ulong AbsOffset, int Size, byte[] ExpectedMd5, string ExpectedPrefix)>();

            for (uint i = 0; i < entryCount; i++)
            {
                if (stream.Position + 4 > fileLength)
                {
                    AddIssue(issues, ref totalIssues, $"{packLabel}: truncated directory at entry {i}/{entryCount}");
                    return;
                }

                uint pathLength = reader.ReadUInt32();
                if (pathLength == 0 || pathLength > 65536 || stream.Position + pathLength + 36 > fileLength)
                {
                    AddIssue(issues, ref totalIssues, $"{packLabel}: corrupted directory entry {i} (pathLength={pathLength})");
                    return;
                }

                string entryPath = Encoding.UTF8.GetString(reader.ReadBytes((int)pathLength)).TrimEnd('\0');
                ulong relOffset = reader.ReadUInt64();
                ulong size = reader.ReadUInt64();
                byte[] expectedMd5 = reader.ReadBytes(16);
                uint entryFlags = reader.ReadUInt32();

                if ((entryFlags & PckEntryDeletedFlag) != 0)
                {
                    continue;
                }

                ulong absOffset = fileBase + relOffset;
                if (absOffset < fileBase || absOffset + size < absOffset || absOffset + size > dataLimit)
                {
                    AddIssue(issues, ref totalIssues, $"{packLabel}:{entryPath} out-of-bounds (offset={absOffset}, size={size}, limit={dataLimit})");
                    continue;
                }

                string? expectedPrefix = GetExpectedTextPrefix(entryPath);
                if (expectedPrefix != null && size <= MaxVerifiedTextBytes)
                {
                    textEntries.Add((entryPath, absOffset, (int)size, expectedMd5, expectedPrefix));
                }
            }

            using var md5 = MD5.Create();
            foreach ((string entryPath, ulong absOffset, int size, byte[] expectedMd5, string expectedPrefix) in textEntries)
            {
                textEntriesVerified++;
                if (size <= 0)
                {
                    AddIssue(issues, ref totalIssues, $"{packLabel}:{entryPath} is empty");
                    continue;
                }

                stream.Position = (long)absOffset;
                byte[] payload = reader.ReadBytes(size);
                if (payload.Length != size)
                {
                    AddIssue(issues, ref totalIssues, $"{packLabel}:{entryPath} short read ({payload.Length}/{size})");
                    continue;
                }

                byte[] actualMd5 = md5.ComputeHash(payload);
                if (!actualMd5.AsSpan().SequenceEqual(expectedMd5))
                {
                    AddIssue(issues, ref totalIssues, $"{packLabel}:{entryPath} MD5 mismatch (corrupted chunk)");
                    continue;
                }

                bool allowTrailingNull = entryPath.EndsWith(".import", StringComparison.OrdinalIgnoreCase);
                if (!TryValidateTextPrefix(payload, expectedPrefix, allowTrailingNull, out string? reason))
                {
                    AddIssue(issues, ref totalIssues, $"{packLabel}:{entryPath} invalid text content ({reason})");
                }
            }
        }
        catch (Exception ex)
        {
            AddIssue(issues, ref totalIssues, $"{packLabel}: read error ({ex.Message})");
        }
    }

    private static string? GetExpectedTextPrefix(string entryPath)
    {
        if (entryPath.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase))
        {
            return "[gd_scene";
        }

        if (entryPath.EndsWith(".tres", StringComparison.OrdinalIgnoreCase))
        {
            return "[gd_resource";
        }

        if (entryPath.EndsWith(".import", StringComparison.OrdinalIgnoreCase))
        {
            return "[remap]";
        }

        return null;
    }

    private static bool TryValidateTextPrefix(byte[] bytes, string expectedPrefix, bool allowTrailingNull, out string? reason)
    {
        int effectiveLen = bytes.Length;
        if (allowTrailingNull)
        {
            // Godot 4.5 appends a trailing NUL byte to exported .import remap stubs.
            while (effectiveLen > 0 && bytes[effectiveLen - 1] == 0)
            {
                effectiveLen--;
            }
        }

        if (effectiveLen == 0)
        {
            reason = "empty";
            return false;
        }

        if (effectiveLen >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            reason = "UTF-8 BOM";
            return false;
        }

        if (effectiveLen >= 4 && bytes[0] == (byte)'R' && bytes[1] == (byte)'S' && bytes[2] == (byte)'R' && bytes[3] == (byte)'C')
        {
            reason = "binary RSRC payload";
            return false;
        }

        if (Array.IndexOf(bytes, (byte)0, 0, effectiveLen) >= 0)
        {
            reason = "contains embedded NUL byte";
            return false;
        }

        string text = Encoding.UTF8.GetString(bytes, 0, effectiveLen);
        if (!text.StartsWith(expectedPrefix, StringComparison.Ordinal))
        {
            reason = $"missing '{expectedPrefix}' header";
            return false;
        }

        reason = null;
        return true;
    }

    private static void AddIssue(List<string> issues, ref int totalIssues, string message)
    {
        totalIssues++;
        if (issues.Count < MaxReportedIssues)
        {
            issues.Add(message);
        }
    }
}

public sealed class QueenElizabethBackgroundSceneFallbackPatch : IPatchMethod
{
    private const string PortraitPath = "res://JanusSpire2/images/ancients/QueenElizabeth.png";
    private const string PortraitImportPath = PortraitPath + ".import";

    private static PackedScene? _cachedFallbackScene;
    private static string? _cachedFallbackLanguage;

    public static string PatchId => "janus_queen_elizabeth_scene_fallback";

    public static string Description =>
        "Provide a runtime fallback Control scene if QueenElizabeth.tscn fails to load due to a corrupted local PCK";

    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(EventModel), nameof(EventModel.CreateBackgroundScene))
    ];

    [HarmonyFinalizer]
    public static Exception? Finalizer(EventModel __instance, ref PackedScene? __result, Exception? __exception)
    {
        if (__instance is not QueenElizabeth)
        {
            return __exception;
        }

        if (__exception == null && __result != null && GodotObject.IsInstanceValid(__result))
        {
            return null;
        }

        MainFile.Logger.Error(
            $"[{MainFile.ModId}] Failed to load QueenElizabeth.tscn ({__exception?.Message ?? "null scene"}). " +
            "Your local JanusSpire2 .pck appears corrupted (e.g. interrupted Steam Workshop update). " +
            "Activating runtime fallback background scene to prevent a black-screen softlock.");

        PackedScene? fallback = GetOrCreateFallbackScene();
        if (fallback == null)
        {
            return __exception;
        }

        __result = fallback;
        return null;
    }

    private static PackedScene? GetOrCreateFallbackScene()
    {
        string language = ResolveCurrentLanguage();
        if (_cachedFallbackScene != null &&
            GodotObject.IsInstanceValid(_cachedFallbackScene) &&
            string.Equals(_cachedFallbackLanguage, language, StringComparison.Ordinal))
        {
            return _cachedFallbackScene;
        }

        Control? root = null;
        try
        {
            root = new Control
            {
                Name = "QueenElizabeth",
                AnchorLeft = 0.5f,
                AnchorTop = 0.5f,
                AnchorRight = 0.5f,
                AnchorBottom = 0.5f,
                OffsetLeft = -960f,
                OffsetTop = -523f,
                OffsetRight = 961f,
                OffsetBottom = 550f,
                GrowHorizontal = Control.GrowDirection.Both,
                GrowVertical = Control.GrowDirection.Both,
                PivotOffset = new Vector2(1280f, 600f),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };

            Texture2D? portrait = TryLoadPortraitSafely();
            if (portrait != null)
            {
                var sprite = new Sprite2D
                {
                    Name = "QueenElizabeth",
                    Position = new Vector2(950f, 520f),
                    Scale = new Vector2(1.35f, 1.35f),
                    Texture = portrait
                };
                root.AddChild(sprite);
                sprite.Owner = root;
            }
            else
            {
                var backdrop = new ColorRect
                {
                    Name = "FallbackBackdrop",
                    Color = new Color(0.05f, 0.08f, 0.16f, 1f),
                    Size = new Vector2(1921f, 1073f),
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                root.AddChild(backdrop);
                backdrop.Owner = root;

                var notice = new Label
                {
                    Name = "FallbackNotice",
                    Position = new Vector2(260f, 150f),
                    Size = new Vector2(1400f, 200f),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    AutowrapMode = TextServer.AutowrapMode.WordSmart,
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    Text = GetFallbackNoticeText(language)
                };
                notice.AddThemeFontSizeOverride("font_size", 36);
                notice.AddThemeColorOverride("font_color", new Color(0.94f, 0.96f, 1f, 0.94f));
                notice.AddThemeColorOverride("font_outline_color", new Color(0.02f, 0.04f, 0.09f, 0.9f));
                notice.AddThemeConstantOverride("outline_size", 6);
                notice.AddThemeConstantOverride("line_spacing", 10);
                Font? font = TryLoadSystemFont(language);
                if (font != null)
                {
                    notice.AddThemeFontOverride("font", font);
                }
                root.AddChild(notice);
                notice.Owner = root;
            }

            var packed = new PackedScene();
            Error packErr = packed.Pack(root);
            if (packErr != Error.Ok)
            {
                MainFile.Logger.Error($"[{MainFile.ModId}] Failed to pack QueenElizabeth fallback scene: {packErr}");
                return null;
            }

            _cachedFallbackScene = packed;
            _cachedFallbackLanguage = language;
            return packed;
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"[{MainFile.ModId}] Exception while building QueenElizabeth fallback scene: {ex}");
            return null;
        }
        finally
        {
            if (root != null && GodotObject.IsInstanceValid(root))
            {
                root.Free();
            }
        }
    }

    private static string ResolveCurrentLanguage()
    {
        try
        {
            string? lang = LocManager.Instance?.Language;
            if (!string.IsNullOrWhiteSpace(lang))
            {
                return lang;
            }
        }
        catch
        {
            // Fall back to default language if LocManager is unavailable.
        }

        return "zhs";
    }

    private static string GetFallbackNoticeText(string language)
    {
        return language switch
        {
            "zhs" or "zh" => "遇到此问题为Steam增量更新导致的资源损坏。\n请重新订阅下载模组内容。",
            "jpn" => "この問題はSteamの差分更新によるリソース破損が原因です。\nMODのサブスクリプションを解除し、再度ダウンロードしてください。",
            "kor" => "이 문제는 Steam 증분 업데이트로 인한 리소스 손상 때문입니다.\n모드 구독을 해제한 뒤 다시 구독하여 다운로드해 주세요.",
            _ => "This issue is caused by corrupted assets from a Steam incremental update.\nPlease unsubscribe and resubscribe to re-download the mod."
        };
    }

    private static Font? TryLoadSystemFont(string language)
    {
        try
        {
            return FontManager.GetSubstituteFont(language, FontType.Bold)
                ?? (ResourceLoader.Exists("res://fonts/kreon_bold.ttf")
                    ? ResourceLoader.Load<Font>("res://fonts/kreon_bold.ttf")
                    : null);
        }
        catch
        {
            return null;
        }
    }

    private static Texture2D? TryLoadPortraitSafely()
    {
        if (!JanusPackIntegrity.HasValidTextHeader(PortraitImportPath, "[remap]") ||
            !ResourceLoader.Exists(PortraitPath))
        {
            return null;
        }

        try
        {
            Texture2D? texture = ResourceLoader.Load<Texture2D>(PortraitPath);
            return texture != null && GodotObject.IsInstanceValid(texture) ? texture : null;
        }
        catch
        {
            return null;
        }
    }
}
