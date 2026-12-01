using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SpellBrigadeElements.Game;

/// <summary>
/// Makes brown "Earth" copies of the game's Fire sprites (element icons, spell icons, spell frames).
/// The game's textures are usually not readable, so each sprite is drawn into a RenderTexture,
/// read back, and every pixel is mapped by brightness onto an earthy brown ramp.
/// </summary>
internal static class EarthSprites
{
    private static readonly Dictionary<IntPtr, Sprite> Cache = new();
    private static readonly HashSet<IntPtr> Made = new();


    public static Sprite? Brown(Sprite? src)
    {
        if (src == null) return src;
        if (Made.Contains(src.Pointer)) return src;
        if (Cache.TryGetValue(src.Pointer, out var hit) && hit != null) return hit;
        try
        {
            var made = Make(src);
            Cache[src.Pointer] = made;
            Made.Add(made.Pointer);
            return made;
        }
        catch (Exception e)
        {
            ModLog.Warn($"Couldn't make a brown copy of sprite '{src.name}': {e.Message}");
            Cache[src.Pointer] = src;
            return src;
        }
    }

    private static Sprite Make(Sprite src)
    {
        var tex = src.texture;
        var r = src.textureRect;
        int w = Mathf.Max(1, Mathf.RoundToInt(r.width));
        int h = Mathf.Max(1, Mathf.RoundToInt(r.height));

        var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var prev = RenderTexture.active;
        var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
        try
        {
            var scale = new Vector2(r.width / tex.width, r.height / tex.height);
            var offset = new Vector2(r.x / tex.width, r.y / tex.height);
            Graphics.Blit(tex, rt, scale, offset);
            RenderTexture.active = rt;
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }

        var px = copy.GetPixels32();
        int n = px.Length;
        Dump(src.name + "_src", w, h, px);
        for (int i = 0; i < n; i++)
        {
            var c = px[i];
            if (c.a == 0) continue;
            var (nr, ng, nb) = SpellBrigadeElements.Core.EarthTint.Apply(c.r, c.g, c.b);
            px[i] = new Color32(nr, ng, nb, c.a);
        }
        copy.SetPixels32(px);
        Dump(src.name + "_earth", w, h, px);
        copy.wrapMode = TextureWrapMode.Clamp;
        copy.filterMode = tex.filterMode;
        copy.Apply(false, false);
        copy.hideFlags = HideFlags.DontUnloadUnusedAsset;

        var pivot = new Vector2(src.pivot.x / r.width, src.pivot.y / r.height);
        var sprite = Sprite.Create(copy, new Rect(0, 0, w, h), pivot, src.pixelsPerUnit, 0, SpriteMeshType.FullRect, src.border);
        sprite.name = src.name + "_Earth";
        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        if (ModConfig.VerboseLog.Value) ModLog.Info($"Made brown Earth copy of sprite '{src.name}' ({w}x{h}).");
        return sprite;
    }

