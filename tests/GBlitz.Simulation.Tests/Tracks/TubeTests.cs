using System.Numerics;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class TubeTests
{
    private const float Step = 1f / 120;
    private const float Radius = 12;
    private const float Closed = 800; // in the closed part of the test track's tube
    private const float Ceiling = Radius * MathF.PI;

    private static readonly Track Track = new(TestTube.Layout);
    private static readonly GliderTuning Tuning = new();

    [Theory]
    [InlineData(Closed, 0)]
    [InlineData(Closed, 19)]
    [InlineData(Closed, -30)]
    [InlineData(Closed, 37)]
    [InlineData(325, 15)] // half closed
    public void Locate_IsTheInverseOfAt(float distance, float lateral)
    {
        var surface = Track.FrameAt(distance).At(lateral);

        var location = Track.Locate(surface.Position + surface.Up, distance - 5);

        Assert.Equal(distance, location.Distance, tolerance: 0.3f);
        Assert.Equal(lateral, location.Lateral, tolerance: 0.05f);
        Assert.Equal(1, location.Height, tolerance: 0.05f);
    }

    [Fact]
    public void Tube_IsClosedOverhead()
    {
        var floor = Track.FrameAt(Closed);
        var ceiling = floor.At(Ceiling);

        Assert.True(floor.IsClosed);
        Assert.Equal(2 * Radius, Vector3.Distance(floor.Position, ceiling.Position), 0.01f);
        Assert.True(Vector3.Dot(ceiling.Up, -floor.Up) > 0.999f);
        Assert.True(Vector3.Distance(floor.At(-Ceiling).Position, ceiling.Position) < 0.01f);
    }

    [Fact]
    public void Steering_LeadsUpTheWall_AndOverTheCeiling()
    {
        var glider = new Glider(Track, Tuning, 450);
        var highest = 0f;
        for (var i = 0; i < 600 && glider.Distance < 1400; i++)
        {
            var place = Track.Locate(glider.Position, glider.Distance);
            highest = MathF.Max(highest, MathF.Abs(place.Lateral));
            glider.Step(new GliderInput(Steer: i is > 200 and < 260 ? 1 : 0, Throttle: 1), Step);

            Assert.False(glider.IsAirborne);
            Assert.InRange(glider.Height, 0.3f, 1.6f);
        }

        Assert.True(highest > Ceiling - 3, $"only {highest} m up");
        Assert.Equal(0, glider.ImpactCount);
    }

    [Theory]
    [InlineData(Ceiling)]
    [InlineData(-25)]
    [InlineData(19)]
    public void LeavingTheTube_BringsTheGliderDown_Unharmed(float lateral)
    {
        const float End = 1650; // where the test track's tube is flat again
        var glider = new Glider(Track, Tuning, 1300, lateral);
        for (var i = 0; i < 1200 && glider.Distance < End; i++)
        {
            glider.Step(new GliderInput(Throttle: 1), Step);

            Assert.False(glider.IsAirborne);
            Assert.InRange(glider.Height, -0.1f, 3);
        }

        var place = Track.Locate(glider.Position, glider.Distance);
        // no further: the bend goes on, and without steering it would end at a rail
        Assert.True(glider.Distance >= End);
        Assert.InRange(MathF.Abs(place.Lateral), 0, TestTube.Layout.HalfWidth);
        // the track leans in this bend, but it is the right way up
        Assert.True(Vector3.Dot(glider.Up, place.Frame.Up) > 0.99f);
        Assert.True(glider.Up.Y > 0.9f);
        Assert.Equal(0, glider.ImpactCount);
        // the bend pushes it against the rail for a moment, once the surface is flat
        Assert.InRange(glider.Hull.Health, 0.99f, 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(19)]
    [InlineData(Ceiling)]
    public void Jumping_LandsOnTheSameWall(float lateral)
    {
        var glider = new Glider(Track, Tuning, Closed, lateral);
        var up = glider.Up;
        for (var i = 0; i < 90; i++)
        {
            glider.Step(new GliderInput(LeftTrigger: true, RightTrigger: true), Step);
        }

        glider.Step(default, Step);
        Assert.True(glider.IsAirborne);
        for (var i = 0; i < 600 && glider.IsAirborne; i++)
        {
            glider.Step(default, Step);
        }

        Assert.False(glider.IsAirborne);
        Assert.Equal(0, glider.Falls);
        Assert.True(Vector3.Dot(up, glider.Up) > 0.99f);
    }

    [Theory]
    [InlineData(260)] // closing
    [InlineData(340)]
    [InlineData(1450)] // opening
    [InlineData(1560)]
    public void Jumping_WhileTheTubeChangesShape_NeverFallsOff(float distance)
    {
        foreach (var share in (ReadOnlySpan<float>)[-0.9f, -0.5f, 0, 0.5f, 0.9f])
        {
            var lateral = share * Track.FrameAt(distance).HalfWidth;
            var glider = new Glider(Track, Tuning, distance - 100, lateral);
            var isCharging = false;
            for (var i = 0; i < 900; i++)
            {
                var place = Track.Locate(glider.Position, glider.Distance);
                isCharging =
                    i < 600 && place.Distance >= distance - 60 && place.Distance < distance;
                glider.Step(
                    new GliderInput(
                        Throttle: 0.6f,
                        LeftTrigger: isCharging,
                        RightTrigger: isCharging
                    ),
                    Step
                );
            }

            Assert.True(glider.Falls == 0, $"fell at {lateral} m across");
        }
    }

    [Fact]
    public void Autopilot_CompletesALap()
    {
        var glider = new Glider(Track, Tuning);
        var pilot = new Autopilot(Track, Tuning);
        var travelled = 0f;
        for (var i = 0; i < 120 * 90 && travelled < Track.Length; i++)
        {
            var before = glider.Distance;
            glider.Step(pilot.Decide(glider), Step);
            travelled += Track.Difference(before, glider.Distance);
        }

        Assert.True(travelled >= Track.Length, $"{travelled} of {Track.Length} m");
        Assert.Equal(0, glider.Falls);
        Assert.False(glider.Hull.IsDestroyed);
    }

    [Fact]
    public void Tube_ThatIsTooShort_IsRejected()
    {
        var layout = TestTube.Layout with { Tubes = [new(Start: 100, Length: 200)] };

        Assert.Throws<ArgumentException>(() => new Track(layout));
    }
}
