namespace SpellBrigadeElements.Game;

using System;
using SpellBrigadeElements.Core;

/// <summary>The mod's element numbers as the game's <c>ElementType</c>, plus the placeholder stand-in.</summary>
internal static class Elements
{
    public static readonly ElementType Earth = (ElementType)NewElements.Earth;
    public static readonly ElementType EarthDouble = (ElementType)NewElements.EarthDouble;

    public static bool IsNew(ElementType e) => NewElements.IsNew((int)e);

    public static bool IsEarth(ElementType e) => NewElements.IsEarth((int)e);

    public static string Name(ElementType e) => NewElements.IsNew((int)e) ? NewElements.Name((int)e) : e.ToString();

    /// <summary>The vanilla element whose look Earth borrows until it has its own art (config Placeholder.StandInElement).</summary>
    public static ElementType StandIn(ElementType e)
    {
        if (!IsNew(e)) return e;
        var single = Enum.TryParse<ElementType>(ModConfig.StandInElement.Value, true, out var parsed) && (int)parsed > 0 &&
                     (int)parsed <= NewElements.LastVanilla
            ? parsed
            : ElementType.Fire;
        if (e != EarthDouble) return single;
        // Earth + Earth borrows the stand-in's double, so the card and popups still read as "double".
        return Enum.TryParse<ElementType>(single + "Double", out var dbl) ? dbl : single;
    }
}