    private static void Dump(string name, int w, int h, Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Color32> px)
    {
        if (!ModConfig.DumpSprites.Value) return;
        try
        {
            var n = px.Length;
            var bytes = new byte[n * 4];
            long a = 0, rgb = 0;
            int opaque = 0;
            for (var i = 0; i < n; i++)
            {
                var c = px[i];
                bytes[i * 4] = c.r; bytes[i * 4 + 1] = c.g; bytes[i * 4 + 2] = c.b; bytes[i * 4 + 3] = c.a;
                a += c.a;
                rgb += c.r + c.g + c.b;
                if (c.a > 250) opaque++;
            }
            var dir = System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "SpellBrigadeElements-debug");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), SpellBrigadeElements.Core.PngWriter.Encode(w, h, bytes));
            ModLog.Info($"Sprite dump '{name}': mean alpha {a / (float)n:0}, mean rgb {rgb / (3f * n):0}, opaque {100f * opaque / n:0}%.");
        }
        catch (Exception e)
        {
            ModLog.Warn($"Sprite dump '{name}' failed: {e.Message}");
        }
    }

    // ---- spell frames ----
    // Each spell slot has its own SpellFrameVisualizer; for an Earth spell it shows the Fire frame (stand-in).
    // Its images (icon, rings, glows) keep the game's own Fire sprites and are tinted brown through Image.color,
    // which is exactly how UI Default multiplies colour: no texture copies, so nothing can lose alpha or contrast.
    // The tint is re-applied every frame (the game animates some alphas) and removed the next time the same
    // visualizer shows anything else.
    // Fire art is saturated orange, and a multiply can't desaturate it (it came out dark orange). So each Fire
    // sprite is swapped for the game's own neutral twin (same name without "_fire", pale yellow-white) and that is
    // tinted brown. If no twin exists, the Fire sprite is kept and tinted.
    private static readonly Color Tint = new(0.72f, 0.50f, 0.32f, 1f);
    // Air (0.6.23): its frame borrows Lightning's (blue) and stayed blue in the HUD. Same trick with a sage tint.
    public static readonly Color AirTint = new(0.62f, 0.75f, 0.54f, 1f);
    // The slot's outer ring is Slot_BackgroundGlow_Image (sprite ui_spell_slot_glow_single/double_infusion), a white
    // sprite the game colours per element through Image.color (Fire gold, Lightning blue; logged in round 39). It is
    // set to these colours outright, not multiplied.
    public static readonly Color EarthRim = new(0.80f, 0.52f, 0.22f, 1f);
    public static readonly Color AirRim = new(0.66f, 0.86f, 0.52f, 1f);
    private static readonly Dictionary<IntPtr, List<(Image img, Color orig, Color want)>> Fixed = new();
    private static readonly Dictionary<IntPtr, (Color tint, List<(Image img, Color orig, Sprite? origSprite)> list)> Tinted = new();
    private static Dictionary<string, Sprite>? _neutral;

    private static Sprite? Neutral(string fireName, string keyword = "fire")
    {
        if (_neutral == null)
        {
            _neutral = new Dictionary<string, Sprite>();
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<Sprite>()))
            {
                if (o == null) continue;
                var n = o.name;
                if (string.IsNullOrEmpty(n) || n.IndexOf("_fire", StringComparison.OrdinalIgnoreCase) >= 0 || _neutral.ContainsKey(n)) continue;
                var sp = o.TryCast<Sprite>();
                if (sp != null) _neutral[n] = sp;
            }
        }
        var i = fireName.IndexOf("_" + keyword, StringComparison.OrdinalIgnoreCase);
        if (i < 0) return null;
        var plain = fireName.Remove(i, keyword.Length + 1);
        return _neutral.TryGetValue(plain, out var s) && s != null ? s : null;
    }

    private static Sprite? Plain(string name)
    {
        Neutral("_fire");
        return _neutral != null && _neutral.TryGetValue(name, out var s) && s != null ? s : null;
    }

    public static void Restore(SpellFrameVisualizer vis)
    {
        if (Fixed.TryGetValue(vis.Pointer, out var rims))
        {
            foreach (var (img, orig, _) in rims)
                if (img != null) img.color = new Color(orig.r, orig.g, orig.b, img.color.a);
            Fixed.Remove(vis.Pointer);
        }
        if (!Tinted.TryGetValue(vis.Pointer, out var entry)) return;
        var list = entry.list;
        foreach (var (img, orig, origSprite) in list)
        {
            if (img == null) continue;
            if (origSprite != null) img.sprite = origSprite;
            img.color = new Color(orig.r, orig.g, orig.b, img.color.a);
        }
        Tinted.Remove(vis.Pointer);
    }

    public static void Paint(SpellFrameVisualizer vis) => Paint(vis, Tint, new[] { "fire" }, "Earth", EarthRim);

    /// <summary>Tints the frame's element art (sprites whose name has one of the keywords) with the given colour.</summary>
    public static void Paint(SpellFrameVisualizer vis, Color tint, string[] keywords, string label, Color rim)
    {
        var frame = vis.GetCurrent();
        if (frame == null) return;
        var list = new List<(Image, Color, Sprite?)>();
        var rims = new List<(Image, Color, Color)>();
        var swapped = 0;
        foreach (var img in frame.GetComponentsInChildren<Image>(true))
        {
            if (img == null || img.sprite == null) continue;
            var spriteName = img.sprite.name ?? "";
            if (spriteName.StartsWith("ui_spell_slot_glow_single_infusion", StringComparison.OrdinalIgnoreCase) ||
                spriteName.StartsWith("ui_spell_slot_glow_double_infusion", StringComparison.OrdinalIgnoreCase))
            {
                var o = img.color;
                rims.Add((img, o, rim));
                img.color = new Color(rim.r, rim.g, rim.b, o.a);
                continue;
            }
            if (_paintLogs < 4 && ModConfig.VerboseLog.Value)
            {
                var mat = img.material;
                ModLog.Info($"Frame image '{img.gameObject.name}': sprite '{spriteName}', type {img.type}, material '{(mat == null ? "-" : mat.name)}' / shader '{(mat == null || mat.shader == null ? "-" : mat.shader.name)}', colour {img.color}.");
            }
            // Only the Fire-coloured art is tinted; shared parts (dark slot, cooldown orb, level badge, background glow) stay.
            string? keyword = null;
            foreach (var k in keywords)
                if (spriteName.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { keyword = k; break; }
            if (keyword == null) continue;
            var disc = spriteName.StartsWith("ui_spell_slot_" + keyword, StringComparison.OrdinalIgnoreCase);
            // The slot disc (dark middle, coloured rim). Earth keeps Fire's orange rim; Air's rim stayed Lightning blue
            // in round 33, so Air swaps it for the game's plain disc (ui_spell_slot_default) and tints that.
            if (disc && label == "Earth") continue;
            var c = img.color;
            var neutral = disc ? Plain("ui_spell_slot_default") : Neutral(spriteName, keyword);
            if (disc && neutral == null) continue;
            Sprite? before = null;
            if (neutral != null)
            {
                before = img.sprite;
                img.sprite = neutral;
                swapped++;
            }
            list.Add((img, c, before));
            img.color = new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a);
        }
        if (list.Count > 0) Tinted[vis.Pointer] = (tint, list);
        if (rims.Count > 0) Fixed[vis.Pointer] = rims;
        if (label != "Earth" && _airLogs++ < 2)
            ModLog.Info($"Painted {label} frame: {list.Count} image(s) tinted, {swapped} on the neutral art, {rims.Count} ring(s) recoloured.");
        if (_paintLogs < 4 && ModConfig.VerboseLog.Value)
            ModLog.Info($"Painted {label} frame '{Path(vis.transform)}': {list.Count} image(s) tinted, {swapped} on the neutral art. Colour space {QualitySettings.activeColorSpace}.");
        _paintLogs++;
    }

    /// <summary>Every frame: keep the tint on (the game rewrites some colours, e.g. glow alpha pulses).</summary>
    public static void Tick()
    {
        foreach (var rims in Fixed.Values)
            foreach (var (img, _, want) in rims)
            {
                if (img == null) continue;
                var c = img.color;
                if (Math.Abs(c.r - want.r) > 0.01f || Math.Abs(c.g - want.g) > 0.01f || Math.Abs(c.b - want.b) > 0.01f)
                    img.color = new Color(want.r, want.g, want.b, c.a);
            }
        if (Tinted.Count == 0) return;
        foreach (var (tint, list) in Tinted.Values)
            foreach (var (img, orig, _) in list)
            {
                if (img == null) continue;
                var c = img.color;
                var want = new Color(orig.r * tint.r, orig.g * tint.g, orig.b * tint.b, c.a);
                if (Math.Abs(c.r - want.r) > 0.01f || Math.Abs(c.g - want.g) > 0.01f || Math.Abs(c.b - want.b) > 0.01f)
                    img.color = want;
            }
    }

    private static int _paintLogs;
    private static int _airLogs;

    private static string Path(Transform t)
    {
        var p = t.name;
        for (var x = t.parent; x != null; x = x.parent) p = x.name + "/" + p;
        return p;
    }

    public static void Clear()
    {
        foreach (var s in Cache.Values)
            if (s != null && Made.Contains(s.Pointer)) Object.Destroy(s);
        Cache.Clear();
        Made.Clear();
        Tinted.Clear();
        Fixed.Clear();
    }
}
