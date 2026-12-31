using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// A square patch of grass, in two parts: a few blades that can be seen from far away, and many that are only there close by.
/// Each blade is a single triangle.
/// </summary>
internal static class GrassDesign
{
    /// <summary>How far away the last blades are. Beyond, the ground has the same colour.</summary>
    public const float Reach = 135;

    /// <summary>How far away the dense part ends.</summary>
    public const float DenseReach = 55;

    /// <summary>Patches that are drawn at most, and then those that are dense, too.</summary>
    public const int SparseCopies = 600;

    /// <inheritdoc cref="SparseCopies" />
    public const int DenseCopies = 150;

    /// <summary>All of them.</summary>
    public const int Copies = SparseCopies + DenseCopies;

    private const int SparseBlades = 200;
    private const int DenseBlades = 800;
    private const float Tallest = 0.95f; // metres: there is only one between the ground and the bottom of the road

    /// <summary>Colour of the grass, on the ground and as blades.</summary>
    public static readonly Vector4 Tint = new(0.92f, 1.22f, 0.66f, 1);

    /// <summary>Generates it.</summary>
    /// <returns>The sparse part, and then the dense one.</returns>
    public static IReadOnlyList<CreaturePart> LoadParts()
    {
        var material = new MaterialData
        {
            Surface = SurfaceKind.Grass,
            BaseColor = Tint,
            BaseColorImage = MaterialData.Load("meadow").BaseColorImage,
        };
        var random = new Random(4);
        return
        [
            new(Build("Sparse grass", SparseBlades, 60, Reach), SparseCopies),
            new(Build("Dense grass", DenseBlades, 20, DenseReach), DenseCopies),
        ];

        ModelData Build(string name, int blades, float nearestEnd, float farthestEnd)
        {
            var mesh = new MeshBuilder();
            for (var i = 0; i < blades; i++)
            {
                // each ends somewhere else, so that there is never a line where all do
                var end = float.Lerp(nearestEnd, farthestEnd, MathF.Sqrt((i + 0.5f) / blades));
                AddBlade(mesh, random, end);
            }

            return new([mesh.Build(name, material)], new Dictionary<string, Matrix4x4>());
        }
    }

    private static void AddBlade(MeshBuilder mesh, Random random, float end)
    {
        var (x, z) = (random.NextSingle(), random.NextSingle());
        var (sin, cos) = MathF.SinCos(random.NextSingle() * MathF.Tau);
        var lean = new Vector3(sin, 0, cos) * random.NextSingle();
        var width = 0.022f + 0.018f * random.NextSingle(); // to either side
        var height = Tallest * (0.5f + 0.5f * random.NextSingle());
        var (seed, turn) = (random.NextSingle(), 1.6f * (random.NextSingle() - 0.5f));
        mesh.Triangle(Corner(0, -1), Corner(0, 1), Corner(1, 0));

        uint Corner(float up, float side) =>
            mesh.Add(
                new Vertex(
                    new Vector3(x, up, z),
                    lean,
                    new Vector4(width, height, seed, side),
                    new Vector2(end, turn)
                )
            );
    }
}
