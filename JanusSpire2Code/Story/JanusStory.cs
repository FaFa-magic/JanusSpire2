using Godot;
using HarmonyLib;
using JanusSpire2.JanusSpire2Code.Characters;
using JanusSpire2.JanusSpire2Code.Patches;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.MainMenu;
using MegaCrit.Sts2.Core.Nodes.Screens.Timeline;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Timeline;
using STS2RitsuLib.Data;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Patching.Core;
using STS2RitsuLib.Patching.Models;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Timeline.Scaffolding;
using STS2RitsuLib.Utils.Persistence;

namespace JanusSpire2.JanusSpire2Code.Story;

[RegisterStory]
public sealed class JanusHomewardStory : ModStoryTemplate
{
    protected override string StoryKey => "janus_homeward";
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(JanusHomewardStory))]
[AutoTimelineSlotBeforeColumn(EpochEra.Prehistoria0)]
public sealed class JanusArrivalEpoch : ModEpochTemplate
{
    public const string EpochId = "JANUS_ARRIVAL_EPOCH";
    public override string Id => EpochId;
    public override string StoryId => "janus_homeward";
    public override EpochAssetProfile AssetProfile => new(
        PackedPortraitPath: "res://JanusSpire2/images/story/chapter01/epoch_small.png",
        BigPortraitPath: "res://JanusSpire2/images/story/chapter01/epoch_big.jpg");
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(JanusHomewardStory), Order = 1)]
[AutoTimelineSlotInEpochColumn(typeof(JanusArrivalEpoch))]
public sealed class JanusCampfireEpoch : ModEpochTemplate
{
    public const string EpochId = "JANUS_CAMPFIRE_EPOCH";
    public override string Id => EpochId;
    public override string StoryId => "janus_homeward";
    public override EpochAssetProfile AssetProfile => new(
        PackedPortraitPath: "res://JanusSpire2/images/story/chapter02/epoch_small.png",
        BigPortraitPath: "res://JanusSpire2/images/story/chapter02/epoch_big.jpg");
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(JanusHomewardStory), Order = 2)]
[AutoTimelineSlotInEpochColumn(typeof(JanusArrivalEpoch))]
public sealed class JanusDateEpoch : ModEpochTemplate
{
    public const string EpochId = "JANUS_DATE_EPOCH";
    public override string Id => EpochId;
    public override string StoryId => "janus_homeward";
    public override EpochAssetProfile AssetProfile => new(
        PackedPortraitPath: "res://JanusSpire2/images/story/chapter03/epoch_small.png",
        BigPortraitPath: "res://JanusSpire2/images/story/chapter03/epoch_big.jpg");
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(JanusHomewardStory), Order = 3)]
[AutoTimelineSlotInEpochColumn(typeof(JanusArrivalEpoch))]
public sealed class JanusSummitEpoch : ModEpochTemplate
{
    public const string EpochId = "JANUS_SUMMIT_EPOCH";
    public override string Id => EpochId;
    public override string StoryId => "janus_homeward";
    public override EpochAssetProfile AssetProfile => new(
        PackedPortraitPath: "res://JanusSpire2/images/story/chapter04/epoch_small.png",
        BigPortraitPath: "res://JanusSpire2/images/story/chapter04/epoch_big.jpg");
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(JanusHomewardStory), Order = 4)]
[AutoTimelineSlotInEpochColumn(typeof(JanusArrivalEpoch))]
public sealed class JanusOathEpoch : ModEpochTemplate
{
    public const string EpochId = "JANUS_OATH_EPOCH";
    public override string Id => EpochId;
    public override string StoryId => "janus_homeward";
    public override EpochAssetProfile AssetProfile => new(
        PackedPortraitPath: "res://JanusSpire2/images/story/chapter05/epoch_small.png",
        BigPortraitPath: "res://JanusSpire2/images/story/chapter05/epoch_big.jpg");
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(JanusHomewardStory), Order = 5)]
[AutoTimelineSlotInEpochColumn(typeof(JanusArrivalEpoch))]
public sealed class JanusFinaleEpoch : ModEpochTemplate
{
    public const string EpochId = "JANUS_FINALE_EPOCH";
    public override string Id => EpochId;
    public override string StoryId => "janus_homeward";
    public override EpochAssetProfile AssetProfile => new(
        PackedPortraitPath: "res://JanusSpire2/images/story/chapter05/epoch_small.png",
        BigPortraitPath: "res://JanusSpire2/images/story/chapter05/epoch_big.jpg");
}

