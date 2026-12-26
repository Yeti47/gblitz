using System.Numerics;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Gliders;

public sealed class GliderTests
{
    private const float Step = 1 / 120f;
    private static readonly GliderTuning Tuning = new();
    private static readonly GliderInput Pads = new(LeftTrigger: true, RightTrigger: true);

    // starts with a level straight of 3 km, so nothing here needs steering
    private static readonly TrackLayout Plain = new()
    {
        Name = "Test straight",
        Points =
        [
            new(0, 0, 0),
            new(0, 0, 1000),
            new(0, 0, 2000),
            new(0, 0, 3000),
            new(1000, 0, 4000),
            new(2000, 0, 3000),
            new(2000, 0, 0),
            new(1000, 0, -2000),
            new(0, 0, -1000),
        ],
    };

    [Fact]
    public void Idle_StaysAtHoverHeight_WithoutTouchingTheGround()
    {
        var (track, glider) = Create(Plain);

        Run(glider, default, 3);

        Assert.False(glider.IsAirborne);
        Assert.Equal(
            Tuning.HoverHeight,
            track.Locate(glider.Position, glider.Distance).Height,
            tolerance: 0.02f
        );
        Assert.Equal(0, glider.Speed, tolerance: 0.01f);
    }

    [Fact]
    public void Throttle_ApproachesTopSpeed_WithoutExceedingIt()
    {
        var (_, glider) = Create(Plain);

        Run(glider, new GliderInput(Throttle: 1), 12);

        Assert.InRange(glider.Speed, Tuning.TopSpeed * 0.95f, Tuning.TopSpeed * 1.001f);
    }

    [Fact]
    public void ReleasingBothTriggers_LaunchesAFewMetresUp_AndLandsAgain()
    {
        var (track, glider) = Create(Plain);
        Run(glider, Pads, Tuning.ChargeTime + 0.1f);
        Assert.Equal(1, glider.PadCharge);
        Assert.False(glider.IsAirborne);

        var height = PeakHeight(track, glider, out var airtime);

        Assert.InRange(height, 4, 7);
        Assert.InRange(airtime, 0.8f, 1.4f);
    }

    [Fact]
    public void ShortCharge_JumpsLowerThanFullCharge()
    {
        var (shortTrack, shortJump) = Create(Plain);
        var (fullTrack, fullJump) = Create(Plain);
        Run(shortJump, Pads, Tuning.ChargeTime / 4);
        Run(fullJump, Pads, Tuning.ChargeTime + 0.1f);

        Assert.True(
            PeakHeight(shortTrack, shortJump, out _) < PeakHeight(fullTrack, fullJump, out _) * 0.6f
        );
    }

    [Fact]
    public void SingleTrigger_SlidesInsteadOfCharging()
    {
        var (track, glider) = Create(Plain);
        Run(glider, new GliderInput(Throttle: 1), 2);
        var before = track.Locate(glider.Position, glider.Distance).Lateral;

        Run(glider, new GliderInput(Throttle: 1, RightTrigger: true), 0.6f);

        Assert.Equal(0, glider.PadCharge);
        Assert.False(glider.IsAirborne);
        Assert.True(track.Locate(glider.Position, glider.Distance).Lateral > before + 1);
    }

    [Fact]
    public void HoverBoosters_ProlongTheFlight_UntilTheTankIsEmpty()
    {
        var (track, plain) = Create(Plain);
        var (_, hovering) = Create(Plain);
        Run(plain, Pads, Tuning.ChargeTime + 0.1f);
        Run(hovering, Pads, Tuning.ChargeTime + 0.1f);
        PeakHeight(track, plain, out var plainAirtime);

        plain.Step(default, Step);
        hovering.Step(default, Step);
        var hoverAirtime = Step;
        while (hovering.IsAirborne)
        {
            hovering.Step(Pads, Step);
            hoverAirtime += Step;
            Assert.True(hoverAirtime < 10, "the hover-boosters must not allow endless flight");
        }

        Assert.True(
            hoverAirtime > plainAirtime * 1.5f,
            $"{hoverAirtime} s with boosters, {plainAirtime} s without"
        );
        Assert.True(hovering.HoverEnergy < 0.3f);
        Run(hovering, default, Tuning.HoverRefillTime + 0.1f);
        Assert.Equal(1, hovering.HoverEnergy);
    }

    [Fact]
    public void Rails_KeepTheGliderOnTheTrack()
    {
        var (track, glider) = Create(Plain);
        var limit = track.Layout.HalfWidth;

        for (var i = 0; i < 8 * 120; i++)
        {
            glider.Step(new GliderInput(Steer: 1, Throttle: 1), Step);
            Assert.False(glider.IsAirborne);
            Assert.InRange(track.Locate(glider.Position, glider.Distance).Lateral, -limit, limit);
        }
    }

