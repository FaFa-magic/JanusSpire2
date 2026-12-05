using Godot;

namespace JanusSpire2.JanusSpire2Code.Nodes.Vfx;

/// <summary>
/// Shared texture loader and cached procedural VFX textures for Janus's custom combat effects.
/// </summary>
public static class JanusVfxTextures
{
    public const string AngelWingPath = "res://JanusSpire2/images/vfx/ianvs_angel_wing.png";
    public const string WhiteFlowerPath = "res://JanusSpire2/images/vfx/ianvs_white_flower.png";
    public const string PinkFlowerPath = "res://JanusSpire2/images/vfx/flower_sakura_pink.png";
    public const string BlueFlowerPath = "res://JanusSpire2/images/vfx/flower_sky_blue.png";
    public const string GoldFlowerPath = "res://JanusSpire2/images/vfx/flower_sun_gold.png";
    public const string LavenderFlowerPath = "res://JanusSpire2/images/vfx/flower_lavender.png";
    public const string MeadowGroundPath = "res://JanusSpire2/images/vfx/flower_meadow_ground.png";
    public const string OceanWaveCrestPath = "res://JanusSpire2/images/vfx/ocean_wave_crest.png";
    public const string AzureCrossStarPath = "res://JanusSpire2/images/vfx/azure_cross_star.png";
    public const string BlackCatLaughPath = "res://JanusSpire2/images/vfx/black_cat_laugh.png";

    private static Texture2D? _softGlow;
    private static Texture2D? _lightShaft;
    private static Texture2D? _haloRing;
    private static Texture2D? _starSparkle;
    private static Texture2D? _shockwaveRing;
    private static Texture2D? _crossFlareBeam;
    private static Texture2D? _waterDroplet;
    private static Texture2D? _confettiRect;
    private static Texture2D? _confettiDiamond;
    private static Texture2D? _confettiStar;
    private static Texture2D? _confettiRibbon;
    private static Texture2D? _comicLaughBar;
    private static Texture2D? _celestialClockRing;
    private static Texture2D? _softFeather;
    private static Texture2D? _softPetal;
    private static CanvasItemMaterial? _additiveMaterial;

    public static Texture2D? LoadTexture(string resourcePath) =>
        ResourceLoader.Load<Texture2D>(resourcePath);

    public static CanvasItemMaterial AdditiveMaterial =>
        _additiveMaterial ??= new CanvasItemMaterial
        {
            BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
        };

    public static Texture2D SoftGlow => _softGlow ??= CreateSoftGlow(128);
    public static Texture2D LightShaft => _lightShaft ??= CreateLightShaft(96, 256);
    public static Texture2D HaloRing => _haloRing ??= CreateHaloRing(192, 64);
    public static Texture2D StarSparkle => _starSparkle ??= CreateStarSparkle(64);
    public static Texture2D ShockwaveRing => _shockwaveRing ??= CreateShockwaveRing(256);
    public static Texture2D CrossFlareBeam => _crossFlareBeam ??= CreateCrossFlareBeam(256, 48);
    public static Texture2D WaterDroplet => _waterDroplet ??= CreateWaterDroplet(32);
    public static Texture2D ConfettiRect => _confettiRect ??= CreateConfettiRect(28, 16);
    public static Texture2D ConfettiDiamond => _confettiDiamond ??= CreateConfettiDiamond(28);
    public static Texture2D ConfettiStar => _confettiStar ??= CreateConfettiStar(36);
    public static Texture2D ConfettiRibbon => _confettiRibbon ??= CreateConfettiRibbon(40, 112);
    public static Texture2D ComicLaughBar => _comicLaughBar ??= CreateComicLaughBar(32, 64);
    public static Texture2D CelestialClockRing => _celestialClockRing ??= CreateCelestialClockRing(320);
    public static Texture2D SoftFeather => _softFeather ??= CreateSoftFeather(48, 112);
    public static Texture2D SoftPetal => _softPetal ??= CreateSoftPetal(44, 52);

