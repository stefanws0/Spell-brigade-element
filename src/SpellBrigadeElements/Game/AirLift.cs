namespace SpellBrigadeElements.Game;

using System;
using System.Collections.Generic;
using SpellBrigadeElements.Core;
using UnityEngine;

/// <summary>
/// Updraft (Air): an Air hit (seen in <see cref="Hooks"/>) throws the enemy into the air. While it's up it holds a
/// freeze stack on the enemy's own <c>FreezeStateHandler</c> (no moving, attacking or animating), its model is raised
/// along an arc, and it takes extra damage (<see cref="Hooks"/> patches <c>Hitbox.Hit</c>). When it lands, enemies
/// under it take a thud through the game's own <c>Hitbox.Hit</c>. Air + Air juggles and slams (<see cref="Airborne{T}"/>).
/// Freeze-immune enemies (bosses) are never lifted; they take the damage bonus for the lift time instead.
/// Landing hits carry no element, so they never lift anything. Every player's hits are handled on every PC, as the game does with spells.
/// </summary>
internal static class AirLift
{
    private sealed class Info
    {
        public ulong Owner;
        public SpellType Spell;
        public Enemy? Enemy;
        public FreezeStateHandler? Freeze;
        public Transform? Visuals;
        public Vector3 BaseLocal;
        public bool Raised;
        public int Pair;
        public bool Twist;
        public bool RodUsed;
    }

    private static readonly Airborne<Info> Air = new();
    private static readonly Il2CppSystem.Object FreezeSource = new();
    private static AirTuning _tuning = new();
    private static float _nextTuning;
    private static int _logged;
    private static int _loggedLandings;

    /// <summary>While landing hits go out: 1 = thud, 2 = Air + Air slam, 0 = none.</summary>
    public static int Landing { get; private set; }

    public static bool TakesBonus(long healthContainer, float now) => Air.TakesBonus(healthContainer, now);

    public static float DamageBonus => _tuning.DamageTakenBonus;

    /// <summary>
    /// Show-only lift (ElementsVisuals.ShowAir): the model rises with the whirlwind and comes down without a thud.
    /// No freeze stack (the host's real lift freezes the enemy), no damage.
    /// </summary>
    public static bool ShowOnly(GameObject go, float strength)
    {
        var enemy = go.GetComponent<Enemy>() ?? go.GetComponentInParent<Enemy>();
        var health = enemy?.hitbox?.HealthContainer;
        if (enemy == null || health == null || health.CurrentHealth <= 0f) return false;
        var key = health.Pointer.ToInt64();
        var payload = new Info { Owner = ulong.MaxValue, Enemy = enemy, Visuals = enemy.visualsRoot };
        var pos = enemy.transform.position;
        var result = Air.Hit(key, pos.x, pos.z, 1f, false, true, false, Time.time, _tuning, payload,
            float.IsNaN(strength) || strength <= 0f ? 1f : Math.Min(1f, strength), true);
        if (result != LiftResult.Lifted) return false;
        if (payload.Visuals != null) payload.BaseLocal = payload.Visuals.localPosition;
        if (ModConfig.VerboseLog.Value && _loggedShown++ < 3)
            ModLog.Info($"Air: show-only lift of '{enemy.EnemyType}' (another mod's hit).");
        return true;
    }

    private static int _loggedShown;

