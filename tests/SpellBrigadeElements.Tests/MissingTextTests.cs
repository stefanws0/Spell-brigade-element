using SpellBrigadeElements.Core;
using Xunit;

public class MissingTextTests
{
    [Theory]
    [InlineData("ELEMENT_114", "Drop Zone")]
    [InlineData("ELEMENT_106", "Fault Charge")]
    [InlineData("ELEMENT_101", "Earth")]
    [InlineData("ELEMENT_104", "Air + Air")]
    [InlineData("element_103", "Air")]
    public void ElementKeysGetOurNames(string key, string expected) => Assert.Equal(expected, MissingText.For(key));

    [Fact]
    public void EveryNewElementHasAName()
    {
        for (var id = NewElements.Earth; id <= NewElements.EarthWind; id++)
        {
            var text = MissingText.For($"ELEMENT_{id}");
            Assert.False(string.IsNullOrWhiteSpace(text));
            Assert.DoesNotContain(id.ToString(System.Globalization.CultureInfo.InvariantCulture), text!);
            Assert.False(string.IsNullOrWhiteSpace(MissingText.For($"ELEMENT_{id}_DESCRIPTION")));
        }
    }

    [Theory]
    [InlineData("ELEMENT_FIRE")]
    [InlineData("ELEMENT_5")]
    [InlineData("SPELL_1140")]
    [InlineData("ELEMENT_100")]
    [InlineData(null)]
    public void OtherKeysAreLeftAlone(string? key) => Assert.Null(MissingText.For(key));
}
