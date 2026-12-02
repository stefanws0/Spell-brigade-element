namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.Injection;
using SpellBrigadeElements.Core;
using UnityEngine;
using UnityEngine.VFX;
using Object = UnityEngine.Object;

/// <summary>
/// Gives spells cast with a new element their own colours. The game picks a prefab per element
/// (<c>SpellPrefabContainer.GetPrefab</c>); for a new element we hand back a recoloured copy of the plain prefab
/// instead: its materials, particle colours, trails, lights and VFX graph colours mapped into the element's palette.
/// Copies are made once per prefab and kept under a hidden, inactive holder so they never run themselves.
/// Air can join by returning a palette from <see cref="PaletteFor"/>.
/// </summary>
internal static class ElementLook
{
    public delegate (float r, float g, float b) ColorMap(float r, float g, float b);

    public sealed class Palette
    {
        public string Name = "";
        public ColorMap Map = null!;
        public Func<float, float, float, bool> IsMapped = null!;
    }

    private static readonly Palette EarthPalette = new() { Name = "Earth", Map = ElementPalette.Earth, IsMapped = ElementPalette.IsEarth };
    private static readonly Palette AirPalette = new() { Name = "Air", Map = ElementPalette.Air, IsMapped = ElementPalette.IsAir };

    public static Palette? PaletteFor(ElementType e)
    {
        if (!ModConfig.SpellLook.Value) return null;
        if (Elements.LooksEarth(e)) return EarthPalette; // Earth + Air too; pairs keep their game element's spell
        if (Elements.LooksWind(e)) return AirPalette;
        return null;
    }

    private static readonly Dictionary<string, Palette> BySuffix = new();
    private static readonly Dictionary<(IntPtr, string), GameObject?> Cache = new();
    private static readonly Dictionary<(IntPtr, string), Material> Materials = new();
    private static GameObject? _holder;
    private static bool _registered;
    private static int _logs;

    public static int Built { get; private set; }
    public static int Skipped { get; private set; }

    /// <summary>The recoloured copy of <paramref name="prefab"/>, or the prefab itself if it can't be copied safely.</summary>
    public static GameObject Variant(GameObject prefab, Palette p)
    {
        if (prefab == null) return prefab!;
        var key = (prefab.Pointer, p.Name);
        if (Cache.TryGetValue(key, out var made)) return made != null ? made : prefab;
        GameObject? copy = null;
        try
        {
            copy = Make(prefab, p);
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Spell look: couldn't recolour '{prefab.name}' for {p.Name} ({ex.GetType().Name}: {ex.Message}); it keeps the plain look.");
        }
        Cache[key] = copy;
        return copy != null ? copy : prefab;
    }

