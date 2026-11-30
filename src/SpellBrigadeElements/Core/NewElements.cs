namespace SpellBrigadeElements.Core;

/// <summary>
/// The mod's element numbers. The game's <c>ElementType</c> enum stops at 20 (DarkIce); new values start at 101 so a
/// future game update that adds its own elements after DarkIce can't collide with them. Phase 1 added Earth and
/// Earth + Earth, phase 2 Air (Wind in code: Updraft) and Air + Air (Juggle), phase 3 the pairs: Earth or Air with
/// each of the game's five elements, and Earth + Air.
/// </summary>
public static class NewElements
{
    public const int Earth = 101;
    public const int EarthDouble = 102;
    public const int Wind = 103;
    public const int WindDouble = 104;

    // Earth pairs
    public const int EarthFire = 105;      // Magma
    public const int EarthLightning = 106; // Fault Charge
    public const int EarthAcid = 107;      // Sinkhole
    public const int EarthIce = 108;       // Shatter
    public const int EarthDark = 109;      // Dark Quake

    // Air pairs (effects in AirLift, owned by the Air thread)
    public const int WindFire = 110;       // Thermal
    public const int WindLightning = 111;  // Lightning Rod
    public const int WindAcid = 112;       // Acid Rain
    public const int WindIce = 113;        // Hailstone
    public const int WindDark = 114;       // Drop Zone

    public const int EarthWind = 115;      // Eruption

    // The game's five single elements, as ElementType numbers.
    public const int Fire = 1;
    public const int Lightning = 3;
    public const int Acid = 6;
    public const int Ice = 10;
    public const int Dark = 15;

    /// <summary>Highest vanilla <c>ElementType</c> value in game 1.3 (DarkIce).</summary>
    public const int LastVanilla = 20;

    public static readonly int[] VanillaSingles = { Fire, Lightning, Acid, Ice, Dark };

    public static readonly int[] All =
    {
        Earth, EarthDouble, Wind, WindDouble,
        EarthFire, EarthLightning, EarthAcid, EarthIce, EarthDark,
        WindFire, WindLightning, WindAcid, WindIce, WindDark,
        EarthWind,
    };

    public static bool IsNew(int value) => value >= Earth && value <= EarthWind;

    /// <summary>Earth, Earth + Earth, an Earth pair or Earth + Air: everything that makes Aftershock cracks.</summary>
    public static bool IsEarth(int value) => value == Earth || value == EarthDouble || (value >= EarthFire && value <= EarthDark) || value == EarthWind;

    /// <summary>Air, Air + Air, an Air pair or Earth + Air: everything that lifts.</summary>
    public static bool IsWind(int value) => value == Wind || value == WindDouble || (value >= WindFire && value <= WindDark) || value == EarthWind;

    /// <summary>Only Earth and Earth + Earth (looks, texts and the Earth-only shop rules).</summary>
    public static bool IsPureEarth(int value) => value == Earth || value == EarthDouble;

    public static bool IsPureWind(int value) => value == Wind || value == WindDouble;

    public static bool IsDouble(int value) => value == EarthDouble || value == WindDouble;

    /// <summary>A new element with one of the game's elements (105-114), or Earth + Air (115).</summary>
    public static bool IsPair(int value) => value >= EarthFire && value <= EarthWind;

    public static bool IsVanillaSingle(int value) => value == Fire || value == Lightning || value == Acid || value == Ice || value == Dark;

    /// <summary>The game element inside a pair (Fire for Magma), or 0 for anything else, Earth + Air included.</summary>
    public static int Partner(int value) => value switch
    {
        EarthFire or WindFire => Fire,
        EarthLightning or WindLightning => Lightning,
        EarthAcid or WindAcid => Acid,
        EarthIce or WindIce => Ice,
        EarthDark or WindDark => Dark,
        _ => 0,
    };

    /// <summary>Earth or Air with one of the game's single elements, or null when there is no such pair.</summary>
    public static int? PairOf(int newSingle, int vanillaSingle)
    {
        var offset = vanillaSingle switch
        {
            Fire => 0,
            Lightning => 1,
            Acid => 2,
            Ice => 3,
            Dark => 4,
            _ => -1,
        };
        if (offset < 0) return null;
        if (newSingle == Earth) return EarthFire + offset;
        if (newSingle == Wind) return WindFire + offset;
        return null;
    }

    public static string Name(int value) => value switch
    {
        Earth => "Earth",
        EarthDouble => "EarthDouble",
        Wind => "Wind",
        WindDouble => "WindDouble",
        EarthFire => "EarthFire",
        EarthLightning => "EarthLightning",
        EarthAcid => "EarthAcid",
        EarthIce => "EarthIce",
        EarthDark => "EarthDark",
        WindFire => "WindFire",
        WindLightning => "WindLightning",
        WindAcid => "WindAcid",
        WindIce => "WindIce",
        WindDark => "WindDark",
        EarthWind => "EarthWind",
        _ => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    /// <summary>The pair's own name (Magma), or null for anything that isn't a pair.</summary>
    public static string? PairName(int value) => value switch
    {
        EarthFire => "Magma",
        EarthLightning => "Fault Charge",
        EarthAcid => "Sinkhole",
        EarthIce => "Shatter",
        EarthDark => "Dark Quake",
        WindFire => "Thermal",
        WindLightning => "Lightning Rod",
        WindAcid => "Acid Rain",
        WindIce => "Hailstone",
        WindDark => "Drop Zone",
        EarthWind => "Eruption",
        _ => null,
    };

    /// <summary>What players see: Wind is called Air in game.</summary>
    public static string DisplayName(int value) => value switch
    {
        Earth => "Earth",
        EarthDouble => "Earth + Earth",
        Wind => "Air",
        WindDouble => "Air + Air",
        EarthWind => "Earth + Air",
        _ when IsPair(value) => (IsEarth(value) ? "Earth + " : "Air + ") + VanillaName(Partner(value)),
        _ => Name(value),
    };

    public static string VanillaName(int value) => value switch
    {
        Fire => "Fire",
        Lightning => "Lightning",
        Acid => "Acid",
        Ice => "Ice",
        Dark => "Dark",
        _ => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    /// <summary>
    /// What a spell becomes when <paramref name="added"/> is infused on top of <paramref name="current"/>, for the
    /// cases this mod owns, or null to leave it to the game. None + Earth = Earth, Earth + Earth = Earth + Earth,
    /// Earth + Fire (either order) = Magma, Earth + Air (either order) = Earth + Air, and the same for Air.
    /// Doubles and pairs take nothing more, like the game's own.
    /// </summary>
    public static int? Combine(int current, int added)
    {
        if (added == Earth || added == Wind)
        {
            if (current == 0) return added;
            if (current == added) return added == Earth ? EarthDouble : WindDouble;
            if ((current == Earth && added == Wind) || (current == Wind && added == Earth)) return EarthWind;
            if (IsVanillaSingle(current)) return PairOf(added, current);
            return null;
        }

        if ((current == Earth || current == Wind) && IsVanillaSingle(added)) return PairOf(current, added);
        return null;
    }
}
