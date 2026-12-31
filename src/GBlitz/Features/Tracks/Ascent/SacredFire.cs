using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>The trial by fire: burning bowls and arches along the shortcut, where its road burns.</summary>
/// <param name="track">The track.</param>
internal sealed class SacredFire(Track track)
{
    private const float BowlSpacing = 30;
    private const int Arches = 5;
    private const int Tongues = 3; // of a fire
    private const float Away = 2.6f; // from the edge of the road to the middle of a bowl
    private const float BowlHeight = 2.2f; // its rim, above the road

    private readonly SmokeMesh _flames = new();
    private readonly MeshBuilder _gold = new(AscentMaterials.GoldTile / 3);
    private readonly MeshBuilder _embers = new();

    /// <summary>Lights it.</summary>
    /// <returns>Its parts.</returns>
    public IEnumerable<MeshData> Build()
    {
        foreach (var strip in track.Layout.HazardStrips)
        {
            var bowls = (int)MathF.Round(strip.Length / BowlSpacing);
            for (var i = 0; i <= bowls; i++)
            {
                var frame = track.FrameAt(strip.Start + strip.Length * i / bowls, strip.Road);
                AddBowl(frame, -1, i);
                AddBowl(frame, 1, i);
            }

            for (var i = 0; i < Arches; i++)
            {
                AddArch(track.FrameAt(strip.Start + strip.Length * i / (Arches - 1), strip.Road));
            }
        }

        return
        [
            .. Blocks.Split(_gold.Build("Fire bowls", AscentMaterials.Gold)),
            .. Blocks.Split(_embers.Build("Embers", AscentMaterials.Ember)),
            _flames.Build(new Vector4(1.7f, 0.66f, 0.05f, 0.85f), new Vector3(3.2f, 2.2f, 0.45f)),
        ];
    }

    private void AddBowl(in TrackFrame frame, int side, int index)
    {
        var place =
            frame.Position
            + frame.Right * (side * (frame.HalfWidth + Away))
            - Vector3.UnitY * Track.Thickness;
        const float rim = BowlHeight + Track.Thickness;
        _gold.Revolve(
            place,
            [
                new(1.55f, rim - 0.35f),
                new(1.85f, rim),
                new(1.75f, rim - 0.5f),
                new(1.1f, rim - 1.4f),
                new(0.4f, rim - 1.8f),
                new(0.5f, -1.5f),
                new(0, -3.5f),
            ],
            steps: 16
        );
        _embers.Revolve(place, [new(0, rim - 0.2f), new(1.6f, rim - 0.3f)], steps: 16);

        // a beam that holds it, below the rail
        var turn = Matrix4x4.CreateWorld(place, -frame.Forward, Vector3.UnitY);
        _gold.Box(
            new(side > 0 ? 0 : -Away, -0.5f, -0.35f),
            new(side > 0 ? Away : 0, 0.1f, 0.35f),
            turn
        );

        var foot = place + Vector3.UnitY * (rim - 0.4f);
        AddFlames(foot, frame.Right * side, frame.Forward, index * 2 + side);
    }

    /// <summary>A few tongues of fire. No two of them are alike, and none leans over the road.</summary>
    private void AddFlames(Vector3 foot, Vector3 outward, Vector3 along, int seed)
    {
        for (var i = 0; i < Tongues; i++)
        {
            var turn = i * MathF.Tau / Tongues + seed * 1.7f;
            var (sin, cos) = MathF.SinCos(turn);
            var height = 5.2f + 2.6f * MathF.Sin(seed * 2.4f + i * 2.1f);
            _flames.Add(
                foot + outward * (0.5f * sin) + along * (0.5f * cos),
                height,
                bottom: 0.95f,
                top: 0.12f,
                outward * (0.5f + 0.5f * sin) + along * (1.3f * cos)
            );
        }
    }

    private void AddArch(in TrackFrame frame)
    {
        const float width = 1.2f;
        const float depth = 0.9f;
        var half = frame.HalfWidth + 0.9f;
        var place = Matrix4x4.CreateWorld(frame.Position, -frame.Forward, frame.Up);
        var arch = new PointedArch(half, 7, half * 1.25f);
        arch.AddBar(_gold, place, width, depth, foot: -Track.Thickness);
        arch.AddLight(_embers, place, depth, width: 0.45f);
        var top = Vector3.Transform(Vector3.UnitY * (arch.Top + width), place);
        AddFlames(top - frame.Up * 0.4f, Vector3.Zero, frame.Forward, seed: 5);
    }
}
