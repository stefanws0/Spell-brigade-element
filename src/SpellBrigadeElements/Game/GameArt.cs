namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Dresses the Unity-built Earth effects in the game's own art, found at runtime by name (never copied into the mod):
/// the game's crack and crater decals, its shockwave and smoke flipbooks, and the Hydra boss's rock spikes and
/// rocks with their own materials. Anything not found keeps the bundle's own look, and the log says what was used.
/// </summary>
internal static class GameArt
{
    private static bool _scanned;
    private static Texture? _crack, _crater, _ring, _smoke;
    private static Mesh[] _spikes = Array.Empty<Mesh>();
    private static Mesh[] _rocks = Array.Empty<Mesh>();
    private static Material? _spikeMat, _rockMat;
    private static readonly System.Random Rnd = new();

    private static readonly Color CrackColor = new(0.30f, 0.19f, 0.09f, 1f);
    private static readonly Color DustColor = new(0.78f, 0.66f, 0.48f, 1f);
    private static readonly Color RingColor = new(0.86f, 0.74f, 0.52f, 1f);

    private static void Scan()
    {
        if (_scanned) return;
        _scanned = true;
        try
        {
            var tex = ByName<Texture2D>("Tx_crack_03", "Crater", "smoke_cirkce_b", "Tx_Smoke_radial_01");
            _crack = Get(tex, "Tx_crack_03");
            _crater = Get(tex, "Crater");
            _ring = Get(tex, "smoke_cirkce_b");
            _smoke = Get(tex, "Tx_Smoke_radial_01");

            var meshes = ByName<Mesh>("Hydra_Spike", "Rockslider1_l", "Rockslider2_l", "Rockslider3_l", "Rockslider4_l",
                "Mole_rock2", "Mole_rock3", "Rock2_l", "CritRocks", "ClapStone");
            _spikes = Pick(meshes, "Hydra_Spike", "Rockslider1_l", "Rockslider2_l", "Rockslider3_l", "Rockslider4_l");
            _rocks = Pick(meshes, "Mole_rock2", "Mole_rock3", "Rock2_l", "CritRocks", "ClapStone");

            var mats = ByName<Material>("HydraSpike_Phase1", "HydraRocksSmall", "HydraGround");
            _spikeMat = Get(mats, "HydraSpike_Phase1") ?? Get(mats, "HydraRocksSmall");
            _rockMat = Get(mats, "HydraRocksSmall") ?? _spikeMat;

            ModLog.Info($"Game art: crack {_crack != null}, crater {_crater != null}, ring {_ring != null}, smoke {_smoke != null}, " +
                        $"{_spikes.Length} spike mesh(es), {_rocks.Length} rock mesh(es), spike material {(_spikeMat == null ? "-" : _spikeMat.name)}, rock material {(_rockMat == null ? "-" : _rockMat.name)}.");
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Game art: lookup failed ({ex.GetType().Name}: {ex.Message}); effects keep their own look.");
        }
    }

    public static void RestyleCrack(GameObject fx)
    {
        Scan();
        var rot = (float)(Rnd.NextDouble() * Math.PI * 2);
        var size = 1.9f + (float)Rnd.NextDouble() * 0.5f;
        var flip = Rnd.Next(2) == 0;
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var name = ps.gameObject.name;
            if (_crack != null && (name == "Split" || name == "Glow"))
            {
                var r = ps.GetComponent<ParticleSystemRenderer>();
                SetTexture(r, _crack);
                var tsa = ps.textureSheetAnimation;
                tsa.enabled = false;
                var main = ps.main;
                main.startRotation = rot;
                main.startSize = name == "Glow" ? size * 0.97f : size;
                if (flip) ps.transform.localScale = new Vector3(-1f, 1f, 1f);
                if (name == "Split")
                {
                    main.startColor = CrackColor;
                    var sol = ps.sizeOverLifetime;
                    sol.enabled = true;
                    sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                        new Keyframe(0f, 0.15f), new Keyframe(0.18f, 1f), new Keyframe(1f, 1f)));
                }
            }
        }
    }

    public static void RestyleBurst(GameObject fx)
    {
        Scan();
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            switch (ps.gameObject.name)
            {
                case "Flash" when _crater != null:
                    SetTexture(r, _crater);
                    break;
                case "Shockwave" when _ring != null:
                {
                    SetTexture(r, _ring);
                    Sheet(ps, 3, 3);
                    var main = ps.main;
                    main.startColor = RingColor;
                    break;
                }
                case "Dust" when _smoke != null:
                {
                    SetTexture(r, _smoke);
                    Sheet(ps, 3, 3);
                    var main = ps.main;
                    main.startColor = DustColor;
                    break;
                }
                case "Spikes" when _spikes.Length > 0:
                    r.SetMeshes(Shuffled(_spikes));
                    if (_spikeMat != null) r.sharedMaterial = _spikeMat;
                    break;
                case "Chunks" when _rocks.Length > 0:
                    r.SetMeshes(Shuffled(_rocks));
                    if (_rockMat != null) r.sharedMaterial = _rockMat;
                    break;
            }
        }
    }

    private static void Sheet(ParticleSystem ps, int x, int y)
    {
        var tsa = ps.textureSheetAnimation;
        tsa.enabled = true;
        tsa.numTilesX = x;
        tsa.numTilesY = y;
        tsa.animation = ParticleSystemAnimationType.WholeSheet;
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
    }

    private static void SetTexture(ParticleSystemRenderer r, Texture t)
    {
        var m = r.material; // per-instance copy of the bundle material
        m.mainTexture = t;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
    }

    private static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Mesh> Shuffled(Mesh[] src)
    {
        var a = (Mesh[])src.Clone();
        for (var i = a.Length - 1; i > 0; i--)
        {
            var j = Rnd.Next(i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
        var n = Math.Min(a.Length, 4); // the renderer takes at most 4 meshes
        var arr = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Mesh>(n);
        for (var i = 0; i < n; i++) arr[i] = a[i];
        return arr;
    }

    private static Dictionary<string, T> ByName<T>(params string[] names) where T : Object
    {
        var want = new HashSet<string>(names);
        var found = new Dictionary<string, T>();
        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<T>()))
        {
            if (o == null || !want.Contains(o.name) || found.ContainsKey(o.name)) continue;
            var t = o.TryCast<T>();
            if (t == null) continue;
            t.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            found[o.name] = t;
        }
        return found;
    }

    private static T? Get<T>(Dictionary<string, T> d, string name) where T : Object =>
        d.TryGetValue(name, out var v) ? v : null;

    private static Mesh[] Pick(Dictionary<string, Mesh> d, params string[] names)
    {
        var l = new List<Mesh>();
        foreach (var n in names) if (d.TryGetValue(n, out var m)) l.Add(m);
        return l.ToArray();
    }
}
