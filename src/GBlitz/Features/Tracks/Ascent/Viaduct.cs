using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Ascent;

/// <summary>What carries the road above the clouds: pillars that rise from them, with pointed arches in between.</summary>
/// <param name="track">The road.</param>
internal sealed class Viaduct(Track track)
{
    private const float Span = 120;
    private const float Foot = 1215; // inside of the clouds
    private const float HalfWidth = 9.5f;
    private const float PierHalf = 3.6f; // along the road
    private const int Steps = 20; // per span
    private const float Drop = 40; // from the road to where the arches begin
    private const float Lowest = 1400; // of a road that needs any

    private static readonly PointedArch Arch = new(Span / 2 - PierHalf, 0, 74);

    private readonly MeshBuilder _gold = new(AscentMaterials.GoldTile);
    private readonly MeshBuilder _stone = new();
    private readonly MeshBuilder _glow = new();

    /// <summary>Builds it.</summary>
    /// <returns>Its parts, in blocks.</returns>
    public IEnumerable<MeshData> Build()
    {
        var spans = (int)(track.Length / Span);
        for (var i = 0; i < spans; i++)
        {
            var start = i * Span;
            if (!Carries(start) || !Carries(start + Span / 2) || !Carries(start + Span))
            {
                continue;
            }

            AddSpan(start);
            AddPier(start);
            if (!Carries(start + 1.5f * Span))
            {
                AddPier(start + Span);
            }
        }

        return
        [
            .. Blocks.Split(_gold.Build("Viaduct", AscentMaterials.Gold)),
            .. Blocks.Split(_stone.Build("Viaduct pillars", AscentMaterials.Ivory)),
            .. Blocks.Split(_glow.Build("Viaduct lights", AscentMaterials.Glow)),
        ];
    }

    /// <summary>Whether the road lies on pillars there, instead of standing upright, or floating in a loop.</summary>
    private bool Carries(float distance)
    {
        var frame = track.FrameAt(distance);
        // the palace has its own foundations
        var isAtPalace = track.Difference(distance, 0) is > -270 and < 100;
        return frame.HasSurface
            && !frame.IsCurled
            && frame.GravityUp == Vector3.UnitY
            && frame.Up.Y > 0.8f
            && frame.Position.Y > Lowest
            && !isAtPalace;
    }

    private void AddSpan(float start)
    {
        for (var i = 0; i < Steps; i++)
        {
            var (from, to) = (start + Span * i / Steps, start + Span * (i + 1) / Steps);
            var (near, far) = (track.FrameAt(from), track.FrameAt(to));
            var (nearDepth, farDepth) = (DepthAt(from - start), DepthAt(to - start));
            foreach (var side in (ReadOnlySpan<float>)[-1, 1])
            {
                _gold.Strip(
                    Below(near, side, Track.Thickness),
                    Below(near, side, nearDepth),
                    Below(far, side, farDepth),
                    Below(far, side, Track.Thickness),
                    near.Right * side,
                    from,
                    to
                );
                // light along the edge of the arch
                _glow.Strip(
                    Below(near, side * 1.01f, nearDepth - 0.5f),
                    Below(near, side * 1.01f, nearDepth),
                    Below(far, side * 1.01f, farDepth),
                    Below(far, side * 1.01f, farDepth - 0.5f),
                    near.Right * side,
                    from,
                    to
                );
            }

            _gold.Strip(
                Below(near, -1, nearDepth),
                Below(near, 1, nearDepth),
                Below(far, 1, farDepth),
                Below(far, -1, farDepth),
                -Vector3.UnitY,
                from,
                to
            );
        }

        static float DepthAt(float along)
        {
            const float crown = 3.5f; // below the road, in the middle of a span
            return crown + (Drop - crown) * (1 - Arch.HeightAt(along - Span / 2) / Arch.Top);
        }

        static Vector3 Below(in TrackFrame frame, float side, float depth) =>
            frame.Position + frame.Right * (side * HalfWidth) - Vector3.UnitY * depth;
    }

    private void AddPier(float distance)
    {
        var frame = track.FrameAt(distance);
        var turn = MathF.Atan2(frame.Forward.X, frame.Forward.Z);
        var place =
            Matrix4x4.CreateRotationY(turn)
            * Matrix4x4.CreateTranslation(frame.Position.X, 0, frame.Position.Z);
        // below the lower edge of a road that leans into a bend
        var top =
            frame.Position.Y
            - 2 * Track.Thickness
            - (HalfWidth + 1) * MathF.Abs(frame.Right.Y / frame.Up.Y);
        var (x, z) = (HalfWidth, PierHalf);
        _gold.Box(
            new(-x - 0.8f, top - Drop - 6, -z - 0.8f),
            new(x + 0.8f, top - Drop, z + 0.8f),
            place
        );
        _stone.Box(new(-x, Foot, -z), new(x, top - Drop - 6, z), place);
        _gold.Box(new(-x, top - Drop, -z), new(x, top, z), place);
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            // a golden buttress, which makes it wider at its foot
            _gold.Box(
                new(side * (x + 1.4f) - 1.4f, Foot, -1.6f),
                new(side * (x + 1.4f) + 1.4f, top - Drop - 12, 1.6f),
                place
            );
        }
    }
}
