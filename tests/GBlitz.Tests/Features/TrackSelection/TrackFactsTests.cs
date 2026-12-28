using GBlitz.Features.TrackSelection;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.TrackSelection;

public sealed class TrackFactsTests
{
    [Fact]
    public void Facts_AreMeasured()
    {
        Assert.Equal(
            [
                ("LENGTH", "5.1 KM"),
                ("ANTI-GRAVITY", "NONE"),
                ("LEAPS", "1"),
                ("BOOSTER PADS", "NONE"),
            ],
            new TrackFacts(new Track(BlizzardPeak.Layout)).Lines
        );
        Assert.Equal(
            [
                ("LENGTH", "7.0 KM"),
                ("ANTI-GRAVITY", "3.2 KM"),
                ("LEAPS", "1"),
                ("BOOSTER PADS", "7"),
            ],
            new TrackFacts(new Track(DarkAbyss.Layout)).Lines
        );
    }
}
