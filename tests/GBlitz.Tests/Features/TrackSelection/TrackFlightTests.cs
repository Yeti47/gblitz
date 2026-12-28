using System.Numerics;
using GBlitz.Features.TrackSelection;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.TrackSelection;

public sealed class TrackFlightTests
{
    [Fact]
    public void Camera_StaysAboveTheTrack_EvenInLoopsAndUpsideDown()
    {
        var track = new Track(DarkAbyss.Layout);
        var flight = new TrackFlight(track);
        for (var time = 0f; time < 90; time += 1 / 60f) // more than a whole lap
        {
            flight.Update(1 / 60f);
            var camera = flight.Camera;
            var frame = track.FrameAt(flight.Distance);

            Assert.True(Vector3.Dot(camera.Position - frame.Position, frame.Up) > 5);
            Assert.True(Vector3.Dot(camera.Up, frame.Up) > 0.7f, $"at {flight.Distance}");
            var view = Vector3.Normalize(camera.Target - camera.Position);
            Assert.True(Vector3.Dot(view, frame.Forward) > 0.7f, $"at {flight.Distance}");
        }
    }
}
