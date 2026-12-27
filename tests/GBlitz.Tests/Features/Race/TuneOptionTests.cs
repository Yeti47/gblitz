using GBlitz.Features.Race;
using GBlitz.Simulation.Gliders;

namespace GBlitz.Tests.Features.Race;

public sealed class TuneOptionTests
{
    [Fact]
    public void Changes_AreAppliedWithTheirCosts()
    {
        var stats = TuneOption.Apply(GliderStats.Balanced, "speed+1.5, Grip-0.5");

        // grip: 5 - 1.5 * 0.25 - 0.5; speed: 5 + 1.5 + 0.5 * 0.25
        Assert.Equal((6.625f, 4.125f), (stats.MaxSpeed, stats.Grip));
    }

    [Fact]
    public void Nothing_ChangesNothing() =>
        Assert.Equal(GliderStats.Balanced, TuneOption.Apply(GliderStats.Balanced, ""));

    [Theory]
    [InlineData("speed")]
    [InlineData("wings+1")]
    [InlineData("grip+much")]
    [InlineData("grip+9")]
    [InlineData("grip+2.5")]
    [InlineData("speed+1.5,speed+1")]
    [InlineData("durability+2,grip+2,speed+2.4")] // aerodynamics pays for all three
    public void Mistakes_AreExplained(string changes)
    {
        var error = Assert.Throws<FormatException>(() =>
            TuneOption.Apply(GliderStats.Balanced, changes)
        );

        Assert.Contains(changes, error.Message);
    }
}
