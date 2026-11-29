namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The little whirlwind under a lifted enemy: a funnel of flat, spinning wind streaks (sage at the bottom, cream at the
/// top) from the ground up to the enemy, narrow at the ground and wide under the enemy. It fades in on the lift and out
/// after the landing. Uses a small copy of the game's own map tornado (<see cref="TornadoArt"/>) when it's loaded;
/// otherwise plain SpriteRenderers lying flat (the game's tilted camera makes them read as ellipses), pooled, texture
/// drawn in code.
/// </summary>
internal static class AirSwirl
{
    private const int Rings = 8;
    private const int Cap = 40;
    private const float FadeIn = 0.12f;
    private const float FadeOut = 0.3f;
    private static readonly Color Sage = new(0.62f, 0.75f, 0.54f, 1f);
    private static readonly Color Cream = new(0.95f, 0.92f, 0.82f, 1f);

    private sealed class Funnel
    {
        public GameObject Go = null!;
        public readonly SpriteRenderer[] R = new SpriteRenderer[Rings];
        public GameObject? Tornado;
        public long Key;
        public bool Active;
        public float Born;
        public float LastSeen;
        public float Height;
        public float Spin;
        public Vector3 Ground;
        public bool Big;
    }

    private static readonly List<Funnel> Pool = new();
    private static readonly System.Random Rnd = new();
    private static GameObject? _root;
    private static Sprite? _streak;
    private static bool _broken;

    /// <summary>Keeps the whirlwind of <paramref name="key"/> under the enemy this frame (starts one if needed).</summary>
    public static void Track(long key, Vector3 ground, float height, bool big, float now)
    {
        if (_broken || !ModConfig.AirSwirl.Value) return;
        try
        {
            var f = Find(key) ?? Take(key, now);
            if (f == null) return;
            f.Ground = ground;
            f.Height = height;
            f.LastSeen = now;
            f.Big = big;
        }
        catch (Exception ex)
        {
            Broke(ex);
        }
    }

    /// <summary>Spins every whirlwind, and fades out the ones whose enemy landed.</summary>
    public static void Tick(float now, float dt)
    {
        if (_broken || Pool.Count == 0) return;
        try
        {
            foreach (var f in Pool)
            {
                if (!f.Active) continue;
                if (f.Go == null)
                {
                    f.Active = false;
                    continue;
                }

                var gone = now - f.LastSeen;
                if (gone > FadeOut)
                {
                    Release(f);
                    continue;
                }

                var alpha = Mathf.Clamp01((now - f.Born) / FadeIn) * (gone > 0.05f ? 1f - gone / FadeOut : 1f);
                if (f.Tornado != null)
                {
                    // the game's tornado: tall enough to reach the enemy at the top of the lift, grows in and shrinks out
                    var want = (ModConfig.AirLiftHeight.Value + 0.6f) * (f.Big ? 1.25f : 1f) * ModConfig.AirTornadoScale.Value;
                    var scale = want / Mathf.Max(0.1f, TornadoArt.NaturalHeight) * (0.3f + 0.7f * alpha);
                    var tt = f.Tornado.transform;
                    tt.position = f.Ground;
                    tt.localScale = new Vector3(scale, scale, scale);
                    continue;
                }

                f.Spin += dt * 720f;
                var top = Mathf.Max(0.35f, f.Height + 0.25f);
                var width = f.Big ? 1.35f : 1f;
                for (var i = 0; i < Rings; i++)
                {
                    var k = i / (float)(Rings - 1);
                    var r = f.R[i];
                    var t = r.transform;
                    // a slight sway so the funnel doesn't look like a rigid stack
                    var sway = new Vector3(Mathf.Sin(now * 7f + i * 0.9f), 0f, Mathf.Cos(now * 6f + i * 1.3f)) * (0.06f * k);
                    t.position = f.Ground + sway + Vector3.up * (0.05f + k * top);
                    t.rotation = Quaternion.Euler(90f, f.Spin * (1f + 0.15f * i) + i * 47f, 0f);
                    var size = (0.5f + 1.1f * k * k) * width;
                    t.localScale = new Vector3(size, size, size);
                    var c = Color.Lerp(Sage, Cream, k);
                    c.a = alpha * (0.7f + 0.25f * k);
                    r.color = c;
                }
            }
        }
        catch (Exception ex)
        {
            Broke(ex);
        }
    }

    public static void Clear()
    {
        foreach (var f in Pool) Release(f);
    }

    private static Funnel? Find(long key)
    {
        foreach (var f in Pool)
            if (f.Active && f.Key == key && f.Go != null) return f;
        return null;
    }

    private static Funnel? Take(long key, float now)
    {
        _streak ??= BuildStreak(128);
        Funnel? f = null;
        if (_root == null)
        {
            _root = new GameObject("SpellBrigadeElements.Air");
            UnityEngine.Object.DontDestroyOnLoad(_root);
        }

        var template = ModConfig.AirGameTornado.Value ? TornadoArt.Template(_root.transform, now) : null;
        foreach (var p in Pool)
            if (!p.Active && p.Go != null && (p.Tornado != null) == (template != null)) { f = p; break; }

        if (f == null)
        {
            if (Pool.Count >= Cap) return null;
            f = new Funnel { Go = new GameObject("AirSwirl") };
            f.Go.transform.SetParent(_root.transform, false);
            if (template != null)
            {
                f.Tornado = UnityEngine.Object.Instantiate(template, f.Go.transform, false);
                f.Tornado.SetActive(true);
            }
            else
            for (var i = 0; i < Rings; i++)
            {
                var ring = new GameObject("AirSwirlRing");
                ring.transform.SetParent(f.Go.transform, false);
                var sr = ring.AddComponent<SpriteRenderer>();
                sr.sprite = _streak;
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sr.receiveShadows = false;
                sr.sortingOrder = 6;
                f.R[i] = sr;
            }

            Pool.Add(f);
        }

        f.Key = key;
        f.Active = true;
        f.Born = now;
        f.LastSeen = now;
        f.Spin = (float)(Rnd.NextDouble() * 360.0);
        f.Go.SetActive(true);
        if (f.Tornado != null)
        {
            f.Tornado.transform.localScale = Vector3.zero;
            TornadoArt.Play(f.Tornado);
        }

        return f;
    }

    private static void Release(Funnel f)
    {
        f.Active = false;
        if (f.Go != null) f.Go.SetActive(false);
    }

    private static void Broke(Exception ex)
    {
        _broken = true;
        ModLog.Warn($"Air: whirlwind effect failed ({ex.GetType().Name}: {ex.Message}); lifts show without it.");
    }

    /// <summary>
    /// Two wind streaks curling around the centre: thick arcs of about 250° that taper from a bright head to a thin,
    /// faint tail, like a gust seen from above.
    /// </summary>
    private static Sprite BuildStreak(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var u = (x + 0.5f) / size * 2f - 1f;
            var v = (y + 0.5f) / size * 2f - 1f;
            var r = Mathf.Sqrt(u * u + v * v);
            var ang = Mathf.Atan2(v, u); // -pi..pi
            var a = Streak(r, ang, 0.76f, 0.15f) + 0.75f * Streak(r, ang + Mathf.PI, 0.58f, 0.11f);
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
        }

        tex.Apply(false, true);
        tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
        var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        s.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return s;
    }

    // One arc: along the angle it runs from head (t=0) to tail (t=1) over ~250°; across, a soft band that thins
    // toward the tail and spirals slightly inward.
    private static float Streak(float r, float ang, float radius, float thickness)
    {
        var t = Mathf.Repeat(ang, Mathf.PI * 2f) / (Mathf.PI * 1.4f);
        if (t > 1f) return 0f;
        var centre = radius - 0.08f * t;
        var half = thickness * (1f - 0.75f * t);
        var d = Mathf.Abs(r - centre) / Mathf.Max(0.001f, half);
        if (d >= 1f) return 0f;
        var band = 1f - d * d;
        var head = Mathf.Clamp01(t / 0.08f); // soft start
        return band * head * (1f - t) * 1.3f;
    }
}
