using System;
using Godot;
using JanusSpire2.JanusSpire2Code.Configs;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;

namespace JanusSpire2.JanusSpire2Code.Nodes;

[GlobalClass]
public partial class JanusBgSelectPanel : Control
{
	private const string SwitchBgLocKey = "JANUS_SPIRE2_CHARACTER_JANUS_CHARACTER.switchBg";
	private const string ClickSfx = "event:/sfx/ui/clicks/ui_click";
	private const string HoverSfx = "event:/sfx/ui/clicks/ui_hover";

	private const float DefaultRightMargin = 28f;
	private const float DefaultBottomMargin = 32f;
	private const float CompactBottomMargin = 6f;

	private static readonly JanusCharSelectBgStyle[] BgStyles =
	[
		JanusCharSelectBgStyle.Default,
		JanusCharSelectBgStyle.CloudShimmer
	];

	private static readonly Color ArrowDefaultColor = new(0.92f, 0.92f, 0.92f, 1f);
	private static readonly Color ArrowHoverColor = new(1.20f, 1.15f, 1.02f, 1f);
	private static readonly Color ArrowPressColor = new(0.75f, 0.75f, 0.75f, 1f);
	private static readonly Vector2 ArrowHoverScale = new(1.12f, 1.12f);
	private static readonly Vector2 ArrowPressScale = new(0.94f, 0.94f);

	private MarginContainer _panelFrame = null!;
	private TextureButton _leftArrow = null!;
	private TextureButton _rightArrow = null!;
	private Label _label = null!;
	private Font _defaultFont = null!;
	private string? _renderedLanguage;

	private Control? _hostScreen;
	private Viewport? _viewport;
	private Window? _rootWindow;
	private Tween? _leftTween;
	private Tween? _rightTween;
	private Tween? _labelTween;
	private bool _interactable = true;

	public override void _Ready()
	{
		_panelFrame = GetNode<MarginContainer>("PanelFrame");
		_leftArrow = GetNode<TextureButton>("PanelFrame/ContentMargin/Row/LeftArrow");
		_rightArrow = GetNode<TextureButton>("PanelFrame/ContentMargin/Row/RightArrow");
		_label = GetNode<Label>("PanelFrame/ContentMargin/Row/BgLabel");
		_defaultFont = _label.GetThemeFont("font");

		ConfigureArrow(_leftArrow, -1);
		ConfigureArrow(_rightArrow, 1);

		_viewport = GetViewport();
		if (GodotObject.IsInstanceValid(_viewport))
			_viewport.SizeChanged += OnViewportSizeChanged;

		_rootWindow = GetTree()?.Root;
		if (GodotObject.IsInstanceValid(_rootWindow) && !ReferenceEquals(_rootWindow, _viewport))
			_rootWindow.SizeChanged += OnViewportSizeChanged;

		RefreshLocalizedText();
		CallDeferred(MethodName.UpdateSafePosition);
	}

	public override void _ExitTree()
	{
		_leftTween?.Kill();
		_rightTween?.Kill();
		_labelTween?.Kill();

		if (GodotObject.IsInstanceValid(_viewport))
			_viewport!.SizeChanged -= OnViewportSizeChanged;
		if (GodotObject.IsInstanceValid(_rootWindow) && !ReferenceEquals(_rootWindow, _viewport))
			_rootWindow!.SizeChanged -= OnViewportSizeChanged;
	}

	public override void _Notification(int what)
	{
		if (what == NotificationResized)
			CallDeferred(MethodName.UpdateSafePosition);
	}

	internal void ShowForScreen(Control hostScreen)
	{
		_hostScreen = hostScreen;
		Visible = true;
		RefreshLocalizedText();
		SyncHostBackground(ReadSavedStyleSafe(), animate: false);
		CallDeferred(MethodName.UpdateSafePosition);
	}

	public void SetInteractable(bool interactable)
	{
		_interactable = interactable;
		if (GodotObject.IsInstanceValid(_leftArrow))
			_leftArrow.Disabled = !interactable;
		if (GodotObject.IsInstanceValid(_rightArrow))
			_rightArrow.Disabled = !interactable;
		Modulate = interactable ? Colors.White : new Color(1f, 1f, 1f, 0.5f);
	}

