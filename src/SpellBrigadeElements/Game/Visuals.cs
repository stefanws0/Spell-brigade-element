namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using SpellBrigadeElements.Core;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Phase 1 placeholder art: a cracked-ground decal that grows until it bursts, then a sandy ring that expands and fades.
/// Flat SpriteRenderers on the ground with textures drawn in code (<see cref="DecalTextures"/>). Phase 5 replaces this.
/// </summary>
internal static class Visuals
{
    private const int TexSize = 128;
    private const float RingSeconds = 0.35f;
    private const float CrackFadeSeconds = 0.3f;
    private static readonly Color CrackColor = new(0.42f, 0.27f, 0.12f, 0.9f);
    private static readonly Color RingColor = new(0.85f, 0.66f, 0.36f, 0.85f);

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
    }

    private static readonly List<Decal> Pool = new();
    private static GameObject? _root;
    private static Sprite? _crack;
    private static Sprite? _ring;
    private static bool _broken;

    public static Decal? StartCrack(Vector3 at, float radius, float delay)
    {
        var d = Take(false);
        if (d == null) return null;
        d.Position = at;
        d.Size = radius * 1.4f;
        d.Start = Time.time;
        d.End = Time.time + delay;
        d.Fading = false;
        Place(d, 0.35f, CrackColor);
        return d;
    }

    public static void Burst(Vector3 at, float radius, Decal? crack, bool lastBurst)
    {
        var ring = Take(true);
        if (ring != null)
        {
            ring.Position = at;
            ring.Size = radius * 2f;
            ring.Start = Time.time;
            ring.End = Time.time + RingSeconds;
            Place(ring, 0.3f, RingColor);
        }

        if (crack != null && crack.Active && lastBurst)
        {
            crack.Fading = true;
            crack.Start = Time.time;
            crack.End = Time.time + CrackFadeSeconds;
        }
    }

    public static void Update(float now)
    {
        foreach (var d in Pool)
        {
            if (!d.Active) continue;
            if (d.Root == null)
            {
                d.Active = false;
                continue;
            }

            var span = Math.Max(0.01f, d.End - d.Start);
            var k = Math.Clamp((now - d.Start) / span, 0f, 1f);
            if (d.Ring)
            {
                var c = RingColor;
                c.a *= 1f - k;
                Place(d, 0.3f + 0.7f * k, c);
                if (k >= 1f) Release(d);
            }
            else if (d.Fading)
            {
                var c = CrackColor;
                c.a *= 1f - k;
                Place(d, 1f, c);
                if (k >= 1f) Release(d);
            }
            else
            {
                // Grows while it charges, with a small shake in the last quarter.
                var shake = k > 0.75f ? 0.04f * Mathf.Sin(now * 60f) : 0f;
                Place(d, 0.35f + 0.65f * k + shake, CrackColor);
            }
        }
    }

    public static void Clear()
    {
        foreach (var d in Pool) Release(d);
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

    private static Decal? Take(bool ring)
    {
        if (_broken) return null;
        try
        {
            if (_root == null)
            {
                ModLog.Step("Visuals: building placeholder textures");
                _root = new GameObject("SpellBrigadeElements.Visuals");
                Object.DontDestroyOnLoad(_root);
                _crack = BuildSprite("Crack", DecalTextures.CrackAlpha);
                _ring = BuildSprite("Ring", DecalTextures.RingAlpha);
                Pool.Clear();
            }

            foreach (var d in Pool)
            {
                if (d.Active || d.Ring != ring || d.Root == null) continue;
                d.Active = true;
                d.Root.SetActive(true);
                return d;
            }

            if (Pool.Count >= 150) return null;
            var go = new GameObject(ring ? "EarthRing" : "EarthCrack");
            go.transform.SetParent(_root.transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // lie flat on the ground
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ring ? _ring : _crack;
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
            ModLog.Warn($"Visuals: placeholder art failed ({ex.GetType().Name}: {ex.Message}); Earth works on without it.");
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
        // 1 world unit = the texture's width, pivot in the middle.
        var sprite = Sprite.Create(tex, new Rect(0f, 0f, TexSize, TexSize), new Vector2(0.5f, 0.5f), TexSize);
        sprite.name = tex.name;
        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return sprite;
    }
}
