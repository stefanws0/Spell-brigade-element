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
        NewElements.WindFire => "Burn and Updraft: hits burn and throw enemies into the air.",
        NewElements.WindLightning => "Lightning's chain and Updraft: hits chain and throw enemies into the air.",
        NewElements.WindAcid => "Acid and Updraft: hits corrode and throw enemies into the air.",
        NewElements.WindIce => "Chill and Updraft: hits chill and throw enemies into the air.",
        NewElements.WindDark => "Corruption and Updraft: hits corrupt and throw enemies into the air.",
        _ => "",
    };
}
