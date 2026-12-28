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
    public void Rail_IsReportedOnImpact_AndAsScrapingWhileTouching()
    {
        var (_, glider) = Create(Plain);
        Run(glider, new GliderInput(Throttle: 1), 1);
        Assert.Equal((0, 0), (glider.ImpactCount, glider.Scraping));

        while (glider.ImpactCount == 0)
        {
            glider.Step(new GliderInput(Steer: 1, Throttle: 1), Step);
        }

        Assert.Equal(1, glider.Scraping);
        Assert.Equal(ImpactKind.Rail, glider.LastImpact.Kind);
        Assert.True(glider.LastImpact.Speed > 5);
        Assert.True(
            glider.LastImpact.Away.X > 0.9f,
            "away from the right-hand rail is left, which is +X"
        );
    }

    [Fact]
    public void Landing_IsReportedWithItsFallingSpeed()
    {
        var (track, glider) = Create(Plain);
        Run(glider, Pads, Tuning.ChargeTime + 0.1f);

        PeakHeight(track, glider, out _);

        Assert.Equal(ImpactKind.Landing, glider.LastImpact.Kind);
        Assert.InRange(glider.LastImpact.Speed, Tuning.JumpSpeed * 0.9f, Tuning.JumpSpeed * 1.1f);
    }

    [Fact]
    public void RechargeStrip_RestoresHealth_OnlyInItsLane()
    {
        var layout = Plain with
        {
            RechargeStrips = [new(Start: 0, Length: 500, Lateral: 8, Width: 6)],
        };
        var track = new Track(layout);
        var beside = new Glider(track, Tuning, distance: 100);
        var onStrip = new Glider(track, Tuning, distance: 100, lateral: 8);
        foreach (var glider in (Glider[])[beside, onStrip])
        {
            glider.Hull.Hit(ImpactKind.Rail, Tuning.Durability * 0.4f);
            Run(glider, new GliderInput(Throttle: 1), 1);
        }

        Assert.Equal(0.6f, beside.Hull.Health, tolerance: 0.001f);
        Assert.True(onStrip.Hull.Health > 0.85f);
    }

    [Fact]
    public void LeaningOnARail_WearsTheHullDown_ButStandingNextToItDoesNot()
    {
        var (_, driving) = Create(Plain);
        var (_, standing) = Create(Plain);

        Run(driving, new GliderInput(Throttle: 1), 2);
        Run(driving, new GliderInput(Steer: 1, Throttle: 1), 4);
        Run(standing, new GliderInput(Steer: 1), 4);

        Assert.InRange(driving.Hull.Health, 0.2f, 0.95f);
        Assert.Equal(1, standing.Hull.Health);
    }

    [Fact]
    public void DestroyedGlider_ComesToRest_WhateverThePilotDoes()
    {
        var (_, glider) = Create(Plain);
        Run(glider, new GliderInput(Throttle: 1), 4);
        for (var i = 0; i < 3; i++)
        {
            glider.Hull.Hit(ImpactKind.Obstacle, 1000);
        }

        var place = glider.Position;
        Run(glider, new GliderInput(Throttle: 1), 3);

        Assert.True(glider.Velocity.Length() < 0.1f);
        Assert.InRange(Vector3.Distance(place, glider.Position), 5, 45);
    }

    [Fact]
    public void Turbo_ExceedsTheTopSpeed_AndWearsOffAgain()
    {
        var (_, glider) = Create(Plain);
        glider.Turbo.IsUnlocked = true;
        Run(glider, new GliderInput(Throttle: 1), 8);
        var before = glider.Speed;

        Run(glider, new GliderInput(Throttle: 1, Turbo: true), Tuning.TurboTime);
        Assert.InRange(glider.Speed, before + 25, Tuning.TopSpeed + Tuning.TurboSpeed);

        Run(glider, new GliderInput(Throttle: 1), 4);
        Assert.InRange(glider.Speed, before - 5, before + 10);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SideThrust_MovesTheGliderAside_WithoutChangingItsSpeedOrCourse(bool isFlying)
    {
        var (_, glider) = Create(Plain);
        Run(glider, new GliderInput(Throttle: 1), 3);
        if (isFlying)
        {
            Run(glider, Pads with { Throttle = 1 }, Tuning.ChargeTime);
            Run(glider, new GliderInput(Throttle: 1), 0.1f);
            Assert.True(glider.IsAirborne);
        }

        var reference = glider.Speed;
        var lateral = -glider.Position.X; // the straight runs along +Z, so right is -X
        DoubleTapRight(glider);
        Run(glider, new GliderInput(Throttle: 1), Tuning.SideThrustTime);

        Assert.Equal(1, glider.SideThrust.Uses);
        // the taps themselves also slide a little
        var way = -glider.Position.X - lateral;
        Assert.InRange(way, Tuning.SideThrustDistance * 0.9f, Tuning.SideThrustDistance + 2);
        Assert.InRange(glider.Speed, reference - 3, reference + 20);
        Assert.Equal(Vector3.Zero, glider.SideVelocity);
        Assert.Equal(1, glider.Hull.Health);
        Assert.True(glider.Forward.Z > 0.999f);
    }

    [Fact]
    public void SideThrust_IntoARail_IsACollision_AndEndsThere()
    {
        var track = new Track(Plain);
        var glider = new Glider(track, Tuning, distance: 100, lateral: 9);
        Run(glider, new GliderInput(Throttle: 1), 1);

        DoubleTapRight(glider);
        Run(glider, new GliderInput(Throttle: 1), 0.1f);

        Assert.False(glider.SideThrust.IsActive);
        Assert.Equal(ImpactKind.Rail, glider.LastImpact.Kind);
        Assert.InRange(glider.Hull.Health, 0.8f, 0.99f);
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

        FallOff(glider);
        Assert.Equal(1, glider.Falls);
        while (glider.Teleport.IsActive)
        {
            glider.Step(new GliderInput(Throttle: 1), Step);
        }

        Assert.False(glider.IsAirborne);
        Assert.InRange(glider.Distance, 200, 390);
    }

    [Fact]
    public void Teleport_DissolvesTheGlider_AndHoldsItStillUntilItIsBack()
    {
        var holed = Plain with { Gaps = [new(Start: 400, Length: 80)] };
        var (_, glider) = Create(holed);
        FallOff(glider);
        var fallen = glider.Position;
        var held = new GliderInput(Steer: 1, Throttle: 1, LeftTrigger: true, Turbo: true);
        var steps = 0;
        for (; !glider.Teleport.HasMoved; steps++)
        {
            glider.Step(held, Step);
        }

        var place = glider.Position;
        Assert.True(Vector3.Distance(fallen, place) > 100);
        for (; glider.Teleport.IsActive; steps++)
        {
            Assert.Equal(place, glider.Position);
            Assert.Equal(Vector3.Zero, glider.Velocity);
            glider.Step(held, Step);
        }

        const float seconds =
            Teleport.DissolveSeconds + Teleport.TravelSeconds + Teleport.MaterializeSeconds;
        Assert.Equal(seconds, steps * Step, tolerance: 0.03f);
        Run(glider, new GliderInput(Throttle: 1), 1);
        Assert.True(glider.Speed > 25, $"{glider.Speed}");
    }

    [Theory]
    [InlineData(7)] // as close as the ground of any track gets
    [InlineData(15)]
    public void Fall_AboveCloseGround_EndsBeforeIt(float depth)
    {
        var start = new Track(BlizzardPeak.Layout);
        var gap = Assert.Single(start.Layout.Gaps);
        var ground = new FlatGround(start.FrameAt(gap.Start).Position.Y - depth);
        var glider = new Glider(start.WithGround(ground), Tuning, gap.Start - 200);
        FallOff(glider);

        while (!glider.Teleport.HasMoved)
        {
            Assert.True(ground.ClearanceAt(glider.Position) > 1, $"{glider.Position}");
            glider.Step(default, Step);
        }

        Assert.Equal(1, glider.Falls);
    }

    [Fact]
    public void Fall_FromALowTrack_EndsBeforeTheGround()
    {
        const float ice = -12; // where it is drawn
        var track = new Track(BlizzardPeak.Layout);
        var gap = Assert.Single(track.Layout.Gaps);
        var glider = new Glider(track, Tuning, gap.Start - 200);
        FallOff(glider);

        var lowest = glider.Position.Y;
        while (!glider.Teleport.HasMoved)
        {
            lowest = glider.Position.Y;
            glider.Step(default, Step);
        }

        Assert.True(lowest > ice + 1, $"{lowest}");
    }

    [Fact]
    public void Gap_CannotBeDrivenOver_EvenAtTopSpeed()
    {
        var track = new Track(BlizzardPeak.Layout);
        var gap = Assert.Single(track.Layout.Gaps);
        var glider = new Glider(track, Tuning, gap.Start - 900);
        var pilot = new Autopilot(track, Tuning);
        var speed = 0f;
        for (
            var i = 0;
            i < 30 * 120 && glider.Falls == 0 && track.Difference(gap.End, glider.Distance) < 20;
            i++
        )
        {
            speed = glider.IsAirborne ? speed : glider.Speed;
            glider.Step(
                pilot.Decide(glider) with
                {
                    LeftTrigger = false,
                    RightTrigger = false,
                    Throttle = 1,
                },
                Step
            );
        }

        Assert.True(speed > 150, $"only {speed} m/s at the edge");
        Assert.Equal(1, glider.Falls);
    }

    [Fact]
    public void Slide_TurnsTighterThanSteering()
    {
        var steering = HeadingAfter(new GliderInput(Steer: 1, Throttle: 1), out _);
        var sliding = HeadingAfter(
            new GliderInput(Steer: 1, Throttle: 1, RightTrigger: true),
            out _
        );

        Assert.True(sliding > steering * 1.3f, $"{sliding} rad sliding, {steering} rad steering");
    }

    [Fact]
    public void Slide_CarriesTheGliderOn_WithTheNoseInTheTurn()
    {
        HeadingAfter(new GliderInput(Steer: 1, Throttle: 1), out var steering);
        HeadingAfter(new GliderInput(Steer: 1, Throttle: 1, RightTrigger: true), out var sliding);

        Assert.InRange(steering, 0.08f, 0.25f);
        Assert.InRange(sliding, steering * 1.5f, 0.7f);
    }

    [Fact]
    public void Slide_BuildsUpAndEndsGradually()
    {
        var (_, glider) = Create(Plain);
        Run(glider, new GliderInput(Throttle: 1), 1);

        glider.Step(new GliderInput(Throttle: 1, LeftTrigger: true), Step);
        Assert.InRange(glider.Slide, -0.1f, -0.01f);
        Run(glider, new GliderInput(Throttle: 1, LeftTrigger: true), 0.6f);
        Assert.InRange(glider.Slide, -1, -0.9f);
        Run(glider, new GliderInput(Throttle: 1), 0.1f);
        Assert.InRange(glider.Slide, -0.8f, -0.3f);
    }

    [Fact]
    public void Hairpin_CanBeTakenFast_WithoutTouchingTheRails()
    {
        var track = new Track(BlizzardPeak.Layout);
        var entry = NearestDistance(track, new Vector3(500, 17, 345));
        var exit = NearestDistance(track, new Vector3(500, 5, 172));
        var glider = new Glider(track, Tuning, entry - 700);
        var pilot = new Autopilot(track, Tuning);
        var slowest = float.MaxValue;
        var widest = 0f;
        while (track.Difference(glider.Distance, exit) > 0)
        {
            glider.Step(pilot.Decide(glider), Step);
            if (track.Difference(entry, glider.Distance) > 0)
            {
                slowest = MathF.Min(slowest, glider.Speed);
                widest = MathF.Max(
                    widest,
                    MathF.Abs(track.Locate(glider.Position, glider.Distance).Lateral)
                );
            }
        }

        var log = $"slowest {slowest * 3.6f:F0} km/h, up to {widest:F1} m off the centre line";
        TestContext.Current.TestOutputHelper?.WriteLine(log);
        Assert.True(slowest > 80 && widest < track.Layout.HalfWidth - 3, log);
    }

    [Fact]
    public void NoseDown_IsFasterAndLandsSooner_NoseUp_IsSlowerAndLandsLater()
    {
        var dive = Jump(new GliderInput(Throttle: 1, Pitch: -1));
        var level = Jump(new GliderInput(Throttle: 1));
        var pull = Jump(new GliderInput(Throttle: 1, Pitch: 1));

        TestContext.Current.TestOutputHelper?.WriteLine($"dive {dive}, level {level}, pull {pull}");
        Assert.True(dive.Seconds < level.Seconds * 0.9f && level.Seconds < pull.Seconds * 0.95f);
        Assert.True(dive.Speed > level.Speed + 5 && level.Speed > pull.Speed + 15);
        Assert.True(dive.Nose < -0.25f && pull.Nose > 0.25f);
    }

    [Fact]
    public void Brake_PullsTheNoseUpInTheAir()
    {
        Assert.Equal(Jump(new GliderInput(Pitch: 1)), Jump(new GliderInput(Brake: 1)));
    }

    [Fact]
    public void AirSlide_TurnsTighter_AndUsesHalfTheTankOfAHover()
    {
        var steering = Jump(new GliderInput(Steer: 1, Throttle: 1));
        var sliding = Jump(new GliderInput(Steer: 1, Throttle: 1, RightTrigger: true));
        var hovering = Jump(new GliderInput(Throttle: 1, LeftTrigger: true, RightTrigger: true));

        TestContext.Current.TestOutputHelper?.WriteLine(
            $"steering {steering}, sliding {sliding}, hovering {hovering}"
        );
        Assert.True(sliding.Heading > steering.Heading * 1.3f);
        Assert.Equal(1, steering.Energy);
        Assert.InRange(sliding.Energy, 0.4f, 0.85f);
        Assert.True(sliding.Seconds > steering.Seconds && sliding.Seconds < hovering.Seconds);
    }

    [Fact]
    public void Hairpin_CanBeFlownAcross()
    {
        var track = new Track(BlizzardPeak.Layout);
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
        var glider = new Glider(new Track(BlizzardPeak.Layout), Tuning);
        glider.Step(Pads, Step);
        glider.Step(default, Step);

        var before = GC.GetAllocatedBytesForCurrentThread();
        glider.Step(Pads, Step);
        glider.Step(default, Step);

        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void BoosterPad_ExceedsTheTopSpeed_OnlyInItsLane_AndWearsOffAgain()
    {
        var layout = Plain with
        {
            BoosterPads = [new(Start: 900, Length: 20, Lateral: 6, Width: 8)],
        };
        Assert.Equal((0, false), Pass(lateral: -6));
        Assert.Equal((1, true), Pass(lateral: 6));

        (int Uses, bool WasFaster) Pass(float lateral)
        {
            var glider = new Glider(new Track(layout), Tuning, 0, lateral);
            var fastest = 0f;
            while (glider.Distance < 1000)
            {
                glider.Step(new GliderInput(Throttle: 1), Step);
                fastest = MathF.Max(fastest, glider.Speed);
            }

            Run(glider, new GliderInput(Throttle: 1), 6);
            Assert.False(glider.PadBoost.IsActive);
            Assert.True(glider.Speed < Tuning.TopSpeed * 1.05f, $"still at {glider.Speed}");
            return (glider.PadBoost.Uses, fastest > Tuning.TopSpeed * 1.05f);
        }
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(11, false)]
    public void FloatingRock_IsACollision_OnlyWhenItIsInTheWay(float lateral, bool isHit)
    {
        var layout = Plain with { Rocks = [new(Distance: 600, lateral, Height: 5, Radius: 4)] };
        var (_, glider) = Create(layout);
        while (glider.Distance < 540)
        {
            glider.Step(Pads with { Throttle = 1 }, Step);
        }

        var speed = glider.Speed;
        Run(glider, new GliderInput(Throttle: 1), 0.6f); // jumps, and passes the rock

        Assert.Equal(isHit, glider.Position.Z < 600);
        Assert.Equal(isHit, glider.ImpactCount > 0);
        Assert.Equal(isHit, glider.Speed < speed * 0.9f);
        Assert.Equal(isHit, glider.Hull.Health < 1);
    }

    private static (Track Track, Glider Glider) Create(TrackLayout layout)
    {
        var track = new Track(layout);
        return (track, new Glider(track, Tuning));
    }

    private static void DoubleTapRight(Glider glider)
    {
        var press = new GliderInput(Throttle: 1, RightTrigger: true);
        Run(glider, press, 0.05f);
        Run(glider, new GliderInput(Throttle: 1), 0.05f);
        Run(glider, press, 0.05f);
    }

    private static void Run(Glider glider, GliderInput input, float seconds)
    {
        for (var i = 0; i < seconds / Step; i++)
        {
            glider.Step(input, Step);
        }
    }

    /// <summary>Radians the direction of travel has turned to the right after a second of this input.</summary>
    private static float HeadingAfter(GliderInput input, out float slip)
    {
        var (_, glider) = Create(Plain with { HalfWidth = 300 });
        Run(glider, new GliderInput(Throttle: 1), 3);
        Run(glider, input, 1);
        var travel = Vector3.Normalize(glider.Velocity);
        slip = MathF.Acos(Math.Clamp(Vector3.Dot(travel, glider.Forward), -1, 1));
        return MathF.Atan2(-travel.X, travel.Z);
    }

    /// <summary>A full jump at speed, with this input from takeoff to landing.</summary>
    private static Flight Jump(GliderInput input)
    {
        var (_, glider) = Create(Plain with { HalfWidth = 300 });
        Run(glider, new GliderInput(Throttle: 1), 3);
        Run(
            glider,
            new GliderInput(Throttle: 1, LeftTrigger: true, RightTrigger: true),
            Tuning.ChargeTime + 0.1f
        );
        glider.Step(new GliderInput(Throttle: 1), Step);
        var flight = new Flight();
        while (glider.IsAirborne && flight.Seconds < 10)
        {
            flight = new Flight(
                flight.Seconds + Step,
                glider.Speed,
                MathF.Asin(glider.Forward.Y),
                MathF.Atan2(-glider.Forward.X, glider.Forward.Z),
                glider.HoverEnergy
            );
            glider.Step(input, Step);
        }

        return flight;
    }

    private readonly record struct Flight(
        float Seconds,
        float Speed,
        float Nose,
        float Heading,
        float Energy
    );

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
    private static void FallOff(Glider glider)
    {
        for (var i = 0; i < 30 * 120 && glider.Falls == 0; i++)
        {
            glider.Step(new GliderInput(Throttle: 1), Step);
        }
    }

    private static float Side(Track track, Glider glider) =>
        MathF.Sign(Vector3.Dot(new Vector3(330, 6, 180) - glider.Position, glider.Right));

    private sealed class FlatGround(float altitude) : IGround
    {
        public float ClearanceAt(Vector3 place) => place.Y - altitude;
    }
}
