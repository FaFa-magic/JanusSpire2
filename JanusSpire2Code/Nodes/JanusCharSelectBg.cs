using System;
using Godot;
using JanusSpire2.JanusSpire2Code.Configs;

namespace JanusSpire2.JanusSpire2Code.Nodes;

[GlobalClass]
public partial class JanusCharSelectBg : Control
{
	private const string CloudVideoPath = "res://JanusSpire2/videos/characters/char_select_bg_janus_cloud.ogv";
	private const float CloudWidth = 1920f;
	private const float CloudHeight = 1080f;
	private const float DefaultBaseScale = 0.3f;
	private static readonly Vector2 DefaultBasePosition = new(916f, 491f);
	private const float ShakeBleedFactor = 1.035f;

	private Control _defaultLayer = null!;
	private Sprite2D _defaultSprite = null!;
	private Control _cloudLayer = null!;
	private TextureRect _cloudFallback = null!;
	private VideoStreamPlayer _cloudVideo = null!;

	private VideoStream? _cachedCloudStream;
	private Tween? _crossfadeTween;
	private Window? _rootWindow;
	private Viewport? _viewport;
	private JanusCharSelectBgStyle _currentStyle = JanusCharSelectBgStyle.Default;
	private Vector2 _lastLayoutScreenSize = Vector2.Zero;
	private Transform2D _lastLayoutCombinedTransform = Transform2D.Identity;
	private bool _hasComputedLayout;

	public override void _Ready()
	{
		_defaultLayer = GetNode<Control>("DefaultLayer");
		_defaultSprite = GetNode<Sprite2D>("DefaultLayer/CharSelectBgJanus");
		_cloudLayer = GetNode<Control>("CloudLayer");
		_cloudFallback = GetNode<TextureRect>("CloudLayer/FallbackTexture");
		_cloudVideo = GetNode<VideoStreamPlayer>("CloudLayer/Live2DVideo");

		_cloudVideo.Expand = true;
		_cloudVideo.Loop = true;
		_cloudVideo.VolumeDb = -80f;

		_viewport = GetViewport();
		if (GodotObject.IsInstanceValid(_viewport))
			_viewport.SizeChanged += OnViewportSizeChanged;

		_rootWindow = GetTree()?.Root;
		if (GodotObject.IsInstanceValid(_rootWindow) && !ReferenceEquals(_rootWindow, _viewport))
			_rootWindow.SizeChanged += OnViewportSizeChanged;

		VisibilityChanged += OnVisibilityChanged;

		var initialStyle = ReadSavedStyleSafe();
		ApplyBackgroundStyle(initialStyle, animate: false);
		CallDeferred(MethodName.UpdateResponsiveLayout);
	}

	public override void _ExitTree()
	{
		_crossfadeTween?.Kill();
		_crossfadeTween = null;

		StopCloudVideo(releaseStream: true);

		if (GodotObject.IsInstanceValid(_viewport))
			_viewport!.SizeChanged -= OnViewportSizeChanged;
		if (GodotObject.IsInstanceValid(_rootWindow) && !ReferenceEquals(_rootWindow, _viewport))
			_rootWindow!.SizeChanged -= OnViewportSizeChanged;
		VisibilityChanged -= OnVisibilityChanged;
	}

	public override void _Notification(int what)
	{
		if (what == NotificationResized)
			CallDeferred(MethodName.UpdateResponsiveLayout);
	}

	public override void _Process(double delta)
	{
		if (!IsVisibleInTree())
			return;

		if (TryGetLayoutInputs(out Vector2 screenSize, out Transform2D combinedTransform) &&
			(!_hasComputedLayout ||
			 !screenSize.IsEqualApprox(_lastLayoutScreenSize) ||
			 !combinedTransform.IsEqualApprox(_lastLayoutCombinedTransform)))
		{
			UpdateResponsiveLayout();
		}
	}

