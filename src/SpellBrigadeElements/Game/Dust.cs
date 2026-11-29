namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Live particles on top of the rendered burst: soft sand puffs that roll outwards and fade, and pebbles that
/// arc out and bounce once. Plain SpriteRenderers facing the camera, pooled; textures drawn in code.
/// </summary>
internal static class Dust
{
    private const int Cap = 220;
    private const float Gravity = 18f;
    private static readonly Color Sand = new(0.80f, 0.68f, 0.48f, 1f);
    private static readonly Color Pebble = new(0.36f, 0.23f, 0.11f, 1f);
    private static readonly Color PebbleLight = new(0.62f, 0.44f, 0.22f, 1f);

    private sealed class P
    {
        public GameObject Go = null!;
        public SpriteRenderer R = null!;
        public bool Puff;
        public bool Active;
        public Vector3 Pos, Vel;
        public float Born, Life, Size0, Size1, Alpha, Spin, Angle;
        public Color Color;
        public bool Bounced;
        public float Ground;
    }

    private static readonly List<P> Pool = new();
    private static readonly System.Random Rnd = new();
    private static Transform? _root;
    private static Sprite? _puff, _pebble;
    private static bool _broken;

    public static void Burst(Transform root, Vector3 at, float radius)
    {
        if (_broken) return;
        try
        {
            _root = root;
            for (var i = 0; i < 9; i++)
            {
                var a = (float)(i / 9.0 * Math.PI * 2 + Rnd.NextDouble() * 0.6);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var p = Take(true);
                if (p == null) break;
                p.Pos = at + dir * radius * R(0.15f, 0.35f) + Vector3.up * 0.15f;
                p.Vel = dir * radius * R(1.6f, 2.4f) + Vector3.up * R(0.6f, 1.3f);
                p.Life = R(0.55f, 0.85f);
                p.Size0 = radius * 0.25f;
                p.Size1 = radius * R(0.55f, 0.8f);
                p.Alpha = R(0.45f, 0.65f);
                p.Color = Sand;
            }

            for (var i = 0; i < 8; i++)
            {
                var a = (float)(Rnd.NextDouble() * Math.PI * 2);
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var p = Take(false);
                if (p == null) break;
                p.Pos = at + dir * radius * 0.15f + Vector3.up * 0.2f;
                p.Vel = dir * radius * R(1.2f, 2.6f) + Vector3.up * R(4f, 7f);
                p.Life = 1.2f;
                p.Size0 = p.Size1 = R(0.1f, 0.2f) * Mathf.Max(1f, radius / 2.5f);
                p.Alpha = 1f;
                p.Color = Rnd.Next(3) == 0 ? PebbleLight : Pebble;
                p.Spin = R(-720f, 720f);
                p.Bounced = false;
                p.Ground = at.y;
            }
        }
        catch (Exception ex)
        {
            _broken = true;
            ModLog.Warn($"Dust: live particles failed ({ex.GetType().Name}: {ex.Message}); bursts show without them.");
        }
    }

    public static void Update(float now, float dt)
    {
        if (_broken || Pool.Count == 0) return;
        var cam = Camera.main;
        var face = cam != null ? cam.transform.rotation : Quaternion.Euler(60f, 0f, 0f);
        foreach (var p in Pool)
        {
            if (!p.Active) continue;
            if (p.Go == null) { p.Active = false; continue; }
            var k = (now - p.Born) / p.Life;
            if (k >= 1f) { Release(p); continue; }

            if (p.Puff)
            {
                p.Vel *= Mathf.Exp(-4.5f * dt); // air drag: fast out, then hangs
                p.Pos += p.Vel * dt;
                var s = Mathf.Lerp(p.Size0, p.Size1, 1f - (1f - k) * (1f - k));
                var c = p.Color;
                c.a = p.Alpha * (k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f);
                Set(p, s, c, face);
            }
            else
            {
                p.Vel += Vector3.down * Gravity * dt;
                p.Pos += p.Vel * dt;
                if (p.Pos.y < p.Ground + 0.05f && p.Vel.y < 0f)
                {
                    p.Pos.y = p.Ground + 0.05f;
                    if (!p.Bounced) { p.Vel = new Vector3(p.Vel.x * 0.4f, -p.Vel.y * 0.3f, p.Vel.z * 0.4f); p.Bounced = true; }
                    else p.Vel = Vector3.zero;
                }
                p.Angle += p.Spin * dt;
                var c = p.Color;
                c.a = k > 0.7f ? (1f - k) / 0.3f : 1f;
                Set(p, p.Size0, c, face * Quaternion.Euler(0f, 0f, p.Angle));
            }
        }
    }

    public static void Clear()
    {
        foreach (var p in Pool) Release(p);
    }

    private static void Set(P p, float size, Color c, Quaternion rot)
    {
        var t = p.Go.transform;
        t.position = p.Pos;
        t.rotation = rot;
        t.localScale = new Vector3(size, size, size);
        p.R.color = c;
    }

    private static void Release(P p)
    {
        p.Active = false;
        if (p.Go != null) p.Go.SetActive(false);
    }

    private static P? Take(bool puff)
    {
        _puff ??= Build("Puff", 64, Soft);
        _pebble ??= Build("Pebble", 16, Chunk);
        foreach (var p in Pool)
        {
            if (p.Active || p.Puff != puff || p.Go == null) continue;
            return Init(p);
        }
        if (Pool.Count >= Cap) return null;
        var go = new GameObject(puff ? "EarthDust" : "EarthPebble");
        if (_root != null) go.transform.SetParent(_root, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = puff ? _puff : _pebble;
        sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        sr.receiveShadows = false;
        sr.sortingOrder = puff ? 4 : 5;
        var np = new P { Go = go, R = sr, Puff = puff };
        Pool.Add(np);
        return Init(np);
    }

    private static P Init(P p)
    {
        p.Active = true;
        p.Born = Time.time;
        p.Angle = R(0f, 360f);
        p.Go.SetActive(true);
        return p;
    }

    private static float R(float a, float b) => a + (float)Rnd.NextDouble() * (b - a);

    // Soft round puff with a lumpy edge.
    private static float Soft(float x, float y)
    {
        var r = Mathf.Sqrt(x * x + y * y);
        var ang = Mathf.Atan2(y, x);
        var edge = 0.85f + 0.12f * Mathf.Sin(ang * 5f) + 0.05f * Mathf.Sin(ang * 11f + 1f);
        var t = Mathf.Clamp01(1f - r / edge);
        return t * t * (3f - 2f * t);
    }

    // Small angular chip.
    private static float Chunk(float x, float y)
    {
        var ang = Mathf.Atan2(y, x);
        var edge = 0.7f + 0.2f * Mathf.Sin(ang * 3f + 0.5f);
        return Mathf.Sqrt(x * x + y * y) < edge ? 1f : 0f;
    }

    private static Sprite Build(string name, int size, Func<float, float, float> alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = "SpellBrigadeElements." + name;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            var u = (x + 0.5f) / size * 2f - 1f;
            var v = (y + 0.5f) / size * 2f - 1f;
            // a little shading so pebbles read as 3D: lighter top-left
            var shade = name == "Pebble" ? Mathf.Lerp(1.15f, 0.7f, (v * -0.5f + u * 0.5f + 1f) / 2f) : 1f;
            tex.SetPixel(x, y, new Color(shade, shade, shade, alpha(u, v)));
        }
        tex.Apply(false, true);
        tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
        var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        s.name = tex.name;
        s.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return s;
    }
}
