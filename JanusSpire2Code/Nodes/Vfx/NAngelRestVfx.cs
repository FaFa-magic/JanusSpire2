using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.TestSupport;

namespace JanusSpire2.JanusSpire2Code.Nodes.Vfx;

/// <summary>
/// Warm sunlit morning repose VFX for Angel Rest ("天使的休憩"):
/// slanted golden sunbeams, drifting soft white feathers & sakura petals,
/// warm bokeh orbs, and 3 gentle rejuvenation ripples echoing +3 Energy & Draw 3.
/// </summary>
public partial class NAngelRestVfx : Node2D
{
    private const float TotalDuration = 1.95f;
    private const int FeatherCount = 9;
    private const int PetalCount = 16;
    private const int BokehCount = 14;

    private sealed class DriftingElement
    {
        public required Sprite2D Sprite { get; init; }
        public float Delay;
        public float Lifetime;
        public Vector2 StartPos;
        public Vector2 Velocity;
        public float SwayAmp;
        public float SwayFreq;
        public float Phase;
        public float BaseRotDeg;
        public float RotAmpDeg;
        public float BaseScale;
        public bool IsRising;
    }

    private readonly List<DriftingElement> _elements = [];
    private readonly List<Sprite2D> _sunbeams = [];
    private readonly List<(Sprite2D Ring, float Delay)> _rejuvRings = [];
    private Sprite2D? _warmAura;

    private float _elapsed;
    private bool _isBackLayer;

