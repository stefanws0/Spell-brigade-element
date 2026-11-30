namespace SpellBrigadeElements.Game;

using System;
using System.Text;
using SpellBrigadeElements.Core;
using ElementList = Il2CppSystem.Collections.Generic.List<ElementType>;

/// <summary>
/// Teaches the game's <c>ElementCombiner</c> tables what Earth is made of: [Earth] = Earth and [Earth, Earth] =
/// Earth + Earth, in the same shape as the game's own entries. Code that asks "is this spell infused with X?" reads
/// these tables. Earth is NOT added to CoreElements in phase 1: random-infusion effects would roll it and look for
/// pairs that don't exist yet.
/// </summary>
internal static class Registry
{
    private static bool _done;

    public static void Register()
    {
        if (_done || !ModConfig.AnyEnabled) return;
        _done = true;
        try
        {
            ModLog.Step("Registry: reading ElementCombiner.Combinations");
            var table = ElementCombiner.Combinations;
            if (table == null)
            {
                ModLog.Warn("Registry: the game's element table is missing; Earth isn't registered there.");
                return;
            }

            var singles = 0;
            foreach (var kv in table)
                if (kv.Key != null && kv.Key.Count == 1) singles++;

            if (ModConfig.EarthEnabled.Value)
            {
                if (singles > 0) Add(table, Elements.Earth, Elements.Earth);
                Add(table, Elements.EarthDouble, Elements.Earth, Elements.Earth);
            }

            if (ModConfig.AirEnabled.Value)
            {
                if (singles > 0) Add(table, Elements.Wind, Elements.Wind);
                Add(table, Elements.WindDouble, Elements.Wind, Elements.Wind);
            }

            if (ModConfig.Combos.Value)
            {
                // [Earth, Fire] = Magma, in the order the shop card shows it ("Earth + Fire"); the game's own pairs list
                // their two parts the same way. Code that asks "does this spell have Fire?" then finds Fire in Magma.
                foreach (var v in NewElements.VanillaSingles)
                {
                    if (ModConfig.EarthEnabled.Value) Add(table, (ElementType)NewElements.PairOf(NewElements.Earth, v)!.Value, Elements.Earth, (ElementType)v);
                    if (ModConfig.AirEnabled.Value) Add(table, (ElementType)NewElements.PairOf(NewElements.Wind, v)!.Value, Elements.Wind, (ElementType)v);
                }
                if (ModConfig.EarthEnabled.Value && ModConfig.AirEnabled.Value)
                    Add(table, (ElementType)NewElements.EarthWind, Elements.Earth, Elements.Wind);
            }

            ModLog.Info($"Registry: new elements added to the game's element table ({table.Count} entries, {singles} single-element ones).");
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Registry: could not register Earth ({ex.GetType().Name}: {ex.Message}).");
        }
    }

    private static void Add(Il2CppSystem.Collections.Generic.Dictionary<ElementList, ElementType> table, ElementType result, params ElementType[] parts)
    {
        foreach (var kv in table)
            if (kv.Value == result) return;
        var key = new ElementList();
        foreach (var p in parts) key.Add(p);
        table.Add(key, result);
    }

    /// <summary>Ctrl+Shift+E: the whole table in the log, for checking the game's own format.</summary>
    public static void Dump()
    {
        var table = ElementCombiner.Combinations;
        var core = ElementCombiner.CoreElements;
        var sb = new StringBuilder("Element table:");
        if (core != null)
        {
            sb.Append("\n  core:");
            foreach (var e in core) sb.Append(' ').Append(Elements.Name(e));
        }

        if (table != null)
        {
            foreach (var kv in table)
            {
                sb.Append("\n  [");
                if (kv.Key != null)
                    for (var i = 0; i < kv.Key.Count; i++)
                        sb.Append(i > 0 ? ", " : "").Append(Elements.Name(kv.Key[i]));
                sb.Append("] = ").Append(Elements.Name(kv.Value));
            }
        }

        ModLog.Info(sb.ToString());
    }
}
