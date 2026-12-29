using System.Numerics;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class EmberCalderaTests
{
    private static readonly Track Track = new(EmberCaldera.Layout);

    [Fact]
    public void Frames_AreWithoutKinks_AlsoAtTheStartLine()
    {
        for (var distance = 0f; distance < Track.Length; distance += 1.3f)
        {
            var frame = Track.FrameAt(distance);
            var next = Track.FrameAt(distance + 1.3f);

            Assert.True(Vector3.Dot(frame.Up, next.Up) > 0.998f, $"kink at {distance}");
            Assert.True(Vector3.Dot(frame.Forward, next.Forward) > 0.998f, $"kink at {distance}");
        }
    }

    [Fact]
    public void Vent_ClimbsAt45Degrees_InsideTheClosedTube()
    {
        var steepest = Enumerable
            .Range(0, (int)Track.Length)
            .Select(distance => Track.FrameAt(distance))
            .MaxBy(frame => frame.Forward.Y);

        Assert.Equal(45, MathF.Asin(steepest.Forward.Y) * 180 / MathF.PI, tolerance: 1.5f);
        Assert.True(steepest.IsClosed);
    }

    [Fact]
    public void SeparateParts_KeepTheirDistance()
    {
        const float clearance = 60; // a closed tube is 24 m across
        for (var a = 0f; a < Track.Length; a += 12)
        {
            for (var b = a + 200; b < Track.Length; b += 12)
            {
                var distance = Vector3.Distance(
                    Track.FrameAt(a).Position,
                    Track.FrameAt(b).Position
                );
                Assert.True(
                    distance > clearance || MathF.Abs(Track.Difference(a, b)) < 200,
                    $"{distance:F0} m between {a} and {b}"
                );
            }
        }
    }

    [Theory]
    [InlineData(GliderStat.Durability, 0)]
    [InlineData(GliderStat.MaxSpeed, -5)]
    [InlineData(GliderStat.MaxSpeed, 5)]
    [InlineData(GliderStat.Turbo, 5)]
    [InlineData(GliderStat.Aerodynamics, -5)]
    [InlineData(GliderStat.Aerodynamics, 5)]
    [InlineData(GliderStat.Acceleration, -5)]
    [InlineData(GliderStat.Acceleration, 5)]
    [InlineData(GliderStat.Grip, -5)]
    [InlineData(GliderStat.Grip, 5)]
    public void EveryGlider_FinishesALap_WithoutFalling(GliderStat stat, float points)
    {
        Assert.True(GliderStats.Balanced.TryShift(stat, points, out var stats));
        var tuning = stats.ToTuning();
        var race = new TimeTrial(Track, tuning, laps: 1);
        var pilot = new Autopilot(Track, tuning);

        for (var i = 0; i < 90 * TimeTrial.StepRate && race.Phase < RacePhase.Finished; i++)
        {
            race.Step(pilot.Decide(race.Glider));
        }

        Assert.Equal((RacePhase.Finished, 0), (race.Phase, race.Glider.Falls));
    }

    [Theory]
    [InlineData(700)] // at full speed
    [InlineData(140)] // put back after a fall, from a standstill
    public void Jump_IsMadeWithTheHoverBoosters_EvenBySlowStarters(float runUp)
    {
        // the lowest acceleration there is
        Assert.True(GliderStats.Balanced.TryShift(GliderStat.Acceleration, -5, out var stats));
        var gap = Assert.Single(Track.Layout.Gaps);

        var glider = Jump(stats.ToTuning(), gap.Start - runUp, hover: true);

        Assert.Equal(0, glider.Falls);
        Assert.True(Track.Difference(gap.End, glider.Distance) > 0, $"at {glider.Distance}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)] // pulling the nose up stretches a flight, but not this far
    public void Jump_IsFarTooLong_WithoutTheHoverBoosters(float pull)
    {
        var gap = Assert.Single(Track.Layout.Gaps);

        var glider = Jump(new GliderTuning(), gap.Start - 700, hover: false, pull);

        Assert.Equal(1, glider.Falls);
    }

    [Fact]
    public void Jump_EndsMuchLower_OnAStretchThatStillLeadsDown()
    {
        var gap = Assert.Single(Track.Layout.Gaps);
        var (edge, landing) = (Track.FrameAt(gap.Start), Track.FrameAt(gap.End + 100));

        Assert.InRange(edge.Position.Y - Track.FrameAt(gap.End).Position.Y, 100, 140);
        Assert.InRange(landing.Forward.Y, -0.09f, -0.05f);
    }

    [Fact]
    public void Spiral_GoesUpsideDown_AndIsUprightAgainAtTheStart()
    {
        var lowest = Enumerable
            .Range(0, (int)Track.Length)
            .Min(distance => Track.FrameAt(distance).Up.Y);

        Assert.True(lowest < -0.95f);
        Assert.True(Track.FrameAt(0).Up.Y > 0.99f);
        Assert.True(Track.FrameAt(Track.Length - 5).Up.Y > 0.99f);
    }

    /// <summary>
    /// Drives up to the jump, without using the jump pads. In the air, steers towards the middle of the far side with the
    /// stick. Stops after landing or falling.
    /// </summary>
    private static Glider Jump(GliderTuning tuning, float from, bool hover, float pull = 0)
    {
        const float step = 1f / TimeTrial.StepRate;
        var end = Track.FrameAt(Track.Layout.Gaps[0].End);
        var glider = new Glider(Track, tuning, from);
        var pilot = new Autopilot(Track, tuning);
        var flown = false;
        for (var i = 0; i < 30 * TimeTrial.StepRate && glider.Falls == 0; i++)
        {
            var input = pilot.Decide(glider) with { LeftTrigger = false, RightTrigger = false };
            if (glider.IsAirborne)
            {
                flown = true;
                var aside = Vector3.Dot(
                    glider.Position - end.Position + glider.Velocity,
                    end.Right
                );
                var wanted = -Math.Clamp(aside / 200, -0.25f, 0.25f);
                input = new GliderInput(
                    Math.Clamp((wanted - Vector3.Dot(glider.Forward, end.Right)) * 4, -1, 1),
                    Throttle: 1,
                    Brake: pull,
                    LeftTrigger: hover,
                    RightTrigger: hover
                );
            }
            else if (flown)
            {
                break;
            }

            glider.Step(input, step);
        }

        return glider;
    }
}
