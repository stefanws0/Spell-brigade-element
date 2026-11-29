namespace SpellBrigadeElements.Game;

using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

/// <summary>
/// A Blender-rendered animation (tools/vfx) embedded in the DLL as a gzip'd raw RGBA sprite sheet.
/// Raw pixels because the game exposes no PNG decoder to IL2CPP mods. Each frame becomes one Sprite
/// that is exactly 1 world unit wide, so callers scale the renderer to the size they want.
/// </summary>
internal sealed class Flipbook
{
    public readonly Sprite[] Frames;

    private Flipbook(Sprite[] frames) => Frames = frames;

    public int Count => Frames.Length;

    public Sprite At(float k)
    {
        var i = (int)(Mathf.Clamp01(k) * Count);
        return Frames[Math.Min(Count - 1, Math.Max(0, i))];
    }

    public static Flipbook Load(string name)
    {
        var asm = typeof(Flipbook).Assembly;
        var res = $"SpellBrigadeElements.Assets.{name}.sheet";
        using var raw = asm.GetManifestResourceStream(res) ?? throw new FileNotFoundException("embedded " + res);
        using var gz = new GZipStream(raw, CompressionMode.Decompress);
        using var ms = new MemoryStream();
        gz.CopyTo(ms);
        var data = ms.ToArray();
        if (data.Length < 14 || data[0] != 'S' || data[1] != 'B' || data[2] != 'E' || data[3] != 'F')
            throw new InvalidDataException(res + " is not a flipbook sheet");
        int fw = BitConverter.ToUInt16(data, 4), fh = BitConverter.ToUInt16(data, 6);
        int cols = BitConverter.ToUInt16(data, 8), rows = BitConverter.ToUInt16(data, 10), count = BitConverter.ToUInt16(data, 12);
        int w = fw * cols, h = fh * rows;
        if (data.Length - 14 != w * h * 4) throw new InvalidDataException($"{res}: {data.Length - 14} bytes, expected {w * h * 4}");

        var px = new byte[w * h * 4];
        Buffer.BlockCopy(data, 14, px, 0, px.Length);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.name = "SpellBrigadeElements." + name;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.LoadRawTextureData(px);
        tex.Apply(false, true);
        tex.hideFlags = HideFlags.DontUnloadUnusedAsset;

        var frames = new Sprite[count];
        for (var i = 0; i < count; i++)
        {
            int c = i % cols, r = i / cols;
            // The sheet is stored bottom row first, so frame row r (from the top) sits at y = (rows-1-r)*fh.
            var rect = new Rect(c * fw, (rows - 1 - r) * fh, fw, fh);
            var s = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), fw, 0, SpriteMeshType.FullRect);
            s.name = $"{tex.name}.{i}";
            s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            frames[i] = s;
        }
        ModLog.Info($"Visuals: loaded the '{name}' animation ({count} frames of {fw}x{fh}).");
        return new Flipbook(frames);
    }
}
