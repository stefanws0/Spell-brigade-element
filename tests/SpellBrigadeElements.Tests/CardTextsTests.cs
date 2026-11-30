using SpellBrigadeElements.Core;
using Xunit;

public class CardTextsTests
{
    [Fact]
    public void FirstInfusionUsesTheGameWording() =>
        Assert.Equal("Infuse this Spell with <b><color=#B07A3D>Earth</color></b>.", CardTexts.First("Earth", "B07A3D"));

    [Fact]
    public void SecondInfusionNamesTheResult() =>
        Assert.Equal("Infuse this <b><color=#FF0000>Fire</color></b> Spell with <b><color=#B07A3D>Earth</color></b> to make <b><color=#FF0000>Magma</color></b>.",
            CardTexts.Second("Fire", "#FF0000", "Earth", "B07A3D", "Magma", "#FF0000", false));

    [Fact]
    public void SameElementAgainSaysMore() =>
        Assert.Contains("Spell with more <b><color=#9EBF8A>Air</color></b> to make", CardTexts.Second("Air", "9EBF8A", "Air", "9EBF8A", "Air + Air", "9EBF8A", true));

    [Fact]
    public void MissingColourStillBold() => Assert.Equal("<b>Air</b>", CardTexts.Colored("Air", ""));
}
