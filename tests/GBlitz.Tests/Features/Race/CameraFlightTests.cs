using System.Numerics;
using GBlitz.CrossCutting.Rendering;
using GBlitz.Features.Race;

namespace GBlitz.Tests.Features.Race;

public sealed class CameraFlightTests
{
    // below the track and farther along it, as after missing a gap
    private static readonly Camera From = new(
        new Vector3(2, -8, 300),
        new Vector3(10, -9, 320),
        1.4f
    );
    private static readonly Camera To = new(new Vector3(0, 13, 0), new Vector3(0, 10, 24), 1);

    [Fact]
    public void Flight_BeginsAndEndsAtTheViewpoints()
    {
        AssertSame(From, CameraFlight.Between(From, To, 0));
        AssertSame(To, CameraFlight.Between(From, To, 1));
    }

    [Fact]
    public void Flight_IsSmooth()
    {
        const int steps = 100;
        var length = Vector3.Distance(From.Position, To.Position);
        var last = CameraFlight.Between(From, To, 0);
        for (var i = 1; i <= steps; i++)
        {
            var next = CameraFlight.Between(From, To, (float)i / steps);
            Assert.InRange(Vector3.Distance(last.Position, next.Position), 0, length * 0.025f);
            Assert.True(Vector3.Dot(View(last), View(next)) > 0.999f);
            last = next;
        }
    }

    [Fact]
    public void Flight_LeadsAroundTheTrack()
    {
        const float halfWidth = 13;
        const float trackHeight = 10;
        for (var i = 0; i <= 100; i++)
        {
            var place = CameraFlight.Between(From, To, i / 100f).Position;
            var isLevelWithTrack = place.Y is > trackHeight - 1.5f and < trackHeight + 0.5f;
            Assert.False(
                isLevelWithTrack && MathF.Abs(place.X) < halfWidth,
                $"through it: {place}"
            );
        }
    }

    private static Vector3 View(in Camera camera) =>
        Vector3.Normalize(camera.Target - camera.Position);

    private static void AssertSame(in Camera expected, in Camera actual)
    {
        Assert.True(Vector3.Distance(expected.Position, actual.Position) < 0.01f);
        Assert.True(Vector3.Distance(expected.Target, actual.Target) < 0.05f);
        Assert.Equal(expected.FieldOfView, actual.FieldOfView, tolerance: 0.001f);
    }
}
