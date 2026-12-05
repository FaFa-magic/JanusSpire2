using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.TestSupport;

namespace JanusSpire2.JanusSpire2Code.Nodes.Vfx;

/// <summary>
/// Celestial prayer VFX for Angel Prayer ("天使的祈愿"):
/// counter-rotating starlight clock rings, a fleeting translucent wing-flash,
/// a starlit prayer beam, and ascending prismatic wish-stars evoking an extra-turn time blessing.
/// </summary>
public partial class NAngelPrayerVfx : Node2D
{
    private const float TotalDuration = 1.80f;
    private const int WishStarCount = 26;

    private static readonly Color[] PrismaticPalette =
    [
        new(0.84f, 0.96f, 1.00f, 1f), // Starlight ice-white
        new(0.46f, 0.86f, 1.00f, 1f), // Celestial sky blue
        new(0.82f, 0.74f, 1.00f, 1f), // Iridescent lavender
        new(1.00f, 0.94f, 0.74f, 1f), // Soft wish gold
    ];

    private sealed class WishStar
    {
        public required Sprite2D Sprite { get; init; }
        public float Delay;
        public float Lifetime;
        public Vector2 StartPos;
        public float RiseSpeed;
        public float DriftX;
        public float SwayAmp;
        public float SwayFreq;
        public float Phase;
        public float BaseScale;
    }

    private readonly List<WishStar> _stars = [];
    private Sprite2D? _outerClockRing;
    private Sprite2D? _innerClockRing;
    private Sprite2D? _prayerBeam;
    private Sprite2D? _backAura;
    private Sprite2D? _leftWingGhost;
    private Sprite2D? _rightWingGhost;
    private Sprite2D? _chimeRing;

    private float _elapsed;
    private bool _isBackLayer;
    private bool _isCompactPulse;

