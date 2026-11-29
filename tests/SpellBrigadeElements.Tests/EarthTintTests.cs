using SpellBrigadeElements.Core;
using Xunit;

public class EarthTintTests
{
    [Fact]
    public void FireOrangeBecomesDarkerOchreBrown()
    {
        var (r, g, b) = EarthTint.Apply(255, 110, 30); // bright Fire orange
        Assert.True(r > g && g > b, $"{r},{g},{b} should be warm (r>g>b)");
        Assert.InRange(r, 150, 215);                  // darker than the source
        Assert.InRange(g / (float)r, 0.6f, 0.85f);    // ochre, not red
    }

    [Fact]
    public void DarkOutlinesStayDarkAndHighlightsStayLight()
    {
        var dark = EarthTint.Apply(20, 10, 5);
        var light = EarthTint.Apply(250, 250, 250);
        Assert.True(dark.r < 40);
        Assert.True(light.r > 230 && light.b < light.r);
    }

    [Fact]
    public void KeepsContrastBetweenShades()
    {
        var a = EarthTint.Apply(255, 140, 40);
        var b = EarthTint.Apply(120, 50, 10);
        Assert.True(a.r - b.r > 80);
    }
}
