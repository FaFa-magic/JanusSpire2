using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.TestSupport;

namespace JanusSpire2.JanusSpire2Code.Nodes.Vfx;

/// <summary>
/// Brief spring meadow and multi-variety flower bloom around the caster's feet
/// when playing Flower Crossing ("花开的路口").
/// Uses both BackCombatVfxContainer (ground + back blossoms) and CombatVfxContainer (front blossoms + petals)
/// so the character stands naturally inside the flowerbed.
/// </summary>
public partial class NFlowerCrossingVfx : Node2D
{
    private static readonly string[] FlowerTexturePaths =
    [
        JanusVfxTextures.WhiteFlowerPath,
        JanusVfxTextures.PinkFlowerPath,
        JanusVfxTextures.BlueFlowerPath,
        JanusVfxTextures.GoldFlowerPath,
        JanusVfxTextures.LavenderFlowerPath,
    ];

    private static readonly Color[] PetalTintPalette =
    [
        new(1.00f, 0.98f, 0.96f, 0.90f),
        new(1.00f, 0.78f, 0.86f, 0.90f),
        new(0.68f, 0.88f, 1.00f, 0.90f),
        new(1.00f, 0.92f, 0.56f, 0.90f),
        new(0.84f, 0.74f, 1.00f, 0.90f),
    ];

    private const float TotalDuration = 2.55f;
    private const float FadeOutStart = 1.80f;
    private const float MeadowRadiusX = 285f;
    private const float MeadowRadiusY = 74f;
    private const int TotalFlowerCount = 46;
    private const int FloatingPetalCount = 22;

    private sealed class BloomingFlower
    {
        public required Sprite2D Sprite { get; init; }
        public float Delay;
        public float TargetScale;
        public float TargetAlpha;
        public float BaseRotationDeg;
        public float SwayAmpDeg;
        public float SwaySpeed;
        public float SwayPhase;
    }

    private sealed class DriftingPetal
    {
        public required Sprite2D Sprite { get; init; }
        public float Delay;
        public float Lifetime;
        public Vector2 StartPos;
        public Vector2 Velocity;
        public float SwayAmp;
        public float SwayFreq;
        public float Phase;
        public float SpinSpeed;
        public float BaseScale;
    }

    private readonly List<BloomingFlower> _flowers = [];
    private readonly List<DriftingPetal> _petals = [];
    private Sprite2D? _meadowGround;
    private Sprite2D? _groundGlow;
    private float _elapsed;
    private bool _isBackLayer;

    public static void Play(Creature caster)
    {
        if (TestMode.IsOn || NCombatRoom.Instance is not { } room)
        {
            return;
        }

        var creatureNode = room.GetCreatureNode(caster);
        if (creatureNode is null)
        {
            return;
        }

        Vector2 feetPos = creatureNode.GlobalPosition + new Vector2(0f, 8f);
        PlayAt(feetPos, room.BackCombatVfxContainer, room.CombatVfxContainer);
    }

    public static void PlayAt(Vector2 feetGlobalPos, Node? backContainer, Node? frontContainer)
    {
        if (backContainer is null && frontContainer is null)
        {
            return;
        }

        List<Texture2D> flowerTextures = [];
        foreach (string path in FlowerTexturePaths)
        {
            if (JanusVfxTextures.LoadTexture(path) is { } tex)
            {
                flowerTextures.Add(tex);
            }
        }

        // Pre-generate non-overlapping flower spots across a wide ellipse around her feet
        List<Vector2> spots = GenerateFlowerPositions(TotalFlowerCount);
        spots.Sort((a, b) => a.Y.CompareTo(b.Y));

        List<Vector2> backSpots = [];
        List<Vector2> frontSpots = [];
        foreach (Vector2 spot in spots)
        {
            if (spot.Y < 8f)
            {
                backSpots.Add(spot);
            }
            else
            {
                frontSpots.Add(spot);
            }
        }

        if (backContainer is not null)
        {
            var backLayer = new NFlowerCrossingVfx
            {
                Name = "FlowerCrossingBackVfx",
                GlobalPosition = feetGlobalPos,
                _isBackLayer = true,
            };
            backContainer.AddChildSafely(backLayer);
            backLayer.PopulateMeadowAndFlowers(flowerTextures, backSpots);
        }

        if (frontContainer is not null)
        {
            var frontLayer = new NFlowerCrossingVfx
            {
                Name = "FlowerCrossingFrontVfx",
                GlobalPosition = feetGlobalPos,
                _isBackLayer = false,
            };
            frontContainer.AddChildSafely(frontLayer);
            frontLayer.PopulateMeadowAndFlowers(flowerTextures, frontSpots);
        }
    }