    private static GameObject? Make(GameObject prefab, Palette p)
    {
        // A networked prefab has to be registered with the network by its id; a copy would break multiplayer.
        foreach (var c in prefab.GetComponentsInChildren<Component>(true))
        {
            if (c == null) continue;
            var t = c.GetIl2CppType().Name;
            if (t.Contains("NetworkObject"))
            {
                Skipped++;
                ModLog.Info($"Spell look: '{prefab.name}' is networked ({t}); it keeps the plain look.");
                return null;
            }
        }

        Register();
        if (_holder == null)
        {
            _holder = new GameObject("SpellBrigadeElements_SpellLooks");
            _holder.SetActive(false);
            Object.DontDestroyOnLoad(_holder);
            _holder.hideFlags = HideFlags.HideAndDontSave;
        }

        var copy = Object.Instantiate(prefab, _holder.transform);
        copy.name = prefab.name + "_" + p.Name;
        BySuffix["_" + p.Name] = p;
        var n = Restyle(copy, p);
        if (p == EarthPalette && prefab.name.StartsWith("Dice", StringComparison.OrdinalIgnoreCase)) Darken(copy, DiceEarthShade);
        // The dice faces glow in Dice.emissionColor, set at runtime through a property block (gold), not a material.
        foreach (var d in copy.GetComponentsInChildren<Dice>(true))
        {
            var e = Map(d.emissionColor, p);
            if (p == EarthPalette) e = new Color(e.r * DiceEarthShade, e.g * DiceEarthShade, e.b * DiceEarthShade, e.a);
            d.emissionColor = e;
            // Round 59: the danger ring (DiceDangerIndicator_Default) is its own prefab, spawned from this reference,
            // so it stayed yellow. Hand the die a recoloured copy of it (and of any other outside effect prefab).
            if (d.dangerIndicator != null && !IsInside(d.dangerIndicator, copy)) d.dangerIndicator = Variant(d.dangerIndicator, p);
            if (d.explosionVfx != null && !IsInside(d.explosionVfx, copy)) d.explosionVfx = Variant(d.explosionVfx, p);
            if (d.chargeVfx != null && !IsInside(d.chargeVfx, copy)) d.chargeVfx = Variant(d.chargeVfx, p);
            n.other++;
        }
        if (_registered) copy.AddComponent<LookApplier>();
        Built++;
        if (_logs++ < 8)
            ModLog.Info($"Spell look: made '{copy.name}' ({n.materials} material(s), {n.particles} particle system(s), {n.vfx} VFX colour(s), {n.other} trail/light/sprite).");
        return copy;
    }

    // Stefan (2 Dec): the Earth Dice read gold, not brown. Its body colour maps to a light tan that the gold dice
    // texture keeps golden, so the dice's own mesh materials (not its particles) are darkened further.
    private const float DiceEarthShade = 0.45f; // 0.6 in 0.6.33: the frame edge still read gold (round 60)

    private static void Darken(GameObject copy, float shade)
    {
        foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
        {
            if (r.TryCast<MeshRenderer>() == null && r.TryCast<SkinnedMeshRenderer>() == null) continue;
            var mats = r.sharedMaterials;
            for (var i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                var m = new Material(mats[i]) { name = mats[i].name + "_Dark", hideFlags = HideFlags.DontUnloadUnusedAsset };
                foreach (var id in ColorIds(m))
                {
                    var c = m.GetColor(id);
                    m.SetColor(id, new Color(c.r * shade, c.g * shade, c.b * shade, c.a));
                }
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
    }

    private static bool IsInside(GameObject go, GameObject root) => go.transform.root == root.transform.root;

    private static void Register()
    {
        if (_registered) return;
        try
        {
            if (!ClassInjector.IsTypeRegisteredInIl2Cpp<LookApplier>()) ClassInjector.RegisterTypeInIl2Cpp<LookApplier>();
            _registered = true;
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Spell look: couldn't register the VFX helper ({ex.Message}); VFX colours rely on the copy only.");
        }
    }

    public struct Counts
    {
        public int materials, particles, vfx, other;
    }

    public static Counts Restyle(GameObject root, Palette p)
    {
        var n = new Counts();
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            // A VFX Graph output's materials belong to the graph: Unity ignores setting them ("It is not allowed to set
            // the material of a VFXRenderer") and their colour properties can't be read ("doesn't have a color property
            // '_Color'"). Their colours are restyled through the VisualEffect below instead.
            if (r.TryCast<VFXRenderer>() != null) continue;
            var mats = r.sharedMaterials;
            var changed = false;
            for (var i = 0; i < mats.Length; i++)
            {
                var m = mats[i];
                if (m == null) continue;
                mats[i] = MaterialFor(m, p);
                changed = true;
                n.materials++;
            }
            if (changed) r.sharedMaterials = mats;

            // Reading a trail's or line's colour gradient needs a marshaller missing from this game's interop
            // (MissingMethodException on Fist_Default in 0.4.4), so only their start and end colours are mapped.
            var tr = r.TryCast<TrailRenderer>();
            if (tr != null) { tr.startColor = Map(tr.startColor, p); tr.endColor = Map(tr.endColor, p); n.other++; }
            var lr = r.TryCast<LineRenderer>();
            if (lr != null) { lr.startColor = Map(lr.startColor, p); lr.endColor = Map(lr.endColor, p); n.other++; }
            var sr = r.TryCast<SpriteRenderer>();
            if (sr != null) { sr.color = Map(sr.color, p); n.other++; }
        }

        foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.startColor = Map(main.startColor, p);
            var col = ps.colorOverLifetime;
            if (col.enabled) col.color = Map(col.color, p);
            var trails = ps.trails;
            if (trails.enabled) trails.colorOverLifetime = Map(trails.colorOverLifetime, p);
            n.particles++;
        }

        foreach (var l in root.GetComponentsInChildren<Light>(true))
        {
            l.color = Map(l.color, p);
            n.other++;
        }

        foreach (var v in root.GetComponentsInChildren<VisualEffect>(true))
            n.vfx += RestyleVfx(v, p);
        return n;
    }

