using System.Numerics;

namespace GBlitz.CrossCutting.Models;

/// <summary>Builds meshes from flat faces, for everything that is generated instead of modelled.</summary>
/// <param name="tileSize">Size of a texture on the faces, in metres.</param>
public sealed class MeshBuilder(float tileSize = 1)
{
    private const float MinSlope = 1e-6f; // less is level
    private const float MinArea = 1e-9f;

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

    /// <summary>
    /// Adds a flat, four-sided face. Textures stand upright on it, and continue on neighbours in the same plane.
    /// </summary>
    /// <param name="a">First corner; the others follow around the face, in either direction.</param>
    /// <param name="b">Second corner.</param>
    /// <param name="c">Third corner.</param>
    /// <param name="d">Fourth corner.</param>
    /// <param name="outward">Roughly where the front faces.</param>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
    {
        var normal = Facing(a, b, c, d, outward);
        var level = Vector3.Cross(Vector3.UnitY, normal);
        var right = level.LengthSquared() > MinSlope ? Vector3.Normalize(level) : Vector3.UnitX;
        var down = Vector3.Cross(right, normal);
        AddFace((a, Uv(a)), (b, Uv(b)), (c, Uv(c)), (d, Uv(d)), outward);

        Vector2 Uv(Vector3 corner) =>
            new Vector2(Vector3.Dot(corner, right), Vector3.Dot(corner, down)) / tileSize;
    }

    /// <summary>Adds a flat, four-sided face of a long strip. Textures follow the strip, even around bends.</summary>
    /// <param name="a">First corner, at the start of the face.</param>
    /// <param name="b">Second corner, across from the first.</param>
    /// <param name="c">Third corner, at the end of the face.</param>
    /// <param name="d">Fourth corner, across from the third.</param>
    /// <param name="outward">Roughly where the front faces.</param>
    /// <param name="start">Where the face starts, in metres along the strip.</param>
    /// <param name="end">Where it ends.</param>
    public void Strip(
        Vector3 a,
        Vector3 b,
        Vector3 c,
        Vector3 d,
        Vector3 outward,
        float start,
        float end
    )
    {
        var (from, to) = (start / tileSize, end / tileSize);
        var width = Vector3.Distance(a, b) / tileSize;
        AddFace(
            (a, new(from, 0)),
            (b, new(from, width)),
            (c, new(to, width)),
            (d, new(to, 0)),
            outward
        );
    }

