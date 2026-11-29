namespace SpellBrigadeElements.Game;

using System;
using UnityEngine.InputSystem;

/// <summary>
/// Test hotkeys (config Debug.TestHotkeys). Ctrl+E infuses a spell with Earth through the game's own
/// <c>ImprovementsManager.AddSpellInfusion</c>, without the shop: first a spell with no element, else an Earth spell
/// (becomes Earth + Earth). Ctrl+Shift+E writes the game's element table to the log; Ctrl+Shift+F lists the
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
        if (!keyboard.eKey.wasPressedThisFrame) return;
        if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) Registry.Dump();
        else InfuseEarth();
    }

    private static void InfuseEarth()
    {
        var identity = PlayerAccess.Local(UnityEngine.Time.unscaledTime);
        var stats = identity?.stats;
        if (stats == null)
        {
            ModLog.Info("Ctrl+E: only works in a mission, a moment after it starts.");
            return;
        }

        var spells = stats.GetEquippedSpells();
        SpellType? target = null;
        for (var i = 0; i < spells.Count && target == null; i++)
            if (stats.GetElement(spells[i]) == ElementType.None) target = spells[i];
        for (var i = 0; i < spells.Count && target == null; i++)
            if (stats.GetElement(spells[i]) == Elements.Earth) target = spells[i];
        if (target == null)
        {
            ModLog.Info("Ctrl+E: no spell can take Earth (it needs a spell with no element, or with Earth).");
            return;
        }

        var manager = NetworkSingleton<ImprovementsManager>.Instance;
        if (manager == null) throw new InvalidOperationException("the game's ImprovementsManager is missing");
        ModLog.Step($"Ctrl+E: AddSpellInfusion({target.Value}, Earth)");
        manager.AddSpellInfusion(target.Value, Elements.Earth);
        ModLog.Info($"Ctrl+E: infused {target.Value} with Earth; it is now {Elements.Name(stats.GetElement(target.Value))}.");
    }
}
