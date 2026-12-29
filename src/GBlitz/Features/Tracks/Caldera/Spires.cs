using System.Numerics;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Caldera;

/// <summary>Jagged needles of rock that stand in the lava, many of them close enough to the track to rush past.</summary>
/// <param name="track">The track, which they keep clear of.</param>
/// <param name="field">The ground they stand on.</param>
internal sealed class Spires(Track track, CalderaField field)
{
    private const int Rows = 30;
    private const int Columns = 20;
    private const float Spacing = 75; // along the track
    private const float Clearance = 34; // from the middle of the track to a spire's middle

    /// <summary>Adds them.</summary>
    /// <param name="rock">The mesh.</param>
    public void AddTo(RockMesh rock)
    {
        var line = Enumerable
            .Range(0, (int)(track.Length / 10))
            .Select(i => track.FrameAt(i * 10).Position)
            .ToArray();
        var random = new Random(21);
        for (var distance = 0f; distance < track.Length; distance += Spacing)
        {
            var frame = track.FrameAt(distance);
            var side = random.Next(2) * 2 - 1;
            var aside = Clearance + 75 * MathF.Pow(random.NextSingle(), 2);
            var place = frame.Position + frame.Right * (side * aside);
            var flat = new Vector2(place.X, place.Z);
            var foot = MathF.Max(field.HeightAt(flat), CalderaField.LavaLevel) - 6;
            var radius = 4 + 9 * random.NextSingle();
            // up past the track, but only where it isn't far above the ground
            var height = frame.Position.Y - foot + (random.NextSingle() - 0.25f) * 45;
            var isInTheWay = line.Any(point =>
                Vector2.Distance(new Vector2(point.X, point.Z), flat) < Clearance - 2 + radius
                && point.Y < foot + height + 20
            );
            if (isInTheWay || height < 14 || height > 120)
            {
                continue;
            }

            Add(rock, new Vector3(place.X, foot, place.Z), radius, height, random);
        }
    }

    private static void Add(RockMesh rock, Vector3 foot, float radius, float height, Random random)
    {
        var lean = new Vector3(random.NextSingle() - 0.5f, 0, random.NextSingle() - 0.5f) * radius;
        var seed = new Vector3(random.NextSingle(), random.NextSingle(), random.NextSingle()) * 40;
        var places = new Vector3[Rows + 1, Columns + 1];
        for (var row = 0; row <= Rows; row++)
        {
            var share = (float)row / Rows;
            for (var column = 0; column <= Columns; column++)
            {
                // this way round, the outside is the front
                var (sin, cos) = MathF.SinCos(column % Columns * MathF.Tau / Columns);
                var direction = new Vector3(sin, 0, cos);
                var rough = Noise.Layers(seed + direction * 2 + Vector3.UnitY * share * 6, 3);
                // ledges, where harder layers have held, and flutes down its sides
                var ledge = 0.12f * MathF.Max(0, MathF.Sin(share * 19 + seed.X + 2 * rough));
                var flute = 0.1f * MathF.Abs(MathF.Sin(column % Columns * MathF.PI * 4 / Columns));
                var width =
                    radius * MathF.Pow(1 - share, 0.55f) * (0.85f + 1.5f * rough + ledge - flute);
                places[row, column] =
                    foot
                    + lean * (share * share * 2)
                    + Vector3.UnitY * (height * share)
                    + direction * MathF.Max(0.05f, width);
            }
        }

        // rows lead up, and columns around
        rock.AddGrid(places, (row, _) =>
            new Exposure(
                1,
                row < 3 ? 0.75f - row * 0.2f : 0,
                new Vector3(1.1f, 0.28f, 0.04f) * MathF.Exp(-row * height / Rows / 26)
            )
        );
    }
}
