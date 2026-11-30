namespace SpellBrigadeElements.Core;

using System;

/// <summary>
/// Recolours a spell's colours (often HDR, so channels above 1 make bloom) into a new element's palette.
/// Works on the colour's hue and saturation and keeps its light/dark shape, so gradients still fade the same way.
/// </summary>
public static class ElementPalette
{
    /// <summary>Earth: dusty brown/ochre, with much less glow than the golden plain spell it starts from.</summary>
    public static (float r, float g, float b) Earth(float r, float g, float b)
    {
        var m = MathF.Max(r, MathF.Max(g, b));
        if (m <= 1e-4f) return (r, g, b);
        // split HDR intensity off: a colour of (6, 5, 0.6) is a bright gold at 6x
        var k = m > 1f ? m : 1f;
        float nr = r / k, ng = g / k, nb = b / k;
        var max = MathF.Max(nr, MathF.Max(ng, nb));
        var min = MathF.Min(nr, MathF.Min(ng, nb));
        var s = max <= 0f ? 0f : (max - min) / max;
        var v = max;
        // brown stays dusty: the glow is cut to about an eighth of what it was above 1
        var glow = 1f + (k - 1f) * 0.12f;
        var ns = Math.Clamp(s * 0.7f + 0.25f, 0.3f, 0.65f);
        var nv = v * 0.85f;
        var (hr, hg, hb) = Hsv(28f / 360f, ns, nv);
        return (hr * glow, hg * glow, hb * glow);
    }

    /// <summary>True when the colour already is an Earth colour (or a black/grey with nothing to map).</summary>
    public static bool IsEarth(float r, float g, float b)
    {
        var max = MathF.Max(r, MathF.Max(g, b));
        var min = MathF.Min(r, MathF.Min(g, b));
        if (max < 0.02f) return true;
        var s = (max - min) / max;
        if (s > 0.66f) return false;
        if (r < g || g < b) return false;
        // hue of a red > green > blue colour: (g - b) / (r - b) * 60 degrees
        var h = r - b <= 0f ? 0f : (g - b) / (r - b) * 60f;
        return MathF.Abs(h - 28f) < 1.5f;
    }

    /// <summary>Hue of Air's spells (degrees): the pale sage green of its UI colour 9EBF8A.</summary>
    public const float AirHue = 100f;

    /// <summary>
    /// Air: pale, airy sage green. Lighter and less saturated than the plain gold, with part of the glow kept so the
    /// wind still reads as bright, but nowhere near the plain spell's 6x bloom.
    /// </summary>
    public static (float r, float g, float b) Air(float r, float g, float b)
    {
        var m = MathF.Max(r, MathF.Max(g, b));
        if (m <= 1e-4f) return (r, g, b);
        var k = m > 1f ? m : 1f;
        float nr = r / k, ng = g / k, nb = b / k;
        var max = MathF.Max(nr, MathF.Max(ng, nb));
        var min = MathF.Min(nr, MathF.Min(ng, nb));
        var s = max <= 0f ? 0f : (max - min) / max;
        var glow = 1f + (k - 1f) * 0.3f;
        var ns = Math.Clamp(s * 0.4f + 0.12f, 0.15f, 0.42f);
        var nv = MathF.Min(1f, max * 0.9f + 0.1f);
        var (hr, hg, hb) = Hsv(AirHue / 360f, ns, nv);
        return (hr * glow, hg * glow, hb * glow);
    }

    /// <summary>True when the colour already is an Air colour (or a black/grey with nothing to map).</summary>
    public static bool IsAir(float r, float g, float b)
    {
        var max = MathF.Max(r, MathF.Max(g, b));
        var min = MathF.Min(r, MathF.Min(g, b));
        if (max < 0.02f) return true;
        var s = (max - min) / max;
        if (s > 0.43f) return false;
        if (s < 0.01f) return true;
        return MathF.Abs(Hue(r, g, b) - AirHue) < 2f;
    }

    /// <summary>Hue in degrees (0-360).</summary>
    public static float Hue(float r, float g, float b)
    {
        var max = MathF.Max(r, MathF.Max(g, b));
        var min = MathF.Min(r, MathF.Min(g, b));
        var d = max - min;
        if (d <= 0f) return 0f;
        float h;
        if (max == r) h = (g - b) / d % 6f;
        else if (max == g) h = (b - r) / d + 2f;
        else h = (r - g) / d + 4f;
        h *= 60f;
        return h < 0f ? h + 360f : h;
    }

    private static (float, float, float) Hsv(float h, float s, float v)
    {
        h = (h % 1f + 1f) % 1f * 6f;
        var i = (int)MathF.Floor(h);
        var f = h - i;
        float p = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
        return i switch
        {
            0 => (v, t, p),
            1 => (q, v, p),
            2 => (p, v, t),
            3 => (p, q, v),
            4 => (t, p, v),
            _ => (v, p, q),
        };
    }
}
