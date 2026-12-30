using System.Numerics;
using GBlitz.Features.Tracks.Rocks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>The wall of ice beside the start straight: fractured cliffs on both sides, and snow and crevasses on top.</summary>
/// <param name="shape">Where it is.</param>
internal sealed class Glacier(GlacierShape shape)
{
    private const int Columns = 104; // from one side's foot over the top to the other's
    private const float Foot = -5; // below the lake's ice

    /// <summary>Adds it.</summary>
    /// <param name="mesh">The mesh.</param>
    public void AddTo(RockMesh mesh)
    {
        var slices = shape.Slices;
        var places = new Vector3[slices.Count, Columns + 1];
        var deep = new float[slices.Count, Columns + 1];
        Parallel.For(0, slices.Count, row =>
        {
            for (var column = 0; column <= Columns; column++)
            {
                (places[row, column], deep[row, column]) = PlaceAt(slices[row], row, column);
            }
        });

        mesh.AddGrid(places, (row, column) =>
            new Exposure(Math.Clamp(1 - deep[row, column] / 7, 0.35f, 1)) { Ice = 1, Snow = 0.58f }
        );
    }

    private static (Vector3 Place, float Depth) PlaceAt(
        in GlacierShape.Slice slice,
        int row,
        int column
    )
    {
        var (sin, cos) = MathF.SinCos(MathF.PI * column / Columns);
        // the same outline as GlacierShape.HeightAt
        var across = -MathF.Sign(cos) * MathF.Pow(MathF.Abs(cos), 1 / 3f);
        var up = MathF.Pow(MathF.Max(0, sin), 0.8f);
        var foot = PeakField.LakeLevel + Foot;
        var height = float.Lerp(foot, slice.Top, up);
        var along = row * GlacierShape.Spacing;

        // big blocks lean out or have broken off, columns and gullies run down between them, and layers stick out
        var side = new Vector3(along / 41, height / 58, across > 0 ? 3 : 9);
        var blocks = MathF.Round(Noise.Layers(side, 2) * 9) / 9; // in steps, as it breaks
        var smooth = Noise.Layers(side, 3);
        var flutes = MathF.Abs(Noise.Layers(new Vector3(along / 13, height / 90, side.Z), 2));
        var crack = MathF.Max(
            0,
            1 - MathF.Abs(Noise.At(new(along / 23, height / 75, side.Z + 20))) * 9
        );
        var layers = MathF.Sin(height / 4.6f + 5 * smooth);
        var depth =
            6 - 11 * (0.6f * blocks + 0.4f * smooth) + 7 * flutes + 5 * crack - 0.9f * layers;
        depth = MathF.Max(depth, -1) - 3;

        // on top, crevasses run across
        var crevasse = MathF.Max(
            0,
            1 - MathF.Abs(Noise.At(new Vector3(along / 17, across * 0.9f, 31))) * 7
        );
        var drifts = 5 * Noise.Layers(new Vector3(along / 30, across * 1.3f, 40), 3);
        var steepness = MathF.Pow(MathF.Abs(across), 5);
        var sideways = across * slice.HalfWidth - MathF.Sign(across) * depth * steepness;
        var flat = slice.Middle + slice.Side * sideways;
        height += (drifts - 6 * crevasse) * (1 - steepness) * up;
        // broken steps along the edge, where the cliffs meet the snow on top
        height += 7 * blocks * up * MathF.Pow(MathF.Abs(across), 3);
        return (
            new Vector3(flat.X, height, flat.Y),
            MathF.Max(steepness * (depth + 2), 8 * crevasse * (1 - steepness))
        );
    }
}
