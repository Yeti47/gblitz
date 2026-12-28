using GBlitz.Features.Factions;
using GBlitz.Features.Tracks;

namespace GBlitz.Tests.Features.Tracks;

public sealed class TrackRosterTests
{
    [Fact]
    public void Tracks_AreFoundByAPartOfTheirName()
    {
        Assert.Same(TrackRoster.BlizzardPeak, TrackRoster.Find("blizzard"));
        Assert.Same(TrackRoster.DarkAbyss, TrackRoster.Find("Dark Abyss"));
    }

    [Fact]
    public void UnknownTrack_IsAnError_ThatNamesTheOthers()
    {
        var error = Assert.Throws<ArgumentException>(() => TrackRoster.Find("moon"));

        Assert.Contains("Blizzard Peak, Dark Abyss", error.Message);
    }

    [Fact]
    public void BothTracks_BelongToTheTalonFederation() =>
        Assert.All(TrackRoster.All, track => Assert.Same(TalonFederation.Faction, track.Faction));

    [Fact]
    public void EveryTrack_HasItsOwnMusic()
    {
        Assert.Distinct(TrackRoster.All.Select(track => track.Music));
        Assert.All(TrackRoster.All, track =>
            Assert.True(
                File.Exists(Path.Combine(AppContext.BaseDirectory, "Assets", track.Music)),
                track.Music
            )
        );
    }

    [Fact]
    public void EveryName_IsRecorded() =>
        Assert.All(TrackRoster.All, track =>
            Assert.True(
                File.Exists(Path.Combine(AppContext.BaseDirectory, "Assets", track.Callout)),
                track.Callout
            )
        );

    [Fact]
    public void Daylight_FadesOnlyBelowTheGround()
    {
        var abyss = TrackRoster.DarkAbyss;

        Assert.Equal(1, abyss.DaylightAt(0));
        Assert.True(abyss.DaylightAt(-60) < 1);
        Assert.InRange(abyss.DaylightAt(-200), 0.05f, 0.3f);
        Assert.Equal(1, TrackRoster.BlizzardPeak.DaylightAt(-200));
    }
}
