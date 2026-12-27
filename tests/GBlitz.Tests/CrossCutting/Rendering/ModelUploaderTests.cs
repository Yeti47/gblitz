using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using GBlitz.CrossCutting.Rendering;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace GBlitz.Tests.CrossCutting.Rendering;

[Trait("Category", "Integration")]
[Collection("GPU")] // SDL belongs to the whole process, so only one test class may have it at a time
public sealed class ModelUploaderTests : IDisposable
{
    private readonly GraphicsContext _graphics = new(
        Options.Create(new GraphicsOptions { Offscreen = true }),
        NullLogger<GraphicsContext>.Instance
    );
    private readonly ModelUploader _uploader;

    public ModelUploaderTests() => _uploader = new ModelUploader(_graphics);

    [Fact]
    public void Meshes_ShareTheImagesTheyHaveInCommon()
    {
        var stone = MaterialData.Load("stone");

        using var one = _uploader.Upload(Model(stone));
        using var three = _uploader.Upload(
            Model(stone, stone with { BaseColor = Vector4.Zero }, stone with { Roughness = 0.5f })
        );

        Assert.Equal(one.TextureBytes, three.TextureBytes);
        Assert.Equal(3 * one.Triangles, three.Triangles);
    }

    public void Dispose()
    {
        _uploader.Dispose();
        _graphics.Dispose();
    }

    private static ModelData Model(params MaterialData[] materials) =>
        new(
            [
                .. materials.Select(material =>
                {
                    var mesh = new MeshBuilder();
                    mesh.Box(-Vector3.One, Vector3.One, Matrix4x4.Identity);
                    return mesh.Build("Box", material);
                }),
            ],
            new Dictionary<string, Matrix4x4>()
        );
}
