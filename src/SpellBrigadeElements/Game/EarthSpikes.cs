namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Rocks that punch up out of the ground at the ends of a forming crack, each one the moment the crack front
/// reaches it, lean outward, hold through the burst, then sink back. They use the game's own rock meshes and rock
/// material (found at runtime by <see cref="GameArt"/>), warmed to Earth brown.
/// </summary>
internal static class EarthSpikes
{
    private sealed class Spike
    {
        public GameObject Go = null!;
        public Vector3 Base;
        public float Height, Scale, Rise, Sink, Gone;
        public bool Dusted;
    }

    private static readonly List<Spike> Live = new();
    public static int LiveCount => Live.Count;
    private static readonly System.Random Rnd = new();
    private const int MaxSpikesPerCrack = 6;
    private const int MaxLive = 60;

    /// <param name="center">crack centre</param>
    /// <param name="half">crack half-size in world units (the crack texture's edge)</param>
    /// <param name="formSeconds">how long the crack takes to spread fully</param>
    /// <param name="burstAt">seconds until the burst</param>
    public static void Spawn(Transform parent, Vector3 center, float half, CrackReveal.Variant v, float formSeconds, float burstAt,
        Mesh[] meshes, Material? mat)
    {
        if (meshes.Length == 0 || v.Tips.Length == 0) return;
        var tips = (CrackReveal.Tip[])v.Tips.Clone();
        for (var i = tips.Length - 1; i > 0; i--)
        {
            var j = Rnd.Next(i + 1);
            (tips[i], tips[j]) = (tips[j], tips[i]);
        }
        var n = Math.Min(tips.Length, MaxSpikesPerCrack);
        var now = Time.time;
        for (var i = 0; i < n && Live.Count < MaxLive; i++)
        {
            var t = tips[i];
            // texture u -> world x, v -> world z (a horizontal billboard with no rotation)
            var dir = new Vector3(Mathf.Cos(t.Angle), 0f, Mathf.Sin(t.Angle));
            var at = center + dir * (t.Radius * half * 0.88f);
            var go = new GameObject("EarthSpike");
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = meshes[Rnd.Next(meshes.Length)];
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            var scale = half * UnityEngine.Random.Range(0.16f, 0.24f);
            var yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            // lean outward, away from the centre, plus a random spin about its own axis
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(UnityEngine.Random.Range(12f, 26f), 0f, 0f)
                                    * Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f);
            var rise = now + t.Arrive * formSeconds;
            var sink = now + burstAt + 0.45f + (float)Rnd.NextDouble() * 0.15f;
            var s = new Spike
            {
                Go = go, Base = at, Height = scale * 2.2f, Scale = scale, Rise = rise, Sink = sink, Gone = sink + 0.35f,
            };
            Place(s, now);
            Live.Add(s);
        }
    }

    public static void Tick(Transform? dustRoot)
    {
        if (Live.Count == 0) return;
        var now = Time.time;
        for (var i = Live.Count - 1; i >= 0; i--)
        {
            var s = Live[i];
            if (s.Go == null || now > s.Gone)
            {
                if (s.Go != null) Object.Destroy(s.Go);
                Live.RemoveAt(i);
                continue;
            }
            if (!s.Dusted && now >= s.Rise)
            {
                s.Dusted = true;
                if (dustRoot != null && ModConfig.LiveDust.Value) Dust.Burst(dustRoot, s.Base, s.Height * 0.6f);
            }
            Place(s, now);
        }
    }

    // below ground until the front arrives; shoots up with a small overshoot in 0.12 s; holds; sinks back
    private static void Place(Spike s, float now)
    {
        float up, size;
        if (now < s.Rise) { up = -1.1f; size = 0.6f; }
        else if (now < s.Rise + 0.08f) { var k = (now - s.Rise) / 0.08f; up = Mathf.Lerp(-1.1f, 0.08f, k); size = Mathf.Lerp(0.6f, 1.12f, k); }
        else if (now < s.Rise + 0.16f) { var k = (now - s.Rise - 0.08f) / 0.08f; up = Mathf.Lerp(0.08f, 0f, k); size = Mathf.Lerp(1.12f, 1f, k); }
        else if (now < s.Sink) { up = 0f; size = 1f; }
        else { var k = Mathf.Clamp01((now - s.Sink) / (s.Gone - s.Sink)); up = -1.2f * k * k; size = 1f - 0.2f * k; }
        s.Go.transform.position = s.Base + new Vector3(0f, up * s.Height, 0f);
        var sc = s.Scale * size;
        s.Go.transform.localScale = new Vector3(sc, sc, sc);
    }

    public static void Clear()
    {
        foreach (var s in Live)
            if (s.Go != null) Object.Destroy(s.Go);
        Live.Clear();
    }
}
