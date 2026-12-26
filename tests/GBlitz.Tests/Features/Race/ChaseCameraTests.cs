using System.Numerics;
using GBlitz.Features.Race;

namespace GBlitz.Tests.Features.Race;

public sealed class ChaseCameraTests
{
    [Fact]
    public void Camera_StaysBehindAndAbove()
    {
        var camera = new ChaseCamera();

        Follow(camera, framesPerSecond: 60, seconds: 2);

        var offset = camera.Camera.Position - Pose(2).Position;
        Assert.InRange(offset.Z, -12, -6);
        Assert.InRange(offset.Y, 1.5f, 4);
        Assert.Equal(0, offset.X, tolerance: 0.01f);
    }

    [Fact]
    public void FrameRate_HardlyMatters()
    {
        var slow = new ChaseCamera();
        var fast = new ChaseCamera();

        Follow(slow, framesPerSecond: 30, seconds: 1);
        Follow(fast, framesPerSecond: 240, seconds: 1);

        Assert.True(Vector3.Distance(slow.Camera.Position, fast.Camera.Position) < 0.3f);
        Assert.Equal(slow.Camera.FieldOfView, fast.Camera.FieldOfView, tolerance: 0.01f);
    }

    [Fact]
    public void GliderPutElsewhere_CutsInsteadOfFlyingThere()
    {
        var camera = new ChaseCamera();
        Follow(camera, framesPerSecond: 60, seconds: 1);
        var turned = Pose(0) with
        {
            Position = new Vector3(500, 40, 0),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI),
            Travel = -Vector3.UnitZ,
        };

        camera.Update(turned, 1 / 60f);

        Assert.True(camera.Camera.Position.Z > 5, "behind a glider that faces -Z");
        Assert.True(camera.Camera.Position.Y > 40);
    }

    private static void Follow(ChaseCamera camera, int framesPerSecond, int seconds)
    {
        for (var i = 1; i <= framesPerSecond * seconds; i++)
        {
            camera.Update(Pose((float)i / framesPerSecond), 1f / framesPerSecond);
        }
    }

    private static GliderPose Pose(float time) =>
        new()
        {
            Position = new Vector3(0, 1, time * 100),
            Rotation = Quaternion.Identity,
            Travel = Vector3.UnitZ,
            Speed = 100,
        };
}
