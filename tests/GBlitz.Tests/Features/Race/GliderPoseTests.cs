using System.Numerics;
using GBlitz.Features.Race;
using GBlitz.Simulation.Gliders;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Race;

public sealed class GliderPoseTests
{
    [Fact]
    public void Pose_FacesTheSameWayAsTheGlider()
    {
        var glider = new Glider(
            new Track(FrostlineRing.Layout),
            new GliderTuning(),
            distance: 2950
        );

        var pose = GliderPose.Of(glider);

        AssertClose(glider.Forward, pose.Forward);
        AssertClose(glider.Up, pose.Up);
        AssertClose(-glider.Right, Vector3.TransformNormal(Vector3.UnitX, pose.Transform));
        AssertClose(glider.Position, pose.Transform.Translation);
    }

    [Fact]
    public void TurningRight_LeansRight()
    {
        var pose = new GliderPose(Vector3.Zero, Quaternion.Identity, 100, Turning: 1, 0, 0, 0);

        var up = Vector3.TransformNormal(Vector3.UnitY, pose.Transform);

        Assert.True(up.X < -0.2f, "the canopy tilts towards the pilot's right, which is -X");
    }

    private static void AssertClose(Vector3 expected, Vector3 actual) =>
        Assert.True(
            Vector3.Distance(expected, actual) < 0.001f,
            $"expected {expected}, got {actual}"
        );
}
