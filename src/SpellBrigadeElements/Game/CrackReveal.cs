namespace SpellBrigadeElements.Game;

using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Turns the game's own crack decal (Tx_crack_03) into "forming" flipbooks: 16 frames in a 4x4 sheet where the
/// crack is drawn outward from the centre with an uneven front and a hot ochre leading edge.
/// Built once at runtime from the game's texture (Blit + ReadPixels, so nothing from the game is shipped).
/// Six variants are made, each with its own uneven front and a baked-in random turn and mirror, and each one
/// knows where its crack arms end so rocks can punch up there as the front arrives.
/// </summary>
internal static class CrackReveal
{
    public const int Tiles = 4;
    private const int Frames = Tiles * Tiles;
    private const int RevealFrames = 12;   // frames 0..11 spread, 12..15 fully formed (front cooling down)
    private const int Cell = 256;
    private const int Variants = 6;
    private const int Src = 512;

    /// <summary>One crack arm end in the sheet: direction (radians, texture space), distance (0..1 of the half-size),
    /// and when the spreading front reaches it (0..1 of the spread).</summary>
    public readonly record struct Tip(float Angle, float Radius, float Arrive);

    public sealed class Variant
    {
        public Texture2D Sheet = null!;
        public Tip[] Tips = Array.Empty<Tip>();
    }

    private static Variant[]? _sheets;
    private static bool _failed;
    private static readonly System.Random Rnd = new();

    private static readonly Color32 Dark = new(46, 27, 14, 255);
    private static readonly Color32 Ochre = new(255, 178, 74, 255);
    private static readonly Color32 Rim = new(226, 196, 140, 255);

    public static Variant? Random(Texture src)
    {
        if (_failed) return null;
        if (_sheets == null)
        {
            try { Build(src); }
            catch (Exception ex)
            {
                _failed = true;
                ModLog.Warn($"Crack reveal: couldn't build the forming crack ({ex.GetType().Name}: {ex.Message}); using the plain game crack.");
                return null;
            }
        }
        return _sheets![Rnd.Next(_sheets.Length)];
    }

    private static void Build(Texture src)
    {
        var big = ReadAlpha(src, Src);
        var sheets = new Variant[Variants];
        var tipCount = 0;
        for (var v = 0; v < Variants; v++)
        {
            var grit = (float)(v * 2.1 + 0.7);
            var turn = (float)(Rnd.NextDouble() * Math.PI * 2);
            var mirror = v % 2 == 1;
            var alpha = Transform(big, turn, mirror);
            var px = new Color32[Cell * Tiles * Cell * Tiles];
            for (var f = 0; f < Frames; f++)
                DrawFrame(alpha, px, f, grit);
            var tex = new Texture2D(Cell * Tiles, Cell * Tiles, TextureFormat.RGBA32, true);
            tex.SetPixels32(px);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(true, true);
            tex.name = "EarthCrackReveal_" + v;
            tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
            var tips = FindTips(alpha, grit);
            tipCount += tips.Length;
            sheets[v] = new Variant { Sheet = tex, Tips = tips };
        }
        _sheets = sheets;
        ModLog.Info($"Crack reveal: built {Variants} forming-crack sheets from '{src.name}' ({tipCount} crack tips in all).");
    }

    // The source crack turned and (optionally) mirrored, bilinear-sampled down to one cell.
    private static byte[] Transform(byte[] src, float turn, bool mirror)
    {
        var o = new byte[Cell * Cell];
        var cs = Mathf.Cos(turn);
        var sn = Mathf.Sin(turn);
        var k = Src / (float)Cell;
        const float c = Cell / 2f;
        for (var y = 0; y < Cell; y++)
        for (var x = 0; x < Cell; x++)
        {
            var dx = (x + 0.5f - c) * (mirror ? -1 : 1);
            var dy = y + 0.5f - c;
            var sx = (dx * cs - dy * sn + c) * k - 0.5f;
            var sy = (dx * sn + dy * cs + c) * k - 0.5f;
            o[y * Cell + x] = Sample(src, Src, sx, sy);
        }
        return o;
    }

    private static byte Sample(byte[] a, int n, float x, float y)
    {
        if (x < 0 || y < 0 || x > n - 1 || y > n - 1) return 0;
        var x0 = (int)x; var y0 = (int)y;
        var x1 = Math.Min(n - 1, x0 + 1); var y1 = Math.Min(n - 1, y0 + 1);
        var fx = x - x0; var fy = y - y0;
        var v = a[y0 * n + x0] * (1 - fx) * (1 - fy) + a[y0 * n + x1] * fx * (1 - fy)
              + a[y1 * n + x0] * (1 - fx) * fy + a[y1 * n + x1] * fx * fy;
        return (byte)Mathf.Clamp(v, 0, 255);
    }

    private static float Wobble(float th, float grit) =>
        1f + 0.18f * Mathf.Sin(th * 3f + grit) + 0.10f * Mathf.Sin(th * 7f + grit * 2f);

