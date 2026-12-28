using GBlitz.Features.Gliders;
using GBlitz.Features.Race;
using GBlitz.Features.Tracks;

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
            (raven.ToSetup().Glider.Design, raven.ToSetup().Glider.Stats.Turbo)
        );
        Assert.Equal(
            (GliderRoster.ArcticEagle, 6f),
            (tuned.ToSetup().Glider.Design, tuned.ToSetup().Glider.Stats.Grip)
        );
    }

    [Fact]
    public void ATrack_StartsTheRaceRightAway_AndBlizzardPeakIsTheDefault()
    {
        var abyss = new RaceOptions { Track = "abyss" };

        Assert.True(abyss.IsDecided);
        Assert.Same(TrackRoster.DarkAbyss, abyss.ToSetup().Track);
        Assert.Same(TrackRoster.BlizzardPeak, new RaceOptions().ToSetup().Track);
    }
}
