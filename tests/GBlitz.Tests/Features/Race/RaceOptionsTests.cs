using GBlitz.Features.Gliders;
using GBlitz.Features.Race;

namespace GBlitz.Tests.Features.Race;

public sealed class RaceOptionsTests
{
    [Fact]
    public void WithoutOptions_ThePlayerChooses() => Assert.False(new RaceOptions().IsDecided);

    [Fact]
    public void AGliderOrTuning_StartsTheRaceRightAway()
    {
        var raven = new RaceOptions { Glider = "raven", Tune = "turbo+1" };
        var tuned = new RaceOptions { Tune = "grip+1" };

        Assert.True(raven.IsDecided && tuned.IsDecided);
        Assert.Equal(
            (GliderRoster.NightRaven, 7.5f),
            (raven.ToSetup().Design, raven.ToSetup().Stats.Turbo)
        );
        Assert.Equal(
            (GliderRoster.ArcticEagle, 6f),
            (tuned.ToSetup().Design, tuned.ToSetup().Stats.Grip)
        );
    }
}
