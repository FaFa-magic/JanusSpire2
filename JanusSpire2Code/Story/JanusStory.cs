using Godot;
using HarmonyLib;
using JanusSpire2.JanusSpire2Code.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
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
}

public static class JanusStoryRegistration
{
    public static void Register(ModPatcher patcher)
    {
        JanusStoryProgress.RegisterStore();
        patcher.RegisterPatch<JanusStorySlotPatch>();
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

    private static readonly ModSettingsValueBinding<JanusStoryProgressData, int> SeenStoryUnlockCountBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.SeenStoryUnlockCount,
        static (s, v) => s.SeenStoryUnlockCount = v);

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
        return progress.GetStatsForCharacter(janusId)?.TotalWins ?? 0;
    }

    /// <summary>Each victory as Janus unlocks one playable chapter (Chapters 1..5). Chapter 6 stays locked.</summary>
    public static int GetUnlockedCount()
    {
        return Math.Clamp(GetJanusWins(), 0, JanusStoryView.PlayableEpochIds.Length);
    }

    public static bool IsEpochUnlocked(string epochId)
    {
        int index = Array.IndexOf(JanusStoryView.PlayableEpochIds, epochId);
        return index >= 0 && GetUnlockedCount() > index;
    }

    public static bool HasUnseenUnlock()
    {
        int unlocked = GetUnlockedCount();
        int seen = ReadSeenCount(unlocked);
        return unlocked > seen;
    }

    public static void MarkSeen()
    {
        RegisterStore();
        int unlocked = GetUnlockedCount();
        int seen = ReadSeenCount(unlocked);
        if (seen == unlocked) return;
        SeenStoryUnlockCountBinding.Write(unlocked);
        SeenStoryUnlockCountBinding.Save();
    }

    private static int ReadSeenCount(int unlocked)
    {
        RegisterStore();
        int seen = Math.Max(0, SeenStoryUnlockCountBinding.Read());
        // If the player reset/changed profile progress so wins dropped below seen, clamp cleanly.
        if (seen > unlocked)
        {
            SeenStoryUnlockCountBinding.Write(unlocked);
            SeenStoryUnlockCountBinding.Save();
            return unlocked;
        }
        return seen;
    }
}

/// <summary>Unlocks Janus story chapters directly by Janus win count without forced reveal/scroll animations.</summary>
public sealed class JanusStorySlotPatch : IPatchMethod
{
    public static string PatchId => "janus_story_slot";
    public static string Description => "Expose Janus's story chapters on the timeline with win-based direct unlocks";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NTimelineScreen), nameof(NTimelineScreen.AddEpochSlots),
        [typeof(List<EpochSlotData>), typeof(bool)])];

    [HarmonyPrefix, HarmonyPriority(Priority.Last)]
    public static void Prefix(List<EpochSlotData> slotsToAdd, bool isAnimated)
    {
        if (isAnimated) return; // Keep the game's first-time reveal/unlock flow intact.
        slotsToAdd.RemoveAll(slot => JanusStoryView.AllEpochIds.Contains(slot.Model.Id));
        JanusStoryProgress.MarkSeen();
        foreach (var epochId in JanusStoryView.AllEpochIds)
        {
            var state = JanusStoryProgress.IsEpochUnlocked(epochId)
                ? EpochSlotState.Complete
                : EpochSlotState.NotObtained;
            slotsToAdd.Add(new EpochSlotData(epochId, state));
        }
    }
}

/// <summary>Show the Timeline red notification dot for newly unlocked Janus chapters without locking other main menu buttons.</summary>
public sealed class JanusStoryMainMenuDotPatch : IPatchMethod
{
    public static string PatchId => "janus_story_main_menu_dot";
    public static string Description => "Show Timeline notification dot on main menu when new Janus story chapters unlock without forcing Timeline-only input";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NMainMenu), "UpdateTimelineButtonBehavior")];

    [HarmonyPostfix]
    public static void Postfix(NMainMenu __instance, NMainMenuTextButton ____timelineButton, Control ____timelineNotificationDot)
    {
        if (JanusStoryProgress.GetUnlockedCount() > 0 && ____timelineButton != null)
        {
            ____timelineButton.Visible = true;
            ____timelineButton.Enable();
        }
        if (JanusStoryProgress.HasUnseenUnlock() && ____timelineNotificationDot != null)
        {
            ____timelineNotificationDot.Visible = true;
        }
    }
}

/// <summary>Keep StoryModel chapter paginators aligned with Janus's unlocked chapters.</summary>
public sealed class JanusStoryEpochRevealedPatch : IPatchMethod
{
    public static string PatchId => "janus_story_epoch_revealed";
    public static string Description => "Report Janus story chapter unlock status to ProgressState and SaveManager IsEpochRevealed";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(SaveManager), nameof(SaveManager.IsEpochRevealed), [typeof(string)]),
        new(typeof(ProgressState), nameof(ProgressState.IsEpochRevealed), [typeof(string)])
    ];

    [HarmonyPostfix]
    public static void Postfix(string id, ref bool __result)
    {
        if (JanusStoryView.AllEpochIds.Contains(id))
            __result = JanusStoryProgress.IsEpochUnlocked(id);
    }
}

/// <summary>Ensure PrevChapter/NextChapter always step cleanly one unlocked Janus chapter at a time.</summary>
public sealed class JanusStoryChapterNavigationPatch : IPatchMethod
{
    public static string PatchId => "janus_story_chapter_navigation";
    public static string Description => "Resolve previous and next unlocked chapters for Janus's story in NEpochInspectScreen";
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
            if (JanusStoryProgress.IsEpochUnlocked(candidateId))
            {
                __result = EpochModel.Get(candidateId);
                return;
            }
        }
        __result = null;
    }
}

/// <summary>The native epoch inspector retains its close/pagination behavior.</summary>
public sealed class JanusStoryInspectPatch : IPatchMethod
{
    public static string PatchId => "janus_story_inspect";
    public static string Description => "Add a read-story button to Janus's epoch inspector";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NEpochInspectScreen), nameof(NEpochInspectScreen.Open)),
        new(typeof(NEpochInspectScreen), "OpenViaPaginator")];

    [HarmonyPostfix]
    public static void Postfix(NEpochInspectScreen __instance, EpochModel epoch) => JanusStoryView.Attach(__instance, epoch);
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

    public static void Attach(NEpochInspectScreen inspector, EpochModel epoch)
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
            var font = ResourceLoader.Load<Font>("res://fonts/jpn/NotoSansCJKjp-Bold.otf");
            if (font != null) label.AddThemeFontOverride("font", font);
            button.AddChild(label);
            inspector.AddChild(button);
            button.Pressed += () => Open(inspector);
        }
        button.SetMeta("chapter_id", chapterId!);
        button.GetNode<Label>("ReadLabel").Text = LocManager.Instance.Language switch
        {
            "jpn" => "物語を読む",
            "eng" => "Read Story",
            "kor" => "스토리 읽기",
            _ => "阅读剧情"
        };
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
