using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks;

/// <summary>Places a modelled thing several times in the scenery, as one mesh.</summary>
internal static class MeshCopies
{
    /// <summary>One mesh with a copy of another at every place.</summary>
    /// <param name="mesh">The mesh, in model space.</param>
    /// <param name="places">Where the copies go. Rotation, translation, and even scaling only.</param>
    /// <returns>The mesh, in world space.</returns>
    public static MeshData At(this MeshData mesh, IReadOnlyList<Matrix4x4> places)
    {
        var vertices = places.SelectMany(place =>
            mesh.Vertices.Select(vertex => new Vertex(
                Vector3.Transform(vertex.Position, place),
                Vector3.Normalize(Vector3.TransformNormal(vertex.Normal, place)),
                new Vector4(
                    Vector3.Normalize(
                        Vector3.TransformNormal(
                            new Vector3(vertex.Tangent.X, vertex.Tangent.Y, vertex.Tangent.Z),
                            place
                        )
                    ),
                    vertex.Tangent.W
                ),
                vertex.Uv
            ))
        );
        var indices = places.SelectMany(
            (_, copy) => mesh.Indices.Select(index => index + (uint)(copy * mesh.Vertices.Length))
        );
        return mesh with { Vertices = [.. vertices], Indices = [.. indices] };
    }
}
