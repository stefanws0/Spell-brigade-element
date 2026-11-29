using SpellBrigadeElements.Core;
using Xunit;

public class NewElementsTests
{
    [Fact]
    public void NewValuesDoNotCollideWithVanilla()
    {
        foreach (var v in NewElements.All) Assert.True(v > NewElements.LastVanilla);
    }

    [Theory]
    [InlineData(0, NewElements.Earth, NewElements.Earth)]
    [InlineData(NewElements.Earth, NewElements.Earth, NewElements.EarthDouble)]
    [InlineData(0, NewElements.Wind, NewElements.Wind)]
    [InlineData(NewElements.Wind, NewElements.Wind, NewElements.WindDouble)]
    public void EarthCombines(int current, int added, int expected) => Assert.Equal(expected, NewElements.Combine(current, added));

    [Theory]
    [InlineData(1, NewElements.Earth)] // Fire + Earth: no pair yet
    [InlineData(NewElements.EarthDouble, NewElements.Earth)]
    [InlineData(NewElements.Earth, 1)]
    [InlineData(0, 1)]
    [InlineData(NewElements.Earth, NewElements.Wind)] // Earth + Air: Eruption comes with the pairs
    [InlineData(NewElements.Wind, NewElements.Earth)]
    [InlineData(NewElements.WindDouble, NewElements.Wind)]
    [InlineData(1, NewElements.Wind)]
    public void OtherCombinationsAreLeftToTheGame(int current, int added) => Assert.Null(NewElements.Combine(current, added));
}

public class DisplayNameTests
{
    [Fact]
    public void WindIsCalledAir()
    {
        Assert.Equal("Air", NewElements.DisplayName(NewElements.Wind));
        Assert.Equal("Air + Air", NewElements.DisplayName(NewElements.WindDouble));
        Assert.True(NewElements.IsDouble(NewElements.WindDouble));
        Assert.False(NewElements.IsEarth(NewElements.Wind));
    }
}
