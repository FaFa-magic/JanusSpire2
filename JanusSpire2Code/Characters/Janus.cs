using Godot;
using JanusSpire2.JanusSpire2Code.Audio;
using JanusSpire2.JanusSpire2Code.Configs;
using JanusSpire2.JanusSpire2Code.Nodes;
using JanusSpire2.JanusSpire2Code.Nodes.UI;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;
using STS2RitsuLib.Scaffolding.Godot;
using STS2RitsuLib.Scaffolding.Visuals.StateMachine;

namespace JanusSpire2.JanusSpire2Code.Characters;

[RegisterCharacter]
public class JanusCharacter : ModCharacterTemplate<JanusCardPool, JanusRelicPool, JanusPotionPool>
{
	public override Color NameColor => new("#9FDCFA");
	public override Color EnergyLabelOutlineColor => new Color("7BABC2");
	public override Color MapDrawingColor => new("#9FDCFA");

	public const string CharacterId = "Janus";
	public const string CharacterColor = "Janus_blue";
	public virtual JanusSkin CurrentSkin => JanusSkin.Default;
	public JanusSkinDefinition CurrentSkinDefinition => JanusSkinManager.GetDefinition(CurrentSkin);
	public override CharacterGender Gender => CharacterGender.Feminine;
	
	public override int StartingHp => 70;
	public override int StartingGold => 99;
	
	public const string SpeechBubbleTexturePath = "res://JanusSpire2/images/vfx/janus_speech_bubble.png";
	public override Color DialogueColor => new("#234B78");
	public override VfxColor SpeechBubbleColor => VfxColor.Blue;
	public override Color RemoteTargetingLineColor => new("#AAAAAA");
	public override Color RemoteTargetingLineOutline => Colors.Black;
	
	 public override CharacterAssetProfile AssetProfile => CharacterAssetProfiles.Merge(
        CharacterAssetProfiles.Ironclad(),
        new(
            Scenes: new(
                // 人物模型tscn路径。
                VisualsPath: "res://JanusSpire2/scenes/characters/Janus.tscn",
                // 能量表盘tscn路径。
                EnergyCounterPath: "res://JanusSpire2/scenes/vfx/janus_energy_counter.tscn",
                // 商店人物场景。
                MerchantAnimPath: CurrentSkinDefinition.MerchantAnimPath,
                // 篝火休息场景。
                RestSiteAnimPath: CurrentSkinDefinition.RestSiteAnimPath
            ),
            Ui: new(
                // 人物头像路径。
                IconTexturePath: "res://JanusSpire2/images/characters/character_icon_janus.png",
                // 人物头像2号带边框。
                IconPath: "res://JanusSpire2/scenes/characters/Janus_icon.tscn",
                // 人物选择背景。
                CharacterSelectBgPath: "res://JanusSpire2/scenes/characters/char_select_bg_Janus.tscn",
                // 人物选择图标。
                CharacterSelectIconPath: "res://JanusSpire2/images/characters/char_select_janus.png",
                // 人物选择图标-锁定状态。
                CharacterSelectLockedIconPath: "res://JanusSpire2/images/characters/char_select_janus_locked.png",
                // 人物选择过渡动画。
                CharacterSelectTransitionPath: "res://materials/transitions/janus_spire2_character_janus_character_transition_mat.tres",
                // 地图上的角色标记图标、表情轮盘上的角色头像
                MapMarkerPath: "res://JanusSpire2/images/characters/map_marker_janus.png"
            ),
            Vfx: new(
                // 卡牌拖尾场景。
                TrailPath: "res://JanusSpire2/scenes/vfx/card_trail_janus.tscn"
            ),
            Spine: new(
	            // 七套独立骨架通过角色资源 Profile 切换，战斗场景只需维护一份。
	            CombatSkeletonDataPath: CurrentSkinDefinition.SpineSkeletonDataPath
	        ),
            Audio: new(
                AttackSfx: JanusAudio.AttackEvent,
                CastSfx: JanusAudio.CastEvent,
                DeathSfx: JanusAudio.DeathEvent,
                CharacterSelectSfx: JanusAudio.CharacterSelectEvent,
                CharacterTransitionSfx: JanusAudio.CharacterTransitionEvent
            ),
            Multiplayer: new(
	            // 多人模式-手指。
	            ArmPointingTexturePath: JanusConfigPage.ModelModeBinding.Read() == FjordMosaicMode.手部模型
		            ? "res://JanusSpire2/images/characters/hands/multiplayer_hand_janus_point.png"
		            : "res://JanusSpire2/images/characters/feet/multiplayer_foot_janus_point.png",
	            // 多人模式剪刀石头布-石头。
	            ArmRockTexturePath: JanusConfigPage.ModelModeBinding.Read() == FjordMosaicMode.手部模型
		            ? "res://JanusSpire2/images/characters/hands/multiplayer_hand_janus_rock.png"
		            : "res://JanusSpire2/images/characters/feet/multiplayer_foot_janus_rock.png",
	            // 多人模式剪刀石头布-布。
	            ArmPaperTexturePath: JanusConfigPage.ModelModeBinding.Read() == FjordMosaicMode.手部模型
		            ? "res://JanusSpire2/images/characters/hands/multiplayer_hand_janus_paper.png"
		            : "res://JanusSpire2/images/characters/feet/multiplayer_foot_janus_paper.png",
	            // 多人模式剪刀石头布-剪刀。
	            ArmScissorsTexturePath: JanusConfigPage.ModelModeBinding.Read() == FjordMosaicMode.手部模型
		            ? "res://JanusSpire2/images/characters/hands/multiplayer_hand_janus_scissors.png"
		            : "res://JanusSpire2/images/characters/feet/multiplayer_foot_janus_scissors.png"
            ),
            // VisualCues: null, // 帧动画静态图人物使用，查看角色动画一章
            // WorldProceduralVisuals: null,
            VanillaCardVisualOverrides: [
	            new ("BAD_LUCK", new(
		            "res://JanusSpire2/images/cards/BadLuck.png"
	            ))
            ],
            VanillaRelicVisualOverrides: [
                new (CharacterOwnedVanillaRelicModelId.YummyCookie, new(
	                "res://JanusSpire2/images/relics/packed/YummyCookie_Janus.png",
	                "res://JanusSpire2/images/relics/outline/YummyCookie_Janus.png",
	                "res://JanusSpire2/images/relics/big/YummyCookie_Janus.png"
	                )) // 美味饼干覆盖
            ]
            // VanillaPotionVisualOverrides: []
        ));
	
