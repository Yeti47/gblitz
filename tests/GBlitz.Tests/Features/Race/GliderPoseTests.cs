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
    public void Lean_IsToTheRight()
    {
        var pose = new GliderPose
        {
            Position = Vector3.Zero,
            Rotation = Quaternion.Identity,
            Lean = 0.4f,
        };

        var up = Vector3.TransformNormal(Vector3.UnitY, pose.Transform);

        Assert.True(up.X < -0.2f, "the canopy tilts towards the pilot's right, which is -X");
    }

    [Fact]
    public void AirSlide_FiresTheBoostersUnderTheOppositeWing()
    {
        var left = SlideInTheAir(new GliderInput(LeftTrigger: true));
        var right = SlideInTheAir(new GliderInput(RightTrigger: true));

        Assert.True(left.Lean < 0 && left.RightBoost > 0.5f && left.LeftBoost == 0, $"{left}");
        Assert.True(right.Lean > 0 && right.LeftBoost > 0.5f && right.RightBoost == 0, $"{right}");
    }

    [Fact]
    public void Dash_FlashesTheOppositeWingsBoosters_AndKeepsTheDirectionOfTravel()
    {
        const float step = 1 / 120f;
        var glider = new Glider(new Track(FrostlineRing.Layout), new GliderTuning());
        for (var i = 0; i < 200; i++)
        {
            glider.Step(new GliderInput(Throttle: 1), step);
        }

        foreach (var isPressed in (bool[])[true, false, true])
        {
            for (var i = 0; i < 6; i++)
            {
                glider.Step(new GliderInput(Throttle: 1, LeftTrigger: isPressed), step);
            }
        }

        var pose = GliderPose.Of(glider);

        Assert.True(pose.RightBoost > 1 && pose.LeftBoost == 0, $"{pose}");
        Assert.True(pose.Lean < 0 && pose.SideSpeed < -10, $"{pose}");
        Assert.True(Vector3.Dot(pose.Travel, pose.Forward) > 0.99f);
    }

    private static GliderPose SlideInTheAir(GliderInput input)
    {
        const float step = 1 / 120f;
        var glider = new Glider(new Track(FrostlineRing.Layout), new GliderTuning());
        for (var i = 0; i < 100; i++)
        {
            glider.Step(new GliderInput(LeftTrigger: true, RightTrigger: true), step);
        }

        glider.Step(default, step); // releasing both triggers jumps
        for (var i = 0; i < 40; i++)
        {
            glider.Step(input, step);
        }

        Assert.True(glider.IsAirborne);
        return GliderPose.Of(glider);
    }

    private static void AssertClose(Vector3 expected, Vector3 actual) =>
        Assert.True(
            Vector3.Distance(expected, actual) < 0.001f,
            $"expected {expected}, got {actual}"
        );
}
