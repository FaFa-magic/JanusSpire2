using HarmonyLib;
using JanusSpire2.JanusSpire2Code.Characters;
using JanusSpire2.JanusSpire2Code.Configs;
using JanusSpire2.JanusSpire2Code.Nodes;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.DailyRun;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.Patching.Models;

namespace JanusSpire2.JanusSpire2Code.Patches;

public sealed class JanusDailySkinSetupPatch : IPatchMethod
{
    [ThreadStatic]
    private static StartRunLobby? _setupLobby;
    internal static StartRunLobby? SetupLobby => _setupLobby;

    public static string PatchId => "janus_daily_skin_setup";
    public static string Description => "Preserve Janus outfits while the official daily setup rolls characters";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(NDailyRunScreen), "SetupLobbyParams", [typeof(StartRunLobby)])];

    [HarmonyPrefix]
    public static void Prefix(NDailyRunScreen __instance, StartRunLobby lobby, out StartRunLobby? __state)
    {
        __state = _setupLobby;
        _setupLobby = lobby;
        JanusSkinSelectPanelController.BeginSelection(__instance);
    }

    [HarmonyFinalizer]
    public static void Finalizer(StartRunLobby? __state) => _setupLobby = __state;

    internal static CharacterModel ResolveSkin(CharacterModel rolled, CharacterModel? current)
    {
        if (rolled is not JanusCharacter { CurrentSkin: JanusSkin.Default } janus)
            return rolled;
        return current is JanusCharacter selected ? selected :
            JanusSkinSelectPanel.ResolvePreferredSkin(JanusConfigPage.LastPlayedSkinBinding.Read(), janus);
    }
}

public sealed class JanusDailySkinPanelPatch : IPatchMethod
{
    public static string PatchId => "janus_daily_skin_panel";
    public static string Description => "Display the local daily player's synchronized Janus outfit selector";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
    [
        new(typeof(NDailyRunScreen), "InitializeDisplay", Type.EmptyTypes),
        new(typeof(NDailyRunScreen), nameof(NDailyRunScreen.PlayerChanged))
    ];

    [HarmonyPostfix]
    public static void Postfix(NDailyRunScreen __instance, StartRunLobby? ____lobby) =>
        JanusSkinSelectPanelController.Refresh(__instance, ____lobby);
}

public sealed class JanusDailySkinAscensionPatch : IPatchMethod
{
    public static string PatchId => "janus_daily_skin_ascension";
    public static string Description => "Keep the daily challenge's assigned ascension when selecting a Janus outfit";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(StartRunLobby), "SetSingleplayerAscensionAfterCharacterChanged", [typeof(ModelId), typeof(bool)])];

    [HarmonyPrefix]
    public static bool Prefix(StartRunLobby __instance) =>
        __instance.GameMode != GameMode.Daily || __instance.LocalPlayer.character is not JanusCharacter;
}

public sealed class JanusDailySaveSkinPatch : IPatchMethod
{
    public static string PatchId => "janus_daily_save_skin";
    public static string Description => "Remember the local Janus outfit when a daily run begins";
    public static bool IsCritical => false;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(NDailyRunScreen), nameof(NDailyRunScreen.BeginRun))];

    [HarmonyPrefix]
    public static void Prefix(StartRunLobby? ____lobby)
    {
        if (____lobby?.LocalPlayer.character is JanusCharacter skin)
            JanusSavePreferredSkinPatch.RememberSkin(skin, skin);
    }
}

public sealed class JanusSkinModifierCharactersPatch : IPatchMethod
{
    public static string PatchId => "janus_skin_modifier_characters";
    public static string Description => "Treat Janus outfits as one character when rolling daily and custom modifiers";
    public static bool IsCritical => true;
    public static ModPatchTarget[] GetTargets() =>
        [new(typeof(ModifierModel), nameof(ModifierModel.Pick2Good1Bad))];

    [HarmonyPrefix]
    public static void Prefix(ref IEnumerable<CharacterModel> excludedCharacters) =>
        excludedCharacters = excludedCharacters.Select(character => character is JanusSkinVariant
            ? ModelDb.Character<JanusCharacter>() : character).ToArray();
}
