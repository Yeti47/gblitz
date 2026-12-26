using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Races;

public sealed class TimeTrialTests
{
    private static readonly GliderTuning Tuning = new();
    private static readonly Track Track = new(FrostlineRing.Layout);

    [Fact]
    public void Countdown_HoldsTheGlider_AndDoesNotCount()
    {
        var race = new TimeTrial(Track, Tuning);
        var start = race.Glider.Position;
        Assert.Equal(3, race.Countdown);

        for (var i = 0; i < 2 * TimeTrial.StepRate; i++)
        {
            race.Step(new GliderInput(Throttle: 1));
        }

        Assert.Equal(RacePhase.Countdown, race.Phase);
        Assert.Equal(1, race.Countdown);
        Assert.Equal(start, race.Glider.Position);
        Assert.Equal(TimeSpan.Zero, race.Time);
    }

    [Fact]
    public void Autopilot_FinishesTheRace_WithoutFalling()
    {
        var race = Drive(out var log);

        Assert.True(race.Phase == RacePhase.Finished, log);
        Assert.Equal(3, race.LapTimes.Count);
        Assert.True(race.Glider.Falls == 0, log);
        Assert.True(race.Glider.ImpactCount == 9, log); // three landings per lap, and nothing else
        Assert.Equal(1, race.Glider.Hull.Health);
        Assert.Equal(0, race.Glider.SideThrust.Uses);
        Assert.InRange(race.BestLap!.Value.TotalSeconds, 25, 60);
        Assert.Equal(race.Time, race.LapTimes.Aggregate(TimeSpan.Zero, (sum, lap) => sum + lap));
        TestContext.Current.TestOutputHelper?.WriteLine(log);
    }

    [Fact]
    public void FirstLap_UnlocksTheTurbo()
    {
        var race = new TimeTrial(Track, Tuning);
        var pilot = new Autopilot(Track, Tuning);
        while (race.LapTimes.Count == 0)
        {
            Assert.False(race.Glider.Turbo.IsUnlocked);
            race.Step(pilot.Decide(race.Glider) with { Turbo = true });
        }

        Assert.True(race.Glider.Turbo.IsUnlocked);
        Assert.Equal(0, race.Glider.Turbo.Uses);
        race.Step(default);
        race.Step(new GliderInput(Turbo: true));

        Assert.True(race.Glider.Turbo.IsActive);
    }

    [Fact]
    public void DestroyedGlider_EndsTheRace_AndStopsTheClock()
    {
        var race = new TimeTrial(Track, Tuning);
        for (var i = 0; i < 120 * TimeTrial.StepRate && race.Phase != RacePhase.Destroyed; i++)
        {
            // a pilot who never lets go of anything
            race.Step(new GliderInput(Steer: 1, Throttle: 1));
        }

        Assert.Equal(RacePhase.Destroyed, race.Phase);
        TestContext.Current.TestOutputHelper?.WriteLine($"after {race.Time}");
        var time = race.Time;

        race.Step(new GliderInput(Throttle: 1));

        Assert.Equal(time, race.Time);
        Assert.Equal(RacePhase.Destroyed, race.Phase);
    }

    [Fact]
    public void FinishedRace_CannotBeLostAnymore()
    {
        var race = Drive(out _);

        for (var i = 0; i < 10 * TimeTrial.StepRate; i++)
        {
            race.Step(new GliderInput(Steer: 1));
        }

        Assert.Equal(RacePhase.Finished, race.Phase);
        Assert.Equal(1, race.Glider.Hull.Health);
    }

    [Fact]
    public void SameInputs_LeadToExactlyTheSameRace()
    {
        var first = Drive(out _);
        var second = Drive(out _);

        Assert.Equal(first.Time, second.Time);
        Assert.Equal(first.Glider.Position, second.Glider.Position);
        Assert.Equal(first.LapTimes, second.LapTimes);
    }

    private static TimeTrial Drive(out string log)
    {
        var race = new TimeTrial(Track, Tuning);
        var pilot = new Autopilot(Track, Tuning);
        var events = new List<string>();
        var falls = 0;
        var airborne = false;
        var topSpeed = 0f;
        for (var i = 0; i < 200 * TimeTrial.StepRate && race.Phase != RacePhase.Finished; i++)
        {
            race.Step(pilot.Decide(race.Glider));
            var glider = race.Glider;
            topSpeed = MathF.Max(topSpeed, glider.Speed);
            if (glider.Scraping != 0)
            {
                events.Add($"{race.Time.TotalSeconds:F2}s @{glider.Distance:F0}m rail");
            }

            if (glider.Falls != falls || glider.IsAirborne != airborne)
            {
                events.Add(
                    $"{race.Time.TotalSeconds:F1}s @{glider.Distance:F0}m {glider.Speed:F0}m/s air={glider.IsAirborne} falls={glider.Falls}"
                );
                (falls, airborne) = (glider.Falls, glider.IsAirborne);
            }
        }

        log =
            $"{race.Phase} laps {string.Join(", ", race.LapTimes.Select(lap => $"{lap.TotalSeconds:F2}"))}, top {topSpeed:F0} m/s, length {Track.Length:F0} m\n{string.Join("\n", events.Take(24))}";
        return race;
    }
}