	 protected override IEnumerable<string> ExtraAssetPaths =>
		 new[]
		 {
			 "res://JanusSpire2/images/packed/sprite_fonts/Janus_energy_icon.png",
			 "res://JanusSpire2/images/vfx/ianvs_white_flower.png",
			 SpeechBubbleTexturePath,
			 "res://JanusSpire2/images/enchantments/HallucinationEnchantment.png"
		 }.Concat(JanusReactions.AssetPaths).Concat(JanusConfigPage.CustomBattleRewardsBinding.Read()
			 ? JanusBattleRewardsAssets.ForSkin((int)CurrentSkin)
			 : Array.Empty<string>());

	 // 攻击和施法动画延迟，以对齐动画
	 public override float AttackAnimDelay => 0f;
	 public override float CastAnimDelay => 0f;

	 // 如果你的人物不需要时间线小故事，加上这句。
	 public override bool RequiresEpochAndTimeline => false;

	 // 结算画面会直接创建视觉节点，不经过 NCreature._Ready 的战斗骨骼替换。
	 protected override NCreatureVisuals? TryCreateCreatureVisuals()
	 {
		 var visuals = RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(AssetProfile.Scenes!.VisualsPath!);
		 if (visuals is null || CurrentSkin == JanusSkin.Default)
			 return visuals;

		 var spineNode = visuals.GetNodeOrNull<Node2D>("%Visuals");
		 if (!GodotObject.IsInstanceValid(spineNode) || spineNode.GetClass() != MegaSprite.spineClassName)
			 return visuals;

		 var skeletonData = ResourceLoader.Load<Resource>(CurrentSkinDefinition.SpineSkeletonDataPath);
		 if (skeletonData is not null)
			 new MegaSprite((Variant)(GodotObject)spineNode).SetSkeletonDataRes(new MegaSkeletonDataResource(skeletonData));

		 return visuals;
	 }

	 // 将游戏的通用角色动作映射到这批 Spine 文件中的实际动画名。
	 protected override CreatureAnimator? SetupCustomCreatureAnimator(MegaSprite controller)
	 {
		 var animator = ModAnimStateMachines.Standard(
			 controller,
			 idleName: "normal",
			 deadName: "dead",
			 hitName: "touch",
			 attackName: "attack",
			 castName: "attack_left",
			 relaxedName: "sleep");
		 // Register both names even before RitsuLib swaps in the selected skeleton.
		 // The scene-owned idle controller filters against that final skin's animations.
		 foreach (string animation in NJanusIdleAnimation.AnimationNames)
			 animator.AddAnyState(NJanusIdleAnimation.TriggerPrefix + animation,
				 new AnimState(animation) { NextState = new AnimState("normal", true) });
		 return animator;
	 }
	 
	 public override List<string> GetArchitectAttackVfx() => [
		 "vfx/vfx_starry_impact",
		 "vfx/vfx_attack_slash",
		 "vfx/vfx_attack_lightning",
		 "vfx/vfx_heavy_blunt",
		 "vfx/vfx_attack_blunt"
	 ];
}
