using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using SDL;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>Copies models from main memory to the GPU.</summary>
public interface IModelUploader
{
    /// <summary>Uploads a model. Slow (decodes images): do it while loading, not during a race.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The uploaded model; the caller disposes it.</returns>
    GpuModel Upload(ModelData model);
}

/// <inheritdoc />
/// <param name="graphics">The GPU device.</param>
public sealed unsafe class ModelUploader(GraphicsContext graphics) : IModelUploader
{
    // Stand-ins for missing images: neutral when multiplied, and a normal pointing straight out.
    private static readonly byte[] White = [255, 255, 255, 255];
    private static readonly byte[] FlatNormal = [128, 128, 255, 255];

    /// <inheritdoc />
    public GpuModel Upload(ModelData model)
    {
        // Decoding a 4K PNG takes far longer than uploading it, so decode all of them at once.
        var images = model
            .Meshes.SelectMany(mesh =>
                new[]
                {
                    new ImageSource(mesh.Material.BaseColorImage, White, IsColor: true),
                    new ImageSource(mesh.Material.NormalImage, FlatNormal, IsColor: false),
                    new ImageSource(mesh.Material.OrmImage, White, IsColor: false),
                    new ImageSource(mesh.Material.EmissiveImage, White, IsColor: true),
                }
            )
            .AsParallel()
            .AsOrdered()
            .Select(GpuUpload.Decode)
            .ToArray();

        var upload = new GpuUpload(graphics);
        var textures = images.Select(image => (nint)upload.Texture(image)).ToArray();
        var meshes = model
            .Meshes.Select((mesh, i) => CreateMesh(upload, mesh, textures.AsSpan(i * 4, 4)))
            .ToArray();
        upload.Submit();

        // a full mip chain adds a third
        var textureBytes = images.Sum(image =>
            image.Pixels.LongLength * (image.MipLevels > 1 ? 4 : 3) / 3
        );
        return new GpuModel(graphics, meshes, textureBytes);
    }

    private static GpuMesh CreateMesh(GpuUpload upload, MeshData mesh, ReadOnlySpan<nint> textures)
    {
        var material = mesh.Material;
        return new GpuMesh
        {
            Vertices = upload.Buffer<Vertex>(
                mesh.Vertices,
                SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_VERTEX
            ),
            Indices = upload.Buffer<uint>(
                mesh.Indices,
                SDL_GPUBufferUsageFlags.SDL_GPU_BUFFERUSAGE_INDEX
            ),
            IndexCount = (uint)mesh.Indices.Length,
            BaseColor = (SDL_GPUTexture*)textures[0],
            Normal = (SDL_GPUTexture*)textures[1],
            Orm = (SDL_GPUTexture*)textures[2],
            Emissive = (SDL_GPUTexture*)textures[3],
            Material = new MaterialUniforms(
                material.BaseColor,
                new Vector4(material.Emissive, 0),
                new Vector4(material.Metallic, material.Roughness, 0, 0)
            ),
            Pass = material switch
            {
                { Surface: SurfaceKind.Track } => MeshPass.Track,
                { Surface: SurfaceKind.Glow } => MeshPass.Glow,
                { IsTransparent: true } => MeshPass.Transparent,
                _ => MeshPass.Opaque,
            },
        };
    }
}
