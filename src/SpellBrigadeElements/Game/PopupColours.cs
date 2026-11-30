using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SpellBrigadeElements.Game;

/// <summary>
/// Air damage numbers come out of Lightning's popup pool (blue). Each Air popup gets a sage copy of its font material
/// and a sage text colour; when the pool hands the same popup out for anything else, its own look is put back.
/// </summary>
internal static class PopupColours
{
    private static readonly Color AirText = new(0.80f, 0.92f, 0.70f, 1f);
    private static readonly Dictionary<IntPtr, (Color color, Material? material, bool gradient)> Original = new();
    private static readonly Dictionary<IntPtr, Material> SageCopies = new();
    private static int _logged;

    public static void Apply(IDamagePopup? popup, bool air)
    {
        if (popup == null) return;
        var simple = popup.TryCast<SimpleDamagePopup>();
        var text = simple?.damageText;
        if (text == null) return;
        var key = text.Pointer;
        if (!Original.TryGetValue(key, out var orig))
        {
            if (!air) return; // never touched: nothing to put back
            orig = (text.color, text.fontSharedMaterial, text.enableVertexGradient);
            Original[key] = orig;
        }

        if (air)
        {
            if (orig.material != null) text.fontSharedMaterial = SageCopy(orig.material);
            text.enableVertexGradient = false;
            text.color = new Color(AirText.r, AirText.g, AirText.b, orig.color.a);
            if (_logged++ == 0) ModLog.Info($"Air damage numbers: painted sage (font material '{orig.material?.name}', was colour {orig.color}).");
        }
        else
        {
            if (orig.material != null) text.fontSharedMaterial = orig.material;
            text.enableVertexGradient = orig.gradient;
            text.color = orig.color;
        }
    }

    private static Material SageCopy(Material src)
    {
        if (SageCopies.TryGetValue(src.Pointer, out var hit) && hit != null) return hit;
        var copy = new Material(src) { name = src.name + "_Air" };
        var palette = ElementLook.PaletteFor(Elements.Wind);
        if (palette != null)
            foreach (var id in ElementLook.ColorIds(copy))
                copy.SetColor(id, ElementLook.Map(copy.GetColor(id), palette));
        copy.hideFlags = HideFlags.DontUnloadUnusedAsset;
        SageCopies[src.Pointer] = copy;
        return copy;
    }
}