public sealed class JanusStoryProgressData
{
    public int SeenStoryUnlockCount { get; set; }
    public List<string> RevealedEpochIds { get; set; } = [];
    public int MaxUnlockedCount { get; set; }
    public int? LastObservedStatsWins { get; set; }
}

public static class JanusStoryRegistration
{
    public static void Register(ModPatcher patcher)
    {
        JanusStoryProgress.RegisterStore();
        patcher.RegisterPatch<JanusStorySlotPatch>();
        patcher.RegisterPatch<JanusStorySlotStatePatch>();
        patcher.RegisterPatch<JanusStoryTimelineScrollPatch>();
        patcher.RegisterPatch<JanusStoryRevealEpochPatch>();
        patcher.RegisterPatch<JanusStoryMainMenuDotPatch>();
        patcher.RegisterPatch<JanusStoryEpochRevealedPatch>();
        patcher.RegisterPatch<JanusStoryChapterNavigationPatch>();
        patcher.RegisterPatch<JanusStoryInspectPatch>();
    }
}

internal static class JanusStoryProgress
{
    private const string DataKey = "JanusStoryProgress";
    private static bool _storeRegistered;
    private static readonly System.Reflection.FieldInfo? ProgressEpochsField =
        AccessTools.Field(typeof(ProgressState), "_epochs");

