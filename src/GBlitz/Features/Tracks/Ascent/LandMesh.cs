using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>
/// The land's surface: fine where the road meets it, and coarse everywhere else, where it is only seen through haze or from
/// far above. It has round holes for the road, and ends where the <see cref="Summit"/> begins.
/// </summary>
/// <param name="field">Its shape.</param>
internal sealed class LandMesh(LandField field)
{
    /// <summary>Of the holes. The ground ends inside of the tube's wall.</summary>
    public const float HoleRadius = GlorysAscent.TubeRadius + 0.5f;

    private const float HoleBorder = 42; // half of the square that is left out for a hole, and filled up to the circle
    private const int StepsPerSide = 12;
    private const float FineCell = 11;
    private const float FineReach = 330; // around the hole of the dive
    private const float Growth = 1.13f;
    private const float WideCell = 30; // around the lap: enough for the mountain's ridges
    private const float WideReach = 2600; // from the mountain
    private const float FarCell = 190;
    private const float Reach = 7000;

    private readonly MeshBuilder _mesh = new();

    /// <summary>Builds it.</summary>
    /// <param name="material">Its surface.</param>
    /// <returns>Its blocks.</returns>
    public IEnumerable<MeshData> Build(MaterialData material)
    {
        var xs = Lines(LandField.Peak.X, field.Entry.X, field.Exit.X);
        var zs = Lines(LandField.Peak.Y, field.Entry.Y, field.Exit.Y);
        var vertices = new Vertex[xs.Length, zs.Length];
        Parallel.For(0, xs.Length, i =>
        {
            for (var j = 0; j < zs.Length; j++)
            {
                vertices[i, j] = VertexAt(new Vector2(xs[i], zs[j]));
            }
        });

        var indices = new uint[xs.Length, zs.Length];
        for (var i = 0; i < xs.Length; i++)
        {
            for (var j = 0; j < zs.Length; j++)
            {
                indices[i, j] = _mesh.Add(vertices[i, j]);
            }
        }

        for (var i = 0; i + 1 < xs.Length; i++)
        {
            for (var j = 0; j + 1 < zs.Length; j++)
            {
                var middle = new Vector2(xs[i] + xs[i + 1], zs[j] + zs[j + 1]) / 2;
                if (
                    !IsAtHole(middle, field.Entry)
                    && !IsAtHole(middle, field.Exit)
                    && !IsBelowSummit(i, j)
                )
                {
                    AddFace(
                        indices[i, j],
                        indices[i, j + 1],
                        indices[i + 1, j + 1],
                        indices[i + 1, j]
                    );
                }
            }
        }

        bool IsBelowSummit(int i, int j) =>
            MathF.Max(
                MathF.Max(vertices[i, j].Position.Y, vertices[i + 1, j].Position.Y),
                MathF.Max(vertices[i, j + 1].Position.Y, vertices[i + 1, j + 1].Position.Y)
            ) > Summit.LandEnd;

        AddHole(field.Entry);
        AddHole(field.Exit);
        return Blocks.Split(_mesh.Build("Land", material));
    }

    private static bool IsAtHole(Vector2 place, Vector2 hole) =>
        MathF.Max(MathF.Abs(place.X - hole.X), MathF.Abs(place.Y - hole.Y)) < HoleBorder;

    private Vertex VertexAt(Vector2 place)
    {
        const float step = 6;
        const float wide = 45;
        var height = field.HeightAt(place);
        var slope =
            new Vector2(
                field.HeightAt(place + Vector2.UnitX * step)
                    - field.HeightAt(place - Vector2.UnitX * step),
                field.HeightAt(place + Vector2.UnitY * step)
                    - field.HeightAt(place - Vector2.UnitY * step)
            ) / (2 * step);
        var around =
            (
                field.HeightAt(place + Vector2.UnitX * wide)
                + field.HeightAt(place - Vector2.UnitX * wide)
                + field.HeightAt(place + Vector2.UnitY * wide)
                + field.HeightAt(place - Vector2.UnitY * wide)
            ) / 4;
        var open = Math.Clamp(1 - (around - height) / 40, 0.45f, 1);
        return new Vertex(
            new Vector3(place.X, height, place.Y),
            Vector3.Normalize(new Vector3(-slope.X, 1, -slope.Y)),
            new Vector4(1, 0, 0, open),
            new Vector2(field.WoodsAt(place, height, slope.Length()), LandField.SnowAt(height))
        );
    }

    /// <summary>Fills the square around a hole up to its edge.</summary>
    private void AddHole(Vector2 hole)
    {
        const int steps = 4 * StepsPerSide;
        var inner = new uint[steps];
        var outer = new uint[steps];
        for (var i = 0; i < steps; i++)
        {
            var way = Direction(i);
            inner[i] = _mesh.Add(VertexAt(hole + Vector2.Normalize(way) * HoleRadius));
            outer[i] = _mesh.Add(VertexAt(hole + way * HoleBorder));
        }

        for (var i = 0; i < steps; i++)
        {
            var next = (i + 1) % steps;
            AddFace(inner[i], inner[next], outer[next], outer[i]);
        }
    }

    /// <summary>Two triangles, whose front is above: the corners go from +Z to +X, or are turned around.</summary>
    private void AddFace(uint a, uint b, uint c, uint d)
    {
        _mesh.Triangle(a, b, c);
        _mesh.Triangle(a, c, d);
    }

    /// <summary>Around the edge of a square that reaches from -1 to 1, from +X to -Z.</summary>
    private static Vector2 Direction(int step)
    {
        var way = (float)(step % StepsPerSide) / StepsPerSide * 2 - 1;
        return (step / StepsPerSide) switch
        {
            0 => new(way, -1),
            1 => new(1, way),
            2 => new(-way, 1),
            _ => new(-1, -way),
        };
    }

    /// <summary>
    /// Where the grid's lines are along an axis: close together at the entry, and at the borders of both holes.
    /// </summary>
    private static float[] Lines(float middle, float entry, float exit)
    {
        var lines = new List<float> { entry - HoleBorder, entry, entry + HoleBorder };
        foreach (var side in (ReadOnlySpan<int>)[-1, 1])
        {
            var (at, cell) = (entry + side * HoleBorder, FineCell);
            while (MathF.Abs(at - middle) < Reach)
            {
                var limit = MathF.Abs(at - middle) < WideReach ? WideCell : FarCell;
                cell =
                    MathF.Abs(at - entry) < FineReach ? FineCell : MathF.Min(cell * Growth, limit);
                at += side * cell;
                lines.Add(at);
            }
        }

        // the other hole's borders take the place of the lines next to them
        foreach (var border in (ReadOnlySpan<float>)[exit - HoleBorder, exit + HoleBorder])
        {
            if (lines.Any(line => MathF.Abs(line - border) < 0.5f))
            {
                continue; // in line with the first hole
            }

            lines.RemoveAll(line => MathF.Abs(line - border) < 4);
            lines.Add(border);
        }

        return [.. lines.Order()];
    }
}
