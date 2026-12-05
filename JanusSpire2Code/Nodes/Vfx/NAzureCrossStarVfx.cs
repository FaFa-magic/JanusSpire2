using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.TestSupport;

namespace JanusSpire2.JanusSpire2Code.Nodes.Vfx;

/// <summary>
/// Spinning crystalline azure cross-star that locks onto the target enemy
/// and detonates into cross light flares, shockwave rings, and azure starlight shards
/// when playing Azure Cross Star ("苍蓝十字星").
/// </summary>
public partial class NAzureCrossStarVfx : Node2D
{
    private const float DetonateTime = 0.28f;
    private const float TotalDuration = 0.88f;
    private const int ShardCount = 22;

    private static readonly Color[] ShardColors =
    [
        new(0.86f, 0.98f, 1.00f, 1f),
        new(0.32f, 0.88f, 1.00f, 1f),
        new(0.18f, 0.64f, 1.00f, 1f),
        new(0.55f, 0.94f, 1.00f, 1f),
    ];

    private sealed class StarShard
    {
        public required Sprite2D Sprite { get; init; }
        public Vector2 Velocity;
        public float Drag;
        public float BaseScale;
        public float SpinSpeed;
        public float Lifetime;
        public float Phase;
    }

    private readonly List<StarShard> _shards = [];
    private Sprite2D? _outerStar;
    private Sprite2D? _innerStar;
    private Sprite2D? _coreGlow;
    private Sprite2D? _chargeRing;
    private Sprite2D? _shockRingPrimary;
    private Sprite2D? _shockRingSecondary;
    private Sprite2D? _flareH;
    private Sprite2D? _flareV;
    private Sprite2D? _flareDiagA;
    private Sprite2D? _flareDiagB;

    private float _elapsed;
    private bool _detonated;
    private bool _allowScreenShake = true;

