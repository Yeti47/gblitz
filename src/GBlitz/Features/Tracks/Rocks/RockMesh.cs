using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Rocks;

/// <summary>Collects everything made of rock in one mesh, with the light that falls on it.</summary>
/// <param name="light">The light.</param>
internal sealed class RockMesh(BakedLight light)
{
    private readonly MeshBuilder _mesh = new();

    /// <summary>
    /// Adds a smooth surface through a grid of places. With rows leading away from the viewer and columns to the right, the
    /// front is above.
    /// </summary>
    /// <param name="places">The places, by row and column.</param>
    /// <param name="exposure">The state of each place.</param>
    /// <param name="isHole">Whether to leave out the face between a place and the next row and column.</param>
    public void AddGrid(
        Vector3[,] places,
        Func<int, int, Exposure> exposure,
        Func<int, int, bool>? isHole = null
    )
    {
        var (rows, columns) = (places.GetLength(0), places.GetLength(1));
        var vertices = new Vertex[rows * columns];
        Parallel.For(0, rows, row =>
        {
            for (var column = 0; column < columns; column++)
            {
                var ahead =
                    places[Math.Min(row + 1, rows - 1), column]
                    - places[Math.Max(row - 1, 0), column];
                var right = RightOf(row, column);
                if (right.LengthSquared() < 1e-8f)
                {
                    // a boulder's pole, where the whole row is one place: the next row knows better
                    right = RightOf(row == 0 ? 1 : row - 1, column);
                }

                var normal = Vector3.Cross(right, ahead);
                normal = normal.LengthSquared() > 1e-8f ? Vector3.Normalize(normal) : Vector3.UnitY;
                vertices[row * columns + column] = Lit(
                    places[row, column],
                    normal,
                    exposure(row, column)
                );
            }
        });

        Vector3 RightOf(int row, int column) =>
            places[row, Math.Min(column + 1, columns - 1)] - places[row, Math.Max(column - 1, 0)];

        var indices = new uint[vertices.Length];
        for (var i = 0; i < vertices.Length; i++)
        {
            indices[i] = _mesh.Add(vertices[i]);
        }

        for (var row = 0; row < rows - 1; row++)
        {
            for (var column = 0; column < columns - 1; column++)
            {
                if (isHole?.Invoke(row, column) == true)
                {
                    continue;
                }

                var a = row * columns + column;
                // split along the shorter diagonal, which follows ridges and gullies instead of cutting through them
                if (
                    Vector3.DistanceSquared(places[row, column], places[row + 1, column + 1])
                    <= Vector3.DistanceSquared(places[row, column + 1], places[row + 1, column])
                )
                {
                    _mesh.Triangle(indices[a], indices[a + 1], indices[a + columns + 1]);
                    _mesh.Triangle(indices[a], indices[a + columns + 1], indices[a + columns]);
                }
                else
                {
                    _mesh.Triangle(indices[a], indices[a + 1], indices[a + columns]);
                    _mesh.Triangle(indices[a + 1], indices[a + columns + 1], indices[a + columns]);
                }
            }
        }
    }

    /// <summary>
    /// Adds the same surface as <see cref="AddGrid"/>, but every face is flat, and has sharp edges: for what has broken, like
    /// ice.
    /// </summary>
    /// <param name="places">The places, by row and column.</param>
    /// <param name="exposure">The state of each place.</param>
    public void AddFacets(Vector3[,] places, Func<int, int, Exposure> exposure)
    {
        var (rows, columns) = (places.GetLength(0), places.GetLength(1));
        for (var row = 0; row < rows - 1; row++)
        {
            for (var column = 0; column < columns - 1; column++)
            {
                AddFacet((row, column), (row, column + 1), (row + 1, column + 1));
                AddFacet((row, column), (row + 1, column + 1), (row + 1, column));
            }
        }

        void AddFacet((int Row, int Column) a, (int Row, int Column) b, (int Row, int Column) c)
        {
            var (first, second, third) = (
                places[a.Row, a.Column],
                places[b.Row, b.Column],
                places[c.Row, c.Column]
            );
            var normal = Vector3.Cross(second - first, third - first);
            if (normal.LengthSquared() < 1e-8f)
            {
                return; // at a pole
            }

            normal = Vector3.Normalize(normal);
            _mesh.Triangle(
                _mesh.Add(Lit(first, normal, exposure(a.Row, a.Column))),
                _mesh.Add(Lit(second, normal, exposure(b.Row, b.Column))),
                _mesh.Add(Lit(third, normal, exposure(c.Row, c.Column)))
            );
        }
    }

