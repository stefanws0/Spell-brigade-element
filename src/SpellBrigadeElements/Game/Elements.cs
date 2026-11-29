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
        var configured = IsWind(e) ? ModConfig.AirStandInElement.Value : ModConfig.StandInElement.Value;
        var single = Enum.TryParse<ElementType>(configured, true, out var parsed) && (int)parsed > 0 &&
                     (int)parsed <= NewElements.LastVanilla
            ? parsed
            : ElementType.Fire;
        if (!NewElements.IsDouble((int)e)) return single;
        // Earth + Earth (and Air + Air) borrows the stand-in's double, so the card and popups still read as "double".
        return Enum.TryParse<ElementType>(single + "Double", out var dbl) ? dbl : single;
    }
}
