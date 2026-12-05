using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.TestSupport;

namespace JanusSpire2.JanusSpire2Code.Nodes.Vfx;

/// <summary>
/// Celebratory party-popper ribbon & colorful confetti burst around the owner
/// when Colorful ("缤纷多彩") triggers on a non-Janus card play.
/// Bursts energetically and slowly flutters away.
/// </summary>
public partial class NColorfulConfettiVfx : Node2D
{
    private const float TotalDuration = 2.80f;
    private const int RibbonCount = 16;
    private const int ConfettiCount = 34;
    private const int SparkleCount = 12;

    private static readonly Color[] FestivePalette =
    [
        new(1.00f, 0.36f, 0.56f, 1f), // Festive rose pink
        new(1.00f, 0.78f, 0.22f, 1f), // Warm party gold
        new(0.28f, 0.84f, 1.00f, 1f), // Bright sky cyan
        new(0.42f, 0.92f, 0.64f, 1f), // Fresh mint emerald
        new(0.76f, 0.52f, 1.00f, 1f), // Lavender violet
        new(1.00f, 0.54f, 0.30f, 1f), // Coral tangerine
        new(1.00f, 0.95f, 0.52f, 1f), // Lemon cream
    ];

    private sealed class ConfettiPiece
    {
        public required Sprite2D Sprite { get; init; }
        public Vector2 Velocity;
        public float Drag;
        public float Gravity;
        public float SpinSpeed;
        public float TumbleSpeed;
        public float TumblePhase;
        public float FlutterAmp;
        public float FlutterFreq;
        public float BaseScaleX;
        public float BaseScaleY;
        public float Lifetime;
        public float FadeStart;
        public bool IsRibbon;
    }

    private readonly List<ConfettiPiece> _pieces = [];
    private Sprite2D? _leftPopFlash;
    private Sprite2D? _rightPopFlash;
    private Sprite2D? _centerGlow;
    private float _elapsed;

