using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// What stands on the plains: boulders of iron rock, glass that lightning has melted out of the ground, rods that attract it,
/// and the lodestone that the road forks around.
/// </summary>
/// <param name="field">The ground.</param>
/// <param name="lodestone">The middle of the lodestone, between the two roads.</param>
/// <param name="coil">The coil, which is not covered by <see cref="ReachField.DistanceToRoad"/>.</param>
internal sealed class Roadside(ReachField field, Vector2 lodestone, Coil coil)
{
    private const float CoilRoom = 215; // free ground around the coil's axis
    private const float CrystalTile = 5;
    private const float LodestoneTile = 14;

    private readonly MeshBuilder _rock = new();
    private readonly MeshBuilder _lodestone = new(LodestoneTile);
    private readonly MeshBuilder _glass = new(CrystalTile);
    private readonly MeshBuilder _metal = new();
    private readonly MeshBuilder _tips = new();
    private readonly MeshBuilder _veins = new();

    /// <summary>Generates it, always in the same places.</summary>
    /// <param name="rock">The surface of the plains, which rock is a part of.</param>
    /// <returns>Its parts, in world space.</returns>
    public IEnumerable<MeshData> Build(MaterialData rock)
    {
        AddBoulders();
        AddGlass();
        AddRods();
        AddLodestone();
        return
        [
            .. Blocks.Split(_rock.Build("Boulders", rock)),
            .. Blocks.Split(
                _glass.Build(
                    "Lightning glass",
                    MaterialData.Load("crystal") with
                    {
                        BaseColor = new Vector4(0.42f, 0.55f, 0.80f, 1),
                        Emissive = new Vector3(0.05f, 0.08f, 0.22f), // light that gets lost inside
                    }
                )
            ),
            _metal.Build(
                "Lightning rods",
                MaterialData.Load("metal") with
                {
                    BaseColor = new Vector4(0.80f, 0.76f, 0.95f, 1),
                }
            ),
            _tips.Build("Rod tips", ReachMaterials.Glowing(ReachMaterials.Charge)),
            _lodestone.Build(
                "Lodestone",
                MaterialData.Load("crystal") with
                {
                    BaseColor = new Vector4(0.11f, 0.09f, 0.14f, 1),
                }
            ),
            _veins.Build("Lodestone veins", ReachMaterials.Glowing(ReachMaterials.Magnetism)),
        ];
    }

    private void AddBoulders()
    {
        const int clusters = 330;
        var random = new Random(21);
        foreach (var spot in SpotsBeside(random, clusters, 34, 330))
        {
            var size = 1.6f + 8.5f * MathF.Pow(random.NextSingle(), 2.6f);
            var count = 1 + random.Next(4);
            for (var i = 0; i < count; i++)
            {
                var (sin, cos) = MathF.SinCos(random.NextSingle() * MathF.Tau);
                var place = spot + new Vector2(sin, cos) * (i == 0 ? 0 : size * 1.7f);
                var radius = size * (i == 0 ? 1 : 0.35f + 0.35f * random.NextSingle());
                if (field.DistanceToRoad(place) > 24 + radius * 1.4f)
                {
                    AddBoulder(place, radius, random.Next(1000));
                }
            }
        }
    }

    private void AddBoulder(Vector2 spot, float radius, int seed)
    {
        const int rows = 9;
        const int columns = 14;
        var middle = new Vector3(spot.X, field.HeightAt(spot) + radius * 0.15f, spot.Y);
        var places = new Vector3[rows + 1, columns];
        for (var row = 0; row <= rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var (sin, cos) = MathF.SinCos(row * MathF.PI / rows);
                var (across, along) = MathF.SinCos(column * MathF.Tau / columns);
                var way = new Vector3(across * sin, cos, along * sin);
                var rough = Noise.Layers(way * 1.7f + new Vector3(seed * 3.7f, seed * 1.3f, 0), 3);
                // broken along flat layers
                var height = way.Y * 0.8f;
                height = float.Lerp(height, MathF.Round(height * 3.5f) / 3.5f, 0.6f);
                places[row, column] =
                    middle + new Vector3(way.X, height, way.Z) * (radius * (1 + 0.75f * rough));
            }
        }

