using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Race;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Tests.Features.Race;

public sealed class TrackModelTests
{
    private static readonly Track Track = new(FrostlineRing.Layout);
    private static readonly ModelData Model = new TrackModel(Track).Build();

    [Fact]
    public void Faces_AreWoundTheWayTheirNormalsPoint()
    {
        foreach (var mesh in Model.Meshes)
        {
            for (var i = 0; i < mesh.Indices.Length; i += 3)
            {
                var a = mesh.Vertices[mesh.Indices[i]];
                var b = mesh.Vertices[mesh.Indices[i + 1]].Position;
                var c = mesh.Vertices[mesh.Indices[i + 2]].Position;
                var facing = Vector3.Cross(b - a.Position, c - a.Position);

                Assert.Equal(1, a.Normal.Length(), tolerance: 0.001f);
                Assert.True(
                    Vector3.Dot(facing, a.Normal) >= -1e-4f,
                    $"{mesh.Name}, triangle {i / 3}"
                );
            }
        }
    }

    [Fact]
    public void Surface_LiesWhereThePhysicsExpectIt_AndLeavesGapsOpen()
    {
        var surface = Model.Meshes.Single(mesh => mesh.Material.Surface == SurfaceKind.Track);
        var gap = Assert.Single(Track.Layout.Gaps);

        foreach (var vertex in surface.Vertices)
        {
            var location = Track.Locate(vertex.Position, vertex.Uv.Y);
            Assert.Equal(0, location.Height, tolerance: 0.05f);
            Assert.False(
                vertex.Uv.Y > gap.Start + 2 && vertex.Uv.Y < gap.End - 2,
                $"surface at {vertex.Uv.Y} m"
            );
        }
    }

    [Fact]
    public void Crystals_StayAwayFromTheTrack()
    {
        var crystals = Model.Meshes.Single(mesh => mesh.Name == "Crystals");
        var line = Enumerable
            .Range(0, (int)Track.Length / 10)
            .Select(i => Track.FrameAt(i * 10).Position)
            .ToArray();

        Assert.NotEmpty(crystals.Vertices);
        foreach (var vertex in crystals.Vertices.Where((_, i) => i % 7 == 0))
        {
            var flat = vertex.Position with { Y = 0 };
            Assert.True(
                line.Min(point => Vector3.Distance(point with { Y = 0 }, flat))
                    > Track.Layout.HalfWidth + 10
            );
        }
    }
}
