namespace SpellBrigadeElements.Core;

using System;
using System.Collections.Generic;

/// <summary>
/// Pending Aftershock bursts. A hit adds a crack (subject to the per-enemy cooldown and the cap); each crack bursts
/// once after <see cref="EarthTuning.CrackDelay"/>, and an Earth + Earth crack bursts a second time
/// <see cref="EarthTuning.SecondBurstDelay"/> later at <see cref="EarthTuning.SecondBurstFactor"/> damage.
/// Pure logic: the game side supplies positions and does the hitting.
/// </summary>
public sealed class CrackSchedule<T>
{
    private readonly List<Crack> _pending = new();
    private readonly Dictionary<long, float> _lastCrack = new();
    private readonly Dictionary<long, float> _shieldUntil = new();
    private readonly Dictionary<long, float> _lastBurstHit = new();

    public sealed class Crack
    {
        public long Target { get; init; }
        public float X { get; init; }
        public float Z { get; init; }
        public float Damage { get; init; }
        public bool Double { get; init; }
        public float CreatedAt { get; init; }
        public float BurstAt { get; set; }
        public int BurstsDone { get; set; }
        public T Payload { get; init; } = default!;
    }

    public readonly struct Burst
    {
        public Burst(Crack crack, float damage, int index)
        {
            Crack = crack;
            Damage = damage;
            Index = index;
        }

        public Crack Crack { get; }

        /// <summary>Damage of this burst (the second burst of a double is weaker).</summary>
        public float Damage { get; }

        /// <summary>0 = first burst, 1 = Earth + Earth's second burst.</summary>
        public int Index { get; }
    }

    public int Count => _pending.Count;

    public IReadOnlyList<Crack> Pending => _pending;

    /// <summary>Adds a crack for a hit, or returns null (cooldown, cap, or no damage).</summary>
    public Crack? TryAdd(long target, float x, float z, float hitDamage, bool isDouble, float now, EarthTuning t, T payload)
    {
        if (hitDamage <= 0f || float.IsNaN(hitDamage)) return null;
        if (_pending.Count >= Math.Max(1, t.MaxPendingCracks)) return null;
        if (_lastCrack.TryGetValue(target, out var last) && now - last < t.PerEnemyCooldown) return null;
        // no chain reactions: an enemy whose crack hasn't finished, or that a burst just hit, gets no new crack
        if (_shieldUntil.TryGetValue(target, out var until) && now < until) return null;
        for (var i = 0; i < _pending.Count; i++)
            if (_pending[i].Target == target) return null;
        _lastCrack[target] = now;
        var crack = new Crack
        {
            Target = target,
            X = x,
            Z = z,
            Damage = hitDamage * t.BurstDamageFactor,
            Double = isDouble,
            CreatedAt = now,
            BurstAt = now + t.CrackDelay,
            Payload = payload,
        };
        _pending.Add(crack);
        return crack;
    }

    /// <summary>Bursts due by <paramref name="now"/>, in order. Finished cracks are removed.</summary>
    public List<Burst> Due(float now, EarthTuning t)
    {
        var due = new List<Burst>();
        for (var i = 0; i < _pending.Count; i++)
        {
            var c = _pending[i];
            if (now < c.BurstAt) continue;
            var damage = c.BurstsDone == 0 ? c.Damage : c.Damage * t.SecondBurstFactor;
            due.Add(new Burst(c, damage, c.BurstsDone));
            c.BurstsDone++;
            c.BurstAt = now + t.SecondBurstDelay;
        }

        _pending.RemoveAll(c => c.BurstsDone >= (c.Double ? 2 : 1));
        if (_lastCrack.Count > 512) Prune(now, t);
        return due;
    }

    /// <summary>A burst hit this enemy: it can't get a new crack for <see cref="EarthTuning.BurstShield"/> seconds,
    /// so a burst (or anything the burst's hit sets off) never starts another crack.</summary>
    public void Shield(long target, float now, EarthTuning t)
    {
        _shieldUntil[target] = now + t.BurstShield;
        if (_shieldUntil.Count > 512)
        {
            var stale = new List<long>();
            foreach (var kv in _shieldUntil)
                if (now >= kv.Value) stale.Add(kv.Key);
            foreach (var key in stale) _shieldUntil.Remove(key);
        }
    }

    /// <summary>True if a burst may hit this enemy now (at most one burst per <see cref="EarthTuning.BurstHitCooldown"/>,
    /// so overlapping bursts in a crowd don't stack). Records the hit when it returns true.</summary>
    public bool TryBurstHit(long target, float now, EarthTuning t)
    {
        if (_lastBurstHit.TryGetValue(target, out var last) && now - last < t.BurstHitCooldown) return false;
        _lastBurstHit[target] = now;
        if (_lastBurstHit.Count > 512)
        {
            var stale = new List<long>();
            foreach (var kv in _lastBurstHit)
                if (now - kv.Value >= t.BurstHitCooldown) stale.Add(kv.Key);
            foreach (var key in stale) _lastBurstHit.Remove(key);
        }
        return true;
    }

    public void Clear()
    {
        _lastBurstHit.Clear();
        _pending.Clear();
        _lastCrack.Clear();
        _shieldUntil.Clear();
    }

    private void Prune(float now, EarthTuning t)
    {
        var stale = new List<long>();
        foreach (var kv in _lastCrack)
            if (now - kv.Value >= t.PerEnemyCooldown) stale.Add(kv.Key);
        foreach (var key in stale) _lastCrack.Remove(key);
    }
}