    // Arm ends: walk out along 72 directions; a direction whose crack reaches far counts as an arm,
    // and neighbouring hits are merged so each arm gives one tip.
    private static Tip[] FindTips(byte[] alpha, float grit)
    {
        const int dirs = 72;
        const float c = Cell / 2f;
        var reach = new float[dirs];
        for (var i = 0; i < dirs; i++)
        {
            var th = i * Mathf.PI * 2f / dirs;
            for (var r = 0.35f; r < 0.97f; r += 0.01f)
            {
                var x = (int)(c + Mathf.Cos(th) * r * c);
                var y = (int)(c + Mathf.Sin(th) * r * c);
                if (alpha[y * Cell + x] > 90) reach[i] = r;
            }
        }
        var tips = new System.Collections.Generic.List<Tip>();
        for (var i = 0; i < dirs; i++)
        {
            var r = reach[i];
            if (r < 0.6f) continue;
            var best = true;
            for (var d = -3; d <= 3 && best; d++)
                if (d != 0 && reach[(i + d + dirs) % dirs] > r) best = false;
            if (!best) continue;
            if (tips.Count > 0 && Mathf.Abs(Mathf.DeltaAngle(tips[^1].Angle * Mathf.Rad2Deg, i * 5f)) < 20f) continue;
            var th = i * Mathf.PI * 2f / dirs;
            // reveal front = Ease(p) * 1.15 * wobble; solve for the spread fraction p when it reaches r
            var e = Mathf.Clamp01(r / (1.15f * Wobble(th, grit)));
            var p = 1f - Mathf.Pow(1f - e, 1f / 2.2f);
            tips.Add(new Tip(th, r, Mathf.Clamp01(p)));
        }
        return tips.ToArray();
    }

    private static byte[] ReadAlpha(Texture src, int size)
    {
        var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prev = RenderTexture.active;
        var copy = new Texture2D(size, size, TextureFormat.RGBA32, false);
        try
        {
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            copy.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }
        var px = copy.GetPixels32();
        Object.Destroy(copy);
        var a = new byte[size * size];
        for (var i = 0; i < a.Length; i++) a[i] = px[i].a;
        return a;
    }

    private static float Ease(float x)
    {
        x = Mathf.Clamp01(x);
        return 1f - Mathf.Pow(1f - x, 2.2f);
    }

    private static void DrawFrame(byte[] alpha, Color32[] sheet, int f, float grit)
    {
        // Unity's sheet animation plays tiles left to right, top to bottom; texture rows go bottom-up.
        var tx = f % Tiles;
        var ty = Tiles - 1 - f / Tiles;
        var w = Cell * Tiles;
        var reveal = Ease((f + 1) / (float)RevealFrames) * 1.15f;  // frame f shows spread fraction (f+1)/RevealFrames
        var cooling = Mathf.Clamp01((f - RevealFrames + 1) / 3f); // the hot edge dies off after it's formed
        const float c = Cell / 2f;
        for (var y = 0; y < Cell; y++)
        {
            for (var x = 0; x < Cell; x++)
            {
                var dx = x - c;
                var dy = y - c;
                var r = Mathf.Sqrt(dx * dx + dy * dy) / c;
                var th = Mathf.Atan2(dy, dx);
                var front = reveal * Wobble(th, grit);
                var m = Mathf.Clamp01((front - r) / 0.06f);
                var band = Mathf.Clamp01(1f - Mathf.Abs(front - r) / 0.08f) * (1f - cooling);

                var a = alpha[y * Cell + x] / 255f * m;
                // painted light rim: the crack shifted one pixel, drawn under the dark line
                var rx = Math.Min(Cell - 1, x + 1);
                var ry = Math.Max(0, y - 1);
                var ra = alpha[ry * Cell + rx] / 255f * m * 0.75f;

                float cr = Rim.r, cg = Rim.g, cb = Rim.b, ca = ra;
                var lr = Mathf.Lerp(Dark.r, Ochre.r, band);
                var lg = Mathf.Lerp(Dark.g, Ochre.g, band);
                var lb = Mathf.Lerp(Dark.b, Ochre.b, band);
                cr = cr * (1 - a) + lr * a;
                cg = cg * (1 - a) + lg * a;
                cb = cb * (1 - a) + lb * a;
                ca = Mathf.Max(ca, a);

                sheet[(ty * Cell + y) * w + tx * Cell + x] = new Color32((byte)cr, (byte)cg, (byte)cb, (byte)(ca * 255f));
            }
        }
    }

    /// <summary>Fraction of the Split particle's life at which the crack is fully formed (the burst comes at 1/1.6).</summary>
    public const float FormedAt = 0.58f;

    public static AnimationCurve FrameCurve()
    {
        const float formedAt = FormedAt;
        var curve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(formedAt, (RevealFrames - 0.5f) / Frames),
            new Keyframe(formedAt + 0.15f, 15.5f / Frames), new Keyframe(1f, 15.9f / Frames));
        for (var i = 0; i < curve.length; i++)
        {
            var k = curve[i];
            var prev = i > 0 ? curve[i - 1] : k;
            var next = i < curve.length - 1 ? curve[i + 1] : k;
            k.inTangent = i > 0 ? (k.value - prev.value) / (k.time - prev.time) : 0f;
            k.outTangent = i < curve.length - 1 ? (next.value - k.value) / (next.time - k.time) : 0f;
            curve.MoveKey(i, k);
        }
        return curve;
    }
}
