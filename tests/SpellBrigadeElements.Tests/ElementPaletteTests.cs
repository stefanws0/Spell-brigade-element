using SpellBrigadeElements.Core;
using Xunit;

public class ElementPaletteTests
{
    [Theory]
    [InlineData(5.99f, 5.09f, 0.59f)] // the plain clap's HDR gold
    [InlineData(3.0f, 1.13f, 0.02f)]  // fire orange
    [InlineData(1f, 1f, 1f)]          // white
    [InlineData(0.2f, 0.4f, 0.9f)]    // a blue
    public void Earth_is_brown_and_red_leads(float r, float g, float b)
    {
        var (nr, ng, nb) = ElementPalette.Earth(r, g, b);
        Assert.True(nr > ng && ng > nb, $"{nr},{ng},{nb}");
        Assert.True(nb > 0f); // not a saturated orange
    }

    [Fact]
    public void Earth_cuts_glow()
    {
        var (nr, _, _) = ElementPalette.Earth(6f, 5f, 0.6f);
        Assert.InRange(nr, 0.8f, 1.6f);
    }

    [Fact]
    public void Black_stays_black()
    {
        Assert.Equal((0f, 0f, 0f), ElementPalette.Earth(0f, 0f, 0f));
    }

    [Fact]
    public void Darker_input_stays_darker()
    {
        var (a, _, _) = ElementPalette.Earth(0.9f, 0.7f, 0.1f);
        var (b, _, _) = ElementPalette.Earth(0.3f, 0.23f, 0.03f);
        Assert.True(b < a);
    }
}

public class ElementPaletteIsEarthTests
{
    [Theory]
    [InlineData(5.99f, 5.09f, 0.59f)]
    [InlineData(3.0f, 1.13f, 0.02f)]
    [InlineData(0.2f, 0.4f, 0.9f)]
    public void Mapped_colours_are_recognised_and_originals_are_not(float r, float g, float b)
    {
        Assert.False(ElementPalette.IsEarth(r, g, b));
        var (nr, ng, nb) = ElementPalette.Earth(r, g, b);
        Assert.True(ElementPalette.IsEarth(nr, ng, nb));
    }
}
