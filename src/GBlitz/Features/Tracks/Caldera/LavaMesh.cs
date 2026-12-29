using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Caldera;

/// <summary>Everything that is molten: the lake, and the streams that run into it.</summary>
internal sealed class LavaMesh
{
    private const float LakeTile = 105; // metres that the image covers
    private const float StreamTile = 34;
    private const float LakeSpeed = 1.1f;
    private const float StreamSpeed = 7;
    private const float Lift = 2.2f; // above the ground, whose triangles cut corners
    private const float StepLength = 7;
    private const int MaxSteps = 220;

    private readonly MeshBuilder _mesh = new();

    /// <summary>Adds the surface of the lake. The ground hides it wherever that is higher.</summary>
    /// <param name="low">A corner of its area, seen from above.</param>
    /// <param name="high">The opposite one.</param>
    public void AddLake(Vector2 low, Vector2 high)
    {
        const int cells = 24;
        for (var x = 0; x < cells; x++)
        {
            for (var z = 0; z < cells; z++)
            {
                var a = Corner(x, z);
                var b = Corner(x, z + 1);
                var c = Corner(x + 1, z + 1);
                var d = Corner(x + 1, z);
                _mesh.Triangle(a, b, c);
                _mesh.Triangle(a, c, d);
            }
        }

        uint Corner(int x, int z)
        {
            var place = Vector2.Lerp(low, high, 0) + (high - low) * new Vector2(x, z) / cells;
            return _mesh.Add(
                new Vertex(
                    new Vector3(place.X, CalderaField.LavaLevel, place.Y),
                    Vector3.UnitY,
                    new Vector4(LakeSpeed, LakeTile, 0, 1),
                    place
                )
            );
        }
    }

    /// <summary>Lets a stream run downhill from a place, until it reaches the lake or a hollow.</summary>
    /// <param name="start">Where it begins, seen from above.</param>
    /// <param name="width">How wide it becomes.</param>
    /// <param name="height">The ground.</param>
    /// <returns>The places it runs through.</returns>
    public IReadOnlyList<Vector3> AddStream(Vector2 start, float width, Func<Vector2, float> height)
    {
        var course = Course(start, height);
        if (course.Count < 4)
        {
            return course;
        }

        var along = 0f;
        var last = (Left: (At: Vector3.Zero, Index: 0u), Right: (At: Vector3.Zero, Index: 0u));
        for (var i = 0; i < course.Count; i++)
        {
            var way = course[Math.Min(i + 1, course.Count - 1)] - course[Math.Max(i - 1, 0)];
            var right = Vector2.Normalize(new Vector2(-way.Z, way.X));
            // thin at its source, and spreading where it ends
            var half = width / 2 * (0.25f + 0.75f * MathF.Min(1, i / 8f));
            half *= 1 + 1.5f * MathF.Max(0, 1 - (course.Count - 1 - i) / 4f);
            along += i == 0 ? 0 : Vector3.Distance(course[i], course[i - 1]);

            var left = Edge(-right * half, 0);
            var other = Edge(right * half, half * 2);
            if (i > 0)
            {
                Upward(last.Left, last.Right, other);
                Upward(last.Left, other, left);
            }

            last = (left, other);

            (Vector3 At, uint Index) Edge(Vector2 offset, float across)
            {
                var place = new Vector2(course[i].X, course[i].Z) + offset;
                var at = new Vector3(
                    place.X,
                    MathF.Max(height(place), CalderaField.LavaLevel) + Lift,
                    place.Y
                );
                var index = _mesh.Add(
                    new Vertex(
                        at,
                        Vector3.UnitY,
                        new Vector4(StreamSpeed, StreamTile, 0, 1),
                        new Vector2(across, along)
                    )
                );
                return (at, index);
            }
        }

        return course;
    }

    /// <summary>A face seen from above. Where a stream turns back on itself, it would otherwise lie face down.</summary>
    private void Upward(
        (Vector3 At, uint Index) a,
        (Vector3 At, uint Index) b,
        (Vector3 At, uint Index) c
    )
    {
        var isDown = Vector3.Cross(b.At - a.At, c.At - a.At).Y < 0;
        _mesh.Triangle(a.Index, isDown ? c.Index : b.Index, isDown ? b.Index : c.Index);
    }

    /// <summary>Finishes the mesh.</summary>
    /// <returns>The mesh.</returns>
    public MeshData Build() =>
        _mesh.Build(
            "Lava",
            MaterialData.Load("lava") with
            {
                Surface = SurfaceKind.Lava,
                BaseColor = new Vector4(0.8f, 0.7f, 0.65f, 1),
                Emissive = new Vector3(2.4f, 0.85f, 0.32f),
            }
        );

    private static List<Vector3> Course(Vector2 start, Func<Vector2, float> height)
    {
        var course = new List<Vector3>();
        var (place, heading) = (start, Vector2.Zero);
        for (var i = 0; i < MaxSteps; i++)
        {
            var here = height(place);
            course.Add(new Vector3(place.X, MathF.Max(here, CalderaField.LavaLevel), place.Y));
            if (here < CalderaField.LavaLevel - 1)
            {
                break;
            }

            const float probe = 4;
            var slope = new Vector2(
                height(place + Vector2.UnitX * probe) - height(place - Vector2.UnitX * probe),
                height(place + Vector2.UnitY * probe) - height(place - Vector2.UnitY * probe)
            );
            // keeps some of its way, so that it runs out of small hollows
            heading = heading * 0.55f - slope / MathF.Max(slope.Length(), 1e-3f) * 0.45f;
            if (heading.LengthSquared() < 0.02f)
            {
                break;
            }

            place += Vector2.Normalize(heading) * StepLength;
        }

        return course;
    }
}
