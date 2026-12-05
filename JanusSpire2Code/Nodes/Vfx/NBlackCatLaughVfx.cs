using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.TestSupport;

namespace JanusSpire2.JanusSpire2Code.Nodes.Vfx;

/// <summary>
/// Cheeky giggling cartoon black-cat head VFX played over the target creature
/// when Black Cat Seal ("黑猫之印") blooms and deals damage.
/// </summary>
public partial class NBlackCatLaughVfx : Node2D
{
    private const float PopInDuration = 0.16f;
    private const float FadeStart = 0.86f;
    private const float TotalDuration = 1.18f;
    private const float CatBaseScale = 0.56f;
    private const int SparkleCount = 12;

    private readonly struct LaughBar
    {
        public required Sprite2D Sprite { get; init; }
        public required Vector2 BasePos { get; init; }
        public required Vector2 OutDir { get; init; }
        public required float BaseScale { get; init; }
        public required float Phase { get; init; }
    }

    private sealed class PopSparkle
    {
        public required Sprite2D Sprite { get; init; }
        public Vector2 Velocity;
        public float Drag;
        public float BaseScale;
        public float SpinSpeed;
        public float Lifetime;
        public float Phase;
    }

    private readonly List<LaughBar> _laughBars = [];
    private readonly List<PopSparkle> _sparkles = [];

    private Node2D? _catPivot;
    private Sprite2D? _catHead;
    private Sprite2D? _catRimGlow;
    private Sprite2D? _burstRing;
    private Sprite2D? _burstGlow;

    private float _elapsed;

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

