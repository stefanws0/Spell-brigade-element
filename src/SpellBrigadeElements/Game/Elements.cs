namespace SpellBrigadeElements.Game;

using System;
using SpellBrigadeElements.Core;

/// <summary>The mod's element numbers as the game's <c>ElementType</c>, plus the placeholder stand-in.</summary>
internal static class Elements
{
    public static readonly ElementType Earth = (ElementType)NewElements.Earth;
    public static readonly ElementType EarthDouble = (ElementType)NewElements.EarthDouble;
    public static readonly ElementType Wind = (ElementType)NewElements.Wind;
    public static readonly ElementType WindDouble = (ElementType)NewElements.WindDouble;

    public static bool IsNew(ElementType e) => NewElements.IsNew((int)e);

    public static bool IsEarth(ElementType e) => NewElements.IsEarth((int)e);

    public static bool IsWind(ElementType e) => NewElements.IsWind((int)e);

    public static bool IsPureEarth(ElementType e) => NewElements.IsPureEarth((int)e);

    public static bool IsPureWind(ElementType e) => NewElements.IsPureWind((int)e);

    /// <summary>Earth or Air with a game element (105-114); Earth + Air is not one of these.</summary>
    public static bool IsVanillaPair(ElementType e) => NewElements.Partner((int)e) != 0;

    /// <summary>The game element inside a pair (Fire for Magma), or None.</summary>
    public static ElementType Partner(ElementType e) => (ElementType)NewElements.Partner((int)e);

    /// <summary>Earth's UI look (ochre colour, brown icons): Earth, Earth + Earth and Earth + Air.</summary>
    public static bool LooksEarth(ElementType e) => NewElements.IsPureEarth((int)e) || (int)e == NewElements.EarthWind;

    /// <summary>Air's UI look (sage green): Air and Air + Air. Pairs show their game element's look.</summary>
    public static bool LooksWind(ElementType e) => NewElements.IsPureWind((int)e);

    /// <summary>The name players see (Wind is "Air").</summary>
    public static string DisplayName(ElementType e) => NewElements.IsNew((int)e) ? NewElements.DisplayName((int)e) : e.ToString();

    public static string Name(ElementType e) => NewElements.IsNew((int)e) ? NewElements.Name((int)e) : e.ToString();

    /// <summary>
    /// The vanilla element whose look a new element borrows until it has its own art (config Placeholder.StandInElement
    /// for Earth, Placeholder.AirStandInElement for Air).
    /// </summary>
    public static ElementType StandIn(ElementType e)
    {
        if (!IsNew(e)) return e;
        // Earth + Fire borrows Fire: its damage numbers, icons and frame are Fire's, its effect Earth's and Fire's.
        if (IsVanillaPair(e)) return Partner(e);
        var configured = IsPureWind(e) ? ModConfig.AirStandInElement.Value : ModConfig.StandInElement.Value;
        var single = Enum.TryParse<ElementType>(configured, true, out var parsed) && (int)parsed > 0 &&
                     (int)parsed <= NewElements.LastVanilla
            ? parsed
            : ElementType.Fire;
        if (!NewElements.IsDouble((int)e)) return single;
        // Earth + Earth (and Air + Air) borrows the stand-in's double, so the card and popups still read as "double".
        return Enum.TryParse<ElementType>(single + "Double", out var dbl) ? dbl : single;
    }
}
