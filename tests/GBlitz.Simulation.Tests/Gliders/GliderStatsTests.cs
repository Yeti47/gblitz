using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Gliders;

public sealed class GliderStatsTests
{
    private static readonly GliderStats Balanced = GliderStats.Balanced;

    public static TheoryData<GliderStat> Stats => [.. Enum.GetValues<GliderStat>()];

    [Fact]
    public void BalancedStats_HandleLikeAnUnchangedGlider() =>
        Assert.Equal(new GliderTuning(), Balanced.ToTuning());

    [Theory]
    // the table in docs/stats.md: stat, opposite, and the opposite's neighbours
    [InlineData(
        GliderStat.Durability,
        GliderStat.Aerodynamics,
        GliderStat.Acceleration,
        GliderStat.Turbo
    )]
    [InlineData(
        GliderStat.MaxSpeed,
        GliderStat.Acceleration,
        GliderStat.Grip,
        GliderStat.Aerodynamics
    )]
    [InlineData(GliderStat.Turbo, GliderStat.Grip, GliderStat.Durability, GliderStat.Acceleration)]
    [InlineData(
        GliderStat.Aerodynamics,
        GliderStat.Durability,
        GliderStat.Grip,
        GliderStat.MaxSpeed
    )]
    [InlineData(
        GliderStat.Acceleration,
        GliderStat.MaxSpeed,
        GliderStat.Durability,
        GliderStat.Turbo
    )]
    [InlineData(GliderStat.Grip, GliderStat.Turbo, GliderStat.MaxSpeed, GliderStat.Aerodynamics)]
    public void Raising_CostsTheOppositeHalf_AndItsNeighborsAQuarter(
        GliderStat stat,
        GliderStat opposite,
        GliderStat neighbor,
        GliderStat otherNeighbor
    )
    {
        Assert.True(Balanced.TryShift(stat, 1, out var stats));

        Assert.Equal(6, stats[stat]);
        Assert.Equal(4.5f, stats[opposite]);
        Assert.Equal(4.75f, stats[neighbor]);
        Assert.Equal(4.75f, stats[otherNeighbor]);
        Assert.Equal(Balanced.Total, stats.Total);
    }

    [Fact]
    public void NoSeriesOfShifts_ChangesTheTotal()
    {
        var random = new Random(1);
        var stats = Balanced;
        var shifts = 0;
        for (var i = 0; i < 2000; i++)
        {
            shifts += stats.TryShift((GliderStat)random.Next(6), random.Next(-4, 5) / 2f, out stats)
                ? 1
                : 0;
        }

        Assert.True(shifts > 200, $"{shifts}");
        Assert.Equal(Balanced.Total, stats.Total, tolerance: 0.01f);
    }

    [Fact]
    public void ShiftBeyondTheLimits_ChangesNothing()
    {
        Assert.False(Balanced.TryShift(GliderStat.Grip, 6, out var stats));
        Assert.Equal(Balanced, stats);
        Assert.False(Balanced.TryShift(GliderStat.Grip, float.NaN, out _));
        Assert.True(Balanced.TryShift(GliderStat.Grip, 5, out _));

        stats = Balanced;
        Assert.False(stats.TryShift(GliderStat.Grip, 6, out stats));
        Assert.Equal(Balanced, stats);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(-2, true)]
    [InlineData(2.25f, false)]
    [InlineData(-2.25f, false)]
    public void Tuning_IsLimitedToTwoPoints(float points, bool isAllowed)
    {
        Assert.True(Balanced.TryShift(GliderStat.Turbo, points, out var stats));

        Assert.Equal(isAllowed, stats.IsTuningOf(Balanced));
    }

    [Fact]
    public void Tuning_LimitsStatsThatPayForOthers()
    {
        Assert.True(Balanced.TryShift(GliderStat.Durability, 2, out var stats));
        Assert.True(stats.TryShift(GliderStat.Grip, 2, out stats));
        Assert.True(stats.TryShift(GliderStat.MaxSpeed, 2, out stats));

        Assert.Equal(3, stats.Aerodynamics);
        Assert.True(stats.IsTuningOf(Balanced));

        Assert.True(stats.TryShift(GliderStat.MaxSpeed, 0.5f, out stats));
        Assert.False(stats.IsTuningOf(Balanced));
    }

    [Fact]
    public void HigherStats_AreBetterAtWhatTheyStandFor()
    {
        var weak = new GliderStats(2, 2, 2, 2, 2, 2).ToTuning();
        var strong = new GliderStats(8, 8, 8, 8, 8, 8).ToTuning();

        Assert.True(strong.Durability > weak.Durability);
        Assert.True(strong.TopSpeed > weak.TopSpeed);
        Assert.True(strong.TurboSpeed > weak.TurboSpeed && strong.TurboCost < weak.TurboCost);
        Assert.True(strong.AirTurn * strong.TurnRate > weak.AirTurn * weak.TurnRate);
        Assert.True(strong.Acceleration > weak.Acceleration);
        Assert.True(strong.TurnRate > weak.TurnRate && strong.Grip > weak.Grip);
    }

    [Fact]
    public void Grip_DoesNotAffectTurningInTheAir()
    {
        var tuning = (Balanced with { Grip = 9 }).ToTuning();
        var basis = new GliderTuning();

        Assert.Equal(
            basis.AirTurn * basis.TurnRate,
            tuning.AirTurn * tuning.TurnRate,
            tolerance: 0.001f
        );
    }

    [Theory]
    [MemberData(nameof(Stats))]
    public void EvenExtremeGliders_CanFinishTheTrack(GliderStat stat)
    {
        foreach (var points in (float[])[-5, 5])
        {
            Assert.True(Balanced.TryShift(stat, points, out var stats));
            var tuning = stats.ToTuning();
            var track = new Track(FrostlineRing.Layout);
            var race = new TimeTrial(track, tuning, laps: 1);
            var pilot = new Autopilot(track, tuning);
            for (var i = 0; i < 60 * TimeTrial.StepRate && race.Phase < RacePhase.Finished; i++)
            {
                race.Step(pilot.Decide(race.Glider));
            }

            Assert.True(
                race.Phase == RacePhase.Finished && race.Glider.Falls == 0,
                $"{stats}: {race.Phase}"
            );
        }
    }
}
