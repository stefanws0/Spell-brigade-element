namespace SpellBrigadeElements.Core;

/// <summary>
/// The mod's element numbers. The game's <c>ElementType</c> enum stops at 20 (DarkIce); new values start at 101 so a
/// future game update that adds its own elements after DarkIce can't collide with them. Phase 1 only adds Earth and
/// Earth + Earth; Wind and the pairs follow in later phases (see the spec).
/// </summary>
public static class NewElements
{
    public const int Earth = 101;
    public const int EarthDouble = 102;

    /// <summary>Highest vanilla <c>ElementType</c> value in game 1.3 (DarkIce).</summary>
    public const int LastVanilla = 20;

    public static readonly int[] All = { Earth, EarthDouble };

    public static bool IsNew(int value) => value == Earth || value == EarthDouble;

    public static bool IsEarth(int value) => value == Earth || value == EarthDouble;

    public static string Name(int value) => value switch
    {
        Earth => "Earth",
        EarthDouble => "EarthDouble",
        _ => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };

    /// <summary>
    /// What a spell becomes when <paramref name="added"/> is infused on top of <paramref name="current"/>, for the
    /// cases this mod owns, or null to leave it to the game. None + Earth = Earth, Earth + Earth = EarthDouble.
    /// Earth on top of a vanilla element (or the reverse) has no pair yet in phase 1: null, and the infusion
    /// generator never offers it.
    /// </summary>
    public static int? Combine(int current, int added)
    {
        if (added == Earth && current == 0) return Earth;
        if (added == Earth && current == Earth) return EarthDouble;
        return null;
    }
}
