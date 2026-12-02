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

    /// <summary>Stoneskin: shield HP each burst that hits something adds.</summary>
    public float ShieldPerBurst { get; set; } = 40f;

    /// <summary>Stoneskin: most shield HP with Earth.</summary>
    public float MaxShield { get; set; } = 200f;

    /// <summary>Stoneskin: most shield HP with Earth + Earth.</summary>
    public float MaxShieldDouble { get; set; } = 320f;

    /// <summary>Stoneskin: seconds the shield holds after the last burst that added to it.</summary>
    public float ShieldHoldSeconds { get; set; } = 5f;

    /// <summary>Stoneskin: seconds the shield then takes to crumble away.</summary>
    public float ShieldFadeSeconds { get; set; } = 1.5f;

    // ---- pairs ----

    /// <summary>Magma (Earth + Fire): share of a burning enemy's remaining burn that a burst deals at once.</summary>
    public float MagmaBurnShare { get; set; } = 1f;

    /// <summary>Fault Charge (Earth + Lightning): extra cracks a hit opens under nearby enemies.</summary>
    public int FaultCracks { get; set; } = 2;

    /// <summary>Fault Charge: how far from the hit enemy the extra cracks can open.</summary>
    public float FaultRadius { get; set; } = 4f;

    /// <summary>Fault Charge: an extra crack's burst damage as a share of a normal crack's.</summary>
    public float FaultDamageShare { get; set; } = 0.5f;

    /// <summary>Sinkhole (Earth + Acid): seconds the acid mud stays after a burst.</summary>
    public float SinkholeSeconds { get; set; } = 3f;

    /// <summary>Shatter (Earth + Ice): burst damage multiplier on a chilled enemy.</summary>
    public float ShatterChilled { get; set; } = 1.5f;

    /// <summary>Shatter: burst damage multiplier on a frozen enemy (the burst also ends the freeze).</summary>
    public float ShatterFrozen { get; set; } = 2f;
}
