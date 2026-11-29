using SpellBrigadeElements.Core;
using Xunit;

public class DecalTexturesTests
{
    [Fact]
    public void CrackHasSolidCentreAndEmptyCorners()
    {
        Assert.Equal(1f, DecalTextures.CrackAlpha(32, 32, 65));
        Assert.Equal(0f, DecalTextures.CrackAlpha(0, 0, 65));
    }

    [Fact]
    public void RingIsBrightNearTheEdge()
    {
        Assert.True(DecalTextures.RingAlpha(32 + 27, 32, 65) > 0.8f);
        Assert.True(DecalTextures.RingAlpha(32, 32, 65) < 0.1f);
        Assert.Equal(0f, DecalTextures.RingAlpha(0, 0, 65));
    }

    [Fact]
    public void AlphaStaysInRange()
    {
        for (var y = 0; y < 64; y++)
        for (var x = 0; x < 64; x++)
        {
            var c = DecalTextures.CrackAlpha(x, y, 64);
            var r = DecalTextures.RingAlpha(x, y, 64);
            Assert.InRange(c, 0f, 1f);
            Assert.InRange(r, 0f, 1f);
        }
    }
}