    [Fact]
    public void Obstacle_StopsAGliderOnTheGround_ButNotOneInTheAir()
    {
        var wall = Plain with
        {
            Obstacles = [new(Distance: 300, Lateral: 0, Length: 5, Width: 26, Height: 2.2f)],
        };
        var (_, driving) = Create(wall);
        var (_, jumping) = Create(wall);

        while (driving.Distance < 290 && driving.Speed >= 0)
        {
            driving.Step(new GliderInput(Throttle: 1), Step);
        }

        Run(driving, new GliderInput(Throttle: 1), 1);
        while (jumping.Distance < 270)
        {
            var charge = jumping.Distance > 150;
            jumping.Step(
                new GliderInput(Throttle: 1, LeftTrigger: charge, RightTrigger: charge),
                Step
            );
        }

        Run(jumping, new GliderInput(Throttle: 1), 2);

        Assert.True(driving.Distance < 300);
        Assert.True(jumping.Distance > 310, $"only got to {jumping.Distance}");
        Assert.True(jumping.Speed > 80);
    }

    [Fact]
    public void Gap_SwallowsAGliderThatDoesNotJump_AndPutsItBackBeforeTheGap()
    {
        var holed = Plain with { Gaps = [new(Start: 400, Length: 80)] };
        var (_, glider) = Create(holed);

        for (var i = 0; i < 30 * 120 && glider.Falls == 0; i++)
        {
            glider.Step(new GliderInput(Throttle: 1), Step);
        }

        Assert.Equal(1, glider.Falls);
        Assert.False(glider.IsAirborne);
        Assert.InRange(glider.Distance, 200, 390);
    }

    [Fact]
    public void Hairpin_CanBeFlownAcross()
    {
        var track = new Track(FrostlineRing.Layout);
        // on the first straight, at speed, with the nose towards the second one
        var start = NearestDistance(track, new Vector3(500, 17, 345));
        var glider = new Glider(track, Tuning, start - 220);
        while (track.Difference(glider.Distance, start) > 0)
        {
            glider.Step(
                new Autopilot(track, Tuning).Decide(glider) with
                {
                    LeftTrigger = true,
                    RightTrigger = true,
                },
                Step
            );
        }

        var takeoff = glider.Distance;
        // steer towards the infield, release, and hover as soon as the glider sinks
        for (var i = 0; i < 80; i++)
        {
            glider.Step(Pads with { Steer = Side(track, glider), Throttle = 1 }, Step);
        }

        var seconds = 0f;
        do
        {
            var sinking = glider.Velocity.Y < 2 && glider.IsAirborne;
            var steer = seconds < 0.5f ? Side(track, glider) : 0;
            glider.Step(
                new GliderInput(steer, 1, LeftTrigger: sinking, RightTrigger: sinking),
                Step
            );
            seconds += Step;
        } while (glider.IsAirborne && seconds < 6);

        Assert.Equal(0, glider.Falls);
        var skipped = track.Difference(takeoff, glider.Distance);
        Assert.True(
            skipped > 400,
            $"landed after {seconds:F1} s, {skipped:F0} m further along the track"
        );
    }

    [Fact]
    public void Step_DoesNotAllocate()
    {
        var glider = new Glider(new Track(FrostlineRing.Layout), Tuning);
        glider.Step(Pads, Step);
        glider.Step(default, Step);

        var before = GC.GetAllocatedBytesForCurrentThread();
        glider.Step(Pads, Step);
        glider.Step(default, Step);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    private static (Track Track, Glider Glider) Create(TrackLayout layout)
    {
        var track = new Track(layout);
        return (track, new Glider(track, Tuning));
    }

    private static void Run(Glider glider, GliderInput input, float seconds)
    {
        for (var i = 0; i < seconds / Step; i++)
        {
            glider.Step(input, Step);
        }
    }

    private static float PeakHeight(Track track, Glider glider, out float airtime)
    {
        var start = track.Locate(glider.Position, glider.Distance).Height;
        var peak = 0f;
        airtime = 0;
        do
        {
            glider.Step(default, Step);
            airtime += Step;
            peak = MathF.Max(peak, track.Locate(glider.Position, glider.Distance).Height - start);
        } while (glider.IsAirborne);

        return peak;
    }

    private static float NearestDistance(Track track, Vector3 point) =>
        Enumerable
            .Range(0, (int)track.Length)
            .MinBy(distance => Vector3.DistanceSquared(track.FrameAt(distance).Position, point));

    /// <summary>Which way the infield between the hairpin's straights is.</summary>
    private static float Side(Track track, Glider glider) =>
        MathF.Sign(Vector3.Dot(new Vector3(330, 6, 180) - glider.Position, glider.Right));
}
