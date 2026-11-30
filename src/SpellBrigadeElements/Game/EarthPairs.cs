namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using SpellBrigadeElements.Core;
using UnityEngine;

/// <summary>
/// The Earth pairs' twists on a burst (<see cref="EarthBursts"/> calls in). The pair's game element (Fire's burn,
/// Lightning's chain, ...) runs on the hit itself through the game's own code; these add the Earth side:
/// Magma cashes in a burn, Shatter hits chilled/frozen enemies harder, Dark Quake corrupts, Sinkhole leaves acid mud.
/// Fault Charge's extra cracks are made in <see cref="EarthBursts"/>.
/// </summary>
internal static class EarthPairs
{
    private sealed class Mud
    {
        public Vector3 Center;
        public float Radius;
        public float Until;
        public float NextTick;
    }

    private static readonly List<Mud> Muds = new();
    private static float _acidSeconds = -1f, _acidCut = -1f;
    private static int _logs;

    public static ElementEffectHandlers? Handlers(Enemy enemy)
    {
        try
        {
            return enemy == null ? null : enemy.GetComponentInChildren<ElementEffectHandlers>();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Dark Quake: bursts leave enemies that already fight for the players alone.</summary>
    public static bool IsCorrupted(Enemy enemy)
    {
        try
        {
            var dark = Handlers(enemy)?.darkEffectHandler;
            return dark != null && dark.IsCorrupted();
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Changes one burst hit for the crack's pair: its damage, and the element it carries (Dark Quake hits as Dark so
    /// the game corrupts). Called just before the hit lands.
    /// </summary>
    public static void OnBurstHit(int pair, Enemy? enemy, PlayerSpellDamageInfo info, EarthTuning t)
    {
        if (pair == 0 || enemy == null) return;
        switch (pair)
        {
            case NewElements.EarthFire:
                Magma(enemy, info, t);
                break;
            case NewElements.EarthIce:
                Shatter(enemy, info, t);
                break;
            case NewElements.EarthDark:
                info.Element = ElementType.Dark;
                break;
        }
    }

    private static void Magma(Enemy enemy, PlayerSpellDamageInfo info, EarthTuning t)
    {
        var fire = Handlers(enemy)?.fireEffectHandler;
        if (fire == null) return;
        var ticks = fire.numberOfTicks;
        var perTick = fire.damagePerTick;
        if (ticks <= 0 || perTick <= 0f) return;
        var bonus = ticks * perTick * t.MagmaBurnShare;
        info.Damage += bonus;
        fire.StopBurning();
        Log(FormattableString.Invariant($"Magma: burst cashed in {ticks} burn tick(s) of {perTick:0.#} = +{bonus:0.#} damage and put the fire out."));
    }

    private static void Shatter(Enemy enemy, PlayerSpellDamageInfo info, EarthTuning t)
    {
        var ice = Handlers(enemy)?.iceEffectHandler;
        if (ice == null) return;
        var freeze = ice.freezeStateHandler;
        // Air keeps lifted enemies still with a freeze stack too; only the Ice freeze counts (and is ended) here.
        var frozen = freeze != null && freeze.IsFrozen && ice.endFreezeTime > Time.time;
        if (frozen)
        {
            info.Damage *= t.ShatterFrozen;
            ice.StopFreeze();
            Log(FormattableString.Invariant($"Shatter: frozen enemy, burst x{t.ShatterFrozen:0.##}, freeze broken."));
        }
        else if (ice.isSlowedDown)
        {
            info.Damage *= t.ShatterChilled;
            Log(FormattableString.Invariant($"Shatter: chilled enemy, burst x{t.ShatterChilled:0.##}."));
        }
    }

    /// <summary>Sinkhole: acid mud where a burst went off.</summary>
    public static void AddMud(Vector3 center, float radius, float now, EarthTuning t)
    {
        if (t.SinkholeSeconds <= 0f) return;
        if (Muds.Count >= 30) Muds.RemoveAt(0);
        Muds.Add(new Mud { Center = center, Radius = radius, Until = now + t.SinkholeSeconds, NextTick = now });
    }

    public static void Update(float now)
    {
        if (Muds.Count == 0) return;
        Muds.RemoveAll(m => now >= m.Until);
        if (Muds.Count == 0) return;
        var enemies = Enemy.AllEnemies;
        if (enemies == null) return;
        ReadAcid();
        foreach (var m in Muds)
        {
            if (now < m.NextTick) continue;
            m.NextTick = now + 0.5f;
            var r2 = m.Radius * m.Radius;
            for (var i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e == null) continue;
                var p = e.transform.position;
                var dx = p.x - m.Center.x;
                var dz = p.z - m.Center.z;
                if (dx * dx + dz * dz > r2) continue;
                var acid = Handlers(e)?.acidEffectHandler;
                if (acid == null) continue;
                // the game's own acid: lowered resistances, its own green look on the enemy
                acid.Poison(Math.Min(_acidSeconds, 1f), _acidCut);
            }
        }
    }

    public static void Clear() => Muds.Clear();

    /// <summary>The game's acid numbers (how much resistance acid takes away), read once from its effect settings.</summary>
    private static void ReadAcid()
    {
        if (_acidCut >= 0f) return;
        _acidSeconds = 1f;
        _acidCut = 0.25f;
        try
        {
            var found = Resources.FindObjectsOfTypeAll(Il2CppType.Of<ElementEffectConfiguration>());
            if (found != null && found.Length > 0)
            {
                var cfg = found[0].TryCast<ElementEffectConfiguration>()?.AcidEffectConfiguration;
                if (cfg != null)
                {
                    _acidCut = cfg.ResistanceReduction;
                    _acidSeconds = cfg.AcidDuration > 0f ? cfg.AcidDuration : 1f;
                }
            }
            ModLog.Info(FormattableString.Invariant($"Sinkhole: acid mud uses the game's acid ({_acidCut:0.##} resistance cut)."));
        }
        catch (Exception ex)
        {
            ModLog.Warn($"Sinkhole: couldn't read the game's acid settings ({ex.GetType().Name}); using a 0.25 resistance cut.");
        }
    }

    private static void Log(string text)
    {
        if (ModConfig.VerboseLog.Value && _logs++ < 12) ModLog.Info(text);
    }
}
