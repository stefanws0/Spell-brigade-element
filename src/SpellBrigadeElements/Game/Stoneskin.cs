namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using SpellBrigadeElements.Core;

/// <summary>
/// Stoneskin armor stacks on the local wizard: one game <c>StaticStatModifier</c> (Armor) per stack, added with
/// <c>PlayerStats.AddCharacterStatModifier</c> and taken off again with <c>RemoveCharacterStatModifier</c>.
/// A new mission makes a new stats object; the old modifiers go with it.
/// </summary>
internal static class Stoneskin
{
    private static readonly ArmorStacks Stacks = new();
    private static readonly List<StaticStatModifier> Applied = new();
    private static PlayerStats? _owner;
    private static int _logged;

    public static int Count => Stacks.Count;

    public static void AddStack(float now, EarthTuning t, bool isDouble)
    {
        var stats = Current();
        if (stats == null) return;
        Stacks.Add(now, t.StackSeconds, isDouble ? t.MaxStacksDouble : t.MaxStacks);
        Sync(stats, t);
    }

    public static void Update(float now, EarthTuning t)
    {
        var stats = Current();
        if (stats == null) return;
        if (Stacks.Expire(now) > 0 || Applied.Count != Stacks.Count) Sync(stats, t);
    }

    private static PlayerStats? Current()
    {
        var local = PlayerAccess.Local(UnityEngine.Time.unscaledTime);
        var stats = local?.stats;
        if (stats == null || _owner == null || stats.Pointer != _owner.Pointer)
        {
            // New mission or no wizard: the old stats object (and our modifiers on it) is gone.
            Applied.Clear();
            Stacks.Clear();
            _owner = stats;
        }

        return stats;
    }

    private static void Sync(PlayerStats stats, EarthTuning t)
    {
        try
        {
            while (Applied.Count > Stacks.Count)
            {
                var last = Applied[Applied.Count - 1];
                Applied.RemoveAt(Applied.Count - 1);
                ModLog.StepOnce("armor-remove", "Stoneskin: first RemoveCharacterStatModifier");
                stats.RemoveCharacterStatModifier(last);
            }

            while (Applied.Count < Stacks.Count)
            {
                var m = new StaticStatModifier();
                m.StatType = StatType.Armor;
                m.Value = t.ArmorPerStack;
                ModLog.StepOnce("armor-add", "Stoneskin: first AddCharacterStatModifier");
                stats.AddCharacterStatModifier(m);
                Applied.Add(m);
            }

            if (ModConfig.VerboseLog.Value && _logged < 8)
            {
                _logged++;
                float armor;
                try
                {
                    armor = stats.GetCharacterValue(StatType.Armor);
                }
                catch
                {
                    armor = float.NaN;
                }

                ModLog.Info(FormattableString.Invariant($"Stoneskin: {Applied.Count} stack(s), wizard Armor now {armor:0.##}."));
            }
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("stoneskin", ex, UnityEngine.Time.unscaledTime);
        }
    }
}