    private static readonly ModSettingsValueBinding<JanusStoryProgressData, List<string>> RevealedEpochIdsBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.RevealedEpochIds,
        static (s, v) => s.RevealedEpochIds = v);

    private static readonly ModSettingsValueBinding<JanusStoryProgressData, int> SeenStoryUnlockCountBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.SeenStoryUnlockCount,
        static (s, v) => s.SeenStoryUnlockCount = v);

    private static readonly ModSettingsValueBinding<JanusStoryProgressData, int> MaxUnlockedCountBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.MaxUnlockedCount,
        static (s, v) => s.MaxUnlockedCount = v);

    private static readonly ModSettingsValueBinding<JanusStoryProgressData, int?> LastObservedStatsWinsBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.LastObservedStatsWins,
        static (s, v) => s.LastObservedStatsWins = v);

    /// <summary>
    /// Removes any stale Janus story entries left in vanilla ProgressState._epochs from older builds.
    /// Otherwise NTimelineScreen.InitScreen() overwrites newly created Obtained slots to Complete without
    /// hiding chains, making Chapter 1 un-revealable and keeping the red dot stuck on.
    /// </summary>
    public static void CleanupLegacyVanillaEpochs()
    {
        var saveManager = SaveManager.Instance;
        var progress = saveManager?.Progress;
        if (progress == null) return;
        if (ProgressEpochsField?.GetValue(progress) is not List<SerializableEpoch> epochs) return;
        int removed = epochs.RemoveAll(e => JanusStoryView.AllEpochIds.Contains(e.Id));
        if (removed > 0)
        {
            saveManager!.SaveProgressFile();
        }
    }

    public static void RegisterStore()
    {
        if (_storeRegistered) return;
        _storeRegistered = true;
        ModDataStore.For(MainFile.ModId).Register<JanusStoryProgressData>(
            key: DataKey,
            fileName: "story_progress.json",
            scope: SaveScope.Profile,
            defaultFactory: () => new JanusStoryProgressData(),
            autoCreateIfMissing: true);
    }

    public static int GetJanusWins()
    {
        var progress = SaveManager.Instance?.Progress;
        if (progress == null) return 0;
        var janusId = ModelDb.Character<JanusCharacter>().Id;
        var stats = progress.GetStatsForCharacter(janusId);
#if JANUS_GAME_0111
        return stats?.TotalWins ?? 0;
#else
        if (stats == null) return 0;
        return stats.StandardStats.TotalWins + stats.StandardStatsMultiplayer.TotalWins
             + stats.BlitzStats.TotalWins + stats.BlitzStatsMultiplayer.TotalWins
             + stats.DreadStats.TotalWins + stats.DreadStatsMultiplayer.TotalWins;
#endif
    }

    private static int GetAncientWinsLowerBound(ProgressState progress, ModelId janusId)
    {
        int best = 0;
        foreach (var ancient in progress.AncientStats.Values)
        {
            int wins = 0;
            foreach (var entry in ancient.CharStats)
            {
                if (JanusSharedProgression.GetProgressionId(entry.Character) == janusId)
                {
                    wins += entry.Wins;
                }
            }
            if (wins > best) best = wins;
        }
        return best;
    }

    /// <summary>
    /// Each victory as Janus unlocks one playable chapter (Chapters 1..5). Chapter 6 stays locked.
    /// Official 0.115 migrated CharacterStats into per-mode records and reset existing total_wins to 0,
    /// so we preserve unlocked chapters monotonically and accumulate subsequent win deltas cleanly.
    /// </summary>
    public static int GetUnlockedCount()
    {
        RegisterStore();
        var progress = SaveManager.Instance?.Progress;
        int liveWins = GetJanusWins();
        int ancientFloor = progress != null
            ? GetAncientWinsLowerBound(progress, ModelDb.Character<JanusCharacter>().Id)
            : 0;

        var validRevealed = ReadRevealedList();
        int storedMax = MaxUnlockedCountBinding.Read();
        int legacySeen = SeenStoryUnlockCountBinding.Read();
        int? lastObserved = LastObservedStatsWinsBinding.Read();

        int storedFloor = Math.Max(storedMax, Math.Max(legacySeen, validRevealed.Count));
        int delta = lastObserved.HasValue && liveWins > lastObserved.Value
            ? liveWins - lastObserved.Value
            : 0;
        int unlocked = Math.Clamp(
            Math.Max(Math.Max(storedFloor + delta, liveWins), ancientFloor),
            0,
            JanusStoryView.PlayableEpochIds.Length);

        bool dirty = false;
        if (unlocked != storedMax)
        {
            MaxUnlockedCountBinding.Write(unlocked);
            dirty = true;
        }
        if (unlocked > legacySeen)
        {
            SeenStoryUnlockCountBinding.Write(unlocked);
            dirty = true;
        }
        if (lastObserved != liveWins)
        {
            LastObservedStatsWinsBinding.Write(liveWins);
            dirty = true;
        }
        if (dirty)
        {
            MaxUnlockedCountBinding.Save();
        }

        return unlocked;
    }

    public static bool IsEpochUnlocked(string epochId)
    {
        int index = Array.IndexOf(JanusStoryView.PlayableEpochIds, epochId);
        return index >= 0 && GetUnlockedCount() > index;
    }

    public static bool IsEpochRevealed(string epochId)
    {
        if (!IsEpochUnlocked(epochId)) return false;
        return ReadRevealedList().Contains(epochId);
    }

    public static bool IsEpochPendingReveal(string epochId)
    {
        return IsEpochUnlocked(epochId) && !IsEpochRevealed(epochId);
    }

    public static bool HasUnrevealedUnlock()
    {
        foreach (var epochId in JanusStoryView.PlayableEpochIds)
        {
            if (IsEpochPendingReveal(epochId))
                return true;
        }
        return false;
    }

    public static void MarkRevealed(string epochId)
    {
        if (!IsEpochUnlocked(epochId)) return;
        var list = ReadRevealedList();
        if (list.Contains(epochId)) return;
        list.Add(epochId);
        RevealedEpochIdsBinding.Write(list);
        RevealedEpochIdsBinding.Save();
    }

    private static List<string> ReadRevealedList()
    {
        RegisterStore();
        var raw = RevealedEpochIdsBinding.Read() ?? [];
        // Keep all valid playable chapter IDs without pruning when game updates reset CharacterStats wins.
        var valid = new List<string>(raw.Count);
        bool dirty = false;
        foreach (var id in raw)
        {
            int idx = Array.IndexOf(JanusStoryView.PlayableEpochIds, id);
            if (idx >= 0 && !valid.Contains(id))
            {
                valid.Add(id);
            }
            else
            {
                dirty = true;
            }
        }
        if (dirty)
        {
            RevealedEpochIdsBinding.Write(valid);
            RevealedEpochIdsBinding.Save();
        }
        return valid;
    }
}