	private void ConfigureArrow(TextureButton arrow, int delta)
	{
		arrow.Modulate = ArrowDefaultColor;
		arrow.PivotOffset = arrow.CustomMinimumSize * 0.5f;

		arrow.Pressed += () => OnArrowPressed(delta);
		arrow.MouseEntered += () => OnArrowHoverChanged(arrow, hovered: true, isLeft: delta < 0);
		arrow.MouseExited += () => OnArrowHoverChanged(arrow, hovered: false, isLeft: delta < 0);
		arrow.ButtonDown += () => OnArrowDown(arrow, isLeft: delta < 0);
		arrow.ButtonUp += () => OnArrowUp(arrow, isLeft: delta < 0);
	}

	private void OnArrowHoverChanged(TextureButton arrow, bool hovered, bool isLeft)
	{
		if (!_interactable || arrow.Disabled)
			return;

		if (hovered)
			TryPlaySfx(HoverSfx);

		ref Tween? tween = ref (isLeft ? ref _leftTween : ref _rightTween);
		tween?.Kill();
		tween = CreateTween().SetParallel();
		tween.TweenProperty(arrow, "modulate", hovered ? ArrowHoverColor : ArrowDefaultColor, hovered ? 0.10 : 0.25)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Expo);
		tween.TweenProperty(arrow, "scale", hovered ? ArrowHoverScale : Vector2.One, hovered ? 0.12 : 0.25)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Expo);
	}

	private void OnArrowDown(TextureButton arrow, bool isLeft)
	{
		if (!_interactable || arrow.Disabled)
			return;

		TryPlaySfx(ClickSfx);
		ref Tween? tween = ref (isLeft ? ref _leftTween : ref _rightTween);
		tween?.Kill();
		tween = CreateTween().SetParallel();
		tween.TweenProperty(arrow, "modulate", ArrowPressColor, 0.06);
		tween.TweenProperty(arrow, "scale", ArrowPressScale, 0.08)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Cubic);
	}

	private void OnArrowUp(TextureButton arrow, bool isLeft)
	{
		if (!_interactable || arrow.Disabled)
			return;

		bool hovered = arrow.IsHovered();
		ref Tween? tween = ref (isLeft ? ref _leftTween : ref _rightTween);
		tween?.Kill();
		tween = CreateTween().SetParallel();
		tween.TweenProperty(arrow, "modulate", hovered ? ArrowHoverColor : ArrowDefaultColor, 0.14);
		tween.TweenProperty(arrow, "scale", hovered ? ArrowHoverScale : Vector2.One, 0.14)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Back);
	}

	private void OnArrowPressed(int offset)
	{
		if (!_interactable || !IsVisibleInTree())
			return;

		var current = ReadSavedStyleSafe();
		int currentIndex = Array.IndexOf(BgStyles, current);
		if (currentIndex < 0)
			currentIndex = 0;

		var nextStyle = BgStyles[(currentIndex + BgStyles.Length + offset) % BgStyles.Length];
		SaveStyleSafe(nextStyle);
		SyncHostBackground(nextStyle, animate: true);
		PlayLabelPulse();
	}

	private void PlayLabelPulse()
	{
		if (!GodotObject.IsInstanceValid(_label))
			return;

		_label.PivotOffset = _label.Size * 0.5f;
		_labelTween?.Kill();
		_labelTween = CreateTween();
		_labelTween.TweenProperty(_label, "scale", new Vector2(1.06f, 1.06f), 0.07)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Quad);
		_labelTween.TweenProperty(_label, "scale", Vector2.One, 0.14)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Back);
	}

	private void RefreshLocalizedText()
	{
		if (!GodotObject.IsInstanceValid(_label))
			return;

		if (LocManager.Instance is { } locale && _renderedLanguage != locale.Language)
		{
			_renderedLanguage = locale.Language;
			_label.AddThemeFontOverride("font",
				FontManager.GetSubstituteFont(locale.Language, FontType.Bold) ?? _defaultFont);
		}

		try
		{
			string localized = new LocString("characters", SwitchBgLocKey).GetFormattedText();
			if (!string.IsNullOrWhiteSpace(localized))
				_label.Text = localized;
		}
		catch
		{
			_label.Text = "切换背景";
		}
	}

	private void OnViewportSizeChanged()
	{
		CallDeferred(MethodName.UpdateSafePosition);
	}

	private void UpdateSafePosition()
	{
		if (!IsInsideTree() || !GodotObject.IsInstanceValid(_panelFrame))
			return;

		Vector2 minSize = _panelFrame.GetCombinedMinimumSize();
		float panelW = MathF.Max(minSize.X, 200f);
		float panelH = MathF.Max(minSize.Y, 46f);

		float bottomMargin = DefaultBottomMargin;
		float rightMargin = DefaultRightMargin;

		// Keep our switcher clear of CharSelectButtons even on narrow 4:3 displays with huge modded rosters.
		if (GodotObject.IsInstanceValid(_hostScreen))
		{
			Control? buttonContainer =
				_hostScreen!.GetNodeOrNull<Control>("CharSelectButtons/ButtonContainer")
				?? _hostScreen.GetNodeOrNull<Control>("%ButtonContainer");
			if (GodotObject.IsInstanceValid(buttonContainer) && buttonContainer!.IsVisibleInTree())
			{
				Rect2 screenRect = _hostScreen.GetGlobalRect();
				Rect2 buttonsRect = buttonContainer.GetGlobalRect();
				float proposedLeft = screenRect.End.X - rightMargin - panelW;
				float proposedTop = screenRect.End.Y - bottomMargin - panelH;
				float proposedBottom = screenRect.End.Y - bottomMargin;
				bool overlapsHoriz = proposedLeft < buttonsRect.End.X + 12f;
				bool overlapsVert = proposedTop < buttonsRect.End.Y + 4f && proposedBottom > buttonsRect.Position.Y - 4f;
				if (overlapsHoriz && overlapsVert)
					bottomMargin = CompactBottomMargin;
			}
		}

		_panelFrame.AnchorLeft = 1f;
		_panelFrame.AnchorRight = 1f;
		_panelFrame.AnchorTop = 1f;
		_panelFrame.AnchorBottom = 1f;
		_panelFrame.OffsetLeft = -(rightMargin + panelW);
		_panelFrame.OffsetRight = -rightMargin;
		_panelFrame.OffsetTop = -(bottomMargin + panelH);
		_panelFrame.OffsetBottom = -bottomMargin;
	}

	private void SyncHostBackground(JanusCharSelectBgStyle style, bool animate)
	{
		if (!GodotObject.IsInstanceValid(_hostScreen))
			return;

		Control? bgContainer =
			_hostScreen!.GetNodeOrNull<Control>("AnimatedBg")
			?? _hostScreen.GetNodeOrNull<Control>("%AnimatedBg");
		if (!GodotObject.IsInstanceValid(bgContainer))
			return;

		foreach (Node child in bgContainer!.GetChildren())
		{
			if (child is JanusCharSelectBg janusBg)
			{
				janusBg.ApplyBackgroundStyle(style, animate);
				return;
			}
		}
	}

	private static JanusCharSelectBgStyle ReadSavedStyleSafe()
	{
		try
		{
			return JanusConfigPage.CharacterSelectBgBinding.Read();
		}
		catch
		{
			return JanusCharSelectBgStyle.Default;
		}
	}

	private static void SaveStyleSafe(JanusCharSelectBgStyle style)
	{
		try
		{
			JanusConfigPage.CharacterSelectBgBinding.Write(style);
			JanusConfigPage.CharacterSelectBgBinding.Save();
		}
		catch
		{
			// Ignore persistence errors outside full STS2 runtime (e.g. standalone preview).
		}
	}

	private static void TryPlaySfx(string sfxPath)
	{
		try
		{
			SfxCmd.Play(sfxPath);
		}
		catch
		{
			// Ignore missing FMOD audio bank in standalone Godot preview.
		}
	}
}