    // Gradient properties per VFX graph, read from the game's assets. Asking a graph for a gradient it doesn't have
    // makes Unity log "Value of name '...' was not found" (0.4.2-0.4.6), so only a graph's own names are asked for.
    private static readonly Dictionary<string, string[]> VfxGradients = new()
    {
        ["ClapGraph"] = new[] { "ColorOverLifeTime", "RockEmmisionOverLifeTime", "Smoke ColorOverLifeTime", "TeleGraphColor" },
        // Splinter's "Gradient" logged "Value type for 'Gradient' is incorrect" on every Earth/Air Splinter build and
        // spawn (rounds 31-38, up to 24 per round), so it isn't a real gradient there either.
        ["Acid_Effect"] = new[] { "Gradient" },
        // "Gradient" isn't a gradient on this graph: setting it logged "Value type for 'Gradient' is incorrect" (0.6.20)
        ["BellExplosion"] = new[] { "ExplosionColorOverLifeTime", "FloorColorOverLifeTIme" },
        ["ExplodingTickElite_ExplosionVFX"] = new[] { "CoreGradient" },
        ["Windup"] = new[] { "InnerGradient", "OuterGradient" },
        ["PlayerDeath"] = new[] { "FloorColorOverLifeTime" },
        ["InvulnerabilityEffect"] = new[] { "Gradient" },
        ["Ping"] = new[] { "ColorOverLifeTime" },
    };

    private static readonly Dictionary<string, int[]> GradIdsByAsset = new();

    /// <summary>True when the mod knows this VFX graph's gradient names (or it has one of the colour vectors).</summary>
    public static bool KnowsVfx(VisualEffect v)
    {
        var asset = v.visualEffectAsset;
        if (asset != null && VfxGradients.ContainsKey(asset.name)) return true;
        _colIds ??= Array.ConvertAll(VfxColors, Ids.Of);
        foreach (var id in _colIds)
            if (v.HasVector4(id)) return true;
        return false;
    }

    /// <summary>The shader's property names and types, for the audit (strings may not marshal; never throws).</summary>
    private static string PropertyList(Shader? shader)
    {
        if (shader == null) return "no shader";
        try
        {
            var n = shader.GetPropertyCount();
            var parts = new List<string>();
            for (var i = 0; i < n && i < 16; i++) parts.Add($"#{shader.GetPropertyNameId(i)}:{shader.GetPropertyType(i)}");
            return string.Join(", ", parts);
        }
        catch (Exception ex)
        {
            return $"properties unreadable: {ex.GetType().Name}";
        }
    }

