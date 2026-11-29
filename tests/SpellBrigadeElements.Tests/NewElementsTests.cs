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
    public void EarthCombines(int current, int added, int expected) => Assert.Equal(expected, NewElements.Combine(current, added));

    [Theory]
    [InlineData(1, NewElements.Earth)] // Fire + Earth: no pair yet
    [InlineData(NewElements.EarthDouble, NewElements.Earth)]
    [InlineData(NewElements.Earth, 1)]
    [InlineData(0, 1)]
    public void OtherCombinationsAreLeftToTheGame(int current, int added) => Assert.Null(NewElements.Combine(current, added));
}
