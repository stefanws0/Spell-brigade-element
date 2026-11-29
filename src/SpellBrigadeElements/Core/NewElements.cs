namespace SpellBrigadeElements.Core;

/// <summary>
/// The mod's element numbers. The game's <c>ElementType</c> enum stops at 20 (DarkIce); new values start at 101 so a
/// future game update that adds its own elements after DarkIce can't collide with them. Phase 1 added Earth and
/// Earth + Earth, phase 2 adds Air (Wind in code: Updraft) and Air + Air (Juggle); the pairs follow later (see the spec).
/// </summary>
public static class NewElements
{
    public const int Earth = 101;
    public const int EarthDouble = 102;
    public const int Wind = 103;
    public const int WindDouble = 104;

    /// <summary>Highest vanilla <c>ElementType</c> value in game 1.3 (DarkIce).</summary>
    public const int LastVanilla = 20;

    public static readonly int[] All = { Earth, EarthDouble, Wind, WindDouble };

    public static bool IsNew(int value) => IsEarth(value) || IsWind(value);

    public static bool IsEarth(int value) => value == Earth || value == EarthDouble;

    public static bool IsWind(int value) => value == Wind || value == WindDouble;

    public static bool IsDouble(int value) => value == EarthDouble || value == WindDouble;

    public static string Name(int value) => value switch
    {
        Earth => "Earth",
        EarthDouble => "EarthDouble",
        Wind => "Wind",
        WindDouble => "WindDouble",
        _ => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    /// <summary>What players see: Wind is called Air in game.</summary>
    public static string DisplayName(int value) => value switch
    {
        Earth => "Earth",
        EarthDouble => "Earth + Earth",
        Wind => "Air",
        WindDouble => "Air + Air",
        _ => Name(value),
    };

    /// <summary>
    /// What a spell becomes when <paramref name="added"/> is infused on top of <paramref name="current"/>, for the
    /// cases this mod owns, or null to leave it to the game. None + Earth = Earth, Earth + Earth = EarthDouble, and the
    /// same for Wind. A new element on top of another element (or the reverse) has no pair yet: null, and the
    /// infusion generator never offers it.
    /// </summary>
    public static int? Combine(int current, int added)
    {
        if (added == Earth && current == 0) return Earth;
        if (added == Earth && current == Earth) return EarthDouble;
        if (added == Wind && current == 0) return Wind;
        if (added == Wind && current == Wind) return WindDouble;
        return null;
    }
}