    /// <summary>
    /// Self-test audit of a recoloured copy: material colours, particle start colours and lights that are still not
    /// in the palette, and VFX graphs the mod doesn't know how to recolour. Empty when everything is mapped.
    /// </summary>
    public static List<string> Leftovers(GameObject copy, Palette p)
    {
        var found = new List<string>();
        _matIds ??= Array.ConvertAll(MatColors, Ids.Of);
        foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
        {
            if (r.TryCast<VFXRenderer>() != null) continue;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                var ids = ColorIds(m);
                foreach (var id in ids)
                {
                    var c = m.GetColor(id);
                    if (!p.IsMapped(c.r, c.g, c.b)) { found.Add($"material {m.name} on {r.name}: colour ({c.r:0.##}, {c.g:0.##}, {c.b:0.##}) not mapped"); break; }
                }
                if (ids.Length == 0) found.Add($"material {m.name} on {r.name} (shader {m.shader?.name}) has no colour property: texture colour stays ({PropertyList(m.shader)})");
            }
        }
        foreach (var ps in copy.GetComponentsInChildren<ParticleSystem>(true))
        {
            var c = ps.main.startColor.color;
            if (ps.main.startColor.mode == ParticleSystemGradientMode.Color && !p.IsMapped(c.r, c.g, c.b))
                found.Add($"particles {ps.name}: start colour not mapped");
        }
        foreach (var v in copy.GetComponentsInChildren<VisualEffect>(true))
            if (!KnowsVfx(v)) found.Add($"VFX graph {(v.visualEffectAsset == null ? "?" : v.visualEffectAsset.name)} on {v.name}: colours unknown, not recoloured");
        return found;
    }

    /// <summary>Ids of the gradient properties this effect's graph really has (none for an unknown graph).</summary>
    public static int[] GradientIds(VisualEffect v)
    {
        var asset = v.visualEffectAsset;
        var name = asset == null ? "" : asset.name;
        if (GradIdsByAsset.TryGetValue(name, out var ids)) return ids;
        ids = VfxGradients.TryGetValue(name, out var names) ? Array.ConvertAll(names, Ids.Of) : Array.Empty<int>();
        GradIdsByAsset[name] = ids;
        return ids;
    }

    private static readonly string[] VfxColors =
    {
        "Color", "Color 2", "FireColor1", "FireColor2", "DoubleFireColor1", "DoubleFireColor2", "FloorColor", "FloorColor 2",
        "ColorBlend", "ColorRim", "ElementalColorBright", "ElementalColorDark", "SparksColor", "AcidColor", "AcidDoubleColor",
        "Emmision",
    };

    private static int[]? _colIds;

    public static int RestyleVfx(VisualEffect v, Palette p)
    {
        _colIds ??= Array.ConvertAll(VfxColors, Ids.Of);
        var n = 0;
        foreach (var id in GradientIds(v))
        {
            if (!v.HasGradient(id)) continue;
            var g = v.GetGradient(id);
            if (g == null) continue;
            v.SetGradient(id, Map(g, p));
            n++;
        }
        foreach (var id in _colIds)
        {
            if (!v.HasVector4(id)) continue;
            var c = v.GetVector4(id);
            var (r, g, b) = p.Map(c.x, c.y, c.z);
            v.SetVector4(id, new Vector4(r, g, b, c.w));
            n++;
        }
        return n;
    }

    private static readonly string[] MatColors =
        { "_BaseColor", "_Color", "_MainColor", "_TintColor", "_Tint", "_EmissionColor", "_EmissiveColor", "_ColorTint" };

    private static int[]? _matIds;

    private static Material MaterialFor(Material src, Palette p)
    {
        var key = (src.Pointer, p.Name);
        if (Materials.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(src) { name = src.name + "_" + p.Name };
        _matIds ??= Array.ConvertAll(MatColors, Ids.Of);
        // Every colour property the shader has: the game's Shader Graphs (Fence, MagicCone, PlantSpell, Dice, ...) name
        // theirs freely, so the fixed list above found none on them (0.6.20 audit: 18 spells kept their plain colours).
        foreach (var id in ColorIds(m))
            m.SetColor(id, Map(m.GetColor(id), p));
        m.hideFlags = HideFlags.DontUnloadUnusedAsset;
        Materials[key] = m;
        return m;
    }

    private static readonly Dictionary<IntPtr, int[]> ShaderColorIds = new();

    /// <summary>Ids of the material's colour properties: the fixed names plus every Color-type property of its shader.</summary>
    public static int[] ColorIds(Material m)
    {
        _matIds ??= Array.ConvertAll(MatColors, Ids.Of);
        var shader = m.shader;
        var ids = new List<int>();
        foreach (var id in _matIds)
            if (m.HasProperty(id)) ids.Add(id);
        if (shader == null) return ids.ToArray();
        if (!ShaderColorIds.TryGetValue(shader.Pointer, out var fromShader))
        {
            var list = new List<int>();
            try
            {
                var n = shader.GetPropertyCount();
                for (var i = 0; i < n; i++)
                    if (shader.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Color) list.Add(shader.GetPropertyNameId(i));
            }
            catch (Exception ex)
            {
                ModLog.Warn($"Spell look: couldn't list the colour properties of shader '{shader.name}' ({ex.GetType().Name}).");
            }
            fromShader = list.ToArray();
            ShaderColorIds[shader.Pointer] = fromShader;
        }
        foreach (var id in fromShader)
            if (!ids.Contains(id)) ids.Add(id);
        return ids.ToArray();
    }

    public static Color Map(Color c, Palette p)
    {
        var (r, g, b) = p.Map(c.r, c.g, c.b);
        return new Color(r, g, b, c.a);
    }

    public static Gradient Map(Gradient src, Palette p)
    {
        var keys = src.colorKeys;
        var outKeys = new GradientColorKey[keys.Length];
        for (var i = 0; i < keys.Length; i++)
            outKeys[i] = new GradientColorKey(Map(keys[i].color, p), keys[i].time);
        var alphas = src.alphaKeys;
        var outAlphas = new GradientAlphaKey[alphas.Length];
        for (var i = 0; i < alphas.Length; i++) outAlphas[i] = alphas[i];
        var g = new Gradient { mode = src.mode };
        g.SetKeys(outKeys, outAlphas);
        return g;
    }

    // The interop only keeps MinMaxGradient's colour constructor, so the other modes are filled in through setters.
    public static ParticleSystem.MinMaxGradient Map(ParticleSystem.MinMaxGradient src, Palette p)
    {
        var mode = src.mode;
        var o = new ParticleSystem.MinMaxGradient(Map(src.color, p));
        switch (mode)
        {
            case ParticleSystemGradientMode.Color:
                break;
            case ParticleSystemGradientMode.TwoColors:
                o.colorMin = Map(src.colorMin, p);
                o.colorMax = Map(src.colorMax, p);
                break;
            case ParticleSystemGradientMode.Gradient:
            case ParticleSystemGradientMode.RandomColor:
                if (src.gradient != null) o.gradient = Map(src.gradient, p);
                break;
            case ParticleSystemGradientMode.TwoGradients:
                if (src.gradientMin != null) o.gradientMin = Map(src.gradientMin, p);
                if (src.gradientMax != null) o.gradientMax = Map(src.gradientMax, p);
                break;
            default:
                return src;
        }
        o.mode = mode;
        return o;
    }

    /// <summary>Re-applies the VFX graph colours when a spell copy is spawned, in case the graph resets them.</summary>
    /// <summary>The palette of a recoloured copy's instance (by its name suffix), or null.</summary>
    public static Palette? PaletteOf(GameObject go)
    {
        var name = go.name;
        foreach (var kv in BySuffix)
            if (name.Contains(kv.Key)) return kv.Value;
        return null;
    }

    public static void ApplyOnSpawn(GameObject go)
    {
        var name = go.name;
        foreach (var kv in BySuffix)
        {
            if (!name.Contains(kv.Key)) continue;
            foreach (var v in go.GetComponentsInChildren<VisualEffect>(true))
                RestyleVfxFromAsset(v, kv.Value);
            return;
        }
    }

    // A spawned instance already carries the mapped colours if Unity copied them; mapping again would darken them
    // further, so only gradients that still hold an unmapped colour are mapped.
    private static void RestyleVfxFromAsset(VisualEffect v, Palette p)
    {
        foreach (var id in GradientIds(v))
        {
            if (!v.HasGradient(id)) continue;
            var g = v.GetGradient(id);
            if (g == null || !LooksUnmapped(g, p)) continue;
            v.SetGradient(id, Map(g, p));
            ApplierFixes++;
        }
    }

    public static int ApplierFixes;

    // Earth and Air colours each sit on one hue with capped saturation; a key that doesn't was never mapped.
    private static bool LooksUnmapped(Gradient g, Palette p)
    {
        foreach (var k in g.colorKeys)
            if (!p.IsMapped(k.color.r, k.color.g, k.color.b)) return true;
        return false;
    }

    public static void Clear()
    {
        Cache.Clear();
    }
}

