using System.Numerics;
using GBlitz.Features.Race;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Race;

public sealed class RaceSessionTests
{
    private static readonly Track Track = new(FrostlineRing.Layout);

    [Fact]
    public void FrameRate_DoesNotChangeTheRace()
    {
        var slow = Drive(framesPerSecond: 30, seconds: 12);
        var fast = Drive(framesPerSecond: 240, seconds: 12);

        // whether the last step has already happened depends on rounding: allow for the way made in one
        Assert.InRange((slow.Race.Time - fast.Race.Time).TotalSeconds, -0.01, 0.01);
        Assert.True(Vector3.Distance(slow.Pose.Position, fast.Pose.Position) < 1.5f);
        Assert.True(slow.Race.Time.TotalSeconds > 8);
    }

    [Fact]
    public void Pose_MovesBetweenSteps()
    {
        var session = Drive(framesPerSecond: 60, seconds: 6);
        var before = session.Pose.Position;
        var time = session.Race.Time;

        session.Advance(default, TimeTrial.StepSeconds / 4);
        session.Advance(default, TimeTrial.StepSeconds / 4);

        Assert.InRange((session.Race.Time - time).TotalSeconds, 0, TimeTrial.StepSeconds * 1.01);
        Assert.True(Vector3.Distance(before, session.Pose.Position) > 0.1f);
    }

    [Fact]
    public void LongPause_IsNotCaughtUp()
    {
        var session = Drive(framesPerSecond: 60, seconds: 5);
        var time = session.Race.Time;

        session.Advance(default, 60);

        Assert.True((session.Race.Time - time).TotalSeconds < 0.2);
    }

    [Fact]
    public void Restart_BeginsWithTheCountdown()
    {
        var session = Drive(framesPerSecond: 60, seconds: 8);

        session.Restart();
        session.Advance(default, 0.01);

        Assert.Equal(RacePhase.Countdown, session.Race.Phase);
        Assert.Equal(0, session.Pose.Speed);
    }

    [Fact]
    public void Fall_ShowsTheGliderInOnlyTwoPlaces_NeverInBetween()
    {
        var session = new RaceSession(Track, new GliderTuning(), laps: 3, isDemo: false);
        Advance(new GliderInput(Throttle: 1), 5);
        Advance(new GliderInput(Throttle: 1, LeftTrigger: true, RightTrigger: true), 1);
        while (session.Race.Glider.Falls == 0)
        {
            Advance(new GliderInput(Steer: 1, Throttle: 1), 1 / 240f);
        }

        var jumps = 0;
        while (session.Race.Glider.Teleport.IsActive)
        {
            var before = session.Pose;
            Advance(new GliderInput(Throttle: 1), 1 / 240f);
            var hasJumped = Vector3.Distance(before.Position, session.Pose.Position) > 3;
            Assert.Equal(hasJumped, session.Pose.Teleport.HasMoved && !before.Teleport.HasMoved);
            Assert.True(session.Throttle == 0 || !session.Race.Glider.Teleport.IsActive);
            jumps += hasJumped ? 1 : 0;
        }

        Assert.Equal(1, jumps);

        void Advance(GliderInput input, float seconds)
        {
            for (var time = 0f; time < seconds; time += 1 / 240f)
            {
                session.Advance(input, 1 / 240f);
            }
        }
    }

    private static RaceSession Drive(int framesPerSecond, int seconds)
    {
        var session = new RaceSession(Track, new GliderTuning(), laps: 3, isDemo: true);
        for (var i = 0; i < seconds * framesPerSecond; i++)
        {
            session.Advance(default, 1.0 / framesPerSecond);
        }

        return session;
    }
}
