namespace SpellBrigadeElements.Core;

/// <summary>Earth's numbers, filled from the config. Defaults are first guesses, to be tuned in game.</summary>
public sealed class EarthTuning
{
    /// <summary>Seconds from the hit to the crack's burst.</summary>
    public float CrackDelay { get; set; } = 1.0f;

    /// <summary>Burst radius in world units, around the cracked enemy's position.</summary>
    public float BurstRadius { get; set; } = 2.0f;

    /// <summary>Burst damage as a share of the hit that made the crack.</summary>
    public float BurstDamageFactor { get; set; } = 0.3f;

    /// <summary>Earth + Earth: seconds between the first and the second burst.</summary>
    public float SecondBurstDelay { get; set; } = 0.5f;

    /// <summary>Earth + Earth: the second burst's damage as a share of the first.</summary>
    public float SecondBurstFactor { get; set; } = 0.6f;

    /// <summary>The same enemy gets at most one new crack per this many seconds (fast spells would stack dozens).</summary>
    public float PerEnemyCooldown { get; set; } = 0.5f;

    /// <summary>After a burst hits an enemy, that enemy can't get a new crack for this many seconds (no chain reactions).</summary>
    public float BurstShield { get; set; } = 1.5f;

    /// <summary>An enemy takes at most one burst per this many seconds, however many cracks overlap it. Keeps Earth's
    /// damage growing with the crowd, not with the crowd squared. 0 turns the cap off.</summary>
    public float BurstHitCooldown { get; set; } = 0.45f;

    /// <summary>At most this many cracks waiting at once, across all enemies.</summary>
    public int MaxPendingCracks { get; set; } = 40;

    /// <summary>A burst hits at most this many enemies, nearest to the crack first. 0 = no limit.</summary>
    public int BurstMaxTargets { get; set; } = 4;

    /// <summary>Armor added per Stoneskin stack.</summary>
    public float ArmorPerStack { get; set; } = 2f;

    /// <summary>How long one Stoneskin stack lasts, in seconds.</summary>
    public float StackSeconds { get; set; } = 4f;

    public int MaxStacks { get; set; } = 5;

    /// <summary>Earth + Earth's higher stack cap.</summary>
    public int MaxStacksDouble { get; set; } = 8;
}
