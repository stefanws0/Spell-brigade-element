namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using SpellBrigadeElements.Core;
using UnityEngine;

/// <summary>
/// The Air pairs' twists on Updraft (<see cref="AirLift"/> calls in). The pair's game element (burn, chain, acid,
/// chill, corruption) runs on the hit itself through the game's own code; these add the Air side:
/// Thermal (Fire): burning enemies fly twice as high and their landing spreads burn.
/// Lightning Rod (Lightning): hitting an enemy that's already up strikes it again with the game's double strike.
/// Acid Rain (Acid): the landing spreads acid and leaves an acid puddle.
/// Hailstone (Ice): chilled enemies freeze mid-air a bit longer and land harder, chilling around them.
/// Drop Zone (Dark): corrupted enemies land twice as hard on their old allies and never on the players' side.
/// </summary>
internal static class AirPairs
{
    private sealed class Strike
    {
        public Enemy Enemy = null!;
        public float Damage;
        public ulong Owner;
        public SpellType Spell;
    }

    private static readonly List<Strike> Strikes = new();
    private static int _logs;

    public static bool IsBurning(Enemy? enemy)
    {
        try
        {
            var fire = enemy == null ? null : EarthPairs.Handlers(enemy)?.fireEffectHandler;
            return fire != null && fire.numberOfTicks > 0;
        }
        catch
        {
            return false;
        }
    }

    public static bool IsChilled(Enemy? enemy)
    {
        try
        {
            var ice = enemy == null ? null : EarthPairs.Handlers(enemy)?.iceEffectHandler;
            return ice != null && (ice.isSlowedDown || ice.endFreezeTime > Time.time);
        }
        catch
        {
            return false;
        }
    }

    public static bool IsCorrupted(Enemy? enemy) => enemy != null && EarthPairs.IsCorrupted(enemy);

    /// <summary>
    /// Changes a fresh lift for the pair: higher/longer airtime and a harder landing when the enemy is burning,
    /// chilled or corrupted. Returns true when the twist fired (the landing then carries the pair's element).
    /// </summary>
    public static bool OnLift<T>(int pair, Enemy? enemy, Airborne<T>.State s, AirTuning t)
    {
        switch (pair)
        {
            case NewElements.WindFire when IsBurning(enemy):
            {
                var span = s.LandAt - s.ArcStart;
                s.Peak *= t.ThermalHeight;
                s.LandAt = s.ArcStart + span * t.ThermalAirtime;
                Log("Thermal: burning enemy thrown higher; its landing spreads burn.");
                return true;
            }
            case NewElements.WindIce when IsChilled(enemy):
                s.LandAt += t.HailExtraSeconds;
                s.LandingDamage *= t.HailThudFactor;
                Log("Hailstone: chilled enemy frozen mid-air; it lands as hail.");
                return true;
            case NewElements.WindDark when IsCorrupted(enemy):
                s.LandingDamage *= t.DropZoneThudFactor;
                Log("Drop Zone: corrupted enemy dropped on its old allies.");
                return true;
            case NewElements.WindAcid:
                return true;
        }

        return false;
    }

    /// <summary>The element a landing hit carries for the pair, so the game's own burn/acid/chill spreads with it.</summary>
    public static ElementType LandingElement(int pair, bool twist)
    {
        if (!twist) return ElementType.None;
        return pair switch
        {
            NewElements.WindFire => ElementType.Fire,
            NewElements.WindAcid => ElementType.Acid,
            NewElements.WindIce => ElementType.Ice,
            _ => ElementType.None,
        };
    }

    /// <summary>Drop Zone: landings never hit enemies that fight for the players.</summary>
    public static bool SkipTarget(int pair, Enemy e) => pair == NewElements.WindDark && IsCorrupted(e);

    /// <summary>Acid Rain: a puddle of the game's acid where the enemy landed (the Sinkhole mud, reused).</summary>
    public static void OnLanding(int pair, bool twist, Vector3 center, float radius, float now, AirTuning t)
    {
        if (pair != NewElements.WindAcid || !twist || t.AcidRainSeconds <= 0f) return;
        EarthPairs.AddMud(center, radius, now, new EarthTuning { SinkholeSeconds = t.AcidRainSeconds });
        Log("Acid Rain: acid puddle where the enemy landed.");
    }

    /// <summary>Lightning Rod: queue the game's double strike on an airborne enemy (run next frame, outside the hit).</summary>
    public static void QueueRod(Enemy? enemy, float damage, ulong owner, SpellType spell, AirTuning t)
    {
        if (enemy == null || t.RodStrikeDamage <= 0f || damage <= 0f || Strikes.Count >= 30) return;
        Strikes.Add(new Strike { Enemy = enemy, Damage = damage * t.RodStrikeDamage, Owner = owner, Spell = spell });
    }

    public static void Update()
    {
        if (Strikes.Count == 0) return;
        var list = Strikes.ToArray();
        Strikes.Clear();
        var local = PlayerAccess.Local(Time.unscaledTime);
        var stats = local?.stats;
        if (local == null || stats == null) return;
        foreach (var s in list)
        {
            try
            {
                if (s.Enemy == null || s.Enemy.WasCollected || s.Owner != local.OwnerClientId) continue;
                var health = s.Enemy.hitbox == null ? null : s.Enemy.hitbox.HealthContainer;
                if (health == null || health.CurrentHealth <= 0f) continue;
                var lightning = EarthPairs.Handlers(s.Enemy)?.lightningEffectHandler;
                if (lightning == null) continue;
                var info = new PlayerSpellDamageInfo(s.Owner, s.Spell, new IPlayerStats(stats.Pointer));
                info.Damage = s.Damage;
                info.Element = ElementType.Lightning;
                info.CriticalChance = 0f;
                lightning.SpawnLightningDoubleStrike(s.Damage, info);
                Log(FormattableString.Invariant($"Lightning Rod: double strike for {s.Damage:0.#} on an airborne enemy."));
            }
            catch (Exception ex)
            {
                ModLog.ErrorThrottled("air:rod", ex, Time.unscaledTime);
            }
        }
    }

    public static void Clear() => Strikes.Clear();

    private static void Log(string text)
    {
        if (ModConfig.VerboseLog.Value && _logs++ < 12) ModLog.Info(text);
    }
}
