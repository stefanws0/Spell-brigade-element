using SpellBrigadeElements.Core;
using Xunit;

public class AirPaletteTests
{
    [Theory]
    [InlineData(6f, 5f, 0.6f)]   // plain spell gold at 6x
    [InlineData(0.9f, 0.7f, 0.1f)]
    [InlineData(0.2f, 0.4f, 1f)] // blue
    [InlineData(1f, 0.1f, 0.1f)] // red
    public void MapsIntoAirAndIsRecognised(float r, float g, float b)
    {
        Assert.False(ElementPalette.IsAir(r, g, b) && (r != g || g != b));
        var (nr, ng, nb) = ElementPalette.Air(r, g, b);
        Assert.True(ElementPalette.IsAir(nr, ng, nb), $"({nr}, {ng}, {nb}) not Air");
        Assert.True(ng >= nr && ng >= nb, "green leads");
    }

    [Fact]
    public void GlowIsCutButKept()
    {
        var (_, g, _) = ElementPalette.Air(6f, 5f, 0.6f);
        Assert.InRange(g, 1.2f, 3.5f);
    }

    [Fact]
    public void BlackStaysBlack() => Assert.Equal((0f, 0f, 0f), ElementPalette.Air(0f, 0f, 0f));

    [Fact]
    public void AirIsNotEarth()
    {
        var (r, g, b) = ElementPalette.Air(0.9f, 0.7f, 0.1f);
        Assert.False(ElementPalette.IsEarth(r, g, b));
    }
}
