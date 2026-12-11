using Godot;
using HarmonyLib;
using JanusSpire2.JanusSpire2Code.Characters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using STS2RitsuLib.Patching.Models;

namespace JanusSpire2.JanusSpire2Code.Patches;

// Interleaves brief combat exchanges into Janus's end-of-run dialogue with The Architect,
// using the same official CreatureCmd / VfxCmd primitives as TheArchitect itself.
public sealed class JanusArchitectDialogueVfxPatch : IPatchMethod
{
    public static string PatchId => "janus_architect_dialogue_vfx";
    public static string Description => "Play brief mid-dialogue attack VFX during Janus's end-of-run Architect exchange";
    public static bool IsCritical => false;

    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(TheArchitect), "PlayCurrentLine")];

    [HarmonyPostfix]
    public static void Postfix(
        TheArchitect __instance,
        AncientDialogue? ____dialogue,
        int ____currentLineIndex,
        Creature? ____architectCreature,
        ref Task __result)
    {
        if (__instance.Owner is not { } owner ||
            !LocalContext.IsMe(owner) ||
            owner.Character is not JanusCharacter ||
            ____architectCreature == null ||
            ____dialogue == null ||
            ____currentLineIndex < 0 ||
            ____currentLineIndex >= ____dialogue.Lines.Count)
        {
            return;
        }

        AncientDialogueSpeaker speaker = ____dialogue.Lines[____currentLineIndex].Speaker;
        if (____currentLineIndex == 2 && speaker == AncientDialogueSpeaker.Character)
        {
            __result = PlayJanusProbeStrikeAsync(__result, owner.Creature, ____architectCreature);
        }
        else if (____currentLineIndex == 3 && speaker == AncientDialogueSpeaker.Ancient)
        {
            __result = PlayArchitectCounterPulseAsync(__result, owner.Creature, ____architectCreature);
        }
    }

    private static async Task PlayJanusProbeStrikeAsync(
        Task originalTask,
        Creature janusCreature,
        Creature architectCreature)
    {
        await originalTask;
        try
        {
            if (NCombatRoom.Instance is not { } combatRoom || !GodotObject.IsInstanceValid(combatRoom))
            {
                return;
            }

            await Cmd.Wait(0.15f);
            await CreatureCmd.TriggerAnim(janusCreature, "Attack", 0.12f);
            if (GodotObject.IsInstanceValid(combatRoom.CombatVfxContainer))
            {
                combatRoom.CombatVfxContainer.AddChildSafely(
                    NHitSparkVfx.Create(architectCreature, requireInteractable: false));
            }
            VfxCmd.PlayOnCreatureCenter(architectCreature, VfxCmd.starryImpactVfx);
            VfxCmd.PlayOnCreatureCenter(architectCreature, VfxCmd.slashPath);
            await CreatureCmd.TriggerAnim(architectCreature, "Hit", 0f);
            NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
            await Cmd.Wait(0.25f);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[ArchitectDialogueVfx] Skipped Janus probe strike VFX: {ex.Message}");
        }
    }

    private static async Task PlayArchitectCounterPulseAsync(
        Task originalTask,
        Creature janusCreature,
        Creature architectCreature)
    {
        await originalTask;
        try
        {
            if (NCombatRoom.Instance is not { } combatRoom || !GodotObject.IsInstanceValid(combatRoom))
            {
                return;
            }

            await Cmd.Wait(0.15f);
            await CreatureCmd.TriggerAnim(architectCreature, "Attack", 0.35f);
            if (GodotObject.IsInstanceValid(combatRoom.CombatVfxContainer))
            {
                combatRoom.CombatVfxContainer.AddChildSafely(
                    NHitSparkVfx.Create(janusCreature, requireInteractable: false));
            }
            VfxCmd.PlayOnCreature(janusCreature, VfxCmd.lightningPath);
            await CreatureCmd.TriggerAnim(janusCreature, "Hit", 0f);
            NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
            await Cmd.Wait(0.25f);
        }
        catch (Exception ex)
        {
            MainFile.Logger.Warn($"[ArchitectDialogueVfx] Skipped Architect counter pulse VFX: {ex.Message}");
        }
    }
}
