using System.Numerics;

namespace GBlitz.CrossCutting.Models;

/// <summary>Builds meshes from flat faces, for everything that is generated instead of modelled.</summary>
public sealed class MeshBuilder
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    /// <summary>Adds a vertex, for custom shapes. Connect them with <see cref="Triangle"/>.</summary>
    /// <param name="vertex">The vertex.</param>
    /// <returns>Its index.</returns>
    public uint Add(in Vertex vertex)
    {
        _vertices.Add(vertex);
        return (uint)_vertices.Count - 1;
    }

    /// <summary>Connects three vertices, counter-clockwise when seen from the front.</summary>
    /// <param name="a">First vertex.</param>
    /// <param name="b">Second vertex.</param>
    /// <param name="c">Third vertex.</param>
    public void Triangle(uint a, uint b, uint c) => _indices.AddRange([a, b, c]);

    /// <summary>Adds a flat, four-sided face.</summary>
    /// <param name="a">First corner; the others follow around the face, in either direction.</param>
    /// <param name="b">Second corner.</param>
    /// <param name="c">Third corner.</param>
    /// <param name="d">Fourth corner.</param>
    /// <param name="outward">Roughly where the front faces.</param>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
    {
        var normal = Vector3.Normalize(Vector3.Cross(c - a, d - b));
        if (Vector3.Dot(normal, outward) < 0)
        {
            normal = -normal;
            (b, d) = (d, b);
        }

        var tangent = new Vector4(Vector3.Normalize(c - a), 1);
        var first = Add(new Vertex(a, normal, tangent, Vector2.Zero));
        Add(new Vertex(b, normal, tangent, Vector2.UnitX));
        Add(new Vertex(c, normal, tangent, Vector2.One));
        Add(new Vertex(d, normal, tangent, Vector2.UnitY));
        Triangle(first, first + 1, first + 2);
        Triangle(first, first + 2, first + 3);
    }

    /// <summary>Adds a box.</summary>
    /// <param name="min">Lowest corner.</param>
    /// <param name="max">Highest corner.</param>
    /// <param name="transform">Where the box goes (rotation and translation only).</param>
    public void Box(Vector3 min, Vector3 max, in Matrix4x4 transform)
    {
        Span<Vector3> corners = stackalloc Vector3[8];
        for (var i = 0; i < 8; i++)
        {
            var corner = new Vector3(
                (i & 1) == 0 ? min.X : max.X,
                (i & 2) == 0 ? min.Y : max.Y,
                (i & 4) == 0 ? min.Z : max.Z
            );
            corners[i] = Vector3.Transform(corner, transform);
        }

        var x = Vector3.TransformNormal(Vector3.UnitX, transform);
        var y = Vector3.TransformNormal(Vector3.UnitY, transform);
        var z = Vector3.TransformNormal(Vector3.UnitZ, transform);
        Quad(corners[0], corners[2], corners[6], corners[4], -x);
        Quad(corners[1], corners[3], corners[7], corners[5], x);
        Quad(corners[0], corners[1], corners[5], corners[4], -y);
        Quad(corners[2], corners[3], corners[7], corners[6], y);
        Quad(corners[0], corners[1], corners[3], corners[2], -z);
        Quad(corners[4], corners[5], corners[7], corners[6], z);
    }

    /// <summary>Finishes the mesh.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="material">Its surface.</param>
    /// <returns>The mesh.</returns>
    public MeshData Build(string name, MaterialData material) =>
        new(name, [.. _vertices], [.. _indices], material);
}
