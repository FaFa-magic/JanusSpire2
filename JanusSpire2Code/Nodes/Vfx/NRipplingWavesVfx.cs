using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.TestSupport;

namespace JanusSpire2.JanusSpire2Code.Nodes.Vfx;

/// <summary>
/// Sweeping ocean wave VFX surging across the enemy side when Rippling Blue Waves ("碧波荡漾") deals damage.
/// Plays once per card play regardless of multi-hit count.
/// </summary>
public partial class NRipplingWavesVfx : Node2D
{
    private const float WaveDuration = 1.05f;
    private const float TotalDuration = 1.38f;
    private const int SprayDropletCount = 30;

    private sealed class SprayParticle
    {
        public required Sprite2D Sprite { get; init; }
        public float SpawnTime;
        public float Lifetime;
        public Vector2 SpawnOffset;
        public Vector2 Velocity;
        public float BaseScale;
        public float SpinSpeed;
        public bool Spawned;
    }

    private readonly List<SprayParticle> _spray = [];
    private Sprite2D? _mainWave;
    private Sprite2D? _shimmerWave;
    private Sprite2D? _foamGlow;
    private float _startX;
    private float _endX;
    private float _baseY;
    private float _waveScale;
    private float _elapsed;
    private bool _isBackLayer;

    public static void Play(IReadOnlyCollection<Creature> enemies)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room || enemies.Count == 0)
        {
            return;
        }

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float sumFloorY = 0f;
        float sumCenterY = 0f;
        int validCount = 0;

        foreach (Creature enemy in enemies)
        {
            if (room.GetCreatureNode(enemy) is not { } node)
            {
                continue;
            }

            float x = node.GlobalPosition.X;
            if (x < minX) minX = x;
            if (x > maxX) maxX = x;
            sumFloorY += node.GlobalPosition.Y;
            sumCenterY += node.VfxSpawnPosition.Y;
            validCount++;
        }

        if (validCount == 0)
        {
            return;
        }

        float avgFloorY = sumFloorY / validCount;
        float avgCenterY = sumCenterY / validCount;
        float midY = Mathf.Lerp(avgFloorY, avgCenterY, 0.45f);
        float span = MathF.Max(220f, maxX - minX);
        float waveScale = Mathf.Clamp(0.76f + span / 1600f, 0.78f, 1.05f);

        PlayRange(
            minX - 240f,
            maxX + 260f,
            midY,
            waveScale,
            room.BackCombatVfxContainer,
            room.CombatVfxContainer);
    }

    public static void PlayRange(
        float startX,
        float endX,
        float baseY,
        float waveScale,
        Node? backContainer,
        Node? frontContainer)
    {
        Texture2D? waveTex = JanusVfxTextures.LoadTexture(JanusVfxTextures.OceanWaveCrestPath);
        if (waveTex is null)
        {
            return;
        }

        if (backContainer is not null)
        {
            var back = new NRipplingWavesVfx
            {
                Name = "RipplingWavesBackVfx",
                _startX = startX - 55f,
                _endX = endX - 25f,
                _baseY = baseY - 22f,
                _waveScale = waveScale * 1.12f,
                _isBackLayer = true,
            };
            backContainer.AddChildSafely(back);
            back.BuildVisuals(waveTex);
        }

        if (frontContainer is not null)
        {
            var front = new NRipplingWavesVfx
            {
                Name = "RipplingWavesFrontVfx",
                _startX = startX,
                _endX = endX,
                _baseY = baseY + 6f,
                _waveScale = waveScale,
                _isBackLayer = false,
            };
            frontContainer.AddChildSafely(front);
            front.BuildVisuals(waveTex);
        }
    }

    private void BuildVisuals(Texture2D waveTex)
    {
        if (_isBackLayer)
        {
            _mainWave = new Sprite2D
            {
                Name = "BackOceanSwell",
                Texture = waveTex,
                Position = new Vector2(_startX, _baseY),
                Scale = Vector2.One * _waveScale,
                Modulate = new Color(0.28f, 0.74f, 0.98f, 0f),
            };
            AddChild(_mainWave);
            return;
        }

        _foamGlow = new Sprite2D
        {
            Name = "WaveAquaGlow",
            Texture = JanusVfxTextures.SoftGlow,
            Material = JanusVfxTextures.AdditiveMaterial,
            Position = new Vector2(_startX + 40f, _baseY - 12f),
            Scale = new Vector2(4.2f, 2.2f) * _waveScale,
            Modulate = new Color(0.25f, 0.86f, 1.0f, 0f),
        };
        AddChild(_foamGlow);

        _mainWave = new Sprite2D
        {
            Name = "MainOceanWave",
            Texture = waveTex,
            Position = new Vector2(_startX, _baseY),
            Scale = Vector2.One * _waveScale,
            Modulate = new Color(0.96f, 0.99f, 1.0f, 0f),
        };
        AddChild(_mainWave);

        _shimmerWave = new Sprite2D
        {
            Name = "OceanWaveHighlight",
            Texture = waveTex,
            Material = JanusVfxTextures.AdditiveMaterial,
            Position = new Vector2(_startX + 12f, _baseY - 4f),
            Scale = Vector2.One * (_waveScale * 1.02f),
            Modulate = new Color(0.55f, 0.94f, 1.0f, 0f),
        };
        AddChild(_shimmerWave);

        Texture2D dropletTex = JanusVfxTextures.WaterDroplet;
        Texture2D sparkleTex = JanusVfxTextures.StarSparkle;
        for (int i = 0; i < SprayDropletCount; i++)
        {
            bool isGlint = i % 4 == 0;
            var sprite = new Sprite2D
            {
                Name = isGlint ? $"WaveGlint_{i}" : $"WaveDroplet_{i}",
                Texture = isGlint ? sparkleTex : dropletTex,
                Material = isGlint ? JanusVfxTextures.AdditiveMaterial : null,
                Visible = false,
                Modulate = isGlint
                    ? new Color(0.76f, 0.98f, 1.0f, 0.95f)
                    : new Color(0.72f, 0.94f, 1.0f, 0.90f),
            };
            AddChild(sprite);

            _spray.Add(new SprayParticle
            {
                Sprite = sprite,
                SpawnTime = Rng.Chaotic.NextFloat(0.08f, WaveDuration * 0.78f),
                Lifetime = Rng.Chaotic.NextFloat(0.36f, 0.62f),
                SpawnOffset = new Vector2(
                    Rng.Chaotic.NextFloat(-60f, 150f) * _waveScale,
                    Rng.Chaotic.NextFloat(-120f, 55f) * _waveScale),
                Velocity = new Vector2(
                    Rng.Chaotic.NextFloat(90f, 260f),
                    Rng.Chaotic.NextFloat(-240f, -70f)),
                BaseScale = isGlint
                    ? Rng.Chaotic.NextFloat(0.24f, 0.48f)
                    : Rng.Chaotic.NextFloat(0.28f, 0.68f),
                SpinSpeed = Rng.Chaotic.NextFloat(-180f, 180f),
            });
        }
    }

    public override void _Process(double delta)
    {
        _elapsed += (float)delta;
        if (_elapsed >= TotalDuration)
        {
            this.QueueFreeSafely();
            return;
        }

        float t = Mathf.Clamp(_elapsed / WaveDuration, 0f, 1f);
        // Smooth surging motion: fast energetic sweep through the center, gently decelerating at exit
        float moveEase = 1f - MathF.Pow(1f - t, 1.85f);
        float currentX = Mathf.Lerp(_startX, _endX, moveEase);
        float crestArcY = -Mathf.Sin(t * Mathf.Pi) * 32f * _waveScale;
        float bobY = Mathf.Sin(t * Mathf.Tau * 1.5f) * 7f;
        Vector2 wavePos = new(currentX, _baseY + crestArcY + bobY);

        float fadeIn = Mathf.SmoothStep(0f, 0.16f, t);
        float fadeOut = Mathf.SmoothStep(1f, 0.68f, t);
        float alphaEnv = fadeIn * fadeOut;

        float stretchX = _waveScale * Mathf.Lerp(0.86f, 1.18f, Mathf.Sin(t * Mathf.Pi));
        float stretchY = _waveScale * Mathf.Lerp(0.82f, 1.08f, Mathf.Sin(t * Mathf.Pi));
        float rotDeg = Mathf.Lerp(-6f, 7f, t);

        if (_mainWave is not null)
        {
            _mainWave.Position = wavePos;
            _mainWave.Scale = new Vector2(stretchX, stretchY);
            _mainWave.RotationDegrees = rotDeg;
            Color c = _mainWave.Modulate;
            float peakAlpha = _isBackLayer ? 0.68f : 0.94f;
            _mainWave.Modulate = new Color(c.R, c.G, c.B, peakAlpha * alphaEnv);
        }

        if (_shimmerWave is not null)
        {
            _shimmerWave.Position = wavePos + new Vector2(14f, -6f);
            _shimmerWave.Scale = new Vector2(stretchX * 1.03f, stretchY * 1.03f);
            _shimmerWave.RotationDegrees = rotDeg + 1.5f;
            _shimmerWave.Modulate = new Color(0.55f, 0.95f, 1.0f, 0.40f * alphaEnv);
        }

        if (_foamGlow is not null)
        {
            _foamGlow.Position = wavePos + new Vector2(56f * _waveScale, -16f * _waveScale);
            _foamGlow.Modulate = new Color(0.28f, 0.88f, 1.0f, 0.34f * alphaEnv);
        }

        foreach (SprayParticle p in _spray)
        {
            if (_elapsed < p.SpawnTime)
            {
                continue;
            }

            float age = _elapsed - p.SpawnTime;
            if (age >= p.Lifetime)
            {
                p.Sprite.Visible = false;
                continue;
            }

            if (!p.Spawned)
            {
                p.Spawned = true;
                p.Sprite.Visible = true;
                p.Sprite.Position = wavePos + p.SpawnOffset;
            }

            float dt = (float)delta;
            p.Velocity.Y += 560f * dt;
            p.Sprite.Position += p.Velocity * dt;
            p.Sprite.RotationDegrees += p.SpinSpeed * dt;

            float lifeT = age / p.Lifetime;
            float fade = Mathf.SmoothStep(0f, 0.14f, lifeT) * Mathf.SmoothStep(1f, 0.40f, lifeT);
            p.Sprite.Scale = Vector2.One * (p.BaseScale * Mathf.Lerp(1.05f, 0.45f, lifeT));
            Color c = p.Sprite.Modulate;
            p.Sprite.Modulate = new Color(c.R, c.G, c.B, fade * 0.92f);
        }
    }
}
