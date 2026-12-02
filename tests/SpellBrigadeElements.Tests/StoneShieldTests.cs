using SpellBrigadeElements.Core;
using Xunit;

public class StoneShieldTests
{
    [Fact]
    public void AddsUpToCap()
    {
        var s = new StoneShield();
        s.Add(0f, 40f, 100f);
        s.Add(0.1f, 40f, 100f);
        s.Add(0.2f, 40f, 100f);
        Assert.Equal(100f, s.Value);
        Assert.Equal(100f, s.Cap);
    }

    [Fact]
    public void AbsorbsBeforeHealth()
    {
        var s = new StoneShield();
        s.Add(0f, 50f, 200f);
        Assert.Equal(0f, s.Absorb(30f));
        Assert.Equal(20f, s.Value);
        Assert.Equal(15f, s.Absorb(35f));
        Assert.Equal(0f, s.Value);
        Assert.Equal(10f, s.Absorb(10f));
    }

    [Fact]
    public void HoldsThenFades()
    {
        var s = new StoneShield();
        s.Add(0f, 100f, 200f);
        s.Tick(4f, 5f, 2f);
        Assert.Equal(100f, s.Value);
        s.Tick(6f, 5f, 2f);
        Assert.Equal(50f, s.Value, 3);
        s.Tick(8f, 5f, 2f);
        Assert.Equal(0f, s.Value);
    }

    [Fact]
    public void TopUpRestartsHold()
    {
        var s = new StoneShield();
        s.Add(0f, 100f, 200f);
        s.Tick(5.5f, 5f, 2f);
        Assert.Equal(75f, s.Value, 3);
        s.Add(5.5f, 10f, 200f);
        s.Tick(10f, 5f, 2f);
        Assert.Equal(85f, s.Value, 3);
    }

    [Fact]
    public void LowerCapTrims()
    {
        var s = new StoneShield();
        s.Add(0f, 300f, 320f);
        s.Add(1f, 0f, 200f);
        Assert.Equal(200f, s.Value);
    }
}
