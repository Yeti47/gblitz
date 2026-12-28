using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class TrackTests
{
    private static readonly Track Track = new(BlizzardPeak.Layout);

    [Fact]
    public void Frames_AreOrthonormal_AndFormAClosedLoop()
    {
        for (var distance = 0f; distance < Track.Length; distance += 1.3f)
        {
            var frame = Track.FrameAt(distance);
            var next = Track.FrameAt(distance + 1.3f);

            Assert.Equal(1, frame.Up.Length(), tolerance: 0.001f);
            Assert.Equal(0, Vector3.Dot(frame.Up, frame.Forward), tolerance: 0.01f);
            Assert.InRange(Vector3.Distance(frame.Position, next.Position), 1.2f, 1.4f);
            Assert.True(Vector3.Dot(frame.Up, next.Up) > 0.999f, $"kink at {distance}");
        }
    }

    [Fact]
    public void Curves_LeanInwards()
    {
        for (var distance = 0f; distance < Track.Length; distance += 5)
        {
            var frame = Track.FrameAt(distance);
            if (MathF.Abs(frame.Curvature) > 0.003f)
            {
                // on a right-hand bend the surface faces right
                var level = Vector3.Normalize(Vector3.Cross(frame.Forward, Vector3.UnitY));
                Assert.Equal(MathF.Sign(frame.Curvature), MathF.Sign(Vector3.Dot(frame.Up, level)));
            }
        }
    }

    [Theory]
    [InlineData(10, 4, 1)]
    [InlineData(2600, -9, 0.5)]
    [InlineData(4600, 0, 8)]
    public void Locate_IsTheInverseOfFrameAt(float distance, float lateral, float height)
    {
        var frame = Track.FrameAt(distance);
        var point = frame.Position + frame.Right * lateral + frame.Up * height;

        var location = Track.Locate(point, distance - 5);

        Assert.Equal(distance, location.Distance, tolerance: 0.3f);
        Assert.Equal(lateral, location.Lateral, tolerance: 0.05f);
        Assert.Equal(height, location.Height, tolerance: 0.05f);
        Assert.True(Track.TryFindBelow(point, Vector3.UnitY, out var below));
        Assert.Equal(location.Distance, below.Distance, tolerance: 0.01f);
    }

    [Fact]
    public void TryFindBelow_FindsNothing_InGapsAndBesideTheTrack()
    {
        var gap = Assert.Single(Track.Layout.Gaps);
        var overGap = Track.FrameAt(gap.Start + gap.Length / 2);
        var straight = Track.FrameAt(200);

        Assert.False(Track.TryFindBelow(overGap.Position + overGap.Up, Vector3.UnitY, out _));
        Assert.False(
            Track.TryFindBelow(
                straight.Position + straight.Right * 20 + straight.Up,
                Vector3.UnitY,
                out _
            )
        );
        Assert.False(Track.TryFindBelow(straight.Position - straight.Up * 5, Vector3.UnitY, out _));
    }

    [Theory]
    [InlineData(10, 30, 20)]
    [InlineData(30, 10, -20)]
    [InlineData(-10, 10, 20)]
    public void Difference_TakesTheShorterWay(float from, float to, float expected)
    {
        Assert.Equal(expected, Track.Difference(from, to), tolerance: 0.01f);
        Assert.Equal(expected, Track.Difference(from + Track.Length, to), tolerance: 0.01f);
    }
}
