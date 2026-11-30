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
            // Hydra_Spike is the boss's red crystal; Earth uses the plain rock pillars
            _spikes = Pick(meshes, "Rockslider1_l", "Rockslider2_l", "Rockslider3_l", "Rockslider4_l");
            // only plain rocks: Mole_rock3/CritRocks/ClapStone map onto other parts of the texture (orange, shards)
            _rocks = Pick(meshes, "Mole_rock2", "Rock2_l");

            var mats = ByName<Material>("HydraRocksSmall", "HydraGround");
            _rockMat = Get(mats, "HydraRocksSmall");
            _spikeMat = _rockMat;

            ModLog.Info($"Game art: crack {_crack != null}, crater {_crater != null}, ring {_ring != null}, smoke {_smoke != null}, " +
                        $"{_spikes.Length} spike mesh(es), {_rocks.Length} rock mesh(es), spike material {(_spikeMat == null ? "-" : _spikeMat.name)}, rock material {(_rockMat == null ? "-" : _rockMat.name)}.");
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Game art: lookup failed ({ex.GetType().Name}: {ex.Message}); effects keep their own look.");
        }
    }

    /// <summary>True while the crack's own spikes are in use (the burst then leaves its spikes out).</summary>
    public static bool TipSpikes => _spikes.Length > 0 && _crack != null && ModConfig.CrackSpikes.Value;

    /// <summary>The game's crack, drawn outward from the centre (see <see cref="CrackReveal"/>), with rocks punching
    /// up at the crack ends as the front reaches them (see <see cref="EarthSpikes"/>).</summary>
    public static void RestyleCrack(GameObject fx, float radius, float delay)
    {
        Scan();
        if (_crack == null) return;
        var variant = CrackReveal.Random(_crack);
        // diameter in units of the radius: the crack's edge sits at 0.9-0.98 x the real hit radius
        var size = 1.8f + (float)Rnd.NextDouble() * 0.15f;
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>(true))
        {
            var name = ps.gameObject.name;
            if (name != "Split" && name != "Glow") continue;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            var main = ps.main;
            main.startRotation = 0f;  // turn and mirror are baked into the sheet, so the spikes line up
            main.startSize = name == "Glow" ? size * 0.97f : size;
            var tsa = ps.textureSheetAnimation;
            if (variant != null)
            {
                SetTexture(r, variant.Sheet);
                tsa.enabled = true;
                tsa.numTilesX = CrackReveal.Tiles;
                tsa.numTilesY = CrackReveal.Tiles;
                tsa.animation = ParticleSystemAnimationType.WholeSheet;
                tsa.frameOverTime = new ParticleSystem.MinMaxCurve(1f, CrackReveal.FrameCurve());
                if (name == "Split") main.startColor = Color.white; // colours are painted into the sheet
            }
            else
            {
                SetTexture(r, _crack);
                tsa.enabled = false;
                if (name == "Split") main.startColor = CrackColor;
            }
        }
        if (_crackLogs++ < 3)
            ModLog.Info($"Crack: {(variant == null ? "plain game crack (reveal unavailable)" : $"forming crack, {variant.Tips.Length} tip(s)")}, tip rocks {(TipSpikes ? "on" : "off")}, rock material {(BrownRock() == null ? "-" : BrownRock()!.name)}.");
        if (variant != null && TipSpikes)
        {
            var d = Mathf.Max(0.2f, delay);
            // the Split lives 1.6 * delay and is fully formed at FormedAt of that
            EarthSpikes.Spawn(fx.transform.parent, fx.transform.position, size * radius * 0.5f, variant,
                1.6f * d * CrackReveal.FormedAt, d, _spikes, BrownRock());
            if (ModConfig.Boulders.Value && _rocks.Length > 0)
                EarthSpikes.SpawnBoulders(fx.transform.parent, fx.transform.position, size * radius * 0.5f, d, _rocks, BrownRock());
        }
    }

    private static Material? _brownRock;
    private static int _crackLogs;

    // The game's rock material, copied once and warmed to Earth brown.
    private static Material? BrownRock()
    {
        if (_brownRock != null) return _brownRock;
        if (_rockMat == null) return null;
        var m = new Material(_rockMat) { name = "EarthRock" };
        var tint = new Color(1.18f, 0.92f, 0.64f, 1f);
        foreach (var prop in new[] { "_BaseColor", "_Color", "_MainColor", "_Tint" })
        {
            var id = Ids.Of(prop);
            if (!m.HasProperty(id)) continue;
            var c = m.GetColor(id);
            m.SetColor(id, new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a));
            ModLog.Info($"Game art: Earth rocks use '{_rockMat.name}' (shader '{m.shader.name}'), tinted via {prop}.");
            break;
        }
        m.hideFlags = HideFlags.DontUnloadUnusedAsset;
        _brownRock = m;
        return m;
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
                case "Spikes" when TipSpikes:
                    ps.gameObject.SetActive(false); // the crack's own rocks already stand at the crack ends
                    break;
                case "Spikes" when _spikes.Length > 0:
                    r.SetMeshes(Shuffled(_spikes));
                    if (BrownRock() is { } sm) r.sharedMaterial = sm;
                    break;
                case "Chunks" when _rocks.Length > 0:
                    r.SetMeshes(Shuffled(_rocks));
                    if (BrownRock() is { } cm) r.sharedMaterial = cm;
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
        if (m.HasProperty("_MainTex")) m.mainTexture = t; // without _MainTex the setter logs a Unity error
        var baseMap = Ids.Of("_BaseMap");
        if (m.HasProperty(baseMap)) m.SetTexture(baseMap, t);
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
