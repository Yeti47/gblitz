using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks;

namespace GBlitz.Tests.Features.Tracks;

public sealed class MirrorTests
{
    private static readonly Mirror Mirror = new(2, new Vector2(-10), new Vector2(10));

    [Fact]
    public void Reflect_TurnsUpsideDown_AndStillFacesOutward()
    {
        var mesh = Triangle(new(0, 5, 0), new(0, 5, 1), new(1, 6, 0), new MaterialData());

        var mirrored = Mirror.Reflect(mesh);

        var places = mirrored.Indices.Select(i => mirrored.Vertices[i].Position).ToArray();
        Assert.Equal([-1, -1, -2], places.Select(place => MathF.Round(place.Y)).Order().Reverse());
        // what faced up faces down, so that it is visible from above the water
        Assert.True(FacingOf(mesh).Y > 0);
        Assert.True(FacingOf(mirrored).Y < 0);
    }

    [Fact]
    public void Reflect_LeavesOutWhatIsBelowTheWaterOrFarAway()
    {
        var below = Triangle(new(0, 1, 0), new(0, 1, 1), new(1, 1, 0), new MaterialData());
        var away = Triangle(new(50, 5, 0), new(50, 5, 1), new(51, 5, 0), new MaterialData());

        Assert.Empty(Mirror.Reflect(below).Indices);
        Assert.Empty(Mirror.Reflect(away).Indices);
    }

    [Fact]
    public void Reflect_LeavesOutWhatIsNotSolid()
    {
        var water = new MaterialData { Surface = SurfaceKind.Water };

        var mesh = Triangle(new(0, 5, 0), new(0, 5, 1), new(1, 5, 0), water);

        Assert.Empty(Mirror.Reflect(mesh).Indices);
    }

    private static MeshData Triangle(Vector3 a, Vector3 b, Vector3 c, MaterialData material)
    {
        Vector3[] places = [a, b, c];
        return new MeshData(
            "Test",
            [.. places.Select(place => new Vertex(place, Vector3.UnitY, Vector4.UnitX, default))],
            [0, 1, 2],
            material
        );
    }

    private static Vector3 FacingOf(MeshData mesh)
    {
        var (a, b, c) = (Corner(0), Corner(1), Corner(2));
        return Vector3.Cross(b - a, c - a);

        Vector3 Corner(int i) => mesh.Vertices[mesh.Indices[i]].Position;
    }
}
