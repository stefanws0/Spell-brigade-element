namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using SpellBrigadeElements.Core;
using UnityEngine;

/// <summary>
/// Aftershock: an Earth hit (seen in <see cref="Hooks"/>) leaves a crack under the enemy; after the delay it bursts
/// and hits every enemy in the radius through the game's own <c>Hitbox.Hit</c> (popups, crits, resistances). Each
/// burst that hits at least one enemy gives the caster a Stoneskin stack. Burst hits carry no element, so they never
/// make new cracks. Every player's hits are handled on every PC, as the game does with spells (co-op: the host's
/// burst is the one that really damages; the caster's own PC gives him Stoneskin).
/// </summary>
internal static class EarthBursts
{
    private sealed class Info
    {
        public ulong Owner;
        public SpellType Spell;
        public Visuals.Decal? Decal;
        public int Pair; // the Earth pair that made the crack (Magma, ...), or 0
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

    // Show-only cracks (ElementsVisuals.ShowEarth): the look of a crack and its burst, nothing else.
    private static readonly System.Collections.Generic.List<(Vector3 At, float Radius, Visuals.Decal? Decal, float Due)> Shown = new();

    public static bool ShowOnly(Vector3 at, float radius)
    {
        if (Shown.Count >= 40) return false;
        if (radius <= 0f) radius = _tuning.BurstRadius;
        var decal = Visuals.StartCrack(at, radius, _tuning.CrackDelay);
        Shown.Add((at, radius, decal, Time.time + _tuning.CrackDelay));
        Sounds.Play(Sounds.Kind.Crack, at);
        if (ModConfig.VerboseLog.Value && _loggedShown++ < 3)
            ModLog.Info(FormattableString.Invariant($"Earth: show-only crack at {at} (another mod's hit), bursts in {_tuning.CrackDelay:0.##} s."));
        return true;
    }

    private static int _loggedShown;

    private static void UpdateShown(float now)
    {
        for (var i = Shown.Count - 1; i >= 0; i--)
        {
            var s = Shown[i];
            if (now < s.Due) continue;
            Shown.RemoveAt(i);
            try
            {
                Visuals.Burst(s.At, s.Radius, s.Decal, true);
                Sounds.Play(Sounds.Kind.Burst, s.At);
            }
            catch (Exception ex)
            {
                ModLog.ErrorThrottled("show-earth-burst", ex, Time.unscaledTime);
            }
        }
    }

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
            // Every player's Earth hits, on every PC: the game runs each player's spells everywhere, and only the
            // host's copy of the burst really damages enemies (the others show it and predict the health).
            if (PlayerAccess.Of(player.OwnerClientId, Time.unscaledTime) == null) return;
            var pos = target.transform.position;
            var now = Time.time;
            var pair = (int)info.Element;
            if (!NewElements.IsPair(pair)) pair = 0;
            var crack = Schedule.TryAdd(target.Pointer.ToInt64(), pos.x, pos.z, damage, isDouble, now, _tuning,
                new Info { Owner = player.OwnerClientId, Spell = player.Spell, Pair = pair });
            if (crack == null) return;
            if (pair == NewElements.EarthLightning) FaultCracks(target, pos, damage, player, now);
            crack.Payload.Decal = Visuals.StartCrack(new Vector3(pos.x, pos.y, pos.z), _tuning.BurstRadius, _tuning.CrackDelay);
            Sounds.Play(Sounds.Kind.Crack, pos);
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

    /// <summary>Fault Charge: the hit also cracks the ground under the nearest few enemies around it.</summary>
    private static void FaultCracks(HealthContainer hit, Vector3 pos, float damage, PlayerSpellDamageInfo player, float now)
    {
        var enemies = Enemy.AllEnemies;
        if (enemies == null || _tuning.FaultCracks <= 0) return;
        var hitKey = hit.Pointer.ToInt64();
        var r2 = _tuning.FaultRadius * _tuning.FaultRadius;
        var near = new List<(float D2, HealthContainer H, Vector3 P)>();
        for (var i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e == null) continue;
            var p = e.transform.position;
            var dx = p.x - pos.x;
            var dz = p.z - pos.z;
            var d2 = dx * dx + dz * dz;
            if (d2 > r2) continue;
            var h = e.hitbox == null ? null : e.hitbox.HealthContainer;
            if (h == null || h.CurrentHealth <= 0f || h.Pointer.ToInt64() == hitKey) continue;
            near.Add((d2, h, p));
        }