    /// <summary>Adds a cratered boulder.</summary>
    /// <param name="center">Its middle.</param>
    /// <param name="radius">Its size, on average.</param>
    /// <param name="seed">Its shape.</param>
    public void AddBoulder(Vector3 center, float radius, int seed)
    {
        const int rows = 22;
        const int columns = 36;
        const int craters = 7;
        var random = new Random(seed);
        var bowls = Enumerable
            .Range(0, craters)
            .Select(_ =>
                (Direction: RandomDirection(random), Size: 0.22f + 0.4f * random.NextSingle())
            )
            .ToArray();
        var places = new Vector3[rows + 1, columns + 1];
        for (var row = 0; row <= rows; row++)
        {
            for (var column = 0; column <= columns; column++)
            {
                // the last column is exactly the first one again
                var (sin, cos) = MathF.SinCos(row * MathF.PI / rows);
                var (across, along) = MathF.SinCos(column % columns * MathF.Tau / columns);
                var direction = new Vector3(across * sin, -cos, along * sin);
                places[row, column] = center + direction * (radius * Shape(direction));
            }
        }

        AddGrid(places, (_, _) => new Exposure(1));

        float Shape(Vector3 direction)
        {
            var offset = new Vector3(seed * 3.7f, seed * 1.3f, 0);
            var size = 1 + 0.30f * Noise.Layers(direction * 1.6f + offset, 4);
            foreach (var (middle, reach) in bowls)
            {
                var place = Vector3.Distance(direction, middle) / reach;
                size += place < 1 ? 0.22f * reach * (place * place - 1) : 0;
                size += 0.07f * reach * MathF.Exp(-MathF.Pow((place - 1.05f) / 0.2f, 2));
            }

            return size;
        }
    }

    /// <summary>Finishes the mesh.</summary>
    /// <param name="material">The name of the rock's material.</param>
    /// <param name="tint">What its colours are multiplied with.</param>
    /// <param name="molten">The light of what is molten on it.</param>
    /// <returns>The mesh.</returns>
    public MeshData Build(string material, Vector3 tint, Vector3 molten) =>
        _mesh.Build(
            "Rock",
            MaterialData.Load(material) with
            {
                Surface = SurfaceKind.Rock,
                BaseColor = new Vector4(tint, 1),
                Emissive = molten,
            }
        );

    /// <summary>Finishes the mesh with a material of its own.</summary>
    /// <param name="name">Its name.</param>
    /// <param name="material">Its surface: <see cref="SurfaceKind.Rock"/> or <see cref="SurfaceKind.Snow"/>.</param>
    /// <returns>The mesh.</returns>
    public MeshData Build(string name, MaterialData material) => _mesh.Build(name, material);

    private Vertex Lit(Vector3 place, Vector3 normal, Exposure exposure) =>
        new(
            place,
            normal,
            new Vector4(light.At(place, normal) + exposure.Glow, exposure.Openness),
            new Vector2(exposure.Heat + exposure.Ice, exposure.Snow)
        );

    private static Vector3 RandomDirection(Random random)
    {
        var y = random.NextSingle() * 2 - 1;
        var (sin, cos) = MathF.SinCos(random.NextSingle() * MathF.Tau);
        var flat = MathF.Sqrt(1 - y * y);
        return new Vector3(sin * flat, y, cos * flat);
    }
}

/// <summary>What happens to a place on a rock besides the light of lamps.</summary>
/// <param name="Openness">How open it is to the sky, from 0 to 1.</param>
/// <param name="Heat">0 is cold, 1 is molten.</param>
/// <param name="Glow">Light that arrives from something too large to be a lamp, like a lake of lava.</param>
internal readonly record struct Exposure(float Openness, float Heat = 0, Vector3 Glow = default)
{
    /// <summary>Only under snow: 0 is rock, 1 is ice.</summary>
    public float Ice { get; init; }

    /// <summary>Only under snow: how much of it stays. 0 is none, 0.5 is usual, and 1 even covers walls.</summary>
    public float Snow { get; init; }
}
