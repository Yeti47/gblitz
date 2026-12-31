using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Features.Tracks.Firs;
using GBlitz.Features.Tracks.Rocks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>
/// Firs under fresh snow, in groves on the shores and up the slopes. Nobody leaves the track, so the farther from it they
/// stand, the simpler they are.
/// </summary>
/// <param name="field">The ground.</param>
/// <param name="line">The track, which they keep clear of.</param>
internal sealed class Forest(PeakField field, TrackLine line)
{
    private const int Tries = 9000;
    private const float Clearance = 7; // beside the rail
    private const float Reach = 420; // beyond the track, there is only haze to see them through
    private const float TreeLine = 330; // no trees grow higher up
    private const float MaxSlope = 0.75f;
    private const float CloseUp = 45; // from the track; every needle shows
    private const float NotFar = 140;

    private readonly FirMesh _firs = new();

    /// <summary>Plants it.</summary>
    /// <param name="materials">The surfaces.</param>
    /// <returns>Its parts, in world space.</returns>
    public IEnumerable<MeshData> Build(PeakMaterials materials)
    {
        var random = new Random(12);
        var (low, high) = (
            field.Area.Low - new Vector2(Reach),
            field.Area.High + new Vector2(Reach)
        );
        for (var i = 0; i < Tries; i++)
        {
            var spot = low + (high - low) * new Vector2(random.NextSingle(), random.NextSingle());
            var size = 0.6f + 0.9f * random.NextSingle();
            var turn = random.NextSingle() * MathF.Tau;
            var luck = random.NextSingle();
            var seed = random.Next();
            // in groves, with clearings between them
            var density =
                0.35f + 2.2f * Noise.Layers(new Vector3(spot.X / 190, 5, spot.Y / 190), 3);
            var ground = field.HeightAt(spot);
            if (luck > density || ground is < PeakField.LakeLevel + 2.5f or > TreeLine)
            {
                continue;
            }

            var slope = new Vector2(
                field.HeightAt(spot + Vector2.UnitX * 5) - ground,
                field.HeightAt(spot + Vector2.UnitY * 5) - ground
            );
            var room = line.RoomAt(spot);
            if (
                slope.Length() / 5 > MaxSlope
                || room < Clearance + 3 * size
                || line.IsInCave(spot)
                || field.Glacier.HeightAt(spot) > ground - 5
            )
            {
                continue;
            }

            var detail = room switch
            {
                < CloseUp => new FirDetail(Whorls: 14, Boughs: 7, Bends: 3),
                < NotFar => new FirDetail(Whorls: 10, Boughs: 6, Bends: 2),
                _ => new FirDetail(Whorls: 8, Boughs: 5, Bends: 1),
            };
            // a source of its own: where trees stand must not depend on how many boughs others have
            _firs.Add(
                new Vector3(spot.X, ground - 0.6f, spot.Y),
                size,
                turn,
                detail,
                new Random(seed)
            );
        }

        return _firs.Build(materials.Boughs, materials.Shade);
    }
}
