using System.Numerics;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks.Reach;

/// <summary>
/// Where the plains make room for the road. It is so close to them that its lower edge would be in the ground wherever it is
/// banked, so there is a hollow below every bend.
/// </summary>
internal sealed class Hollows
{
    private const float Step = 6; // metres along the road
    private const float Rail = 1.5f; // beside the surface
    private const float Beside = 10; // how far the bottom reaches beyond the road: more than the plains' finest faces
    private const float Slope = 55; // metres from there up to the plains
    private const float Spare = 1.25f; // deeper than necessary, so that the road doesn't lie on the ground

    // as close as the road gets to the plains where it is level
    private const float Clearance = StormglassReach.RoadAltitude - Track.Thickness;

    private readonly (Vector2 Middle, float Bottom, float Depth)[] _places;

    /// <summary>Finds the places where the road leans too far.</summary>
    /// <param name="track">The track.</param>
    public Hollows(Track track)
    {
        var places = new List<(Vector2, float, float)>();
        // the tunnel goes below ground on purpose, and beyond it is the lake
        for (var at = 0f; at < StormglassReach.TunnelStart; at += Step)
        {
            var frame = track.FrameAt(at);
            var edge = frame.HalfWidth + Rail;
            var lowest = frame.Position.Y - MathF.Abs(frame.Right.Y) * edge - Track.Thickness;
            var depth = (Clearance - lowest) * Spare;
            if (depth > 0)
            {
                var middle = new Vector2(frame.Position.X, frame.Position.Z);
                places.Add((middle, frame.HalfWidth + Beside, depth));
            }
        }

        _places = [.. places];
    }

    /// <summary>How far the ground is below the plains.</summary>
    /// <param name="place">Where, as X and Z.</param>
    /// <returns>The depth in metres, 0 almost everywhere.</returns>
    public float DepthAt(Vector2 place)
    {
        var deepest = 0f;
        foreach (var (middle, bottom, depth) in _places)
        {
            var away = Vector2.DistanceSquared(place, middle);
            if (depth <= deepest || away >= (bottom + Slope) * (bottom + Slope))
            {
                continue;
            }

            var up = Math.Clamp((MathF.Sqrt(away) - bottom) / Slope, 0, 1);
            deepest = MathF.Max(deepest, depth * (1 - up * up * (3 - 2 * up)));
        }

        return deepest;
    }

    /// <summary>Whether a rectangle may be anything but level.</summary>
    /// <param name="low">Its corner with the lowest X and Z.</param>
    /// <param name="high">The opposite corner.</param>
    /// <returns>False only if it is level everywhere.</returns>
    public bool Reach(Vector2 low, Vector2 high)
    {
        foreach (var (middle, bottom, _) in _places)
        {
            if (Vector2.Distance(Vector2.Clamp(middle, low, high), middle) < bottom + Slope)
            {
                return true;
            }
        }

        return false;
    }
}
