namespace SpellBrigadeElements;

using System;

/// <summary>
/// For other mods: make Elements' on-hit effects smaller for hits you deal yourself. Set a scale, deal the hit
/// synchronously (e.g. the game's <c>Execute</c> on an Air-infused damage), then reset it, in a try/finally.
/// Read by reflection, no reference needed:
/// <code>
/// var t = Type.GetType("SpellBrigadeElements.ElementScale, SpellBrigadeElements");
/// t?.GetMethod("Set")?.Invoke(null, new object[] { 0.3f, true });
/// try { /* deal the hit */ } finally { t?.GetMethod("Reset")?.Invoke(null, null); }
/// </code>
/// Air: strength scales the lift's height, airtime and landing thud (and a boss's damage-bonus time); a scaled hop
/// never juggles an enemy that's already in the air; noLanding drops the thud. Strength 1 (the default, and outside
/// a Set/Reset) is a normal hit; 0 turns the effect off. Earth doesn't read it yet.
/// </summary>
public static class ElementScale
{
    /// <summary>The current strength, 0 to 1. 1 when nothing is set.</summary>
    public static float Strength { get; private set; } = 1f;

    /// <summary>True when the current hit should land without a thud.</summary>
    public static bool NoLanding { get; private set; }

    /// <summary>Scales the effects of the hits dealt until <see cref="Reset"/>.</summary>
    public static void Set(float strength, bool noLanding)
    {
        Strength = float.IsNaN(strength) ? 1f : Math.Clamp(strength, 0f, 1f);
        NoLanding = noLanding;
    }

    /// <summary>Back to normal hits.</summary>
    public static void Reset()
    {
        Strength = 1f;
        NoLanding = false;
    }

    /// <summary>For a mod that references this DLL: <c>using (ElementScale.Scope(0.3f, true)) { ... }</c>.</summary>
    public static IDisposable Scope(float strength, bool noLanding)
    {
        var prev = (Strength, NoLanding);
        Set(strength, noLanding);
        return new Restore(prev.Strength, prev.NoLanding);
    }

    private sealed class Restore : IDisposable
    {
        private readonly float _s;
        private readonly bool _n;
        private bool _done;

        public Restore(float s, bool n)
        {
            _s = s;
            _n = n;
        }

        public void Dispose()
        {
            if (_done) return;
            _done = true;
            Strength = _s;
            NoLanding = _n;
        }
    }
}
