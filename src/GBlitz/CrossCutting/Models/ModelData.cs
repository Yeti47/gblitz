using System.Numerics;
using System.Runtime.InteropServices;

namespace GBlitz.CrossCutting.Models;

/// <summary>A 3D model in main memory, independent of file format and GPU.</summary>
/// <param name="Meshes">The parts, each with one material.</param>
/// <param name="Sockets">Named attachment points for effects and cameras.</param>
public sealed record ModelData(
    IReadOnlyList<MeshData> Meshes,
    IReadOnlyDictionary<string, Matrix4x4> Sockets
)
{
    /// <summary>Radius around the origin that contains every vertex.</summary>
    public float Radius { get; } =
        Meshes
            .SelectMany(mesh => mesh.Vertices)
            .Select(vertex => vertex.Position.Length())
            .DefaultIfEmpty()
            .Max();
}

/// <summary>Triangles sharing a material, in model space.</summary>
/// <param name="Name">The part's name in the source file.</param>
/// <param name="Vertices">The vertices.</param>
/// <param name="Indices">Three per triangle, counter-clockwise from the front.</param>
/// <param name="Material">The surface.</param>
public sealed record MeshData(
    string Name,
    Vertex[] Vertices,
    uint[] Indices,
    MaterialData Material
);

/// <summary>A vertex, laid out as the shaders read it.</summary>
/// <param name="Position">Position in metres.</param>
/// <param name="Normal">Surface normal.</param>
/// <param name="Tangent">Tangent; W is the bitangent's sign.</param>
/// <param name="Uv">Texture coordinate, origin at the top left.</param>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Vertex(Vector3 Position, Vector3 Normal, Vector4 Tangent, Vector2 Uv);

/// <summary>A glTF metallic-roughness material. Images are encoded files (PNG); empty when not used.</summary>
public sealed record MaterialData
{
    /// <summary>Tint and opacity, multiplied with the base colour image.</summary>
    public Vector4 BaseColor { get; init; } = Vector4.One;

    /// <summary>Emitted light, multiplied with the emissive image.</summary>
    public Vector3 Emissive { get; init; }

    /// <summary>Multiplied with the ORM image's blue channel.</summary>
    public float Metallic { get; init; } = 1;

    /// <summary>Multiplied with the ORM image's green channel.</summary>
    public float Roughness { get; init; } = 1;

    /// <summary>Blended over what is behind it, and visible from both sides.</summary>
    public bool IsTransparent { get; init; }

    /// <summary>What kind of surface it is.</summary>
    public SurfaceKind Surface { get; init; }

    /// <summary>Base colour, sRGB.</summary>
    public ReadOnlyMemory<byte> BaseColorImage { get; init; }

    /// <summary>Tangent-space normals, +Y up.</summary>
    public ReadOnlyMemory<byte> NormalImage { get; init; }

    /// <summary>Occlusion, roughness, metallic in R, G, B.</summary>
    public ReadOnlyMemory<byte> OrmImage { get; init; }

    /// <summary>Emitted light, sRGB.</summary>
    public ReadOnlyMemory<byte> EmissiveImage { get; init; }
}

/// <summary>Surfaces that are drawn differently.</summary>
public enum SurfaceKind
{
    /// <summary>Lit, with the material's images.</summary>
    Standard,

    /// <summary>
    /// A race track, with its markings. Texture coordinates are metres across (from the centre line) and along
    /// (from the start line). The tangent holds half the track's width (X), and 1 where a jump is ahead (Y).
    /// </summary>
    Track,

    /// <summary>
    /// Light without a surface, in the base colour. It fades with the texture coordinate's Y, from 0 to 1. With an
    /// X of 0, it is also soft towards the outline.
    /// </summary>
    Glow,

    /// <summary>
    /// The base colour image, shining by itself. It is laid onto another surface, which stays visible where the image is
    /// transparent.
    /// </summary>
    Picture,
}
