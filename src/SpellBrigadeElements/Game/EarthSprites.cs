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

    // Brightness ramp: deep soil -> ochre -> sand.
    private static readonly Color Dark = new(0.16f, 0.10f, 0.05f);
    private static readonly Color Mid = new(0.58f, 0.38f, 0.18f);
    private static readonly Color Light = new(0.96f, 0.84f, 0.62f);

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
        for (int i = 0; i < n; i++)
        {
            var c = px[i];
            if (c.a == 0) continue;
            // Perceived brightness, nudged up a little because Fire art is mostly mid-dark reds.
            float l = (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
            l = Mathf.Clamp01(l * 1.15f);
            var o = l < 0.5f ? Color.Lerp(Dark, Mid, l * 2f) : Color.Lerp(Mid, Light, (l - 0.5f) * 2f);
            px[i] = new Color32((byte)(o.r * 255), (byte)(o.g * 255), (byte)(o.b * 255), c.a);
        }
        copy.SetPixels32(px);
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

    // ---- spell frames ----
    // Each spell slot has its own SpellFrameVisualizer; for an Earth spell it shows the Fire frame
    // (stand-in) and we swap that frame's images to brown copies. Swaps are undone the next time
    // the same visualizer shows anything, so Fire spells keep their real look.
    private static readonly Dictionary<IntPtr, List<(Image img, Sprite orig)>> Swaps = new();

    public static void Restore(SpellFrameVisualizer vis)
    {
        if (!Swaps.TryGetValue(vis.Pointer, out var list)) return;
        foreach (var (img, orig) in list)
            if (img != null) img.sprite = orig;
        Swaps.Remove(vis.Pointer);
    }

    public static void Paint(SpellFrameVisualizer vis)
    {
        var frame = vis.GetCurrent();
        if (frame == null) return;
        var list = new List<(Image, Sprite)>();
        var icon = frame.spellIcon;
        foreach (var img in frame.GetComponentsInChildren<Image>(true))
        {
            if (img == null || img.sprite == null) continue;
            if (icon != null && img.Pointer == icon.Pointer) continue; // icon comes brown from GetIcon
            var brown = Brown(img.sprite);
            if (brown == null || brown.Pointer == img.sprite.Pointer) continue;
            list.Add((img, img.sprite));
            img.sprite = brown;
        }
        if (list.Count > 0) Swaps[vis.Pointer] = list;
    }

    public static void Clear()
    {
        foreach (var s in Cache.Values)
            if (s != null && Made.Contains(s.Pointer)) Object.Destroy(s);
        Cache.Clear();
        Made.Clear();
        Swaps.Clear();
    }
}
