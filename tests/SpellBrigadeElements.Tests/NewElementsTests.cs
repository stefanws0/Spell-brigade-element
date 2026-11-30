using SpellBrigadeElements.Core;
using Xunit;

public class NewElementsTests
{
    [Fact]
    public void NewValuesDontCollideWithTheGame()
    {
        foreach (var v in NewElements.All) Assert.True(v > NewElements.LastVanilla);
        Assert.Equal(NewElements.All.Length, new System.Collections.Generic.HashSet<int>(NewElements.All).Count);
    }

    [Theory]
    [InlineData(0, NewElements.Earth, NewElements.Earth)]
    [InlineData(NewElements.Earth, NewElements.Earth, NewElements.EarthDouble)]
    [InlineData(0, NewElements.Wind, NewElements.Wind)]
    [InlineData(NewElements.Wind, NewElements.Wind, NewElements.WindDouble)]
    [InlineData(1, NewElements.Earth, NewElements.EarthFire)]          // Fire spell + Earth card
    [InlineData(NewElements.Earth, 1, NewElements.EarthFire)]          // Earth spell + Fire card
    [InlineData(NewElements.Earth, 3, NewElements.EarthLightning)]
    [InlineData(6, NewElements.Earth, NewElements.EarthAcid)]
    [InlineData(NewElements.Earth, 10, NewElements.EarthIce)]
    [InlineData(15, NewElements.Earth, NewElements.EarthDark)]
    [InlineData(1, NewElements.Wind, NewElements.WindFire)]
    [InlineData(NewElements.Wind, 3, NewElements.WindLightning)]
    [InlineData(NewElements.Wind, 6, NewElements.WindAcid)]
    [InlineData(10, NewElements.Wind, NewElements.WindIce)]
    [InlineData(NewElements.Wind, 15, NewElements.WindDark)]
    [InlineData(NewElements.Earth, NewElements.Wind, NewElements.EarthWind)]
    [InlineData(NewElements.Wind, NewElements.Earth, NewElements.EarthWind)]
    public void Combines(int current, int added, int expected) => Assert.Equal(expected, NewElements.Combine(current, added));

    [Theory]
    [InlineData(NewElements.EarthDouble, NewElements.Earth)]
    [InlineData(NewElements.EarthDouble, 1)]
    [InlineData(NewElements.WindDouble, NewElements.Wind)]
    [InlineData(NewElements.EarthFire, NewElements.Earth)]  // a pair is full
    [InlineData(NewElements.EarthFire, 3)]
    [InlineData(NewElements.EarthWind, NewElements.Earth)]
    [InlineData(2, NewElements.Earth)]                       // FireDouble is full
    [InlineData(5, NewElements.Wind)]                        // FireLightning is full
    [InlineData(1, 3)]                                       // vanilla + vanilla: the game's
    [InlineData(0, 1)]
    public void OtherCombinationsAreLeftToTheGame(int current, int added) => Assert.Null(NewElements.Combine(current, added));

    [Fact]
    public void PairsKnowTheirParts()
    {
        Assert.Equal(1, NewElements.Partner(NewElements.EarthFire));
        Assert.Equal(15, NewElements.Partner(NewElements.WindDark));
        Assert.Equal(0, NewElements.Partner(NewElements.EarthWind));
        Assert.Equal(0, NewElements.Partner(NewElements.Earth));
        Assert.True(NewElements.IsEarth(NewElements.EarthIce));
        Assert.False(NewElements.IsWind(NewElements.EarthIce));
        Assert.True(NewElements.IsWind(NewElements.WindAcid));
        Assert.True(NewElements.IsEarth(NewElements.EarthWind) && NewElements.IsWind(NewElements.EarthWind));
        Assert.False(NewElements.IsPureEarth(NewElements.EarthFire));
        Assert.False(NewElements.IsDouble(NewElements.EarthFire));
        foreach (var v in NewElements.All)
        {
            Assert.True(NewElements.IsNew(v));
            Assert.Equal(NewElements.IsPair(v), NewElements.PairName(v) != null);
        }
    }

    [Fact]
    public void Names()
    {
        Assert.Equal("Air", NewElements.DisplayName(NewElements.Wind));
        Assert.Equal("Air + Air", NewElements.DisplayName(NewElements.WindDouble));
        Assert.Equal("Earth + Fire", NewElements.DisplayName(NewElements.EarthFire));
        Assert.Equal("Air + Ice", NewElements.DisplayName(NewElements.WindIce));
        Assert.Equal("Earth + Air", NewElements.DisplayName(NewElements.EarthWind));
        Assert.Equal("Magma", NewElements.PairName(NewElements.EarthFire));
        Assert.True(NewElements.IsDouble(NewElements.WindDouble));
        Assert.False(NewElements.IsEarth(NewElements.Wind));
    }
}