    public static void Play(Creature caster)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room)
        {
            return;
        }

        if (room.GetCreatureNode(caster) is not { } creatureNode)
        {
            return;
        }

        PlayAt(creatureNode.VfxSpawnPosition, room.BackCombatVfxContainer, room.CombatVfxContainer);
    }

    public static void PlayAt(Vector2 centerGlobalPos, Node? backContainer, Node? frontContainer)
    {
        if (backContainer is not null)
        {
            var back = new NAngelRestVfx
            {
                Name = "AngelRestBackVfx",
                GlobalPosition = centerGlobalPos,
                _isBackLayer = true,
            };
            backContainer.AddChildSafely(back);
            back.BuildVisuals();
        }

        if (frontContainer is not null)
        {
            var front = new NAngelRestVfx
            {
                Name = "AngelRestFrontVfx",
                GlobalPosition = centerGlobalPos,
                _isBackLayer = false,
            };
            frontContainer.AddChildSafely(front);
            front.BuildVisuals();
        }
    }

    private void BuildVisuals()
    {
        CanvasItemMaterial additive = JanusVfxTextures.AdditiveMaterial;

        if (_isBackLayer)
        {
            _warmAura = new Sprite2D
            {
                Name = "RestMorningAura",
                Texture = JanusVfxTextures.SoftGlow,
                Material = additive,
                Position = new Vector2(0f, -10f),
                Scale = Vector2.One * 2.8f,
                Modulate = new Color(1.0f, 0.88f, 0.66f, 0f),
            };
            AddChild(_warmAura);

            // Slanted golden morning window sunbeams
            Texture2D shaftTex = JanusVfxTextures.LightShaft;
            (float x, float y, float rot, float sx, float sy)[] beams =
            [
                (-62f, -105f, 22f, 1.05f, 2.05f),
                (8f, -116f, 22f, 1.38f, 2.20f),
                (76f, -96f, 22f, 0.92f, 1.90f),
            ];
            foreach (var b in beams)
            {
                var beam = new Sprite2D
                {
                    Name = "MorningSunbeam",
                    Texture = shaftTex,
                    Material = additive,
                    Position = new Vector2(b.x, b.y),
                    RotationDegrees = b.rot,
                    Scale = new Vector2(b.sx, b.sy),
                    Modulate = new Color(1.0f, 0.93f, 0.72f, 0f),
                };
                AddChild(beam);
                _sunbeams.Add(beam);
            }

            // Three soft warm rejuvenation rings gently rising (echoing +3 Energy & Draw 3)
            Texture2D ringTex = JanusVfxTextures.HaloRing;
            for (int i = 0; i < 3; i++)
            {
                var ring = new Sprite2D
                {
                    Name = $"RestRejuvRing_{i}",
                    Texture = ringTex,
                    Material = additive,
                    Position = new Vector2(0f, 64f),
                    Scale = new Vector2(0.85f, 0.62f),
                    Modulate = new Color(1.0f, 0.92f, 0.68f, 0f),
                };
                AddChild(ring);
                _rejuvRings.Add((ring, i * 0.18f));
            }

            return;
        }

        // Front layer: drifting downy white feathers, blush sakura petals, and warm morning bokeh orbs
        Texture2D featherTex = JanusVfxTextures.SoftFeather;
        for (int i = 0; i < FeatherCount; i++)
        {
            var sprite = new Sprite2D
            {
                Name = $"RestFeather_{i}",
                Texture = featherTex,
                Modulate = new Color(1.0f, 0.99f, 0.96f, 0f),
            };
            AddChild(sprite);

            _elements.Add(new DriftingElement
            {
                Sprite = sprite,
                Delay = Rng.Chaotic.NextFloat(0.0f, 0.36f),
                Lifetime = Rng.Chaotic.NextFloat(1.20f, 1.58f),
                StartPos = new Vector2(
                    Rng.Chaotic.NextFloat(-145f, 95f),
                    Rng.Chaotic.NextFloat(-175f, -55f)),
                Velocity = new Vector2(
                    Rng.Chaotic.NextFloat(36f, 78f),
                    Rng.Chaotic.NextFloat(58f, 108f)),
                SwayAmp = Rng.Chaotic.NextFloat(18f, 38f),
                SwayFreq = Rng.Chaotic.NextFloat(2.2f, 3.6f),
                Phase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
                BaseRotDeg = Rng.Chaotic.NextFloat(-40f, 40f),
                RotAmpDeg = Rng.Chaotic.NextFloat(18f, 34f),
                BaseScale = Rng.Chaotic.NextFloat(0.38f, 0.58f),
                IsRising = false,
            });
        }

        Texture2D petalTex = JanusVfxTextures.SoftPetal;
        Color[] petalColors =
        [
            new(1.00f, 0.78f, 0.86f, 1f),
            new(1.00f, 0.86f, 0.90f, 1f),
            new(1.00f, 0.84f, 0.78f, 1f),
        ];
        for (int i = 0; i < PetalCount; i++)
        {
            Color col = petalColors[i % petalColors.Length];
            var sprite = new Sprite2D
            {
                Name = $"RestPetal_{i}",
                Texture = petalTex,
                Modulate = new Color(col.R, col.G, col.B, 0f),
            };
            AddChild(sprite);

            _elements.Add(new DriftingElement
            {
                Sprite = sprite,
                Delay = Rng.Chaotic.NextFloat(0.04f, 0.65f),
                Lifetime = Rng.Chaotic.NextFloat(1.05f, 1.45f),
                StartPos = new Vector2(
                    Rng.Chaotic.NextFloat(-165f, 115f),
                    Rng.Chaotic.NextFloat(-165f, 20f)),
                Velocity = new Vector2(
                    Rng.Chaotic.NextFloat(42f, 95f),
                    Rng.Chaotic.NextFloat(38f, 88f)),
                SwayAmp = Rng.Chaotic.NextFloat(14f, 30f),
                SwayFreq = Rng.Chaotic.NextFloat(2.8f, 4.8f),
                Phase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
                BaseRotDeg = Rng.Chaotic.NextFloat(0f, 360f),
                RotAmpDeg = Rng.Chaotic.NextFloat(35f, 75f),
                BaseScale = Rng.Chaotic.NextFloat(0.26f, 0.44f),
                IsRising = false,
            });
        }

        Texture2D glowTex = JanusVfxTextures.SoftGlow;
        for (int i = 0; i < BokehCount; i++)
        {
            var sprite = new Sprite2D
            {
                Name = $"RestBokeh_{i}",
                Texture = glowTex,
                Material = additive,
                Modulate = new Color(1.0f, 0.94f, 0.74f, 0f),
            };
            AddChild(sprite);

            _elements.Add(new DriftingElement
            {
                Sprite = sprite,
                Delay = Rng.Chaotic.NextFloat(0.02f, 0.55f),
                Lifetime = Rng.Chaotic.NextFloat(0.95f, 1.45f),
                StartPos = new Vector2(
                    Rng.Chaotic.NextFloat(-125f, 125f),
                    Rng.Chaotic.NextFloat(-25f, 92f)),
                Velocity = new Vector2(
                    Rng.Chaotic.NextFloat(-16f, 24f),
                    Rng.Chaotic.NextFloat(-95f, -45f)),
                SwayAmp = Rng.Chaotic.NextFloat(8f, 20f),
                SwayFreq = Rng.Chaotic.NextFloat(1.8f, 3.2f),
                Phase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
                BaseRotDeg = 0f,
                RotAmpDeg = 0f,
                BaseScale = Rng.Chaotic.NextFloat(0.18f, 0.42f),
                IsRising = true,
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

        float t = _elapsed / TotalDuration;

        if (_isBackLayer)
        {
            float inT = Mathf.SmoothStep(0f, 0.22f, t);
            float outT = Mathf.SmoothStep(1f, 0.55f, t);
            float breathe = 1f + 0.06f * Mathf.Sin(_elapsed * 3.8f);

            if (_warmAura is not null)
            {
                _warmAura.Scale = Vector2.One * (2.9f * breathe);
                _warmAura.Modulate = new Color(1.0f, 0.90f, 0.68f, 0.40f * inT * outT);
            }

            for (int i = 0; i < _sunbeams.Count; i++)
            {
                float shimmer = 0.82f + 0.18f * Mathf.Sin(_elapsed * 3.4f + i * 1.4f);
                _sunbeams[i].Modulate = new Color(1.0f, 0.93f, 0.74f, 0.30f * inT * outT * shimmer);
            }

            foreach (var (ring, delay) in _rejuvRings)
            {
                float local = _elapsed - delay;
                if (local <= 0f || local >= 0.95f)
                {
                    ring.Modulate = new Color(1f, 0.92f, 0.68f, 0f);
                    continue;
                }

                float p = local / 0.95f;
                float easeOut = 1f - MathF.Pow(1f - p, 2.0f);
                float env = Mathf.Sin(p * Mathf.Pi);
                ring.Position = new Vector2(0f, Mathf.Lerp(74f, -130f, easeOut));
                ring.Scale = new Vector2(Mathf.Lerp(0.85f, 1.38f, easeOut), Mathf.Lerp(0.58f, 0.74f, easeOut));
                ring.Modulate = new Color(1.0f, 0.94f, 0.72f, 0.62f * env);
            }

            return;
        }

        foreach (DriftingElement elem in _elements)
        {
            float localT = _elapsed - elem.Delay;
            if (localT <= 0f || localT >= elem.Lifetime)
            {
                Color c0 = elem.Sprite.Modulate;
                elem.Sprite.Modulate = new Color(c0.R, c0.G, c0.B, 0f);
                continue;
            }

            float p = localT / elem.Lifetime;
            float env = Mathf.Sin(p * Mathf.Pi);
            float sway = Mathf.Sin(localT * elem.SwayFreq + elem.Phase) * elem.SwayAmp;

            elem.Sprite.Position = new Vector2(
                elem.StartPos.X + elem.Velocity.X * localT + sway,
                elem.StartPos.Y + elem.Velocity.Y * localT);
            elem.Sprite.RotationDegrees = elem.BaseRotDeg + Mathf.Cos(localT * elem.SwayFreq + elem.Phase) * elem.RotAmpDeg;

            if (elem.IsRising)
            {
                elem.Sprite.Scale = Vector2.One * (elem.BaseScale * (0.65f + 0.45f * env));
                Color c = elem.Sprite.Modulate;
                elem.Sprite.Modulate = new Color(c.R, c.G, c.B, 0.68f * env);
            }
            else
            {
                float tumble = 0.68f + 0.32f * MathF.Abs(Mathf.Cos(localT * 3.2f + elem.Phase));
                elem.Sprite.Scale = new Vector2(elem.BaseScale, elem.BaseScale * tumble);
                Color c = elem.Sprite.Modulate;
                elem.Sprite.Modulate = new Color(c.R, c.G, c.B, 0.95f * MathF.Pow(env, 0.65f));
            }
        }
    }
}
