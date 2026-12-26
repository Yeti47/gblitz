using GBlitz.CrossCutting.Models;

namespace GBlitz.Tests.CrossCutting.Models;

/// <summary>Runs against the real glider: these are the properties the game relies on.</summary>
public sealed class GlbModelLoaderTests
{
    private static readonly ModelData Glider = new GlbModelLoader().Load("gliders/glider_01.glb");

    [Fact]
    public void Load_ReadsBodyAndGlass()
    {
        var body = Assert.Single(Glider.Meshes, mesh => !mesh.Material.IsTransparent);
        var glass = Assert.Single(Glider.Meshes, mesh => mesh.Material.IsTransparent);

        Assert.Equal(17112, body.Indices.Length / 3);
        Assert.False(body.Material.BaseColorImage.IsEmpty);
        Assert.False(body.Material.NormalImage.IsEmpty);
        Assert.False(body.Material.OrmImage.IsEmpty);
        Assert.False(body.Material.EmissiveImage.IsEmpty);
        Assert.True(glass.Material.BaseColorImage.IsEmpty);
        Assert.InRange(glass.Material.BaseColor.W, 0.01f, 0.99f);
    }

    [Fact]
    public void Load_KeepsIndicesInRange_AndVectorsNormalized()
    {
        foreach (var mesh in Glider.Meshes)
        {
            Assert.All(mesh.Indices, index => Assert.True(index < mesh.Vertices.Length));
            Assert.All(mesh.Vertices, vertex =>
                Assert.Equal(1, vertex.Normal.Length(), tolerance: 0.001f)
            );
            Assert.All(mesh.Vertices, vertex => Assert.Equal(1, MathF.Abs(vertex.Tangent.W)));
        }
    }

    [Fact]
    public void Load_NosePointsForward()
    {
        var positions = Glider
            .Meshes.SelectMany(mesh => mesh.Vertices)
            .Select(vertex => vertex.Position)
            .ToList();

        // +Z is forward, and the nose reaches further from the centre of mass than the jets
        Assert.True(positions.Max(p => p.Z) > -positions.Min(p => p.Z));
        Assert.True(Glider.Sockets["Jet_L"].Translation.Z < 0);
        Assert.True(Glider.Sockets["Jet_L"].Translation.X > 0);
        Assert.InRange(Glider.Radius, 4.5f, 5f);
    }

    [Fact]
    public void Load_ReadsEverySocket()
    {
        Assert.Equal(3, Glider.Sockets.Keys.Count(name => name.StartsWith("Jet_")));
        Assert.Equal(6, Glider.Sockets.Keys.Count(name => name.StartsWith("Pad_")));
        Assert.Contains("Pilot_Eye", Glider.Sockets.Keys);
    }
}
