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
/// Radiant heavenly pillar & triple-empowerment halo burst VFX for Angel Glory ("天使的辉光"):
/// descending sacred light column, 3 staggered rising golden empowerment rings (echoing 3x damage),
/// dazzling sunburst cross-flares, and radiant gold-white sparks.
/// </summary>
public partial class NAngelGloryVfx : Node2D
{
    private const float TotalDuration = 1.45f;
    private const int SparkCount = 24;

    private sealed class GlorySpark
    {
        public required Sprite2D Sprite { get; init; }
        public Vector2 Velocity;
        public float Drag;
        public float BaseScale;
        public float Lifetime;
        public float Phase;
    }

    private readonly List<GlorySpark> _sparks = [];
    private readonly List<(Sprite2D Ring, float Delay)> _tripleRings = [];
    private Sprite2D? _pillarWide;
    private Sprite2D? _pillarCore;
    private Sprite2D? _sunburstGlow;
    private Sprite2D? _flareH;
    private Sprite2D? _flareV;
    private Sprite2D? _flareDiagA;
    private Sprite2D? _flareDiagB;
    private Sprite2D? _burstShockRing;

    private float _elapsed;
    private bool _isBackLayer;
    private bool _isUnleashPulse;

    public static void Play(Creature caster, bool unleashAttackPulse = false)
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
            unleashAttackPulse,
            allowScreenShake: true);
    }

    public static void PlayAt(
        Vector2 centerGlobalPos,
        Node? backContainer,
        Node? frontContainer,
        bool unleashAttackPulse = false,
        bool allowScreenShake = true)
    {
        if (backContainer is not null)
        {
            var back = new NAngelGloryVfx
            {
                Name = "AngelGloryBackVfx",
                GlobalPosition = centerGlobalPos,
                _isBackLayer = true,
                _isUnleashPulse = unleashAttackPulse,
            };
            backContainer.AddChildSafely(back);
            back.BuildVisuals();
        }

        if (frontContainer is not null)
        {
            var front = new NAngelGloryVfx
            {
                Name = "AngelGloryFrontVfx",
                GlobalPosition = centerGlobalPos,
                _isBackLayer = false,
                _isUnleashPulse = unleashAttackPulse,
            };
            frontContainer.AddChildSafely(front);
            front.BuildVisuals();
        }

        if (allowScreenShake)
        {
            NGame.Instance?.ScreenShake(ShakeStrength.VeryWeak, ShakeDuration.Short);
        }
    }

    private void BuildVisuals()
    {
        CanvasItemMaterial additive = JanusVfxTextures.AdditiveMaterial;
        float scaleMul = _isUnleashPulse ? 0.80f : 1.0f;

        if (_isBackLayer)
        {
            _sunburstGlow = new Sprite2D
            {
                Name = "GlorySunburstGlow",
                Texture = JanusVfxTextures.SoftGlow,
                Material = additive,
                Position = new Vector2(0f, -14f),
                Scale = Vector2.One * (2.4f * scaleMul),
                Modulate = new Color(1.0f, 0.90f, 0.56f, 0f),
            };
            AddChild(_sunburstGlow);

            Texture2D shaftTex = JanusVfxTextures.LightShaft;
            _pillarWide = new Sprite2D
            {
                Name = "GloryPillarWide",
                Texture = shaftTex,
                Material = additive,
                Position = new Vector2(0f, -110f),
                Scale = new Vector2(2.35f * scaleMul, 2.35f * scaleMul),
                Modulate = new Color(1.0f, 0.90f, 0.56f, 0f),
            };
            AddChild(_pillarWide);

            _pillarCore = new Sprite2D
            {
                Name = "GloryPillarCore",
                Texture = shaftTex,
                Material = additive,
                Position = new Vector2(0f, -110f),
                Scale = new Vector2(0.95f * scaleMul, 2.35f * scaleMul),
                Modulate = new Color(1.0f, 0.99f, 0.90f, 0f),
            };
            AddChild(_pillarCore);
            return;
        }

        // Front layer: 3 staggered rising golden empowerment rings (symbolizing 3x damage!),
        // radiant sunburst cross-flares, expanding golden shockwave, and holy sparks
        Texture2D haloTex = JanusVfxTextures.HaloRing;
        int ringCount = _isUnleashPulse ? 1 : 3;
        for (int i = 0; i < ringCount; i++)
        {
            var ring = new Sprite2D
            {
                Name = $"GloryTripleRing_{i}",
                Texture = haloTex,
                Material = additive,
                Position = new Vector2(0f, 72f),
                Scale = new Vector2(0.75f, 0.50f) * scaleMul,
                Modulate = i == 1
                    ? new Color(0.84f, 0.96f, 1.0f, 0f)
                    : new Color(1.0f, 0.90f, 0.48f, 0f),
            };
            AddChild(ring);
            _tripleRings.Add((ring, i * 0.13f));
        }

        _burstShockRing = new Sprite2D
        {
            Name = "GloryBurstRing",
            Texture = JanusVfxTextures.ShockwaveRing,
            Material = additive,
            Position = new Vector2(0f, -16f),
            Scale = Vector2.One * (0.2f * scaleMul),
            Modulate = new Color(1.0f, 0.92f, 0.58f, 0f),
        };
        AddChild(_burstShockRing);

        Texture2D flareTex = JanusVfxTextures.CrossFlareBeam;
        _flareH = CreateFlare("GloryFlareH", flareTex, additive, 0f);
        _flareV = CreateFlare("GloryFlareV", flareTex, additive, 90f);
        _flareDiagA = CreateFlare("GloryFlareDiagA", flareTex, additive, 45f);
        _flareDiagB = CreateFlare("GloryFlareDiagB", flareTex, additive, -45f);

        Texture2D sparkleTex = JanusVfxTextures.StarSparkle;
        Color[] sparkPalette =
        [
            new(1.00f, 0.98f, 0.86f, 1f),
            new(1.00f, 0.88f, 0.44f, 1f),
            new(0.72f, 0.94f, 1.00f, 1f),
        ];

        int count = _isUnleashPulse ? 14 : SparkCount;
        for (int i = 0; i < count; i++)
        {
            Color col = sparkPalette[i % sparkPalette.Length];
            var sprite = new Sprite2D
            {
                Name = $"GlorySpark_{i}",
                Texture = sparkleTex,
                Material = additive,
                Position = new Vector2(Rng.Chaotic.NextFloat(-24f, 24f), Rng.Chaotic.NextFloat(-34f, 34f)),
                Modulate = col,
            };
            AddChild(sprite);

            float angle = Rng.Chaotic.NextFloat(0f, Mathf.Tau);
            float speed = Rng.Chaotic.NextFloat(170f, 440f) * scaleMul;
            Vector2 vel = new(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed - 75f);

            _sparks.Add(new GlorySpark
            {
                Sprite = sprite,
                Velocity = vel,
                Drag = Rng.Chaotic.NextFloat(2.4f, 3.8f),
                BaseScale = Rng.Chaotic.NextFloat(0.24f, 0.56f) * scaleMul,
                Lifetime = Rng.Chaotic.NextFloat(0.55f, 1.05f),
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
            Position = new Vector2(0f, -18f),
            RotationDegrees = rotDeg,
            Modulate = new Color(1.0f, 0.95f, 0.72f, 0f),
        };
        AddChild(flare);
        return flare;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _elapsed += dt;
        float duration = _isUnleashPulse ? 0.90f : TotalDuration;
        if (_elapsed >= duration)
        {
            this.QueueFreeSafely();
            return;
        }

        float t = _elapsed / duration;
        float scaleMul = _isUnleashPulse ? 0.80f : 1.0f;

        if (_isBackLayer)
        {
            float snapIn = 1f - MathF.Pow(1f - Mathf.Clamp(_elapsed / 0.18f, 0f, 1f), 3f);
            float fadeOut = Mathf.SmoothStep(1f, 0.42f, t);

            if (_sunburstGlow is not null)
            {
                _sunburstGlow.Scale = Vector2.One * (Mathf.Lerp(1.6f, 3.4f, snapIn) * scaleMul);
                _sunburstGlow.Modulate = new Color(1.0f, 0.90f, 0.56f, 0.54f * snapIn * fadeOut);
            }

            if (_pillarWide is not null)
            {
                float wScale = Mathf.Lerp(0.35f, 2.35f, snapIn) * Mathf.Lerp(1f, 0.65f, t) * scaleMul;
                _pillarWide.Scale = new Vector2(wScale, 2.35f * scaleMul);
                _pillarWide.Modulate = new Color(1.0f, 0.90f, 0.56f, 0.48f * snapIn * fadeOut);
            }

            if (_pillarCore is not null)
            {
                float cScale = Mathf.Lerp(0.20f, 0.95f, snapIn) * Mathf.Lerp(1f, 0.35f, t) * scaleMul;
                _pillarCore.Scale = new Vector2(cScale, 2.35f * scaleMul);
                _pillarCore.Modulate = new Color(1.0f, 0.99f, 0.92f, 0.72f * snapIn * fadeOut);
            }

            return;
        }

        // Triple ascending golden empowerment rings
        foreach (var (ring, delay) in _tripleRings)
        {
            float local = _elapsed - delay;
            if (local <= 0f || local >= 0.72f)
            {
                Color c0 = ring.Modulate;
                ring.Modulate = new Color(c0.R, c0.G, c0.B, 0f);
                continue;
            }

            float p = local / 0.72f;
            float easeOut = 1f - MathF.Pow(1f - p, 2.2f);
            float env = Mathf.Sin(p * Mathf.Pi);
            ring.Position = new Vector2(0f, Mathf.Lerp(78f, -155f, easeOut));
            ring.Scale = new Vector2(Mathf.Lerp(0.76f, 1.52f, easeOut), Mathf.Lerp(0.46f, 0.72f, easeOut)) * scaleMul;
            Color c = ring.Modulate;
            ring.Modulate = new Color(c.R, c.G, c.B, 0.90f * env);
        }

        if (_burstShockRing is not null)
        {
            float ringT = Mathf.Clamp(_elapsed / 0.62f, 0f, 1f);
            float ringOut = 1f - MathF.Pow(1f - ringT, 2.8f);
            _burstShockRing.Scale = Vector2.One * (Mathf.Lerp(0.24f, 1.65f, ringOut) * scaleMul);
            _burstShockRing.Modulate = new Color(1.0f, 0.93f, 0.62f, 0.85f * (1f - ringT) * (1f - ringT));
        }

        // Dazzling sunburst cross-flares peaking right at 0.14s
        float flareT = Mathf.Clamp(_elapsed / 0.68f, 0f, 1f);
        float flareEnv = Mathf.SmoothStep(0f, 0.16f, flareT) * Mathf.SmoothStep(1f, 0.25f, flareT);
        float flareLen = Mathf.Lerp(0.45f, 2.35f, 1f - MathF.Pow(1f - flareT, 2.6f)) * scaleMul;
        float flareThick = Mathf.Lerp(1.10f, 0.10f, flareT) * scaleMul;
        UpdateFlare(_flareH, flareLen, flareThick, flareEnv * 0.92f);
        UpdateFlare(_flareV, flareLen * 1.15f, flareThick, flareEnv * 0.95f);
        UpdateFlare(_flareDiagA, flareLen * 0.68f, flareThick * 0.72f, flareEnv * 0.76f);
        UpdateFlare(_flareDiagB, flareLen * 0.68f, flareThick * 0.72f, flareEnv * 0.76f);

        foreach (GlorySpark spark in _sparks)
        {
            if (_elapsed >= spark.Lifetime)
            {
                spark.Sprite.Visible = false;
                continue;
            }

            spark.Velocity *= MathF.Exp(-spark.Drag * dt);
            spark.Sprite.Position += spark.Velocity * dt;

            float p = _elapsed / spark.Lifetime;
            float twinkle = 0.70f + 0.30f * Mathf.Sin(_elapsed * 20f + spark.Phase);
            float alpha = Mathf.SmoothStep(0f, 0.10f, p) * Mathf.SmoothStep(1f, 0.26f, p) * twinkle;
            spark.Sprite.Scale = Vector2.One * (spark.BaseScale * Mathf.Lerp(1.15f, 0.25f, p));
            Color c = spark.Sprite.Modulate;
            spark.Sprite.Modulate = new Color(c.R, c.G, c.B, alpha);
        }
    }

    private static void UpdateFlare(Sprite2D? flare, float scaleX, float scaleY, float alpha)
    {
        if (flare is null)
        {
            return;
        }
        flare.Scale = new Vector2(scaleX, MathF.Max(0.02f, scaleY));
        flare.Modulate = new Color(1.0f, 0.96f, 0.76f, alpha);
    }
}
