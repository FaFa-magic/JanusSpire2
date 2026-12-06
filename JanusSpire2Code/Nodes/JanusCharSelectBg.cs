using System;
using Godot;
using JanusSpire2.JanusSpire2Code.Configs;

namespace JanusSpire2.JanusSpire2Code.Nodes;

[GlobalClass]
public partial class JanusCharSelectBg : Control
{
	private const string CloudVideoPath = "res://JanusSpire2/videos/characters/char_select_bg_janus_cloud.ogv";
	private const string OathVideoPath = "res://JanusSpire2/videos/story/chapter05/oath_cg.ogv";
	private const float CloudWidth = 1920f;
	private const float CloudHeight = 1080f;
	private const float OathWidth = 1920f;
	private const float OathHeight = 1600f;
	private const float DefaultBaseScale = 0.3f;
	private static readonly Vector2 DefaultBasePosition = new(916f, 491f);
	private const float ShakeBleedFactor = 1.035f;

	private Control _defaultLayer = null!;
	private Sprite2D _defaultSprite = null!;
	private Control _cloudLayer = null!;
	private TextureRect _cloudFallback = null!;
	private VideoStreamPlayer _cloudVideo = null!;
	private Control _oathLayer = null!;
	private TextureRect _oathFallback = null!;
	private VideoStreamPlayer _oathVideo = null!;

	private VideoStream? _cachedCloudStream;
	private VideoStream? _cachedOathStream;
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
		_oathLayer = GetNode<Control>("OathLayer");
		_oathFallback = GetNode<TextureRect>("OathLayer/FallbackTexture");
		_oathVideo = GetNode<VideoStreamPlayer>("OathLayer/OathVideo");

		ConfigureVideoPlayer(_cloudVideo);
		ConfigureVideoPlayer(_oathVideo);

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

		SafeStopVideo(_cloudVideo, releaseStream: true);
		SafeStopVideo(_oathVideo, releaseStream: true);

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
		if (!Enum.IsDefined(style))
			style = JanusCharSelectBgStyle.Default;

		JanusCharSelectBgStyle previousStyle = _currentStyle;
		bool styleChanged = previousStyle != style;
		_currentStyle = style;

		_crossfadeTween?.Kill();
		_crossfadeTween = null;

		EnsureActiveVideoPlaying(style);

		if (!animate || !styleChanged)
		{
			SetExclusiveVisibleLayer(style);
			StopInactiveVideos(style);
			CallDeferred(MethodName.UpdateResponsiveLayout);
			return;
		}

		Control incoming = GetLayerForStyle(style);
		Control outgoing = GetLayerForStyle(previousStyle);

		foreach (Control layer in GetAllLayers())
		{
			if (!ReferenceEquals(layer, incoming) && !ReferenceEquals(layer, outgoing))
			{
				layer.Visible = false;
				layer.Modulate = Colors.White;
			}
		}

		// Place incoming on top and crossfade without exposing any dark gap underneath.
		MoveChild(outgoing, 0);
		MoveChild(incoming, GetChildCount() - 1);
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

