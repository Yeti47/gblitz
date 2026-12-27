using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Tests.CrossCutting.Models;

public sealed class MeshBuilderTests
{
    public static TheoryData<float, float, float> Normals =>
        new()
        {
            { 0, 0, 1 },
            { 0, 0, -1 },
            { 1, 0, 0 },
            { -1, 0, 0 },
            { 0, 1, 0 },
            { 0, -1, 0 },
            { 1, 1, -1 },
        };

    [Theory]
    [MemberData(nameof(Normals))]
    public void Quad_TextureHasItsRealSize_AndIsNotMirrored(float x, float y, float z)
    {
        const float tileSize = 4;
        var normal = Vector3.Normalize(new Vector3(x, y, z));
        var side = Vector3.Normalize(Vector3.Cross(normal, new Vector3(0.3f, 0.5f, 0.7f)));
        var other = Vector3.Cross(normal, side);
        var builder = new MeshBuilder(tileSize);
        builder.Quad(side, other * 2, -side * 3, -other, normal);

        var vertices = Build(builder).Vertices;
        foreach (var vertex in vertices)
        {
            // the way the shader reads them: the image's right and up, on the surface
            var right = new Vector3(vertex.Tangent.X, vertex.Tangent.Y, vertex.Tangent.Z);
            var up = Vector3.Cross(vertex.Normal, right) * vertex.Tangent.W;
            var way = vertex.Position - vertices[0].Position;
            var uv = (vertex.Uv - vertices[0].Uv) * tileSize;

            Assert.Equal(1, vertex.Tangent.W);
            Assert.Equal(uv.X, Vector3.Dot(way, right), tolerance: 0.001f);
            Assert.Equal(uv.Y, -Vector3.Dot(way, up), tolerance: 0.001f);
        }
    }

    [Fact]
    public void Quad_TextureStandsUprightOnWalls()
    {
        var builder = new MeshBuilder();
        builder.Quad(new(0, 0, 0), new(0, 3, 0), new(2, 3, 0), new(2, 0, 0), Vector3.UnitZ);

        var vertices = Build(builder).Vertices;
        Assert.All(vertices, vertex => Assert.Equal(-vertex.Position.Y, vertex.Uv.Y, 0.001f));
    }

    [Fact]
    public void Strip_TextureFollowsTheStrip()
    {
        var builder = new MeshBuilder(2);
        builder.Strip(
            new(0, 0, 0),
            new(1, 0, 0),
            new(1, 0, 5),
            new(0, 0, 5),
            Vector3.UnitY,
            start: 100,
            end: 105
        );

        var vertices = Build(builder).Vertices;
        Assert.All(vertices, vertex =>
            Assert.Equal((100 + vertex.Position.Z) / 2, vertex.Uv.X, 0.001f)
        );
    }

    [Fact]
    public void Quad_WithoutAnArea_IsLeftOut()
    {
        var builder = new MeshBuilder();
        builder.Quad(Vector3.One, Vector3.One, Vector3.One, Vector3.One, Vector3.UnitY);

        Assert.Empty(Build(builder).Vertices);
    }

    [Fact]
    public void Revolve_FrontIsAbove_OrOutsideWhereTheLineGoesDown()
    {
        var center = new Vector3(3, 1, -2);
        var builder = new MeshBuilder();
        builder.Revolve(center, [new(2, 0), new(5, 0), new(5, -1)], steps: 24);

        var mesh = Build(builder);
        AssertWinding(mesh);
        foreach (var vertex in mesh.Vertices)
        {
            var outward = (vertex.Position - center) with { Y = 0 };
            Assert.True(
                vertex.Normal.Y > 0.99f
                    || Vector3.Dot(vertex.Normal, Vector3.Normalize(outward)) > 0.99f
            );
            Assert.InRange(outward.Length(), 1.99f, 5.01f);
        }
    }

    [Fact]
    public void Revolve_TextureMeetsWhereTheCircleCloses()
    {
        var builder = new MeshBuilder(4);
        builder.Revolve(Vector3.Zero, [new(5, 0), new(6, 0)], steps: 24);

        var vertices = Build(builder).Vertices;
        var turns = vertices[^1].Uv.X - vertices[1].Uv.X;
        Assert.Equal(vertices[1].Position.X, vertices[^1].Position.X, tolerance: 0.001f);
        Assert.Equal(MathF.Round(turns), turns, tolerance: 0.001f);
    }

    [Fact]
    public void Sheet_IsVisibleFromBothSides()
    {
        var builder = new MeshBuilder();
        builder.Sheet(4, 3, (u, v) => new Vector3(u * 2, u * u, v));

        var mesh = Build(builder);
        AssertWinding(mesh);
        Assert.Contains(mesh.Vertices, vertex => vertex.Normal.Y > 0.5f);
        Assert.Contains(mesh.Vertices, vertex => vertex.Normal.Y < -0.5f);
    }

    private static void AssertWinding(MeshData mesh)
    {
        for (var i = 0; i < mesh.Indices.Length; i += 3)
        {
            var a = mesh.Vertices[mesh.Indices[i]];
            var b = mesh.Vertices[mesh.Indices[i + 1]].Position;
            var c = mesh.Vertices[mesh.Indices[i + 2]].Position;
            var facing = Vector3.Cross(b - a.Position, c - a.Position);
            Assert.True(Vector3.Dot(facing, a.Normal) > 0, $"triangle {i / 3}");
        }
    }

    private static MeshData Build(MeshBuilder builder) => builder.Build("Test", new MaterialData());
}
