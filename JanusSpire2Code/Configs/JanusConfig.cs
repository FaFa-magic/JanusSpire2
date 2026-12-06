using STS2RitsuLib;
using STS2RitsuLib.Data;
using JanusSpire2.JanusSpire2Code.Characters;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils;
using STS2RitsuLib.Utils.Persistence;
using MegaCrit.Sts2.Core.Runs;
using STS2RitsuLib.RunData;

namespace JanusSpire2.JanusSpire2Code.Configs;

public enum FjordMosaicMode
{
    手部模型,
    腿部模型
}

public enum JanusCardFrameMode
{
    卡框一,
    卡框二
}

public enum JanusCharSelectBgStyle
{
    Default = 0,
    CloudShimmer = 1,
    OathCg = 2
}

public sealed class JanusConfig
{
    public FjordMosaicMode 多人模式使用哪种模型 { get; set; } = FjordMosaicMode.手部模型;
    public bool 多人游戏使用雅努斯专属表情 { get; set; } = true;
    public JanusCardFrameMode 选用哪种卡框 { get; set; } = JanusCardFrameMode.卡框一;
    public bool 启用特殊战斗奖励界面 { get; set; } = true;
    public bool 会出现先古之民伊丽莎白女王 { get; set; } = true;
    public bool 会出现小猫的卡牌游戏事件 { get; set; } = true;
    public bool 随机生成仅限原版角色和雅努斯卡牌 { get; set; } = true;
    public JanusSkin LastPlayedSkin { get; set; } = JanusSkin.Default;
    public JanusCharSelectBgStyle CharacterSelectBg { get; set; } = JanusCharSelectBgStyle.Default;
}

public sealed class JanusGenerationRunSettings
{
    public bool OnlyBaseCharactersAndJanus { get; set; } = true;
}

public static class JanusConfigPage
{
    private const string DataKey = "JanusConfig";
    private static readonly I18N Localization = RitsuLibFramework.CreateModLocalization(
        MainFile.ModId,
        "JanusConfig",
        resourceFolders: ["JanusSpire2.Settings"]);
    private static RunSavedData<JanusGenerationRunSettings> _generationRunSettings = null!;