    private static Vector3 Facing(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
    {
        var normal = Vector3.Cross(c - a, d - b);
        if (normal.LengthSquared() < MinArea * MinArea)
        {
            return Vector3.Zero; // nothing to see
        }

        normal = Vector3.Normalize(normal);
        return Vector3.Dot(normal, outward) < 0 ? -normal : normal;
    }

    private void AddFace(
        (Vector3 Place, Vector2 Uv) a,
        (Vector3 Place, Vector2 Uv) b,
        (Vector3 Place, Vector2 Uv) c,
        (Vector3 Place, Vector2 Uv) d,
        Vector3 outward
    )
    {
        var normal = Facing(a.Place, b.Place, c.Place, d.Place, outward);
        if (normal == Vector3.Zero)
        {
            return;
        }

        if (Vector3.Dot(normal, Vector3.Cross(c.Place - a.Place, d.Place - b.Place)) < 0)
        {
            (b, d) = (d, b);
        }

        var tangent = TangentOf(a, b, c, d, normal);
        var first = Add(new Vertex(a.Place, normal, tangent, a.Uv));
        Add(new Vertex(b.Place, normal, tangent, b.Uv));
        Add(new Vertex(c.Place, normal, tangent, c.Uv));
        Add(new Vertex(d.Place, normal, tangent, d.Uv));
        Triangle(first, first + 1, first + 2);
        Triangle(first, first + 2, first + 3);
    }

    /// <summary>Where the texture's X axis points, and whether the texture is mirrored (W).</summary>
    private static Vector4 TangentOf(
        (Vector3 Place, Vector2 Uv) a,
        (Vector3 Place, Vector2 Uv) b,
        (Vector3 Place, Vector2 Uv) c,
        (Vector3 Place, Vector2 Uv) d,
        Vector3 normal
    )
    {
        // from the diagonals, because edges may have no length
        var (place1, place2) = (c.Place - a.Place, d.Place - b.Place);
        var (uv1, uv2) = (c.Uv - a.Uv, d.Uv - b.Uv);
        var area = uv1.X * uv2.Y - uv2.X * uv1.Y;
        var right = (place1 * uv2.Y - place2 * uv1.Y) * MathF.Sign(area);
        var up = (place1 * uv2.X - place2 * uv1.X) * MathF.Sign(area);
        if (right.LengthSquared() < MinSlope * MinSlope)
        {
            return new Vector4(Vector3.Normalize(place1), 1);
        }

        right = Vector3.Normalize(right);
        return new Vector4(right, Vector3.Dot(Vector3.Cross(normal, right), up) < 0 ? -1 : 1);
    }

    /// <summary>
    /// Turns a line around a vertical axis. It is smooth around the axis, and keeps the edges of the line. Traced from the
    /// inside to the outside, the front is above; going down, it is outside.
    /// </summary>
    /// <param name="center">A place on the axis, at a height of 0.</param>
    /// <param name="line">The line: distance from the axis (X), and height (Y).</param>
    /// <param name="steps">How many faces make a full circle.</param>
    /// <param name="from">Where to start, in radians from +Z towards +X.</param>
    /// <param name="to">Where to end.</param>
    public void Revolve(
        Vector3 center,
        ReadOnlySpan<Vector2> line,
        int steps,
        float from = 0,
        float to = MathF.Tau
    )
    {
        var count = Math.Max(1, (int)MathF.Round((to - from) / MathF.Tau * steps));
        var way = 0f;
        for (var part = 0; part < line.Length - 1; part++)
        {
            var (a, b) = (line[part], line[part + 1]);
            var along = Vector2.Normalize(b - a);
            var length = Vector2.Distance(a, b);
            // a whole number of tiles around, so that they meet
            var tiles = MathF.Max(1, MathF.Round((a.X + b.X) / 2 * MathF.Tau / tileSize));
            for (var i = 0; i <= count; i++)
            {
                var angle = float.Lerp(from, to, (float)i / count);
                var (sin, cos) = MathF.SinCos(angle);
                var outward = new Vector3(sin, 0, cos);
                var normal = outward * -along.Y + Vector3.UnitY * along.X;
                var tangent = new Vector4(cos, 0, -sin, 1);
                var u = angle / MathF.Tau * tiles;
                var first = Add(
                    new Vertex(
                        center + outward * a.X + Vector3.UnitY * a.Y,
                        normal,
                        tangent,
                        new Vector2(u, way / tileSize)
                    )
                );
                Add(
                    new Vertex(
                        center + outward * b.X + Vector3.UnitY * b.Y,
                        normal,
                        tangent,
                        new Vector2(u, (way + length) / tileSize)
                    )
                );
                if (i < count)
                {
                    Triangle(first, first + 1, first + 3);
                    Triangle(first, first + 3, first + 2);
                }
            }

            way += length;
        }
    }

    /// <summary>Adds a smooth, curved surface that is visible from both sides.</summary>
    /// <param name="columns">Faces in the first direction.</param>
    /// <param name="rows">Faces in the second direction.</param>
    /// <param name="shape">The surface: a place for every pair of numbers from 0 to 1.</param>
    public void Sheet(int columns, int rows, Func<float, float, Vector3> shape)
    {
        const float step = 0.004f;
        foreach (var side in (ReadOnlySpan<float>)[1, -1])
        {
            var start = (uint)_vertices.Count;
            for (var row = 0; row <= rows; row++)
            {
                for (var column = 0; column <= columns; column++)
                {
                    var (u, v) = ((float)column / columns, (float)row / rows);
                    // slightly inside, because surfaces may end in a point
                    var (u2, v2) = (Math.Clamp(u, step, 1 - step), Math.Clamp(v, step, 1 - step));
                    var right = shape(u2 + step, v2) - shape(u2 - step, v2);
                    var down = shape(u2, v2 + step) - shape(u2, v2 - step);
                    var normal = Vector3.Normalize(Vector3.Cross(down, right)) * side;
                    Add(
                        new Vertex(
                            shape(u, v),
                            normal,
                            new Vector4(Vector3.Normalize(right), side),
                            new Vector2(u, v)
                        )
                    );
                    if (row < rows && column < columns)
                    {
                        var a = start + (uint)(row * (columns + 1) + column);
                        var below = a + (uint)columns + 1;
                        AddPair(side > 0, a, below, below + 1);
                        AddPair(side > 0, a, below + 1, a + 1);
                    }
                }
            }
        }

        void AddPair(bool isFront, uint a, uint b, uint c)
        {
            if (isFront)
            {
                Triangle(a, b, c);
            }
            else
            {
                Triangle(a, c, b);
            }
        }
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