	public void ApplyBackgroundStyle(JanusCharSelectBgStyle style, bool animate)
	{
		bool styleChanged = _currentStyle != style;
		_currentStyle = style;

		_crossfadeTween?.Kill();
		_crossfadeTween = null;

		bool showCloud = style == JanusCharSelectBgStyle.CloudShimmer;
		if (showCloud)
			EnsureCloudVideoPlaying();

		if (!animate || !styleChanged)
		{
			_defaultLayer.Visible = !showCloud;
			_defaultLayer.Modulate = Colors.White;
			_cloudLayer.Visible = showCloud;
			_cloudLayer.Modulate = Colors.White;
			if (!showCloud)
				StopCloudVideo(releaseStream: true);
			CallDeferred(MethodName.UpdateResponsiveLayout);
			return;
		}

		Control incoming = showCloud ? _cloudLayer : _defaultLayer;
		Control outgoing = showCloud ? _defaultLayer : _cloudLayer;

		// Place incoming on top and crossfade without exposing any dark gap underneath.
		MoveChild(outgoing, 0);
		MoveChild(incoming, 1);
		outgoing.Visible = true;
		outgoing.Modulate = Colors.White;
		incoming.Visible = true;
		incoming.Modulate = new Color(1f, 1f, 1f, 0f);

		UpdateResponsiveLayout();

		_crossfadeTween = CreateTween();
		_crossfadeTween.TweenProperty(incoming, "modulate:a", 1f, 0.22)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Cubic);
		_crossfadeTween.TweenCallback(Callable.From(() =>
		{
			if (!GodotObject.IsInstanceValid(this))
				return;

			outgoing.Visible = false;
			outgoing.Modulate = Colors.White;
			incoming.Modulate = Colors.White;
			if (!showCloud)
				StopCloudVideo(releaseStream: true);
		}));
	}

	private void OnViewportSizeChanged()
	{
		// Defer one tick so NCharacterSelectScreenBg finishes updating AnimatedBg.Scale first.
		CallDeferred(MethodName.UpdateResponsiveLayout);
	}

	private void OnVisibilityChanged()
	{
		if (!IsInsideTree() || !GodotObject.IsInstanceValid(_cloudVideo))
			return;

		if (!IsVisibleInTree())
		{
			if (_cloudVideo.IsPlaying())
				_cloudVideo.Paused = true;
		}
		else if (_currentStyle == JanusCharSelectBgStyle.CloudShimmer)
		{
			if (_cloudVideo.Stream is null)
				EnsureCloudVideoPlaying();
			else if (_cloudVideo.Paused)
				_cloudVideo.Paused = false;
			else if (!_cloudVideo.IsPlaying())
				_cloudVideo.Play();
		}
	}

	private void EnsureCloudVideoPlaying()
	{
		if (!GodotObject.IsInstanceValid(_cloudVideo))
			return;

		if (_cachedCloudStream is null && ResourceLoader.Exists(CloudVideoPath))
			_cachedCloudStream = ResourceLoader.Load<VideoStream>(CloudVideoPath);

		if (_cachedCloudStream is null)
			return;

		if (!ReferenceEquals(_cloudVideo.Stream, _cachedCloudStream))
			_cloudVideo.Stream = _cachedCloudStream;

		_cloudVideo.Loop = true;
		_cloudVideo.Paused = false;
		if (IsInsideTree() && !_cloudVideo.IsPlaying())
			_cloudVideo.Play();
	}

	private void StopCloudVideo(bool releaseStream)
	{
		if (!GodotObject.IsInstanceValid(_cloudVideo))
			return;

		if (_cloudVideo.IsPlaying())
			_cloudVideo.Stop();
		_cloudVideo.Paused = false;
		if (releaseStream)
			_cloudVideo.Stream = null;
	}

	private bool TryGetLayoutInputs(out Vector2 screenSize, out Transform2D combinedTransform)
	{
		Rect2 vpRect = GetViewportRect();
		screenSize = vpRect.Size;
		if (GetParent() is Control bgContainer)
		{
			if (bgContainer.GetParent() is Control hostControl && hostControl.Size.X > 1f && hostControl.Size.Y > 1f)
				screenSize = hostControl.Size;
			// Local-to-screen via parent transforms avoids transient ScreenShake offsets on ancestor targets.
			combinedTransform = bgContainer.GetTransform() * GetTransform();
		}
		else
		{
			combinedTransform = GetGlobalTransformWithCanvas();
		}

		return screenSize.X > 1f && screenSize.Y > 1f;
	}

	private void UpdateResponsiveLayout()
	{
		if (!IsInsideTree() || !GodotObject.IsInstanceValid(_cloudFallback) || !GodotObject.IsInstanceValid(_defaultSprite))
			return;

		if (!TryGetLayoutInputs(out Vector2 screenSize, out Transform2D combinedTransform))
			return;

		_hasComputedLayout = true;
		_lastLayoutScreenSize = screenSize;
		_lastLayoutCombinedTransform = combinedTransform;

		Transform2D inv = combinedTransform.AffineInverse();
		Vector2 c0 = inv * Vector2.Zero;
		Vector2 c1 = inv * new Vector2(screenSize.X, 0f);
		Vector2 c2 = inv * new Vector2(0f, screenSize.Y);
		Vector2 c3 = inv * screenSize;

		float minX = MathF.Min(MathF.Min(c0.X, c1.X), MathF.Min(c2.X, c3.X));
		float maxX = MathF.Max(MathF.Max(c0.X, c1.X), MathF.Max(c2.X, c3.X));
		float minY = MathF.Min(MathF.Min(c0.Y, c1.Y), MathF.Min(c2.Y, c3.Y));
		float maxY = MathF.Max(MathF.Max(c0.Y, c1.Y), MathF.Max(c2.Y, c3.Y));

		Vector2 localSize = new(MathF.Max(1f, maxX - minX), MathF.Max(1f, maxY - minY));
		Vector2 localCenter = new((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);

		// Fit 16:9 "Cloud Shimmer" media to cover the full visible viewport across 4:3, 16:10, 16:9, 21:9+.
		float cloudCoverScale = MathF.Max(localSize.X / CloudWidth, localSize.Y / CloudHeight) * ShakeBleedFactor;
		Vector2 cloudSize = new(CloudWidth * cloudCoverScale, CloudHeight * cloudCoverScale);
		float excessX = MathF.Max(0f, cloudSize.X - localSize.X);
		float excessY = MathF.Max(0f, cloudSize.Y - localSize.Y);
		// Slight upward bias on ultrawide (21:9) keeps Janus's head & eyes cleanly framed; slight left bias on 4:3 preserves face framing.
		float xAnchor = excessX > localSize.X * 0.08f ? 0.48f : 0.50f;
		float yAnchor = excessY > localSize.Y * 0.08f ? 0.42f : 0.50f;
		Vector2 cloudPos = new(minX - excessX * xAnchor, minY - excessY * yAnchor);

		_cloudFallback.Position = cloudPos;
		_cloudFallback.Size = cloudSize;
		_cloudVideo.Position = cloudPos;
		_cloudVideo.Size = cloudSize;

		// Preserve default wallpaper's original 16:9 framing while eliminating any black bars on ultrawide (21:9).
		if (_defaultSprite.Texture is { } defaultTex)
		{
			Vector2 texSize = defaultTex.GetSize();
			if (texSize.X > 1f && texSize.Y > 1f)
			{
				float minDefaultScale = MathF.Max(localSize.X / texSize.X, localSize.Y / texSize.Y) * ShakeBleedFactor;
				float targetScale = MathF.Max(DefaultBaseScale, minDefaultScale);
				_defaultSprite.Scale = Vector2.One * targetScale;

				Vector2 halfExtent = texSize * targetScale * 0.5f;
				float minCenterX = maxX - halfExtent.X;
				float maxCenterX = minX + halfExtent.X;
				float minCenterY = maxY - halfExtent.Y;
				float maxCenterY = minY + halfExtent.Y;

				float posX = minCenterX <= maxCenterX
					? Mathf.Clamp(DefaultBasePosition.X, minCenterX, maxCenterX)
					: localCenter.X;
				float posY = minCenterY <= maxCenterY
					? Mathf.Clamp(DefaultBasePosition.Y, minCenterY, maxCenterY)
					: localCenter.Y;
				_defaultSprite.Position = new Vector2(posX, posY);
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
}
