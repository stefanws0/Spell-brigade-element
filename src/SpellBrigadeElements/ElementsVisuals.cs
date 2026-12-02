namespace SpellBrigadeElements;

using System;
using SpellBrigadeElements.Game;
using UnityEngine;

/// <summary>
/// Show-only Earth and Air effects for other mods (Hourglass forwards its cog hits to joining players with these, 0.6.47).
/// They play the look and nothing else: no Hitbox.Hit, no damage, no freeze, no landing thud, no Stoneskin. Use them on a
/// PC whose copy of the hit doesn't run through the game's element effect (a joining player, for a hit only the host
/// made). Safe to call from reflection: plain static methods, never throw, false when nothing was shown.
/// </summary>
public static class ElementsVisuals
{
    /// <summary>An Earth crack under the enemy that bursts after the usual delay (radius 0 = the configured burst radius).</summary>
    public static bool ShowEarth(GameObject enemy, float radius)
    {
        try
        {
            if (enemy == null || !ModConfig.EarthEnabled.Value) return false;
            return EarthBursts.ShowOnly(enemy.transform.position, radius);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("show-earth", ex, Time.unscaledTime);
            return false;
        }
    }

    /// <summary>Same, at a position.</summary>
    public static bool ShowEarthAt(Vector3 position, float radius)
    {
        try
        {
            return ModConfig.EarthEnabled.Value && EarthBursts.ShowOnly(position, radius);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("show-earth", ex, Time.unscaledTime);
            return false;
        }
    }

    /// <summary>
    /// Lifts the enemy's model into the air with the whirlwind (strength 1 = a full lift, below 1 = a smaller hop), and
    /// lands it without a thud. The enemy itself isn't frozen here: the host's real lift does that and the game syncs it.
    /// </summary>
    public static bool ShowAir(GameObject enemy, float strength)
    {
        try
        {
            if (enemy == null || !ModConfig.AirEnabled.Value) return false;
            return AirLift.ShowOnly(enemy, strength);
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("show-air", ex, Time.unscaledTime);
            return false;
        }
    }
}
