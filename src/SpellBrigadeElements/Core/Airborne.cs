namespace SpellBrigadeElements.Core;

using System;
using System.Collections.Generic;

/// <summary>What an Air hit did to its target.</summary>
public enum LiftResult
{
    /// <summary>Nothing: no damage, cap reached, just landed, or already airborne with single Air.</summary>
    Ignored,

    /// <summary>The enemy went up.</summary>
    Lifted,

    /// <summary>Air + Air: an airborne enemy was hit again and went higher.</summary>
    Juggled,

    /// <summary>Air + Air: the juggle that sends the enemy straight down as a slam.</summary>
    Slam,

    /// <summary>The enemy can't be lifted (a boss): it takes the airborne damage bonus for the lift time instead.</summary>
    Buffeted,
}

/// <summary>
/// Updraft: enemies in the air. An Air hit lifts an enemy for <see cref="AirTuning.LiftSeconds"/>; while it's up the game
/// side keeps it from moving or attacking and it takes extra damage. Landing makes a thud that hurts enemies under it.
/// Air + Air juggles: hitting an airborne enemy lifts it higher and keeps it up longer, and the
/// <see cref="AirTuning.JugglesForSlam"/>-th hit (counting the lift) sends it down fast as a big slam.
/// Pure logic: the game side supplies positions, moves the model and does the hitting.
/// </summary>
public sealed class Airborne<T>
{
    private readonly Dictionary<long, State> _up = new();
    private readonly Dictionary<long, float> _immuneUntil = new();
    private readonly Dictionary<long, float> _buffetUntil = new();
    private readonly Dictionary<long, float> _lastLandingHit = new();

    /// <summary>Two hits closer together than this count as one for juggling (one spell often hits on several frames).</summary>
    public const float JuggleGap = 0.15f;

    public sealed class State
    {
        public long Target { get; init; }
        public float X { get; set; }
        public float Z { get; set; }
        public bool Double { get; set; }
        public bool Elite { get; init; }

        /// <summary>Start of the current arc (a juggle starts a new arc from the current height).</summary>
        public float ArcStart { get; set; }

        public float LandAt { get; set; }
        public float StartHeight { get; set; }
        public float Peak { get; set; }

        /// <summary>Hits taken in the air, counting the lift.</summary>
        public int Hits { get; set; }

        public float LastHit { get; set; }
        public bool Slamming { get; set; }

        /// <summary>Damage the landing deals: the thud, or the slam.</summary>
        public float LandingDamage { get; set; }

        public T Payload { get; init; } = default!;

        /// <summary>1 for a normal lift; less for a small hop asked for by another mod (see <c>ElementScale</c>).</summary>
        public float Scale { get; init; } = 1f;
    }

    public readonly struct Landing
    {
        public Landing(State state, float damage, float radius, bool slam)
        {
            State = state;
            Damage = damage;
            Radius = radius;
            Slam = slam;
        }

        public State State { get; }
        public float Damage { get; }
        public float Radius { get; }
        public bool Slam { get; }
    }

    public int Count => _up.Count;

    public IEnumerable<State> All => _up.Values;

    public bool TryGet(long target, out State state) => _up.TryGetValue(target, out state!);

    public bool IsAirborne(long target) => _up.ContainsKey(target);

    /// <summary>True while the target should take the airborne damage bonus (in the air, or buffeted).</summary>
    public bool TakesBonus(long target, float now) =>
        _up.ContainsKey(target) || (_buffetUntil.TryGetValue(target, out var until) && now < until);