        var indices = new uint[rows + 1, columns];
        for (var row = 0; row <= rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var down =
                    places[Math.Min(row + 1, rows), column] - places[Math.Max(row - 1, 0), column];
                var side =
                    places[Math.Clamp(row, 1, rows - 1), (column + 1) % columns]
                    - places[Math.Clamp(row, 1, rows - 1), (column + columns - 1) % columns];
                var normal = Vector3.Cross(down, side);
                normal =
                    normal.LengthSquared() > 1e-8f
                        ? Vector3.Normalize(normal)
                        : Vector3.UnitY * (row == 0 ? 1 : -1);
                var open = Math.Clamp(0.65f + 0.35f * normal.Y, 0.4f, 1);
                indices[row, column] = _rock.Add(
                    new Vertex(
                        places[row, column],
                        normal,
                        new Vector4(1, 0, 0, open),
                        Vector2.Zero
                    )
                );
            }
        }

        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var next = (column + 1) % columns;
                _rock.Triangle(
                    indices[row, column],
                    indices[row + 1, column],
                    indices[row + 1, next]
                );
                _rock.Triangle(indices[row, column], indices[row + 1, next], indices[row, next]);
            }
        }
    }

    private void AddGlass()
    {
        const int clusters = 420;
        var random = new Random(8);
        foreach (var spot in SpotsBeside(random, clusters, 27, 95))
        {
            var size = 1.2f + 4.2f * MathF.Pow(random.NextSingle(), 2);
            // where it strikes most often, the glass grows tallest
            size *= 1 + 0.8f * Math.Clamp(field.HeightAt(spot) / 60, 0, 1);
            var shards = 3 + random.Next(4);
            for (var i = 0; i < shards; i++)
            {
                var (sin, cos) = MathF.SinCos(random.NextSingle() * MathF.Tau);
                var away = new Vector3(sin, 0, cos);
                var place = spot + new Vector2(sin, cos) * (size * 0.45f * random.NextSingle());
                AddShard(
                    new Vector3(place.X, field.HeightAt(place) - 0.4f, place.Y),
                    Vector3.Normalize(Vector3.UnitY + away * (0.15f + 0.55f * random.NextSingle())),
                    size * (0.10f + 0.06f * random.NextSingle()),
                    size * (0.6f + 0.9f * random.NextSingle()),
                    _glass
                );
            }
        }
    }

    /// <summary>A splinter with six sides and a tip.</summary>
    private static void AddShard(
        Vector3 foot,
        Vector3 axis,
        float radius,
        float height,
        MeshBuilder mesh
    )
    {
        const int sides = 6;
        var right = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitZ));
        var front = Vector3.Cross(right, axis);
        var tip = foot + axis * height;
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Side(i), Side(i + 1));
            // unequal shoulders, as if it were broken
            var (left, next) = (Shoulder(i), Shoulder(i + 1));
            mesh.Quad(foot + a, foot + b, foot + b + next, foot + a + left, a + b);
            var edge = (a - b) * 0.001f; // a triangle, so two corners share a place
            mesh.Quad(foot + a + left, foot + b + next, tip, tip + edge, a + b);
        }

        Vector3 Shoulder(int index) => axis * height * (0.62f + 0.16f * (index % sides % 3));

        Vector3 Side(int index)
        {
            var (sin, cos) = MathF.SinCos(index * MathF.Tau / sides);
            return (right * cos + front * sin) * radius;
        }
    }

    private void AddRods()
    {
        const int rods = 46;
        var random = new Random(4);
        foreach (var spot in SpotsBeside(random, rods, 44, 150))
        {
            var height = 34 + 34 * random.NextSingle();
            var (sin, cos) = MathF.SinCos(random.NextSingle() * MathF.Tau);
            var bend = new Vector3(sin, 0, cos) * 4;
            var foot = new Vector3(spot.X, field.HeightAt(spot) - 2, spot.Y);
            const float tip = 0.93f; // of its height
            Tube.Add(_metal, 9, 5, At, share => 1.15f * (1.08f - share));
            Tube.Add(_tips, 1, 5, part => At(tip + part * (1 - tip)), part => 0.22f - 0.17f * part);
            for (var i = 1; i <= 3; i++)
            {
                // insulators
                var share = 0.35f + i * 0.13f;
                Tube.Add(
                    _metal,
                    2,
                    7,
                    part => At(share + (part - 0.5f) * 0.02f),
                    part => 0.3f + 1.5f * (1 - MathF.Abs(2 * part - 1))
                );
            }

            Vector3 At(float share) =>
                foot + Vector3.UnitY * (height * share) + bend * (share * share);
        }
    }

    /// <summary>The magnetic rock that the shortcut leads past: dark pillars with light in their cracks.</summary>
    private void AddLodestone()
    {
        const int pillars = 26;
        var random = new Random(17);
        for (var i = 0; i < pillars; i++)
        {
            var (sin, cos) = MathF.SinCos(i * 2.4f); // the golden angle spreads them evenly
            var share = MathF.Sqrt((i + 0.5f) / pillars);
            var spot = lodestone + new Vector2(sin * 48, cos * 260) * share;
            var radius = 4 + 5 * random.NextSingle();
            var room = field.DistanceToRoad(spot) - 30 - radius;
            if (room < 0)
            {
                continue;
            }

            var height = (20 + 46 * random.NextSingle()) * (1.15f - 0.7f * share);
            var axis = Vector3.Normalize(new Vector3(sin * 0.22f * share, 1, cos * 0.30f * share));
            var foot = new Vector3(spot.X, field.HeightAt(spot) - 2, spot.Y);
            AddPillar(foot, axis, radius, height, random);
        }
    }

    private void AddPillar(Vector3 foot, Vector3 axis, float radius, float height, Random random)
    {
        const int sides = 6;
        var right = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitZ));
        var front = Vector3.Cross(right, axis);
        var tops = Enumerable
            .Range(0, sides)
            .Select(_ => 0.86f + 0.14f * random.NextSingle())
            .ToArray();
        for (var i = 0; i < sides; i++)
        {
            var (a, b) = (Side(i), Side(i + 1));
            var (left, next) = (axis * height * tops[i], axis * height * tops[(i + 1) % sides]);
            Face(foot + a * 1.12f, foot + b * 1.12f, foot + b + next, foot + a + left, a + b);
            var top = foot + axis * height * 0.94f;
            Face(foot + a + left, foot + b + next, top, top + (a - b) * 0.001f, axis);
            if (random.NextSingle() < 0.55f)
            {
                // a crack along the edge
                var crack = 0.35f + 0.5f * random.NextSingle();
                var glow = a * 1.02f;
                var width = Vector3.Normalize(b - a) * 0.22f;
                _veins.Quad(
                    foot + glow * 1.1f - width,
                    foot + glow * 1.1f + width,
                    foot + glow + left * crack + width * 0.2f,
                    foot + glow + left * crack - width * 0.2f,
                    a
                );
            }
        }

        Vector3 Side(int index)
        {
            var (sin, cos) = MathF.SinCos(index * MathF.Tau / sides);
            return (right * cos + front * sin) * radius;
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward) =>
            _lodestone.Quad(a, b, c, d, outward);
    }

    /// <summary>Random spots at a distance from the road, on dry and mostly level ground.</summary>
    private IEnumerable<Vector2> SpotsBeside(
        Random random,
        int count,
        float nearest,
        float farthest
    )
    {
        var (low, high) = (new Vector2(-2700, -5000), new Vector2(700, 1500));
        for (var tries = 0; count > 0 && tries < 100_000; tries++)
        {
            var spot = low + (high - low) * new Vector2(random.NextSingle(), random.NextSingle());
            var away = field.DistanceToRoad(spot);
            if (
                away > nearest
                && away < farthest
                && Vector2.Distance(spot, coil.Axis) > CoilRoom
                && !ReachField.IsLake(spot, spare: 25)
                && !field.IsAtMouth(spot)
            )
            {
                count--;
                yield return spot;
            }
        }
    }
}
