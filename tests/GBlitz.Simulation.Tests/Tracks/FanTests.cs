using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class FanTests
{
    private const float Step = TimeTrial.StepSeconds;

    private static readonly Track Track = new(GlorysAscent.Layout);
    private static readonly Fan Fan = Assert.Single(GlorysAscent.Layout.Fans);

    [Fact]
    public void Blades_AreEvenlySpaced_AndTurnToTheRight()
    {
        var frame = Track.FrameAt(Fan.Distance);
        var third = MathF.Tau * Fan.Radius / Fan.Blades;

        Assert.Equal(0, Fan.BladeAt(0, 0).Lateral, tolerance: 0.01f);
        Assert.Equal(third, Fan.BladeAt(1, 0).Lateral, tolerance: 0.01f);
        Assert.Equal(-third, Fan.BladeAt(2, 0).Lateral, tolerance: 0.01f);
        for (var time = 0f; time < 40; time += 0.7f)
        {
            var before = Fan.BladeAt(1, time).Lateral;
            var after = Fan.BladeAt(1, time + 0.5f).Lateral;
            var way = MathF.Tau * Fan.Radius * 0.5f / Fan.Period;
            Assert.Equal(way, frame.Across(before, after), tolerance: 0.05f);
        }
    }

    [Fact]
    public void Fan_TurnsInTheMouthOfTheClosedTube_AndLeavesRoomBetweenItsBlades()
    {
        Assert.True(Track.FrameAt(Fan.Distance - Fan.Thickness).IsClosed);
        Assert.InRange(Track.FrameAt(Fan.Distance).Position.Y, -40, 0);

        var opening = MathF.Tau * Fan.Radius / Fan.Blades - Fan.Width;
        Assert.True(opening > 3 * 10); // three times the room that two gliders need
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Blade_StopsWhoeverFliesIntoIt(int blade)
    {
        var glider = Approach(blade, aside: 0);

        Assert.Equal(1, glider.ImpactCount);
        Assert.Equal(ImpactKind.Obstacle, glider.LastImpact.Kind);
        Assert.True(glider.Hull.Health < 1);
        Assert.True(Track.Difference(glider.Distance, Fan.Distance) > 0);
    }

    [Theory]
    [InlineData(25)]
    [InlineData(-25)]
    public void Openings_LetGlidersThrough(float aside)
    {
        var glider = Approach(blade: 0, aside);

        Assert.Equal(0, glider.ImpactCount);
        Assert.True(Track.Difference(Fan.Distance, glider.Distance) > 0);
    }

    [Fact]
    public void Blade_PushesAsideWhoeverWaitsInItsWay()
    {
        // stands in the plane of the fan, a little to the right of the first blade
        var glider = new Glider(Track, new GliderTuning(), Fan.Distance, lateral: 12);
        for (var i = 0; i < 2 * TimeTrial.StepRate; i++)
        {
            glider.Step(default, Step);
        }

        var place = Track.Locate(glider.Position, glider.Distance);
        var blade = Fan.BladeAt(0, glider.Clock);
        var isBeside =
            MathF.Abs(place.Frame.Across(blade.Lateral, place.Lateral)) > Fan.Width / 2 + 2;
        var isOutside = MathF.Abs(Track.Difference(Fan.Distance, place.Distance)) > 3;
        Assert.True(isBeside || isOutside);
        Assert.Equal(1, glider.Hull.Health, tolerance: 0.1f);
        Assert.Equal(0, glider.Falls);
    }

    [Theory]
    [InlineData(GliderStat.MaxSpeed, 5)]
    [InlineData(GliderStat.MaxSpeed, -5)]
    [InlineData(GliderStat.Grip, -5)]
    public void Autopilot_GetsPast_WheneverItArrives(GliderStat stat, float points)
    {
        Assert.True(GliderStats.Balanced.TryShift(stat, points, out var stats));
        var tuning = stats.ToTuning();
        for (var wait = 0f; wait < Fan.Period / Fan.Blades; wait += 0.5f)
        {
            // coasts to pass the time, so that the fan has turned further
            var glider = new Glider(Track, tuning, GlorysAscent.DiveStart - 300);
            for (var time = 0f; time < wait; time += Step)
            {
                glider.Step(default, Step);
            }

            var pilot = new Autopilot(Track, tuning);
            while (Track.Difference(glider.Distance, Fan.Distance + 20) > 0 && glider.Clock < 40)
            {
                glider.Step(pilot.Decide(glider), Step);
                Assert.False(
                    glider.ImpactCount > 0 && glider.LastImpact.Kind == ImpactKind.Obstacle,
                    $"hit after waiting for {wait} s"
                );
            }

            Assert.True(Track.Difference(Fan.Distance, glider.Distance) > 0);
        }
    }

    /// <summary>Drives straight at a blade, or beside it. It has to be where the glider arrives.</summary>
    private static Glider Approach(int blade, float aside)
    {
        const float runUp = 30;
        const float seconds = 1.2f; // roughly what it takes from a standstill
        var lateral = Fan.BladeAt(blade, seconds).Lateral + aside;
        var glider = new Glider(Track, new GliderTuning(), Fan.Distance - runUp, lateral);
        while (
            glider.Clock < 3
            && glider.ImpactCount == 0
            && Track.Difference(glider.Distance, Fan.Distance + 10) > 0
        )
        {
            glider.Step(new GliderInput(Throttle: 1), Step);
        }

        return glider;
    }
}
