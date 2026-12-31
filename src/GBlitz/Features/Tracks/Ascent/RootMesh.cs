using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>Collects everything that is round and winds along a line, like roots.</summary>
internal sealed class RootMesh
{
    private const float Tile = 5; // metres that a picture of the bark covers

    private readonly MeshBuilder _mesh = new();

    /// <summary>Adds a root. Its ends are open, so they should be hidden, or come to a point.</summary>
    /// <param name="line">The line through its middle.</param>
    /// <param name="sides">How many faces it has around.</param>
    public void Add(IReadOnlyList<RootKnot> line, int sides)
    {
        // the bark goes around a whole number of times, and equally often along all of the root
        var around = MathF.Max(1, MathF.Round(line.Max(knot => knot.Radius) * MathF.Tau / Tile));
        var side = Vector3.Zero;
        var length = 0f;
        for (var i = 0; i < line.Count; i++)
        {
            var next = line[Math.Min(i + 1, line.Count - 1)].Place;
            var last = line[Math.Max(i - 1, 0)].Place;
            var forward = Vector3.Normalize(next - last);
            // carried along from ring to ring, so that the root doesn't twist
            side -= forward * Vector3.Dot(side, forward);
            if (side.LengthSquared() < 1e-4f)
            {
                var helper = MathF.Abs(forward.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
                side = Vector3.Cross(forward, helper);
            }

            side = Vector3.Normalize(side);
            length += i == 0 ? 0 : Vector3.Distance(line[i].Place, last);
            AddRing(line[i], forward, side, sides, around, length, isLast: i == line.Count - 1);
        }
    }

    /// <summary>Finishes the mesh.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="material">Its surface.</param>
    /// <returns>Its blocks.</returns>
    public IEnumerable<MeshData> Build(string name, MaterialData material) =>
        Blocks.Split(_mesh.Build(name, material));

    private void AddRing(
        RootKnot knot,
        Vector3 forward,
        Vector3 side,
        int sides,
        float around,
        float length,
        bool isLast
    )
    {
        var other = Vector3.Cross(forward, side);
        for (var i = 0; i <= sides; i++)
        {
            var (sin, cos) = MathF.SinCos(i % sides * MathF.Tau / sides);
            var normal = side * cos + other * sin;
            var index = _mesh.Add(
                new Vertex(
                    knot.Place + normal * knot.Radius,
                    normal,
                    new Vector4(Vector3.Cross(forward, normal), -1),
                    new Vector2(around * i / sides, length / Tile)
                )
            );
            if (i < sides && !isLast)
            {
                var ahead = index + (uint)sides + 1;
                _mesh.Triangle(index, index + 1, ahead + 1);
                _mesh.Triangle(index, ahead + 1, ahead);
            }
        }
    }
}

/// <summary>A place on the line through the middle of a root.</summary>
/// <param name="Place">The place.</param>
/// <param name="Radius">How thick the root is there.</param>
internal readonly record struct RootKnot(Vector3 Place, float Radius);
