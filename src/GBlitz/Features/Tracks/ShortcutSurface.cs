using System.Numerics;
using GBlitz.CrossCutting.Models;
using GBlitz.Simulation.Tracks;

namespace GBlitz.Features.Tracks;

/// <summary>What shortcuts look like, and how they are joined to the lap.</summary>
/// <param name="track">The track.</param>
internal sealed class ShortcutSurface(Track track)
{
    /// <summary>Whether a place on one road is on another one, too. There, nothing may stand between them.</summary>
    /// <param name="place">The place.</param>
    /// <param name="distance">Progress on the lap.</param>
    /// <param name="road">The road it belongs to.</param>
    public bool IsOnOtherRoad(Vector3 place, float distance, int road) =>
        track.TryFindOtherRoad(place, track.Locate(place, distance, road), 0, out _);

    /// <summary>
    /// The part of a shortcut that isn't on the lap anyway. Where both overlap, two surfaces in the same place would flicker.
    /// </summary>
    /// <param name="road">Which road.</param>
    /// <param name="progress">Where this segment is on the lap.</param>
    /// <param name="metres">Where it is in metres, for its markings.</param>
    /// <param name="surface">Receives the surface.</param>
    /// <param name="structure">Receives what is below it.</param>
    public void Add(
        int road,
        (float Start, float End) progress,
        (float Start, float End) metres,
        MeshBuilder surface,
        MeshBuilder structure
    )
    {
        var (near, far) = progress;
        var (from, to) = (track.FrameAt(near, road), track.FrameAt(far, road));
        var (nearOpen, farOpen) = (OpenPart(from, near, road), OpenPart(to, far, road));
        if (nearOpen.Right <= nearOpen.Left && farOpen.Right <= farOpen.Left)
        {
            return;
        }

        var a = surface.Add(VertexAt(from, near, nearOpen.Left, road, metres.Start));
        var b = surface.Add(VertexAt(from, near, nearOpen.Right, road, metres.Start));
        var c = surface.Add(VertexAt(to, far, farOpen.Right, road, metres.End));
        var d = surface.Add(VertexAt(to, far, farOpen.Left, road, metres.End));
        surface.Triangle(a, b, c);
        surface.Triangle(a, c, d);
        var depth = -Track.Thickness;
        structure.Strip(
            from.At(nearOpen.Left).Position + from.Up * depth,
            from.At(nearOpen.Right).Position + from.Up * depth,
            to.At(farOpen.Right).Position + to.Up * depth,
            to.At(farOpen.Left).Position + to.Up * depth,
            -from.Up,
            metres.Start,
            metres.End
        );
    }

    /// <summary>What is left of a shortcut's width beside the lap. Empty where the lap covers all of it.</summary>
    private (float Left, float Right) OpenPart(in TrackFrame frame, float distance, int road)
    {
        var (left, right) = (-frame.HalfWidth, frame.HalfWidth);
        var isLeftCovered = IsOnOtherRoad(frame.At(left).Position, distance, road);
        var isRightCovered = IsOnOtherRoad(frame.At(right).Position, distance, road);
        if (isLeftCovered && isRightCovered)
        {
            return (right, right);
        }

        if (!isLeftCovered && !isRightCovered)
        {
            return (left, right);
        }

        // the lap's edge crosses it somewhere
        var (covered, open) = isLeftCovered ? (left, right) : (right, left);
        for (var i = 0; i < 16; i++)
        {
            var middle = (covered + open) / 2;
            if (IsOnOtherRoad(frame.At(middle).Position, distance, road))
            {
                covered = middle;
            }
            else
            {
                open = middle;
            }
        }

        return isLeftCovered ? (open, right) : (left, open);
    }

    private Vertex VertexAt(
        in TrackFrame frame,
        float distance,
        float lateral,
        int road,
        float metres
    )
    {
        var hazard = HazardAt(distance, road);
        return new(
            frame.At(lateral).Position,
            frame.Up,
            new Vector4(
                frame.HalfWidth,
                hazard.Width > 0 ? -1 : 0,
                hazard.Lateral,
                hazard.Width / 2
            ),
            new Vector2(lateral, metres)
        );
    }

    /// <summary>The hazard strip at a distance, or one without a width.</summary>
    /// <param name="distance">Progress on the lap.</param>
    /// <param name="road">Which road.</param>
    public HazardStrip HazardAt(float distance, int road) =>
        track.Layout.HazardStrips.FirstOrDefault(strip =>
            strip.Road == road && track.Wrap(distance - strip.Start) <= strip.Length
        );
}