    private static ImageTexture CreateSoftGlow(int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float dy = (y - half) / half;
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float t = Mathf.Clamp(1f - r, 0f, 1f);
                float alpha = t * t * (0.35f + 0.65f * t);
                image.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateLightShaft(int width, int height)
    {
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        float halfW = (width - 1) * 0.5f;
        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1);
            // Smooth top fade-in and gentle bottom fade-out, slightly widening downward
            float vFade = Mathf.SmoothStep(0f, 0.34f, v) * Mathf.SmoothStep(1f, 0.20f, v);
            float spread = Mathf.Lerp(0.42f, 0.95f, v);
            for (int x = 0; x < width; x++)
            {
                float dx = MathF.Abs((x - halfW) / halfW) / spread;
                float hFade = Mathf.Clamp(1f - dx, 0f, 1f);
                hFade = hFade * hFade * (0.4f + 0.6f * hFade);
                float alpha = hFade * vFade;
                image.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateHaloRing(int width, int height)
    {
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        float cx = (width - 1) * 0.5f;
        float cy = (height - 1) * 0.5f;
        float rx = cx * 0.66f;
        float ry = cy * 0.52f;
        for (int y = 0; y < height; y++)
        {
            float ny = (y - cy) / ry;
            float edgeY = Mathf.SmoothStep(1f, 0.78f, MathF.Abs((y - cy) / cy));
            for (int x = 0; x < width; x++)
            {
                float nx = (x - cx) / rx;
                float edgeX = Mathf.SmoothStep(1f, 0.78f, MathF.Abs((x - cx) / cx));
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float ringDelta = MathF.Abs(dist - 1f);
                float core = Mathf.Exp(-ringDelta * ringDelta * 55f);
                float glow = Mathf.Exp(-ringDelta * ringDelta * 10.5f) * 0.45f;
                // Slightly dimmer on the back arc to feel 3D
                float depthShade = ny < 0f ? 0.78f : 1.0f;
                float alpha = Mathf.Clamp((core + glow) * depthShade * edgeX * edgeY, 0f, 1f);
                image.SetPixel(x, y, new Color(1f, 0.98f, 0.90f, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateStarSparkle(int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float dy = MathF.Abs((y - half) / half);
            for (int x = 0; x < size; x++)
            {
                float dx = MathF.Abs((x - half) / half);
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float spikeH = Mathf.Exp(-dy * 14f) * Mathf.Clamp(1f - dx, 0f, 1f);
                float spikeV = Mathf.Exp(-dx * 14f) * Mathf.Clamp(1f - dy, 0f, 1f);
                float core = Mathf.Exp(-r * r * 14f);
                float alpha = Mathf.Clamp(core + (spikeH + spikeV) * 0.95f, 0f, 1f);
                image.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateShockwaveRing(int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float dy = (y - half) / half;
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float delta = r - 0.80f;
                float outer = delta > 0f ? Mathf.Exp(-delta * delta * 180f) : Mathf.Exp(-delta * delta * 36f);
                float rim = Mathf.Exp(-delta * delta * 320f) * 0.65f;
                float edgeMask = Mathf.SmoothStep(1f, 0.92f, r);
                float alpha = Mathf.Clamp((outer * 0.72f + rim) * edgeMask, 0f, 1f);
                image.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateCrossFlareBeam(int width, int height)
    {
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        float halfW = (width - 1) * 0.5f;
        float halfH = (height - 1) * 0.5f;
        for (int y = 0; y < height; y++)
        {
            float dy = MathF.Abs((y - halfH) / halfH);
            for (int x = 0; x < width; x++)
            {
                float dx = MathF.Abs((x - halfW) / halfW);
                float taper = Mathf.Clamp(1f - dx, 0f, 1f);
                float thickness = Mathf.Lerp(0.08f, 1.0f, taper * taper);
                float v = Mathf.Clamp(1f - dy / thickness, 0f, 1f);
                float alpha = v * v * (0.25f + 0.75f * taper);
                image.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateWaterDroplet(int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float dy = (y - half) / half;
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r >= 1f)
                {
                    image.SetPixel(x, y, Colors.Transparent);
                    continue;
                }
                float edge = Mathf.SmoothStep(1f, 0.72f, r);
                float spec = Mathf.Exp(-((dx + 0.28f) * (dx + 0.28f) + (dy + 0.28f) * (dy + 0.28f)) * 12f);
                float rim = Mathf.SmoothStep(0.35f, 0.85f, r) * 0.45f;
                float brightness = Mathf.Clamp(0.65f + spec * 0.5f + rim * 0.3f, 0f, 1f);
                float alpha = edge * Mathf.Clamp(0.55f + spec * 0.45f + rim * 0.35f, 0f, 1f);
                image.SetPixel(x, y, new Color(brightness, brightness, 1f, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateConfettiRect(int width, int height)
    {
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        float halfW = (width - 1) * 0.5f;
        float halfH = (height - 1) * 0.5f;
        for (int y = 0; y < height; y++)
        {
            float dy = MathF.Abs(y - halfH) - (halfH - 2.5f);
            for (int x = 0; x < width; x++)
            {
                float dx = MathF.Abs(x - halfW) - (halfW - 2.5f);
                float dist = Mathf.Sqrt(MathF.Max(dx, 0f) * MathF.Max(dx, 0f) + MathF.Max(dy, 0f) * MathF.Max(dy, 0f));
                float alpha = Mathf.SmoothStep(2.5f, 1.0f, dist);
                float sheen = 0.88f + 0.12f * (1f - y / (float)height);
                image.SetPixel(x, y, new Color(sheen, sheen, sheen, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateConfettiDiamond(int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float dy = MathF.Abs((y - half) / half);
            for (int x = 0; x < size; x++)
            {
                float dx = MathF.Abs((x - half) / half);
                float manhattan = dx * 1.15f + dy * 0.9f;
                float alpha = Mathf.SmoothStep(0.95f, 0.78f, manhattan);
                float sheen = 0.86f + 0.14f * (1f - dy);
                image.SetPixel(x, y, new Color(sheen, sheen, sheen, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateConfettiStar(int size)
    {
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float dy = (y - half) / half;
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);
                float starRadius = 0.44f + 0.44f * Mathf.Pow(0.5f + 0.5f * Mathf.Cos(angle * 5f - Mathf.Pi * 0.5f), 1.35f);
                float alpha = Mathf.SmoothStep(starRadius + 0.06f, starRadius - 0.04f, r);
                float sheen = 0.90f + 0.10f * Mathf.Clamp(1f - r, 0f, 1f);
                image.SetPixel(x, y, new Color(sheen, sheen, sheen, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateConfettiRibbon(int width, int height)
    {
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        float halfW = (width - 1) * 0.5f;
        for (int y = 0; y < height; y++)
        {
            float t = y / (float)(height - 1);
            // Graceful S-curl streamer ribbon
            float centerX = halfW + Mathf.Sin(t * Mathf.Pi * 3.0f) * (halfW * 0.46f);
            // Slightly tapered ribbon width with 3D twist illusion
            float twistWidth = Mathf.Lerp(3.2f, 7.6f, 0.5f + 0.5f * MathF.Abs(Mathf.Cos(t * Mathf.Pi * 3.0f)));
            float endFade = Mathf.SmoothStep(0f, 0.06f, t) * Mathf.SmoothStep(1f, 0.94f, t);
            float highlight = 0.78f + 0.22f * MathF.Abs(Mathf.Cos(t * Mathf.Pi * 3.0f));
            for (int x = 0; x < width; x++)
            {
                float dist = MathF.Abs(x - centerX);
                float alpha = Mathf.SmoothStep(twistWidth + 1.4f, twistWidth - 0.6f, dist) * endFade;
                image.SetPixel(x, y, new Color(highlight, highlight, highlight, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateComicLaughBar(int width, int height)
    {
        // Cute comic tapered golden-cream bar (wider at top, slightly tapered at bottom, crisp amber border)
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        float halfW = (width - 1) * 0.5f;
        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1);
            float halfBar = Mathf.Lerp(halfW * 0.62f, halfW * 0.34f, v);
            float topCap = Mathf.SmoothStep(0.04f, 0.14f, v);
            float botCap = Mathf.SmoothStep(0.96f, 0.86f, v);
            float vMask = topCap * botCap;
            for (int x = 0; x < width; x++)
            {
                float dx = MathF.Abs(x - halfW);
                float outer = Mathf.SmoothStep(halfBar + 2.2f, halfBar + 0.4f, dx) * vMask;
                if (outer <= 0.01f)
                {
                    image.SetPixel(x, y, Colors.Transparent);
                    continue;
                }

                float inner = Mathf.SmoothStep(halfBar - 1.4f, halfBar - 3.2f, dx)
                              * Mathf.SmoothStep(0.11f, 0.19f, v)
                              * Mathf.SmoothStep(0.89f, 0.81f, v);
                // Warm golden-amber outline around bright butter-cream fill (matching cute anime comic marks)
                Color borderCol = new(1.00f, 0.78f, 0.22f, outer);
                Color fillCol = new(1.00f, 0.98f, 0.84f, outer);
                image.SetPixel(x, y, borderCol.Lerp(fillCol, inner));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateCelestialClockRing(int size)
    {
        // Luminous double arcane clock ring with 12 delicate hour ticks & 4 cardinal diamond accents
        var image = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            float dy = (y - half) / half;
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 0.99f)
                {
                    image.SetPixel(x, y, Colors.Transparent);
                    continue;
                }

                float angle = Mathf.Atan2(dy, dx);
                float outerRing = Mathf.Exp(-MathF.Pow(r - 0.86f, 2f) * 900f);
                float innerRing = Mathf.Exp(-MathF.Pow(r - 0.72f, 2f) * 1400f) * 0.75f;
                float softBand = Mathf.Exp(-MathF.Pow(r - 0.79f, 2f) * 70f) * 0.22f;

                // 12 radial clock ticks between inner and outer ring
                float sector12 = MathF.Abs(Mathf.Sin(angle * 6f));
                float tickLine = Mathf.Exp(-sector12 * sector12 * 180f)
                                 * Mathf.SmoothStep(0.68f, 0.72f, r)
                                 * Mathf.SmoothStep(0.90f, 0.86f, r)
                                 * 0.85f;

                // 4 brighter cardinal star accents at 0, 90, 180, 270 deg
                float sector4 = MathF.Abs(Mathf.Sin(angle * 2f));
                float cardinal = Mathf.Exp(-sector4 * sector4 * 260f)
                                 * Mathf.Exp(-MathF.Pow(r - 0.86f, 2f) * 120f)
                                 * 0.95f;

                float alpha = Mathf.Clamp(outerRing + innerRing + softBand + tickLine + cardinal, 0f, 1f);
                image.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateSoftFeather(int width, int height)
    {
        // Graceful curved downy white angel feather with subtle quill highlight
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        float halfW = (width - 1) * 0.5f;
        for (int y = 0; y < height; y++)
        {
            float v = y / (float)(height - 1);
            // Gentle curved spine
            float spineX = halfW + Mathf.Sin(v * Mathf.Pi) * (halfW * 0.16f);
            // Plump tapered feather silhouette (wider near upper-mid, slender stem at bottom)
            float profile = v < 0.82f
                ? Mathf.Sin(Mathf.Clamp(v / 0.82f, 0f, 1f) * Mathf.Pi)
                : 0.08f * (1f - (v - 0.82f) / 0.18f);
            float vaneHalfW = halfW * 0.72f * MathF.Pow(MathF.Max(profile, 0f), 0.72f);
            // Subtle feather barb notches along the edges
            float barbWave = 0.88f + 0.12f * Mathf.Sin(v * 34f);

            for (int x = 0; x < width; x++)
            {
                float dx = MathF.Abs(x - spineX);
                float quill = Mathf.Exp(-dx * dx * 0.55f) * Mathf.SmoothStep(0.06f, 0.16f, v) * Mathf.SmoothStep(0.98f, 0.86f, v);
                float effectiveW = vaneHalfW * barbWave;
                float vane = effectiveW > 0.5f
                    ? Mathf.SmoothStep(effectiveW + 2.0f, effectiveW * 0.45f, dx)
                    : 0f;
                float alpha = Mathf.Clamp(MathF.Max(vane * 0.98f, quill), 0f, 1f);
                float lum = Mathf.Clamp(0.95f + 0.05f * quill, 0f, 1f);
                image.SetPixel(x, y, new Color(lum, lum, 1f, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }

    private static ImageTexture CreateSoftPetal(int width, int height)
    {
        // Soft sakura-like teardrop petal with delicate tip notch
        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        float halfW = (width - 1) * 0.5f;
        float halfH = (height - 1) * 0.5f;
        for (int y = 0; y < height; y++)
        {
            float ny = (y - halfH) / halfH; // -1 top, +1 bottom
            float widthFactor = Mathf.Clamp(1f - ny * 0.35f, 0.3f, 1.25f);
            for (int x = 0; x < width; x++)
            {
                float nx = (x - halfW) / (halfW * widthFactor);
                float r = Mathf.Sqrt(nx * nx + ny * ny);
                // Delicate sakura notch at top center
                float notch = ny < -0.52f ? MathF.Exp(-nx * nx * 24f) * 0.24f : 0f;
                float alpha = Mathf.SmoothStep(0.92f - notch, 0.72f - notch, r);
                float shade = 0.86f + 0.14f * Mathf.Clamp(1f - (ny + 1f) * 0.5f, 0f, 1f);
                image.SetPixel(x, y, new Color(1f, shade, shade, alpha));
            }
        }
        return ImageTexture.CreateFromImage(image);
    }
}
