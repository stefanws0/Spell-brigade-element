namespace SpellBrigadeElements.Game;

using System;
using System.IO;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Unity-built Earth effects (unity/EarthVfx, built with the game's Unity version) embedded as an AssetBundle.
/// Two prefabs, authored for a radius of 1: EarthCrack and EarthBurst. When the bundle isn't embedded or won't load,
/// <see cref="Visuals"/> falls back to the Blender flipbooks.
/// </summary>
internal static class EarthBundle
{
    private static bool _tried;
    private static AssetBundle? _bundle;
    private static byte[]? _bytes;            // kept alive: the bundle reads from this memory
    private static string[] _crackNames = Array.Empty<string>();
    private static string[] _burstNames = Array.Empty<string>();
    private static Transform? _parent;
    private static readonly System.Random Rnd = new();

    public static bool Ready => _bundle != null && _crackNames.Length > 0 && _burstNames.Length > 0;

    public static bool TryLoad(Transform parent)
    {
        if (_tried) return Ready;
        _tried = true;
        _parent = parent;
        if (!ModConfig.UnityEffects.Value)
        {
            ModLog.Info("Effects: Unity effects are off in the config.");
            return false;
        }
        try
        {
            const string res = "SpellBrigadeElements.Assets.earthvfx.bundle";
            using var s = typeof(EarthBundle).Assembly.GetManifestResourceStream(res);
            if (s == null)
            {
                ModLog.Info("Effects: no Unity effect bundle in this build; using the rendered animations.");
                return false;
            }
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            _bytes = ms.ToArray();
            // LoadFromMemory hands the bytes over as a temporary IL2CPP array, which the game's GC collected before
            // Unity could read it (ObjectCollectedException). Loading from a file avoids the array entirely.
            var dir = Path.Combine(BepInEx.Paths.CachePath, "SpellBrigadeElements");
            Directory.CreateDirectory(dir);
            var cacheFile = Path.Combine(dir, "earthvfx.bundle");
            if (!File.Exists(cacheFile) || new FileInfo(cacheFile).Length != _bytes.Length || !SameBytes(cacheFile, _bytes))
                File.WriteAllBytes(cacheFile, _bytes);
            ModLog.Step($"Effects: AssetBundle.LoadFromFile {cacheFile}");
            _bundle = BundleCalls.LoadFromFile(cacheFile);
            if (_bundle == null) throw new InvalidDataException("AssetBundle.LoadFromFile returned null (Unity version mismatch?)");
            _bundle.hideFlags = HideFlags.DontUnloadUnusedAsset;
            ModLog.Step("Effects: listing bundle assets");
            var names = _bundle.GetAllAssetNames();
            var cracks = new System.Collections.Generic.List<string>();
            var bursts = new System.Collections.Generic.List<string>();
            foreach (var n in names)
            {
                var file = Path.GetFileNameWithoutExtension(n).ToLowerInvariant();
                if (file.StartsWith("earthcrack")) cracks.Add(n);
                else if (file.StartsWith("earthburst")) bursts.Add(n);
            }
            _crackNames = cracks.ToArray();
            _burstNames = bursts.ToArray();
            ModLog.Info($"Effects: Unity effect bundle loaded ({_bytes.Length / 1024} KB): {_crackNames.Length} crack and {_burstNames.Length} burst variant(s).");
        }
        catch (Exception ex)
        {
            _bundle = null;
            ModLog.Warn($"Effects: Unity effect bundle failed; using the rendered animations. {ex}");
        }
        return Ready;
    }

    private static bool SameBytes(string file, byte[] bytes)
    {
        var have = File.ReadAllBytes(file);
        if (have.Length != bytes.Length) return false;
        for (var i = 0; i < have.Length; i++) if (have[i] != bytes[i]) return false;
        return true;
    }

    // Assets are fetched on every spawn instead of cached: a cached wrapper can outlive its IL2CPP object.
    private static GameObject? Prefab(string[] names)
    {
        if (_bundle == null || names.Length == 0) return null;
        var o = BundleCalls.LoadAsset(_bundle, names[Rnd.Next(names.Length)], Il2CppType.Of<GameObject>());
        return o == null ? null : o.TryCast<GameObject>();
    }

    /// <summary>Crack that plays over <paramref name="delay"/> seconds (the prefab is timed for 1 s).</summary>
    public static GameObject? Crack(Vector3 at, float radius, float delay) =>
        Spawn(Prefab(_crackNames), at, radius, delay, 1f / Mathf.Max(0.2f, delay), 1.6f * Mathf.Max(0.2f, delay) + 0.6f, true);

    public static GameObject? Burst(Vector3 at, float radius) => Spawn(Prefab(_burstNames), at, radius, 0f, 1f, 2.0f, false);

    public static void End(GameObject? go)
    {
        if (go != null) Object.Destroy(go);
    }

    private static GameObject? Spawn(GameObject? prefab, Vector3 at, float radius, float delay, float speed, float life, bool crack)
    {
        if (prefab == null) return null;
        try
        {
            var go = SpawnUnsafe(prefab, at, radius, speed, life);
            if (ModConfig.GameArt.Value)
            {
                if (crack) GameArt.RestyleCrack(go, radius, delay); else GameArt.RestyleBurst(go);
            }
            return go;
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("bundle-spawn", ex, Time.time, 30f);
            return null;
        }
    }

    private static GameObject SpawnUnsafe(GameObject prefab, Vector3 at, float radius, float speed, float life)
    {
        var yaw = UnityEngine.Random.Range(0f, 360f);
        var go = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f), _parent);
        go.transform.localScale = new Vector3(radius, radius, radius);
        if (Math.Abs(speed - 1f) > 0.01f)
        {
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.simulationSpeed = speed;
            }
        }
        Object.Destroy(go, life);
        return go;
    }
}