    /// <param name="scale">1 = a normal lift. Below 1 (a small hop for another mod): height, airtime, landing damage and
    /// the boss damage-bonus time shrink by it, and a hop never juggles an enemy that's already up.</param>
    /// <param name="noLanding">The hop lands without a thud.</param>
    public LiftResult Hit(long target, float x, float z, float hitDamage, bool isDouble, bool canLift, bool elite, float now, AirTuning t,
        T payload, float scale = 1f, bool noLanding = false)
    {
        if (hitDamage <= 0f || float.IsNaN(hitDamage)) return LiftResult.Ignored;
        scale = float.IsNaN(scale) ? 1f : Math.Clamp(scale, 0f, 1f);
        if (scale <= 0f) return LiftResult.Ignored;
        var hop = scale < 1f;
        if (!canLift)
        {
            var until = now + t.LiftSeconds * scale;
            if (!_buffetUntil.TryGetValue(target, out var cur) || cur < until) _buffetUntil[target] = until;
            return LiftResult.Buffeted;
        }

        if (_up.TryGetValue(target, out var s))
        {
            if (hop) return LiftResult.Ignored;
            if (!isDouble || s.Slamming || now - s.LastHit < JuggleGap) return LiftResult.Ignored;
            s.Double = true;
            s.LastHit = now;
            s.Hits++;
            var h = HeightOf(s, now);
            s.X = x;
            s.Z = z;
            s.StartHeight = h;
            s.ArcStart = now;
            if (s.Hits >= Math.Max(2, t.JugglesForSlam))
            {
                s.Slamming = true;
                s.Peak = 0f;
                s.LandAt = now + t.SlamFallSeconds;
                s.LandingDamage = hitDamage * t.SlamDamage;
                return LiftResult.Slam;
            }

            var factor = s.Elite ? t.EliteHeightFactor : 1f;
            s.Peak = Math.Max(h, t.LiftHeight * factor * (1f + t.JuggleExtraHeight * (s.Hits - 1)));
            s.LandAt = now + t.LiftSeconds + t.JuggleExtraSeconds * (s.Hits - 1);
            return LiftResult.Juggled;
        }

        if (_immuneUntil.TryGetValue(target, out var immune) && now < immune) return LiftResult.Ignored;
        if (_up.Count >= Math.Max(1, t.MaxAirborne)) return LiftResult.Ignored;
        _up[target] = new State
        {
            Target = target,
            X = x,
            Z = z,
            Double = isDouble,
            Elite = elite,
            ArcStart = now,
            LandAt = now + t.LiftSeconds * scale,
            StartHeight = 0f,
            Peak = t.LiftHeight * (elite ? t.EliteHeightFactor : 1f) * scale,
            Hits = 1,
            LastHit = now,
            LandingDamage = noLanding ? 0f : hitDamage * t.ThudDamage * scale,
            Payload = payload,
            Scale = scale,
        };
        return LiftResult.Lifted;
    }

    /// <summary>
    /// Height above the ground at <paramref name="now"/>: an arc from the arc's start height up to the peak and down to 0
    /// at landing. A slam falls in a straight (accelerating) line.
    /// </summary>
    public static float HeightOf(State s, float now)
    {
        var span = s.LandAt - s.ArcStart;
        if (span <= 0f) return 0f;
        var u = Math.Clamp((now - s.ArcStart) / span, 0f, 1f);
        if (s.Slamming) return s.StartHeight * (1f - u * u);
        // h0 eases to 0 while a bump of height (peak - h0 / 2) rises and falls; reaches about the peak mid-arc.
        var bump = Math.Max(0f, s.Peak - s.StartHeight * 0.5f);
        return s.StartHeight * (1f - u) + 4f * bump * u * (1f - u);
    }

    /// <summary>Enemies landing by <paramref name="now"/>. They leave the air and can't be lifted again for a moment.</summary>
    public List<Landing> Due(float now, AirTuning t)
    {
        var due = new List<Landing>();
        foreach (var s in _up.Values)
            if (now >= s.LandAt)
                due.Add(new Landing(s, s.LandingDamage, s.Slamming ? t.SlamRadius : t.ThudRadius, s.Slamming));
        foreach (var l in due)
        {
            _up.Remove(l.State.Target);
            _immuneUntil[l.State.Target] = now + t.RelandImmunity * l.State.Scale;
        }

        if (_immuneUntil.Count > 512) Prune(_immuneUntil, now);
        if (_buffetUntil.Count > 512) Prune(_buffetUntil, now);
        return due;
    }

    /// <summary>True if a landing (thud or slam) may hit this enemy now: at most one per
    /// <see cref="AirTuning.LandingHitCooldown"/>. Records the hit when it returns true.</summary>
    public bool TryLandingHit(long target, float now, AirTuning t)
    {
        if (t.LandingHitCooldown <= 0f) return true;
        if (_lastLandingHit.TryGetValue(target, out var last) && now - last < t.LandingHitCooldown) return false;
        _lastLandingHit[target] = now;
        if (_lastLandingHit.Count > 512)
        {
            var stale = new List<long>();
            foreach (var kv in _lastLandingHit)
                if (now - kv.Value >= t.LandingHitCooldown) stale.Add(kv.Key);
            foreach (var key in stale) _lastLandingHit.Remove(key);
        }
        return true;
    }

    /// <summary>Drops a target (it died or despawned) without a landing.</summary>
    public bool Remove(long target) => _up.Remove(target);

    public void Clear()
    {
        _up.Clear();
        _immuneUntil.Clear();
        _buffetUntil.Clear();
        _lastLandingHit.Clear();
    }

    private static void Prune(Dictionary<long, float> map, float now)
    {
        var stale = new List<long>();
        foreach (var kv in map)
            if (now >= kv.Value) stale.Add(kv.Key);
        foreach (var k in stale) map.Remove(k);
    }
}