/// <summary>Exposes Janus's story chapters using official Timeline states: Obtained (glowing/chained until clicked), Complete (revealed), NotObtained (locked).</summary>
public sealed class JanusStorySlotPatch : IPatchMethod
{
    public static string PatchId => "janus_story_slot";
    public static string Description => "Expose Janus's story chapters on the timeline with official Obtained/Complete/NotObtained states";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NTimelineScreen), nameof(NTimelineScreen.AddEpochSlots),
        [typeof(List<EpochSlotData>), typeof(bool)])];

    [HarmonyPrefix, HarmonyPriority(Priority.Last)]
    public static void Prefix(List<EpochSlotData> slotsToAdd, bool isAnimated)
    {
        if (isAnimated) return; // Keep the game's first-time reveal/unlock flow intact.
        JanusStoryProgress.CleanupLegacyVanillaEpochs();
        slotsToAdd.RemoveAll(slot => JanusStoryView.AllEpochIds.Contains(slot.Model.Id));
        foreach (var epochId in JanusStoryView.AllEpochIds)
        {
            EpochSlotState state;
            if (JanusStoryProgress.IsEpochRevealed(epochId))
                state = EpochSlotState.Complete;
            else if (JanusStoryProgress.IsEpochUnlocked(epochId))
                state = EpochSlotState.Obtained;
            else
                state = EpochSlotState.NotObtained;
            slotsToAdd.Add(new EpochSlotData(epochId, state));
        }
    }
}

/// <summary>Ensures NEpochSlot.SetState clears chains whenever a Janus slot transitions out of Obtained.</summary>
public sealed class JanusStorySlotStatePatch : IPatchMethod
{
    public static string PatchId => "janus_story_slot_state";
    public static string Description => "Ensure chains are hidden whenever a Janus epoch slot is Complete or NotObtained";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NEpochSlot), nameof(NEpochSlot.SetState),
        [typeof(EpochSlotState)])];

    [HarmonyPostfix]
    public static void Postfix(NEpochSlot __instance, EpochSlotState setState, TextureRect? ____chains)
    {
        if (__instance.model == null || !JanusStoryView.AllEpochIds.Contains(__instance.model.Id))
            return;
        if (____chains != null)
            ____chains.Visible = setState == EpochSlotState.Obtained;
    }
}

/// <summary>Reuses official NTimelineScreen camera lerp to glide straight to newly unlocked Janus chapters when entering Timeline.</summary>
public sealed class JanusStoryTimelineScrollPatch : IPatchMethod
{
    public static string PatchId => "janus_story_timeline_scroll";
    public static string Description => "Scroll the Timeline camera to unrevealed Janus chapters using official LerpToSlot behavior";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NTimelineScreen), "NavigateToRevealableSlot")];

    [HarmonyPrefix]
    public static bool Prefix(
        NTimelineScreen __instance,
        Dictionary<EpochEra, NEraColumn>? ____uniqueEpochEras,
        NSlotsContainer? ____slotsContainer,
        ref Task __result)
    {
        if (____uniqueEpochEras == null || ____slotsContainer == null)
            return true;

        // Spawn Janus's era header if at least one Janus chapter is unlocked or revealed.
        if (JanusStoryProgress.GetUnlockedCount() > 0)
        {
            foreach (var column in ____uniqueEpochEras.Values)
            {
                if (EnumerateSlots(column).Any(s => JanusStoryView.AllEpochIds.Contains(s.model.Id)))
                {
                    TaskHelper.RunSafely(column.SpawnNameAndYear());
                    break;
                }
            }
        }

        // If vanilla already has discovered epochs, official NavigateToRevealableSlot scans all columns (including Janus) natively.
        if (SaveManager.Instance.GetDiscoveredEpochCount() > 0)
            return true;

        if (!JanusStoryProgress.HasUnrevealedUnlock())
            return true;

        __result = NavigateToJanusSlotAsync(__instance, ____uniqueEpochEras, ____slotsContainer);
        return false;
    }

    private static IEnumerable<NEpochSlot> EnumerateSlots(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is NEpochSlot slot)
                yield return slot;
            foreach (var nested in EnumerateSlots(child))
                yield return nested;
        }
    }

    private static async Task NavigateToJanusSlotAsync(
        NTimelineScreen screen,
        Dictionary<EpochEra, NEraColumn> uniqueEpochEras,
        NSlotsContainer slotsContainer)
    {
        await screen.ToSignal(screen.GetTree(), SceneTree.SignalName.ProcessFrame);
        float initX = slotsContainer.GetInitX;
        float slotPositionX = 0f;
        float bestDist = float.MaxValue;
        bool found = false;
        foreach (var column in uniqueEpochEras.Values)
        {
            foreach (var slot in EnumerateSlots(column))
            {
                if (slot.State == EpochSlotState.Obtained)
                {
                    float dist = Math.Abs(initX - slot.GlobalPosition.X);
                    if (dist < bestDist)
                    {
                        slotPositionX = slot.GlobalPosition.X;
                        bestDist = dist;
                        found = true;
                    }
                }
            }
        }
        if (found)
        {
            await TaskHelper.RunSafely(slotsContainer.LerpToSlot(slotPositionX));
        }
        screen.EnableInput();
    }
}

