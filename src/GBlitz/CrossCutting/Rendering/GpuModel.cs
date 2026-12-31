using System.Numerics;
using System.Runtime.InteropServices;
using GBlitz.CrossCutting.Platform;
using SDL;
using static SDL.SDL3;

namespace GBlitz.CrossCutting.Rendering;

/// <summary>A model in GPU memory. Whoever uploads it disposes it.</summary>
public sealed unsafe class GpuModel : IDisposable
{
    private readonly GraphicsContext _graphics;
    private readonly GpuMesh[] _meshes;
    private readonly nint[] _textures; // several meshes may use the same

    internal GpuModel(
        GraphicsContext graphics,
        GpuMesh[] meshes,
        nint[] textures,
        long textureBytes
    )
    {
        _textures = textures;
        _graphics = graphics;
        _meshes = meshes;
        TextureBytes = textureBytes;
    }

    /// <summary>GPU memory taken by the textures, including mipmaps.</summary>
    public long TextureBytes { get; }

    /// <summary>Triangles in one copy.</summary>
    public long Triangles => _meshes.Sum(mesh => mesh.IndexCount / 3L);

    internal ReadOnlySpan<GpuMesh> Meshes => _meshes;

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var mesh in _meshes)
        {
            SDL_ReleaseGPUBuffer(_graphics.Device, mesh.Vertices);
            SDL_ReleaseGPUBuffer(_graphics.Device, mesh.Indices);
        }

        foreach (var texture in _textures)
        {
            SDL_ReleaseGPUTexture(_graphics.Device, (SDL_GPUTexture*)texture);
        }
    }
}

internal readonly unsafe struct GpuMesh
{
    public required SDL_GPUBuffer* Vertices { get; init; }
    public required SDL_GPUBuffer* Indices { get; init; }
    public required uint IndexCount { get; init; }
    public required SDL_GPUTexture* BaseColor { get; init; }
    public required SDL_GPUTexture* Normal { get; init; }
    public required SDL_GPUTexture* Orm { get; init; }
    public required SDL_GPUTexture* Emissive { get; init; }
    public required MaterialUniforms Material { get; init; }
    public required MeshPass Pass { get; init; }

    /// <summary>The box around its vertices, where the model stands at the origin.</summary>
    public required Vector3 Min { get; init; }

    /// <inheritdoc cref="Min"/>
    public required Vector3 Max { get; init; }
}

/// <summary>Matches <c>Material</c> in mesh.frag.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct MaterialUniforms(
    Vector4 BaseColor,
    Vector4 Emissive,
    Vector4 MetallicRoughness
);

/// <summary>When, and with which pipeline, a mesh is drawn.</summary>
internal enum MeshPass
{
    Opaque,
    Track,
    Terrain,
    Mountain,
    Rock,
    Snow,
    Land,
    Cloud,
    Foliage,
    Spirit,
    Lava,
    Screen,
    Sky,
    Storm,
    Water,
    Prairie,
    Grass,
    Transparent,
    Smoke,
    Glow,
}
