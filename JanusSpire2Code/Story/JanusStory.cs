using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Screens.Timeline;
using MegaCrit.Sts2.Core.Timeline;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Patching.Models;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Timeline.Scaffolding;

namespace JanusSpire2.JanusSpire2Code.Story;

[RegisterStory]
public sealed class JanusHomewardStory : ModStoryTemplate
{
    protected override string StoryKey => "janus_homeward";
}

[RegisterEpoch]
[RegisterStoryEpoch(typeof(JanusHomewardStory))]
[AutoTimelineSlotAfterColumn(EpochEra.Invitation0)]
public sealed class JanusArrivalEpoch : ModEpochTemplate
{
    public const string EpochId = "JANUS_ARRIVAL_EPOCH";
    public override string Id => EpochId;
    public override string StoryId => "janus_homeward";
    public override EpochAssetProfile AssetProfile => new(
        PackedPortraitPath: "res://JanusSpire2/images/story/epoch_small.png",
        BigPortraitPath: "res://JanusSpire2/images/story/epoch_big.jpg");
}

/// <summary>Always-readable story slot. No gameplay unlocks or progress-save edits.</summary>
public sealed class JanusStorySlotPatch : IPatchMethod
{
    public static string PatchId => "janus_story_slot";
    public static string Description => "Expose Janus's opening chapter on the timeline";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() => [new(typeof(NTimelineScreen), nameof(NTimelineScreen.AddEpochSlots),
        [typeof(List<EpochSlotData>), typeof(bool)])];

    [HarmonyPrefix, HarmonyPriority(Priority.Last)]
    public static void Prefix(List<EpochSlotData> slotsToAdd, bool isAnimated)
    {
        if (isAnimated) return; // Keep the game's first-time reveal/unlock flow intact.
        slotsToAdd.RemoveAll(slot => slot.Model.Id == JanusArrivalEpoch.EpochId);
        slotsToAdd.Add(new EpochSlotData(JanusArrivalEpoch.EpochId, EpochSlotState.Complete));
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

    public static void Attach(NEpochInspectScreen inspector, EpochModel epoch)
    {
        var button = inspector.GetNodeOrNull<Button>(ButtonName);
        if (button != null) button.Visible = epoch.Id == JanusArrivalEpoch.EpochId;
        if (epoch.Id != JanusArrivalEpoch.EpochId) return;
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
        reader.Call("configure", LocManager.Instance.Language);
    }
}
