namespace SpellBrigadeElements.Core;

using System;

/// <summary>
/// Stoneskin's shield: a pool of HP that takes damage before the wizard's health. Each Earth burst that hits something
/// adds to it, up to a cap. It holds for a while after the last top-up, then crumbles away over a short fade.
/// </summary>
public sealed class StoneShield
{
    private float _lastTop = float.NegativeInfinity;
    private float _lastTick = float.NegativeInfinity;
    private float _drainRate;

    public float Value { get; private set; }

    /// <summary>The cap at the last top-up (the bar shows Value against this).</summary>
    public float Cap { get; private set; }

    /// <summary>Adds shield HP up to the cap, and restarts the hold. A lower cap (Earth + Earth gone) trims the shield.</summary>
    public void Add(float now, float amount, float cap)
    {
        Cap = Math.Max(0f, cap);
        Value = Math.Min(Cap, Value + Math.Max(0f, amount));
        _lastTop = now;
        _lastTick = now;
        _drainRate = 0f;
    }

    /// <summary>Takes damage out of the shield first. Returns the damage left for the wizard's health.</summary>
    public float Absorb(float damage)
    {
        if (damage <= 0f || Value <= 0f) return damage;
        var taken = Math.Min(Value, damage);
        Value -= taken;
        return damage - taken;
    }

    /// <summary>After <paramref name="hold"/> seconds without a top-up, the shield drains to 0 over <paramref name="fade"/> seconds.</summary>
    public void Tick(float now, float hold, float fade)
    {
        var last = _lastTick;
        _lastTick = now;
        if (Value <= 0f || now - _lastTop < hold) return;
        if (fade <= 0f)
        {
            Value = 0f;
            return;
        }

        if (_drainRate <= 0f) _drainRate = Value / fade;
        var from = Math.Max(last, _lastTop + hold);
        Value = Math.Max(0f, Value - _drainRate * Math.Max(0f, now - from));
    }

    public void Clear()
    {
        Value = 0f;
        _drainRate = 0f;
    }
}
