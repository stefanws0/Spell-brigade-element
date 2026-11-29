namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using SpellBrigadeElements.Core;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Earth's look. The crack and the burst are Blender-rendered flipbooks (tools/vfx, embedded as sheets) played on
/// flat SpriteRenderers on the ground; <see cref="Dust"/> adds live sand puffs and pebbles on each burst.
/// If the flipbooks can't load, the phase 1 code-drawn decals (<see cref="DecalTextures"/>) are used instead.
/// </summary>
internal static class Visuals
{
    private const int TexSize = 128;
    private const float BurstSeconds = 0.55f;
    private const float CrackFadeSeconds = 0.3f;
    private const float GrowShare = 0.3f;   // part of the delay spent splitting open (frames 0-5), the rest glows
    private const int GrowFrames = 6;
    private const int LoopFrom = 12;        // while waiting for a second burst, loop the hottest frames

    // crack art reaches ~0.9 of the half-frame; burst art spans ~1.05 of 1.15 half-frame
    private const float CrackFrameScale = 2.1f;
    private const float BurstFrameScale = 2.25f;

    private static readonly Color PlaceholderCrack = new(0.42f, 0.27f, 0.12f, 0.9f);
    private static readonly Color PlaceholderRing = new(0.85f, 0.66f, 0.36f, 0.85f);

    internal sealed class Decal
    {
        public GameObject Root = null!;
        public SpriteRenderer Renderer = null!;
        public Vector3 Position;
        public float Size;
        public float Start;
        public float End;
        public bool Ring;
        public bool Fading;
        public bool Active;
        public GameObject? Effect;
    }

    private static readonly List<Decal> Pool = new();
    private static readonly System.Random Rnd = new();
    private static GameObject? _root;

    public static Transform? Root => _root == null ? null : _root.transform;
    private static Flipbook? _crackAnim, _burstAnim;
    private static Sprite? _crack, _ring;
    private static bool _broken, _animsTried;
    private static float _lastUpdate;

    private static bool Animated => _crackAnim != null && _burstAnim != null;

    public static Decal? StartCrack(Vector3 at, float radius, float delay)
    {
        if (EnsureRoot() && EarthBundle.Ready)
        {
            var fx = EarthBundle.Crack(at, radius, delay);
            if (fx != null) return new Decal { Effect = fx, Position = at, Active = true };
        }
        var d = Take(false);
        if (d == null) return null;
        d.Position = at;
        d.Size = Animated ? radius * CrackFrameScale : radius * 1.4f;
        d.Start = Time.time;
        d.End = Time.time + delay;
        d.Fading = false;
        Spin(d);
        Draw(d, Time.time);
        return d;
    }

    public static void Burst(Vector3 at, float radius, Decal? crack, bool lastBurst)
    {
        if (EnsureRoot() && EarthBundle.Ready && EarthBundle.Burst(at, radius) != null)
        {
            // the crack stays and fades out on its own (its lifetime runs past the burst) instead of vanishing
            return;
        }
        var ring = Take(true);
        if (ring != null)
        {
            ring.Position = at;
            ring.Size = Animated ? radius * BurstFrameScale : radius * 2f;
            ring.Start = Time.time;
            ring.End = Time.time + (Animated ? BurstSeconds : 0.35f);
            Spin(ring);
            Draw(ring, Time.time);
        }

        if (_root != null && ModConfig.LiveDust.Value) Dust.Burst(_root.transform, at, radius);

        if (crack != null && crack.Active && lastBurst)
        {
            crack.Fading = true;
            crack.Start = Time.time;
            crack.End = Time.time + CrackFadeSeconds;
        }
    }

    public static void Update(float now)
    {
        var dt = Mathf.Clamp(now - _lastUpdate, 0f, 0.1f);
        _lastUpdate = now;
        foreach (var d in Pool)
        {
            if (!d.Active) continue;
            if (d.Root == null)
            {
                d.Active = false;
                continue;
            }
            Draw(d, now);
        }
        Dust.Update(now, dt);
    }

    private static void Draw(Decal d, float now)
    {
        var span = Math.Max(0.01f, d.End - d.Start);
        var k = Math.Clamp((now - d.Start) / span, 0f, 1f);
        if (Animated)
        {
            if (d.Ring)
            {
                d.Renderer.sprite = _burstAnim!.At(k);
                Place(d, 1f, Color.white);
                if (k >= 1f) Release(d);
            }
            else if (d.Fading)
            {
                d.Renderer.sprite = _crackAnim!.Frames[_crackAnim.Count - 1];
                Place(d, 1f, new Color(1f, 1f, 1f, 1f - k));
                if (k >= 1f) Release(d);
            }
            else
            {
                var a = _crackAnim!;
                int frame;
                if (now > d.End) frame = LoopFrom + (int)((now - d.End) * 16f) % (a.Count - LoopFrom);
                else if (k < GrowShare) frame = (int)(k / GrowShare * GrowFrames);
                else frame = GrowFrames + (int)((k - GrowShare) / (1f - GrowShare) * (a.Count - GrowFrames));
                d.Renderer.sprite = a.Frames[Math.Clamp(frame, 0, a.Count - 1)];
                var shake = k > 0.8f ? 0.02f * Mathf.Sin(now * 70f) : 0f;
                Place(d, 1f + shake, Color.white);
            }
            return;
        }

        // placeholder decals
        if (d.Ring)
        {
            var c = PlaceholderRing;
            c.a *= 1f - k;
            Place(d, 0.3f + 0.7f * k, c);
            if (k >= 1f) Release(d);
        }
        else if (d.Fading)
        {
            var c = PlaceholderCrack;
            c.a *= 1f - k;
            Place(d, 1f, c);
            if (k >= 1f) Release(d);
        }
        else
        {
            var shake = k > 0.75f ? 0.04f * Mathf.Sin(now * 60f) : 0f;
            Place(d, 0.35f + 0.65f * k + shake, PlaceholderCrack);
        }
    }

