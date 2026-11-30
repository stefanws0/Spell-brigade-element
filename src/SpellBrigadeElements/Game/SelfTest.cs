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
        var look = SpellLook();
        ModLog.Info(crack != null && burst != null && look
            ? "Self-test: PASSED, the new Earth effects load and spawn, and Earth spells get their brown look."
            : "Self-test: FAILED, see the lines above.");
    }

    // Builds an Earth copy of a spell prefab (the clap, if it's loaded yet, plus a made-up one that has every kind
    // of coloured part), spawns it out of sight and checks the colours are brown on the spawned spell.
    private static bool SpellLook()
    {
        if (!ModConfig.SpellLook.Value)
        {
            ModLog.Info("Self-test: spell look is off in the config.");
            return true;
        }
        var palette = ElementLook.PaletteFor(Elements.Earth)!;
        var ok = true;

        var probe = new GameObject("SelfTestSpell");
        probe.SetActive(false);
        var ps = probe.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(6f, 5f, 0.6f, 1f));
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.1f), 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        var mg = new ParticleSystem.MinMaxGradient(Color.white) { gradient = g, mode = ParticleSystemGradientMode.Gradient };
        col.color = mg;
        var lightGo = new GameObject("Light");
        lightGo.transform.SetParent(probe.transform, false);
        lightGo.AddComponent<Light>().color = new Color(1f, 0.8f, 0.2f);
        var vfxGo = new GameObject("Vfx");
        vfxGo.transform.SetParent(probe.transform, false);
        vfxGo.AddComponent<UnityEngine.VFX.VisualEffect>();
        ok &= CheckSpell(probe, palette);
        Object.Destroy(probe);

        GameObject? clap = null;
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            if (go != null && go.name == "Clap_Default" && go.transform.parent == null) { clap = go; break; }
        if (clap == null) ModLog.Info("Self-test: the clap spell isn't loaded in the menu, so only the made-up spell was checked.");
        else ok &= CheckSpell(clap, palette);
        return ok;
    }

    private static bool CheckSpell(GameObject prefab, ElementLook.Palette palette)
    {
        var copy = ElementLook.Variant(prefab, palette);
        if (copy == prefab)
        {
            ModLog.Warn($"Self-test: no Earth copy of '{prefab.name}' was made.");
            return false;
        }
        // Spawned outside the game's spell system, the spell's own scripts throw (a NullReferenceException in the
        // 0.4.6 log), so they're removed from the test copy before it wakes up; only the visuals are checked.
        var holder = new GameObject("SelfTestHolder");
        holder.SetActive(false);
        var live = Object.Instantiate(copy, holder.transform);
        foreach (var mb in live.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null || mb.TryCast<LookApplier>() != null) continue;
            try { Object.DestroyImmediate(mb); } catch { /* keep going */ }
        }
        live.transform.SetParent(null, false);
        live.transform.position = new Vector3(0f, -520f, 0f);
        Object.Destroy(holder);
        try
        {
            var brown = 0;
            var notBrown = 0;
            foreach (var p in live.GetComponentsInChildren<ParticleSystem>(true))
            {
                var c = p.main.startColor;
                var sample = c.mode == ParticleSystemGradientMode.Color || c.mode == ParticleSystemGradientMode.TwoColors
                    ? c.mode == ParticleSystemGradientMode.Color ? c.color : c.colorMax
                    : c.gradient != null ? c.gradient.Evaluate(0f) : c.color;
                if (Core.ElementPalette.IsEarth(sample.r, sample.g, sample.b)) brown++; else notBrown++;
            }
            var vfx = 0;
            var vfxBrown = 0;
            foreach (var v in live.GetComponentsInChildren<UnityEngine.VFX.VisualEffect>(true))
            {
                var id = Ids.Of("ColorOverLifeTime");
                if (Array.IndexOf(ElementLook.GradientIds(v), id) < 0 || !v.HasGradient(id)) continue;
                vfx++;
                var k = v.GetGradient(id).colorKeys;
                var all = true;
                foreach (var key in k) all &= Core.ElementPalette.IsEarth(key.color.r, key.color.g, key.color.b);
                if (all) vfxBrown++;
            }
            var helper = live.GetComponent<LookApplier>() != null;
            ModLog.Info($"Self-test: spell '{live.name}': {brown} brown / {notBrown} other particle start colour(s), " +
                        $"VFX colour-over-life brown on {vfxBrown}/{vfx}, helper {(helper ? "on" : "missing")}, re-applied {ElementLook.ApplierFixes}.");
            return notBrown == 0 && vfxBrown == vfx;
        }
        finally
        {
            Object.Destroy(live);
        }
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
            // mainTexture reads _MainTex; Shader Graph materials (the Earth rocks) only have _BaseMap, and reading a
            // missing _MainTex logs a Unity error.
            var texProp = m == null ? null : m.HasProperty("_MainTex") ? "_MainTex" : m.HasProperty("_BaseMap") ? "_BaseMap" : null;
            var texture = texProp == null ? null : m!.GetTexture(texProp);
            var tex = texture == null ? "-" : texture.name;
            if (m == null || shader.Contains("Error") || !m.shader.isSupported) bad++;
            names += $" {r.gameObject.name}[{(r.gameObject.activeSelf ? "" : "off,")}{shader},{tex}]";
        }
        ModLog.Info($"Self-test: {what} '{go.name}' spawned with {parts.Length} particle system(s), {bad} with a broken shader:{names}");
    }
}