/// <summary>Intercepts SaveManager.RevealEpoch for Janus chapters so clicking a glowing slot runs the official reveal/chain-break animation and persists cleanly without mutating vanilla Progress.Epochs.</summary>
public sealed class JanusStoryRevealEpochPatch : IPatchMethod
{
    public static string PatchId => "janus_story_reveal_epoch";
    public static string Description => "Persist revealed Janus story chapters when unlocked through official NEpochSlot.RevealEpoch";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(SaveManager), nameof(SaveManager.RevealEpoch),
        [typeof(string), typeof(bool)])];

    [HarmonyPrefix]
    public static bool Prefix(string epochId)
    {
        if (!JanusStoryView.AllEpochIds.Contains(epochId))
            return true;
        JanusStoryProgress.MarkRevealed(epochId);
        return false;
    }
}

/// <summary>Show the Timeline red notification dot for newly unlocked Janus chapters without locking other main menu buttons.</summary>
public sealed class JanusStoryMainMenuDotPatch : IPatchMethod
{
    public static string PatchId => "janus_story_main_menu_dot";
    public static string Description => "Show Timeline notification dot on main menu when new Janus story chapters unlock without forcing Timeline-only input";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NMainMenu), "UpdateTimelineButtonBehavior")];

    [HarmonyPrefix]
    public static void Prefix()
    {
        JanusStoryProgress.CleanupLegacyVanillaEpochs();
    }

    [HarmonyPostfix]
    public static void Postfix(NMainMenu __instance, NMainMenuTextButton ____timelineButton, Control ____timelineNotificationDot)
    {
        if (JanusStoryProgress.GetUnlockedCount() > 0 && ____timelineButton != null)
        {
            ____timelineButton.Visible = true;
            ____timelineButton.Enable();
        }
        if (JanusStoryProgress.HasUnrevealedUnlock() && ____timelineNotificationDot != null)
        {
            ____timelineNotificationDot.Visible = true;
        }
    }
}

/// <summary>Keep StoryModel chapter paginators aligned with Janus's revealed chapters.</summary>
public sealed class JanusStoryEpochRevealedPatch : IPatchMethod
{
    public static string PatchId => "janus_story_epoch_revealed";
    public static string Description => "Report Janus story chapter revealed status to ProgressState and SaveManager IsEpochRevealed";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(SaveManager), nameof(SaveManager.IsEpochRevealed), [typeof(string)]),
        new(typeof(ProgressState), nameof(ProgressState.IsEpochRevealed), [typeof(string)])
    ];

    [HarmonyPostfix]
    public static void Postfix(string __0, ref bool __result)
    {
        if (JanusStoryView.AllEpochIds.Contains(__0))
            __result = JanusStoryProgress.IsEpochRevealed(__0);
    }
}

