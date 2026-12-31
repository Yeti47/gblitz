using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.CrossCutting.Platform;
using SDL;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>Copies models from main memory to the GPU.</summary>
public interface IModelUploader
{
    /// <summary>Uploads a model. Slow (decodes and compresses images): do it while loading, not during a race.</summary>
    /// <param name="model">The model.</param>
    /// <returns>The uploaded model; the caller disposes it.</returns>
    GpuModel Upload(ModelData model);
}

/// <inheritdoc />
/// <param name="graphics">The GPU device.</param>
public sealed unsafe class ModelUploader(GraphicsContext graphics) : IModelUploader, IDisposable
{
    // Stand-ins for missing images: neutral when multiplied, and a normal pointing straight out.
    private static readonly byte[] White = [255, 255, 255, 255];
    private static readonly byte[] FlatNormal = [128, 128, 255, 255];

    private readonly TextureCompressor _compressor = new(graphics);

    /// <inheritdoc />
    public GpuModel Upload(ModelData model)
    {
        var upload = new GpuUpload(graphics.Device);
        var textures = new List<nint>();
        var textureBytes = 0L;
        // meshes may share images
        ImageSource[] sources =
        [
            .. model.Meshes.SelectMany(mesh =>
                new[]
                {
                    new ImageSource(mesh.Material.BaseColorImage, White, ImageKind.Color),
                    new ImageSource(mesh.Material.NormalImage, FlatNormal, ImageKind.Normal),
                    new ImageSource(mesh.Material.OrmImage, White, ImageKind.Data),
                    new ImageSource(mesh.Material.EmissiveImage, White, ImageKind.Color),
                }
            ),
        ];
        ImageSource[] images = [.. sources.Distinct()];
        // Decoding a 4K PNG takes far longer than compressing it, so decode several at once, and take each when it is ready.
        foreach (
            var image in images
                .AsParallel()
                .AsOrdered()
                .WithMergeOptions(ParallelMergeOptions.NotBuffered)
                .Select(GpuUpload.Decode)
        )
        {
            // stand-ins are smaller than the smallest block of a compressed texture
            if (_compressor.IsSupported && image.MipLevels > 1)
            {
                var (texture, bytes) = _compressor.Compress(image);
                textures.Add(texture);
                textureBytes += bytes;
            }
            else
            {
                textures.Add((nint)upload.Texture(image));
                // a full mip chain adds a third
                textureBytes += image.Pixels.LongLength * (image.MipLevels > 1 ? 4 : 3) / 3;
            }
        }

        var meshes = model
            .Meshes.Select(
                (mesh, i) =>
                    CreateMesh(
                        upload,
                        mesh,
                        [
                            .. sources
                                .AsSpan(i * 4, 4)
                                .ToArray()
                                .Select(source => textures[Array.IndexOf(images, source)]),
                        ]
                    )
            )
            .ToArray();
        upload.Submit();
        return new GpuModel(graphics, meshes, [.. textures], textureBytes);
    }

    /// <inheritdoc />
    public void Dispose() => _compressor.Dispose();

    private static GpuMesh CreateMesh(GpuUpload upload, MeshData mesh, ReadOnlySpan<nint> textures)
    {
        var material = mesh.Material;
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var vertex in mesh.Vertices)
        {
            (min, max) = (Vector3.Min(min, vertex.Position), Vector3.Max(max, vertex.Position));
        }

        return new GpuMesh
        {
            Min = min,
            Max = max,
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
                new Vector4(material.Emissive, material.EmissiveImage.IsEmpty ? 0 : 1),
                new Vector4(
                    material.Metallic,
                    material.Roughness,
                    material.Surface == SurfaceKind.Track ? material.Tile : 0,
                    material.Surface == SurfaceKind.Track ? material.Wetness : 0
                )
            ),
            Pass = material switch
            {
                { Surface: SurfaceKind.Track } => MeshPass.Track,
                { Surface: SurfaceKind.Terrain } => MeshPass.Terrain,
                { Surface: SurfaceKind.Mountain } => MeshPass.Mountain,
                { Surface: SurfaceKind.Rock } => MeshPass.Rock,
                { Surface: SurfaceKind.Snow } => MeshPass.Snow,
                { Surface: SurfaceKind.Land } => MeshPass.Land,
                { Surface: SurfaceKind.Cloud } => MeshPass.Cloud,
                { Surface: SurfaceKind.Foliage } => MeshPass.Foliage,
                { Surface: SurfaceKind.Spirit } => MeshPass.Spirit,
                { Surface: SurfaceKind.Sky } => MeshPass.Sky,
                { Surface: SurfaceKind.Storm } => MeshPass.Storm,
                { Surface: SurfaceKind.Water } => MeshPass.Water,
                { Surface: SurfaceKind.Prairie } => MeshPass.Prairie,
                { Surface: SurfaceKind.Grass } => MeshPass.Grass,
                { Surface: SurfaceKind.Glow } => MeshPass.Glow,
                { Surface: SurfaceKind.Lava } => MeshPass.Lava,
                { Surface: SurfaceKind.Smoke } => MeshPass.Smoke,
                { Surface: SurfaceKind.Screen } => MeshPass.Screen,
                { IsTransparent: true } => MeshPass.Transparent,
                _ => MeshPass.Opaque,
            },
        };
    }
}
