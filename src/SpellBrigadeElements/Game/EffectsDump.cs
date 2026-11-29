namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Ctrl+Shift+F: writes every loaded ParticleSystem (prefabs included) to the log, grouped by
/// root object, with the stone-like ones first. Used to pick game effects Earth can reuse.
/// </summary>
internal static class EffectsDump
{
    private static readonly string[] Stone = { "rock", "stone", "petrif", "spike", "debris", "dust", "crack", "slam", "ground", "shatter", "boulder", "earth", "sand", "impact", "explo", "shock" };

    public static void Run()
    {
        try
        {
            var roots = new SortedDictionary<string, List<string>>();
            foreach (var ps in Resources.FindObjectsOfTypeAll<ParticleSystem>())
                Add(roots, ps.transform, "PS", ps.name + Material(ps));

            var stoneFirst = new List<string>();
            var rest = new List<string>();
            foreach (var kv in roots)
            {
                var line = $"{kv.Key}: {string.Join("; ", kv.Value)}";
                if (IsStone(line)) stoneFirst.Add(line); else rest.Add(line);
            }
            ModLog.Info($"Effects dump: {roots.Count} effect roots, {stoneFirst.Count} look stone-like.");
            foreach (var l in stoneFirst) ModLog.Info("  [stone] " + l);
            foreach (var l in rest) ModLog.Info("  " + l);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Effects dump failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private static string Material(ParticleSystem ps)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>();
        var m = r == null ? null : r.sharedMaterial;
        return m == null ? "" : $" [{m.name}/{(m.shader == null ? "-" : m.shader.name)}]";
    }

    private static void Add(SortedDictionary<string, List<string>> roots, Transform t, string kind, string what)
    {
        var root = t.root;
        var key = (root.gameObject.scene.IsValid() ? "scene " : "prefab ") + root.name;
        if (!roots.TryGetValue(key, out var list)) roots[key] = list = new List<string>();
        if (list.Count < 12) list.Add($"{kind} {what}");
        else if (list.Count == 12) list.Add("...");
    }

    private static bool IsStone(string s)
    {
        s = s.ToLowerInvariant();
        foreach (var w in Stone) if (s.Contains(w)) return true;
        return false;
    }
}
