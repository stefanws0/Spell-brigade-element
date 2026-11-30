namespace SpellBrigadeElements.Core;

/// <summary>Air's (Updraft's) numbers, filled from the config. Defaults are first guesses, to be tuned in game.</summary>
public sealed class AirTuning
{
    /// <summary>Seconds an Air hit keeps an enemy in the air.</summary>
    public float LiftSeconds { get; set; } = 0.8f;

    /// <summary>Peak height of a lift, in world units.</summary>
    public float LiftHeight { get; set; } = 1.6f;

    /// <summary>Extra damage airborne enemies take (0.2 = +20%). Lift-immune enemies (bosses) get it for the lift time instead.</summary>
    public float DamageTakenBonus { get; set; } = 0.2f;

    /// <summary>Radius of the landing thud, in world units.</summary>
    public float ThudRadius { get; set; } = 1.8f;

    /// <summary>Landing thud damage as a share of the hit that lifted the enemy.</summary>
    public float ThudDamage { get; set; } = 0.35f;

    /// <summary>After landing, an enemy can't be lifted again for this long (so fast spells can't pin it in the air).</summary>
    public float RelandImmunity { get; set; } = 2f;

    /// <summary>Air + Air: seconds added to the airtime by each juggle.</summary>
    public float JuggleExtraSeconds { get; set; } = 0.45f;

    /// <summary>Air + Air: each juggle raises the peak by this share of <see cref="LiftHeight"/>.</summary>
    public float JuggleExtraHeight { get; set; } = 0.5f;

    /// <summary>Air + Air: the juggle that turns into a slam (3 = the third hit in the air).</summary>
    public int JugglesForSlam { get; set; } = 3;

    /// <summary>Air + Air: seconds the slam takes to hit the ground.</summary>
    public float SlamFallSeconds { get; set; } = 0.18f;

    /// <summary>Air + Air: slam radius in world units.</summary>
    public float SlamRadius { get; set; } = 3.2f;

    /// <summary>Air + Air: slam damage as a share of the hit that triggered it.</summary>
    public float SlamDamage { get; set; } = 1.5f;

    /// <summary>An enemy takes at most one landing hit (thud or slam) per this many seconds, however many landings
    /// overlap it, so crowd damage doesn't grow with the crowd squared. 0 = off.</summary>
    public float LandingHitCooldown { get; set; } = 0.5f;

    /// <summary>A landing thud hits at most this many enemies, nearest first (0 = no limit).</summary>
    public int ThudMaxTargets { get; set; } = 6;

    /// <summary>An Air + Air slam hits at most this many enemies, nearest first (0 = no limit).</summary>
    public int SlamMaxTargets { get; set; } = 8;

    /// <summary>Thermal (Air + Fire): a burning enemy's lift peak is multiplied by this.</summary>
    public float ThermalHeight { get; set; } = 2f;

    /// <summary>Thermal: a burning enemy's airtime is multiplied by this (higher means longer up).</summary>
    public float ThermalAirtime { get; set; } = 1.3f;

    /// <summary>Lightning Rod (Air + Lightning): an Air + Lightning hit on an enemy that's already in the air calls the
    /// game's own lightning double strike on it, at this share of the hit's damage. 0 = off.</summary>
    public float RodStrikeDamage { get; set; } = 0.6f;

    /// <summary>Acid Rain (Air + Acid): seconds the acid puddle stays where the enemy lands. 0 = no puddle.</summary>
    public float AcidRainSeconds { get; set; } = 3f;

    /// <summary>Hailstone (Air + Ice): a chilled enemy stays up this much longer (frozen mid-air).</summary>
    public float HailExtraSeconds { get; set; } = 0.4f;

    /// <summary>Hailstone: a chilled enemy's landing hit is multiplied by this.</summary>
    public float HailThudFactor { get; set; } = 1.5f;

    /// <summary>Drop Zone (Air + Dark): a corrupted enemy's landing hit is multiplied by this.</summary>
    public float DropZoneThudFactor { get; set; } = 2f;

    /// <summary>Elites lift to this share of the height (the spec: half).</summary>
    public float EliteHeightFactor { get; set; } = 0.5f;

    /// <summary>At most this many enemies in the air at once.</summary>
    public int MaxAirborne { get; set; } = 60;
}
