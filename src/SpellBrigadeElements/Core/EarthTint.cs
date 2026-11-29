namespace SpellBrigadeElements.Core;

using System;

/// <summary>
/// Turns a Fire-coloured pixel into an Earth (brown/ochre) one. Works in HSV so the art keeps its light and dark
/// detail: hue moves to ochre, saturation is held in an earthy band, brightness drops a little. Near-grey pixels
/// (white highlights, black outlines) only get a light warm tint.
/// </summary>
public static class EarthTint
{
    private const float Hue = 28f / 360f;      // earthy brown
    private const float FireHue = 18f / 360f;  // typical Fire orange-red

    public static (byte r, byte g, byte b) Apply(byte r, byte g, byte b)
    {
        float rf = r / 255f, gf = g / 255f, bf = b / 255f;
        var max = MathF.Max(rf, MathF.Max(gf, bf));
        var min = MathF.Min(rf, MathF.Min(gf, bf));
        var v = max;
        var s = max <= 0f ? 0f : (max - min) / max;
        if (s < 0.12f)
        {
            // keep greys, warm them slightly
            return (To(v * 1.0f), To(v * 0.92f), To(v * 0.8f));
        }

        var h = HueOf(rf, gf, bf, max, min);
        // keep a little of the art's own hue variation around Fire's orange
        var d = h - FireHue;
        if (d > 0.5f) d -= 1f;
        if (d < -0.5f) d += 1f;
        var nh = Hue + Math.Clamp(d, -0.15f, 0.15f) * 0.25f;
        // low saturation and darker: brown, not dark orange (Stefan, 0.3.2)
        var ns = Math.Clamp(s * 0.6f, 0.25f, 0.5f);
        var nv = v * 0.72f;
        var (nr, ng, nb) = HsvToRgb(nh, ns, nv);
        return (To(nr), To(ng), To(nb));
    }

    private static float HueOf(float r, float g, float b, float max, float min)
    {
        var c = max - min;
        if (c <= 0f) return 0f;
        float h;
        if (max == r) h = (g - b) / c % 6f;
        else if (max == g) h = (b - r) / c + 2f;
        else h = (r - g) / c + 4f;
        h /= 6f;
        if (h < 0f) h += 1f;
        return h;
    }

    private static (float, float, float) HsvToRgb(float h, float s, float v)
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

    private static byte To(float x) => (byte)Math.Clamp((int)MathF.Round(x * 255f), 0, 255);
}
