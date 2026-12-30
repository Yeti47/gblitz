using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Peak;

/// <summary>The track from above, to keep what stands around out of its way.</summary>
internal sealed class TrackLine
{
    private const float Spacing = 10;

    private readonly (Vector2 Place, float HalfWidth, bool IsInCave)[] _places;

    /// <summary>Measures a track.</summary>
    /// <param name="track">The track.</param>
    public TrackLine(Track track)
    {
        _places =
        [
            .. Enumerable
                .Range(0, (int)(track.Length / Spacing))
                .Select(i =>
                {
                    var frame = track.FrameAt(i * Spacing);
                    var isInCave =
                        i * Spacing
                        is > BlizzardPeak.CaveStart - 25
                            and < BlizzardPeak.CaveEnd + 25;
                    var flat = new Vector2(frame.Position.X, frame.Position.Z);
                    return (flat, frame.HalfWidth, isInCave);
                }),
        ];
    }

    /// <summary>How far a place is from the closest edge of the track.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>The distance; negative on, above, or below the track.</returns>
    public float RoomAt(Vector2 place)
    {
        var room = float.MaxValue;
        foreach (var (point, halfWidth, _) in _places)
        {
            room = MathF.Min(room, Vector2.Distance(point, place) - halfWidth);
        }

        return room;
    }

    /// <summary>Whether a place is right above the cave, or at one of its ends.</summary>
    /// <param name="place">The place, seen from above.</param>
    /// <returns>True if it is.</returns>
    public bool IsInCave(Vector2 place) =>
        _places.Any(point => point.IsInCave && Vector2.Distance(point.Place, place) < 45);
}
