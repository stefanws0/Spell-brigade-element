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
    private static GameObject? _crack, _burst;
    private static Transform? _parent;

    public static bool Ready => _crack != null && _burst != null;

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
            _bundle = AssetBundle.LoadFromMemory(ms.ToArray());
            if (_bundle == null) throw new InvalidDataException("AssetBundle.LoadFromMemory returned null (Unity version mismatch?)");
            _crack = Load("EarthCrack");
            _burst = Load("EarthBurst");
            ModLog.Info($"Effects: Unity effect bundle loaded ({ms.Length / 1024} KB): crack {(_crack != null)}, burst {(_burst != null)}.");
        }
        catch (Exception ex)
        {
            _crack = _burst = null;
            ModLog.Warn($"Effects: Unity effect bundle failed ({ex.GetType().Name}: {ex.Message}); using the rendered animations.");
        }
        return Ready;
    }

    private static GameObject? Load(string name)
    {
        var o = _bundle!.LoadAsset(name, Il2CppType.Of<GameObject>());
        var go = o == null ? null : o.TryCast<GameObject>();
        if (go == null) ModLog.Warn($"Effects: bundle has no prefab '{name}'.");
        return go;
    }

    /// <summary>Crack that plays over <paramref name="delay"/> seconds (the prefab is timed for 1 s).</summary>
    public static GameObject? Crack(Vector3 at, float radius, float delay) =>
        Spawn(_crack, at, radius, 1f / Mathf.Max(0.2f, delay), 1.6f * Mathf.Max(0.2f, delay) + 0.6f);

    public static GameObject? Burst(Vector3 at, float radius) => Spawn(_burst, at, radius, 1f, 2.0f);

    public static void End(GameObject? go)
    {
        if (go != null) Object.Destroy(go);
    }

    private static GameObject? Spawn(GameObject? prefab, Vector3 at, float radius, float speed, float life)
    {
        if (prefab == null) return null;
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
