namespace SpellBrigadeElements.Core;

/// <summary>
/// Shop card descriptions in the game's own wording (English string table), so Earth and Air cards read like the
/// vanilla ones ("Infuse this Spell with Lightning."). The longer explanations stay in the tooltips.
/// </summary>
public static class CardTexts
{
    /// <summary>A spell without an element gets one: "Infuse this Spell with Earth."</summary>
    public static string First(string element, string hex) => $"Infuse this Spell with {Colored(element, hex)}.";

    /// <summary>
    /// A spell that already has an element: "Infuse this Fire Spell with Earth to make Magma." With
    /// <paramref name="more"/> (same element again): "Infuse this Earth Spell with more Earth to make Earth + Earth."
    /// </summary>
    public static string Second(string first, string firstHex, string second, string secondHex, string result, string resultHex, bool more) =>
        $"Infuse this {Colored(first, firstHex)} Spell with {(more ? "more " : "")}{Colored(second, secondHex)} to make {Colored(result, resultHex)}.";

    public static string Colored(string name, string hex)
    {
        if (string.IsNullOrEmpty(hex)) return $"<b>{name}</b>";
        return $"<b><color={(hex.StartsWith("#") ? hex : "#" + hex)}>{name}</color></b>";
    }
}
