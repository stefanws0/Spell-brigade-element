namespace SpellBrigadeElements.Core;

using System;
using System.Collections.Generic;

/// <summary>
/// Stoneskin: each stack lasts its own <see cref="EarthTuning.StackSeconds"/>. At the cap a new stack refreshes the
/// oldest one instead of adding. The game side turns <see cref="Count"/> changes into armor modifiers.
/// </summary>
public sealed class ArmorStacks
{
    private readonly List<float> _expiries = new();

    public int Count => _expiries.Count;

    /// <summary>
    /// Adds a stack, or at the cap refreshes the oldest one. If the cap dropped (the Earth + Earth spell is gone), extra
    /// stacks are dropped. Returns the change in <see cref="Count"/> (1, 0 or negative).
    /// </summary>
    public int Add(float now, float seconds, int cap)
    {
        var before = _expiries.Count;
        cap = Math.Max(0, cap);
        var until = now + Math.Max(0.1f, seconds);
        if (cap > 0 && _expiries.Count < cap)
        {
            _expiries.Add(until);
        }
        else if (cap > 0)
        {
            var oldest = 0;
            for (var i = 1; i < _expiries.Count; i++)
                if (_expiries[i] < _expiries[oldest]) oldest = i;
            _expiries[oldest] = until;
        }

        while (_expiries.Count > cap)
        {
            var oldest = 0;
            for (var i = 1; i < _expiries.Count; i++)
                if (_expiries[i] < _expiries[oldest]) oldest = i;
            _expiries.RemoveAt(oldest);
        }

        return _expiries.Count - before;
    }

    /// <summary>Removes expired stacks. Returns how many were removed.</summary>
    public int Expire(float now) => _expiries.RemoveAll(e => e <= now);

    /// <summary>Removes every stack. Returns how many there were.</summary>
    public int Clear()
    {
        var n = _expiries.Count;
        _expiries.Clear();
        return n;
    }
}