			SetExclusiveVisibleLayer(_currentStyle);
			StopInactiveVideos(_currentStyle);
		}));
	}

	private static void ConfigureVideoPlayer(VideoStreamPlayer video)
	{
		video.Expand = true;
		video.Loop = true;
		video.VolumeDb = -80f;
	}

	private Control GetLayerForStyle(JanusCharSelectBgStyle style) => style switch
	{
		JanusCharSelectBgStyle.CloudShimmer => _cloudLayer,
		JanusCharSelectBgStyle.OathCg => _oathLayer,
		_ => _defaultLayer
	};

	private Control[] GetAllLayers() => [_defaultLayer, _cloudLayer, _oathLayer];

	private void SetExclusiveVisibleLayer(JanusCharSelectBgStyle activeStyle)
	{
		Control activeLayer = GetLayerForStyle(activeStyle);
		foreach (Control layer in GetAllLayers())
		{
			layer.Visible = ReferenceEquals(layer, activeLayer);
			layer.Modulate = Colors.White;
		}
	}

	private void OnViewportSizeChanged()
	{
		// Defer one tick so NCharacterSelectScreenBg finishes updating AnimatedBg.Scale first.
		CallDeferred(MethodName.UpdateResponsiveLayout);
	}

	private void OnVisibilityChanged()
	{
		if (!IsInsideTree())
			return;

		if (!IsVisibleInTree())
		{
			SafeSetVideoPaused(_cloudVideo, true);
			SafeSetVideoPaused(_oathVideo, true);
			return;
		}

		EnsureActiveVideoPlaying(_currentStyle);
	}

	private void EnsureActiveVideoPlaying(JanusCharSelectBgStyle style)
	{
		if (style == JanusCharSelectBgStyle.CloudShimmer)
			EnsureVideoPlaying(_cloudVideo, CloudVideoPath, ref _cachedCloudStream);
		else if (style == JanusCharSelectBgStyle.OathCg)
			EnsureVideoPlaying(_oathVideo, OathVideoPath, ref _cachedOathStream);
	}

	private void StopInactiveVideos(JanusCharSelectBgStyle activeStyle)
	{
		if (activeStyle != JanusCharSelectBgStyle.CloudShimmer)
			SafeStopVideo(_cloudVideo, releaseStream: true);
		if (activeStyle != JanusCharSelectBgStyle.OathCg)
			SafeStopVideo(_oathVideo, releaseStream: true);
	}

	private void EnsureVideoPlaying(VideoStreamPlayer video, string videoPath, ref VideoStream? cachedStream)
	{
		if (!GodotObject.IsInstanceValid(video))
			return;

		if (cachedStream is null && ResourceLoader.Exists(videoPath))
			cachedStream = ResourceLoader.Load<VideoStream>(videoPath);

		if (cachedStream is null)
			return;

		if (!ReferenceEquals(video.Stream, cachedStream))
			video.Stream = cachedStream;

		video.Loop = true;
		SafePlayVideo(video);
	}

	private static void SafeSetVideoPaused(VideoStreamPlayer video, bool paused)
	{
		// VideoStreamPlayer.Paused invokes Node::can_process() in Godot 4, which errors if the node is outside the tree.
		if (!GodotObject.IsInstanceValid(video) || !video.IsInsideTree())
			return;

		if (paused && !video.IsPlaying())
			return;

		if (video.Paused != paused)
			video.Paused = paused;
	}

	private static void SafePlayVideo(VideoStreamPlayer video)
	{
		if (!GodotObject.IsInstanceValid(video) || !video.IsInsideTree() || video.Stream is null)
			return;

		if (video.Paused)
			video.Paused = false;
		if (!video.IsPlaying())
			video.Play();
	}

	private static void SafeStopVideo(VideoStreamPlayer video, bool releaseStream)
	{
		if (!GodotObject.IsInstanceValid(video))
			return;

		if (video.IsPlaying())
			video.Stop();
		if (video.IsInsideTree() && video.Paused)
			video.Paused = false;
		if (releaseStream && video.Stream is not null)
			video.Stream = null;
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
		if (!IsInsideTree() ||
			!GodotObject.IsInstanceValid(_cloudFallback) ||
			!GodotObject.IsInstanceValid(_oathFallback) ||
			!GodotObject.IsInstanceValid(_defaultSprite))
		{
			return;
		}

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

		// 1. Fit 16:9 "Cloud Shimmer" media across 4:3, 16:10, 16:9, 21:9+.
		ApplyCoverLayout(
			_cloudFallback, _cloudVideo,
			CloudWidth, CloudHeight,
			minX, minY, localSize,
			wideXAnchor: 0.48f, defaultXAnchor: 0.50f,
			tallYAnchor: 0.42f, defaultYAnchor: 0.50f);

		// 2. Fit 6:5 "Oath CG" media (1152x960) keeping Janus's rose crown, sparkling eyes, and rose bouquet cleanly framed.
		float aspect = localSize.X / localSize.Y;
		float oathYAnchor = aspect >= 2.0f ? 0.30f : (aspect >= 1.55f ? 0.34f : 0.38f);
		ApplyCoverLayout(
			_oathFallback, _oathVideo,
			OathWidth, OathHeight,
			minX, minY, localSize,
			wideXAnchor: 0.50f, defaultXAnchor: 0.50f,
			tallYAnchor: oathYAnchor, defaultYAnchor: oathYAnchor);

		// 3. Preserve default wallpaper's original 16:9 framing while eliminating any black bars on ultrawide (21:9).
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

	private static void ApplyCoverLayout(
		TextureRect fallback,
		VideoStreamPlayer video,
		float mediaWidth,
		float mediaHeight,
		float minX,
		float minY,
		Vector2 localSize,
		float wideXAnchor,
		float defaultXAnchor,
		float tallYAnchor,
		float defaultYAnchor)
	{
		float coverScale = MathF.Max(localSize.X / mediaWidth, localSize.Y / mediaHeight) * ShakeBleedFactor;
		Vector2 mediaSize = new(mediaWidth * coverScale, mediaHeight * coverScale);
		float excessX = MathF.Max(0f, mediaSize.X - localSize.X);
		float excessY = MathF.Max(0f, mediaSize.Y - localSize.Y);
		float xAnchor = excessX > localSize.X * 0.08f ? wideXAnchor : defaultXAnchor;
		float yAnchor = excessY > localSize.Y * 0.08f ? tallYAnchor : defaultYAnchor;
		Vector2 mediaPos = new(minX - excessX * xAnchor, minY - excessY * yAnchor);

		fallback.Position = mediaPos;
		fallback.Size = mediaSize;
		video.Position = mediaPos;
		video.Size = mediaSize;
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