/// <summary>Ensure PrevChapter/NextChapter always step cleanly one revealed Janus chapter at a time.</summary>
public sealed class JanusStoryChapterNavigationPatch : IPatchMethod
{
    public static string PatchId => "janus_story_chapter_navigation";
    public static string Description => "Resolve previous and next revealed chapters for Janus's story in NEpochInspectScreen";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(StoryModel), nameof(StoryModel.PrevChapter), [typeof(EpochModel)]),
        new(typeof(StoryModel), nameof(StoryModel.NextChapter), [typeof(EpochModel)])
    ];

    [HarmonyPostfix]
    public static void Postfix(System.Reflection.MethodBase __originalMethod, EpochModel model, ref EpochModel? __result)
    {
        if (model == null || !JanusStoryView.AllEpochIds.Contains(model.Id))
            return;

        int index = Array.IndexOf(JanusStoryView.PlayableEpochIds, model.Id);
        if (index < 0)
        {
            __result = null;
            return;
        }

        int step = __originalMethod.Name == nameof(StoryModel.NextChapter) ? 1 : -1;
        for (int i = index + step; i >= 0 && i < JanusStoryView.PlayableEpochIds.Length; i += step)
        {
            string candidateId = JanusStoryView.PlayableEpochIds[i];
            if (JanusStoryProgress.IsEpochRevealed(candidateId))
            {
                __result = EpochModel.Get(candidateId);
                return;
            }
        }
        __result = null;
    }
}

/// <summary>The native epoch inspector retains its close/pagination/unlock-animation behavior.</summary>
public sealed class JanusStoryInspectPatch : IPatchMethod
{
    public static string PatchId => "janus_story_inspect";
    public static string Description => "Add a read-story button to Janus's epoch inspector";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NEpochInspectScreen), nameof(NEpochInspectScreen.Open)),
        new(typeof(NEpochInspectScreen), "OpenViaPaginator")];

    [HarmonyPostfix]
    public static void Postfix(System.Reflection.MethodBase __originalMethod, NEpochInspectScreen __instance, EpochModel? epoch, bool ____wasRevealed)
    {
        if (epoch == null) return;
        if (JanusStoryProgress.IsEpochUnlocked(epoch.Id))
            JanusStoryProgress.MarkRevealed(epoch.Id);
        bool playRevealFade = __originalMethod.Name == nameof(NEpochInspectScreen.Open) && ____wasRevealed;
        JanusStoryView.Attach(__instance, epoch, playRevealFade);
    }
}

internal static class JanusStoryView
{
    private const string ButtonName = "JanusReadStory";
    private const string LayerName = "JanusStoryLayer";
    public const string ReaderPath = "res://JanusSpire2/scenes/story/janus_story_reader.tscn";

    public static readonly string[] PlayableEpochIds =
    [
        JanusArrivalEpoch.EpochId,
        JanusCampfireEpoch.EpochId,
        JanusDateEpoch.EpochId,
        JanusSummitEpoch.EpochId,
        JanusOathEpoch.EpochId
    ];

    public static readonly string[] AllEpochIds =
    [
        JanusArrivalEpoch.EpochId,
        JanusCampfireEpoch.EpochId,
        JanusDateEpoch.EpochId,
        JanusSummitEpoch.EpochId,
        JanusOathEpoch.EpochId,
        JanusFinaleEpoch.EpochId
    ];

    public static readonly Dictionary<string, string> ChapterMap = new()
    {
        [JanusArrivalEpoch.EpochId] = "chapter01",
        [JanusCampfireEpoch.EpochId] = "chapter02",
        [JanusDateEpoch.EpochId] = "chapter03",
        [JanusSummitEpoch.EpochId] = "chapter04",
        [JanusOathEpoch.EpochId] = "chapter05"
    };

