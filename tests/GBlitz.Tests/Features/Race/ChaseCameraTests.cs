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

    [Fact]
    public void Accelerating_PushesTheCameraBack_BrakingPullsItCloser()
    {
        var steady = DistanceAfter(acceleration: 0);

        Assert.True(DistanceAfter(acceleration: 48) > steady + 0.8f);
        Assert.True(DistanceAfter(acceleration: -48) < steady - 0.8f);
    }

    [Fact]
    public void Lean_RollsTheViewAndShiftsItOutwards()
    {
        var camera = new ChaseCamera();
        for (var i = 1; i <= 120; i++)
        {
            camera.Update(Pose(i / 60f) with { Lean = 0.4f }, 1 / 60f);
        }

        // a right turn; right is -X when facing +Z
        Assert.True(camera.Camera.Up.X < -0.08f);
        Assert.True(camera.Camera.Position.X > 0.4f);
    }

    [Fact]
    public void Move_ChangesTheDistance_AndStopsAtBothEnds()
    {
        var camera = new ChaseCamera();
        camera.Move(-1);
        camera.Move(-1);
        Assert.Equal(CameraDistance.Close, camera.Distance);
        var close = Behind(camera);

        camera.Move(1);
        var normal = Behind(camera);

        camera.Move(1);
        camera.Move(1);
        Assert.Equal(CameraDistance.Far, camera.Distance);
        var far = Behind(camera);

        Assert.True(close + 1.5f < normal && normal + 2.5f < far, $"{close}, {normal}, {far}");
        camera.Cycle();
        Assert.Equal(CameraDistance.Close, camera.Distance);

        static float Behind(ChaseCamera camera)
        {
            Follow(camera, framesPerSecond: 60, seconds: 2);
            return 200 - camera.Camera.Position.Z; // where Pose is after 2 seconds
        }
    }

    [Theory]
    [InlineData(-1)] // close
    [InlineData(0)]
    [InlineData(1)] // far
    public void Tilt_LooksDownMoreWithEveryStep_AndStopsAtBothEnds(int distance)
    {
        var camera = new ChaseCamera();
        camera.Move(distance);
        camera.Tilt(-1);
        Assert.Equal(CameraAngle.Flat, camera.Angle);
        var slope = Slope(camera);
        while (camera.Angle != CameraAngle.Steepest)
        {
            camera.Tilt(1);
            var steeper = Slope(camera);
            Assert.True(steeper > slope + 0.08f, $"{camera.Angle}: {steeper} after {slope}");
            slope = steeper;
        }

        camera.Tilt(1);
        Assert.Equal(CameraAngle.Steepest, camera.Angle);
        camera.CycleTilt();
        Assert.Equal(CameraAngle.Flat, camera.Angle);
    }

    [Fact]
    public void SteepestAngle_FromFarAway_StaysBelowTheArches()
    {
        const float archHeight = 10;
        var camera = new ChaseCamera();
        camera.Move(1);
        camera.Tilt(4);

        Follow(camera, framesPerSecond: 60, seconds: 2);

        Assert.InRange(camera.Camera.Position.Y, 6, archHeight - 0.5f);
    }

    [Fact]
    public void Tilt_KeepsTheGliderWhereItIsInThePicture()
    {
        var flat = new ChaseCamera();
        var steep = new ChaseCamera();
        steep.Tilt(2);

        Assert.Equal(GliderBelowMiddle(flat), GliderBelowMiddle(steep), tolerance: 0.01f);

        static float GliderBelowMiddle(ChaseCamera camera)
        {
            var slope = Slope(camera);
            var toGlider = Pose(2).Position - camera.Camera.Position;
            return MathF.Atan2(-toGlider.Y, toGlider.Z) - slope;
        }
    }

    [Fact]
    public void Dash_LeavesTheCameraBehind_ForAMoment()
    {
        var camera = new ChaseCamera();
        Follow(camera, framesPerSecond: 60, seconds: 1);
        for (var i = 1; i <= 12; i++)
        {
            camera.Update(Pose(1 + i / 60f) with { SideSpeed = 25 }, 1 / 60f);
        }

        // the pose itself stays in the middle, so all of this is lag; left is +X
        Assert.InRange(camera.Camera.Position.X, 1.5f, 4.5f);

        for (var i = 13; i <= 100; i++)
        {
            camera.Update(Pose(1 + i / 60f), 1 / 60f);
        }

        Assert.InRange(camera.Camera.Position.X, -0.1f, 0.1f);
    }

    [Fact]
    public void Hit_ShakesTheView_AndFades()
    {
        var camera = new ChaseCamera();
        Follow(camera, framesPerSecond: 60, seconds: 1);

        camera.Hit(1);
        var shaken = Wobble(camera, from: 1);
        var settled = Wobble(camera, from: 2);

        Assert.True(shaken > 0.2f, $"{shaken}");
        Assert.True(settled < 0.05f, $"{settled}");
    }

    /// <summary>How far down the camera looks after two seconds, in radians.</summary>
    private static float Slope(ChaseCamera camera)
    {
        Follow(camera, framesPerSecond: 60, seconds: 2);
        var view = camera.Camera.Target - camera.Camera.Position;
        return MathF.Atan2(-view.Y, view.Z);
    }

    private static float Wobble(ChaseCamera camera, float from)
    {
        var most = 0f;
        for (var i = 1; i <= 60; i++)
        {
            camera.Update(Pose(from + i / 60f), 1 / 60f);
            most = MathF.Max(most, i < 30 || from > 1 ? MathF.Abs(camera.Camera.Target.X) : 0);
        }

        return most;
    }

    private static float DistanceAfter(float acceleration)
    {
        var camera = new ChaseCamera();
        var (position, speed) = (0f, 100f);
        for (var i = 0; i < 60; i++)
        {
            speed += acceleration / 60;
            position += speed / 60;
            // the same speed for the camera's other effects, which depend on it, is close enough here
            camera.Update(
                Pose(0) with
                {
                    Position = new Vector3(0, 1, position),
                    Speed = speed,
                },
                1 / 60f
            );
        }

        return position - camera.Camera.Position.Z;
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