    public static void Play(Creature caster, bool compactExtraTurnPulse = false)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room)
        {
            return;
        }

        if (room.GetCreatureNode(caster) is not { } creatureNode)
        {
            return;
        }

        PlayAt(
            creatureNode.VfxSpawnPosition,
            room.BackCombatVfxContainer,
            room.CombatVfxContainer,
            compactExtraTurnPulse);
    }

    public static void PlayAt(
        Vector2 centerGlobalPos,
        Node? backContainer,
        Node? frontContainer,
        bool compactExtraTurnPulse = false)
    {
        if (backContainer is not null)
        {
            var back = new NAngelPrayerVfx
            {
                Name = "AngelPrayerBackVfx",
                GlobalPosition = centerGlobalPos,
                _isBackLayer = true,
                _isCompactPulse = compactExtraTurnPulse,
            };
            backContainer.AddChildSafely(back);
            back.BuildVisuals();
        }

        if (frontContainer is not null)
        {
            var front = new NAngelPrayerVfx
            {
                Name = "AngelPrayerFrontVfx",
                GlobalPosition = centerGlobalPos,
                _isBackLayer = false,
                _isCompactPulse = compactExtraTurnPulse,
            };
            frontContainer.AddChildSafely(front);
            front.BuildVisuals();
        }
    }

    private void BuildVisuals()
    {
        CanvasItemMaterial additive = JanusVfxTextures.AdditiveMaterial;
        float scaleMul = _isCompactPulse ? 0.78f : 1.0f;

        if (_isBackLayer)
        {
            _backAura = new Sprite2D
            {
                Name = "PrayerCelestialAura",
                Texture = JanusVfxTextures.SoftGlow,
                Material = additive,
                Position = new Vector2(0f, -14f),
                Scale = Vector2.One * (2.6f * scaleMul),
                Modulate = new Color(0.45f, 0.82f, 1.0f, 0f),
            };
            AddChild(_backAura);

            _prayerBeam = new Sprite2D
            {
                Name = "PrayerStarlightBeam",
                Texture = JanusVfxTextures.LightShaft,
                Material = additive,
                Position = new Vector2(0f, -92f),
                Scale = new Vector2(1.45f * scaleMul, 2.05f * scaleMul),
                Modulate = new Color(0.70f, 0.92f, 1.0f, 0f),
            };
            AddChild(_prayerBeam);

            // Two counter-rotating celestial clock rings evoking an extra-turn time prayer
            Texture2D clockTex = JanusVfxTextures.CelestialClockRing;
            _outerClockRing = new Sprite2D
            {
                Name = "CelestialClockOuter",
                Texture = clockTex,
                Material = additive,
                Position = new Vector2(0f, -16f),
                Scale = Vector2.One * (0.25f * scaleMul),
                Modulate = new Color(0.62f, 0.92f, 1.0f, 0f),
            };
            AddChild(_outerClockRing);

            _innerClockRing = new Sprite2D
            {
                Name = "CelestialClockInner",
                Texture = clockTex,
                Material = additive,
                Position = new Vector2(0f, -16f),
                RotationDegrees = 30f,
                Scale = Vector2.One * (0.16f * scaleMul),
                Modulate = new Color(1.0f, 0.94f, 0.76f, 0f),
            };
            AddChild(_innerClockRing);

            // Fleeting translucent celestial wing-flash behind Janus on full prayer cast
            if (!_isCompactPulse && JanusVfxTextures.LoadTexture(JanusVfxTextures.AngelWingPath) is { } wingTex)
            {
                _leftWingGhost = new Sprite2D
                {
                    Name = "PrayerWingGhostLeft",
                    Texture = wingTex,
                    Material = additive,
                    FlipH = true,
                    Position = new Vector2(-18f, -16f),
                    Offset = new Vector2(-196f, -44f),
                    Scale = Vector2.One * 0.24f,
                    Modulate = new Color(0.74f, 0.94f, 1.0f, 0f),
                };
                AddChild(_leftWingGhost);

                _rightWingGhost = new Sprite2D
                {
                    Name = "PrayerWingGhostRight",
                    Texture = wingTex,
                    Material = additive,
                    FlipH = false,
                    Position = new Vector2(18f, -16f),
                    Offset = new Vector2(196f, -44f),
                    Scale = Vector2.One * 0.24f,
                    Modulate = new Color(0.74f, 0.94f, 1.0f, 0f),
                };
                AddChild(_rightWingGhost);
            }

            return;
        }

        // Front layer: crystalline chime shockwave + ascending wish stars & iridescent flecks
        _chimeRing = new Sprite2D
        {
            Name = "PrayerChimeRing",
            Texture = JanusVfxTextures.ShockwaveRing,
            Material = additive,
            Position = new Vector2(0f, -16f),
            Scale = Vector2.One * (0.2f * scaleMul),
            Modulate = new Color(0.75f, 0.95f, 1.0f, 0f),
        };
        AddChild(_chimeRing);

        Texture2D sparkleTex = JanusVfxTextures.StarSparkle;
        Texture2D diamondTex = JanusVfxTextures.ConfettiDiamond;
        int starCount = _isCompactPulse ? 14 : WishStarCount;
        for (int i = 0; i < starCount; i++)
        {
            bool isDiamond = i % 3 == 0;
            Color tint = PrismaticPalette[i % PrismaticPalette.Length];
            var sprite = new Sprite2D
            {
                Name = $"PrayerWishStar_{i}",
                Texture = isDiamond ? diamondTex : sparkleTex,
                Material = additive,
                Modulate = new Color(tint.R, tint.G, tint.B, 0f),
            };
            AddChild(sprite);

            _stars.Add(new WishStar
            {
                Sprite = sprite,
                Delay = Rng.Chaotic.NextFloat(0.04f, _isCompactPulse ? 0.35f : 0.62f),
                Lifetime = Rng.Chaotic.NextFloat(0.85f, 1.25f),
                StartPos = new Vector2(
                    Rng.Chaotic.NextFloat(-110f, 110f) * scaleMul,
                    Rng.Chaotic.NextFloat(-40f, 82f) * scaleMul),
                RiseSpeed = Rng.Chaotic.NextFloat(105f, 205f),
                DriftX = Rng.Chaotic.NextFloat(-18f, 18f),
                SwayAmp = Rng.Chaotic.NextFloat(8f, 24f),
                SwayFreq = Rng.Chaotic.NextFloat(2.0f, 3.8f),
                Phase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
                BaseScale = isDiamond
                    ? Rng.Chaotic.NextFloat(0.24f, 0.44f)
                    : Rng.Chaotic.NextFloat(0.24f, 0.56f),
            });
        }
    }

    public override void _Process(double delta)
    {
        _elapsed += (float)delta;
        float duration = _isCompactPulse ? 1.25f : TotalDuration;
        if (_elapsed >= duration)
        {
            this.QueueFreeSafely();
            return;
        }

        float t = _elapsed / duration;
        float scaleMul = _isCompactPulse ? 0.78f : 1.0f;

        if (_isBackLayer)
        {
            float inEase = 1f - MathF.Pow(1f - Mathf.Clamp(_elapsed / 0.36f, 0f, 1f), 2.8f);
            float outFade = Mathf.SmoothStep(1f, 0.58f, t);

            if (_backAura is not null)
            {
                _backAura.Scale = Vector2.One * (Mathf.Lerp(1.8f, 3.2f, inEase) * scaleMul);
                _backAura.Modulate = new Color(0.46f, 0.84f, 1.0f, 0.42f * inEase * outFade);
            }

            if (_prayerBeam is not null)
            {
                float beamIn = Mathf.SmoothStep(0f, 0.16f, t);
                float beamOut = Mathf.SmoothStep(1f, 0.48f, t);
                float widthPulse = 1f + 0.08f * Mathf.Sin(_elapsed * 6.5f);
                _prayerBeam.Scale = new Vector2(1.45f * widthPulse * scaleMul, 2.05f * scaleMul);
                _prayerBeam.Modulate = new Color(0.74f, 0.94f, 1.0f, 0.42f * beamIn * beamOut);
            }

            if (_outerClockRing is not null)
            {
                float ringScale = Mathf.Lerp(0.32f, 1.06f, inEase) * scaleMul;
                _outerClockRing.Scale = Vector2.One * ringScale;
                _outerClockRing.RotationDegrees = _elapsed * 38f;
                _outerClockRing.Modulate = new Color(0.62f, 0.92f, 1.0f, 0.82f * inEase * outFade);
            }

            if (_innerClockRing is not null)
            {
                float innerScale = Mathf.Lerp(0.20f, 0.68f, inEase) * scaleMul;
                _innerClockRing.Scale = Vector2.One * innerScale;
                _innerClockRing.RotationDegrees = 30f - _elapsed * 62f;
                _innerClockRing.Modulate = new Color(1.0f, 0.94f, 0.74f, 0.76f * inEase * outFade);
            }

            if (_leftWingGhost is not null && _rightWingGhost is not null)
            {
                float wingT = Mathf.Clamp(_elapsed / 1.10f, 0f, 1f);
                float wingOut = 1f - MathF.Pow(1f - wingT, 2.4f);
                float wingAlpha = Mathf.SmoothStep(0f, 0.18f, wingT) * Mathf.SmoothStep(1f, 0.42f, wingT) * 0.56f;
                float wingScale = Mathf.Lerp(0.22f, 0.42f, wingOut);
                float wingRot = Mathf.Lerp(26f, -8f, wingOut);

                _leftWingGhost.Scale = Vector2.One * wingScale;
                _leftWingGhost.RotationDegrees = -wingRot;
                _leftWingGhost.Modulate = new Color(0.76f, 0.95f, 1.0f, wingAlpha);

                _rightWingGhost.Scale = Vector2.One * wingScale;
                _rightWingGhost.RotationDegrees = wingRot;
                _rightWingGhost.Modulate = new Color(0.76f, 0.95f, 1.0f, wingAlpha);
            }

            return;
        }

        if (_chimeRing is not null)
        {
            float chimeT = Mathf.Clamp((_elapsed - 0.12f) / 0.68f, 0f, 1f);
            float chimeOut = 1f - MathF.Pow(1f - chimeT, 2.5f);
            float chimeAlpha = chimeT > 0f ? (1f - chimeT) * (1f - chimeT) * 0.78f : 0f;
            _chimeRing.Scale = Vector2.One * (Mathf.Lerp(0.25f, 1.65f, chimeOut) * scaleMul);
            _chimeRing.Modulate = new Color(0.75f, 0.95f, 1.0f, chimeAlpha);
        }

        foreach (WishStar star in _stars)
        {
            float localT = _elapsed - star.Delay;
            if (localT <= 0f || localT >= star.Lifetime)
            {
                Color c0 = star.Sprite.Modulate;
                star.Sprite.Modulate = new Color(c0.R, c0.G, c0.B, 0f);
                continue;
            }

            float p = localT / star.Lifetime;
            float env = Mathf.Sin(p * Mathf.Pi);
            float twinkle = 0.68f + 0.32f * Mathf.Sin(_elapsed * 11f + star.Phase);
            float x = star.StartPos.X + star.DriftX * localT + Mathf.Sin(localT * star.SwayFreq + star.Phase) * star.SwayAmp;
            float y = star.StartPos.Y - star.RiseSpeed * localT;

            star.Sprite.Position = new Vector2(x, y);
            star.Sprite.RotationDegrees = localT * 75f;
            star.Sprite.Scale = Vector2.One * (star.BaseScale * (0.55f + 0.55f * env));
            Color c = star.Sprite.Modulate;
            star.Sprite.Modulate = new Color(c.R, c.G, c.B, 0.92f * env * twinkle);
        }
    }
}
