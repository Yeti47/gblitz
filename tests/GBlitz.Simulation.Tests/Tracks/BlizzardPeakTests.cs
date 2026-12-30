using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Simulation.Tests.Tracks;

public sealed class BlizzardPeakTests
{
    private static readonly Track Track = new(BlizzardPeak.Layout);

    [Fact]
    public void Slope_IsWide_AndLeadsSteeplyDown()
    {
        var (top, bottom) = (
            Track.FrameAt(BlizzardPeak.SlopeStart),
            Track.FrameAt(BlizzardPeak.SlopeEnd)
        );
        var middle = Track.FrameAt((BlizzardPeak.SlopeStart + BlizzardPeak.SlopeEnd) / 2);

        Assert.True(middle.HalfWidth > 3 * Track.Layout.HalfWidth);
        Assert.True(top.Position.Y - bottom.Position.Y > 120);
        Assert.Equal(Track.Layout.HalfWidth, Track.FrameAt(BlizzardPeak.CaveEnd).HalfWidth);
    }

    [Fact]
    public void Obstacles_LeaveRoomForTwoGliders()
    {
        const float room = 10;
        foreach (var obstacle in Track.Layout.Obstacles.Where(obstacle => !obstacle.IsJumpable))
        {
            var halfWidth = Track.FrameAt(obstacle.Distance).HalfWidth;
            var left = obstacle.Lateral - obstacle.Width / 2 + halfWidth;
            var right = halfWidth - obstacle.Lateral - obstacle.Width / 2;

            Assert.True(MathF.Max(left, right) >= room, $"{obstacle.Distance} m");
        }
    }

    [Fact]
    public void BoosterPads_LieOnStraights()
    {
        Assert.Equal(2, Track.Layout.BoosterPads.Count);
        foreach (var pad in Track.Layout.BoosterPads)
        {
            var (before, after) = (Track.FrameAt(pad.Start), Track.FrameAt(pad.Start + 120));

            Assert.True(
                Vector2.Dot(Flat(before.Forward), Flat(after.Forward)) > 0.95f,
                $"{pad.Start} m"
            );
        }
    }

    [Theory]
    [InlineData(1000, 0)]
    [InlineData(1090, 0.5f)]
    [InlineData(1300, 1)]
    [InlineData(1700, 0)]
    public void WideStretch_WidensGently(float distance, float share) =>
        Assert.Equal(
            share,
            new WideStretch(Start: 1000, Length: 700, HalfWidth: 40).ShareAt(distance),
            tolerance: 0.001f
        );

    [Fact]
    public void WideStretch_TooShortToEase_IsRejected() =>
        Assert.Throws<ArgumentException>(() =>
            new Track(BlizzardPeak.Layout with { WideStretches = [new(5400, 300, 48)] })
        );

    private static Vector2 Flat(Vector3 way) => Vector2.Normalize(new Vector2(way.X, way.Z));
}
