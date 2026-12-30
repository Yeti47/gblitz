using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Rocks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>The cave of ice in the mountain: its walls, icicles, glowing crystals, and an arch at either end.</summary>
internal sealed class Cave
{
    private const int Columns = 72; // around the axis
    private const float CrystalSpacing = 27;
    private const float Seam = -MathF.PI / 2; // where the walls begin and end: below the track
    private const float ArchDepth = 10; // outwards
    private const float ArchWidth = 13; // half of it

    private static readonly Vector3 Cyan = new(0.08f, 1.5f, 2.6f);
    private static readonly Vector3 Violet = new(1.05f, 0.35f, 2.7f);

    private readonly CaveShape _shape;
    private readonly RockMesh _ice;
    private readonly MeshBuilder _cyan = new();
    private readonly MeshBuilder _violet = new();
    private readonly MeshBuilder _shade = new();
    private readonly Random _random = new(8);

    /// <summary>Puts up the crystals, whose light falls on the ice.</summary>
    /// <param name="shape">The space inside.</param>
    public Cave(CaveShape shape)
    {
        _shape = shape;
        var light = new BakedLight();
        AddCrystals(light);
        _ice = new RockMesh(light);
    }

    /// <summary>Builds it.</summary>
    /// <param name="snow">The surface of the ice.</param>
    /// <returns>Its parts, in world space.</returns>
    public IEnumerable<MeshData> Build(MaterialData snow)
    {
        AddWalls();
        AddIcicles();
        AddArch(_shape.Slices[0], outward: -1);
        AddArch(_shape.Slices[^1], outward: 1);
        AddShade();
        return
        [
            _ice.Build("Cave", snow),
            _cyan.Build("Cave crystals", PeakMaterials.Glowing(Cyan * 0.9f)),
            _violet.Build("Cave crystals", PeakMaterials.Glowing(Violet * 0.9f)),
            _shade.Build("Cave shade", PeakMaterials.Plain(Vector3.Zero)),
        ];
    }

    private void AddWalls()
    {
        var slices = _shape.Slices;
        var places = new Vector3[slices.Count, Columns + 1];
        for (var row = 0; row < slices.Count; row++)
        {
            for (var column = 0; column <= Columns; column++)
            {
                var angle = Seam + column % Columns * MathF.Tau / Columns;
                var radius = CaveShape.RadiusAt(slices[row].Along, angle);
                places[row, column] = slices[row].At(angle, radius);
            }
        }

        _ice.AddGrid(places, (row, _) => new Exposure(OpennessAt(row)) { Ice = 1, Snow = 0.2f });
    }

    /// <summary>How much daylight gets to a cross-section: only what comes in at the ends.</summary>
    private float OpennessAt(int row)
    {
        const float reach = 45;
        var toEnd = MathF.Min(row, _shape.Slices.Count - 1 - row) * CaveShape.Spacing;
        return 0.12f + 0.6f * MathF.Exp(-toEnd / reach);
    }

    private void AddIcicles()
    {
        const int sides = 6;
        for (var row = 1; row < _shape.Slices.Count - 1; row++)
        {
            for (var i = 0; i < 3; i++)
            {
                var angle = MathF.PI * (0.22f + 0.56f * _random.NextSingle());
                var length = 1.2f + 5.5f * MathF.Pow(_random.NextSingle(), 3);
                AddIcicle(_shape.Slices[row], angle, 0, length, OpennessAt(row), sides);
            }
        }
    }

    private void AddIcicle(
        in CaveShape.Slice slice,
        float angle,
        float out2,
        float length,
        float openness,
        int sides
    )
    {
        var radius = CaveShape.RadiusAt(slice.Along, angle);
        var root = slice.At(angle, radius + 0.4f) + slice.Forward * out2;
        var thickness = 0.16f + length * 0.075f;
        var places = new Vector3[4, sides + 1];
        ReadOnlySpan<(float Down, float Width)> rings =
        [
            (0, 1),
            (0.3f, 0.62f),
            (0.68f, 0.3f),
            (1, 0.02f),
        ];
        for (var ring = 0; ring < rings.Length; ring++)
        {
            for (var side = 0; side <= sides; side++)
            {
                var (sin, cos) = MathF.SinCos(side % sides * MathF.Tau / sides);
                places[ring, side] =
                    root
                    + new Vector3(cos, 0, sin) * (thickness * rings[ring].Width)
                    - Vector3.UnitY * (length * rings[ring].Down);
            }
        }

        _ice.AddGrid(places, (_, _) => new Exposure(openness + 0.15f) { Ice = 1, Snow = 0 });
    }

