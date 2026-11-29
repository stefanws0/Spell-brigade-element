using SpellBrigadeElements.Core;
using Xunit;

public class ArmorStacksTests
{
    [Fact]
    public void AddsUpToCapThenRefreshes()
    {
        var a = new ArmorStacks();
        Assert.Equal(1, a.Add(0f, 4f, 2));
        Assert.Equal(1, a.Add(1f, 4f, 2));
        Assert.Equal(0, a.Add(2f, 4f, 2));
        Assert.Equal(2, a.Count);
        // The oldest (expiring at 4) was refreshed to 6, so at 5.5 only the one from t=1 (expires 5) is gone.
        Assert.Equal(1, a.Expire(5.5f));
        Assert.Equal(1, a.Count);
    }

    [Fact]
    public void LowerCapDropsStacks()
    {
        var a = new ArmorStacks();
        for (var i = 0; i < 8; i++) a.Add(i * 0.1f, 4f, 8);
        Assert.Equal(-3, a.Add(1f, 4f, 5));
        Assert.Equal(5, a.Count);
    }

    [Fact]
    public void ExpireAndClear()
    {
        var a = new ArmorStacks();
        a.Add(0f, 1f, 5);
        a.Add(0f, 3f, 5);
        Assert.Equal(1, a.Expire(2f));
        Assert.Equal(1, a.Clear());
        Assert.Equal(0, a.Count);
    }
}