    public static void Play(Creature owner)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room)
        {
            return;
        }

        if (room.GetCreatureNode(owner) is not { } creatureNode)
        {
            return;
        }

        PlayAt(creatureNode.VfxSpawnPosition, room.CombatVfxContainer);
    }

    public static void PlayAt(Vector2 centerGlobalPos, Node? container)
    {
        if (container is null)
        {
            return;
        }

        var vfx = new NColorfulConfettiVfx
        {
            Name = nameof(NColorfulConfettiVfx),
            GlobalPosition = centerGlobalPos,
        };
        container.AddChildSafely(vfx);
        vfx.BuildVisuals();
    }

    private void BuildVisuals()
    {
        Vector2 leftOrigin = new(-94f, 26f);
        Vector2 rightOrigin = new(94f, 26f);

        Texture2D softGlow = JanusVfxTextures.SoftGlow;
        CanvasItemMaterial additive = JanusVfxTextures.AdditiveMaterial;

        _centerGlow = new Sprite2D
        {
            Name = "FestiveCenterGlow",
            Texture = softGlow,
            Material = additive,
            Position = new Vector2(0f, -40f),
            Scale = Vector2.One * 1.4f,
            Modulate = new Color(1.0f, 0.92f, 0.78f, 0.45f),
        };
        AddChild(_centerGlow);

        _leftPopFlash = new Sprite2D
        {
            Name = "LeftPopperFlash",
            Texture = softGlow,
            Material = additive,
            Position = leftOrigin,
            Scale = Vector2.One * 0.5f,
            Modulate = new Color(1.0f, 0.72f, 0.88f, 0.85f),
        };
        AddChild(_leftPopFlash);

        _rightPopFlash = new Sprite2D
        {
            Name = "RightPopperFlash",
            Texture = softGlow,
            Material = additive,
            Position = rightOrigin,
            Scale = Vector2.One * 0.5f,
            Modulate = new Color(0.62f, 0.92f, 1.0f, 0.85f),
        };
        AddChild(_rightPopFlash);

        Texture2D ribbonTex = JanusVfxTextures.ConfettiRibbon;
        Texture2D[] confettiShapes =
        [
            JanusVfxTextures.ConfettiRect,
            JanusVfxTextures.ConfettiDiamond,
            JanusVfxTextures.ConfettiStar,
        ];
        Texture2D sparkleTex = JanusVfxTextures.StarSparkle;

        // 1. Long waving party-popper streamer ribbons shooting from left & right poppers
        for (int i = 0; i < RibbonCount; i++)
        {
            bool fromLeft = i % 2 == 0;
            Vector2 origin = fromLeft ? leftOrigin : rightOrigin;
            Color color = FestivePalette[i % FestivePalette.Length];

            // Wide celebratory conical upward-and-outward fan like twin party poppers framing Janus
            float baseAngle = fromLeft
                ? Rng.Chaotic.NextFloat(-2.55f, -0.95f)
                : Rng.Chaotic.NextFloat(-2.19f, -0.59f);
            float speed = Rng.Chaotic.NextFloat(420f, 720f);

            var sprite = new Sprite2D
            {
                Name = $"PartyRibbon_{i}",
                Texture = ribbonTex,
                Position = origin,
                Rotation = baseAngle + Mathf.Pi * 0.5f,
                Modulate = color,
            };
            AddChild(sprite);

            float scale = Rng.Chaotic.NextFloat(0.48f, 0.84f);
            float life = Rng.Chaotic.NextFloat(2.10f, 2.75f);
            _pieces.Add(new ConfettiPiece
            {
                Sprite = sprite,
                Velocity = new Vector2(Mathf.Cos(baseAngle), Mathf.Sin(baseAngle)) * speed,
                Drag = Rng.Chaotic.NextFloat(2.4f, 3.3f),
                Gravity = Rng.Chaotic.NextFloat(115f, 165f),
                SpinSpeed = Rng.Chaotic.NextFloat(-110f, 110f),
                TumbleSpeed = Rng.Chaotic.NextFloat(2.6f, 4.4f),
                TumblePhase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
                FlutterAmp = Rng.Chaotic.NextFloat(24f, 52f),
                FlutterFreq = Rng.Chaotic.NextFloat(2.2f, 3.8f),
                BaseScaleX = scale,
                BaseScaleY = scale * Rng.Chaotic.NextFloat(0.95f, 1.25f),
                Lifetime = life,
                FadeStart = life * 0.52f,
                IsRibbon = true,
            });
        }

        // 2. Colorful tumbling confetti pieces (rectangles, diamonds, stars)
        for (int i = 0; i < ConfettiCount; i++)
        {
            bool fromLeft = i % 2 == 0;
            Vector2 origin = fromLeft ? leftOrigin : rightOrigin;
            Color color = FestivePalette[Rng.Chaotic.NextInt(FestivePalette.Length)];
            Texture2D shape = confettiShapes[Rng.Chaotic.NextInt(confettiShapes.Length)];

            float angle = fromLeft
                ? Rng.Chaotic.NextFloat(-2.68f, -0.78f)
                : Rng.Chaotic.NextFloat(-2.36f, -0.46f);
            float speed = Rng.Chaotic.NextFloat(300f, 700f);

            var sprite = new Sprite2D
            {
                Name = $"PartyConfetti_{i}",
                Texture = shape,
                Position = origin + new Vector2(Rng.Chaotic.NextFloat(-10f, 10f), Rng.Chaotic.NextFloat(-10f, 10f)),
                RotationDegrees = Rng.Chaotic.NextFloat(0f, 360f),
                Modulate = color,
            };
            AddChild(sprite);

            float scale = Rng.Chaotic.NextFloat(0.45f, 0.85f);
            float life = Rng.Chaotic.NextFloat(1.95f, 2.75f);
            _pieces.Add(new ConfettiPiece
            {
                Sprite = sprite,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Drag = Rng.Chaotic.NextFloat(2.5f, 3.8f),
                Gravity = Rng.Chaotic.NextFloat(125f, 195f),
                SpinSpeed = Rng.Chaotic.NextFloat(-340f, 340f),
                TumbleSpeed = Rng.Chaotic.NextFloat(5.0f, 9.5f),
                TumblePhase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
                FlutterAmp = Rng.Chaotic.NextFloat(28f, 64f),
                FlutterFreq = Rng.Chaotic.NextFloat(2.8f, 5.2f),
                BaseScaleX = scale,
                BaseScaleY = scale,
                Lifetime = life,
                FadeStart = life * 0.50f,
                IsRibbon = false,
            });
        }

        // 3. Festive celebratory sparkles twinkling through the confetti canopy
        for (int i = 0; i < SparkleCount; i++)
        {
            bool fromLeft = i % 2 == 0;
            Vector2 origin = fromLeft ? leftOrigin : rightOrigin;
            Color color = FestivePalette[Rng.Chaotic.NextInt(FestivePalette.Length)];
            color = color.Lerp(Colors.White, 0.45f);

            float angle = fromLeft
                ? Rng.Chaotic.NextFloat(-2.05f, -0.70f)
                : Rng.Chaotic.NextFloat(-2.44f, -1.09f);
            float speed = Rng.Chaotic.NextFloat(220f, 480f);

            var sprite = new Sprite2D
            {
                Name = $"PartySparkle_{i}",
                Texture = sparkleTex,
                Material = additive,
                Position = origin,
                Modulate = color,
            };
            AddChild(sprite);

            float scale = Rng.Chaotic.NextFloat(0.28f, 0.56f);
            float life = Rng.Chaotic.NextFloat(1.15f, 1.95f);
            _pieces.Add(new ConfettiPiece
            {
                Sprite = sprite,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Drag = Rng.Chaotic.NextFloat(3.0f, 4.2f),
                Gravity = Rng.Chaotic.NextFloat(45f, 90f),
                SpinSpeed = Rng.Chaotic.NextFloat(-120f, 120f),
                TumbleSpeed = Rng.Chaotic.NextFloat(8.0f, 14.0f),
                TumblePhase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
                FlutterAmp = Rng.Chaotic.NextFloat(10f, 24f),
                FlutterFreq = Rng.Chaotic.NextFloat(2.5f, 4.5f),
                BaseScaleX = scale,
                BaseScaleY = scale,
                Lifetime = life,
                FadeStart = life * 0.38f,
                IsRibbon = false,
            });
        }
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

        float flashT = Mathf.Clamp(_elapsed / 0.34f, 0f, 1f);
        float flashAlpha = (1f - flashT) * (1f - flashT);
        if (_leftPopFlash is not null)
        {
            _leftPopFlash.Scale = Vector2.One * Mathf.Lerp(0.45f, 1.85f, flashT);
            _leftPopFlash.Modulate = new Color(1.0f, 0.72f, 0.88f, 0.82f * flashAlpha);
        }
        if (_rightPopFlash is not null)
        {
            _rightPopFlash.Scale = Vector2.One * Mathf.Lerp(0.45f, 1.85f, flashT);
            _rightPopFlash.Modulate = new Color(0.62f, 0.92f, 1.0f, 0.82f * flashAlpha);
        }
        if (_centerGlow is not null)
        {
            float glowT = Mathf.Clamp(_elapsed / 0.75f, 0f, 1f);
            float glowAlpha = (1f - glowT) * (1f - glowT);
            _centerGlow.Scale = Vector2.One * Mathf.Lerp(1.5f, 3.2f, glowT);
            _centerGlow.Modulate = new Color(1.0f, 0.94f, 0.80f, 0.42f * glowAlpha);
        }

        foreach (ConfettiPiece piece in _pieces)
        {
            if (_elapsed >= piece.Lifetime)
            {
                piece.Sprite.Visible = false;
                continue;
            }

            float dragFactor = MathF.Exp(-piece.Drag * dt);
            piece.Velocity *= dragFactor;
            piece.Velocity.Y += piece.Gravity * dt;

            // Gentle horizontal air-flutter once the initial cannon velocity slows down
            float flutterWeight = Mathf.SmoothStep(0.12f, 0.65f, _elapsed);
            float flutterVx = Mathf.Sin(_elapsed * piece.FlutterFreq + piece.TumblePhase) * piece.FlutterAmp * flutterWeight;

            piece.Sprite.Position += new Vector2(piece.Velocity.X + flutterVx, piece.Velocity.Y) * dt;
            piece.Sprite.RotationDegrees += piece.SpinSpeed * dt * (piece.IsRibbon ? (0.45f + 0.55f * (1f - flutterWeight)) : 1f);

            float popIn = Mathf.Clamp(_elapsed / 0.08f, 0f, 1f);
            float fade = _elapsed <= piece.FadeStart
                ? 1f
                : Mathf.Clamp(1f - (_elapsed - piece.FadeStart) / (piece.Lifetime - piece.FadeStart), 0f, 1f);
            float smoothFade = fade * fade * (3f - 2f * fade);

            if (piece.IsRibbon)
            {
                float waveStretch = 0.78f + 0.22f * Mathf.Cos(_elapsed * piece.TumbleSpeed + piece.TumblePhase);
                float unroll = Mathf.Lerp(0.32f, 1.0f, Mathf.Clamp(_elapsed / 0.22f, 0f, 1f));
                piece.Sprite.Scale = new Vector2(piece.BaseScaleX * waveStretch, piece.BaseScaleY * unroll);
            }
            else
            {
                // 3D tumbling illusion for flat confetti & twinkling sparkles
                float tumble = 0.25f + 0.75f * MathF.Abs(Mathf.Cos(_elapsed * piece.TumbleSpeed + piece.TumblePhase));
                piece.Sprite.Scale = new Vector2(piece.BaseScaleX * popIn, piece.BaseScaleY * popIn * tumble);
            }

            Color c = piece.Sprite.Modulate;
            piece.Sprite.Modulate = new Color(c.R, c.G, c.B, popIn * smoothFade);
        }
    }
}