    private void PopulateMeadowAndFlowers(List<Texture2D> flowerTextures, List<Vector2> spots)
    {
        if (_isBackLayer)
        {
            _groundGlow = new Sprite2D
            {
                Name = "SpringGroundGlow",
                Texture = JanusVfxTextures.SoftGlow,
                Material = JanusVfxTextures.AdditiveMaterial,
                Position = new Vector2(0f, 4f),
                Scale = new Vector2(5.4f, 1.75f),
                Modulate = new Color(0.78f, 1.0f, 0.68f, 0f),
            };
            AddChild(_groundGlow);

            if (JanusVfxTextures.LoadTexture(JanusVfxTextures.MeadowGroundPath) is { } meadowTex)
            {
                _meadowGround = new Sprite2D
                {
                    Name = "MeadowGroundPatch",
                    Texture = meadowTex,
                    Position = new Vector2(0f, 6f),
                    Scale = new Vector2(0.72f, 0.66f),
                    Modulate = new Color(1f, 1f, 1f, 0f),
                };
                AddChild(_meadowGround);
            }
        }

        if (flowerTextures.Count > 0)
        {
            for (int i = 0; i < spots.Count; i++)
            {
                Vector2 spot = spots[i];
                Texture2D tex = flowerTextures[Rng.Chaotic.NextInt(flowerTextures.Count)];

                // Depth scaling: closer (larger Y) flowers are slightly bigger for natural perspective
                float depth = Mathf.InverseLerp(-MeadowRadiusY, MeadowRadiusY, spot.Y);
                float radialNorm = Mathf.Sqrt(
                    (spot.X / MeadowRadiusX) * (spot.X / MeadowRadiusX) +
                    (spot.Y / MeadowRadiusY) * (spot.Y / MeadowRadiusY));

                float targetScale = Rng.Chaotic.NextFloat(0.21f, 0.31f) + depth * 0.08f;
                float delay = 0.04f + Mathf.Clamp(radialNorm, 0f, 1f) * 0.26f + Rng.Chaotic.NextFloat(0f, 0.08f);
                float baseRot = Rng.Chaotic.NextFloat(-16f, 16f);

                // Offset bottom of stem near pivot (256x256 texture -> bottom stem sits around y=+108 from center)
                var sprite = new Sprite2D
                {
                    Name = $"BloomFlower_{i}",
                    Texture = tex,
                    Position = spot,
                    Offset = new Vector2(0f, -104f),
                    FlipH = Rng.Chaotic.NextBool(),
                    RotationDegrees = baseRot,
                    Scale = Vector2.One * 0.01f,
                    Modulate = new Color(1f, 1f, 1f, 0f),
                };
                AddChild(sprite);

                _flowers.Add(new BloomingFlower
                {
                    Sprite = sprite,
                    Delay = delay,
                    TargetScale = targetScale,
                    TargetAlpha = Rng.Chaotic.NextFloat(0.88f, 1.0f),
                    BaseRotationDeg = baseRot,
                    SwayAmpDeg = Rng.Chaotic.NextFloat(2.5f, 5.5f),
                    SwaySpeed = Rng.Chaotic.NextFloat(1.8f, 3.0f),
                    SwayPhase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
                });
            }
        }

        if (!_isBackLayer)
        {
            Texture2D sparkleTex = JanusVfxTextures.StarSparkle;
            Texture2D petalTex = JanusVfxTextures.ConfettiDiamond;
            for (int i = 0; i < FloatingPetalCount; i++)
            {
                bool isSparkle = i % 3 == 0;
                Color tint = isSparkle
                    ? new Color(1.0f, 0.97f, 0.72f, 0.85f)
                    : PetalTintPalette[Rng.Chaotic.NextInt(PetalTintPalette.Length)];

                var sprite = new Sprite2D
                {
                    Name = isSparkle ? $"BloomSparkle_{i}" : $"BloomPetal_{i}",
                    Texture = isSparkle ? sparkleTex : petalTex,
                    Material = isSparkle ? JanusVfxTextures.AdditiveMaterial : null,
                    Modulate = new Color(tint.R, tint.G, tint.B, 0f),
                    Scale = Vector2.One * 0.01f,
                };
                AddChild(sprite);

                _petals.Add(new DriftingPetal
                {
                    Sprite = sprite,
                    Delay = Rng.Chaotic.NextFloat(0.10f, 0.85f),
                    Lifetime = Rng.Chaotic.NextFloat(1.1f, 1.65f),
                    StartPos = new Vector2(
                        Rng.Chaotic.NextFloat(-MeadowRadiusX * 0.85f, MeadowRadiusX * 0.85f),
                        Rng.Chaotic.NextFloat(-MeadowRadiusY * 0.5f, MeadowRadiusY * 0.65f)),
                    Velocity = new Vector2(
                        Rng.Chaotic.NextFloat(-24f, 32f),
                        Rng.Chaotic.NextFloat(-95f, -48f)),
                    SwayAmp = Rng.Chaotic.NextFloat(10f, 26f),
                    SwayFreq = Rng.Chaotic.NextFloat(2.0f, 3.8f),
                    Phase = Rng.Chaotic.NextFloat(0f, Mathf.Tau),
                    SpinSpeed = Rng.Chaotic.NextFloat(-150f, 150f),
                    BaseScale = isSparkle
                        ? Rng.Chaotic.NextFloat(0.22f, 0.42f)
                        : Rng.Chaotic.NextFloat(0.32f, 0.56f),
                });
            }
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

        float fadeOut = _elapsed <= FadeOutStart
            ? 1f
            : Mathf.Clamp(1f - (_elapsed - FadeOutStart) / (TotalDuration - FadeOutStart), 0f, 1f);
        float smoothFadeOut = fadeOut * fadeOut * (3f - 2f * fadeOut);

        if (_meadowGround is not null)
        {
            float inT = Mathf.Clamp(_elapsed / 0.32f, 0f, 1f);
            float easeIn = 1f - (1f - inT) * (1f - inT) * (1f - inT);
            float scaleX = Mathf.Lerp(0.68f, 0.84f, easeIn);
            float scaleY = Mathf.Lerp(0.62f, 0.78f, easeIn);
            _meadowGround.Scale = new Vector2(scaleX, scaleY);
            _meadowGround.Modulate = new Color(1f, 1f, 1f, 0.90f * easeIn * smoothFadeOut);
        }

        if (_groundGlow is not null)
        {
            float inT = Mathf.Clamp(_elapsed / 0.25f, 0f, 1f);
            float pulse = 0.92f + 0.08f * Mathf.Sin(_elapsed * 3.2f);
            _groundGlow.Modulate = new Color(0.80f, 1.0f, 0.70f, 0.26f * inT * pulse * smoothFadeOut);
        }

        foreach (BloomingFlower flower in _flowers)
        {
            float localT = _elapsed - flower.Delay;
            if (localT <= 0f)
            {
                continue;
            }

            float popT = Mathf.Clamp(localT / 0.30f, 0f, 1f);
            // Smooth spring-overshoot pop-out
            float overshoot = EaseOutBack(popT);
            float fadeShrink = Mathf.Lerp(0.76f, 1f, smoothFadeOut);
            float scale = Mathf.Max(0.01f, flower.TargetScale * overshoot * fadeShrink);
            float alpha = Mathf.Clamp(localT / 0.16f, 0f, 1f) * flower.TargetAlpha * smoothFadeOut;

            float sway = Mathf.Sin(_elapsed * flower.SwaySpeed + flower.SwayPhase) * flower.SwayAmpDeg;
            flower.Sprite.Scale = new Vector2(scale, scale);
            flower.Sprite.RotationDegrees = flower.BaseRotationDeg + sway;
            flower.Sprite.Modulate = new Color(1f, 1f, 1f, alpha);
        }

        foreach (DriftingPetal petal in _petals)
        {
            float localT = _elapsed - petal.Delay;
            if (localT <= 0f || localT >= petal.Lifetime)
            {
                petal.Sprite.Modulate = new Color(petal.Sprite.Modulate.R, petal.Sprite.Modulate.G, petal.Sprite.Modulate.B, 0f);
                continue;
            }

            float p = localT / petal.Lifetime;
            float env = Mathf.Sin(p * Mathf.Pi);
            float x = petal.StartPos.X + petal.Velocity.X * localT + Mathf.Sin(localT * petal.SwayFreq + petal.Phase) * petal.SwayAmp;
            float y = petal.StartPos.Y + petal.Velocity.Y * localT + 18f * localT * localT;

            petal.Sprite.Position = new Vector2(x, y);
            petal.Sprite.RotationDegrees = localT * petal.SpinSpeed;
            float tumble = 0.55f + 0.45f * MathF.Abs(Mathf.Cos(localT * 4.5f + petal.Phase));
            petal.Sprite.Scale = new Vector2(petal.BaseScale, petal.BaseScale * tumble);
            Color c = petal.Sprite.Modulate;
            petal.Sprite.Modulate = new Color(c.R, c.G, c.B, 0.88f * env * smoothFadeOut);
        }
    }

    private static List<Vector2> GenerateFlowerPositions(int count)
    {
        List<Vector2> result = new(count);
        const float minDistSq = 36f * 36f;

        for (int i = 0; i < count; i++)
        {
            Vector2 best = Vector2.Zero;
            for (int attempt = 0; attempt < 14; attempt++)
            {
                // Uniformly sample an elliptical disk, biased slightly away from exact center foot point
                float angle = Rng.Chaotic.NextFloat(0f, Mathf.Tau);
                float radius = Mathf.Sqrt(Rng.Chaotic.NextFloat(0.08f, 0.96f));
                Vector2 candidate = new(
                    Mathf.Cos(angle) * radius * MeadowRadiusX,
                    Mathf.Sin(angle) * radius * MeadowRadiusY);

                // Avoid covering her immediate center dirt path too densely so the crossroads path peeks through!
                if (MathF.Abs(candidate.X) < 42f && candidate.Y is > -14f and < 18f && attempt < 10)
                {
                    continue;
                }

                bool overlaps = false;
                for (int j = 0; j < result.Count; j++)
                {
                    if (result[j].DistanceSquaredTo(candidate) < minDistSq)
                    {
                        overlaps = true;
                        break;
                    }
                }

                best = candidate;
                if (!overlaps)
                {
                    break;
                }
            }

            result.Add(best);
        }

        return result;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
