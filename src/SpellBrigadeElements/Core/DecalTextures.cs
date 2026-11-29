namespace SpellBrigadeElements.Core;

using System;

/// <summary>
/// Placeholder art for phase 1, drawn in code: a cracked-ground decal and a burst ring, as alpha masks (0..1) on a
/// square texture. Phase 5 replaces both with custom Unity effects.
/// </summary>
public static class DecalTextures
{
    /// <summary>Crack: a small dark hole with six jagged cracks running out of it, fading towards the edge.</summary>
    public static float CrackAlpha(int x, int y, int size)
    {
        var c = (size - 1) / 2f;
        var dx = (x - c) / c;
        var dy = (y - c) / c;
        var r = MathF.Sqrt(dx * dx + dy * dy);
        if (r > 1f) return 0f;
        var a = MathF.Atan2(dy, dx);
        var hole = r < 0.14f ? 1f : r < 0.2f ? (0.2f - r) / 0.06f : 0f;
        var best = 0f;
        const int arms = 6;
        for (var i = 0; i < arms; i++)
        {
            // Each arm has its own direction and a wobble that grows with distance, so the cracks look jagged.
            var dir = i * (2f * MathF.PI / arms) + 0.35f * MathF.Sin(i * 2.1f);
            var wobble = 0.22f * MathF.Sin(r * 17f + i * 1.7f) * r;
            var d = MathF.Abs(Wrap(a - dir - wobble)) * r; // distance from the arm's line, roughly
            var width = 0.05f * (1f - r) + 0.008f;
            var reach = 0.75f + 0.25f * MathF.Sin(i * 3.3f);
            if (r > reach) continue;
            var line = d < width ? 1f - d / width : 0f;
            best = MathF.Max(best, line * (1f - r / reach * 0.5f));
        }

        return Math.Clamp(MathF.Max(hole, best), 0f, 1f);
    }

    /// <summary>Burst ring: a soft band near the edge with a faint fill inside.</summary>
    public static float RingAlpha(int x, int y, int size)
    {
        var c = (size - 1) / 2f;
        var dx = (x - c) / c;
        var dy = (y - c) / c;
        var r = MathF.Sqrt(dx * dx + dy * dy);
        if (r > 1f) return 0f;
        var band = MathF.Exp(-MathF.Pow((r - 0.85f) / 0.08f, 2f));
        var fill = 0.25f * r * r;
        return Math.Clamp(band + fill, 0f, 1f);
    }

    private static float Wrap(float angle)
    {
        while (angle > MathF.PI) angle -= 2f * MathF.PI;
        while (angle < -MathF.PI) angle += 2f * MathF.PI;
        return angle;
    }
}
