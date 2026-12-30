using System.Numerics;
using GBlitz.CrossCutting.Models;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>Giant ice crystals, which grow in clusters all around.</summary>
/// <param name="field">The ground.</param>
/// <param name="line">The track, which they keep clear of.</param>
internal sealed class Crystals(PeakField field, TrackLine line)
{
    private const int Clusters = 210;
    private const int Sides = 6;
    private const float Margin = 26; // beside the track
    private const float FlightMargin = 65; // keeps the ice around the hairpin open for shortcuts
    private const float Reach = 600; // beyond the track
    private const float HighestGround = 60; // no higher up the slopes
    private const float Tile = 16;

    private readonly MeshBuilder _mesh = new(Tile);

    /// <summary>Lets them grow, always in the same places.</summary>
    /// <param name="material">Their surface.</param>
    /// <returns>The mesh, in world space.</returns>
    public MeshData Build(MaterialData material)
    {
        var random = new Random(3);
        var (low, high) = (
            field.Area.Low - new Vector2(Reach),
            field.Area.High + new Vector2(Reach)
        );
        for (var i = 0; i < Clusters; i++)
        {
            var spot = low + (high - low) * new Vector2(random.NextSingle(), random.NextSingle());
            var scale = random.NextSingle();
            var radius = 3.5f + 11 * scale * scale;
            var ground = MathF.Max(field.HeightAt(spot), PeakField.LakeLevel);
            var isInside = PeakField.FromOpenIce(spot) == 0;
            var room = line.RoomAt(spot) - (isInside ? FlightMargin : Margin) - radius * 3;
            if (room < 0 || ground > HighestGround || field.Glacier.HeightAt(spot) > ground)
            {
                continue;
            }

            // on a slope, they have to begin at its lower side, or they would hang in the air there
            var lowest = ground;
            foreach (
                var side in (ReadOnlySpan<Vector2>)
                    [Vector2.UnitX, -Vector2.UnitX, Vector2.UnitY, -Vector2.UnitY]
            )
            {
                var beside = field.HeightAt(spot + side * (radius * 1.8f));
                lowest = MathF.Min(lowest, MathF.Max(beside, PeakField.LakeLevel));
            }

            var count = 3 + random.Next(4);
            for (var part = 0; part < count; part++)
            {
                // the tallest one stands upright in the middle, the others lean away from it
                var turn = part * MathF.Tau / (count - 1) + random.NextSingle();
                var share = part == 0 ? 1 : 0.35f + 0.4f * random.NextSingle();
                var lean = part == 0 ? 0.12f : 0.35f + 0.3f * random.NextSingle();
                var (sin, cos) = MathF.SinCos(turn);
                var away = new Vector3(sin, 0, cos);
                var axis = Vector3.Normalize(Vector3.UnitY + away * lean);
                var foot = new Vector3(spot.X, lowest - radius * 0.5f, spot.Y);
                Add(
                    foot + away * (part == 0 ? 0 : radius * 0.75f),
                    axis,
                    radius * (0.35f + 0.5f * share),
                    radius * (2.2f + 2.6f * scale) * share + ground - lowest
                );
            }
        }

        return _mesh.Build("Crystals", material);
    }

    private void Add(Vector3 foot, Vector3 axis, float radius, float height)
    {
        var right = Vector3.Normalize(Vector3.Cross(axis, Vector3.UnitZ));
        var front = Vector3.Cross(right, axis);
        for (var i = 0; i < Sides; i++)
        {
            var (a, b) = (Side(i), Side(i + 1));
            var shoulder = axis * height * 0.74f;
            _mesh.Quad(
                foot + a * 0.8f,
                foot + b * 0.8f,
                foot + b + shoulder,
                foot + a + shoulder,
                a + b
            );
            // the tip: a triangle, so two corners share a place
            var tip = foot + axis * height;
            var edge = (a - b) * 0.001f;
            _mesh.Quad(foot + a + shoulder, foot + b + shoulder, tip, tip + edge, a + b);
        }

        Vector3 Side(int index)
        {
            var (sin, cos) = MathF.SinCos(index * MathF.Tau / Sides);
            return (right * cos + front * sin) * radius;
        }
    }
}
