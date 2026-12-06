using System;
using System.Collections.Generic;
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
	private const string HideUiLocKey = "JANUS_SPIRE2_CHARACTER_JANUS_CHARACTER.hideUi";
	private const string ClickSfx = "event:/sfx/ui/clicks/ui_click";
	private const string HoverSfx = "event:/sfx/ui/clicks/ui_hover";
	private const string CheckboxOnSfx = "event:/sfx/ui/clicks/ui_checkbox_on";
	private const string CheckboxOffSfx = "event:/sfx/ui/clicks/ui_checkbox_off";

	private const float DefaultRightMargin = 28f;
	private const float DefaultBottomMargin = 24f;
	private const float CompactBottomMargin = 6f;

	private static readonly JanusCharSelectBgStyle[] BgStyles =
	[
		JanusCharSelectBgStyle.Default,
		JanusCharSelectBgStyle.CloudShimmer,
		JanusCharSelectBgStyle.OathCg
	];

	private static readonly Color ArrowDefaultColor = new(0.92f, 0.92f, 0.92f, 1f);
	private static readonly Color ArrowHoverColor = new(1.20f, 1.15f, 1.02f, 1f);
	private static readonly Color ArrowPressColor = new(0.75f, 0.75f, 0.75f, 1f);
	private static readonly Color LabelCreamColor = new(1f, 0.964706f, 0.886275f, 1f);
	private static readonly Color LabelActiveGoldColor = new(1f, 0.905f, 0.62f, 1f);
	private static readonly Vector2 ArrowHoverScale = new(1.12f, 1.12f);
	private static readonly Vector2 ArrowPressScale = new(0.94f, 0.94f);
	private static readonly Vector2 CheckboxHoverScale = new(1.10f, 1.10f);
	private static readonly Vector2 CheckboxPressScale = new(0.93f, 0.93f);

	private VBoxContainer _stack = null!;
	private TextureButton _leftArrow = null!;
	private TextureButton _rightArrow = null!;
	private Label _bgLabel = null!;
	private Control _checkboxHolder = null!;
	private TextureRect _untickedIcon = null!;
	private TextureRect _tickedIcon = null!;
	private Label _hideUiLabel = null!;
	private TextureButton _hideUiHitbox = null!;
	private Font _defaultFont = null!;
	private string? _renderedLanguage;

	private Control? _hostScreen;
	private Viewport? _viewport;
	private Window? _rootWindow;
	private Tween? _leftTween;
	private Tween? _rightTween;
	private Tween? _labelTween;
	private Tween? _hideUiTween;
	private bool _interactable = true;
	private bool _uiHidden;
	private readonly List<CanvasItem> _hiddenUiNodes = [];

	public override void _Ready()
	{
		_stack = GetNode<VBoxContainer>("Stack");
		_leftArrow = GetNode<TextureButton>("Stack/BgRowFrame/ContentMargin/Row/LeftArrow");
		_rightArrow = GetNode<TextureButton>("Stack/BgRowFrame/ContentMargin/Row/RightArrow");
		_bgLabel = GetNode<Label>("Stack/BgRowFrame/ContentMargin/Row/BgLabel");
		_checkboxHolder = GetNode<Control>("Stack/HideUiRowFrame/ContentMargin/Row/CheckboxHolder");
		_untickedIcon = GetNode<TextureRect>("Stack/HideUiRowFrame/ContentMargin/Row/CheckboxHolder/Unticked");
		_tickedIcon = GetNode<TextureRect>("Stack/HideUiRowFrame/ContentMargin/Row/CheckboxHolder/Ticked");
		_hideUiLabel = GetNode<Label>("Stack/HideUiRowFrame/ContentMargin/Row/HideUiLabel");
		_hideUiHitbox = GetNode<TextureButton>("Stack/HideUiRowFrame/HideUiHitbox");
		_defaultFont = _bgLabel.GetThemeFont("font");

		ConfigureArrow(_leftArrow, -1);
		ConfigureArrow(_rightArrow, 1);
		ConfigureHideUiToggle();

		_viewport = GetViewport();
		if (GodotObject.IsInstanceValid(_viewport))
			_viewport.SizeChanged += OnViewportSizeChanged;

		_rootWindow = GetTree()?.Root;
		if (GodotObject.IsInstanceValid(_rootWindow) && !ReferenceEquals(_rootWindow, _viewport))
			_rootWindow.SizeChanged += OnViewportSizeChanged;

		RefreshLocalizedText();
		UpdateHideUiVisuals();
		CallDeferred(MethodName.UpdateSafePosition);
	}

	public override void _ExitTree()
	{
		ResetUiHidden();
		DetachHostScreenSignal();

		_leftTween?.Kill();
		_rightTween?.Kill();
		_labelTween?.Kill();
		_hideUiTween?.Kill();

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
		if (!ReferenceEquals(_hostScreen, hostScreen))
		{
			ResetUiHidden();
			DetachHostScreenSignal();
			_hostScreen = hostScreen;
			if (GodotObject.IsInstanceValid(_hostScreen))
				_hostScreen.VisibilityChanged += OnHostScreenVisibilityChanged;
		}

		Visible = true;
		RefreshLocalizedText();
		UpdateHideUiVisuals();
		SyncHostBackground(ReadSavedStyleSafe(), animate: false);
		CallDeferred(MethodName.UpdateSafePosition);
	}

	public void SetInteractable(bool interactable)
	{
		_interactable = interactable;
		if (!interactable)
			ResetUiHidden();

		if (GodotObject.IsInstanceValid(_leftArrow))
			_leftArrow.Disabled = !interactable;
		if (GodotObject.IsInstanceValid(_rightArrow))
			_rightArrow.Disabled = !interactable;
		if (GodotObject.IsInstanceValid(_hideUiHitbox))
			_hideUiHitbox.Disabled = !interactable;
		Modulate = interactable ? Colors.White : new Color(1f, 1f, 1f, 0.5f);
	}

	internal void ResetUiHidden()
	{
		if (!_uiHidden && _hiddenUiNodes.Count == 0)
			return;

		_uiHidden = false;
		RestoreHiddenUiNodes();
		UpdateHideUiVisuals();
	}

	private void OnHostScreenVisibilityChanged()
	{
		if (GodotObject.IsInstanceValid(_hostScreen) && !_hostScreen!.IsVisibleInTree())
			ResetUiHidden();
	}

	private void DetachHostScreenSignal()
	{
		if (GodotObject.IsInstanceValid(_hostScreen))
			_hostScreen!.VisibilityChanged -= OnHostScreenVisibilityChanged;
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

	private void ConfigureHideUiToggle()
	{
		_checkboxHolder.Modulate = ArrowDefaultColor;
		_checkboxHolder.PivotOffset = _checkboxHolder.CustomMinimumSize * 0.5f;

		_hideUiHitbox.Pressed += OnHideUiPressed;
		_hideUiHitbox.MouseEntered += () => OnHideUiHoverChanged(hovered: true);
		_hideUiHitbox.MouseExited += () => OnHideUiHoverChanged(hovered: false);
		_hideUiHitbox.ButtonDown += OnHideUiDown;
		_hideUiHitbox.ButtonUp += OnHideUiUp;
	}

	private void OnHideUiHoverChanged(bool hovered)
	{
		if (!_interactable || _hideUiHitbox.Disabled)
			return;

		if (hovered)
			TryPlaySfx(HoverSfx);

		_hideUiTween?.Kill();
		_hideUiTween = CreateTween().SetParallel();
		_hideUiTween.TweenProperty(_checkboxHolder, "modulate", hovered ? ArrowHoverColor : ArrowDefaultColor, hovered ? 0.08 : 0.22)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Expo);
		_hideUiTween.TweenProperty(_checkboxHolder, "scale", hovered ? CheckboxHoverScale : Vector2.One, hovered ? 0.10 : 0.22)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Expo);
	}

	private void OnHideUiDown()
	{
		if (!_interactable || _hideUiHitbox.Disabled)
			return;

		_hideUiTween?.Kill();
		_hideUiTween = CreateTween().SetParallel();
		_hideUiTween.TweenProperty(_checkboxHolder, "modulate", ArrowPressColor, 0.06);
		_hideUiTween.TweenProperty(_checkboxHolder, "scale", CheckboxPressScale, 0.08)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Cubic);
	}

	private void OnHideUiUp()
	{
		if (!_interactable || _hideUiHitbox.Disabled)
			return;

		bool hovered = _hideUiHitbox.IsHovered();
		_hideUiTween?.Kill();
		_hideUiTween = CreateTween().SetParallel();
		_hideUiTween.TweenProperty(_checkboxHolder, "modulate", hovered ? ArrowHoverColor : ArrowDefaultColor, 0.14);
		_hideUiTween.TweenProperty(_checkboxHolder, "scale", hovered ? CheckboxHoverScale : Vector2.One, 0.14)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Back);
	}

	private void OnHideUiPressed()
	{
		if (!_interactable || !IsVisibleInTree())
			return;

		SetUiHidden(!_uiHidden);
		TryPlaySfx(_uiHidden ? CheckboxOnSfx : CheckboxOffSfx);
	}

	private void SetUiHidden(bool hidden)
	{
		if (_uiHidden == hidden)
			return;

		_uiHidden = hidden;
		if (_uiHidden)
			ApplyHideHostUi();
		else
			RestoreHiddenUiNodes();

		UpdateHideUiVisuals();
	}

	private void ApplyHideHostUi()
	{
		RestoreHiddenUiNodes();
		if (!GodotObject.IsInstanceValid(_hostScreen))
			return;

		Control? bgContainer =
			_hostScreen!.GetNodeOrNull<Control>("AnimatedBg")
			?? _hostScreen.GetNodeOrNull<Control>("%AnimatedBg");

		foreach (Node child in _hostScreen.GetChildren())
		{
			if (ReferenceEquals(child, this))
				continue;

			if (child is not CanvasItem canvasItem || !canvasItem.Visible)
				continue;

			string childName = child.Name.ToString();
			if (ReferenceEquals(child, bgContainer) ||
				childName == "AnimatedBg" ||
				childName == "StaticBg" ||
				childName == "CharacterUnlockAnimationBackstop")
			{
				continue;
			}

			// On NDreadScreen, SubViewportContainer hosts AnimatedBg + GrayScaler; only hide its overlay icon if visible.
			if (child is SubViewportContainer &&
				GodotObject.IsInstanceValid(bgContainer) &&
				child.IsAncestorOf(bgContainer!))
			{
				if (child.GetNodeOrNull<CanvasItem>("SubViewport/BigRotatingContainer") is { Visible: true } rotatingOverlay)
				{
					_hiddenUiNodes.Add(rotatingOverlay);
					rotatingOverlay.Visible = false;
				}
				continue;
			}

			_hiddenUiNodes.Add(canvasItem);
			canvasItem.Visible = false;
		}

		// Clear keyboard/controller focus so hidden buttons cannot be activated by keyboard/gamepad input.
		GetViewport()?.GuiReleaseFocus();
	}

	private void RestoreHiddenUiNodes()
	{
		foreach (CanvasItem node in _hiddenUiNodes)
		{
			if (GodotObject.IsInstanceValid(node))
				node.Visible = true;
		}
		_hiddenUiNodes.Clear();
	}

	private void UpdateHideUiVisuals()
	{
		if (GodotObject.IsInstanceValid(_untickedIcon))
			_untickedIcon.Visible = !_uiHidden;
		if (GodotObject.IsInstanceValid(_tickedIcon))
			_tickedIcon.Visible = _uiHidden;
		if (GodotObject.IsInstanceValid(_hideUiLabel))
			_hideUiLabel.AddThemeColorOverride("font_color", _uiHidden ? LabelActiveGoldColor : LabelCreamColor);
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
		if (!GodotObject.IsInstanceValid(_bgLabel))
			return;

		_bgLabel.PivotOffset = _bgLabel.Size * 0.5f;
		_labelTween?.Kill();
		_labelTween = CreateTween();
		_labelTween.TweenProperty(_bgLabel, "scale", new Vector2(1.06f, 1.06f), 0.07)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Quad);
		_labelTween.TweenProperty(_bgLabel, "scale", Vector2.One, 0.14)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Back);
	}

	private void RefreshLocalizedText()
	{
		if (!GodotObject.IsInstanceValid(_bgLabel) || !GodotObject.IsInstanceValid(_hideUiLabel))
			return;

		if (LocManager.Instance is { } locale && _renderedLanguage != locale.Language)
		{
			_renderedLanguage = locale.Language;
			Font resolvedFont = FontManager.GetSubstituteFont(locale.Language, FontType.Bold) ?? _defaultFont;
			_bgLabel.AddThemeFontOverride("font", resolvedFont);
			_hideUiLabel.AddThemeFontOverride("font", resolvedFont);
		}

		_bgLabel.Text = ReadLocalizedOrFallback(SwitchBgLocKey, "切换背景");
		_hideUiLabel.Text = ReadLocalizedOrFallback(HideUiLocKey, "隐藏UI");
	}

	private static string ReadLocalizedOrFallback(string key, string fallback)
	{
		try
		{
			string localized = new LocString("characters", key).GetFormattedText();
			return string.IsNullOrWhiteSpace(localized) ? fallback : localized;
		}
		catch
		{
			return fallback;
		}
	}

	private void OnViewportSizeChanged()
	{
		CallDeferred(MethodName.UpdateSafePosition);
	}

	private void UpdateSafePosition()
	{
		if (!IsInsideTree() || !GodotObject.IsInstanceValid(_stack))
			return;

		// Keep our bottom-right stack anchored steadily while UI is hidden so it never shifts under the cursor.
		if (_uiHidden)
			return;

		Vector2 minSize = _stack.GetCombinedMinimumSize();
		float panelW = MathF.Max(minSize.X, 200f);
		float panelH = MathF.Max(minSize.Y, 94f);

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

		_stack.AnchorLeft = 1f;
		_stack.AnchorRight = 1f;
		_stack.AnchorTop = 1f;
		_stack.AnchorBottom = 1f;
		_stack.OffsetLeft = -(rightMargin + panelW);
		_stack.OffsetRight = -rightMargin;
		_stack.OffsetTop = -(bottomMargin + panelH);
		_stack.OffsetBottom = -bottomMargin;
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