    /// <summary>Called from the damage hook. Must never throw.</summary>
    public static void OnAirHit(float damage, DamageInfo info, HealthContainer target, bool isDouble)
    {
        try
        {
            var player = info.TryCast<PlayerSpellDamageInfo>();
            if (player == null || target == null || target.CurrentHealth <= 0f) return;
            // Every player's Air hits, on every PC (see EarthBursts): the host's lift stops the enemy for everyone.
            if (PlayerAccess.Of(player.OwnerClientId, Time.unscaledTime) == null) return;

            var key = target.Pointer.ToInt64();
            var now = Time.time;
            Info? payload = null;
            var canLift = false;
            if (!Air.IsAirborne(key))
            {
                var enemy = target.GetComponent<Enemy>() ?? target.GetComponentInParent<Enemy>();
                var freeze = enemy == null ? null : enemy.GetComponentInChildren<FreezeStateHandler>();
                canLift = enemy != null && freeze != null && !freeze.IsImmune && !freeze.alwaysImmune;
                payload = new Info
                {
                    Owner = player.OwnerClientId,
                    Spell = player.Spell,
                    Enemy = enemy,
                    Freeze = freeze,
                    Visuals = enemy == null ? null : enemy.visualsRoot,
                    Pair = (int)info.Element,
                };
            }
            else
            {
                canLift = true;
                // Lightning Rod: an Air + Lightning hit on an enemy that's already up strikes it again, once per lift.
                if ((int)info.Element == NewElements.WindLightning && Air.TryGet(key, out var up) && up.Payload != null && !up.Payload.RodUsed
                    && ElementScale.Strength >= 1f)
                {
                    up.Payload.RodUsed = true;
                    AirPairs.QueueRod(up.Payload.Enemy, damage, player.OwnerClientId, player.Spell, _tuning);
                }
            }

            var pos = target.transform.position;
            var result = Air.Hit(key, pos.x, pos.z, damage, isDouble, canLift, false, now, _tuning, payload!,
                ElementScale.Strength, ElementScale.NoLanding);
            if (result == LiftResult.Lifted && payload != null)
            {
                payload.Freeze?.AddFreezeStack(FreezeSource);
                Sounds.Play(Sounds.Kind.Lift, pos);
                if (payload.Visuals != null) payload.BaseLocal = payload.Visuals.localPosition;
                if (NewElements.IsPair(payload.Pair) && ElementScale.Strength >= 1f && Air.TryGet(key, out var st))
                    payload.Twist = AirPairs.OnLift(payload.Pair, payload.Enemy, st, _tuning);
            }

            if (ModConfig.VerboseLog.Value && result != LiftResult.Ignored && _logged < 8)
            {
                _logged++;
                var name = payload?.Enemy != null ? payload.Enemy.EnemyType.ToString() : target.gameObject.name;
                ModLog.Info(FormattableString.Invariant(
                    $"Air: {result} '{name}' from a {damage:0.#} hit ({(isDouble ? "Air + Air" : "Air")}, {player.Spell}); {Air.Count} in the air."));
            }
        }
        catch (Exception ex)
        {
            ModLog.ErrorThrottled("air:hit", ex, Time.unscaledTime);
        }
    }

    public static void Update(float now)
    {
        if (now >= _nextTuning)
        {
            _nextTuning = now + 2f;
            _tuning = ModConfig.AirTuning();
        }

        AirPairs.Update();
        if (Air.Count == 0) return;
        foreach (var landing in Air.Due(now, _tuning))
        {
            try
            {
                Land(landing);
            }
            catch (Exception ex)
            {
                ModLog.ErrorThrottled("air:land", ex, Time.unscaledTime);
            }
        }
    }

    /// <summary>Raises the airborne models. After the game's own Update, so its animation doesn't undo it.</summary>
    public static void LateUpdate(float now)
    {
        AirSwirl.Tick(now, Time.deltaTime);
        if (Air.Count == 0) return;
        List<long>? gone = null;
        foreach (var s in Air.All)
        {
            var p = s.Payload;
            try
            {
                if (p?.Enemy == null || p.Enemy.WasCollected || p.Visuals == null || p.Visuals.WasCollected)
                {
                    (gone ??= new List<long>()).Add(s.Target);
                    continue;
                }

                var h = Airborne<Info>.HeightOf(s, now);
                p.Visuals.localPosition = p.BaseLocal + new Vector3(0f, h, 0f);
                p.Raised = true;
                AirSwirl.Track(s.Target, p.Enemy.transform.position, h, s.Double, now);
            }
            catch
            {
                (gone ??= new List<long>()).Add(s.Target);
            }
        }

        if (gone == null) return;
        foreach (var key in gone)
        {
            if (Air.TryGet(key, out var s)) Release(s.Payload);
            Air.Remove(key);
        }
    }