    public static void Play(Creature target)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room)
        {
            return;
        }

        if (room.GetCreatureNode(target) is not { } creatureNode)
        {
            return;
        }

        PlayAt(creatureNode.VfxSpawnPosition, room.CombatVfxContainer, allowScreenShake: true);
    }

    public static void PlayAt(Vector2 targetGlobalPos, Node? container, bool allowScreenShake = true)
    {
        if (container is null)
        {
            return;
        }

        var vfx = new NAzureCrossStarVfx
        {
            Name = nameof(NAzureCrossStarVfx),
            GlobalPosition = targetGlobalPos,
            _allowScreenShake = allowScreenShake,
        };
        container.AddChildSafely(vfx);
        vfx.BuildVisuals();
    }

    private void BuildVisuals()
    {
        Texture2D? starTex = JanusVfxTextures.LoadTexture(JanusVfxTextures.AzureCrossStarPath);
        Texture2D softGlow = JanusVfxTextures.SoftGlow;
        Texture2D ringTex = JanusVfxTextures.ShockwaveRing;
        Texture2D flareTex = JanusVfxTextures.CrossFlareBeam;
        Texture2D sparkleTex = JanusVfxTextures.StarSparkle;
        Texture2D diamondTex = JanusVfxTextures.ConfettiDiamond;
        CanvasItemMaterial additive = JanusVfxTextures.AdditiveMaterial;

        _coreGlow = new Sprite2D
        {
            Name = "AzureCoreGlow",
            Texture = softGlow,
            Material = additive,
            Scale = Vector2.One * 0.4f,
            Modulate = new Color(0.28f, 0.85f, 1.0f, 0f),
        };
        AddChild(_coreGlow);

        _chargeRing = new Sprite2D
        {
            Name = "ChargeRing",
            Texture = ringTex,
            Material = additive,
            Scale = Vector2.One * 0.95f,
            Modulate = new Color(0.35f, 0.88f, 1.0f, 0f),
        };
        AddChild(_chargeRing);

        if (starTex is not null)
        {
            _outerStar = new Sprite2D
            {
                Name = "OuterCrossStar",
                Texture = starTex,
                Material = additive,
                Scale = Vector2.One * 0.12f,
                Modulate = new Color(0.95f, 0.99f, 1.0f, 0f),
            };
            AddChild(_outerStar);

            _innerStar = new Sprite2D
            {
                Name = "InnerCrossStar",
                Texture = starTex,
                Material = additive,
                RotationDegrees = 45f,
                Scale = Vector2.One * 0.08f,
                Modulate = new Color(0.42f, 0.92f, 1.0f, 0f),
            };
            AddChild(_innerStar);
        }

        _shockRingPrimary = new Sprite2D
        {
            Name = "BurstRingPrimary",
            Texture = ringTex,
            Material = additive,
            Visible = false,
            Scale = Vector2.One * 0.15f,
            Modulate = new Color(0.45f, 0.94f, 1.0f, 0f),
        };
        AddChild(_shockRingPrimary);

        _shockRingSecondary = new Sprite2D
        {
            Name = "BurstRingSecondary",
            Texture = ringTex,
            Material = additive,
            Visible = false,
            Scale = Vector2.One * 0.10f,
            Modulate = new Color(0.20f, 0.68f, 1.0f, 0f),
        };
        AddChild(_shockRingSecondary);

        _flareH = CreateFlare("CrossFlareH", flareTex, additive, 0f);
        _flareV = CreateFlare("CrossFlareV", flareTex, additive, 90f);
        _flareDiagA = CreateFlare("CrossFlareDiagA", flareTex, additive, 45f);
        _flareDiagB = CreateFlare("CrossFlareDiagB", flareTex, additive, -45f);

        for (int i = 0; i < ShardCount; i++)
        {
            bool isSparkle = i % 2 == 0;
            Color color = ShardColors[Rng.Chaotic.NextInt(ShardColors.Length)];
            var sprite = new Sprite2D
            {
                Name = $"AzureShard_{i}",
                Texture = isSparkle ? sparkleTex : diamondTex,
                Material = additive,
                Visible = false,
                Modulate = color,
            };
            AddChild(sprite);

            // Bias roughly half the shards along the 4 cross directions for a signature cross-star blast
            float angle = i < 12
                ? (i % 4) * (Mathf.Pi * 0.5f) + Rng.Chaotic.NextFloat(-0.22f, 0.22f)
                : Rng.Chaotic.NextFloat(0f, Mathf.Tau);
            float speed = i < 12
                ? Rng.Chaotic.NextFloat(340f, 640f)
                : Rng.Chaotic.NextFloat(190f, 460f);

            _shards.Add(new StarShard
            {
                Sprite = sprite,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Drag = Rng.Chaotic.NextFloat(3.4f, 5.2f),
                BaseScale = isSparkle
                    ? Rng.Chaotic.NextFloat(0.26f, 0.56f)
                    : Rng.Chaotic.NextFloat(0.32f, 0.64f),
                SpinSpeed = Rng.Chaotic.NextFloat(-420f, 420f),
                Lifetime = Rng.Chaotic.NextFloat(0.34f, 0.58f),
                Phase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
            });
        }
    }

    private Sprite2D CreateFlare(string name, Texture2D tex, CanvasItemMaterial additive, float rotDeg)
    {
        var flare = new Sprite2D
        {
            Name = name,
            Texture = tex,
            Material = additive,
            RotationDegrees = rotDeg,
            Visible = false,
            Modulate = new Color(0.75f, 0.96f, 1.0f, 0f),
        };
        AddChild(flare);
        return flare;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _elapsed += dt;
        if (_elapsed >= TotalDuration)
        {
            this.QueueFreeSafely();
            return;
        }

        if (_elapsed < DetonateTime)
        {
            UpdateChargePhase(_elapsed / DetonateTime);
            return;
        }

        if (!_detonated)
        {
            TriggerDetonation();
        }

        float burstElapsed = _elapsed - DetonateTime;
        float burstDuration = TotalDuration - DetonateTime;
        UpdateDetonationPhase(burstElapsed, burstDuration, dt);
    }

    private void UpdateChargePhase(float t)
    {
        // Fast accelerating spin + scale snap with brief compression just before detonation
        float spinEase = t * t * (1.25f - 0.25f * t);
        float scalePop = t < 0.78f
            ? Mathf.Lerp(0.14f, 0.58f, 1f - MathF.Pow(1f - t / 0.78f, 2.2f))
            : Mathf.Lerp(0.58f, 0.44f, (t - 0.78f) / 0.22f);
        float alphaIn = Mathf.Clamp(t / 0.25f, 0f, 1f);

        if (_outerStar is not null)
        {
            _outerStar.RotationDegrees = spinEase * 240f;
            _outerStar.Scale = Vector2.One * scalePop;
            _outerStar.Modulate = new Color(0.95f, 0.99f, 1.0f, alphaIn);
        }

        if (_innerStar is not null)
        {
            _innerStar.RotationDegrees = 45f - spinEase * 210f;
            _innerStar.Scale = Vector2.One * (scalePop * 0.64f);
            _innerStar.Modulate = new Color(0.45f, 0.94f, 1.0f, alphaIn * 0.85f);
        }

        if (_coreGlow is not null)
        {
            _coreGlow.Scale = Vector2.One * Mathf.Lerp(0.45f, 1.75f, t);
            _coreGlow.Modulate = new Color(0.20f, 0.78f, 1.0f, 0.42f * alphaIn);
        }

        if (_chargeRing is not null)
        {
            _chargeRing.Scale = Vector2.One * Mathf.Lerp(1.05f, 0.34f, t * t);
            _chargeRing.RotationDegrees = -t * 140f;
            _chargeRing.Modulate = new Color(0.38f, 0.90f, 1.0f, 0.72f * Mathf.Sin(t * Mathf.Pi));
        }
    }

    private void TriggerDetonation()
    {
        _detonated = true;

        if (_chargeRing is not null)
        {
            _chargeRing.Visible = false;
        }
        if (_shockRingPrimary is not null) _shockRingPrimary.Visible = true;
        if (_shockRingSecondary is not null) _shockRingSecondary.Visible = true;
        if (_flareH is not null) _flareH.Visible = true;
        if (_flareV is not null) _flareV.Visible = true;
        if (_flareDiagA is not null) _flareDiagA.Visible = true;
        if (_flareDiagB is not null) _flareDiagB.Visible = true;

        foreach (StarShard shard in _shards)
        {
            shard.Sprite.Visible = true;
            shard.Sprite.Position = Vector2.Zero;
        }

        if (_allowScreenShake)
        {
            NGame.Instance?.ScreenShake(ShakeStrength.VeryWeak, ShakeDuration.Short);
        }
    }

    private void UpdateDetonationPhase(float burstElapsed, float burstDuration, float dt)
    {
        float t = Mathf.Clamp(burstElapsed / burstDuration, 0f, 1f);
        float fastOut = 1f - MathF.Pow(1f - t, 3.0f);
        float starFade = Mathf.Clamp(1f - t / 0.58f, 0f, 1f);

        if (_outerStar is not null)
        {
            _outerStar.RotationDegrees = 240f + fastOut * 165f;
            _outerStar.Scale = Vector2.One * Mathf.Lerp(0.48f, 1.18f, fastOut);
            _outerStar.Modulate = new Color(1.0f, 1.0f, 1.0f, starFade * starFade);
        }

        if (_innerStar is not null)
        {
            _innerStar.RotationDegrees = -165f - fastOut * 190f;
            _innerStar.Scale = Vector2.One * Mathf.Lerp(0.35f, 0.92f, fastOut);
            _innerStar.Modulate = new Color(0.50f, 0.96f, 1.0f, starFade * 0.9f);
        }

        if (_coreGlow is not null)
        {
            float glowFade = Mathf.Clamp(1f - t / 0.58f, 0f, 1f);
            _coreGlow.Scale = Vector2.One * Mathf.Lerp(2.0f, 3.2f, fastOut);
            _coreGlow.Modulate = new Color(0.28f, 0.84f, 1.0f, 0.62f * glowFade * glowFade);
        }

        if (_shockRingPrimary is not null)
        {
            float ringAlpha = Mathf.Clamp(1f - t / 0.72f, 0f, 1f);
            _shockRingPrimary.Scale = Vector2.One * Mathf.Lerp(0.24f, 1.65f, fastOut);
            _shockRingPrimary.Modulate = new Color(0.42f, 0.90f, 1.0f, 0.78f * ringAlpha * ringAlpha);
        }

        if (_shockRingSecondary is not null)
        {
            float ringAlpha = Mathf.Clamp(1f - t / 0.85f, 0f, 1f);
            float delayedOut = 1f - MathF.Pow(1f - t, 2.1f);
            _shockRingSecondary.Scale = Vector2.One * Mathf.Lerp(0.16f, 1.24f, delayedOut);
            _shockRingSecondary.Modulate = new Color(0.18f, 0.64f, 1.0f, 0.64f * ringAlpha * ringAlpha);
        }

        float flareFade = Mathf.Clamp(1f - t / 0.52f, 0f, 1f);
        float flareLen = Mathf.Lerp(0.55f, 2.55f, fastOut);
        float flareThick = Mathf.Lerp(1.15f, 0.06f, t);
        UpdateFlare(_flareH, flareLen, flareThick, flareFade);
        UpdateFlare(_flareV, flareLen, flareThick, flareFade);
        UpdateFlare(_flareDiagA, flareLen * 0.62f, flareThick * 0.75f, flareFade * 0.78f);
        UpdateFlare(_flareDiagB, flareLen * 0.62f, flareThick * 0.75f, flareFade * 0.78f);

        foreach (StarShard shard in _shards)
        {
            if (burstElapsed >= shard.Lifetime)
            {
                shard.Sprite.Visible = false;
                continue;
            }

            float p = burstElapsed / shard.Lifetime;
            float decay = MathF.Exp(-shard.Drag * dt);
            shard.Velocity *= decay;
            shard.Sprite.Position += shard.Velocity * dt;
            shard.Sprite.RotationDegrees += shard.SpinSpeed * dt;

            float twinkle = 0.72f + 0.28f * Mathf.Sin(burstElapsed * 24f + shard.Phase);
            float alpha = Mathf.SmoothStep(1f, 0.22f, p) * twinkle;
            float scale = shard.BaseScale * Mathf.Lerp(1.15f, 0.22f, p);
            shard.Sprite.Scale = Vector2.One * scale;
            Color c = shard.Sprite.Modulate;
            shard.Sprite.Modulate = new Color(c.R, c.G, c.B, alpha);
        }
    }

    private static void UpdateFlare(Sprite2D? flare, float scaleX, float scaleY, float alpha)
    {
        if (flare is null)
        {
            return;
        }
        flare.Scale = new Vector2(scaleX, MathF.Max(0.02f, scaleY));
        flare.Modulate = new Color(0.84f, 0.98f, 1.0f, alpha * alpha);
    }
}