    public static void Clear()
    {
        foreach (var d in Pool) Release(d);
        Dust.Clear();
    }

    private static void Spin(Decal d)
    {
        // a random turn on the ground so neighbouring cracks don't look stamped
        d.Root.transform.rotation = Quaternion.Euler(90f, (float)(Rnd.NextDouble() * 360.0), 0f);
    }

    private static void Place(Decal d, float scale, Color color)
    {
        d.Root.transform.position = d.Position + new Vector3(0f, d.Ring ? 0.06f : 0.04f, 0f);
        var s = d.Size * scale;
        d.Root.transform.localScale = new Vector3(s, s, s);
        d.Renderer.color = color;
    }

    private static void Release(Decal d)
    {
        d.Active = false;
        if (d.Root != null) d.Root.SetActive(false);
    }

    private static void LoadArt()
    {
        if (_animsTried) return;
        _animsTried = true;
        if (!ModConfig.AnimatedArt.Value)
        {
            ModLog.Info("Visuals: animated art is off in the config; using the simple decals.");
        }
        else
        {
            try
            {
                _crackAnim = Flipbook.Load("crack");
                _burstAnim = Flipbook.Load("burst");
            }
            catch (Exception ex)
            {
                _crackAnim = _burstAnim = null;
                ModLog.Warn($"Visuals: couldn't load the animated art ({ex.GetType().Name}: {ex.Message}); using the simple decals.");
            }
        }
        if (!Animated)
        {
            _crack = BuildSprite("Crack", DecalTextures.CrackAlpha);
            _ring = BuildSprite("Ring", DecalTextures.RingAlpha);
        }
    }

    public static bool SelfTestLoad() => EnsureRoot() && EarthBundle.Ready;

    private static bool EnsureRoot()
    {
        if (_broken) return false;
        if (_root != null) return true;
        try
        {
            ModLog.Step("Visuals: loading Earth art");
            _root = new GameObject("SpellBrigadeElements.Visuals");
            Object.DontDestroyOnLoad(_root);
            Pool.Clear();
            EarthBundle.TryLoad(_root.transform);
            if (!EarthBundle.Ready) LoadArt();
            return true;
        }
        catch (Exception ex)
        {
            _broken = true;
            ModLog.Warn($"Visuals: Earth art failed ({ex.GetType().Name}: {ex.Message}); Earth works on without it.");
            return false;
        }
    }

    private static Decal? Take(bool ring)
    {
        if (_broken) return null;
        try
        {
            if (!EnsureRoot()) return null;
            LoadArt();

            foreach (var d in Pool)
            {
                if (d.Active || d.Ring != ring || d.Root == null) continue;
                d.Active = true;
                d.Root.SetActive(true);
                return d;
            }

            if (Pool.Count >= 150) return null;
            var go = new GameObject(ring ? "EarthBurst" : "EarthCrack");
            go.transform.SetParent(_root.transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // lie flat on the ground
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Animated ? (ring ? _burstAnim!.Frames[0] : _crackAnim!.Frames[0]) : (ring ? _ring : _crack);
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
            sr.sortingOrder = ring ? 2 : 1;
            var decal = new Decal { Root = go, Renderer = sr, Ring = ring, Active = true };
            Pool.Add(decal);
            return decal;
        }
        catch (Exception ex)
        {
            _broken = true;
            ModLog.Warn($"Visuals: Earth art failed ({ex.GetType().Name}: {ex.Message}); Earth works on without it.");
            return null;
        }
    }

    private static Sprite BuildSprite(string name, Func<int, int, int, float> alpha)
    {
        var tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
        tex.name = "SpellBrigadeElements." + name;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (var y = 0; y < TexSize; y++)
        for (var x = 0; x < TexSize; x++)
            tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(x, y, TexSize)));
        tex.Apply(false, true);
        tex.hideFlags = HideFlags.DontUnloadUnusedAsset;
        var sprite = Sprite.Create(tex, new Rect(0f, 0f, TexSize, TexSize), new Vector2(0.5f, 0.5f), TexSize);
        sprite.name = tex.name;
        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return sprite;
    }
}
