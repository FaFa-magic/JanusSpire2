using Godot;
using HarmonyLib;
using JanusSpire2.JanusSpire2Code.Characters;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using STS2RitsuLib.Patching.Models;

namespace JanusSpire2.JanusSpire2Code.Patches;

internal static class JanusSpeechBubbleState
{
    internal static readonly StringName CustomBubbleMeta = new("janus_custom_speech_bubble");
}

public sealed class JanusSpeechBubbleCreatePatch : IPatchMethod
{
    public static string PatchId => "janus_speech_bubble_create";
    public static string Description => "Tag combat/Architect speech bubbles spoken by Janus for custom blue bubble styling";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NSpeechBubbleVfx), nameof(NSpeechBubbleVfx.Create),
            [typeof(string), typeof(Creature), typeof(double), typeof(VfxColor)])
    ];

    [HarmonyPostfix]
    public static void Postfix(Creature speaker, NSpeechBubbleVfx? __result)
    {
        if (__result == null || speaker?.Player?.Character is not JanusCharacter)
        {
            return;
        }

        __result.SetMeta(JanusSpeechBubbleState.CustomBubbleMeta, true);
    }
}

public sealed class JanusSpeechBubbleStylePatch : IPatchMethod
{
    public static string PatchId => "janus_speech_bubble_style";
    public static string Description => "Apply Janus's custom blue painterly speech bubble texture and readable text insets";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NSpeechBubbleVfx), nameof(NSpeechBubbleVfx._Ready))
    ];

    [HarmonyPostfix]
    public static void Postfix(
        NSpeechBubbleVfx __instance,
        Sprite2D? ____bubble,
        Sprite2D? ____shadow,
        MegaRichTextLabel? ____label)
    {
        if (!__instance.HasMeta(JanusSpeechBubbleState.CustomBubbleMeta) ||
            ____bubble == null ||
            !GodotObject.IsInstanceValid(____bubble) ||
            !ResourceLoader.Exists(JanusCharacter.SpeechBubbleTexturePath))
        {
            return;
        }

        Texture2D? texture = ResourceLoader.Load<Texture2D>(JanusCharacter.SpeechBubbleTexturePath);
        if (texture == null)
        {
            return;
        }

        // Bypass vanilla HSV recolor shader so the bespoke sapphire/silver-rim palette renders as authored.
        ____bubble.Material = null;
        ____bubble.Texture = texture;
        if (____shadow != null && GodotObject.IsInstanceValid(____shadow))
        {
            ____shadow.Texture = texture;
        }

        // Keep dialogue text comfortably inside the painted silver inner contour with crisp contrast.
        if (____label != null && GodotObject.IsInstanceValid(____label))
        {
            ____label.OffsetLeft = -70f;
            ____label.OffsetRight = 194f;
            ____label.OffsetTop = -128f;
            ____label.OffsetBottom = -6f;
            ____label.AddThemeColorOverride("default_color", new Color("FFF9EE"));
            ____label.AddThemeColorOverride("font_shadow_color", new Color(0.02f, 0.06f, 0.14f, 0.72f));
        }
    }
}
