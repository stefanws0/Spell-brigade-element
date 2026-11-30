namespace SpellBrigadeElements.Core;

using System.Text.RegularExpressions;

/// <summary>
/// Text for game localisation keys built from an element number the game doesn't know ("ELEMENT_114",
/// "ELEMENT_114_DESCRIPTION", ...). Null when the key isn't about one of the mod's elements.
/// </summary>
public static class MissingText
{
    private static readonly Regex Number = new(@"(?<![0-9])(1[0-9]{2})(?![0-9])", RegexOptions.CultureInvariant);

    public static string? For(string? key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        var m = Number.Match(key);
        if (!m.Success) return null;
        var id = int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        if (!NewElements.IsNew(id)) return null;
        var upper = key.ToUpperInvariant();
        if (upper.Contains("DESC") || upper.Contains("TOOLTIP") || upper.Contains("EFFECT"))
        {
            var d = PairTexts.Description(id);
            return d.Length > 0 ? d : NewElements.DisplayName(id);
        }

        return NewElements.PairName(id) ?? NewElements.DisplayName(id);
    }
}
