namespace SpellBrigadeElements.Game;

using System;
using System.Text;
using Il2CppInterop.Runtime;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// The game's own map tornado look (the uninfused one, "Tornado_Default"), for Air's whirlwind under lifted enemies.
/// The visual is found on the game's <c>Tornado</c> prefab (its <c>elementalTornadoVisuals</c> entry for no element),
/// or else by its object name, and copied once into a hidden template that survives level changes. Only the visual is
/// copied, never the networked tornado itself. Null when the game's tornado isn't loaded: the caller then uses the
/// drawn whirlwind instead.
/// </summary>
internal static class TornadoArt
{
    private static GameObject? _template;
    private static float _height = 1f;
    private static float _nextScan;
    private static int _scans;

    /// <summary>The template's own height in world units (scale 1), measured from its meshes, or a guess.</summary>
    public static float NaturalHeight => _height;

    public static GameObject? Template(Transform root, float now)
    {
        if (_template != null) return _template;
        if (now < _nextScan || _scans >= 6) return null; // 0.6.46: fewer whole-scene searches (was 20 every 10 s)
        _nextScan = now + 30f;
        _scans++;
        var source = FromTornadoPrefab() ?? ByName("Tornado_Default");
        if (source == null)
        {
            if (_scans == 1) ModLog.Info("Air: the game's tornado art isn't loaded yet; using the drawn whirlwind for now.");
            return null;
        }

        var copy = Object.Instantiate(source, root, false);
        copy.SetActive(false);
        copy.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        _height = Measure(copy);
        _template = copy;
        ModLog.Info(FormattableString.Invariant($"Air: whirlwind uses the game's tornado '{source.name}' (height {_height:0.##}). {Describe(copy)}"));
        return copy;
    }

    /// <summary>Starts every particle system of a fresh copy (the game only plays the visual of the tornado's current element).</summary>
    public static void Play(GameObject go)
    {
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Clear(true);
            ps.Play(true);
        }
    }

    private static GameObject? FromTornadoPrefab()
    {
        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Tornado>()))
        {
            var t = o?.TryCast<Tornado>();
            var visuals = t?.elementalTornadoVisuals;
            if (visuals == null) continue;
            GameObject? first = null;
            foreach (var v in visuals)
            {
                if (v == null || v.TornadoVisual == null) continue;
                first ??= v.TornadoVisual;
                if (v.ElementType == ElementType.None) return v.TornadoVisual;
            }

            if (first != null) return first;
        }

        return null;
    }

    private static GameObject? ByName(string name)
    {
        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<GameObject>()))
        {
            var go = o?.TryCast<GameObject>();
            if (go != null && go.name == name) return go;
        }

        return null;
    }

    // Height from the mesh renderers (particle bounds are empty until they play); 4 units if there are none.
    private static float Measure(GameObject go)
    {
        var was = go.activeSelf;
        go.SetActive(true);
        var min = float.MaxValue;
        var max = float.MinValue;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r.TryCast<ParticleSystemRenderer>() != null) continue;
            var b = r.bounds;
            if (b.size.y <= 0f) continue;
            min = Mathf.Min(min, b.min.y);
            max = Mathf.Max(max, b.max.y);
        }

        go.SetActive(was);
        return max > min ? (max - min) / Mathf.Max(0.0001f, go.transform.lossyScale.y) : 4f;
    }

    private static string Describe(GameObject go)
    {
        var sb = new StringBuilder("Parts:");
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            sb.Append(' ').Append(r.gameObject.name).Append('[').Append(r.GetIl2CppType().Name).Append(']');
        return sb.ToString();
    }
}
