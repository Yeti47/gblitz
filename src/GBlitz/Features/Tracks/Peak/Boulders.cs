using System.Numerics;
using GBlitz.Features.Tracks.Rocks;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>Blocks of ice and rocks: those in the way on the track, and many more around it.</summary>
/// <param name="track">The track.</param>
/// <param name="field">The ground.</param>
internal sealed class Boulders(Track track, PeakField field)
{
    private const int Scattered = 420;
    private const float Sunk = 0.6f; // how deep those on the track stand in it

    private static readonly Vector3 InnerLight = new(0.05f, 0.24f, 0.36f); // so that ice stands out from the road

    /// <summary>Adds the obstacles, each of which fills the box that gliders collide with.</summary>
    /// <param name="mesh">The mesh.</param>
    public void AddObstacles(RockMesh mesh)
    {
        var seed = 1;
        foreach (var obstacle in BlizzardPeak.IceBlocks)
        {
            Add(obstacle, sharpness: 9, chips: 9, seed++, isIce: true);
        }

        foreach (var obstacle in BlizzardPeak.Boulders)
        {
            Add(obstacle, sharpness: 3.4f, chips: 16, seed++, isIce: false);
        }

        void Add(in Obstacle obstacle, float sharpness, int chips, int seed, bool isIce)
        {
            var frame = track.FrameAt(obstacle.Distance).At(obstacle.Lateral);
            var place = Matrix4x4.CreateWorld(frame.Position, -frame.Forward, frame.Up);
            var size = new Vector3(obstacle.Width, obstacle.Height + Sunk, obstacle.Length);
            var middle = Vector3.UnitY * ((obstacle.Height - Sunk) / 2);
            var places = Shape(size / 2, sharpness, chips, seed, detail: 2);
            for (var row = 0; row < places.GetLength(0); row++)
            {
                for (var column = 0; column < places.GetLength(1); column++)
                {
                    places[row, column] = Vector3.Transform(places[row, column] + middle, place);
                }
            }

            mesh.AddFacets(places, (_, _) =>
                new Exposure(1, Glow: isIce ? InnerLight : default)
                {
                    Ice = isIce ? 1 : 0,
                    Snow = isIce ? 0.4f : 0.56f,
                }
            );
        }
    }

    /// <summary>Adds rocks on the shores and slopes, and blocks that have fallen from the glacier.</summary>
    /// <param name="mesh">The mesh.</param>
    /// <param name="line">Places on the track, which they keep away from.</param>
    public void Scatter(RockMesh mesh, TrackLine line)
    {
        var random = new Random(17);
        for (var i = 0; i < Scattered; i++)
        {
            // most of them are close enough to rush past
            var frame = track.FrameAt(random.NextSingle() * track.Length);
            var side = random.Next(2) * 2 - 1;
            var aside = frame.HalfWidth + 9 + 90 * MathF.Pow(random.NextSingle(), 1.6f);
            var place = frame.Position + frame.Right * (side * aside);
            Put(new Vector2(place.X, place.Z), 1.6f + 6 * MathF.Pow(random.NextSingle(), 3), false);
        }

        var slices = field.Glacier.Slices;
        for (var i = 0; i < 150; i++)
        {
            var slice = slices[random.Next(30, slices.Count - 70)];
            var side = random.Next(2) * 2 - 1;
            var aside = slice.HalfWidth - 2 + 12 * MathF.Pow(random.NextSingle(), 2);
            var size = 1.2f + 4.5f * MathF.Pow(random.NextSingle(), 2);
            Put(slice.Middle + slice.Side * (side * aside), size, true);
        }

        void Put(Vector2 flat, float radius, bool isIce)
        {
            var ground = MathF.Max(field.HeightAt(flat), PeakField.LakeLevel);
            if (line.RoomAt(flat) < radius + 4 || line.IsInCave(flat))
            {
                return;
            }

            var size = new Vector3(
                radius * (0.8f + 0.5f * random.NextSingle()),
                radius * (0.55f + 0.5f * random.NextSingle()),
                radius * (0.8f + 0.5f * random.NextSingle())
            );
            var turn =
                Matrix4x4.CreateFromYawPitchRoll(
                    random.NextSingle() * MathF.Tau,
                    (random.NextSingle() - 0.5f) * 0.7f,
                    (random.NextSingle() - 0.5f) * 0.7f
                ) * Matrix4x4.CreateTranslation(flat.X, ground + size.Y * 0.35f, flat.Y);
            var places = Shape(size, isIce ? 5 : 2.8f, 9, random.Next(1000), detail: 1);
            for (var row = 0; row < places.GetLength(0); row++)
            {
                for (var column = 0; column < places.GetLength(1); column++)
                {
                    places[row, column] = Vector3.Transform(places[row, column], turn);
                }
            }

            mesh.AddFacets(places, (_, _) =>
                new Exposure(1) { Ice = isIce ? 1 : 0, Snow = isIce ? 0.45f : 0.55f }
            );
        }
    }

    /// <summary>A block between a ball and a box, with pieces broken off its edges.</summary>
    /// <param name="half">From its middle to its sides.</param>
    /// <param name="sharpness">2 is a ball, and more is closer and closer to a box.</param>
    /// <param name="chips">How many pieces are missing.</param>
    /// <param name="seed">Its shape.</param>
    /// <param name="detail">How fine it is.</param>
    private static Vector3[,] Shape(Vector3 half, float sharpness, int chips, int seed, int detail)
    {
        var random = new Random(seed);
        var cuts = Enumerable
            .Range(0, chips)
            .Select(_ =>
            {
                var direction = new Vector3(Signed(), Signed() * 0.8f + 0.15f, Signed());
                direction = Vector3.Normalize(direction);
                // how far the box reaches in that direction, and a little less
                var reach = Vector3.Dot(Vector3.Abs(direction), Vector3.One);
                return (direction, reach * (0.66f + 0.16f * random.NextSingle()));
            })
            .ToArray();
        var (rows, columns) = (9 * detail, 14 * detail);
        var places = new Vector3[rows + 1, columns + 1];
        for (var row = 0; row <= rows; row++)
        {
            for (var column = 0; column <= columns; column++)
            {
                var (sin, cos) = MathF.SinCos(row * MathF.PI / rows);
                var (across, along) = MathF.SinCos(column % columns * MathF.Tau / columns);
                var direction = new Vector3(across * sin, -cos, along * sin);
                var length = MathF.Pow(
                    MathF.Pow(MathF.Abs(direction.X), sharpness)
                        + MathF.Pow(MathF.Abs(direction.Y), sharpness)
                        + MathF.Pow(MathF.Abs(direction.Z), sharpness),
                    -1 / sharpness
                );
                var place = direction * length;
                foreach (var (normal, reach) in cuts)
                {
                    var beyond = Vector3.Dot(place, normal) - reach;
                    place -= normal * MathF.Max(0, beyond);
                }

                place *= 1 + 0.07f * Noise.Layers(direction * 2.6f + new Vector3(seed * 3.1f), 3);
                places[row, column] = place * half;
            }
        }

        return places;

        float Signed() => random.NextSingle() * 2 - 1;
    }
}
