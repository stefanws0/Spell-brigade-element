namespace SpellBrigadeElements.Game;

using System;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Runs once, ~10 s after the game starts: loads the Earth effect bundle, spawns a crack and a burst far below the
/// map, and writes to the log exactly what loaded (variants, particle systems, shaders, game art, spikes).
/// Proves the effect path works without having to play (config Debug.SelfTest).
/// </summary>
internal static class SelfTest
{
    private static bool _done;

    public static void Tick()
    {
        if (_done || !ModConfig.SelfTest.Value || Time.realtimeSinceStartup < 10f) return;
        _done = true;
        try
        {
            Run();
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Self-test: FAILED with {ex}");
        }
    }

    public static void Run()
    {
        ModLog.Info("Self-test: start.");
        if (!Visuals.SelfTestLoad())
        {
            ModLog.Warn("Self-test: FAILED, the Unity effect bundle did not load (see the Effects line above). Earth would show the old animations.");
            return;
        }
        var at = new Vector3(0f, -500f, 0f);
        var crack = EarthBundle.Crack(at, 2f, 1f);
        var burst = EarthBundle.Burst(at, 2f);
        Report("crack", crack);
        Report("burst", burst);
        ModLog.Info($"Self-test: {EarthSpikes.LiveCount} tip rock(s) queued.");
        ModLog.Info(crack != null && burst != null
            ? "Self-test: PASSED, the new Earth effects load and spawn."
            : "Self-test: FAILED, a prefab didn't spawn.");
    }

    private static void Report(string what, GameObject? go)
    {
        if (go == null)
        {
            ModLog.Warn($"Self-test: {what} did NOT spawn.");
            return;
        }
        var parts = go.GetComponentsInChildren<ParticleSystemRenderer>(true);
        var bad = 0;
        var names = "";
        foreach (var r in parts)
        {
            var m = r.sharedMaterial;
            var shader = m == null || m.shader == null ? "none" : m.shader.name;
            var tex = m == null || m.mainTexture == null ? "-" : m.mainTexture.name;
            if (m == null || shader.Contains("Error") || !m.shader.isSupported) bad++;
            names += $" {r.gameObject.name}[{(r.gameObject.activeSelf ? "" : "off,")}{shader},{tex}]";
        }
        ModLog.Info($"Self-test: {what} '{go.name}' spawned with {parts.Length} particle system(s), {bad} with a broken shader:{names}");
    }
}