    public static readonly ModSettingsValueBinding<JanusConfig, FjordMosaicMode> ModelModeBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.多人模式使用哪种模型,
        static (s, v) => s.多人模式使用哪种模型 = v);
    public static readonly ModSettingsValueBinding<JanusConfig, bool> CustomMultiplayerReactionsBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.多人游戏使用雅努斯专属表情,
        static (s, v) => s.多人游戏使用雅努斯专属表情 = v);
    public static readonly ModSettingsValueBinding<JanusConfig, JanusCardFrameMode> CardFrameBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.选用哪种卡框,
        static (s, v) => s.选用哪种卡框 = v);
    public static readonly ModSettingsValueBinding<JanusConfig, bool> QueenElizabethEnabledBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.会出现先古之民伊丽莎白女王,
        static (s, v) => s.会出现先古之民伊丽莎白女王 = v);
    public static readonly ModSettingsValueBinding<JanusConfig, bool> CustomBattleRewardsBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.启用特殊战斗奖励界面,
        static (s, v) => s.启用特殊战斗奖励界面 = v);
    public static readonly ModSettingsValueBinding<JanusConfig, bool> KittenCardGameEnabledBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.会出现小猫的卡牌游戏事件,
        static (s, v) => s.会出现小猫的卡牌游戏事件 = v);
    public static readonly ModSettingsValueBinding<JanusConfig, bool> RestrictRandomGenerationBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.随机生成仅限原版角色和雅努斯卡牌,
        static (s, v) => s.随机生成仅限原版角色和雅努斯卡牌 = v);
    internal static readonly ModSettingsValueBinding<JanusConfig, JanusSkin> LastPlayedSkinBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.LastPlayedSkin,
        static (s, v) => s.LastPlayedSkin = v);
    internal static readonly ModSettingsValueBinding<JanusConfig, JanusCharSelectBgStyle> CharacterSelectBgBinding = new(
        MainFile.ModId, DataKey, SaveScope.Profile,
        static s => s.CharacterSelectBg,
        static (s, v) => s.CharacterSelectBg = v);

    public static bool RestrictRandomGeneration(IRunState runState) =>
        runState is not RunState liveRun ||
        !_generationRunSettings.TryGet(liveRun, out JanusGenerationRunSettings settings) ||
        settings.OnlyBaseCharactersAndJanus;

    public static void Register()
    {
        ModDataStore.For(MainFile.ModId).Register<JanusConfig>(
            key: DataKey, 
            fileName: "settings.json", 
            scope: SaveScope.Profile,
            defaultFactory: () => new JanusConfig(),
            autoCreateIfMissing: true);

        using (RitsuLibFramework.BeginModDataRegistration(MainFile.ModId))
        {
            _generationRunSettings = RitsuLibFramework.GetRunSavedDataStore(MainFile.ModId)
                .Register("random_generation_pool", () => new JanusGenerationRunSettings());
        }
        RitsuLibFramework.SubscribeLifecycle<RunSavedDataLobbyStagingEvent>(evt =>
        {
            if (evt.Reason != RunSavedDataLobbyStagingReason.Committing ||
                (evt.IsMultiplayer && !evt.IsHost))
            {
                return;
            }

            _generationRunSettings.Lobby.Set(evt.Lobby, new JanusGenerationRunSettings
            {
                OnlyBaseCharactersAndJanus = RestrictRandomGenerationBinding.Read()
            });
        }, replayCurrentState: false);

        RitsuLibFramework.RegisterModSettings(MainFile.ModId, page => page
            .WithTitle(Text("config.page.title", "Janus Settings"))
            .WithModDisplayName(Text("config.modDisplayName", "Janus"))
            .WithVisibleOnHostSurfaces(
                ModSettingsHostSurface.MainMenu | ModSettingsHostSurface.RunPause)
            .AddSection("general", section => section
                .WithTitle(Text("config.section.general", "General"))
                .AddChoice("mosaic_mode", Text("config.modelMode.label", "Multiplayer model"),
                    ModelModeBinding,
                    [
                        new(FjordMosaicMode.手部模型, Text("config.modelMode.hand", "Hand model")),
                        new(FjordMosaicMode.腿部模型, Text("config.modelMode.legs", "Leg model"))
                    ],
                    presentation: ModSettingsChoicePresentation.Dropdown)
                .AddToggle(
                    "custom_multiplayer_reactions",
                    Text("config.customMultiplayerReactions.label", "Use Janus emotes in multiplayer (press V)"),
                    CustomMultiplayerReactionsBinding,
                    Text("config.customMultiplayerReactions.description", "Controls the emote wheel and pop-ups on your screen. Disable to use the original emotes."))
                .AddChoice("card_frame_mode", Text("config.cardFrame.label", "Custom card frame"),
                    CardFrameBinding,
                    [
                        new(JanusCardFrameMode.卡框一, Text("config.cardFrame.first", "Frame 1")),
                        new(JanusCardFrameMode.卡框二, Text("config.cardFrame.second", "Frame 2"))
                    ],
                    presentation: ModSettingsChoicePresentation.Dropdown)
                .AddToggle(
                    "custom_battle_rewards",
                    Text("config.customBattleRewards.label", "Enable Janus battle results screen"),
                    CustomBattleRewardsBinding,
                    Text("config.customBattleRewards.description", "Local visual setting. Disable to use the original rewards screen. Applies to the next rewards screen."))
                .AddToggle(
                    "queen_elizabeth_enabled",
                    Text("config.queenElizabethEnabled.label", "Enable Queen Elizabeth (host setting; next run)"),
                    QueenElizabethEnabledBinding)
                .AddToggle(
                    "kitten_card_game_enabled",
                    Text("config.kittenCardGameEnabled.label", "Enable A Kitten's Card Game"),
                    KittenCardGameEnabledBinding)
                .AddToggle(
                    "restrict_random_generation",
                    Text("config.restrictRandomGeneration.label", "Limit four Janus cards to base-game and Janus cards (next run)"),
                    RestrictRandomGenerationBinding)));
    }

    private static ModSettingsText Text(string key, string fallback)
    {
        return ModSettingsText.I18N(Localization, key, fallback);
    }
}