/// <summary>Sits on each recoloured spell copy; when a copy is spawned it makes sure the VFX colours stuck.</summary>
public class LookApplier : MonoBehaviour
{
    public LookApplier(IntPtr ptr) : base(ptr)
    {
    }

    private ElementLook.Palette? _palette;
    private Il2CppSystem.Collections.Generic.List<Renderer>? _renderers;
    private static MaterialPropertyBlock? _block;

    // Most spell copies (plain projectiles) have no animator and never get a property block: after a few frames
    // without one, the per-frame check stops for this spawn (it would read every renderer every frame for nothing).
    private const int QuietFrames = 10;
    private int _frames;
    private bool _sawBlock, _idle;

    public void OnEnable()
    {
        _frames = 0;
        _sawBlock = false;
        _idle = false;
        try
        {
            ElementLook.ApplyOnSpawn(gameObject);
            _palette = ElementLook.PaletteOf(gameObject);
        }
        catch (Exception)
        {
            // never break a spell over its colours
        }
    }

    // Round 57: the Energy Zone floor is coloured through a property block its animator writes every frame (yellow),
    // which overrides the recoloured material. Map any unmapped property-block colour after the animators ran.
    public void LateUpdate()
    {
        if (_palette == null || _idle) return;
        try
        {
            if (_renderers == null)
            {
                _renderers = new Il2CppSystem.Collections.Generic.List<Renderer>();
                foreach (var r in GetComponentsInChildren<Renderer>(true))
                    if (r.TryCast<MeshRenderer>() != null || r.TryCast<SkinnedMeshRenderer>() != null) _renderers.Add(r);
            }
            _block ??= new MaterialPropertyBlock();
            for (var i = 0; i < _renderers.Count; i++)
            {
                var r = _renderers[i];
                if (r == null || !r.HasPropertyBlock()) continue;
                _sawBlock = true;
                var m = r.sharedMaterial;
                if (m == null) continue;
                r.GetPropertyBlock(_block);
                var changed = false;
                foreach (var id in ElementLook.ColorIds(m))
                {
                    if (!_block.HasColor(id)) continue;
                    var c = _block.GetColor(id);
                    var max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    var k = max > 1f ? max : 1f;
                    if (_palette.IsMapped(c.r / k, c.g / k, c.b / k)) continue;
                    _block.SetColor(id, ElementLook.Map(c, _palette));
                    changed = true;
                }
                if (changed) r.SetPropertyBlock(_block);
            }

            if (!_sawBlock && _frames < QuietFrames && ++_frames == QuietFrames)
                _idle = GetComponentsInChildren<Animator>(true).Length == 0 // an animator may start writing later: keep checking
                    && GetComponentsInChildren<Dice>(true).Length == 0;   // the Dice writes its face glow at runtime (0.6.37/0.6.38)
        }
        catch (Exception)
        {
            _palette = null; // stop trying on this object
        }
    }
}
