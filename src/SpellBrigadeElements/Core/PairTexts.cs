namespace SpellBrigadeElements.Core;

/// <summary>Shop card texts for the pairs. The Air thread fills in the Air pairs' twists here.</summary>
public static class PairTexts
{
    public static string Title(int pair)
    {
        var name = NewElements.PairName(pair);
        return name == null ? NewElements.DisplayName(pair) : $"{name} ({NewElements.DisplayName(pair)})";
    }

    public static string Description(int pair) => pair switch
    {
        NewElements.EarthFire =>
            "Burn and Aftershock. Magma: a burst on a burning enemy deals the rest of its burn at once and puts the fire out.",
        NewElements.EarthLightning =>
            "Lightning's chain and Aftershock. Fault Charge: each hit also cracks the ground under up to 2 enemies nearby.",
        NewElements.EarthAcid =>
            "Acid and Aftershock. Sinkhole: each burst leaves acid mud for 3 seconds; enemies standing in it keep getting acid.",
        NewElements.EarthIce =>
            "Chill and Aftershock. Shatter: bursts deal 50% more to chilled enemies and double to frozen ones, which breaks the freeze.",
        NewElements.EarthDark =>
            "Corruption and Aftershock. Dark Quake: bursts corrupt too, and never hit enemies that already fight for you.",
        NewElements.EarthWind =>
            "Aftershock and Updraft together: hits crack the ground and throw enemies into the air.",
        NewElements.WindFire =>
            "Burn and Updraft. Thermal: burning enemies fly twice as high, and their landing spreads burn to the enemies below.",
        NewElements.WindLightning =>
            "Lightning's chain and Updraft. Lightning Rod: hitting an enemy that's already in the air strikes it again with a double strike.",
        NewElements.WindAcid =>
            "Acid and Updraft. Acid Rain: lifted enemies land in a splash of acid that leaves a puddle for 3 seconds.",
        NewElements.WindIce =>
            "Chill and Updraft. Hailstone: chilled enemies freeze mid-air, then crash down 50% harder and chill everything they land on.",
        NewElements.WindDark =>
            "Corruption and Updraft. Drop Zone: corrupted enemies are dropped on their old allies for double landing damage.",
        _ => "",
    };
}