        PlayAt(creatureNode.VfxSpawnPosition + new Vector2(0f, -18f), room.CombatVfxContainer);
    }

    public static void PlayAt(Vector2 targetGlobalPos, Node? container)
    {
        if (container is null)
        {
            return;
        }

        var vfx = new NBlackCatLaughVfx
        {
            Name = nameof(NBlackCatLaughVfx),
            GlobalPosition = targetGlobalPos,
        };
        container.AddChildSafely(vfx);
        vfx.BuildVisuals();
    }

    private void BuildVisuals()
    {
        Texture2D? catTex = JanusVfxTextures.LoadTexture(JanusVfxTextures.BlackCatLaughPath);
        Texture2D softGlow = JanusVfxTextures.SoftGlow;
        Texture2D ringTex = JanusVfxTextures.ShockwaveRing;
        Texture2D barTex = JanusVfxTextures.ComicLaughBar;
        Texture2D sparkleTex = JanusVfxTextures.StarSparkle;
        Texture2D starTex = JanusVfxTextures.ConfettiStar;
        CanvasItemMaterial additive = JanusVfxTextures.AdditiveMaterial;

        // 1. Initial playful violet-gold seal pop ring behind the cat head
        _burstGlow = new Sprite2D
        {
            Name = "SealBurstGlow",
            Texture = softGlow,
            Material = additive,
            Scale = Vector2.One * 0.6f,
            Modulate = new Color(0.76f, 0.50f, 1.0f, 0.62f),
        };
        AddChild(_burstGlow);

        _burstRing = new Sprite2D
        {
            Name = "SealBurstRing",
            Texture = ringTex,
            Material = additive,
            Scale = Vector2.One * 0.2f,
            Modulate = new Color(1.0f, 0.84f, 0.45f, 0.80f),
        };
        AddChild(_burstRing);

        // 2. Bouncing cat head pivot + soft luminous backlight so dark fur pops clearly on dark enemies
        _catPivot = new Node2D
        {
            Name = "CatPivot",
            Scale = Vector2.One * 0.1f,
        };
        AddChild(_catPivot);

        _catRimGlow = new Sprite2D
        {
            Name = "CatBacklightHalo",
            Texture = softGlow,
            Material = additive,
            Scale = new Vector2(1.95f, 1.80f),
            Modulate = new Color(0.95f, 0.84f, 1.0f, 0.42f),
        };
        _catPivot.AddChild(_catRimGlow);

        if (catTex is not null)
        {
            _catHead = new Sprite2D
            {
                Name = "BlackCatLaughHead",
                Texture = catTex,
                Scale = Vector2.One * CatBaseScale,
            };
            _catPivot.AddChild(_catHead);
        }

        // 3. Three cheerful comic golden laugh bars (\ | /) popping above its ears
        (float x, float y, float rotDeg, float scale, float phase)[] barSpecs =
        [
            (-40f, -72f, -26f, 0.56f, 0.0f),
            (0f, -84f, 0f, 0.72f, 0.55f),
            (40f, -72f, 26f, 0.56f, 1.1f),
        ];

        foreach (var spec in barSpecs)
        {
            float rad = Mathf.DegToRad(spec.rotDeg - 90f);
            var barSprite = new Sprite2D
            {
                Name = "ComicLaughBar",
                Texture = barTex,
                Position = new Vector2(spec.x, spec.y),
                RotationDegrees = spec.rotDeg,
                Scale = Vector2.One * 0.01f,
            };
            _catPivot.AddChild(barSprite);

            _laughBars.Add(new LaughBar
            {
                Sprite = barSprite,
                BasePos = new Vector2(spec.x, spec.y),
                OutDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)),
                BaseScale = spec.scale,
                Phase = spec.phase,
            });
        }

        // 4. Playful golden & lavender-pink comic stars/sparkles popping around the giggling cat
        Color[] palette =
        [
            new(1.00f, 0.88f, 0.42f, 1f),
            new(1.00f, 0.68f, 0.82f, 1f),
            new(0.80f, 0.62f, 1.00f, 1f),
            new(1.00f, 0.98f, 0.85f, 1f),
        ];

        for (int i = 0; i < SparkleCount; i++)
        {
            bool isStar = i % 3 == 0;
            Color col = palette[i % palette.Length];
            var sprite = new Sprite2D
            {
                Name = $"CatSparkle_{i}",
                Texture = isStar ? starTex : sparkleTex,
                Material = isStar ? null : additive,
                Modulate = col,
            };
            AddChild(sprite);

            float angle = (i / (float)SparkleCount) * Mathf.Tau + Rng.Chaotic.NextFloat(-0.22f, 0.22f);
            float speed = Rng.Chaotic.NextFloat(160f, 340f);
            _sparkles.Add(new PopSparkle
            {
                Sprite = sprite,
                Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                Drag = Rng.Chaotic.NextFloat(2.8f, 4.2f),
                BaseScale = isStar
                    ? Rng.Chaotic.NextFloat(0.32f, 0.56f)
                    : Rng.Chaotic.NextFloat(0.24f, 0.48f),
                SpinSpeed = Rng.Chaotic.NextFloat(-240f, 240f),
                Lifetime = Rng.Chaotic.NextFloat(0.55f, 0.95f),
                Phase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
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

        // Initial seal burst expansion & fade
        float ringT = Mathf.Clamp(_elapsed / 0.42f, 0f, 1f);
        float ringOut = 1f - MathF.Pow(1f - ringT, 2.6f);
        if (_burstRing is not null)
        {
            _burstRing.Scale = Vector2.One * Mathf.Lerp(0.18f, 1.05f, ringOut);
            _burstRing.Modulate = new Color(1.0f, 0.84f, 0.45f, 0.82f * (1f - ringT) * (1f - ringT));
        }
        if (_burstGlow is not null)
        {
            float glowT = Mathf.Clamp(_elapsed / 0.52f, 0f, 1f);
            _burstGlow.Scale = Vector2.One * Mathf.Lerp(0.75f, 2.55f, 1f - MathF.Pow(1f - glowT, 2.2f));
            _burstGlow.Modulate = new Color(0.76f, 0.52f, 1.0f, 0.56f * (1f - glowT) * (1f - glowT));
        }

        // Fade-out envelope at the end
        float fadeOut = _elapsed <= FadeStart
            ? 1f
            : Mathf.Clamp(1f - (_elapsed - FadeStart) / (TotalDuration - FadeStart), 0f, 1f);
        float smoothFade = fadeOut * fadeOut * (3f - 2f * fadeOut);

        if (_catPivot is not null)
        {
            float popT = Mathf.Clamp(_elapsed / PopInDuration, 0f, 1f);
            float popScale = EaseOutBack(popT);

            // 3 cheeky giggle bounces between PopInDuration and FadeStart
            float giggleTime = MathF.Max(0f, _elapsed - PopInDuration * 0.6f);
            float giggleCycle = giggleTime * 3.8f; // ~3 energetic bounces
            float hop = MathF.Abs(Mathf.Sin(giggleCycle * Mathf.Pi));
            float tiltWave = Mathf.Sin(giggleCycle * Mathf.Pi);

            // Squash & stretch synced to each giggle hop
            float stretchY = 1f + (hop - 0.42f) * 0.16f;
            float squashX = 1f - (hop - 0.42f) * 0.13f;

            // Gentle upward float during final fade-out
            float exitRise = _elapsed > FadeStart
                ? -((_elapsed - FadeStart) / (TotalDuration - FadeStart)) * 34f
                : 0f;
            float exitShrink = Mathf.Lerp(0.72f, 1f, smoothFade);

            _catPivot.Position = new Vector2(0f, -hop * 16f + exitRise);
            _catPivot.RotationDegrees = tiltWave * 9.5f;
            _catPivot.Scale = new Vector2(popScale * squashX * exitShrink, popScale * stretchY * exitShrink);
            _catPivot.Modulate = new Color(1f, 1f, 1f, Mathf.Clamp(popT * 2.5f, 0f, 1f) * smoothFade);

            if (_catRimGlow is not null)
            {
                _catRimGlow.Modulate = new Color(0.95f, 0.84f, 1.0f, (0.34f + 0.12f * hop) * smoothFade);
            }

            // Animate the 3 comic yellow laugh bars (\ | /) bouncing in sync with giggles
            foreach (LaughBar bar in _laughBars)
            {
                float barPop = Mathf.Clamp((_elapsed - 0.05f) / 0.14f, 0f, 1f);
                float pulse = 0.5f + 0.5f * Mathf.Sin(giggleTime * 21f + bar.Phase);
                float barScale = bar.BaseScale * EaseOutBack(barPop) * (0.86f + 0.24f * pulse);
                bar.Sprite.Position = bar.BasePos + bar.OutDir * (pulse * 9f);
                bar.Sprite.Scale = Vector2.One * MathF.Max(0.01f, barScale);
            }
        }

        // Playful comic sparkles radiating out
        foreach (PopSparkle s in _sparkles)
        {
            if (_elapsed >= s.Lifetime)
            {
                s.Sprite.Visible = false;
                continue;
            }

            float decay = MathF.Exp(-s.Drag * dt);
            s.Velocity *= decay;
            s.Sprite.Position += s.Velocity * dt;
            s.Sprite.RotationDegrees += s.SpinSpeed * dt;

            float p = _elapsed / s.Lifetime;
            float twinkle = 0.75f + 0.25f * Mathf.Sin(_elapsed * 18f + s.Phase);
            float alpha = Mathf.SmoothStep(0f, 0.12f, p) * Mathf.SmoothStep(1f, 0.30f, p) * twinkle;
            float scale = s.BaseScale * Mathf.Lerp(1.1f, 0.32f, p);
            s.Sprite.Scale = Vector2.One * scale;
            Color c = s.Sprite.Modulate;
            s.Sprite.Modulate = new Color(c.R, c.G, c.B, alpha);
        }
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