        near.Sort((a, b) => a.D2.CompareTo(b.D2));
        var made = 0;
        foreach (var n in near)
        {
            if (made >= _tuning.FaultCracks) break;
            // Pair 0: an extra crack is a plain crack, it doesn't open more extra cracks.
            var crack = Schedule.TryAdd(n.H.Pointer.ToInt64(), n.P.x, n.P.z, damage * _tuning.FaultDamageShare, false, now, _tuning,
                new Info { Owner = player.OwnerClientId, Spell = player.Spell });
            if (crack == null) continue;
            crack.Payload.Decal = Visuals.StartCrack(n.P, _tuning.BurstRadius, _tuning.CrackDelay);
            made++;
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
        EarthPairs.Update(now);
        Stoneskin.Update(now, _tuning);
        if (Shown.Count > 0) UpdateShown(now);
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
        Shown.Clear();
        Visuals.Clear();
        EarthSpikes.Clear();
        EarthPairs.Clear();
    }

    private static void Burst(CrackSchedule<Info>.Burst burst, float now)
    {
        var c = burst.Crack;
        var lastBurst = burst.Index + 1 >= (c.Double ? 2 : 1);
        var center = c.Payload.Decal != null ? c.Payload.Decal.Position : new Vector3(c.X, 0f, c.Z);
        Visuals.Burst(center, _tuning.BurstRadius, c.Payload.Decal, lastBurst);
        Sounds.Play(Sounds.Kind.Burst, center, burst.Index > 0 ? 0.8f : 1f);

        var stats = PlayerAccess.Of(c.Payload.Owner, Time.unscaledTime)?.stats; // the caster's, also a teammate's
        if (stats == null) return;
        var enemies = Enemy.AllEnemies;
        if (enemies == null) return;
        var r2 = _tuning.BurstRadius * _tuning.BurstRadius;
        var hits = 0;
        var inRange = new List<(float D2, Hitbox Hb, long Key, Enemy E)>();
        var targets = new List<(Hitbox Hb, Enemy E)>();
        var pair = c.Payload.Pair;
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
            if (pair == NewElements.EarthDark && EarthPairs.IsCorrupted(e)) continue; // Dark Quake spares enemies on your side
            inRange.Add((d2, hb, health.Pointer.ToInt64(), e));
        }

        // Nearest first, at most BurstMaxTargets (balance 0.5.0: the burst is an area hit, not a whole-pack hit).
        inRange.Sort((a, b) => a.D2.CompareTo(b.D2));
        var max = _tuning.BurstMaxTargets <= 0 ? int.MaxValue : _tuning.BurstMaxTargets;
        foreach (var t in inRange)
        {
            if (targets.Count >= max) break;
            if (!Schedule.TryBurstHit(t.Key, now, _tuning)) { capped++; continue; }
            targets.Add((t.Hb, t.E));
        }

        // Hit after collecting: a kill can change the enemy list.
        _bursting = true;
        try
        {
            foreach (var (hb, enemy) in targets)
            {
                var health = hb.HealthContainer;
                if (health != null) Schedule.Shield(health.Pointer.ToInt64(), now, _tuning);
                var info = new PlayerSpellDamageInfo(c.Payload.Owner, c.Payload.Spell, new IPlayerStats(stats.Pointer));
                info.Damage = burst.Damage;
                info.Element = ElementType.None;
                // The crack already holds the hit after its crit; don't let the game roll crit a second time.
                info.CriticalChance = 0f;
                try
                {
                    EarthPairs.OnBurstHit(pair, enemy, info, _tuning);
                }
                catch (Exception ex)
                {
                    Fail("a pair's burst", ex);
                }
                hb.Hit(info);
                hits++;
            }
        }
        finally
        {
            _bursting = false;
        }

        // Stoneskin is the caster's own: only this PC's wizard gets it, from his own bursts.
        if (hits > 0 && PlayerAccess.IsLocal(c.Payload.Owner, Time.unscaledTime)) Stoneskin.AddStack(now, _tuning, c.Double);
        if (pair == NewElements.EarthAcid && lastBurst) EarthPairs.AddMud(center, _tuning.BurstRadius, now, _tuning);
        if (ModConfig.VerboseLog.Value && _loggedBursts < 5)
        {
            _loggedBursts++;
            ModLog.Info(FormattableString.Invariant(
                $"Earth: burst {burst.Index + 1} for {burst.Damage:0.#} hit {hits} enemy(ies) ({capped} already hit by another burst); Stoneskin shield: {Stoneskin.Value:0}."));
        }
    }

    private static void Fail(string what, Exception ex)
    {
        _errors++;
        ModLog.ErrorThrottled("earth:" + what, ex, Time.unscaledTime);
    }
}
