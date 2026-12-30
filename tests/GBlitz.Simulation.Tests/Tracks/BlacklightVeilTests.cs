using System.Numerics;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Races;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class BlacklightVeilTests
{
    private static readonly Track Track = new(BlacklightVeil.Layout);

    [Fact]
    public void Layout_ComesBackToTheStartLine()
    {
        var points = BlacklightVeil.Layout.Points;

        Assert.InRange(Vector3.Distance(points[^1].Position, points[0].Position), 0, 25);
        Assert.True(Track.FrameAt(Track.Length - 5).Forward.Z > 0.999f);
    }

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
    public void Spiral_ClimbsAroundTheTower_LyingAgainstItsWall()
    {
        var foot = Track.FrameAt(BlacklightVeil.SpiralStart + 100);
        var axis = foot.Position - foot.Up * BlacklightVeil.SpiralRadius;
        var turned = 0f;
        var last = foot.Up;
        for (
            var distance = BlacklightVeil.SpiralStart + 20;
            distance < BlacklightVeil.SpiralEnd - 20;
            distance += 5
        )
        {
            var frame = Track.FrameAt(distance);
            var out2 = (frame.Position - axis) with { Y = 0 };

            Assert.Equal(BlacklightVeil.SpiralRadius, out2.Length(), tolerance: 4f);
            // the tower is the floor: the surface faces away from it
            Assert.True(Vector3.Dot(Vector3.Normalize(out2), frame.Up) > 0.98f, $"at {distance}");
            turned += MathF.Acos(Math.Clamp(Vector3.Dot(last, frame.Up), -1, 1));
            last = frame.Up;
        }

        Assert.Equal(2.5f, turned / MathF.Tau, tolerance: 0.1f);
        var top = Track.FrameAt(BlacklightVeil.SpiralEnd).Position.Y;
        Assert.InRange(top - foot.Position.Y, 350, 500);
    }

    [Fact]
    public void Dojo_IsStraightAndLevel_AndHoldsEveryBlade()
    {
        var start = Track.FrameAt(BlacklightVeil.DojoStart);
        var end = Track.FrameAt(BlacklightVeil.DojoEnd);

        Assert.True(Vector3.Dot(start.Forward, end.Forward) > 0.999f);
        Assert.Equal(start.Position.Y, end.Position.Y, tolerance: 1f);
        Assert.All(BlacklightVeil.Layout.Blades, blade =>
            Assert.InRange(blade.Distance, BlacklightVeil.DojoStart, BlacklightVeil.DojoEnd)
        );
    }

    [Fact]
    public void SeparateParts_KeepTheirDistance()
    {
        const float clearance = 45; // the way to the tower passes over the streets
        for (var a = 0f; a < Track.Length; a += 12)
        {
            for (var b = a + 250; b < Track.Length; b += 12)
            {
                var distance = Vector3.Distance(
                    Track.FrameAt(a).Position,
                    Track.FrameAt(b).Position
                );
                Assert.True(
                    distance > clearance || MathF.Abs(Track.Difference(a, b)) < 250,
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
        var cuts = 0;
        var seen = 0;

        for (var i = 0; i < 200 * TimeTrial.StepRate && race.Phase < RacePhase.Finished; i++)
        {
            race.Step(pilot.Decide(race.Glider));
            if (race.Glider.ImpactCount > seen)
            {
                seen = race.Glider.ImpactCount;
                cuts += race.Glider.LastImpact.Kind == ImpactKind.Blade ? 1 : 0;
            }
        }

        Assert.Equal((RacePhase.Finished, 0), (race.Phase, race.Glider.Falls));
        Assert.InRange(cuts, 0, 2);
    }
}
