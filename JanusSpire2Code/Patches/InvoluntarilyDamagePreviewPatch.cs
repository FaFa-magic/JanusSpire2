using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using STS2RitsuLib.Patching.Models;

namespace JanusSpire2.JanusSpire2Code.Patches;

public sealed class InvoluntarilyDamagePreviewPatch : IPatchMethod
{
    [ThreadStatic]
    private static int _previewDepth;

    internal static bool IsPreview => _previewDepth > 0;

    public static string PatchId => "janus_involuntarily_damage_preview";
    public static string Description => "Keep damage previews from changing pending Black Cat Seal conversions";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(CreatureCmd), nameof(CreatureCmd.GetDamageResultsPreview))];

    [HarmonyPrefix]
    public static void Prefix(out bool __state)
    {
        _previewDepth++;
        __state = true;
    }

    [HarmonyFinalizer]
    public static void Finalizer(bool __state)
    {
        if (__state)
            _previewDepth--;
    }
}
