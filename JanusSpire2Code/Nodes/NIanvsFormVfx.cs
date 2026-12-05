using Godot;
using JanusSpire2.JanusSpire2Code.Nodes.Vfx;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Forms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.TestSupport;

namespace JanusSpire2.JanusSpire2Code.Nodes;

/// <summary>
/// Persistent Ianus Form presentation, hosted by the creature FormVfx holder.
/// Renders translucent feathered angel wings, soft sacred light shafts, a delicate halo,
/// and rising holy motes fitted to Janus's Spine chibi silhouette.
/// </summary>
public partial class NIanvsFormVfx : NFormVfx
{
    private static readonly string[] CandidateTorsoBones = ["body", "body_s", "torso", "chest"];

    private const int FrontMoteCount = 10;
    private const float WingBaseScale = 0.33f;
    private const float WingBaseOpacity = 0.72f;
    private const float WingGlowOpacity = 0.25f;
    private const float DefaultAnchorX = -4f;
    private const float DefaultAnchorY = -104f;
    private const float HaloOffsetY = -152f;

    private readonly struct LightShaftData
    {
        public required Sprite2D Sprite { get; init; }
        public required float BaseAlpha { get; init; }
        public required float BaseScaleX { get; init; }
        public required float Phase { get; init; }
        public required float Speed { get; init; }
    }

    private sealed class HolyMote
    {
        public required Sprite2D Sprite { get; init; }
        public float Age;
        public float Lifetime;
        public float BaseX;
        public float StartY;
        public float RiseSpeed;
        public float SwayAmp;
        public float SwayFreq;
        public float Phase;
        public float PeakScale;
        public float PeakAlpha;
    }

    private Node2D? _bodyAnchor;
    private Node2D? _leftWingPivot;
    private Node2D? _rightWingPivot;
    private Sprite2D? _leftWingSprite;
    private Sprite2D? _rightWingSprite;
    private Sprite2D? _leftWingGlow;
    private Sprite2D? _rightWingGlow;
    private Sprite2D? _backAura;
    private Sprite2D? _haloRing;
    private Node2D? _frontMotesRoot;

    private readonly List<LightShaftData> _lightShafts = [];
    private readonly List<HolyMote> _motes = [];

    private MegaSprite? _spineSprite;
    private string? _resolvedBoneName;
    private bool _boneResolved;
    private Vector2? _initialBoneLocalPos;
    private Vector2 _defaultAnchorPos = new(DefaultAnchorX, DefaultAnchorY);

    private float _elapsed;
    private float _unfoldProgress;
    private float _pulseBoost;
    private Tween? _activeTween;

