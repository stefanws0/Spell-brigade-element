namespace SpellBrigadeElements.Game;

using System;
using UnityEngine.InputSystem;

/// <summary>
/// Test hotkeys (config Debug.TestHotkeys). Ctrl+E infuses a spell with Earth (Ctrl+Q: Air, the same way). When no
/// spell is free, a spell holding the other new element is switched over (Earth to Air or back), so a one-spell run
/// can test both through the game's own
/// <c>ImprovementsManager.AddSpellInfusion</c>, without the shop: first a spell with no element, else an Earth spell
/// (becomes Earth + Earth), else (with combos) a spell with a game element (becomes a pair, e.g. Magma). Ctrl+Shift+E writes the game's element table to the log; Ctrl+Shift+F lists the
/// game's loaded particle and VFX effects (looking for stone/rock effects Earth could reuse).
/// </summary>
internal static class TestHotkeys
{
    public static void Update()
    {
        if (!ModConfig.TestHotkeys.Value) return;
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (!keyboard.leftCtrlKey.isPressed && !keyboard.rightCtrlKey.isPressed) return;
        if (keyboard.fKey.wasPressedThisFrame && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed))
        {
            EffectsDump.Run();
            return;
        }
        if (keyboard.qKey.wasPressedThisFrame)
        {
            if (ModConfig.AirEnabled.Value) Infuse(Elements.Wind);
            return;
        }

        if (!keyboard.eKey.wasPressedThisFrame) return;
        if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) Registry.Dump();
        else if (ModConfig.EarthEnabled.Value) Infuse(Elements.Earth);
    }

    /// <summary>True only while a hotkey switches a spell from one new element to another (read by the combine hook).</summary>
    public static bool Switching { get; private set; }

    private static void Infuse(ElementType element)
    {
        var label = Elements.DisplayName(element);
        var key = element == Elements.Wind ? "Ctrl+Q" : "Ctrl+E";
        var identity = PlayerAccess.Local(UnityEngine.Time.unscaledTime);
        var stats = identity?.stats;
        if (stats == null)
        {
            ModLog.Info($"{key}: only works in a mission, a moment after it starts.");
            return;
        }

        var spells = stats.GetEquippedSpells();
        SpellType? target = null;
        for (var i = 0; i < spells.Count && target == null; i++)
            if (stats.GetElement(spells[i]) == ElementType.None) target = spells[i];
        for (var i = 0; i < spells.Count && target == null; i++)
            if (stats.GetElement(spells[i]) == element) target = spells[i];
        // with combos: a spell with one of the game's elements becomes a pair (Fire + Earth = Magma)
        for (var i = 0; i < spells.Count && target == null && ModConfig.Combos.Value; i++)
            if (Core.NewElements.IsVanillaSingle((int)stats.GetElement(spells[i]))) target = spells[i];
        var switching = false;
        for (var i = 0; i < spells.Count && target == null; i++)
        {
            var current = stats.GetElement(spells[i]);
            if ((current == Elements.Earth || current == Elements.Wind) && current != element)
            {
                target = spells[i];
                switching = true;
            }
        }

        if (target == null)
        {
            ModLog.Info($"{key}: no spell can take {label} (it needs a spell with no element, or with {label}).");
            return;
        }

        var manager = NetworkSingleton<ImprovementsManager>.Instance;
        if (manager == null) throw new InvalidOperationException("the game's ImprovementsManager is missing");
        ModLog.Step($"{key}: AddSpellInfusion({target.Value}, {label})");
        Switching = switching;
        try
        {
            manager.AddSpellInfusion(target.Value, element);
        }
        finally
        {
            Switching = false;
        }

        ModLog.Info($"{key}: infused {target.Value} with {label}; it is now {Elements.DisplayName(stats.GetElement(target.Value))}.");
    }
}
