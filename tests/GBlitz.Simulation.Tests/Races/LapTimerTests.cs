using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Races;

public sealed class LapTimerTests
{
    private static readonly Track Track = new(BlizzardPeak.Layout);

    [Fact]
    public void FullLap_IsTimed_AndTheBestIsKept()
    {
        var timer = new LapTimer(Track, 0);

        DriveLap(timer, startSecond: 0, seconds: 40);
        DriveLap(timer, startSecond: 40, seconds: 30);
        DriveLap(timer, startSecond: 70, seconds: 35);

        Assert.Equal([40, 30, 35], timer.Laps.Select(lap => lap.TotalSeconds));
        Assert.Equal(30, timer.Best?.TotalSeconds);
    }

    [Fact]
    public void CrossingTheLineBackAndForth_IsNoLap()
    {
        var timer = new LapTimer(Track, 0);
        for (var i = 0; i < 10; i++)
        {
            timer.Update(Track.Wrap(-50), TimeSpan.FromSeconds(i));
            timer.Update(50, TimeSpan.FromSeconds(i));
        }

        Assert.Empty(timer.Laps);
    }

    [Fact]
    public void ShortcutOfLessThanHalfALap_StillCounts()
    {
        var timer = new LapTimer(Track, 0);
        timer.Update(Track.Length * 0.3f, TimeSpan.FromSeconds(10));
        timer.Update(Track.Length * 0.6f, TimeSpan.FromSeconds(11));
        timer.Update(Track.Length * 0.9f, TimeSpan.FromSeconds(20));
        timer.Update(5, TimeSpan.FromSeconds(25));

        Assert.Equal(25, Assert.Single(timer.Laps).TotalSeconds);
    }

    [Fact]
    public void JumpingAcrossMoreThanHalfTheTrack_CountsAsGoingBackwards()
    {
        var timer = new LapTimer(Track, 0);
        timer.Update(Track.Length * 0.8f, TimeSpan.FromSeconds(1));
        timer.Update(5, TimeSpan.FromSeconds(2));

        Assert.Empty(timer.Laps);
    }

    private static void DriveLap(LapTimer timer, int startSecond, int seconds)
    {
        for (var i = 1; i <= seconds; i++)
        {
            // a little beyond the line, by less than a glider moves in a step, but more than rounding adds up to
            var distance = Track.Wrap(Track.Length * i / seconds + 0.5f);
            timer.Update(distance, TimeSpan.FromSeconds(startSecond + i));
        }
    }
}