    public static void Clear()
    {
        foreach (var s in Air.All) Release(s.Payload);
        Air.Clear();
        AirSwirl.Clear();
        AirPairs.Clear();
    }

    private static void Release(Info? p)
    {
        if (p == null) return;
        try
        {
            if (p.Freeze != null && !p.Freeze.WasCollected) p.Freeze.RemoveFreezeStack(FreezeSource);
        }
        catch
        {
            // the enemy is gone
        }

        try
        {
            if (p.Raised && p.Visuals != null && !p.Visuals.WasCollected) p.Visuals.localPosition = p.BaseLocal;
        }
        catch
        {
            // the enemy is gone
        }
    }

    private static void Land(Airborne<Info>.Landing landing)
    {
        var s = landing.State;
        Release(s.Payload);
        var enemy = s.Payload?.Enemy;
        if (enemy == null || enemy.WasCollected) return;
        var center = enemy.transform.position;
        Sounds.Play(landing.Slam ? Sounds.Kind.Slam : Sounds.Kind.Land, center);
        if (landing.Slam) Shake.Play(center, 0.15f, 25f, 0.12f);

        var stats = PlayerAccess.Of(s.Payload!.Owner, Time.unscaledTime)?.stats; // the caster's, also a teammate's
        if (stats == null || landing.Damage <= 0f) return;
        var enemies = Enemy.AllEnemies;
        if (enemies == null) return;
        var r2 = landing.Radius * landing.Radius;
        var near = new List<(float D2, Hitbox Hb, long Key)>();
        for (var i = 0; i < enemies.Count; i++)
        {
            var e = enemies[i];
            if (e == null) continue;
            if (!landing.Slam && e.Pointer == enemy.Pointer) continue; // the thud hurts the ones underneath
            var p = e.transform.position;
            var dx = p.x - center.x;
            var dz = p.z - center.z;
            var d2 = dx * dx + dz * dz;
            if (d2 > r2) continue;
            var hb = e.hitbox;
            var health = hb == null ? null : hb.HealthContainer;
            if (hb == null || health == null || health.CurrentHealth <= 0f) continue;
            if (AirPairs.SkipTarget(s.Payload.Pair, e)) continue;
            near.Add((d2, hb, health.Pointer.ToInt64()));
        }

        near.Sort((a, b) => a.D2.CompareTo(b.D2));
        var max = landing.Slam ? _tuning.SlamMaxTargets : _tuning.ThudMaxTargets;
        var targets = new List<Hitbox>();
        var capped = 0;
        var now = Time.time;
        foreach (var n in near)
        {
            if (max > 0 && targets.Count >= max) break;
            if (!Air.TryLandingHit(n.Key, now, _tuning)) { capped++; continue; }
            targets.Add(n.Hb);
        }

        // Thermal / Acid Rain / Hailstone: the landing carries the game element, so its burn/acid/chill spreads.
        var element = AirPairs.LandingElement(s.Payload.Pair, s.Payload.Twist);
        AirPairs.OnLanding(s.Payload.Pair, s.Payload.Twist, center, landing.Radius, now, _tuning);
        Landing = landing.Slam ? 2 : 1; // read by the balance probe's damage log
        try
        {
            foreach (var hb in targets)
            {
                var info = new PlayerSpellDamageInfo(s.Payload.Owner, s.Payload.Spell, new IPlayerStats(stats.Pointer));
                info.Damage = landing.Damage;
                info.Element = element;
                info.CriticalChance = 0f; // the lifting hit already rolled its crit
                hb.Hit(info);
            }
        }
        finally
        {
            Landing = 0;
        }

        if (ModConfig.VerboseLog.Value && _loggedLandings < 6)
        {
            _loggedLandings++;
            ModLog.Info(FormattableString.Invariant(
                $"Air: {(landing.Slam ? "slam" : "thud")} for {landing.Damage:0.#} hit {targets.Count} enemy(ies) within {landing.Radius:0.#} ({capped} skipped by the overlap cap, {near.Count} in range, max {max})."));
        }
    }
}
