using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Gliders;
using GBlitz.Features.Race;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Race;

public sealed class GroundClearanceTests
{
    private static readonly Dictionary<string, ModelData> Models = GliderRoster.All.ToDictionary(
        glider => glider.Name,
        glider => new GlbModelLoader().Load(glider.Model)
    );

    public static TheoryData<string> Names => [.. Models.Keys];

    [Theory]
    [MemberData(nameof(Names))]
    public void LevelGlider_IsNotMoved(string name)
    {
        var pose = Pose(lean: 0, Quaternion.Identity);

        Assert.Equal(pose.Transform, new GroundClearance(Models[name]).Place(pose));
    }

    [Theory]
    [InlineData(0.45f, 0)]
    [InlineData(-0.6f, 0)]
    [InlineData(0.3f, 0.4f)]
    [InlineData(-0.2f, -0.35f)]
    public void TiltedGlider_StaysAboveTheGround(float lean, float pitch)
    {
        var pose = Pose(lean, Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitch));

        foreach (var model in Models.Values)
        {
            var transform = new GroundClearance(model).Place(pose);

            Assert.InRange(LowestPoint(model, transform, pose), 0.05f, 0.12f);
        }
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void WholeRace_NeverTouchesTheGround(string name)
    {
        var model = Models[name];
        var clearance = new GroundClearance(model);
        var tuning = GliderRoster.Find(name).Stats.ToTuning();
        var track = new Track(FrostlineRing.Layout);
        var session = new RaceSession(track, tuning, laps: 1, isDemo: true);
        for (var i = 0; i < 40 * 60; i++)
        {
            session.Advance(default, 1 / 60.0);
            if (i % 12 == 0)
            {
                var pose = session.Pose;
                Assert.True(
                    LowestPoint(model, clearance.Place(pose), pose) > 0.02f,
                    $"touches after {i / 60f:F1} s"
                );
            }
        }
    }

    private static GliderPose Pose(float lean, Quaternion rotation) =>
        new()
        {
            Position = new Vector3(0, 0.9f, 0),
            Rotation = rotation,
            Lean = lean,
            Height = 0.9f,
            SurfaceUp = Vector3.UnitY,
        };

    /// <summary>Height above the surface, over all vertices.</summary>
    private static float LowestPoint(ModelData model, Matrix4x4 transform, GliderPose pose)
    {
        var ground = pose.Position - pose.SurfaceUp * pose.Height;
        return model
            .Meshes.SelectMany(mesh => mesh.Vertices)
            .Min(vertex =>
                Vector3.Dot(Vector3.Transform(vertex.Position, transform) - ground, pose.SurfaceUp)
            );
    }
}