    /// <summary>A thick, uneven frame around an end. It covers where the ground has a hole for the cave.</summary>
    private void AddArch(CaveShape.Slice slice, int outward)
    {
        const int rows = 64;
        const int columns = 26;
        const float below = 0.42f; // radians below the axis, where it ends in the ground
        var places = new Vector3[rows + 1, columns + 1];
        for (var row = 0; row <= rows; row++)
        {
            var angle = -below + (MathF.PI + 2 * below) * row / rows;
            var inner = CaveShape.RadiusAt(slice.Along, angle);
            for (var column = 0; column <= columns; column++)
            {
                var (sin, cos) = MathF.SinCos(MathF.PI * column / columns);
                var seed = new Vector3(row / 5f, column / 5f, slice.Along / 100 + 2);
                // free of the way through, and rougher farther out
                var rough = 6.5f * Noise.Layers(seed, 3) * MathF.Min(1, column / 6f);
                var radius = inner + ArchWidth * (1 - cos) + rough;
                var out2 = outward * (ArchDepth * sin * (1 + 0.1f * rough) - 2);
                places[row, column] = slice.At(angle, radius) + slice.Forward * out2;
            }
        }

        // the front has to face away from the cave, whichever end it is
        if (outward > 0)
        {
            Mirror(places);
        }

        _ice.AddGrid(places, (_, column) =>
            new Exposure(column < 4 ? 0.6f : 1) { Ice = column < 12 ? 1 : 0.3f, Snow = 0.55f }
        );
        for (var i = 0; i < 46; i++)
        {
            var angle = MathF.PI * (0.1f + 0.8f * _random.NextSingle());
            var length = 1.5f + 5 * MathF.Pow(_random.NextSingle(), 2);
            AddIcicle(slice, angle, outward * 5 * _random.NextSingle(), length, 0.85f, 6);
        }
    }

    private static void Mirror(Vector3[,] places)
    {
        var columns = places.GetLength(1);
        for (var row = 0; row < places.GetLength(0); row++)
        {
            for (var column = 0; column < columns / 2; column++)
            {
                (places[row, column], places[row, columns - 1 - column]) = (
                    places[row, columns - 1 - column],
                    places[row, column]
                );
            }
        }
    }

    /// <summary>Clusters of glowing crystals along the foot of both walls.</summary>
    private void AddCrystals(BakedLight light)
    {
        var step = (int)(CrystalSpacing / CaveShape.Spacing);
        for (var row = step; row < _shape.Slices.Count - step; row += step)
        {
            var slice = _shape.Slices[row];
            var isRight = row / step % 2 == 0;
            var isViolet = row / step % 5 == 0;
            var angle = isRight ? -0.32f : MathF.PI + 0.32f;
            var radius = CaveShape.RadiusAt(slice.Along, angle);
            var foot = slice.At(angle, radius + 0.5f);
            var inward = slice.Right * (isRight ? -1 : 1);
            for (var i = 0; i < 6; i++)
            {
                var lean = Vector3.Normalize(
                    inward * (0.25f + 0.6f * _random.NextSingle())
                        + Vector3.UnitY
                        + slice.Forward * (_random.NextSingle() - 0.5f) * 1.4f
                );
                var place = foot + slice.Forward * ((_random.NextSingle() - 0.5f) * 5);
                var length = 1.6f + 3.2f * _random.NextSingle();
                AddShard(isViolet ? _violet : _cyan, place, lean, length, 0.16f * length);
            }

            light.Add(
                foot + inward * 3 + Vector3.UnitY * 3,
                (isViolet ? Violet : Cyan) * 1.25f,
                range: 42
            );
        }
    }

    /// <summary>A pointed, six-sided crystal.</summary>
    private static void AddShard(
        MeshBuilder mesh,
        Vector3 foot,
        Vector3 axis,
        float length,
        float radius
    )
    {
        const int sides = 6;
        var right = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitZ));
        var front = Vector3.Cross(right, axis);
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Around(i), Around(i + 1));
            var shoulder = axis * (length * 0.7f);
            var tip = foot + axis * length;
            mesh.Quad(foot + a, foot + b, foot + b + shoulder, foot + a + shoulder, a + b);
            mesh.Quad(foot + a + shoulder, foot + b + shoulder, tip, tip + (a - b) * 0.01f, a + b);
        }

        Vector3 Around(int i)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / sides);
            return (right * cos + front * sin) * radius;
        }
    }

    /// <summary>
    /// A plain shell inside the rock around the cave. Nobody sees it, but it keeps the sun off the track: the ground, which
    /// is far too large for that, casts no shadows.
    /// </summary>
    private void AddShade()
    {
        const int sides = 8;
        const int stride = 4;
        const float radius = 27;
        for (var row = 2; row + stride < _shape.Slices.Count - 2; row += stride)
        {
            var (from, to) = (_shape.Slices[row], _shape.Slices[row + stride]);
            for (var i = 0; i < sides; i++)
            {
                var (a, b) = (i * MathF.PI / sides, (i + 1) * MathF.PI / sides);
                _shade.Quad(
                    from.At(a, radius),
                    from.At(b, radius),
                    to.At(b, radius),
                    to.At(a, radius),
                    from.At((a + b) / 2, 1) - from.Axis
                );
            }
        }
    }
}