    public static NIanvsFormVfx? Create(Creature target)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room)
        {
            return null;
        }

        var creatureNode = room.GetCreatureNode(target);
        if (target.Player is not { } player ||
            creatureNode is null ||
            creatureNode.Visuals.FormVfxHolder is null)
        {
            return null;
        }

        var vfx = new NIanvsFormVfx
        {
            Name = nameof(NIanvsFormVfx),
        };

        if (creatureNode.Visuals.VfxSpawnPosition is { } centerMarker)
        {
            vfx._defaultAnchorPos = centerMarker.Position + new Vector2(DefaultAnchorX, -14f);
        }

        creatureNode.Visuals.AddFormVfx(vfx);
        vfx.Initialize(player);
        vfx.SetActive(true);
        return vfx;
    }

    protected override void SetSpineSprite(MegaSprite spineSprite, Node2D sourceNode)
    {
        base.SetSpineSprite(spineSprite, sourceNode);
        _spineSprite = spineSprite;
        _resolvedBoneName = null;
        _boneResolved = false;
        _initialBoneLocalPos = null;
    }

    public override void _Ready()
    {
        BuildVisuals();
        PlayEntranceAnimation();
    }

    public override void SetActive(bool isActive)
    {
        base.SetActive(isActive);

        if (_activeTween is not null && GodotObject.IsInstanceValid(_activeTween))
        {
            _activeTween.Kill();
        }

        if (isActive)
        {
            Visible = true;
            Modulate = Colors.White;
            if (IsNodeReady())
            {
                PlayEntranceAnimation();
            }
            return;
        }

        if (IsNodeReady())
        {
            _activeTween = CreateTween().SetParallel();
            _activeTween.TweenProperty(this, "modulate:a", 0f, 0.35)
                .SetEase(Tween.EaseType.In)
                .SetTrans(Tween.TransitionType.Quad);
            _activeTween.TweenMethod(
                    Callable.From<float>(v => _unfoldProgress = v),
                    _unfoldProgress,
                    0.25f,
                    0.35)
                .SetEase(Tween.EaseType.In)
                .SetTrans(Tween.TransitionType.Quad);
        }
    }

    public override void OnEffectTriggered()
    {
        base.OnEffectTriggered();
        _pulseBoost = 1f;
    }

    public override void _Process(double delta)
    {
        if (!_isActive && Modulate.A <= 0.01f)
        {
            return;
        }

        float dt = (float)delta;
        _elapsed += dt;
        _pulseBoost = Mathf.Max(0f, _pulseBoost - dt * 1.8f);

        UpdateAnchorTracking(dt);
        UpdateWingsAndSacredLight();
        UpdateHolyMotes(dt);
    }

    private void BuildVisuals()
    {
        Texture2D? wingTexture = JanusVfxTextures.LoadTexture(JanusVfxTextures.AngelWingPath);
        Texture2D softGlow = JanusVfxTextures.SoftGlow;
        Texture2D lightShaftTex = JanusVfxTextures.LightShaft;
        Texture2D haloTex = JanusVfxTextures.HaloRing;
        Texture2D sparkleTex = JanusVfxTextures.StarSparkle;
        CanvasItemMaterial additive = JanusVfxTextures.AdditiveMaterial;

        _bodyAnchor = new Node2D
        {
            Name = "BodyAnchor",
            Position = _defaultAnchorPos,
        };
        AddChild(_bodyAnchor);

        // 1. Soft golden-white sacred light shafts descending gently behind Janus
        (float offsetX, float offsetY, float rotDeg, float scaleX, float scaleY, float alpha, float speed, float phase)[] shaftSpecs =
        [
            (-30f, -92f, -11f, 0.90f, 1.56f, 0.18f, 1.15f, 0.0f),
            (0f, -104f, 0f, 1.18f, 1.72f, 0.22f, 0.95f, 1.9f),
            (30f, -90f, 11f, 0.88f, 1.52f, 0.17f, 1.25f, 3.6f),
        ];

        foreach (var spec in shaftSpecs)
        {
            var shaft = new Sprite2D
            {
                Name = "SacredLightShaft",
                Texture = lightShaftTex,
                Material = additive,
                Position = new Vector2(spec.offsetX, spec.offsetY),
                RotationDegrees = spec.rotDeg,
                Scale = new Vector2(spec.scaleX, spec.scaleY),
                Modulate = new Color(1.0f, 0.96f, 0.82f, spec.alpha),
            };
            _bodyAnchor.AddChild(shaft);
            _lightShafts.Add(new LightShaftData
            {
                Sprite = shaft,
                BaseAlpha = spec.alpha,
                BaseScaleX = spec.scaleX,
                Phase = spec.phase,
                Speed = spec.speed,
            });
        }

        // 2. Soft warm ivory-gold halo aura behind her upper back
        _backAura = new Sprite2D
        {
            Name = "SacredBackAura",
            Texture = softGlow,
            Material = additive,
            Position = new Vector2(0f, -6f),
            Scale = new Vector2(2.35f, 2.15f),
            Modulate = new Color(1.0f, 0.95f, 0.80f, 0.34f),
        };
        _bodyAnchor.AddChild(_backAura);

        // 3. Pair of translucent feathered angel wings anchored at shoulder blades
        _leftWingPivot = new Node2D
        {
            Name = "LeftWingPivot",
            Position = new Vector2(-12f, -2f),
        };
        _rightWingPivot = new Node2D
        {
            Name = "RightWingPivot",
            Position = new Vector2(12f, -2f),
        };
        _bodyAnchor.AddChild(_leftWingPivot);
        _bodyAnchor.AddChild(_rightWingPivot);

        if (wingTexture is not null)
        {
            // Texture is 512x400 with fluffy shoulder root on left (~x=58, y=236).
            // Offset places the shoulder root cleanly at pivot (0, 0).
            var rightOffset = new Vector2(196f, -44f);
            var leftOffset = new Vector2(-196f, -44f);

            _leftWingGlow = new Sprite2D
            {
                Name = "LeftWingGlow",
                Texture = wingTexture,
                Material = additive,
                FlipH = true,
                Offset = leftOffset,
                Scale = Vector2.One * (WingBaseScale * 1.05f),
                Modulate = new Color(1.0f, 0.95f, 0.80f, WingGlowOpacity),
            };
            _leftWingSprite = new Sprite2D
            {
                Name = "LeftWing",
                Texture = wingTexture,
                FlipH = true,
                Offset = leftOffset,
                Scale = Vector2.One * WingBaseScale,
                Modulate = new Color(1.0f, 0.99f, 0.95f, WingBaseOpacity),
            };
            _leftWingPivot.AddChild(_leftWingGlow);
            _leftWingPivot.AddChild(_leftWingSprite);

            _rightWingGlow = new Sprite2D
            {
                Name = "RightWingGlow",
                Texture = wingTexture,
                Material = additive,
                FlipH = false,
                Offset = rightOffset,
                Scale = Vector2.One * (WingBaseScale * 1.05f),
                Modulate = new Color(1.0f, 0.95f, 0.80f, WingGlowOpacity),
            };
            _rightWingSprite = new Sprite2D
            {
                Name = "RightWing",
                Texture = wingTexture,
                FlipH = false,
                Offset = rightOffset,
                Scale = Vector2.One * WingBaseScale,
                Modulate = new Color(1.0f, 0.99f, 0.95f, WingBaseOpacity),
            };
            _rightWingPivot.AddChild(_rightWingGlow);
            _rightWingPivot.AddChild(_rightWingSprite);
        }

        // 4. Dainty translucent golden halo floating gently above Janus's head/crown
        _haloRing = new Sprite2D
        {
            Name = "AngelHalo",
            Texture = haloTex,
            Material = additive,
            Position = new Vector2(0f, HaloOffsetY),
            Scale = new Vector2(0.54f, 0.42f),
            Modulate = new Color(1.0f, 0.94f, 0.72f, 0.62f),
        };
        _bodyAnchor.AddChild(_haloRing);

        // 5. Foreground holy light motes drifting around her Spine silhouette (ZIndex = 2 renders in front of Visuals)
        _frontMotesRoot = new Node2D
        {
            Name = "HolyMotesFront",
            ZIndex = 2,
        };
        _bodyAnchor.AddChild(_frontMotesRoot);

        for (int i = 0; i < FrontMoteCount; i++)
        {
            var sprite = new Sprite2D
            {
                Name = $"HolyMote_{i}",
                Texture = sparkleTex,
                Material = additive,
                Modulate = new Color(1f, 0.97f, 0.84f, 0f),
            };
            _frontMotesRoot.AddChild(sprite);

            var mote = new HolyMote { Sprite = sprite };
            ResetMote(mote, staggerInitialAge: true);
            _motes.Add(mote);
        }
    }

    private void PlayEntranceAnimation()
    {
        _unfoldProgress = 0.05f;
        _pulseBoost = 0.85f;

        if (_activeTween is not null && GodotObject.IsInstanceValid(_activeTween))
        {
            _activeTween.Kill();
        }

        _activeTween = CreateTween();
        _activeTween.TweenMethod(
                Callable.From<float>(v => _unfoldProgress = v),
                0.05f,
                1.0f,
                0.58)
            .SetEase(Tween.EaseType.Out)
            .SetTrans(Tween.TransitionType.Back);

        // Soft initial radiant halo expansion burst
        if (_bodyAnchor is not null)
        {
            var burst = new Sprite2D
            {
                Name = "SacredEntranceBurst",
                Texture = JanusVfxTextures.SoftGlow,
                Material = JanusVfxTextures.AdditiveMaterial,
                Position = new Vector2(0f, -10f),
                Scale = Vector2.One * 0.6f,
                Modulate = new Color(1.0f, 0.97f, 0.84f, 0.65f),
                ZIndex = 2,
            };
            _bodyAnchor.AddChild(burst);

            Tween burstTween = CreateTween().SetParallel();
            burstTween.TweenProperty(burst, "scale", Vector2.One * 3.4f, 0.62)
                .SetEase(Tween.EaseType.Out)
                .SetTrans(Tween.TransitionType.Cubic);
            burstTween.TweenProperty(burst, "modulate:a", 0f, 0.62)
                .SetEase(Tween.EaseType.In)
                .SetTrans(Tween.TransitionType.Quad);
            burstTween.Chain().TweenCallback(Callable.From(burst.QueueFree));
        }
    }

    private void UpdateAnchorTracking(float dt)
    {
        if (_bodyAnchor is null)
        {
            return;
        }

        Vector2 targetLocal = _defaultAnchorPos;

        if (_spineSprite is not null)
        {
            if (!_boneResolved)
            {
                foreach (string bone in CandidateTorsoBones)
                {
                    if (_spineSprite.GetGlobalBoneTransform(bone).HasValue)
                    {
                        _resolvedBoneName = bone;
                        break;
                    }
                }
                _boneResolved = true;
            }

            if (_resolvedBoneName is not null &&
                _spineSprite.GetGlobalBoneTransform(_resolvedBoneName) is { } boneTransform)
            {
                Vector2 localBone = ToLocal(boneTransform.Origin);
                _initialBoneLocalPos ??= localBone;
                Vector2 boneDelta = localBone - _initialBoneLocalPos.Value;
                boneDelta.X = Mathf.Clamp(boneDelta.X, -42f, 42f);
                boneDelta.Y = Mathf.Clamp(boneDelta.Y, -42f, 42f);
                targetLocal = _defaultAnchorPos + boneDelta;
            }
        }

        float blend = Mathf.Clamp(dt * 12f, 0f, 1f);
        _bodyAnchor.Position = _bodyAnchor.Position.Lerp(targetLocal, blend);
    }

    private void UpdateWingsAndSacredLight()
    {
        float unfold = Mathf.Clamp(_unfoldProgress, 0f, 1.25f);
        float alphaFactor = Mathf.Clamp(unfold, 0f, 1f);
        float flapWave = Mathf.Sin(_elapsed * 2.15f);
        float breatheWave = Mathf.Sin(_elapsed * 1.45f + 0.7f);
        float pulse = _pulseBoost;

        float flutterDeg = flapWave * (5.2f + pulse * 5.0f) + (1f - alphaFactor) * 32f;
        float floatY = breatheWave * 3.2f;
        float wingScale = WingBaseScale * Mathf.Lerp(0.32f, 1f, unfold) * (1f + breatheWave * 0.028f + pulse * 0.08f);

        if (_leftWingPivot is not null)
        {
            _leftWingPivot.Position = new Vector2(-14f, -2f + floatY);
            _leftWingPivot.RotationDegrees = -flutterDeg;
        }
        if (_rightWingPivot is not null)
        {
            _rightWingPivot.Position = new Vector2(14f, -2f + floatY);
            _rightWingPivot.RotationDegrees = flutterDeg;
        }

        float mainAlpha = WingBaseOpacity * alphaFactor * (0.94f + 0.06f * breatheWave);
        float glowAlpha = (WingGlowOpacity + pulse * 0.24f) * alphaFactor;

        if (_leftWingSprite is not null)
        {
            _leftWingSprite.Scale = Vector2.One * wingScale;
            _leftWingSprite.Modulate = new Color(1.0f, 0.99f, 0.95f, mainAlpha);
        }
        if (_rightWingSprite is not null)
        {
            _rightWingSprite.Scale = Vector2.One * wingScale;
            _rightWingSprite.Modulate = new Color(1.0f, 0.99f, 0.95f, mainAlpha);
        }
        if (_leftWingGlow is not null)
        {
            _leftWingGlow.Scale = Vector2.One * (wingScale * 1.05f);
            _leftWingGlow.Modulate = new Color(1.0f, 0.95f, 0.78f, glowAlpha);
        }
        if (_rightWingGlow is not null)
        {
            _rightWingGlow.Scale = Vector2.One * (wingScale * 1.05f);
            _rightWingGlow.Modulate = new Color(1.0f, 0.95f, 0.78f, glowAlpha);
        }

        if (_backAura is not null)
        {
            float auraScale = (1f + breatheWave * 0.07f + pulse * 0.25f) * Mathf.Lerp(0.4f, 1f, alphaFactor);
            _backAura.Scale = new Vector2(2.35f, 2.15f) * auraScale;
            _backAura.Modulate = new Color(1.0f, 0.95f, 0.80f, (0.24f + breatheWave * 0.04f + pulse * 0.16f) * alphaFactor);
        }

        foreach (LightShaftData shaft in _lightShafts)
        {
            float shimmer = 0.5f + 0.5f * Mathf.Sin(_elapsed * shaft.Speed + shaft.Phase);
            shaft.Sprite.Scale = new Vector2(
                shaft.BaseScaleX * (0.92f + 0.16f * shimmer),
                shaft.Sprite.Scale.Y);
            shaft.Sprite.Modulate = new Color(
                1.0f,
                0.96f,
                0.82f,
                (shaft.BaseAlpha * (0.72f + 0.42f * shimmer) + pulse * 0.12f) * alphaFactor);
        }

        if (_haloRing is not null)
        {
            _haloRing.Position = new Vector2(0f, HaloOffsetY + Mathf.Sin(_elapsed * 1.85f) * 3.8f);
            _haloRing.RotationDegrees = Mathf.Sin(_elapsed * 1.25f) * 2.8f;
            float haloScale = Mathf.Lerp(0.35f, 1f, alphaFactor) * (1f + pulse * 0.12f);
            _haloRing.Scale = new Vector2(0.54f, 0.42f) * haloScale;
            _haloRing.Modulate = new Color(1.0f, 0.95f, 0.74f, (0.58f + breatheWave * 0.08f + pulse * 0.22f) * alphaFactor);
        }
    }

    private void UpdateHolyMotes(float dt)
    {
        float alphaFactor = Mathf.Clamp(_unfoldProgress, 0f, 1f);
        foreach (HolyMote mote in _motes)
        {
            mote.Age += dt;
            if (mote.Age >= mote.Lifetime)
            {
                ResetMote(mote, staggerInitialAge: false);
            }

            float t = mote.Age / mote.Lifetime;
            float env = Mathf.Sin(t * Mathf.Pi);
            float twinkle = 0.72f + 0.28f * Mathf.Sin(_elapsed * 6.5f + mote.Phase);
            float x = mote.BaseX + Mathf.Sin(_elapsed * mote.SwayFreq + mote.Phase) * mote.SwayAmp;
            float y = mote.StartY - mote.Age * mote.RiseSpeed;

            mote.Sprite.Position = new Vector2(x, y);
            mote.Sprite.Scale = Vector2.One * (mote.PeakScale * (0.55f + 0.45f * env));
            mote.Sprite.Modulate = new Color(1.0f, 0.97f, 0.85f, mote.PeakAlpha * env * twinkle * alphaFactor);
        }
    }

    private static void ResetMote(HolyMote mote, bool staggerInitialAge)
    {
        mote.Lifetime = Rng.Chaotic.NextFloat(1.9f, 3.2f);
        mote.Age = staggerInitialAge ? Rng.Chaotic.NextFloat(0f, mote.Lifetime) : 0f;
        mote.BaseX = Rng.Chaotic.NextFloat(-72f, 72f);
        mote.StartY = Rng.Chaotic.NextFloat(-12f, 88f);
        mote.RiseSpeed = Rng.Chaotic.NextFloat(22f, 44f);
        mote.SwayAmp = Rng.Chaotic.NextFloat(6f, 18f);
        mote.SwayFreq = Rng.Chaotic.NextFloat(1.4f, 2.8f);
        mote.Phase = Rng.Chaotic.NextFloat(0f, Mathf.Tau);
        mote.PeakScale = Rng.Chaotic.NextFloat(0.18f, 0.36f);
        mote.PeakAlpha = Rng.Chaotic.NextFloat(0.42f, 0.78f);
    }
}
