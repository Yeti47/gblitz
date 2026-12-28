using System.Numerics;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class DarkAbyssTests
{
    private const float InTheDive = 1390;
    private const float UpsideDown = 4100;

    private static readonly Track Track = new(DarkAbyss.Layout);

    [Fact]
    public void Frames_AreOrthonormal_WithoutKinks()
    {
        for (var distance = 0f; distance < Track.Length; distance += 1.3f)
        {
            var frame = Track.FrameAt(distance);
            var next = Track.FrameAt(distance + 1.3f);

            Assert.Equal(1, frame.Up.Length(), tolerance: 0.001f);
            Assert.Equal(1, frame.GravityUp.Length(), tolerance: 0.001f);
            Assert.Equal(0, Vector3.Dot(frame.Up, frame.Forward), tolerance: 0.01f);
            Assert.True(Vector3.Dot(frame.Up, next.Up) > 0.998f, $"kink at {distance}");
        }
    }

    [Fact]
    public void Track_GoesStraightDown_AndUpsideDown()
    {
        Assert.True(Track.FrameAt(InTheDive).Forward.Y < -0.99f);
        Assert.True(Track.FrameAt(UpsideDown).Up.Y < -0.95f);
        Assert.True(Track.FrameAt(UpsideDown).GravityUp.Y < -0.95f);
        Assert.Equal(Vector3.UnitY, Track.FrameAt(200).GravityUp);
    }

    [Fact]
    public void SeparateParts_KeepTheirDistance()
    {
        for (var a = 0f; a < Track.Length; a += 12)
        {
            for (var b = a + 200; b < Track.Length; b += 12)
            {
                var distance = Vector3.Distance(
                    Track.FrameAt(a).Position,
                    Track.FrameAt(b).Position
                );
                Assert.True(
                    distance > 2 * Track.Layout.HalfWidth
                        || MathF.Abs(Track.Difference(a, b)) < 200,
                    $"{distance:F0} m between {a} and {b}"
                );
            }
        }
    }

    [Fact]
    public void TryFindBelow_IgnoresATrackThatIsUpsideDown()
    {
        var frame = Track.FrameAt(UpsideDown);
        var glider = frame.Position + frame.Up;

        Assert.True(Track.TryFindBelow(glider, frame.GravityUp, out var below));
        Assert.Equal(UpsideDown, below.Distance, tolerance: 1);
        // for somebody with ordinary gravity in the same place, it is a ceiling
        Assert.False(Track.TryFindBelow(glider, Vector3.UnitY, out _));
    }

    [Theory]
    [InlineData(InTheDive)]
    [InlineData(UpsideDown)]
    public void HeldGlider_ComesBackToTheTrack_AfterAJump(float distance)
    {
        var glider = new Glider(Track, new GliderTuning(), distance);
        Run(glider, new GliderInput(Throttle: 1, LeftTrigger: true, RightTrigger: true), 0.5f);
        Run(glider, new GliderInput(Throttle: 1), 0.1f);
        Assert.True(glider.IsAirborne);

        Run(glider, new GliderInput(Throttle: 1), 2);

        Assert.False(glider.IsAirborne);
        Assert.Equal(0, glider.Falls);
    }

    [Theory]
    [InlineData(2380)] // the way out of the rift
    [InlineData(2540)]
    [InlineData(2660)]
    [InlineData(3340)] // before the twist
    [InlineData(4900)] // the dip before the loop
    public void JumpOnASlope_IsAsHighAsAnywhereElse(float distance)
    {
        var glider = JumpAt(distance);
        var top = 0f;
        Fly(glider, new GliderInput(Throttle: 1), place => top = MathF.Max(top, place.Height));

        Assert.Equal(0, glider.Falls);
        Assert.InRange(top, 4, 9);
    }

    [Theory]
    [InlineData(3420, 1)] // into the twist
    [InlineData(3420, -1)]
    [InlineData(4300, 1)] // and out of it again
    [InlineData(4300, -1)]
    public void LeaningOnTheRail_InATwist_StaysOnTheTrack(float distance, float steer)
    {
        var glider = new Glider(Track, new GliderTuning(), distance);
        for (var i = 0; i < 8 * TimeTrial.StepRate && !glider.Hull.IsDestroyed; i++)
        {
            glider.Step(new GliderInput(Throttle: 1, Steer: steer), 1f / TimeTrial.StepRate);
            var place = Track.Locate(glider.Position, glider.Distance);
            Assert.False(glider.IsAirborne);
            Assert.True(
                MathF.Abs(place.Lateral) <= Track.Layout.HalfWidth,
                $"{place.Lateral} m aside at {place.Distance}"
            );
        }
    }

    [Theory]
    [InlineData(3450)]
    [InlineData(3560)]
    [InlineData(3640)]
    [InlineData(4400)]
    [InlineData(4500)]
    [InlineData(4600)]
    public void FlightThroughATwist_StaysAboveTheTrack(float distance)
    {
        var glider = JumpAt(distance);
        Fly(glider, new GliderInput(Throttle: 1, LeftTrigger: true, RightTrigger: true), place =>
            Assert.True(
                place.Height > 0 || MathF.Abs(place.Lateral) > Track.Layout.HalfWidth,
                $"{place.Height} m at {place.Distance}"
            )
        );
    }

    [Theory]
    [InlineData(3560)]
    [InlineData(4940)]
    [InlineData(5035)]
    [InlineData(5135)]
    public void Gravity_NeverTurnsSuddenly_InTheAir(float distance)
    {
        const float maxTurn = 0.06f; // radians per step; following the loop takes about half of that
        var glider = JumpAt(distance);
        var before = glider.GravityUp;
        Fly(glider, new GliderInput(Throttle: 1, LeftTrigger: true, RightTrigger: true), place =>
        {
            Assert.True(
                Vector3.Distance(before, glider.GravityUp) < maxTurn,
                $"at {place.Distance}"
            );
            before = glider.GravityUp;
        });
    }

    [Fact]
    public void GliderPutBackBeforeTheLeap_StillMakesIt()
    {
        var gap = Assert.Single(Track.Layout.Gaps);
        var glider = new Glider(Track, new GliderTuning(), gap.Start - 140);
        var pilot = new Autopilot(Track, new GliderTuning());

        // no jumping and no hovering: the booster pads have to be enough
        for (var i = 0; i < 12 * TimeTrial.StepRate; i++)
        {
            glider.Step(
                pilot.Decide(glider) with
                {
                    LeftTrigger = false,
                    RightTrigger = false,
                },
                1f / TimeTrial.StepRate
            );
        }

        Assert.Equal(0, glider.Falls);
        Assert.True(Track.Difference(gap.End, glider.Distance) > 0, $"at {glider.Distance}");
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

        for (var i = 0; i < 70 * TimeTrial.StepRate && race.Phase < RacePhase.Finished; i++)
        {
            race.Step(pilot.Decide(race.Glider));
        }

        Assert.Equal((RacePhase.Finished, 0), (race.Phase, race.Glider.Falls));
        Assert.True(race.Glider.PadBoost.Uses > 0);
    }

    /// <summary>A glider at full speed that has just jumped with a full charge.</summary>
    private static Glider JumpAt(float distance)
    {
        const float chargeDistance = 130;
        var glider = new Glider(Track, new GliderTuning(), distance - 700);
        var pilot = new Autopilot(Track, new GliderTuning());
        while (Track.Difference(glider.Distance, distance) is var left and > 0)
        {
            glider.Step(
                pilot.Decide(glider) with
                {
                    LeftTrigger = left < chargeDistance,
                    RightTrigger = left < chargeDistance,
                },
                1f / TimeTrial.StepRate
            );
        }

        glider.Step(new GliderInput(Throttle: 1), 1f / TimeTrial.StepRate);
        Assert.True(glider.IsAirborne);
        return glider;
    }

    /// <summary>Flies until the glider lands or is lost, and reports where it is after every step.</summary>
    private static void Fly(Glider glider, GliderInput input, Action<TrackLocation> watch)
    {
        var near = glider.Distance;
        while (glider.IsAirborne && !glider.Teleport.IsActive)
        {
            glider.Step(input, 1f / TimeTrial.StepRate);
            var place = Track.Locate(glider.Position, near);
            near = place.Distance;
            if (glider.IsAirborne)
            {
                watch(place);
            }
        }
    }

    private static void Run(Glider glider, GliderInput input, float seconds)
    {
        for (var i = 0; i < seconds * TimeTrial.StepRate; i++)
        {
            glider.Step(input, 1f / TimeTrial.StepRate);
        }
    }
}
