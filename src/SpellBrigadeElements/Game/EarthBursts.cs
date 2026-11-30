namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using SpellBrigadeElements.Core;
using UnityEngine;

/// <summary>
/// Aftershock: an Earth hit (seen in <see cref="Hooks"/>) leaves a crack under the enemy; after the delay it bursts
/// and hits every enemy in the radius through the game's own <c>Hitbox.Hit</c> (popups, crits, resistances). Each
/// burst that hits at least one enemy gives the caster a Stoneskin stack. Burst hits carry no element, so they never
/// make new cracks. Only hits from the local player are handled, on this PC.
/// </summary>
internal static class EarthBursts
{
    private sealed class Info
    {
        public ulong Owner;
        public SpellType Spell;
        public Visuals.Decal? Decal;
    }

    private static readonly CrackSchedule<Info> Schedule = new();
    private static EarthTuning _tuning = new();
    private static float _nextTuning;
    private static int _loggedCracks;
    private static int _loggedBursts;
    private static int _errors;
    private static bool _bursting;
    public static bool Bursting => _bursting;
    private static int _blockedInBurst;

    /// <summary>Called from the damage hook. Must never throw.</summary>
    public static void OnEarthHit(float damage, DamageInfo info, HealthContainer target, bool isDouble)
    {
        try
        {
            // A burst's own hit (and anything the game sets off from it) must never make a new crack: that was the
            // snowball where one Earth hit ended up setting off everything on screen.
            if (_bursting)
            {
                if (_blockedInBurst++ < 3) ModLog.Info("Earth: an Earth hit came in during a burst; no new crack (no chain reactions).");
                return;
            }
            var player = info.TryCast<PlayerSpellDamageInfo>();
            if (player == null || target == null) return;
            var local = PlayerAccess.Local(Time.unscaledTime);
            if (local == null || player.OwnerClientId != local.OwnerClientId) return;
            var pos = target.transform.position;
            var now = Time.time;
            var crack = Schedule.TryAdd(target.Pointer.ToInt64(), pos.x, pos.z, damage, isDouble, now, _tuning,
                new Info { Owner = player.OwnerClientId, Spell = player.Spell });
            if (crack == null) return;
            crack.Payload.Decal = Visuals.StartCrack(new Vector3(pos.x, pos.y, pos.z), _tuning.BurstRadius, _tuning.CrackDelay);
            if (ModConfig.VerboseLog.Value && _loggedCracks < 5)
            {
                _loggedCracks++;
                ModLog.Info(FormattableString.Invariant(
                    $"Earth: crack on '{target.gameObject.name}' from a {damage:0.#} hit ({(isDouble ? "Earth + Earth" : "Earth")}, {player.Spell}); bursts for {crack.Damage:0.#} in {_tuning.CrackDelay:0.##} s."));
            }
        }
        catch (Exception ex)
        {
            Fail("making a crack", ex);
        }
    }

    public static void Update(float now)
    {
        if (now >= _nextTuning)
        {
            _nextTuning = now + 2f;
            _tuning = ModConfig.Tuning();
        }

        Visuals.Update(now);
        Stoneskin.Update(now, _tuning);
        if (Schedule.Count == 0) return;
        foreach (var burst in Schedule.Due(now, _tuning))
        {
            try
            {
                Burst(burst, now);
            }
            catch (Exception ex)
            {
                Fail("bursting a crack", ex);
            }
        }
    }

    public static void Clear()
    {
        Schedule.Clear();
        Visuals.Clear();
        EarthSpikes.Clear();
    }

    private static void Burst(CrackSchedule<Info>.Burst burst, float now)
    {
        var c = burst.Crack;
        var lastBurst = burst.Index + 1 >= (c.Double ? 2 : 1);
        var center = c.Payload.Decal != null ? c.Payload.Decal.Position : new Vector3(c.X, 0f, c.Z);
        Visuals.Burst(center, _tuning.BurstRadius, c.Payload.Decal, lastBurst);

        var local = PlayerAccess.Local(Time.unscaledTime);
        var stats = local?.stats;
        if (local == null || stats == null || local.OwnerClientId != c.Payload.Owner) return;
        var enemies = Enemy.AllEnemies;
        if (enemies == null) return;
        var r2 = _tuning.BurstRadius * _tuning.BurstRadius;
        var hits = 0;
        var inRange = new List<(float D2, Hitbox Hb, long Key)>();
        var targets = new List<Hitbox>();
        var capped = 0;
        for (var i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e == null) continue;
            var p = e.transform.position;
            var dx = p.x - c.X;
            var dz = p.z - c.Z;
            var d2 = dx * dx + dz * dz;
            if (d2 > r2) continue;
            var hb = e.hitbox;
            var health = hb == null ? null : hb.HealthContainer;
            if (hb == null || health == null || health.CurrentHealth <= 0f) continue;
            inRange.Add((d2, hb, health.Pointer.ToInt64()));
        }

        // Nearest first, at most BurstMaxTargets (balance 0.5.0: the burst is an area hit, not a whole-pack hit).
        inRange.Sort((a, b) => a.D2.CompareTo(b.D2));
        var max = _tuning.BurstMaxTargets <= 0 ? int.MaxValue : _tuning.BurstMaxTargets;
        foreach (var t in inRange)
        {
            if (targets.Count >= max) break;
            if (!Schedule.TryBurstHit(t.Key, now, _tuning)) { capped++; continue; }
            targets.Add(t.Hb);
        }

        // Hit after collecting: a kill can change the enemy list.
        _bursting = true;
        try
        {
            foreach (var hb in targets)
            {
                var health = hb.HealthContainer;
                if (health != null) Schedule.Shield(health.Pointer.ToInt64(), now, _tuning);
                var info = new PlayerSpellDamageInfo(c.Payload.Owner, c.Payload.Spell, new IPlayerStats(stats.Pointer));
                info.Damage = burst.Damage;
                info.Element = ElementType.None;
                // The crack already holds the hit after its crit; don't let the game roll crit a second time.
                info.CriticalChance = 0f;
                hb.Hit(info);
                hits++;
            }
        }
        finally
        {
            _bursting = false;
        }

        if (hits > 0) Stoneskin.AddStack(now, _tuning, c.Double);
        if (ModConfig.VerboseLog.Value && _loggedBursts < 5)
        {
            _loggedBursts++;
            ModLog.Info(FormattableString.Invariant(
                $"Earth: burst {burst.Index + 1} for {burst.Damage:0.#} hit {hits} enemy(ies) ({capped} already hit by another burst); Stoneskin stacks: {Stoneskin.Count}."));
        }
    }

    private static void Fail(string what, Exception ex)
    {
        _errors++;
        ModLog.ErrorThrottled("earth:" + what, ex, Time.unscaledTime);
    }
}