    public static void Attach(NEpochInspectScreen inspector, EpochModel epoch, bool playRevealFade = false)
    {
        var button = inspector.GetNodeOrNull<Button>(ButtonName);
        bool isStory = ChapterMap.TryGetValue(epoch.Id, out var chapterId);
        if (button != null) button.Visible = isStory;
        if (!isStory) return;
        if (button == null)
        {
            button = new Button { Name = ButtonName, ZIndex = 20, Size = new Vector2(144, 136),
                MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            button.SetScript(ResourceLoader.Load<Script>("res://JanusSpire2/scenes/story/janus_story_entry.gd"));
            button.AddThemeStyleboxOverride("normal", new StyleBoxEmpty());
            var hover = new StyleBoxFlat { BgColor = new Color(.04f, .12f, .20f, .88f),
                BorderColor = new Color(.65f, .86f, 1f, .8f), BorderWidthBottom = 2,
                CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8,
                CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8 };
            button.AddThemeStyleboxOverride("hover", hover);
            button.AddThemeStyleboxOverride("pressed", hover);
            var icon = new TextureRect { Name = "Diary", Position = new Vector2(24, 0), Size = new Vector2(96, 96),
                Texture = ResourceLoader.Load<Texture2D>("res://JanusSpire2/images/piles/Diary.png"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore };
            button.AddChild(icon);
            var label = new Label { Name = "ReadLabel", Position = new Vector2(0, 100), Size = new Vector2(144, 36),
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore };
            label.AddThemeFontSizeOverride("font_size", 23);
            label.AddThemeColorOverride("font_color", Colors.White);
            label.AddThemeColorOverride("font_outline_color", new Color(.02f, .04f, .08f));
            label.AddThemeConstantOverride("outline_size", 4);
            button.AddChild(label);
            inspector.AddChild(button);
            button.Pressed += () => Open(inspector);
        }
        button.SetMeta("chapter_id", chapterId!);
        string language = LocManager.Instance.Language;
        var readLabel = button.GetNode<Label>("ReadLabel");
        readLabel.Text = language switch
        {
            "jpn" => "物語を読む",
            "eng" => "Read Story",
            "kor" => "스토리 읽기",
            _ => "阅读剧情"
        };
        var labelFont = FontManager.GetSubstituteFont(language, FontType.Bold)
            ?? (ResourceLoader.Exists("res://fonts/kreon_bold.ttf")
                ? ResourceLoader.Load<Font>("res://fonts/kreon_bold.ttf")
                : ResourceLoader.Load<Font>("res://JanusSpire2/fonts/kreon_bold.ttf"));
        if (labelFont != null) readLabel.AddThemeFontOverride("font", labelFont);
        if (playRevealFade)
        {
            button.Disabled = true;
            button.Modulate = new Color(1f, 1f, 1f, 0f);
            var tw = button.CreateTween();
            tw.TweenInterval(1.4);
            tw.TweenProperty(button, "modulate:a", 1f, 0.45);
            tw.TweenCallback(Callable.From(() => button.Disabled = false));
        }
        else
        {
            button.Disabled = false;
            button.Modulate = Colors.White;
        }
        // RitsuLib supplies the custom art even though the native HasRealPortrait
        // property still checks its own vanilla-only path.
        inspector.GetNodeOrNull<Label>("Mask/Portrait/PlaceholderLabel")?.Hide();
    }

    private static void Open(NEpochInspectScreen inspector)
    {
        if (inspector.GetNodeOrNull(LayerName) != null) return;
        var scene = ResourceLoader.Load<PackedScene>(ReaderPath);
        if (scene == null) return;
        var reader = scene.Instantiate<Control>();
        var layer = new CanvasLayer { Name = LayerName, Layer = 100 };
        inspector.AddChild(layer);
        layer.AddChild(reader);
        var focus = inspector.GetViewport().GuiGetFocusOwner();
        inspector.GetViewport().GuiReleaseFocus();
        bool completed = false;
        reader.Connect("closed", Callable.From(() =>
        {
            layer.QueueFree();
            if (!completed && GodotObject.IsInstanceValid(focus) && focus.IsVisibleInTree()) focus.GrabFocus();
        }));
        reader.Connect("completed", Callable.From(() =>
        {
            completed = true;
            inspector.Close(); // Preserve native timeline input, queues, and close animation.
        }));
        if (reader.HasSignal("sfx_requested"))
        {
            reader.Connect("sfx_requested", Callable.From<string>(eventPath =>
            {
                if (!string.IsNullOrEmpty(eventPath)) SfxCmd.Play(eventPath);
            }));
        }
        reader.Call("configure", LocManager.Instance.Language,
            inspector.GetNode<Button>(ButtonName).GetMeta("chapter_id").AsString());
    }
}
