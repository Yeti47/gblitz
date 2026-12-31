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
        // the last one isn't offered to players yet
        TrackDesign[] tracks = [.. TrackRoster.All, TrackRoster.GlorysAscent];

        Assert.Distinct(tracks.Select(track => track.Music));
        Assert.All(tracks, track =>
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

        Assert.Equal(1, abyss.DaylightAt(0, distance: 0));
        Assert.True(abyss.DaylightAt(-60, distance: 0) < 1);
        Assert.InRange(abyss.DaylightAt(-200, distance: 0), 0.05f, 0.3f);
        Assert.Equal(1, TrackRoster.BlizzardPeak.DaylightAt(-200, distance: 0));
    }

    [Fact]
    public void Daylight_FadesInCaves()
    {
        var peak = TrackRoster.BlizzardPeak;
        var (start, end) = peak.Caves.Single();

        Assert.Equal(1, peak.DaylightAt(200, start - 1));
        Assert.InRange(peak.DaylightAt(200, (start + end) / 2), 0.1f, 0.5f);
        Assert.Equal(1, peak.DaylightAt(200, end + 1));
    }
}
